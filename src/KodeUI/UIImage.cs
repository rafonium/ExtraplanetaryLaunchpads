using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class UIImage : UIObject
{
	public Image image { get; private set; }

	public override void CreateUI()
	{
		Pivot(PivotPresets.TopLeft);
		image = base.gameObject.AddComponent<Image>();
	}

	public override void Style()
	{
		image.sprite = base.style.sprite;
		image.color = base.style.color ?? UnityEngine.Color.white;
		image.type = base.style.type ?? UnityEngine.UI.Image.Type.Sliced;
	}

	public UIImage Image(Sprite sprite)
	{
		base.style.sprite = sprite;
		image.sprite = sprite;
		return this;
	}

	public UIImage Type(Image.Type type)
	{
		image.type = type;
		return this;
	}
}
