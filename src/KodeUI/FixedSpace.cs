using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class FixedSpace : UIEmpty
{
	private bool horizontal;

	public override void CreateUI()
	{
		base.CreateUI();
		Layout component = base.rectTransform.parent.GetComponent<Layout>();
		if (component != null)
		{
			if (component.layoutGroup is HorizontalLayoutGroup)
			{
				horizontal = true;
			}
			else if (component.layoutGroup is VerticalLayoutGroup)
			{
				horizontal = false;
			}
			else
			{
				Debug.LogError("don't know how to fiex");
			}
		}
	}

	public FixedSpace Size(float size)
	{
		if (horizontal)
		{
			PreferredWidth(size);
		}
		else
		{
			PreferredHeight(size);
		}
		return this;
	}
}
