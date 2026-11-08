using UnityEngine.EventSystems;

public abstract class DropTool : Tool, IEndDragHandler
{
	public void OnEndDrag(PointerEventData eventData)
	{
		RaycastTool();
	}
}
