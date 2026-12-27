using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class UIScrollbar : UIObject
{
	private Image image;

	private UIEmpty slidingArea;

	private UIImage handle;

	public Scrollbar scrollbar { get; private set; }

	public bool interactable
	{
		get
		{
			return scrollbar.interactable;
		}
		set
		{
			scrollbar.interactable = value;
		}
	}

	public override void CreateUI()
	{
		image = base.gameObject.AddComponent<Image>();
		scrollbar = base.gameObject.AddComponent<Scrollbar>();
		Add<UIEmpty>(out slidingArea, "Sliding Area").Anchor(AnchorPresets.StretchAll).SizeDelta(0f, 0f).Add<UIImage>(out handle, "Handle")
			.Type(Image.Type.Sliced)
			.Anchor(AnchorPresets.StretchAll)
			.SizeDelta(0f, 0f)
			.Finish()
			.Finish();
		scrollbar.handleRect = handle.rectTransform;
	}

	public override void Style()
	{
		scrollbar.colors = base.style.stateColors ?? ColorBlock.defaultColorBlock;
		scrollbar.transition = base.style.transition ?? Selectable.Transition.ColorTint;
		if (base.style.stateSprites.HasValue)
		{
			scrollbar.spriteState = base.style.stateSprites.Value;
		}
		image.sprite = base.style.sprite;
		image.color = base.style.color ?? UnityEngine.Color.white;
		image.type = base.style.type ?? Image.Type.Sliced;
	}

	public UIScrollbar Direction(Scrollbar.Direction direction)
	{
		scrollbar.direction = direction;
		return this;
	}
}
