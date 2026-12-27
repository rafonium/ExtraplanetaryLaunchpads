using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class FlexibleSpace : UIEmpty
{
	public override void CreateUI()
	{
		Layout component = base.rectTransform.parent.GetComponent<Layout>();
		if (component != null)
		{
			if (component.layoutGroup is HorizontalLayoutGroup)
			{
				FlexibleLayout(w: true, h: false);
			}
			else if (component.layoutGroup is VerticalLayoutGroup)
			{
				FlexibleLayout(w: false, h: true);
			}
			else
			{
				Debug.LogError("don't know how to fiex");
			}
		}
	}
}
