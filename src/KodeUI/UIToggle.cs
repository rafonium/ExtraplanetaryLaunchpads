using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KodeUI;

public class UIToggle : UIObject
{
	protected UIImage checkMark;

	protected Image image;

	protected Toggle toggle;

	public UIImage CheckMark => checkMark;

	public Image Image => image;

	public bool interactable
	{
		get
		{
			return toggle.interactable;
		}
		set
		{
			toggle.interactable = value;
		}
	}

	public bool isOn
	{
		get
		{
			return toggle.isOn;
		}
		set
		{
			toggle.isOn = value;
		}
	}

	public override void CreateUI()
	{
		Pivot(PivotPresets.MiddleCenter);
		toggle = base.gameObject.AddComponent<Toggle>();
		image = base.gameObject.AddComponent<Image>();
		toggle.targetGraphic = image;
		Add<UIImage>(out checkMark, "CheckMark").Anchor(AnchorPresets.StretchAll).Pivot(PivotPresets.MiddleCenter).SizeDelta(0f, 0f)
			.Finish();
		toggle.graphic = checkMark.image;
	}

	public UIToggle OnValueChanged(UnityAction<bool> action)
	{
		toggle.onValueChanged.AddListener(action);
		return this;
	}

	public override void Style()
	{
		image.sprite = base.style.sprite;
		image.color = base.style.color ?? UnityEngine.Color.white;
		image.type = base.style.type ?? Image.Type.Sliced;
		toggle.colors = base.style.stateColors ?? ColorBlock.defaultColorBlock;
		toggle.transition = base.style.transition ?? Selectable.Transition.ColorTint;
		if (base.style.stateSprites.HasValue)
		{
			toggle.spriteState = base.style.stateSprites.Value;
		}
	}

	public UIToggle SetIsOnWithoutNotify(bool on)
	{
		toggle.SetIsOnWithoutNotify(on);
		return this;
	}

	public UIToggle Group(ToggleGroup group)
	{
		toggle.group = group;
		return this;
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		toggle.OnPointerClick(eventData);
	}
}
