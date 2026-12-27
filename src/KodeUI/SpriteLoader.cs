using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KodeUI;

public class SpriteLoader
{
	private static Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

	public static Sprite GetSprite(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		sprites.TryGetValue(name, out var value);
		Debug.Log($"[SpriteLoader] GetSprite {name} {value}");
		if (value == null)
		{
			return null;
		}
		return Object.Instantiate(value);
	}

	public static IEnumerator LoadSprites()
	{
		GameDatabase dbase = GameDatabase.Instance;
		ConfigNode[] node_list = dbase.GetConfigNodes("KodeUI_Sprite");
		foreach (ConfigNode configNode in node_list)
		{
			string value = configNode.GetValue("name");
			if (string.IsNullOrEmpty(value))
			{
				Debug.Log("[KodeUI.SpriteLoader] skipping unnamed sprite");
				continue;
			}
			string value2 = configNode.GetValue("textureUrl");
			Texture2D texture = dbase.GetTexture(value2, asNormalMap: false);
			if (texture == null)
			{
				Debug.LogFormat("[KodeUI.SpriteLoader] error loading texture {0}", value2);
				continue;
			}
			Rect value3 = new Rect(0f, 0f, texture.width, texture.height);
			configNode.TryGetValue("rect", ref value3);
			Vector2 value4 = new Vector2(0.5f, 0.5f);
			configNode.TryGetValue("pivot", ref value4);
			float value5 = 100f;
			configNode.TryGetValue("pixelsPerUnit", ref value5);
			uint value6 = 0u;
			configNode.TryGetValue("extrude", ref value6);
			string value7 = "";
			SpriteMeshType defaultValue = SpriteMeshType.Tight;
			configNode.TryGetValue("type", ref value7);
			defaultValue = value7.ToEnum(defaultValue);
			Vector4 value8 = Vector4.zero;
			configNode.TryGetValue("border", ref value8);
			Debug.LogFormat("[KodeUI.SpriteLoader] {0}: {1} {2} {3} {4} {5} {6} {7}", value, value2, value3, value4, value5, value6, defaultValue, value8);
			sprites[value] = Sprite.Create(texture, value3, value4, value5, value6, defaultValue, value8);
			yield return null;
		}
	}
}
