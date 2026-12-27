using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KodeUI;

public class UIButton : LayoutAnchor
{
	private Layout content;

	private UIText childText;

	private UIImage childImage;

	protected Button button;

	private Image image;

	public Layout Content => content;

	public UIText ChildText => childText;

	public UIImage ChildImage => childImage;

	public bool interactable
	{
		get
		{
			return button.interactable;
		}
		set
		{
			button.interactable = value;
		}
	}

	public override void CreateUI()
	{
		base.CreateUI();
		DoPreferredWidth(enable: true).DoPreferredHeight(enable: true).DoMinWidth(enable: true).DoMinHeight(enable: true)
			.Add<Layout>(out content)
			.Horizontal()
			.Padding(3)
			.ChildForceExpand(width: false, height: false)
			.ControlChildSize(width: true, height: true)
			.Anchor(AnchorPresets.StretchAll)
			.SizeDelta(0f, 0f)
			.Finish();
		image = base.gameObject.AddComponent<Image>();
		button = base.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
	}

	public override void Style()
	{
		button.transition = base.style.transition ?? Selectable.Transition.ColorTint;
		if (base.style.stateSprites.HasValue)
		{
			button.spriteState = base.style.stateSprites.Value;
		}
		button.colors = base.style.stateColors ?? ColorBlock.defaultColorBlock;
		image.sprite = base.style.sprite;
		image.color = base.style.color ?? UnityEngine.Color.white;
		image.type = base.style.type ?? UnityEngine.UI.Image.Type.Sliced;
	}

	public UIButton Text(string text)
	{
		if (childText == null)
		{
			content.Add<UIText>(out childText, "ButtonText").Text(text).Alignment(TextAlignmentOptions.Center)
				.Anchor(AnchorPresets.StretchAll)
				.SizeDelta(0f, 0f)
				.FlexibleLayout(w: true, h: true)
				.Finish();
		}
		else
		{
			childText.Text(text);
		}
		return this;
	}

	public UIButton Image(Sprite sprite)
	{
		if (childImage == null)
		{
			content.Add<UIImage>(out childImage, "ButtonImage").Image(sprite).Anchor(AnchorPresets.StretchAll)
				.SizeDelta(0f, 0f)
				.FlexibleLayout(w: true, h: true)
				.Finish();
		}
		else
		{
			childImage.Image(sprite);
		}
		return this;
	}

	public UIButton OnClick(UnityAction action)
	{
		button.onClick.AddListener(action);
		return this;
	}
}
