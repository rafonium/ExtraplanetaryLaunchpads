using UnityEngine;
using UnityEngine.EventSystems;

namespace KodeUI;

public class Draggable : UIBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IPointerDownHandler
{
	private Vector2 dragAnchor;

	private RectTransform rectTransform => base.transform as RectTransform;

	private void DoDrag(PointerEventData eventData)
	{
		RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out var localPoint);
		Vector3 vector = localPoint - dragAnchor;
		rectTransform.localPosition += vector;
	}

	public virtual void OnDrag(PointerEventData eventData)
	{
		DoDrag(eventData);
	}

	public virtual void OnBeginDrag(PointerEventData eventData)
	{
		DoDrag(eventData);
	}

	public virtual void OnEndDrag(PointerEventData eventData)
	{
		DoDrag(eventData);
	}

	public virtual void OnPointerDown(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left)
		{
			RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out dragAnchor);
		}
	}
}
