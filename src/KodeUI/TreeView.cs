using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KodeUI;

public class TreeView : ScrollView
{
	public class TreeViewToggleEvent : UnityEvent<int, bool>
	{
	}

	public class TreeViewClickedEvent : UnityEvent<int>
	{
	}

	public class TreeItem
	{
		private Func<object, string> getText;

		private Func<object, bool> canOpen;

		private object obj;

		private bool isOpen;

		private int level;

		public object Object => obj;

		public int Level
		{
			get
			{
				return level;
			}
			set
			{
				level = value;
			}
		}

		public string Text => getText(obj);

		public bool CanOpen => canOpen(obj);

		public bool IsOpen
		{
			get
			{
				return isOpen;
			}
			set
			{
				isOpen = value;
			}
		}

		public TreeItem(object obj, Func<object, string> getText, Func<object, bool> canOpen, int level)
		{
			this.obj = obj;
			this.getText = getText;
			this.canOpen = canOpen;
			this.level = level;
		}
	}

	public class TreeItemView : UIObject, IPointerClickHandler, IEventSystemHandler, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
	{
		private Image background;

		private UIToggle toggle;

		private UIText text;

		private TreeItem treeItem;

		private int index;

		private TreeViewToggleEvent onStateChanged = new TreeViewToggleEvent();

		private TreeViewClickedEvent onClick = new TreeViewClickedEvent();

		private ColorBlock colors;

		private bool styleSet;

		private bool pointerInside;

		private bool pressed;

		private bool selected;

		public UIText Text => text;

		public int Index => index;

		public override void CreateUI()
		{
			background = base.gameObject.AddComponent<Image>();
			Add<UIToggle>(out toggle, "ItemToggle").OnValueChanged(onValueChanged).Finish().Add<UIText>(out text, "ItemText")
				.Text("ItemText")
				.Alignment(TextAlignmentOptions.Left)
				.Anchor(AnchorPresets.StretchAll)
				.Pivot(PivotPresets.MiddleLeft)
				.Finish();
			Anchor(AnchorPresets.HorStretchMiddle);
			Pivot(PivotPresets.MiddleCenter);
			Vector2 preferredValues = text.tmpText.GetPreferredValues("Ny");
			SizeDelta(0f, preferredValues.y);
			toggle.Anchor(AnchorPresets.VertStretchLeft).Pivot(PivotPresets.MiddleLeft).SizeDelta(preferredValues.y, 0f);
		}

		public override void Style()
		{
			styleSet = true;
			background.sprite = base.style.sprite;
			background.color = base.style.color ?? UnityEngine.Color.white;
			background.type = base.style.type ?? Image.Type.Sliced;
			colors = (colors = base.style.stateColors ?? ColorBlock.defaultColorBlock);
			SetSelectionState(instant: true);
		}

		private void onValueChanged(bool open)
		{
			if (treeItem.CanOpen)
			{
				treeItem.IsOpen = open;
				onStateChanged.Invoke(index, open);
			}
			else
			{
				toggle.SetIsOnWithoutNotify(on: false);
			}
		}

		public TreeItemView Item(TreeItem item, int index)
		{
			treeItem = item;
			this.index = index;
			int level = item.Level;
			text.Text(item.Text);
			Vector2 preferredValues = text.tmpText.GetPreferredValues("Ny");
			float num = (float)level * preferredValues.y;
			float num2 = num + preferredValues.y;
			text.SizeDelta(0f - num2, 0f).X(num2);
			toggle.X(num);
			toggle.CheckMark.image.enabled = item.IsOpen;
			toggle.Image.enabled = item.CanOpen;
			toggle.SetIsOnWithoutNotify(item.IsOpen);
			pointerInside = false;
			pressed = false;
			selected = false;
			if (styleSet)
			{
				SetSelectionState(instant: true);
			}
			return this;
		}

		public TreeItemView OnStateChanged(UnityAction<int, bool> action)
		{
			onStateChanged.AddListener(action);
			return this;
		}

		public TreeItemView OnClick(UnityAction<int> action)
		{
			onClick.AddListener(action);
			return this;
		}

		public void OnPointerClick(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				onClick.Invoke(index);
			}
		}

		private void SetSelectionState(bool instant)
		{
			Color color = (pointerInside ? ((!pressed) ? colors.highlightedColor : colors.pressedColor) : ((!selected) ? colors.normalColor : colors.selectedColor));
			background.CrossFadeColor(color * colors.colorMultiplier, colors.fadeDuration, ignoreTimeScale: true, useAlpha: true);
		}

		public void OnPointerDown(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				pressed = true;
				SetSelectionState(instant: false);
			}
		}

		public void OnPointerUp(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				pressed = false;
				SetSelectionState(instant: false);
			}
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				pointerInside = true;
				SetSelectionState(instant: false);
			}
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				pointerInside = false;
				SetSelectionState(instant: false);
			}
		}

		public void OnSelect()
		{
			selected = true;
			SetSelectionState(instant: false);
		}

		public void OnDeselect()
		{
			selected = false;
			SetSelectionState(instant: false);
		}
	}

	private List<TreeItem> items;

	private TreeViewToggleEvent onStateChanged = new TreeViewToggleEvent();

	private TreeViewClickedEvent onClick = new TreeViewClickedEvent();

	private TreeItemView selectedItem;

	public override void CreateUI()
	{
		base.CreateUI();
		Horizontal(enable: false).Vertical(enable: true).Horizontal().ChildForceExpand(width: false, height: false)
			.Add<UIScrollbar>(out var child, "Scrollbar")
			.Direction(Scrollbar.Direction.BottomToTop)
			.Anchor(AnchorPresets.VertStretchRight)
			.SizeDelta(15f, -1f)
			.FlexibleLayout(w: false, h: true)
			.Finish();
		base.Viewport.FlexibleLayout(w: true, h: true);
		base.VerticalScrollbar = child;
		base.Content.Vertical().ControlChildSize(width: true, height: true).ChildForceExpand(width: false, height: false)
			.Anchor(AnchorPresets.HorStretchTop)
			.Pivot(PivotPresets.TopCenter)
			.WidthDelta(0f)
			.PreferredSizeFitter(v: true, h: false);
	}

	public override void Style()
	{
		base.Style();
	}

	private void RebuildContent()
	{
		RectTransform rectTransform = base.Content.rectTransform;
		int childCount = rectTransform.childCount;
		int num = 0;
		int i = 0;
		int count = items.Count;
		selectedItem = null;
		while (num < childCount && i < count)
		{
			rectTransform.GetChild(num).GetComponent<TreeItemView>().Item(items[i], i);
			num++;
			i++;
		}
		while (num < childCount)
		{
			UnityEngine.Object.Destroy(rectTransform.GetChild(num++).gameObject);
		}
		for (; i < count; i++)
		{
			base.Content.Add<TreeItemView>().Item(items[i], i).OnStateChanged(delegate(int arg, bool o)
			{
				onStateChanged.Invoke(arg, o);
			})
				.OnClick(delegate(int arg)
				{
					onClick.Invoke(arg);
				})
				.FlexibleLayout(w: true, h: false)
				.Finish();
		}
	}

	public TreeView OnStateChanged(UnityAction<int, bool> action)
	{
		onStateChanged.AddListener(action);
		return this;
	}

	public TreeView OnClick(UnityAction<int> action)
	{
		onClick.AddListener(action);
		return this;
	}

	public TreeView Items(List<TreeItem> items)
	{
		this.items = items;
		RebuildContent();
		return this;
	}

	public TreeView SelectItem(int index)
	{
		RectTransform rectTransform = base.Content.rectTransform;
		int childCount = rectTransform.childCount;
		if (selectedItem != null)
		{
			selectedItem.OnDeselect();
		}
		if (index >= 0 && index < childCount)
		{
			Transform child = rectTransform.GetChild(index);
			selectedItem = child.GetComponent<TreeItemView>();
			selectedItem.OnSelect();
		}
		return this;
	}
}
