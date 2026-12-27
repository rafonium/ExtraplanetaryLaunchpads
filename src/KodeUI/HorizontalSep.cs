using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class HorizontalSep : VerticalLayout, ILayoutElement
{
	private Vector2 minSize;

	private Vector2 preferredSize;

	private float aboveSize;

	private float belowSize;

	private FixedSpace above;

	private FixedSpace below;

	private UIEmpty separator;

	private Image image;

	public int layoutPriority => 0;

	public float minWidth => minSize.x;

	public float preferredWidth => preferredSize.x;

	public float flexibleWidth => -1f;

	public float minHeight => minSize.y;

	public float preferredHeight => preferredSize.y;

	public float flexibleHeight => -1f;

	public void CalculateLayoutInputHorizontal()
	{
		float num = 0f;
		if ((bool)image.sprite)
		{
			num += image.sprite.rect.width;
		}
		preferredSize.x = num;
		minSize.x = num;
	}

	public void CalculateLayoutInputVertical()
	{
		float num = aboveSize + belowSize;
		if ((bool)image.sprite)
		{
			num += image.sprite.rect.height;
		}
		preferredSize.y = num;
		minSize.y = num;
	}

	public override void CreateUI()
	{
		base.CreateUI();
		FlexibleLayout(w: true, h: false).Add<FixedSpace>(out above).Finish().Add<HorizontalLayout>()
			.Add<FlexibleSpace>()
			.Finish()
			.Add<UIEmpty>(out separator)
			.Finish()
			.Add<FlexibleSpace>()
			.Finish()
			.Finish()
			.Add<FixedSpace>(out below)
			.Finish();
		image = separator.gameObject.AddComponent<Image>();
	}

	public override void Style()
	{
		image.sprite = base.style.sprite;
		image.color = base.style.color ?? UnityEngine.Color.white;
		image.type = base.style.type.GetValueOrDefault();
	}

	public HorizontalSep SpaceAbove(float space)
	{
		aboveSize = space;
		above.Size(space);
		return this;
	}

	public HorizontalSep SpaceBelow(float space)
	{
		belowSize = space;
		below.Size(space);
		return this;
	}

	public HorizontalSep Space(float above, float below)
	{
		aboveSize = above;
		belowSize = below;
		this.above.Size(above);
		this.below.Size(below);
		return this;
	}
}
