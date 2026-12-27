using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KodeUI;

public class UIRepeatButton : UIButton, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler
{
	private float interval = 1f;

	private bool pressed;

	public override void CreateUI()
	{
		base.CreateUI();
	}

	public UIRepeatButton Rate(float perSecond)
	{
		if (perSecond < 1f)
		{
			perSecond = 1f;
		}
		interval = 1f / perSecond;
		return this;
	}

	private IEnumerator RepeatPress()
	{
		while (pressed)
		{
			button.onClick.Invoke();
			yield return new WaitForSecondsRealtime(interval);
		}
	}

	public virtual void OnPointerDown(PointerEventData eventData)
	{
		pressed = true;
		StartCoroutine(RepeatPress());
	}

	public virtual void OnPointerUp(PointerEventData eventData)
	{
		pressed = false;
		StopAllCoroutines();
	}
}
