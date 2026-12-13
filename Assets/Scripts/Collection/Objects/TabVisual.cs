using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class TabVisual : MonoBehaviour
{
	[SerializeField] private Image _image;
	[SerializeField] private Vector2 _activePos = new(-20, 0);
	[SerializeField] private Vector2 _inactivePos = new(-30, 0);
	[SerializeField] private Color _activeColor;
	[SerializeField] private Color _inactiveColor;
	[SerializeField] private float _moveDuration = 0.2f;

	private Sequence _sequence;

	private void Awake()
	{
		if (_image == null && !TryGetComponent(out _image))
		{
			Debug.LogError($"{nameof(TabVisual)}: Required references are missing.", this);
			return;
		}
	}

	private void OnDestroy()
	{
		_sequence?.Kill();
	}

	public void SetActive(bool state, bool immediatly = false)
	{
		if (state)
			Activate(immediatly);
		else
			Deactivate(immediatly);
	}

	public void Activate(bool immediatly = false)
	{
		if (_image == null) return;

		_sequence?.Kill();
		if (immediatly)
		{
			transform.SetAsLastSibling();
			_image.rectTransform.anchoredPosition = _activePos;
			_image.color = _activeColor;
		}
		else
		{
			_sequence = DOTween.Sequence()
				.AppendCallback(() => transform.SetAsLastSibling())
				.Join(_image.rectTransform.DOAnchorPosX(_activePos.x, _moveDuration)
						.SetEase(Ease.OutBack))
				.Join(_image.DOColor(_activeColor, _moveDuration));
		}
	}

	public void Deactivate(bool immediatly = false)
	{
		if (_image == null) return;

		_sequence?.Kill();
		if (immediatly)
		{
			_image.rectTransform.anchoredPosition = _inactivePos;
			_image.color = _inactiveColor;
		}
		else
		{
			_sequence = DOTween.Sequence()
				.Join(_image.rectTransform.DOAnchorPosX(_inactivePos.x, _moveDuration)
					.SetEase(Ease.InBack))
				.Join(_image.DOColor(_inactiveColor, _moveDuration));
		}
	}
}
