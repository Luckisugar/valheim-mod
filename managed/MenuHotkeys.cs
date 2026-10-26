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
	public static bool WaitingForKey()
	{
		return waitingKey >= 0;
	}

	public static int PollKey()
	{
		for (int i = 1; i < 255; i++)
		{
			if (i != 1 && i != 2 && (GetAsyncKeyState(i) & 0x8000) != 0)
			{
				return i;
			}
		}
		return 0;
	}

	public static void AssignKey(int code)
	{
		if (waitingKey >= 0)
		{
			if (code == 27)
			{
				code = 0;
			}
			ValheimMod.SetKey(waitingKey, code);
			waitingKey = -1;
			RefreshKeyLabels();
			SyncToggles();
		}
	}

	public static void SyncToggles()
	{
		if (boundToggles == null)
		{
			return;
		}
		for (int i = 0; i < boundToggles.Length; i++)
		{
			if (!((UnityEngine.Object)(object)boundToggles[i] == (UnityEngine.Object)null))
			{
				boundToggles[i].SetIsOnWithoutNotify(ValheimMod.HotkeyOn(i));
			}
		}
	}

	private static void KeyChip(Transform parent, int id)
	{
		if (id < 0 || id >= HotkeyLabels.Length)
		{
			return;
		}
		if (keyLabels == null)
		{
			keyLabels = (Text[])(object)new Text[HotkeyLabels.Length];
		}
		Button val = Button(parent, KeyName(ValheimMod.keys[id]), 108f, 24f);
		LayoutElement layout = ((Component)val).gameObject.AddComponent<LayoutElement>();
		layout.minWidth = 108f;
		layout.preferredWidth = 108f;
		layout.minHeight = 24f;
		layout.preferredHeight = 24f;
		Text label = ((Component)val).GetComponentInChildren<Text>();
		label.fontSize = 12;
		keyLabels[id] = label;
		label.text = KeyName(ValheimMod.keys[id]);
		int captured = id;
		((UnityEvent)val.onClick).AddListener((UnityAction)delegate
		{
			waitingKey = captured;
			keyLabels[captured].text = "press";
		});
		Tip(((Component)val).gameObject, "Click, then press a key. Escape clears this bind.");
	}

	private static void MenuKeyRow(Transform parent)
	{
		GameObject row = New("Open menu", parent);
		Solid(row, Row);
		LayoutElement layout = row.AddComponent<LayoutElement>();
		layout.minHeight = 40f;
		layout.preferredHeight = 40f;
		HorizontalLayoutGroup group = row.AddComponent<HorizontalLayoutGroup>();
		((LayoutGroup)group).padding = new RectOffset(12, 12, 8, 8);
		((HorizontalOrVerticalLayoutGroup)group).spacing = 12f;
		((LayoutGroup)group).childAlignment = (TextAnchor)3;
		((HorizontalOrVerticalLayoutGroup)group).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)group).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)group).childForceExpandWidth = false;
		((HorizontalOrVerticalLayoutGroup)group).childForceExpandHeight = true;
		Text label = TextOf(row.transform, "Open menu", 15, (FontStyle)0, Ink, (TextAnchor)3);
		LayoutElement textLayout = ((Component)label).gameObject.AddComponent<LayoutElement>();
		textLayout.flexibleWidth = 1f;
		KeyChip(row.transform, 0);
		Tip(row, "Opens and closes this window. Insert until you bind another key.");
	}

	private static void RefreshKeyLabels()
	{
		if (keyLabels == null)
		{
			return;
		}
		for (int i = 0; i < keyLabels.Length; i++)
		{
			if (!((UnityEngine.Object)(object)keyLabels[i] == (UnityEngine.Object)null) && waitingKey != i)
			{
				keyLabels[i].text = KeyName(ValheimMod.keys[i]);
			}
		}
	}

	private static string KeyName(int code)
	{
		if (code <= 0)
		{
			return "none";
		}
		switch (code)
		{
		case 45:
			return "Insert";
		case 46:
			return "Delete";
		case 33:
			return "Page Up";
		case 34:
			return "Page Down";
		case 35:
			return "End";
		case 36:
			return "Home";
		case 9:
			return "Tab";
		case 20:
			return "Caps Lock";
		case 32:
			return "Space";
		case 16:
		case 160:
		case 161:
			return "Shift";
		case 17:
		case 162:
		case 163:
			return "Ctrl";
		case 18:
		case 164:
		case 165:
			return "Alt";
		case 112:
		case 113:
		case 114:
		case 115:
		case 116:
		case 117:
		case 118:
		case 119:
		case 120:
		case 121:
		case 122:
		case 123:
		case 124:
		case 125:
		case 126:
		case 127:
		case 128:
		case 129:
		case 130:
		case 131:
		case 132:
		case 133:
		case 134:
		case 135:
			return "F" + (code - 111);
		default:
			if (code >= 48 && code <= 57)
			{
				return ((char)code).ToString();
			}
			if (code >= 65 && code <= 90)
			{
				return ((char)code).ToString();
			}
			if (code >= 96 && code <= 105)
			{
				return "Num " + (code - 96);
			}
			return "key " + code;
		}
	}

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vKey);
}
