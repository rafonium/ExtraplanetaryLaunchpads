using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KodeUI;

public class UIInputField : UIObject, ILayoutElement
{
	private Image background;

	private TMP_InputField inputField;

	private UIRectMask textArea;

	private UIText childText;

	private UIText childPlaceholder;

	private Vector2 minSize;

	private Vector2 preferredSize;

	public int layoutPriority => 0;

	public float minWidth => minSize.x;

	public float preferredWidth => preferredSize.x;

	public float flexibleWidth => -1f;

	public float minHeight => minSize.y;

	public float preferredHeight => preferredSize.y;

	public float flexibleHeight => -1f;

	public bool interactable
	{
		get
		{
			return inputField.interactable;
		}
		set
		{
			inputField.interactable = value;
		}
	}

	public string text
	{
		get
		{
			return inputField.text;
		}
		set
		{
			inputField.text = value;
		}
	}

	public void CalculateLayoutInputHorizontal()
	{
		RectTransform rectTransform = textArea.rectTransform;
		float num = LayoutUtility.GetMinSize(childText.rectTransform, 0);
		float num2 = LayoutUtility.GetPreferredSize(childText.rectTransform, 0);
		minSize.x = num + rectTransform.offsetMin.x - rectTransform.offsetMax.x;
		preferredSize.x = num2 + rectTransform.offsetMin.x - rectTransform.offsetMax.x;
	}

	public void CalculateLayoutInputVertical()
	{
		RectTransform rectTransform = textArea.rectTransform;
		float num = LayoutUtility.GetMinSize(childText.rectTransform, 1);
		float num2 = LayoutUtility.GetPreferredSize(childText.rectTransform, 1);
		minSize.y = num + rectTransform.offsetMin.y - rectTransform.offsetMax.y;
		preferredSize.y = num2 + rectTransform.offsetMin.y - rectTransform.offsetMax.y;
	}

	public UIInputField Text(string txt)
	{
		text = txt;
		return this;
	}

	public override void CreateUI()
	{
		Add<UIRectMask>(out textArea, "Text Area").Anchor(Vector2.zero, Vector2.one).SizeDelta(0f, 0f).Offset(new Vector2(10f, 6f), new Vector2(-10f, -7f))
			.Add<UIText>(out childPlaceholder, "Placeholder")
			.Text("Enter text...")
			.Anchor(Vector2.zero, Vector2.one)
			.Offset(Vector2.zero, Vector2.zero)
			.Finish()
			.Add<UIText>(out childText, "Text")
			.Text("")
			.Anchor(Vector2.zero, Vector2.one)
			.Offset(Vector2.zero, Vector2.zero)
			.Finish();
		childPlaceholder.tmpText.enableWordWrapping = false;
		childPlaceholder.tmpText.extraPadding = true;
		childText.tmpText.enableWordWrapping = false;
		childText.tmpText.extraPadding = true;
		childText.tmpText.richText = true;
		background = base.gameObject.AddComponent<Image>();
		inputField = base.gameObject.AddComponent<TMP_InputField>();
		inputField.textViewport = textArea.rectTransform;
		inputField.textComponent = childText.tmpText;
		inputField.placeholder = childPlaceholder.tmpText;
		if (base.gameObject.activeInHierarchy)
		{
			SetActive(active: false);
			SetActive(active: true);
		}
	}

	public override void Style()
	{
		background.sprite = base.style.sprite;
		background.color = base.style.color ?? UnityEngine.Color.white;
		background.type = base.style.type ?? Image.Type.Sliced;
	}

	public UIInputField CaretBlinkRate(float rate)
	{
		inputField.caretBlinkRate = rate;
		return this;
	}

	public UIInputField CaretWidth(int width)
	{
		inputField.caretWidth = width;
		return this;
	}

	public UIInputField Placeholder(Graphic graphic)
	{
		inputField.placeholder = graphic;
		return this;
	}

	public UIInputField CaretColor(Color color)
	{
		inputField.caretColor = color;
		return this;
	}

	public UIInputField SelectionColor(Color color)
	{
		inputField.selectionColor = color;
		return this;
	}

	public UIInputField OnEndEdit(UnityAction<string> evt)
	{
		inputField.onEndEdit.AddListener(evt);
		return this;
	}

	public UIInputField OnSubmit(UnityAction<string> evt)
	{
		inputField.onSubmit.AddListener(evt);
		return this;
	}

	public UIInputField OnFocusGained(UnityAction<string> evt)
	{
		inputField.onSelect.AddListener(evt);
		return this;
	}

	public UIInputField OnFocusLost(UnityAction<string> evt)
	{
		inputField.onDeselect.AddListener(evt);
		return this;
	}

	public UIInputField OnValueChanged(UnityAction<string> evt)
	{
		inputField.onValueChanged.AddListener(evt);
		return this;
	}

	public UIInputField OnValidateInput(TMP_InputField.OnValidateInput evt)
	{
		inputField.onValidateInput = evt;
		return this;
	}

	public UIInputField CharacterLimit(int limit)
	{
		inputField.characterLimit = limit;
		return this;
	}

	public UIInputField ContentType(TMP_InputField.ContentType type)
	{
		inputField.contentType = type;
		return this;
	}

	public UIInputField LineType(TMP_InputField.LineType type)
	{
		inputField.lineType = type;
		return this;
	}

	public UIInputField InputType(TMP_InputField.InputType type)
	{
		inputField.inputType = type;
		return this;
	}
}
