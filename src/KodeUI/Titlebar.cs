using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KodeUI;

public class Titlebar : Layout, ILayoutElement, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IPointerDownHandler
{
	private RectTransform canvasRectTransform;

	private RectTransform windowRect;

	private Vector2 dragAnchor;

	private Vector2 preferredSize;

	private UIText titleText;

	public float flexibleWidth => 1f;

	public float flexibleHeight => -1f;

	public float preferredWidth => preferredSize.y;

	public float preferredHeight => preferredSize.y;

	public float minWidth => preferredSize.y;

	public float minHeight => preferredSize.y;

	public int layoutPriority => 0;

	public override void CreateUI()
	{
		base.CreateUI();
		Anchor(AnchorPresets.HorStretchTop);
		SizeDelta(0f, 20f);
		base.gameObject.AddComponent<Touchable>();
		Canvas componentInParent = GetComponentInParent<Canvas>();
		canvasRectTransform = componentInParent.GetComponent<RectTransform>();
		preferredSize = new Vector2(-1f, -1f);
	}

	public override void Style()
	{
		base.Style();
	}

	public Titlebar Window(UIObject window)
	{
		windowRect = window.rectTransform;
		return this;
	}

	public Titlebar Title(string title)
	{
		if ((bool)titleText)
		{
			titleText.Text(title);
		}
		else
		{
			Add<UIText>(out titleText, "TitleText").Text(title).Alignment(TextAlignmentOptions.Top).Anchor(AnchorPresets.StretchAll)
				.SizeDelta(0f, 0f)
				.FlexibleLayout(w: true, h: false)
				.Pivot(PivotPresets.TopCenter)
				.BlocksRaycasts(state: false)
				.Finish();
			titleText.tmpText.raycastTarget = false;
		}
		return this;
	}

	private void DoDrag(PointerEventData eventData)
	{
		RectTransformUtility.ScreenPointToLocalPointInRectangle(base.rectTransform, eventData.position, eventData.pressEventCamera, out var localPoint);
		Vector3 vector = localPoint - dragAnchor;
		windowRect.localPosition += vector;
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
		if ((bool)windowRect)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				RectTransformUtility.ScreenPointToLocalPointInRectangle(base.rectTransform, eventData.position, eventData.pressEventCamera, out dragAnchor);
				windowRect.SetAsLastSibling();
			}
			else if (eventData.button == PointerEventData.InputButton.Middle)
			{
				windowRect.SetAsFirstSibling();
			}
		}
	}

	public void CalculateLayoutInputHorizontal()
	{
		if ((bool)titleText)
		{
			preferredSize = titleText.tmpText.GetPreferredValues();
		}
	}

	public void CalculateLayoutInputVertical()
	{
		if ((bool)titleText)
		{
			preferredSize = titleText.tmpText.GetPreferredValues();
		}
	}
}
