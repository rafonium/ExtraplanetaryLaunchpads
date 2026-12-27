using TMPro;
using UnityEngine.UI;

namespace KodeUI;

public class VertiLinkLayoutGroup : VerticalLayoutGroup
{
	public override void CalculateLayoutInputVertical()
	{
		LayoutGroup[] componentsInChildren = GetComponentsInChildren<LayoutGroup>();
		TextMeshProUGUI[] componentsInChildren2 = GetComponentsInChildren<TextMeshProUGUI>();
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			if (componentsInChildren2[i].overflowMode == TextOverflowModes.Linked && !componentsInChildren2[i].isLinkedTextComponent)
			{
				TextMeshProUGUI textMeshProUGUI = componentsInChildren2[i];
				while ((bool)textMeshProUGUI)
				{
					textMeshProUGUI.Rebuild(CanvasUpdate.PreRender);
					textMeshProUGUI = textMeshProUGUI.linkedTextComponent as TextMeshProUGUI;
				}
			}
		}
		foreach (LayoutGroup layoutGroup in componentsInChildren)
		{
			if (!(layoutGroup == this))
			{
				layoutGroup.CalculateLayoutInputVertical();
			}
		}
		base.CalculateLayoutInputVertical();
	}
}
