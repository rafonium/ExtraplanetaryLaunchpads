using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KodeUI;

public class UISlider : UIObject
{
	private UIImage background;

	private UIImage fill;

	private UIEmpty fillArea;

	private UIImage handle;

	private UIEmpty handleArea;

	public Slider slider { get; private set; }

	public bool interactable
	{
		get
		{
			return slider.interactable;
		}
		set
		{
			slider.interactable = value;
		}
	}

	public UIImage Background => background;

	public UIImage Fill => fill;

	public UIImage Handle => handle;

	public override void CreateUI()
	{
		slider = base.gameObject.AddComponent<Slider>();
		Vector2 min = new Vector2(0f, 0.25f);
		Vector2 max = new Vector2(1f, 0.75f);
		Add<UIImage>(out background, "Background").Type(Image.Type.Sliced).Anchor(min, max).SizeDelta(0f, 0f)
			.Finish();
		Add<UIEmpty>(out fillArea, "Fill Area").Anchor(min, max).SizeDelta(-20f, 0f).X(-5f)
			.Y(0f)
			.Pivot(PivotPresets.MiddleCenter)
			.Add<UIImage>(out fill, "Fill")
			.Type(Image.Type.Sliced)
			.SizeDelta(10f, 0f)
			.Pivot(PivotPresets.MiddleCenter)
			.Finish()
			.Finish();
		Add<UIEmpty>(out handleArea, "Handle Area").Anchor(AnchorPresets.StretchAll).SizeDelta(-20f, 0f).Add<UIImage>(out handle, "Handle")
			.SizeDelta(20f, 0f)
			.Pivot(PivotPresets.MiddleCenter)
			.Finish()
			.Finish();
		slider.handleRect = handle.rectTransform;
		slider.fillRect = fill.rectTransform;
	}

	public override void Style()
	{
		slider.colors = base.style.stateColors ?? ColorBlock.defaultColorBlock;
		slider.transition = base.style.transition ?? Selectable.Transition.ColorTint;
		if (base.style.stateSprites.HasValue)
		{
			slider.spriteState = base.style.stateSprites.Value;
		}
	}

	public UISlider Direction(Slider.Direction direction)
	{
		slider.direction = direction;
		return this;
	}

	public UISlider ShowHandle(bool enabled)
	{
		handle.SetActive(enabled);
		if (enabled)
		{
			float x = handle.rectTransform.sizeDelta.x;
			fillArea.X((0f - x) / 4f).WidthDelta(0f - x);
			fill.WidthDelta(x / 2f);
		}
		else
		{
			fillArea.X(0f).WidthDelta(0f);
			fill.WidthDelta(0f);
		}
		return this;
	}

	public UISlider OnValueChanged(UnityAction<float> action)
	{
		slider.onValueChanged.AddListener(action);
		return this;
	}
}
