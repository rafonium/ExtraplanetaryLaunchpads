using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class LayoutDebug : MonoBehaviour
{
	public float minWidth { get; private set; }

	public ILayoutElement minWidthSource { get; private set; }

	public float preferredWidth { get; private set; }

	public ILayoutElement preferredWidthSource { get; private set; }

	public float flexibleWidth { get; private set; }

	public ILayoutElement flexibleWidthSource { get; private set; }

	public float minHeight { get; private set; }

	public ILayoutElement minHeightSource { get; private set; }

	public float preferredHeight { get; private set; }

	public ILayoutElement preferredHeightSource { get; private set; }

	public float flexibleHeight { get; private set; }

	public ILayoutElement flexibleHeightSource { get; private set; }

	private void UpdateValues()
	{
		RectTransform rectTransform = base.transform as RectTransform;
		if (!(rectTransform == null))
		{
			minWidth = LayoutUtility.GetLayoutProperty(rectTransform, (ILayoutElement e) => e.minWidth, 0f, out var source);
			minWidthSource = source;
			preferredWidth = LayoutUtility.GetLayoutProperty(rectTransform, (ILayoutElement e) => e.preferredWidth, 0f, out source);
			preferredWidthSource = source;
			flexibleWidth = LayoutUtility.GetLayoutProperty(rectTransform, (ILayoutElement e) => e.flexibleWidth, 0f, out source);
			flexibleWidthSource = source;
			minHeight = LayoutUtility.GetLayoutProperty(rectTransform, (ILayoutElement e) => e.minHeight, 0f, out source);
			minHeightSource = source;
			preferredHeight = LayoutUtility.GetLayoutProperty(rectTransform, (ILayoutElement e) => e.preferredHeight, 0f, out source);
			preferredHeightSource = source;
			flexibleHeight = LayoutUtility.GetLayoutProperty(rectTransform, (ILayoutElement e) => e.flexibleHeight, 0f, out source);
			flexibleHeightSource = source;
		}
	}

	private void Start()
	{
		UpdateValues();
	}

	private void LateUpdate()
	{
		UpdateValues();
	}

	public void LogValues()
	{
		Debug.Log("[LayoutDebug] minWidth: {minWidth} from {minWidthSource}");
		Debug.Log("[LayoutDebug] preferredWidth: {preferredWidth} from {preferredWidthSource}");
		Debug.Log("[LayoutDebug] flexibleWidth: {flexibleWidth} from {flexibleWidthSource}");
		Debug.Log("[LayoutDebug] minHeight: {minHeight} from {minHeightSource}");
		Debug.Log("[LayoutDebug] preferredHeight: {preferredHeight} from {preferredHeightSource}");
		Debug.Log("[LayoutDebug] flexibleHeight: {flexibleHeight} from {flexibleHeightSource}");
	}
}
