using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class Viewport : UIObject
{
	private Image image;

	private Mask mask;

	protected override string GetStylePath(bool isParent = false)
	{
		if (isParent)
		{
			return GetParentStylePath();
		}
		return base.GetStylePath(isParent);
	}

	public override void CreateUI()
	{
		image = base.gameObject.AddComponent<Image>();
		mask = base.gameObject.AddComponent<Mask>();
		mask.showMaskGraphic = false;
	}

	public override void Style()
	{
		image.sprite = base.style.sprite;
		image.color = base.style.color ?? UnityEngine.Color.white;
		image.type = base.style.type ?? Image.Type.Sliced;
	}
}
