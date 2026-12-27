using UnityEngine;

namespace KodeUI;

public class UIKit
{
	public interface IListObject
	{
		int Count { get; }

		RectTransform RectTransform { get; }

		void Create(int index);

		void Update(GameObject obj, int index);
	}

	public static T CreateUI<T>(RectTransform rectTransform, string id) where T : UIObject
	{
		GameObject gameObject = new GameObject(id, typeof(RectTransform));
		gameObject.layer = rectTransform.gameObject.layer;
		gameObject.transform.SetParent(rectTransform, worldPositionStays: true);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		T val = gameObject.AddComponent<T>();
		component.anchoredPosition3D = Vector3.zero;
		val.SetupStyle();
		val.CreateUI();
		return val;
	}

	public static void UpdateListContent(IListObject listObject)
	{
		RectTransform rectTransform = listObject.RectTransform;
		int childCount = rectTransform.childCount;
		int num = 0;
		int count = listObject.Count;
		int num2 = 0;
		while (num < childCount && num2 < count)
		{
			GameObject gameObject = rectTransform.GetChild(num++).gameObject;
			listObject.Update(gameObject, num2++);
		}
		while (num < childCount)
		{
			Object.Destroy(rectTransform.GetChild(num++).gameObject);
		}
		while (num2 < count)
		{
			listObject.Create(num2++);
		}
	}
}
