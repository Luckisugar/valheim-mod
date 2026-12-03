using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

// Partial of ValheimMenu. csc /langversion:5. Keep new syntax out of these files.
public static partial class ValheimMenu
{
	private static void Header(Transform parent, string text)
	{
		GameObject val = New("header", parent);
		LayoutElement val2 = val.AddComponent<LayoutElement>();
		val2.minHeight = 28f;
		val2.preferredHeight = 28f;
		GameObject bar = New("bar", val.transform);
		RectTransform barRect = bar.GetComponent<RectTransform>();
		barRect.anchorMin = new Vector2(0f, 0.2f);
		barRect.anchorMax = new Vector2(0f, 0.8f);
		barRect.pivot = new Vector2(0f, 0.5f);
		barRect.sizeDelta = new Vector2(3f, 0f);
		barRect.anchoredPosition = Vector2.zero;
		Solid(bar, Accent);
		Text val3 = TextOf(val.transform, text, 12, (FontStyle)1, Muted, (TextAnchor)3);
		((Graphic)val3).rectTransform.anchorMin = Vector2.zero;
		((Graphic)val3).rectTransform.anchorMax = Vector2.one;
		((Graphic)val3).rectTransform.offsetMin = new Vector2(12f, 0f);
		((Graphic)val3).rectTransform.offsetMax = new Vector2(-4f, 0f);
	}

	private static void ToggleRow(Transform parent, string text, bool value, string tip, UnityAction<bool> changed, int hotkeyId)
	{
		GameObject val = New(text, parent);
		Solid(val, Row);
		LayoutElement val2 = val.AddComponent<LayoutElement>();
		val2.minHeight = 40f;
		val2.preferredHeight = 40f;
		HorizontalLayoutGroup val3 = val.AddComponent<HorizontalLayoutGroup>();
		((LayoutGroup)val3).padding = new RectOffset(12, 12, 8, 8);
		((HorizontalOrVerticalLayoutGroup)val3).spacing = 12f;
		((LayoutGroup)val3).childAlignment = (TextAnchor)3;
		((HorizontalOrVerticalLayoutGroup)val3).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)val3).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)val3).childForceExpandWidth = false;
		((HorizontalOrVerticalLayoutGroup)val3).childForceExpandHeight = true;
		GameObject val4 = New("box", val.transform);
		LayoutElement val5 = val4.AddComponent<LayoutElement>();
		val5.minWidth = 18f;
		val5.preferredWidth = 18f;
		val5.minHeight = 18f;
		val5.preferredHeight = 18f;
		Image targetGraphic = Solid(val4, Track);
		GameObject val6 = New("mark", val4.transform);
		RectTransform component = val6.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0.5f, 0.5f);
		component.anchorMax = new Vector2(0.5f, 0.5f);
		component.sizeDelta = new Vector2(10f, 10f);
		Image graphic = Solid(val6, Accent);
		Text val7 = TextOf(val.transform, text, 15, (FontStyle)0, Ink, (TextAnchor)3);
		LayoutElement val8 = ((Component)val7).gameObject.AddComponent<LayoutElement>();
		val8.flexibleWidth = 1f;
		val8.minHeight = 24f;
		Toggle val9 = val.AddComponent<Toggle>();
		((Selectable)val9).targetGraphic = (Graphic)(object)targetGraphic;
		val9.graphic = (Graphic)(object)graphic;
		val9.isOn = value;
		string rowName = text;
		((UnityEvent<bool>)(object)val9.onValueChanged).AddListener((UnityAction<bool>)delegate(bool next)
		{
			changed.Invoke(next);
			Status(rowName + (next ? " on" : " off"));
		});
		if (hotkeyId >= 0 && hotkeyId < boundToggles.Length)
		{
			boundToggles[hotkeyId] = val9;
		}
		if (hotkeyId >= 0)
		{
			KeyChip(val.transform, hotkeyId);
		}
		Tip(val, tip);
	}

	private static void Action(Transform parent, string text, string tip, UnityAction click, int hotkeyId)
	{
		GameObject row = New(text, parent);
		LayoutElement rowLayout = row.AddComponent<LayoutElement>();
		rowLayout.minHeight = 36f;
		rowLayout.preferredHeight = 36f;
		HorizontalLayoutGroup group = row.AddComponent<HorizontalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)group).spacing = 8f;
		((LayoutGroup)group).childAlignment = (TextAnchor)3;
		((HorizontalOrVerticalLayoutGroup)group).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)group).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)group).childForceExpandWidth = false;
		((HorizontalOrVerticalLayoutGroup)group).childForceExpandHeight = true;
		Button val = Button(row.transform, text, 220f, 36f);
		LayoutElement val2 = ((Component)val).gameObject.AddComponent<LayoutElement>();
		val2.flexibleWidth = 1f;
		val2.minHeight = 36f;
		val2.preferredHeight = 36f;
		((UnityEvent)val.onClick).AddListener(click);
		Tip(((Component)val).gameObject, tip);
		if (hotkeyId >= 0)
		{
			KeyChip(row.transform, hotkeyId);
		}
	}

	private static void Tip(GameObject row, string tip)
	{
		if (tip != null && tip.Length != 0)
		{
			EventTrigger val = row.GetComponent<EventTrigger>();
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				val = row.AddComponent<EventTrigger>();
			}
			EventTrigger.Entry val2 = new EventTrigger.Entry();
			val2.eventID = (EventTriggerType)0;
			string text = tip;
			((UnityEvent<BaseEventData>)(object)val2.callback).AddListener((UnityAction<BaseEventData>)delegate
			{
				ShowTip(text);
			});
			val.triggers.Add(val2);
			EventTrigger.Entry val3 = new EventTrigger.Entry();
			val3.eventID = (EventTriggerType)1;
			((UnityEvent<BaseEventData>)(object)val3.callback).AddListener((UnityAction<BaseEventData>)delegate
			{
				HideTip();
			});
			val.triggers.Add(val3);
			ForwardScroll(row, val);
		}
	}

	private static void ForwardScroll(GameObject row, EventTrigger trigger)
	{
		AddForward(trigger, (EventTriggerType)7, delegate(BaseEventData data)
		{
			ScrollRect componentInParent = row.GetComponentInParent<ScrollRect>();
			if ((UnityEngine.Object)(object)componentInParent != (UnityEngine.Object)null)
			{
				componentInParent.OnScroll((PointerEventData)data);
			}
		});
		AddForward(trigger, (EventTriggerType)13, delegate(BaseEventData data)
		{
			ScrollRect componentInParent = row.GetComponentInParent<ScrollRect>();
			if ((UnityEngine.Object)(object)componentInParent != (UnityEngine.Object)null)
			{
				componentInParent.OnBeginDrag((PointerEventData)data);
			}
		});
		AddForward(trigger, (EventTriggerType)5, delegate(BaseEventData data)
		{
			ScrollRect componentInParent = row.GetComponentInParent<ScrollRect>();
			if ((UnityEngine.Object)(object)componentInParent != (UnityEngine.Object)null)
			{
				componentInParent.OnDrag((PointerEventData)data);
			}
		});
		AddForward(trigger, (EventTriggerType)14, delegate(BaseEventData data)
		{
			ScrollRect componentInParent = row.GetComponentInParent<ScrollRect>();
			if ((UnityEngine.Object)(object)componentInParent != (UnityEngine.Object)null)
			{
				componentInParent.OnEndDrag((PointerEventData)data);
			}
		});
	}

	private static void AddForward(EventTrigger trigger, EventTriggerType kind, UnityAction<BaseEventData> action)
	{
		EventTrigger.Entry val = new EventTrigger.Entry();
		val.eventID = kind;
		((UnityEvent<BaseEventData>)(object)val.callback).AddListener(action);
		trigger.triggers.Add(val);
	}

	private static void EnsureTip()
	{
		if (!((UnityEngine.Object)(object)tipLabel != (UnityEngine.Object)null))
		{
			GameObject val = New("tip", (Transform)(object)window);
			RectTransform component = val.GetComponent<RectTransform>();
			component.anchorMin = new Vector2(0f, 0f);
			component.anchorMax = new Vector2(1f, 0f);
			component.pivot = new Vector2(0.5f, 0f);
			component.offsetMin = new Vector2(132f, 8f);
			component.offsetMax = new Vector2(-8f, 60f);
			Image val2 = Solid(val, HeaderBg);
			((Graphic)val2).raycastTarget = false;
			tipLabel = TextOf(val.transform, "", 13, (FontStyle)0, Ink, (TextAnchor)0);
			((Graphic)tipLabel).rectTransform.offsetMin = new Vector2(10f, 6f);
			((Graphic)tipLabel).rectTransform.offsetMax = new Vector2(-10f, -6f);
			val.SetActive(false);
		}
	}

	private static void ShowTip(string text)
	{
		EnsureTip();
		tipLabel.text = text;
		((Component)((Component)tipLabel).transform.parent).gameObject.SetActive(true);
	}

	private static void HideTip()
	{
		if ((UnityEngine.Object)(object)tipLabel != (UnityEngine.Object)null)
		{
			((Component)((Component)tipLabel).transform.parent).gameObject.SetActive(false);
		}
	}

	private static InputField Field(Transform parent, string caption, string value)
	{
		Header(parent, caption);
		GameObject val = New(caption, parent);
		Solid(val, Track);
		LayoutElement val2 = val.AddComponent<LayoutElement>();
		val2.minHeight = 36f;
		val2.preferredHeight = 36f;
		Text val3 = TextOf(val.transform, value, 15, (FontStyle)0, Ink, (TextAnchor)3);
		((Graphic)val3).rectTransform.offsetMin = new Vector2(12f, 4f);
		((Graphic)val3).rectTransform.offsetMax = new Vector2(-12f, -4f);
		InputField val4 = val.AddComponent<InputField>();
		val4.textComponent = val3;
		val4.text = ((value == null) ? "" : value);
		ArmInput(val4);
		return val4;
	}

	// Right-click clears. While the field is focused, Player.TakeInput is forced off so WASD does not walk.
	private static void ArmInput(InputField field)
	{
		if ((UnityEngine.Object)(object)field == (UnityEngine.Object)null)
		{
			return;
		}
		MenuTyping typing = ((Component)field).gameObject.AddComponent<MenuTyping>();
		typing.field = field;
	}

	public static bool Typing()
	{
		EventSystem events = EventSystem.current;
		if ((UnityEngine.Object)(object)events == (UnityEngine.Object)null)
		{
			return false;
		}
		GameObject selected = events.currentSelectedGameObject;
		if ((UnityEngine.Object)(object)selected == (UnityEngine.Object)null)
		{
			return false;
		}
		MenuTyping typing = selected.GetComponent<MenuTyping>();
		if ((UnityEngine.Object)(object)typing == (UnityEngine.Object)null || (UnityEngine.Object)(object)typing.field == (UnityEngine.Object)null)
		{
			return false;
		}
		return typing.field.isFocused;
	}

	private static void SliderRow(Transform parent, string caption, float value, float min, float max, string format, UnityAction<float> changed, string tip = null)
	{
		GameObject val = New(caption, parent);
		LayoutElement val2 = val.AddComponent<LayoutElement>();
		val2.minHeight = 62f;
		val2.preferredHeight = 62f;
		VerticalLayoutGroup val3 = val.AddComponent<VerticalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)val3).spacing = 6f;
		((LayoutGroup)val3).childAlignment = (TextAnchor)0;
		((HorizontalOrVerticalLayoutGroup)val3).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)val3).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)val3).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)val3).childForceExpandHeight = false;
		GameObject val4 = New("head", val.transform);
		LayoutElement val5 = val4.AddComponent<LayoutElement>();
		val5.minHeight = 22f;
		val5.preferredHeight = 22f;
		HorizontalLayoutGroup val6 = val4.AddComponent<HorizontalLayoutGroup>();
		((LayoutGroup)val6).childAlignment = (TextAnchor)3;
		((HorizontalOrVerticalLayoutGroup)val6).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)val6).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)val6).childForceExpandWidth = false;
		Text val7 = TextOf(val4.transform, caption, 15, (FontStyle)0, Ink, (TextAnchor)3);
		LayoutElement val8 = ((Component)val7).gameObject.AddComponent<LayoutElement>();
		val8.flexibleWidth = 1f;
		Text readout = TextOf(val4.transform, value.ToString(format), 15, (FontStyle)1, Accent, (TextAnchor)5);
		LayoutElement val9 = ((Component)readout).gameObject.AddComponent<LayoutElement>();
		val9.minWidth = 64f;
		val9.preferredWidth = 64f;
		readout.alignment = (TextAnchor)5;
		GameObject val10 = New("slider", val.transform);
		LayoutElement val11 = val10.AddComponent<LayoutElement>();
		val11.minHeight = 22f;
		val11.preferredHeight = 22f;
		GameObject val12 = New("track", val10.transform);
		RectTransform component = val12.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 0.5f);
		component.anchorMax = new Vector2(1f, 0.5f);
		component.sizeDelta = new Vector2(0f, 6f);
		Solid(val12, Track);
		GameObject val13 = New("fill", val12.transform);
		RectTransform component2 = val13.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(0f, 0f);
		component2.anchorMax = new Vector2(0f, 1f);
		component2.pivot = new Vector2(0f, 0.5f);
		component2.offsetMin = Vector2.zero;
		component2.offsetMax = Vector2.zero;
		Solid(val13, Accent);
		GameObject val14 = New("handle", val10.transform);
		RectTransform component3 = val14.GetComponent<RectTransform>();
		component3.sizeDelta = new Vector2(16f, 16f);
		Image targetGraphic = Solid(val14, Ink);
		Slider val15 = val10.AddComponent<Slider>();
		val15.fillRect = component2;
		val15.handleRect = component3;
		((Selectable)val15).targetGraphic = (Graphic)(object)targetGraphic;
		val15.direction = (Slider.Direction)0;
		val15.minValue = min;
		val15.maxValue = max;
		val15.wholeNumbers = false;
		val15.value = value;
		string capturedFormat = format;
		((UnityEvent<float>)(object)val15.onValueChanged).AddListener((UnityAction<float>)delegate(float next)
		{
			readout.text = next.ToString(capturedFormat);
			changed.Invoke(next);
			Status(caption + "  " + next.ToString(capturedFormat));
		});
		Tip(val, tip);
	}

	private static void Drag(GameObject target, UnityAction<PointerEventData> action)
	{
		EventTrigger val = target.AddComponent<EventTrigger>();
		EventTrigger.Entry val2 = new EventTrigger.Entry();
		val2.eventID = (EventTriggerType)5;
		((UnityEvent<BaseEventData>)(object)val2.callback).AddListener((UnityAction<BaseEventData>)delegate(BaseEventData data)
		{
			action.Invoke((PointerEventData)data);
		});
		val.triggers.Add(val2);
	}

	private static Button Button(Transform parent, string text, float width, float height)
	{
		GameObject val = New(text, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 1f);
		component.anchorMax = new Vector2(0f, 1f);
		component.pivot = new Vector2(0f, 1f);
		component.sizeDelta = new Vector2(width, height);
		Image targetGraphic = Solid(val, Row);
		Rim(targetGraphic);
		Button val2 = val.AddComponent<Button>();
		((Selectable)val2).targetGraphic = (Graphic)(object)targetGraphic;
		Text val3 = TextOf(val.transform, text, 14, (FontStyle)1, Ink, (TextAnchor)4);
		((Graphic)val3).rectTransform.anchorMin = Vector2.zero;
		((Graphic)val3).rectTransform.anchorMax = Vector2.one;
		((Graphic)val3).rectTransform.offsetMin = new Vector2(8f, 0f);
		((Graphic)val3).rectTransform.offsetMax = new Vector2(-8f, 0f);
		val3.alignment = (TextAnchor)4;
		return val2;
	}

	private static Text TextOf(Transform parent, string text, int size, FontStyle style, Color color, TextAnchor anchor)
	{
		GameObject val = New("text", parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		Text val2 = val.AddComponent<Text>();
		val2.font = font;
		val2.fontSize = size;
		val2.fontStyle = style;
		((Graphic)val2).color = color;
		val2.alignment = anchor;
		val2.horizontalOverflow = (HorizontalWrapMode)0;
		val2.verticalOverflow = (VerticalWrapMode)0;
		((Graphic)val2).raycastTarget = false;
		val2.text = text;
		if (color == Muted)
		{
			mutedTexts.Add(val2);
		}
		else if (color == Accent)
		{
			accentTexts.Add(val2);
		}
		else
		{
			inkTexts.Add(val2);
		}
		return val2;
	}

	private static Image Solid(GameObject go, Color color)
	{
		Image val = go.AddComponent<Image>();
		((Graphic)val).color = color;
		if (color == Window)
		{
			bgImages.Add(val);
		}
		else if (color == HeaderBg)
		{
			headerImages.Add(val);
		}
		else if (color == Row)
		{
			rowImages.Add(val);
		}
		else if (color == Track)
		{
			trackImages.Add(val);
		}
		else if (color == Accent)
		{
			accentImages.Add(val);
		}
		else if (color == Ink)
		{
			inkImages.Add(val);
		}
		return val;
	}

	private static void ApplyTheme()
	{
		HeaderBg = new Color(Mathf.Clamp01(Window.r + 0.05f), Mathf.Clamp01(Window.g + 0.05f), Mathf.Clamp01(Window.b + 0.06f), 1f);
		Row = new Color(Mathf.Clamp01(Window.r + 0.07f), Mathf.Clamp01(Window.g + 0.07f), Mathf.Clamp01(Window.b + 0.08f), 1f);
		Track = new Color(Mathf.Clamp01(Window.r + 0.15f), Mathf.Clamp01(Window.g + 0.15f), Mathf.Clamp01(Window.b + 0.17f), 1f);
		Muted = new Color(Ink.r * 0.67f, Ink.g * 0.66f, Ink.b * 0.6f, 1f);
		Paint(bgImages, Window);
		Paint(headerImages, HeaderBg);
		Paint(rowImages, Row);
		Paint(trackImages, Track);
		Paint(accentImages, Accent);
		Paint(inkImages, Ink);
		PaintText(inkTexts, Ink);
		PaintText(mutedTexts, Muted);
		PaintText(accentTexts, Accent);
		PaintPresets();
		PaintRims();
		PaintMarks();
		if (tabImages != null)
		{
			Color val = (Color)((Accent.grayscale > 0.55f) ? new Color(0.1f, 0.08f, 0.06f, 1f) : Ink);
			for (int i = 0; i < tabImages.Length; i++)
			{
				((Graphic)tabImages[i]).color = ((i == currentTab) ? Accent : Row);
				((Graphic)tabLabels[i]).color = ((i == currentTab) ? val : Ink);
			}
		}
	}

	private static void Paint(List<Image> images, Color color)
	{
		for (int i = 0; i < images.Count; i++)
		{
			if ((UnityEngine.Object)(object)images[i] != (UnityEngine.Object)null)
			{
				((Graphic)images[i]).color = color;
			}
		}
	}

	private static void PaintText(List<Text> labels, Color color)
	{
		for (int i = 0; i < labels.Count; i++)
		{
			if ((UnityEngine.Object)(object)labels[i] != (UnityEngine.Object)null)
			{
				((Graphic)labels[i]).color = color;
			}
		}
	}

	private static void Rim(Image image)
	{
		if ((UnityEngine.Object)(object)image == (UnityEngine.Object)null)
		{
			return;
		}
		Outline line = image.gameObject.GetComponent<Outline>();
		if ((UnityEngine.Object)(object)line == (UnityEngine.Object)null)
		{
			line = image.gameObject.AddComponent<Outline>();
		}
		line.effectDistance = new Vector2(1.2f, -1.2f);
		line.effectColor = new Color(Accent.r, Accent.g, Accent.b, 0.95f);
		line.enabled = outlineOn;
		if (!outlines.Contains(line))
		{
			outlines.Add(line);
		}
	}

	private static void PaintRims()
	{
		Color color = new Color(Accent.r, Accent.g, Accent.b, 0.95f);
		for (int i = 0; i < outlines.Count; i++)
		{
			if ((UnityEngine.Object)(object)outlines[i] == (UnityEngine.Object)null)
			{
				continue;
			}
			outlines[i].effectColor = color;
			outlines[i].enabled = outlineOn;
		}
	}

	private static void SetOutline(bool value)
	{
		outlineOn = value;
		PaintRims();
		Status(value ? "button outlines on" : "button outlines off");
	}

	private static void SetMarks(bool value)
	{
		marksOn = value;
		PaintMarks();
		Status(value ? "tab marks on" : "tab marks off");
	}

	private static void PaintMarks()
	{
		if (tabMarks == null)
		{
			return;
		}
		for (int i = 0; i < tabMarks.Length; i++)
		{
			if ((UnityEngine.Object)(object)tabMarks[i] == (UnityEngine.Object)null)
			{
				continue;
			}
			tabMarks[i].text = marksOn ? MarkFor(i) : "";
			if (tabLabels != null && i < tabLabels.Length && (UnityEngine.Object)(object)tabLabels[i] != (UnityEngine.Object)null)
			{
				((Graphic)tabLabels[i]).rectTransform.offsetMin = new Vector2(marksOn ? 28f : 12f, 0f);
			}
		}
	}

	private static string MarkFor(int index)
	{
		switch (index)
		{
		case 0:
			return "\u2665";
		case 1:
			return "\u2192";
		case 2:
			return "\u2692";
		case 3:
			return "\u25A0";
		case 4:
			return "\u25C9";
		case 5:
			return "\u2699";
		case 6:
			return "\u2605";
		case 7:
			return "\u2726";
		case 8:
			return "\u260E";
		default:
			return "";
		}
	}

	private static void EnsureFont()
	{
		if ((UnityEngine.Object)(object)font != (UnityEngine.Object)null)
		{
			return;
		}
		try
		{
			font = Font.CreateDynamicFontFromOSFont("Segoe UI", 16);
			markFont = Font.CreateDynamicFontFromOSFont("Segoe UI Symbol", 16);
		}
		catch
		{
		}
		if ((UnityEngine.Object)(object)font == (UnityEngine.Object)null)
		{
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		}
		if ((UnityEngine.Object)(object)font == (UnityEngine.Object)null)
		{
			font = Resources.GetBuiltinResource<Font>("Arial.ttf");
		}
	}

	private static GameObject TopBar(string name, Transform parent, float fromTop, float height)
	{
		GameObject val = New(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 1f);
		component.anchorMax = new Vector2(1f, 1f);
		component.pivot = new Vector2(0.5f, 1f);
		component.anchoredPosition = new Vector2(0f, 0f - fromTop);
		component.sizeDelta = new Vector2(0f, height);
		return val;
	}

	private static GameObject Stretch(string name, Transform parent, float left, float right, float top, float bottom)
	{
		GameObject val = New(name, parent);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(left, bottom);
		component.offsetMax = new Vector2(0f - right, 0f - top);
		return val;
	}

	private static GameObject New(string name, Transform parent)
	{
		GameObject val = new GameObject(name);
		val.transform.SetParent(parent, false);
		val.AddComponent<RectTransform>();
		return val;
	}
}

public class MenuTyping : MonoBehaviour, IPointerClickHandler
{
	public InputField field;

	public void OnPointerClick(PointerEventData data)
	{
		if (data == null || data.button != PointerEventData.InputButton.Right)
		{
			return;
		}
		if ((UnityEngine.Object)(object)field == (UnityEngine.Object)null)
		{
			return;
		}
		field.text = "";
		field.caretPosition = 0;
		field.ActivateInputField();
	}
}
