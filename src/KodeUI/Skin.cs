using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KodeUI;

public class Skin
{
	private Dictionary<string, Style> styles;

	public Style defaultStyle { get; set; }

	public Style this[string name]
	{
		get
		{
			if (!styles.TryGetValue(name, out var value))
			{
				value = defaultStyle;
			}
			if (value == null)
			{
				return new Style();
			}
			return new Style(value);
		}
	}

	public static Skin defaultSkin { get; private set; }

	public static Dictionary<string, Skin> skins { get; private set; }

	public bool ContainsStyle(string name)
	{
		return styles.ContainsKey(name);
	}

	public Skin()
	{
		styles = new Dictionary<string, Style>();
	}

	public Skin(Skin skin)
	{
		defaultStyle = skin.defaultStyle;
		styles = new Dictionary<string, Style>(skin.styles);
	}

	public Skin(ConfigNode node)
	{
		styles = new Dictionary<string, Style>();
		Load(node);
	}

	private void Load(ConfigNode node)
	{
		ConfigNode[] nodes = node.GetNodes("Style");
		foreach (ConfigNode configNode in nodes)
		{
			string value = configNode.GetValue("name");
			if (string.IsNullOrEmpty(value) || value == "default")
			{
				Style style = defaultStyle;
				if (style == null)
				{
					style = new Style();
				}
				style.Load(node);
				defaultStyle = style;
			}
			else
			{
				styles[value] = new Style(configNode);
			}
		}
	}

	public static Skin GetSkin(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		skins.TryGetValue(name, out var value);
		Debug.Log($"[Skin] GetSkin {name} {value}");
		return value;
	}

	public static IEnumerator LoadSkins()
	{
		skins = new Dictionary<string, Skin>();
		GameDatabase instance = GameDatabase.Instance;
		ConfigNode[] node_list = instance.GetConfigNodes("KodeUI_Skin");
		defaultSkin = new Skin();
		foreach (ConfigNode configNode in node_list)
		{
			string value = configNode.GetValue("name");
			if (string.IsNullOrEmpty(value) || value == "default")
			{
				Skin skin = defaultSkin;
				skin.Load(configNode);
			}
			else
			{
				Skin skin = new Skin(configNode);
				skins[value] = skin;
			}
			yield return null;
		}
	}
}
