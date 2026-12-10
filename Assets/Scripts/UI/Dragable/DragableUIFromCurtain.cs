using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class DragableUIFromCurtain : MonoBehaviour, IDragHandler
{
	public event Action OnLeftCurtainEvent;

	[SerializeField] private DragVisualHandler _endDragHandler;
	[SerializeField] private RectTransform _rectTransformBorder;

	private CurtainPanel _curtainPanel;

	public void OnDrag(PointerEventData eventData)
	{
		if (eventData.position.x < _rectTransformBorder.position.x - (_rectTransformBorder.rect.width / 2f) ||
			_rectTransformBorder.position.x + (_rectTransformBorder.rect.width / 2f) < eventData.position.x)
		{
			_curtainPanel.ClosePanel();
			_endDragHandler.OnEndDrag(eventData);

			eventData.pointerDrag = null;
			eventData.dragging = false;

			OnLeftCurtainEvent?.Invoke();
		}
	}

	public void Initialize(CurtainPanel curtainPanel)
	{
		_curtainPanel = curtainPanel;
	}
}
