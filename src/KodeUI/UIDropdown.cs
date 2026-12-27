using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KodeUI;

public class UIDropdown : UIObject, ILayoutElement
{
	private class KodeUI_Dropdown : TMP_Dropdown
	{
		protected override GameObject CreateDropdownList(GameObject template)
		{
			GameObject obj = base.CreateDropdownList(template);
			Canvas component = obj.GetComponent<Canvas>();
			Canvas rootCanvas = base.gameObject.GetComponentInParent<Canvas>().rootCanvas;
			component.sortingLayerID = rootCanvas.sortingLayerID;
			return obj;
		}
	}

	public class TextItem : UIToggle
	{
		private UIText text;

		public UIText Text => text;

		public override void CreateUI()
		{
			base.CreateUI();
			Add<UIText>(out text, "ItemText").Text("ItemText").Anchor(AnchorPresets.StretchAll).SizeDelta(0f, 0f)
				.Finish();
			Anchor(AnchorPresets.HorStretchMiddle);
			Pivot(PivotPresets.MiddleCenter);
			Vector2 preferredValues = text.tmpText.GetPreferredValues();
			SizeDelta(0f, preferredValues.y);
			checkMark.Anchor(AnchorPresets.VertStretchLeft).Pivot(PivotPresets.MiddleLeft).SizeDelta(preferredValues.y, 0f);
			text.SizeDelta(0f - preferredValues.y, 0f).X(preferredValues.y);
		}
	}

	private Image background;

	private KodeUI_Dropdown dropdown;

	private ScrollView scrollView;

	private const BindingFlags bindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static FieldInfo m_Value = typeof(TMP_Dropdown).GetField("m_Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	private UIImage arrow;

	private UIText caption;

	private TextItem item;

	private Vector2 minSize;

	private Vector2 preferredSize;

	public Layout Content => scrollView.Content;

	public bool interactable
	{
		get
		{
			return dropdown.interactable;
		}
		set
		{
			dropdown.interactable = value;
		}
	}

	public UIImage Arrow
	{
		get
		{
			return arrow;
		}
		set
		{
			arrow = value;
		}
	}

	public UIText Caption
	{
		get
		{
			return caption;
		}
		set
		{
			caption = value;
			if (caption != null)
			{
				dropdown.captionText = caption.tmpText;
			}
		}
	}

	public TextItem Item
	{
		get
		{
			return item;
		}
		set
		{
			item = value;
			if (item != null)
			{
				item.rectTransform.SetParent(Content.rectTransform, worldPositionStays: true);
			}
		}
	}

	public int layoutPriority => 0;

	public float minWidth => minSize.x;

	public float preferredWidth => preferredSize.x;

	public float flexibleWidth => -1f;

	public float minHeight => minSize.y;

	public float preferredHeight => preferredSize.y;

	public float flexibleHeight => -1f;

	public void CalculateLayoutInputHorizontal()
	{
		float num = LayoutUtility.GetMinSize(caption.rectTransform, 0);
		float num2 = LayoutUtility.GetMinSize(arrow.rectTransform, 0);
		float a = LayoutUtility.GetPreferredSize(caption.rectTransform, 0);
		float num3 = LayoutUtility.GetPreferredSize(arrow.rectTransform, 0);
		Vector2 preferredValues = caption.tmpText.GetPreferredValues();
		minSize.x = num + num2;
		preferredSize.x = Mathf.Max(a, preferredValues.x) + num3;
	}

	public void CalculateLayoutInputVertical()
	{
		float a = LayoutUtility.GetMinSize(caption.rectTransform, 1);
		float b = LayoutUtility.GetMinSize(arrow.rectTransform, 1);
		float a2 = LayoutUtility.GetPreferredSize(caption.rectTransform, 1);
		float b2 = LayoutUtility.GetPreferredSize(arrow.rectTransform, 1);
		Vector2 preferredValues = caption.tmpText.GetPreferredValues();
		minSize.y = Mathf.Max(a, b);
		preferredSize.y = Mathf.Max(Mathf.Max(a2, preferredValues.y), b2);
	}

	public override void CreateUI()
	{
		background = base.gameObject.AddComponent<Image>();
		dropdown = base.gameObject.AddComponent<KodeUI_Dropdown>();
		Add<UIText>(out caption, "Label").Text("D").Alignment(TextAlignmentOptions.Left).Margin(5f, 5f, 6f, 6f)
			.Anchor(AnchorPresets.StretchAll)
			.SizeDelta(0f, 0f)
			.Finish();
		Add<UIImage>(out arrow, "Arrow").Anchor(AnchorPresets.VertStretchRight).X(-15f).Y(0f)
			.PreferredHeight(0f)
			.Pivot(PivotPresets.MiddleCenter)
			.SizeDelta(20f, 0f)
			.Finish();
		Add<ScrollView>(out scrollView, "Template").Horizontal(enable: false).Vertical(enable: true).Anchor(AnchorPresets.HorStretchBottom)
			.Pivot(PivotPresets.TopCenter)
			.SizeDelta(0f, 150f)
			.Add<UIScrollbar>(out var child, "Scrollbar")
			.Direction(Scrollbar.Direction.BottomToTop)
			.Anchor(AnchorPresets.VertStretchRight)
			.SizeDelta(10f, 0f)
			.Finish()
			.Finish();
		scrollView.VerticalScrollbar = child;
		scrollView.Viewport.Pivot(PivotPresets.TopLeft);
		scrollView.Content.Anchor(AnchorPresets.HorStretchTop).Pivot(PivotPresets.TopCenter).Add<TextItem>(out item, "Item")
			.Finish()
			.SizeDelta(0f, item.rectTransform.sizeDelta.y)
			.Finish();
		scrollView.SetActive(active: false);
		dropdown.template = scrollView.rectTransform;
		dropdown.itemText = item.Text.tmpText;
		Caption = caption;
	}

	public override void Style()
	{
		dropdown.colors = base.style.stateColors ?? ColorBlock.defaultColorBlock;
		if (base.style.stateSprites.HasValue)
		{
			dropdown.spriteState = base.style.stateSprites.Value;
		}
		background.sprite = base.style.sprite;
		background.color = base.style.color ?? UnityEngine.Color.white;
		background.type = base.style.type ?? Image.Type.Sliced;
	}

	public UIDropdown Options(List<TMP_Dropdown.OptionData> options)
	{
		dropdown.options = options;
		return this;
	}

	public UIDropdown OnValueChanged(UnityAction<int> action)
	{
		dropdown.onValueChanged.AddListener(action);
		return this;
	}

	public UIDropdown SetValueWithoutNotify(int value)
	{
		value = Mathf.Clamp(value, 0, dropdown.options.Count - 1);
		m_Value.SetValue(dropdown, value);
		dropdown.RefreshShownValue();
		return this;
	}
}
