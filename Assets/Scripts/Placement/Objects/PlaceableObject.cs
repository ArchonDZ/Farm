using R3;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

public class PlaceableObject : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
	public event Action OnPlaceEvent;

	[SerializeField] private BoundsInt _area = new(Vector3Int.zero, Vector3Int.one);
	[SerializeField] private bool _isReplaceable;
	[SerializeField] private float _replacementInterval = 1f;

	[Inject] private readonly GridSystem _gridSystem;
	[Inject] private readonly PlacementHelper _placementHelper;
	[Inject] private readonly ProgressIndicatorView _progressIndicatorView;

	private ProgressAction _progressAction;
	private IDisposable _completedSubscription;
	private IDisposable _cancelledSubscription;

	public bool IsPlaced { get; private set; }
	public BoundsInt Area => _area;

	private void Awake()
	{
		if (!_isReplaceable)
			return;

		_progressAction = new ProgressAction();
		_completedSubscription = _progressAction.Completed.Subscribe(_ => ActivateReplace());
		_cancelledSubscription = _progressAction.Cancelled.Subscribe(_ => HideProgress());
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		if (!_isReplaceable || _progressAction.IsRunning)
			return;

		_progressIndicatorView.Show(transform, _progressAction.Progress);
		_progressAction.Start(_replacementInterval);
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		if (!_isReplaceable)
			return;

		_progressAction.Cancel();
		HideProgress();
	}

	private void OnDisable()
	{
		if (_progressAction == null)
			return;

		_progressAction.Cancel();
		HideProgress();
	}

	private void OnDestroy()
	{
		HideProgress();

		_completedSubscription?.Dispose();
		_cancelledSubscription?.Dispose();

		_progressAction?.Dispose();
	}

	public bool CanBePlaced()
	{
		BoundsInt areaTemp = _area;
		areaTemp.position = _gridSystem.GridLayout.WorldToCell(transform.position);
		return _gridSystem.CanTakeArea(areaTemp);
	}

	public bool CanBePlaced(Vector3 pos)
	{
		BoundsInt areaTemp = _area;
		areaTemp.position = _gridSystem.GridLayout.WorldToCell(pos);
		return _gridSystem.CanTakeArea(areaTemp);
	}

	public void Place()
	{
		BoundsInt areaTemp = _area;
		areaTemp.position = _gridSystem.GridLayout.WorldToCell(transform.position);
		_gridSystem.TakeArea(areaTemp);
		IsPlaced = true;
		OnPlaceEvent?.Invoke();
	}

	public bool TryPlace()
	{
		if (CanBePlaced())
		{
			Place();
			return true;
		}

		return false;
	}

	public void Clear()
	{
		if (!IsPlaced)
			return;

		BoundsInt areaTemp = _area;
		areaTemp.position = _gridSystem.GridLayout.WorldToCell(transform.position);
		_gridSystem.ClearArea(areaTemp);
		IsPlaced = false;
	}

	private void ActivateReplace()
	{
		HideProgress();
		_placementHelper.ActivateReplacePlaceable(this);
	}

	private void HideProgress()
	{
		if (_progressIndicatorView != null)
			_progressIndicatorView.Hide();
	}
}
