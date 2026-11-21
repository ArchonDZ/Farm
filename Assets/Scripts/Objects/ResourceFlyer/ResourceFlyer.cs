using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class ResourceFlyer : MonoBehaviour
{
	[Header("References")]
	[SerializeField] private RectTransform _effectRoot;
	[SerializeField] private ResourceFlyItem _itemPrefab;
	[SerializeField] private ResourceFlySettings _settings;

	[Inject] private readonly Camera _camera;

	private readonly Stack<ResourceFlyItem> _pool = new();
	private int _createdCount;

	private void Awake()
	{
		if (_effectRoot == null)
			_effectRoot = transform as RectTransform;

		if (_effectRoot == null)
			Debug.LogError("ResourceFlyer: Effect Root must be a RectTransform.", this);

		if (_itemPrefab == null)
			Debug.LogError("ResourceFlyer: assign an Item Prefab.", this);

		if (_settings == null)
			Debug.LogError("ResourceFlyer: assign ResourceFlySettings.", this);

		if (_settings != null && _itemPrefab != null)
		{
			int count = Mathf.Min(_settings.initialPoolSize, _settings.maxPoolSize);
			for (int i = 0; i < count; i++)
				CreateItem();
		}
	}

	public void Play(ResourceFlyRequest request)
	{
		if (!Validate(request)) return;

		if (!TryTargetToEffectLocal(request.Source, request.WorldCamera, out Vector2 startLocal))
		{
			Debug.LogWarning("ResourceFlyer: start position is behind the camera or cannot be converted.", this);
			return;
		}

		if (!TryTargetToEffectLocal(request.Target, request.WorldCamera, out Vector2 targetLocal))
		{
			Debug.LogWarning("ResourceFlyer: target position cannot be converted to the effect Canvas.", this);
			return;
		}

		int count = Mathf.Clamp(request.Count, 1, 100);
		int remaining = count;
		Action oneArrived = () =>
		{
			OnFlyCompleted(request.Target);

			remaining--;
			if (remaining <= 0)
				request.OnComplete?.Invoke();
		};

		for (int i = 0; i < count; i++)
		{
			ResourceFlyItem item = GetItem();
			float delay = i * _settings.startDelayPerItem
						+ UnityEngine.Random.Range(0f, _settings.randomDelay);
			item.transform.SetAsLastSibling();
			item.Play(request.Sprite, startLocal, targetLocal, delay, oneArrived);
		}
	}

	public void Play(
		Sprite sprite,
		Transform source,
		Transform target,
		int count = 1,
		Camera worldCamera = null,
		Action onComplete = null)
	{
		Play(new ResourceFlyRequest(
			sprite, source, target, count, worldCamera, onComplete));
	}

	internal void Release(ResourceFlyItem item)
	{
		item.StopAndReset();

		if (_settings != null && _pool.Count < _settings.maxPoolSize)
		{
			item.transform.SetParent(_effectRoot, false);
			_pool.Push(item);
		}
		else
		{
			Destroy(item.gameObject);
			_createdCount = Mathf.Max(0, _createdCount - 1);
		}
	}

	private bool Validate(ResourceFlyRequest request)
	{
		if (_settings == null || _itemPrefab == null || _effectRoot == null)
		{
			Debug.LogError("ResourceFlyer is not configured. Assign Effect Root, Item Prefab and Settings.", this);
			return false;
		}

		if (request.Sprite == null || request.Target == null)
		{
			Debug.LogWarning("ResourceFlyer: Sprite and Target are required.", this);
			return false;
		}

		if (!request.Target.gameObject.activeInHierarchy)
		{
			Debug.LogWarning("ResourceFlyer: target is inactive.", request.Target);
			return false;
		}

		return true;
	}

	private bool TryTargetToEffectLocal(Transform source, Camera worldCamera, out Vector2 localPoint)
	{
		localPoint = default;

		if (source == null)
		{
			Debug.LogError("ResourceFlyer: no source was provided.", this);
			return false;
		}

		Vector2 screenPosition;

		if (source is RectTransform rectTransform)
		{
			screenPosition = RectTransformUtility.WorldToScreenPoint(
				null,
				rectTransform.TransformPoint(rectTransform.rect.center));
		}
		else
		{
			if (worldCamera == null)
				worldCamera = _camera;

			if (worldCamera == null)
			{
				Debug.LogError("ResourceFlyer: no world camera was provided and Camera was not found.", this);
				return false;
			}

			Vector3 screen = worldCamera.WorldToScreenPoint(source.position);

			if (screen.z < 0f)
				return false;

			screenPosition = screen;
		}

		return RectTransformUtility.ScreenPointToLocalPointInRectangle(
			_effectRoot, screenPosition, null, out localPoint);
	}

	private ResourceFlyItem GetItem()
	{
		ResourceFlyItem item = _pool.Count > 0 ? _pool.Pop() : CreateItem();
		item.transform.SetParent(_effectRoot, false);
		item.gameObject.SetActive(true);
		return item;
	}

	private ResourceFlyItem CreateItem()
	{
		ResourceFlyItem item = Instantiate(_itemPrefab, _effectRoot);
		item.Initialize(this, _settings);
		item.StopAndReset();
		_createdCount++;
		return item;
	}

	private void OnFlyCompleted(Transform target)
	{
		if (target != null && target.TryGetComponent(out TargetBounce targetBounce))
			targetBounce.Play();
	}

#if UNITY_EDITOR
	private void OnValidate()
	{
		if (_settings != null && _settings.maxPoolSize < _settings.initialPoolSize)
			_settings.maxPoolSize = _settings.initialPoolSize;
	}
#endif
}
