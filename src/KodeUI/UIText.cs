using TMPro;
using UnityEngine;

namespace KodeUI;

public class UIText : Layout
{
	public TextMeshProUGUI tmpText { get; private set; }

	public override void CreateUI()
	{
		Pivot(PivotPresets.TopLeft);
		tmpText = base.gameObject.AddComponent<TextMeshProUGUI>();
	}

	public override void Style()
	{
		tmpText.color = base.style.color ?? UnityEngine.Color.white;
		tmpText.fontSize = base.style.fontSize ?? 18f;
		tmpText.alignment = base.style.alignment ?? TextAlignmentOptions.TopLeft;
		tmpText.margin = base.style.margin ?? Vector4.zero;
	}

	public UIText Text(string text)
	{
		tmpText.text = text;
		tmpText.SetLayoutDirty();
		return this;
	}

	public UIText Text(char[] text)
	{
		tmpText.SetCharArray(text);
		tmpText.SetLayoutDirty();
		return this;
	}

	public UIText AutoSize()
	{
		tmpText.autoSizeTextContainer = true;
		return this;
	}

	public UIText IsOverlay()
	{
		tmpText.isOverlay = true;
		return this;
	}

	public UIText Size(float s)
	{
		tmpText.fontSize = s;
		base.style.fontSize = s;
		return this;
	}

	public UIText Alignment(TextAlignmentOptions align)
	{
		tmpText.alignment = align;
		base.style.alignment = align;
		return this;
	}

	public UIText Overflow(TextOverflowModes mode)
	{
		tmpText.overflowMode = mode;
		return this;
	}

	public UIText Margin(Vector4 margin)
	{
		tmpText.margin = margin;
		base.style.margin = margin;
		return this;
	}

	public UIText Margin(float left, float right, float top, float bottom)
	{
		return Margin(new Vector4(left, right, top, bottom));
	}
}
