using System;
using R3;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class ProgressIndicatorView : MonoBehaviour
{
	[SerializeField] private Canvas _canvas;
	[SerializeField] private GameObject _root;
	[SerializeField] private Image _fillImage;
	[SerializeField] private Vector3 _worldOffset = new(0f, 1f, 0f);

	[Inject] private readonly Camera _mainCamera;

	private Transform _target;
	private IDisposable _progressSubscription;

	private Camera CanvasCamera =>
		_canvas.renderMode == RenderMode.ScreenSpaceOverlay
			? null
			: _canvas.worldCamera;

	private void Awake()
	{
		Hide();
	}

	private void LateUpdate()
	{
		if (_target == null)
			return;

		Vector3 screenPosition = RectTransformUtility.WorldToScreenPoint(
			_mainCamera,
			_target.position + _worldOffset);

		if (_canvas.renderMode == RenderMode.ScreenSpaceOverlay)
		{
			_root.transform.position = screenPosition;
			return;
		}

		var canvasRect = _canvas.transform as RectTransform;

		if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
			canvasRect,
			screenPosition,
			CanvasCamera,
			out Vector2 localPosition))
		{
			_root.transform.localPosition = localPosition;
		}
	}

	private void OnDestroy()
	{
		Hide();
	}

	public void Show(Transform target, Observable<float> progress)
	{
		if (target == null)
			throw new ArgumentNullException(nameof(target));

		if (progress == null)
			throw new ArgumentNullException(nameof(progress));

		Hide();

		_target = target;
		_fillImage.fillAmount = 0f;
		_root.SetActive(true);

		_progressSubscription = progress.Subscribe(SetProgress);
	}

	public void Hide()
	{
		_progressSubscription?.Dispose();
		_progressSubscription = null;

		_target = null;
		_fillImage.fillAmount = 0f;
		_root.SetActive(false);
	}

	private void SetProgress(float value)
	{
		if (_fillImage == null)
			return;

		_fillImage.fillAmount = Mathf.Clamp01(value);
	}
}
