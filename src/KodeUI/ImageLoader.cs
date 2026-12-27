using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class ImageLoader
{
	private class ImageData
	{
		public Image.Type type;

		public string sprite;
	}

	private static Dictionary<string, ImageData> images = new Dictionary<string, ImageData>();

	public static void SetupImage(Image image, string name)
	{
		ImageData value = null;
		if (images.TryGetValue(name, out value))
		{
			Sprite sprite = SpriteLoader.GetSprite(value.sprite);
			if (sprite == null)
			{
				Debug.LogFormat("[KodeUI.ImageLoader] sprite not found:{0}", value.sprite);
			}
			image.sprite = sprite;
			image.type = value.type;
		}
	}

	public static IEnumerator LoadImages()
	{
		GameDatabase instance = GameDatabase.Instance;
		ConfigNode[] node_list = instance.GetConfigNodes("KodeUI_Image");
		foreach (ConfigNode configNode in node_list)
		{
			string value = configNode.GetValue("name");
			if (string.IsNullOrEmpty(value))
			{
				Debug.Log("[KodeUI.ImageLoader] skipping unnamed image");
				continue;
			}
			string value2 = configNode.GetValue("sprite");
			string value3 = "";
			Image.Type defaultValue = Image.Type.Simple;
			configNode.TryGetValue("type", ref value3);
			defaultValue = value3.ToEnum(defaultValue);
			Debug.LogFormat("[KodeUI.ImageLoader] {0}: {1} {2}", value, value2, defaultValue);
			ImageData imageData = new ImageData();
			imageData.sprite = value2;
			imageData.type = defaultValue;
			images[value] = imageData;
			yield return null;
		}
	}
}
