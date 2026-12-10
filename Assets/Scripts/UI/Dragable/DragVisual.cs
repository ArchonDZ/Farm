using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class DragVisual : MonoBehaviour
{
	[SerializeField] private RectTransform _rectTransform;
	[SerializeField] private RectTransform _iconTransform;
	[SerializeField] private Image _icon;
	[SerializeField] private CanvasGroup _canvasGroup;

	[Header("Animation")]
	[SerializeField] private float _selectedScale = 1.12f;
	[SerializeField] private float _showDuration = 0.18f;
	[SerializeField] private float _hideDuration = 0.3f;
	[SerializeField] private Vector3 _shakeValue = Vector3.forward * 7f;
	[SerializeField] private float _shakeIntencity = 0.4f;

	private Tween _appearTween;
	private Tween _shakeTween;
	private Vector2 _originPos;

	private void Awake()
	{
		_canvasGroup.blocksRaycasts = false;
		_canvasGroup.interactable = false;
		gameObject.SetActive(false);
	}

	public void Show(Sprite sprite, Vector2 size, Vector2 screenPosition)
	{
		_appearTween?.Kill(true);

		_originPos = screenPosition;
		SetPosition(screenPosition);

		_icon.sprite = sprite;
		_icon.rectTransform.sizeDelta = size;
		_canvasGroup.alpha = 1f;
		gameObject.SetActive(true);

		_appearTween = _iconTransform.DOScale(_selectedScale, _showDuration)
				.From(Vector3.one * 0.85f)
				.SetEase(Ease.OutBack);

		_iconTransform.localRotation = Quaternion.identity;
		_shakeTween = _iconTransform.DOLocalRotate(_shakeValue, _shakeIntencity)
			.SetLoops(-1, LoopType.Yoyo);
	}

	public void SetPosition(Vector2 screenPosition)
	{
		_rectTransform.anchoredPosition = screenPosition;
	}

	public void Hide(Action endCallback)
	{
		_appearTween?.Kill(true);
		_shakeTween?.Kill(true);

		_appearTween = DOTween.Sequence()
			.Append(_canvasGroup.DOFade(0f, _hideDuration))
			.Join(_iconTransform.DOScale(0.85f, _hideDuration)
				.SetEase(Ease.InQuad))
			.Join(_rectTransform.DOAnchorPos(_originPos, _hideDuration))
			.OnComplete(() =>
			{
				gameObject.SetActive(false);
				endCallback?.Invoke();
			});
	}

	private void OnDestroy()
	{
		_appearTween?.Kill();
		_shakeTween?.Kill();
	}
}
