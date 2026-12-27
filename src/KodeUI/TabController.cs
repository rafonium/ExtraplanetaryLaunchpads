using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KodeUI;

public class TabController : LayoutPanel
{
	public interface ITabItem
	{
		string TabName { get; }

		bool TabEnabled { get; }

		void SetTabVisible(bool visible);
	}

	private class TabItemList : List<ITabItem>, UIKit.IListObject
	{
		private ToggleGroup group;

		public Layout Content { get; set; }

		public RectTransform RectTransform => Content.rectTransform;

		public void Create(int index)
		{
			Content.Add<TabItemView>().Group(group).Item(base[index])
				.Finish();
		}

		public void Update(GameObject obj, int index)
		{
			obj.GetComponent<TabItemView>().Item(base[index]);
		}

		public void Select(int index)
		{
			if (index >= 0 && index < base.Count)
			{
				group.SetAllTogglesOff();
				Content.rectTransform.GetChild(index).GetComponent<TabItemView>().Select();
			}
		}

		public TabItemList(ToggleGroup group)
		{
			this.group = group;
		}
	}

	private class TabItemView : UIObject, ILayoutElement
	{
		private Toggle toggle;

		private Image image;

		private ITabItem item;

		private UIText text;

		private UIImage selected;

		private Vector2 minSize;

		private Vector2 preferredSize;

		public int layoutPriority => 0;

		public float minWidth => minSize.x;

		public float preferredWidth => preferredSize.x;

		public float flexibleWidth => -1f;

		public float minHeight => minSize.y;

		public float preferredHeight => preferredSize.y;

		public float flexibleHeight => -1f;

		public override void CreateUI()
		{
			image = base.gameObject.AddComponent<Image>();
			toggle = base.gameObject.AddComponent<Toggle>();
			toggle.onValueChanged.AddListener(onValueChanged);
			Add<UIImage>(out selected, "Selected").Anchor(AnchorPresets.StretchAll).Pivot(PivotPresets.MiddleCenter).SizeDelta(0f, 0f)
				.Finish()
				.Add<UIText>(out text, "Label")
				.Alignment(TextAlignmentOptions.Center)
				.Anchor(AnchorPresets.StretchAll)
				.Pivot(PivotPresets.MiddleCenter)
				.SizeDelta(0f, 0f)
				.BlocksRaycasts(state: false)
				.Finish();
			Anchor(AnchorPresets.HorStretchMiddle);
			Pivot(PivotPresets.MiddleCenter);
			SizeDelta(0f, text.tmpText.GetPreferredValues().y);
		}

		public override void Style()
		{
			image.sprite = base.style.sprite;
			image.color = base.style.color ?? UnityEngine.Color.white;
			image.type = base.style.type ?? Image.Type.Sliced;
		}

		private void onValueChanged(bool on)
		{
			item.SetTabVisible(on);
			image.enabled = !on;
			selected.SetActive(on);
		}

		public TabItemView Item(ITabItem item)
		{
			this.item = item;
			text.Text(item.TabName);
			UpdateTabState();
			return this;
		}

		public TabItemView OnValueChanged(UnityAction<bool> action)
		{
			toggle.onValueChanged.AddListener(action);
			return this;
		}

		public TabItemView UpdateTabState()
		{
			toggle.interactable = item.TabEnabled;
			if (!item.TabEnabled)
			{
				item.SetTabVisible(visible: false);
			}
			return this;
		}

		public TabItemView Group(ToggleGroup group)
		{
			toggle.group = group;
			return this;
		}

		public TabItemView Select()
		{
			toggle.isOn = true;
			return this;
		}

		public void CalculateLayoutInputHorizontal()
		{
			minSize = Vector2.zero;
			Vector2 preferredValues = text.tmpText.GetPreferredValues();
			preferredSize = preferredValues;
		}

		public void CalculateLayoutInputVertical()
		{
		}
	}

	private TabItemList items;

	public int TabCount => items.Count;

	public override void CreateUI()
	{
		base.CreateUI();
		ToggleGroup(out var toggleGroup);
		items = new TabItemList(toggleGroup);
		items.Content = this;
	}

	public override void Style()
	{
		base.Style();
	}

	public TabController Items(List<ITabItem> items)
	{
		this.items.Clear();
		this.items.AddRange(items);
		UIKit.UpdateListContent(this.items);
		return this;
	}

	public TabController UpdateTabStates()
	{
		int childCount = base.transform.childCount;
		while (childCount-- > 0)
		{
			base.transform.GetChild(childCount).GetComponent<TabItemView>().UpdateTabState();
		}
		return this;
	}

	public TabController SelectTab(int index)
	{
		items.Select(index);
		return this;
	}
}
