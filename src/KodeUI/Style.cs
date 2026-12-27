using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class Style
{
	public ColorBlock? stateColors { get; set; }

	public Color? color { get; set; }

	public Sprite sprite { get; set; }

	public SpriteState? stateSprites { get; set; }

	public Selectable.Transition? transition { get; set; }

	public Image.Type? type { get; set; }

	public float? fontSize { get; set; }

	public TextAlignmentOptions? alignment { get; set; }

	public Vector4? margin { get; set; }

	public RectOffset padding { get; set; }

	public float? spacing { get; set; }

	private static Vector4? ParseVector4(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return null;
		}
		if (!ParseExtensions.TryParseVector4(str, out var result))
		{
			return null;
		}
		return result;
	}

	private static RectOffset ParseRectOffset(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return null;
		}
		if (!ParseExtensions.TryParseVector4(str, out var result))
		{
			return null;
		}
		return new RectOffset((int)result.x, (int)result.y, (int)result.z, (int)result.w);
	}

	private static Color? ParseColor(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return null;
		}
		if (!ParseExtensions.TryParseColor(str, out var result) && !ColorUtility.TryParseHtmlString(str, out result))
		{
			return null;
		}
		return result;
	}

	private static float? ParseFloat(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return null;
		}
		float.TryParse(str, out var result);
		return result;
	}

	private static ColorBlock? ParseColorBlock(ConfigNode node)
	{
		if (node == null)
		{
			return null;
		}
		ColorBlock defaultColorBlock = ColorBlock.defaultColorBlock;
		Color? color = ParseColor(node.GetValue("normalColor"));
		if (color.HasValue)
		{
			Color valueOrDefault = color.GetValueOrDefault();
			defaultColorBlock.normalColor = valueOrDefault;
		}
		color = ParseColor(node.GetValue("highlightedColor"));
		if (color.HasValue)
		{
			Color valueOrDefault2 = color.GetValueOrDefault();
			defaultColorBlock.highlightedColor = valueOrDefault2;
		}
		color = ParseColor(node.GetValue("pressedColor"));
		if (color.HasValue)
		{
			Color valueOrDefault3 = color.GetValueOrDefault();
			defaultColorBlock.pressedColor = valueOrDefault3;
		}
		color = ParseColor(node.GetValue("selectedColor"));
		if (color.HasValue)
		{
			Color valueOrDefault4 = color.GetValueOrDefault();
			defaultColorBlock.selectedColor = valueOrDefault4;
		}
		color = ParseColor(node.GetValue("disabledColor"));
		if (color.HasValue)
		{
			Color valueOrDefault5 = color.GetValueOrDefault();
			defaultColorBlock.disabledColor = valueOrDefault5;
		}
		float? num = ParseFloat(node.GetValue("colorMultiplier"));
		if (num.HasValue)
		{
			float valueOrDefault6 = num.GetValueOrDefault();
			defaultColorBlock.colorMultiplier = valueOrDefault6;
		}
		num = ParseFloat(node.GetValue("fadeDuration"));
		if (num.HasValue)
		{
			float valueOrDefault7 = num.GetValueOrDefault();
			defaultColorBlock.fadeDuration = valueOrDefault7;
		}
		return defaultColorBlock;
	}

	private static SpriteState? ParseSpriteState(ConfigNode node)
	{
		if (node == null)
		{
			return null;
		}
		SpriteState value = default(SpriteState);
		Sprite sprite = SpriteLoader.GetSprite(node.GetValue("highlightedSprite"));
		if ((object)sprite != null)
		{
			value.highlightedSprite = sprite;
		}
		Sprite sprite2 = SpriteLoader.GetSprite(node.GetValue("pressedSprite"));
		if ((object)sprite2 != null)
		{
			value.pressedSprite = sprite2;
		}
		Sprite sprite3 = SpriteLoader.GetSprite(node.GetValue("selectedSprite"));
		if ((object)sprite3 != null)
		{
			value.selectedSprite = sprite3;
		}
		Sprite sprite4 = SpriteLoader.GetSprite(node.GetValue("disabledSprite"));
		if ((object)sprite4 != null)
		{
			value.disabledSprite = sprite4;
		}
		return value;
	}

	private static TextAlignmentOptions? ParseAlignment(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return null;
		}
		TextAlignmentOptions defaultValue = TextAlignmentOptions.TopLeft;
		return str.ToEnum(defaultValue);
	}

	private static Selectable.Transition? ParseTransition(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return null;
		}
		Selectable.Transition defaultValue = Selectable.Transition.ColorTint;
		return str.ToEnum(defaultValue);
	}

	private static Image.Type? ParseImageType(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return null;
		}
		Image.Type defaultValue = Image.Type.Simple;
		return str.ToEnum(defaultValue);
	}

	public Style()
	{
		stateColors = ColorBlock.defaultColorBlock;
		color = Color.white;
		transition = Selectable.Transition.ColorTint;
	}

	public Style(ConfigNode node)
	{
		Load(node);
	}

	public Style(Style style)
	{
		stateColors = style.stateColors;
		color = style.color;
		sprite = style.sprite;
		stateSprites = style.stateSprites;
		transition = style.transition;
		type = style.type;
		fontSize = style.fontSize;
		alignment = style.alignment;
		margin = style.margin;
		padding = style.padding;
		spacing = style.spacing;
	}

	public Style Merge(Style overrideStyle)
	{
		ColorBlock? colorBlock = overrideStyle.stateColors;
		if (colorBlock.HasValue)
		{
			ColorBlock valueOrDefault = colorBlock.GetValueOrDefault();
			stateColors = valueOrDefault;
		}
		Color? color = overrideStyle.color;
		if (color.HasValue)
		{
			Color valueOrDefault2 = color.GetValueOrDefault();
			this.color = valueOrDefault2;
		}
		Sprite sprite = overrideStyle.sprite;
		if ((object)sprite != null)
		{
			this.sprite = sprite;
		}
		SpriteState? spriteState = overrideStyle.stateSprites;
		if (spriteState.HasValue)
		{
			SpriteState valueOrDefault3 = spriteState.GetValueOrDefault();
			stateSprites = valueOrDefault3;
		}
		Selectable.Transition? transition = overrideStyle.transition;
		if (transition.HasValue)
		{
			Selectable.Transition valueOrDefault4 = transition.GetValueOrDefault();
			this.transition = valueOrDefault4;
		}
		Image.Type? type = overrideStyle.type;
		if (type.HasValue)
		{
			Image.Type valueOrDefault5 = type.GetValueOrDefault();
			this.type = valueOrDefault5;
		}
		float? num = overrideStyle.fontSize;
		if (num.HasValue)
		{
			float valueOrDefault6 = num.GetValueOrDefault();
			fontSize = valueOrDefault6;
		}
		TextAlignmentOptions? textAlignmentOptions = overrideStyle.alignment;
		if (textAlignmentOptions.HasValue)
		{
			TextAlignmentOptions valueOrDefault7 = textAlignmentOptions.GetValueOrDefault();
			alignment = valueOrDefault7;
		}
		Vector4? vector = overrideStyle.margin;
		if (vector.HasValue)
		{
			Vector4 valueOrDefault8 = vector.GetValueOrDefault();
			margin = valueOrDefault8;
		}
		RectOffset rectOffset = overrideStyle.padding;
		if (rectOffset != null)
		{
			padding = rectOffset;
		}
		num = overrideStyle.spacing;
		if (num.HasValue)
		{
			float valueOrDefault9 = num.GetValueOrDefault();
			spacing = valueOrDefault9;
		}
		return this;
	}

	public void Load(ConfigNode node)
	{
		ColorBlock? colorBlock = ParseColorBlock(node.GetNode("stateColors"));
		if (colorBlock.HasValue)
		{
			ColorBlock valueOrDefault = colorBlock.GetValueOrDefault();
			stateColors = valueOrDefault;
		}
		Color? color = ParseColor(node.GetValue("color"));
		if (color.HasValue)
		{
			Color valueOrDefault2 = color.GetValueOrDefault();
			this.color = valueOrDefault2;
		}
		Sprite sprite = SpriteLoader.GetSprite(node.GetValue("sprite"));
		if ((object)sprite != null)
		{
			this.sprite = sprite;
		}
		SpriteState? spriteState = ParseSpriteState(node.GetNode("stateSprites"));
		if (spriteState.HasValue)
		{
			SpriteState valueOrDefault3 = spriteState.GetValueOrDefault();
			stateSprites = valueOrDefault3;
		}
		Selectable.Transition? transition = ParseTransition(node.GetValue("transition"));
		if (transition.HasValue)
		{
			Selectable.Transition valueOrDefault4 = transition.GetValueOrDefault();
			this.transition = valueOrDefault4;
		}
		Image.Type? type = ParseImageType(node.GetValue("type"));
		if (type.HasValue)
		{
			Image.Type valueOrDefault5 = type.GetValueOrDefault();
			this.type = valueOrDefault5;
		}
		float? num = ParseFloat(node.GetValue("fontSize"));
		if (num.HasValue)
		{
			float valueOrDefault6 = num.GetValueOrDefault();
			fontSize = valueOrDefault6;
		}
		TextAlignmentOptions? textAlignmentOptions = ParseAlignment(node.GetValue("alignment"));
		if (textAlignmentOptions.HasValue)
		{
			TextAlignmentOptions valueOrDefault7 = textAlignmentOptions.GetValueOrDefault();
			alignment = valueOrDefault7;
		}
		Vector4? vector = ParseVector4(node.GetValue("margin"));
		if (vector.HasValue)
		{
			Vector4 valueOrDefault8 = vector.GetValueOrDefault();
			margin = valueOrDefault8;
		}
		RectOffset rectOffset = ParseRectOffset(node.GetValue("padding"));
		if (rectOffset != null)
		{
			padding = rectOffset;
		}
		num = ParseFloat(node.GetValue("spacing"));
		if (num.HasValue)
		{
			float valueOrDefault9 = num.GetValueOrDefault();
			spacing = valueOrDefault9;
		}
	}
}
