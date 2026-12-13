using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using Zenject;

[RequireComponent(typeof(SidePanel))]
public class CollectionList : MonoBehaviour
{
	[SerializeField] private SidePanel _sidePanel;
	[SerializeField] private CollectibleObject _prefabCollectibleObject;
	[SerializeField] private CollectionTab[] _tabs;

	[Header("Loading")]
	[SerializeField, Min(1)] private int _itemsPerBatch = 15;

	[Inject] private readonly DiContainer _diContainer;
	[Inject] private readonly CollectionSystem _collectionSystem;

	private sealed class TabState
	{
		public bool IsLoaded;
		public bool IsLoading;

		// Версия операции нужна для защиты от старых
		// асинхронных операций после повторного включения.
		public int OperationVersion;

		public readonly HashSet<int> CreatedIds = new();
		public readonly HashSet<int> PendingIds = new();
		public readonly Queue<CollectiblePackage> PendingPackages = new();
	}

	private TabState[] _tabStates;
	private UnityAction[] _tabClickHandlers;

	private CancellationTokenSource _enableCts;

	private int _currentTabIndex = -1;
	private bool _isInitialized;

	private void Awake()
	{
		Initialize();
	}

	private void OnEnable()
	{
		if (!_isInitialized)
			return;

		_enableCts = new CancellationTokenSource();

		Subscribe();
		SubscribeTabButtons();

		if (!IsValidTab(_currentTabIndex))
			_currentTabIndex = FindFirstValidTab();

		if (_currentTabIndex < 0)
			return;

		SetActiveTab(_currentTabIndex, true);

		// Восстанавливаем актуальное состояние коллекции.
		RestoreTabsAsync(_currentTabIndex, _enableCts.Token).Forget();
	}

	private void OnDisable()
	{
		Unsubscribe();
		UnsubscribeTabButtons();

		CancelLoading();
	}

	private void OnDestroy()
	{
		Unsubscribe();
		UnsubscribeTabButtons();

		CancelLoading();

		if (_tabStates == null)
			return;

		foreach (TabState state in _tabStates)
		{
			state.CreatedIds.Clear();
			state.PendingIds.Clear();
			state.PendingPackages.Clear();
		}
	}

	private void Initialize()
	{
		if (_tabs == null || _tabs.Length == 0)
		{
			Debug.LogWarning($"{nameof(CollectionList)}: Tabs are not configured.", this);
			return;
		}

		if (_sidePanel == null)
			_sidePanel = GetComponent<SidePanel>();

		if (_sidePanel == null || _prefabCollectibleObject == null)
		{
			Debug.LogError($"{nameof(CollectionList)}: Required references are missing.", this);
			return;
		}

		_tabStates = new TabState[_tabs.Length];
		_tabClickHandlers = new UnityAction[_tabs.Length];

		for (int i = 0; i < _tabs.Length; i++)
		{
			_tabStates[i] = new TabState();
			CollectionTab tab = _tabs[i];

			if (tab == null)
				continue;

			if (tab.Content != null)
				tab.Content.SetActive(false);

			if (tab.Button == null)
				continue;

			int index = i;

			_tabClickHandlers[i] = () => SelectTab(index);
		}

		_isInitialized = true;
	}

	private void Subscribe()
	{
		_collectionSystem.OnCollectibleAddEvent += OnCollectibleAddEvent;
	}

	private void Unsubscribe()
	{
		if (_collectionSystem == null)
			return;

		_collectionSystem.OnCollectibleAddEvent -= OnCollectibleAddEvent;
	}

	private void SubscribeTabButtons()
	{
		for (int i = 0; i < _tabs.Length; i++)
		{
			if (_tabClickHandlers[i] == null)
				continue;

			_tabs[i].Button.onClick.AddListener(_tabClickHandlers[i]);
		}
	}

	private void UnsubscribeTabButtons()
	{
		if (_tabClickHandlers == null)
			return;

		for (int i = 0; i < _tabClickHandlers.Length; i++)
		{
			if (_tabClickHandlers[i] == null)
				continue;

			_tabs[i].Button.onClick.RemoveListener(_tabClickHandlers[i]);
		}
	}

	private void SelectTab(int index)
	{
		if (!IsValidTab(index))
			return;

		if (_currentTabIndex == index)
		{
			LoadTabIfNeeded(index);
			return;
		}

		if (_currentTabIndex >= 0 && IsValidTab(_currentTabIndex))
		{
			_tabs[_currentTabIndex].Content.SetActive(false);
			_tabs[_currentTabIndex].TabVisual.Deactivate();
		}

		_currentTabIndex = index;

		SetActiveTab(index);
		LoadTabIfNeeded(index);
	}

	private void SetActiveTab(int index, bool immediatly = false)
	{
		for (int i = 0; i < _tabs.Length; i++)
		{
			if (_tabs[i]?.Content == null)
				continue;

			_tabs[i].Content.SetActive(i == index);
			_tabs[i].TabVisual.SetActive(i == index, immediatly);
		}
	}

	private void LoadTabIfNeeded(int index)
	{
		if (_enableCts == null)
			return;

		TabState state = _tabStates[index];

		if (state.IsLoaded || state.IsLoading)
			return;

		SynchronizeTabAsync(index, _enableCts.Token, false).Forget();
	}

	private async UniTask RestoreTabsAsync(int activeTabIndex, CancellationToken cancellationToken)
	{
		// Сначала восстанавливаем активную вкладку.
		await SynchronizeTabAsync(activeTabIndex, cancellationToken, true);

		// Затем актуализируем ранее загруженные вкладки.
		for (int i = 0; i < _tabs.Length; i++)
		{
			if (cancellationToken.IsCancellationRequested)
				return;

			if (i == activeTabIndex || !_tabStates[i].IsLoaded)
				continue;

			await SynchronizeTabAsync(i, cancellationToken, true);
		}
	}

	private async UniTask SynchronizeTabAsync(int index, CancellationToken cancellationToken, bool forceRefresh)
	{
		if (!IsValidTab(index))
			return;

		TabState state = _tabStates[index];

		if (state.IsLoading || (state.IsLoaded && !forceRefresh))
			return;

		state.IsLoading = true;
		int operationVersion = ++state.OperationVersion;

		try
		{
			cancellationToken.ThrowIfCancellationRequested();

			CollectionTab tab = _tabs[index];
			if (!_collectionSystem.TryGetCollectibleData(tab.LoadConfig, out List<CollectiblePackage> packages))
			{
				return;
			}

			// Основная загрузка из базы.
			if (packages != null)
			{
				await CreatePackagesInBatchesAsync(
					index,
					packages,
					cancellationToken);
			}

			// Обрабатываем предметы, которые пришли
			// до первого открытия вкладки.
			await ProcessPendingPackagesAsync(index, cancellationToken);
			cancellationToken.ThrowIfCancellationRequested();

			if (state.OperationVersion != operationVersion)
				return;

			state.IsLoaded = true;
		}
		catch (OperationCanceledException)
			when (cancellationToken.IsCancellationRequested)
		{
			// Отмена при выключении панели — штатная ситуация.
		}
		catch (Exception exception)
		{
			Debug.LogException(exception, this);
		}
		finally
		{
			// Старая операция не должна менять состояние
			// новой операции после повторного включения.
			if (state.OperationVersion == operationVersion)
				state.IsLoading = false;
		}
	}

	private async UniTask CreatePackagesInBatchesAsync(int tabIndex, List<CollectiblePackage> packages, CancellationToken cancellationToken)
	{
		int processedCount = 0;
		int batchSize = Mathf.Max(1, _itemsPerBatch);

		for (int i = 0; i < packages.Count; i++)
		{
			cancellationToken.ThrowIfCancellationRequested();

			CreateItemIfNew(tabIndex, packages[i]);

			processedCount++;

			if (processedCount < batchSize || i == packages.Count - 1)
				continue;

			processedCount = 0;

			await UniTask.NextFrame(PlayerLoopTiming.Update, cancellationToken);
		}
	}

	private async UniTask ProcessPendingPackagesAsync(int tabIndex, CancellationToken cancellationToken)
	{
		TabState state = _tabStates[tabIndex];

		int processedCount = 0;
		int batchSize = Mathf.Max(1, _itemsPerBatch);

		while (state.PendingPackages.Count > 0)
		{
			cancellationToken.ThrowIfCancellationRequested();

			CollectiblePackage package = state.PendingPackages.Dequeue();

			if (package?.CollectibleData != null)
			{
				state.PendingIds.Remove(package.CollectibleData.Id);
				CreateItemIfNew(tabIndex, package);
			}

			processedCount++;

			if (processedCount < batchSize || state.PendingPackages.Count == 0)
				continue;

			processedCount = 0;

			await UniTask.NextFrame(PlayerLoopTiming.Update, cancellationToken);
		}
	}

	private void OnCollectibleAddEvent(CollectiblePackage package)
	{
		if (package?.CollectibleData == null)
			return;

		for (int i = 0; i < _tabs.Length; i++)
		{
			if (!IsValidTab(i))
				continue;

			CollectionTab tab = _tabs[i];

			if (!_collectionSystem.CheckComplianceConfig(
				tab.LoadConfig,
				package))
			{
				continue;
			}

			TabState state = _tabStates[i];

			if (state.IsLoaded || state.IsLoading)
			{
				// Вкладка уже загружена или находится в процессе
				// загрузки. Добавляем новый предмет сразу.
				CreateItemIfNew(i, package);
			}
			else
			{
				// Вкладка ещё не открывалась.
				// Сохраняем данные до первоначальной загрузки.
				int id = package.CollectibleData.Id;

				if (state.PendingIds.Add(id))
					state.PendingPackages.Enqueue(package);
			}

			// Один предмет относится только к одной вкладке.
			return;
		}
	}

	private bool CreateItemIfNew(int tabIndex, CollectiblePackage package)
	{
		if (!IsValidTab(tabIndex))
			return false;

		if (package?.CollectibleData == null)
			return false;

		TabState state = _tabStates[tabIndex];
		int id = package.CollectibleData.Id;

		// Резервируем ID до Initialize,
		// чтобы исключить повторное создание при вложенных событиях.
		if (!state.CreatedIds.Add(id))
			return false;

		CollectibleObject collectibleObject = null;

		try
		{
			collectibleObject =
				_diContainer.InstantiatePrefabForComponent<CollectibleObject>(
					_prefabCollectibleObject,
					_tabs[tabIndex].Parent);

			if (collectibleObject == null)
			{
				state.CreatedIds.Remove(id);
				return false;
			}

			collectibleObject.Initialize(package, _sidePanel);
			return true;
		}
		catch (Exception exception)
		{
			state.CreatedIds.Remove(id);

			if (collectibleObject != null)
				Destroy(collectibleObject.gameObject);

			Debug.LogException(exception, this);
			return false;
		}
	}

	private void CancelLoading()
	{
		if (_enableCts != null)
		{
			_enableCts.Cancel();
			_enableCts.Dispose();
			_enableCts = null;
		}

		if (_tabStates == null)
			return;

		for (int i = 0; i < _tabStates.Length; i++)
		{
			TabState state = _tabStates[i];

			// Инвалидируем незавершённые операции.
			state.OperationVersion++;
			state.IsLoading = false;
		}
	}

	private int FindFirstValidTab()
	{
		for (int i = 0; i < _tabs.Length; i++)
		{
			if (IsValidTab(i))
				return i;
		}

		return -1;
	}

	private bool IsValidTab(int index)
	{
		if (_tabs == null || index < 0 || index >= _tabs.Length)
			return false;

		CollectionTab tab = _tabs[index];

		return tab != null
			&& tab.Button != null
			&& tab.Content != null
			&& tab.Parent != null
			&& tab.LoadConfig != null;
	}
}
