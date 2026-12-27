using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class LayoutPanel : Layout
{
	private Image backGround;

	public Image BackGround => backGround;

	public override void CreateUI()
	{
		base.CreateUI();
		Anchor(AnchorPresets.StretchAll).Pivot(PivotPresets.TopLeft);
		base.rectTransform.anchoredPosition = Vector2.zero;
		backGround = base.gameObject.AddComponent<Image>();
	}

	public override void Style()
	{
		base.Style();
		backGround.sprite = base.style.sprite;
		backGround.color = base.style.color ?? UnityEngine.Color.clear;
		backGround.type = base.style.type ?? Image.Type.Sliced;
		if (backGround.sprite == null)
		{
			backGround.enabled = false;
		}
	}

	public LayoutPanel Background(Sprite sprite, Image.Type type = Image.Type.Simple)
	{
		backGround.sprite = sprite;
		backGround.type = type;
		base.style.sprite = sprite;
		return this;
	}

	public LayoutPanel Background(string image)
	{
		ImageLoader.SetupImage(backGround, image);
		base.style.sprite = backGround.sprite;
		return this;
	}

	public LayoutPanel BackgroundColor(Color color)
	{
		backGround.color = color;
		base.style.color = color;
		return this;
	}
}
