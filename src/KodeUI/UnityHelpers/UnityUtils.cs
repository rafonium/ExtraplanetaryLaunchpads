using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnityHelpers;

public class UnityUtils
{
	public static List<SpriteRenderer> GetSpriteRenderersUnderScreenPoint(Vector2 point)
	{
		List<SpriteRenderer> list = new List<RaycastHit2D>(Physics2D.GetRayIntersectionAll(Camera.main.ScreenPointToRay(point), float.PositiveInfinity)).ConvertAll((RaycastHit2D hit) => hit.transform.gameObject.GetComponent<SpriteRenderer>());
		list.RemoveAll((SpriteRenderer r) => r == null);
		Dictionary<int, List<SpriteRenderer>> layers = new Dictionary<int, List<SpriteRenderer>>();
		list.ForEach(delegate(SpriteRenderer r)
		{
			if (!layers.ContainsKey(r.sortingLayerID))
			{
				layers[r.sortingLayerID] = new List<SpriteRenderer>();
			}
			layers[r.sortingLayerID].Add(r);
		});
		List<SpriteRenderer> sortedRenderers = new List<SpriteRenderer>();
		List<int> list2 = new List<int>(layers.Keys);
		list2.Sort((int a, int b) => b - a);
		list2.ForEach(delegate(int key)
		{
			layers[key].Sort((SpriteRenderer a, SpriteRenderer b) => b.sortingOrder - a.sortingOrder);
		});
		list2.ForEach(delegate(int key)
		{
			sortedRenderers.AddRange(layers[key]);
		});
		return sortedRenderers;
	}

	public static GameObject GetObjectUnderScreenPoint(Vector2 screenPos)
	{
		List<SpriteRenderer> spriteRenderersUnderScreenPoint = GetSpriteRenderersUnderScreenPoint(screenPos);
		if (spriteRenderersUnderScreenPoint.Count == 0)
		{
			return null;
		}
		return spriteRenderersUnderScreenPoint[0].gameObject;
	}

	public static Texture2D MakeTexture2D(int width, int height, Color col)
	{
		Color[] array = new Color[width * height];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = col;
		}
		Texture2D texture2D = new Texture2D(width, height);
		texture2D.SetPixels(array);
		texture2D.Apply();
		return texture2D;
	}

	public static Component CopyComponent(Component original, GameObject destination, Type ignoreAttribute, List<Type> illegalDeclaringTypes)
	{
		Type type = original.GetType();
		Component component = destination.AddComponent(type);
		FieldInfo[] fields = type.GetFields();
		foreach (FieldInfo fieldInfo in fields)
		{
			if (!illegalDeclaringTypes.Contains(fieldInfo.DeclaringType))
			{
				fieldInfo.SetValue(component, fieldInfo.GetValue(original));
			}
		}
		PropertyInfo[] properties = type.GetProperties();
		foreach (PropertyInfo propertyInfo in properties)
		{
			if (!(propertyInfo == null) && propertyInfo.CanWrite && !Attribute.IsDefined(propertyInfo, ignoreAttribute) && !illegalDeclaringTypes.Contains(propertyInfo.DeclaringType))
			{
				propertyInfo.SetValue(component, propertyInfo.GetValue(original, null), null);
			}
		}
		return component;
	}

	public static T Instantiate<T>() where T : Component
	{
		return new GameObject(typeof(T).Name).AddComponent<T>();
	}

	public static T Instantiate<T>(GameObject prefab) where T : Component
	{
		return Instantiate(prefab).GetComponent<T>();
	}

	public static T Load<T>(string resourcePath) where T : Component
	{
		return Instantiate((GameObject)Resources.Load(resourcePath)).GetComponent<T>();
	}

	public static GameObject Load(string resourcePath)
	{
		return Instantiate((GameObject)Resources.Load(resourcePath));
	}

	public static void Log(string message, params object[] args)
	{
		Debug.Log(string.Format(message, args));
	}

	public static void LogError(string message, params object[] args)
	{
		Debug.LogError(string.Format(message, args));
	}

	public static GameObject Instantiate(GameObject prefab)
	{
		return UnityEngine.Object.Instantiate(prefab);
	}

	public static float Wrap(float value, int lower, int upper)
	{
		float num = upper - lower;
		float num2 = (float)Math.Floor((value - (float)lower) / num);
		return value - num2 * num;
	}

	public static List<T> FindAllComponentsOrInterfaces<T>()
	{
		return UnityEngine.Object.FindObjectsOfType<Component>().OfType<T>().ToList();
	}
}
