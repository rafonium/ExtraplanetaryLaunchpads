using UnityEngine;
using UnityEngine.UI;

namespace KodeUI;

public class Window : LayoutPanel
{
	private RectTransform canvasRectTransform;

	private Titlebar _titlebar;

	public Titlebar titlebar
	{
		get
		{
			return _titlebar;
		}
		private set
		{
			_titlebar = value;
		}
	}

	public override void CreateUI()
	{
		base.CreateUI();
		Canvas componentInParent = GetComponentInParent<Canvas>();
		canvasRectTransform = componentInParent.GetComponent<RectTransform>();
		Add<Titlebar>(out _titlebar).Window(this).Finish();
	}

	public override void Style()
	{
		base.Style();
		base.BackGround.sprite = base.style.sprite;
		base.BackGround.color = base.style.color ?? UnityEngine.Color.white;
		base.BackGround.type = base.style.type ?? Image.Type.Sliced;
		Padding(4, 4, 0, 4);
	}

	public Window Title(string title)
	{
		titlebar.Title(title);
		return this;
	}
}
