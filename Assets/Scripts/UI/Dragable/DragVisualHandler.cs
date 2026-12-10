using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

[RequireComponent(typeof(Image))]
public class DragVisualHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
	[Header("Animation")]
	[SerializeField] private float _appearScaleDuration = 0.3f;
	[SerializeField] private float _appearFromScale = 0.5f;
	[SerializeField] private Ease _appearEase = Ease.OutBack;

	[Inject] private readonly DragVisual _dragVisual;

	private Image _icon;
	private Tween _tween;
	private Vector3 _originScale;

	void Awake()
	{
		_icon = GetComponent<Image>();
		_originScale = transform.localScale;
	}

	public void OnBeginDrag(PointerEventData eventData)
	{
		_icon.enabled = false;
		_icon.raycastTarget = false;
		_dragVisual.Show(_icon.sprite, _icon.rectTransform.rect.size, eventData.position);
	}

	public void OnDrag(PointerEventData eventData)
	{
		_dragVisual.SetPosition(eventData.position);
	}

	public void OnEndDrag(PointerEventData eventData)
	{
		_dragVisual.Hide(() =>
		{
			_icon.enabled = true;
			_tween = DOTween.Sequence()
				.Append(transform.DOScale(_originScale, _appearScaleDuration)
					.From(_appearFromScale)
					.SetEase(Ease.OutBack))
				.OnComplete(() => _icon.raycastTarget = true);
		});
	}

	void OnDestroy()
	{
		_tween?.Kill();
	}
}
