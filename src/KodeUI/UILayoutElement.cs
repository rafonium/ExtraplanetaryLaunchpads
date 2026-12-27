using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public abstract class UILayoutElement : UIObject, ILayoutElement, ILayoutIgnorer
{
	private bool _ignoreLayout;

	private float _minWidth;

	private float _preferredWidth;

	private float _flexibleWidth;

	private float _minHeight;

	private float _preferredHeight;

	private float _flexibleHeight;

	private int _layoutPriority;

	public virtual bool ignoreLayout
	{
		get
		{
			return _ignoreLayout;
		}
		set
		{
			_ignoreLayout = value;
			SetDirty();
		}
	}

	public virtual float minWidth
	{
		get
		{
			return _minWidth;
		}
		set
		{
			_minWidth = value;
			SetDirty();
		}
	}

	public virtual float preferredWidth
	{
		get
		{
			return _preferredWidth;
		}
		set
		{
			_preferredWidth = value;
			SetDirty();
		}
	}

	public virtual float flexibleWidth
	{
		get
		{
			return _flexibleWidth;
		}
		set
		{
			_flexibleWidth = value;
			SetDirty();
		}
	}

	public virtual float minHeight
	{
		get
		{
			return _minHeight;
		}
		set
		{
			_minHeight = value;
			SetDirty();
		}
	}

	public virtual float preferredHeight
	{
		get
		{
			return _preferredHeight;
		}
		set
		{
			_preferredHeight = value;
			SetDirty();
		}
	}

	public virtual float flexibleHeight
	{
		get
		{
			return _flexibleHeight;
		}
		set
		{
			_flexibleHeight = value;
			SetDirty();
		}
	}

	public virtual int layoutPriority
	{
		get
		{
			return _layoutPriority;
		}
		set
		{
			_layoutPriority = value;
			SetDirty();
		}
	}

	public virtual void CalculateLayoutInputHorizontal()
	{
	}

	public virtual void CalculateLayoutInputVertical()
	{
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		SetDirty();
	}

	protected override void OnTransformParentChanged()
	{
		SetDirty();
	}

	protected override void OnDisable()
	{
		SetDirty();
		base.OnDisable();
	}

	protected override void OnDidApplyAnimationProperties()
	{
		SetDirty();
	}

	protected override void OnBeforeTransformParentChanged()
	{
		SetDirty();
	}

	protected void SetDirty()
	{
		if (IsActive())
		{
			LayoutRebuilder.MarkLayoutForRebuild(base.transform as RectTransform);
		}
	}
}
