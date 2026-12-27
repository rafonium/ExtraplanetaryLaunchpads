using System;
using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

[Serializable]
public class AnchorLayoutGroup : HorizontalOrVerticalLayoutGroup
{
	[SerializeField]
	private bool m_doMinWidth;

	[SerializeField]
	private bool m_doMinHeight;

	[SerializeField]
	private bool m_doPreferredWidth;

	[SerializeField]
	private bool m_doPreferredHeight;

	[SerializeField]
	private bool m_doFlexibleWidth;

	[SerializeField]
	private bool m_doFlexibleHeight;

	private ILayoutElement m_minWidthSource;

	private ILayoutElement m_minHeightSource;

	private ILayoutElement m_preferredWidthSource;

	private ILayoutElement m_preferredHeightSource;

	private ILayoutElement m_flexibleWidthSource;

	private ILayoutElement m_flexibleHeightSource;

	public bool doMinWidth
	{
		get
		{
			return m_doMinWidth;
		}
		set
		{
			m_doMinWidth = value;
		}
	}

	public bool doMinHeight
	{
		get
		{
			return m_doMinHeight;
		}
		set
		{
			m_doMinHeight = value;
		}
	}

	public bool doPreferredWidth
	{
		get
		{
			return m_doPreferredWidth;
		}
		set
		{
			m_doPreferredWidth = value;
		}
	}

	public bool doPreferredHeight
	{
		get
		{
			return m_doPreferredHeight;
		}
		set
		{
			m_doPreferredHeight = value;
		}
	}

	public bool doFlexibleWidth
	{
		get
		{
			return m_doFlexibleWidth;
		}
		set
		{
			m_doFlexibleWidth = value;
		}
	}

	public bool doFlexibleHeight
	{
		get
		{
			return m_doFlexibleHeight;
		}
		set
		{
			m_doFlexibleHeight = value;
		}
	}

	public override float minWidth
	{
		get
		{
			if (!m_doMinWidth)
			{
				return -1f;
			}
			return GetMaxProperty((ILayoutElement e) => e.minWidth, out m_minWidthSource);
		}
	}

	public override float preferredWidth
	{
		get
		{
			if (!m_doPreferredWidth)
			{
				return -1f;
			}
			return GetMaxProperty((ILayoutElement e) => e.preferredWidth, out m_preferredWidthSource);
		}
	}

	public override float flexibleWidth
	{
		get
		{
			if (!m_doFlexibleWidth)
			{
				return -1f;
			}
			return GetMaxProperty((ILayoutElement e) => e.flexibleWidth, out m_flexibleWidthSource);
		}
	}

	public override float minHeight
	{
		get
		{
			if (!m_doMinHeight)
			{
				return -1f;
			}
			return GetMaxProperty((ILayoutElement e) => e.minHeight, out m_minHeightSource);
		}
	}

	public override float preferredHeight
	{
		get
		{
			if (!m_doPreferredHeight)
			{
				return -1f;
			}
			return GetMaxProperty((ILayoutElement e) => e.preferredHeight, out m_preferredHeightSource);
		}
	}

	public override float flexibleHeight
	{
		get
		{
			if (!m_doFlexibleHeight)
			{
				return -1f;
			}
			return GetMaxProperty((ILayoutElement e) => e.flexibleHeight, out m_flexibleHeightSource);
		}
	}

	public override void CalculateLayoutInputVertical()
	{
		CalcAlongAxis(1, isVertical: false);
	}

	private float GetMaxProperty(Func<ILayoutElement, float> property, out ILayoutElement source)
	{
		source = null;
		float num = -1f;
		for (int i = 0; i < base.rectChildren.Count; i++)
		{
			ILayoutElement source2;
			float layoutProperty = LayoutUtility.GetLayoutProperty(base.rectChildren[i], property, -1f, out source2);
			if (layoutProperty > num)
			{
				num = layoutProperty;
				source = source2;
			}
		}
		return num;
	}

	public override void SetLayoutHorizontal()
	{
	}

	public override void SetLayoutVertical()
	{
	}
}
