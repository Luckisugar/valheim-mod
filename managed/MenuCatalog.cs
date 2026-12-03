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
	public static void ToggleList()
	{
		EnsureCatalog();
		ShowPopup(catalog);
		if (catalog.activeSelf)
		{
			RebuildCatalog();
		}
	}

	public static void ToggleCarried()
	{
		EnsureCarried();
		ShowPopup(carriedPop);
		if (carriedPop.activeSelf)
		{
			FillItems();
		}
	}

	public static void ToggleBases()
	{
		EnsureBases();
		ShowPopup(basesPop);
		if (basesPop.activeSelf)
		{
			FillBases();
		}
	}

	private static void ShowPopup(GameObject popup)
	{
		popup.SetActive(!popup.activeSelf);
		if (popup.activeSelf)
		{
			popup.transform.SetAsLastSibling();
		}
	}

	public static void FillItems()
	{
		if ((UnityEngine.Object)(object)itemRows == (UnityEngine.Object)null)
		{
			return;
		}
		for (int num = itemRows.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)((Component)itemRows.GetChild(num)).gameObject);
		}
		List<string> list = ValheimMod.InventoryLines();
		if (list.Count == 0)
		{
			Header(itemRows, "Nothing in the inventory, or you are not in a world yet.");
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			object item = ValheimMod.carried[i];
			string label = list[i];
			GameObject row = New("carried", itemRows);
			Solid(row, Row);
			LayoutElement box = row.AddComponent<LayoutElement>();
			box.minHeight = 36f;
			box.preferredHeight = 36f;
			Text name = TextOf(row.transform, label, 14, (FontStyle)0, Ink, (TextAnchor)3);
			((Graphic)name).rectTransform.offsetMin = new Vector2(10f, 0f);
			((Graphic)name).rectTransform.offsetMax = new Vector2(-176f, 0f);
			object captured = item;
			PinButton(row.transform, "Q+", 52f, 168f, "Raise this item one quality, up to its max.", (UnityAction)delegate
			{
				ValheimMod.RaiseQuality(captured);
				FillItems();
			});
			PinButton(row.transform, "Stack", 52f, 112f, "Fill this stack to the item's max.", (UnityAction)delegate
			{
				ValheimMod.FillStack(captured);
				FillItems();
			});
			PinButton(row.transform, "Fix", 52f, 56f, "Repair this item.", (UnityAction)delegate
			{
				ValheimMod.RepairOne(captured);
				FillItems();
			});
		}
	}

	private static void PinButton(Transform parent, string text, float width, float fromRight, string tip, UnityAction click)
	{
		Button button = Button(parent, text, width, 26f);
		RectTransform rect = ((Component)button).GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(1f, 0.5f);
		rect.anchorMax = new Vector2(1f, 0.5f);
		rect.pivot = new Vector2(1f, 0.5f);
		rect.sizeDelta = new Vector2(width, 26f);
		rect.anchoredPosition = new Vector2(0f - fromRight, 0f);
		((UnityEvent)button.onClick).AddListener(click);
		Tip(((Component)button).gameObject, tip);
	}

	public static string ThemeText()
	{
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		return Window.r.ToString(invariantCulture) + "," + Window.g.ToString(invariantCulture) + "," + Window.b.ToString(invariantCulture) + "," + Accent.r.ToString(invariantCulture) + "," + Accent.g.ToString(invariantCulture) + "," + Accent.b.ToString(invariantCulture) + "," + Ink.r.ToString(invariantCulture) + "," + Ink.g.ToString(invariantCulture) + "," + Ink.b.ToString(invariantCulture);
	}

	public static void ReadTheme(string value)
	{
		if (value != null)
		{
			string[] array = value.Split(',');
			if (array.Length >= 9)
			{
				Window = new Color(Parse(array[0], Window.r), Parse(array[1], Window.g), Parse(array[2], Window.b), 0.96f);
				Accent = new Color(Parse(array[3], Accent.r), Parse(array[4], Accent.g), Parse(array[5], Accent.b), 1f);
				Ink = new Color(Parse(array[6], Ink.r), Parse(array[7], Ink.g), Parse(array[8], Ink.b), 1f);
			}
		}
	}

	private static float Parse(string text, float fallback)
	{
		float result;
		if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
		{
			return result;
		}
		return fallback;
	}

	public static void ShowMarkers(List<string> texts, List<Vector3> positions, List<Color> colors)
	{
		EnsureMarkers();
		Camera main = Camera.main;
		RectTransform canvasRect = markerCanvas.GetComponent<RectTransform>();
		int shown = 0;
		if ((UnityEngine.Object)(object)main != (UnityEngine.Object)null && texts != null && positions != null)
		{
			for (int i = 0; i < texts.Count && i < positions.Count; i++)
			{
				if (shown >= markerLabels.Length)
				{
					break;
				}
				Vector3 screen = main.WorldToScreenPoint(positions[i]);
				if (screen.z <= 0f)
				{
					continue;
				}
				Vector2 local;
				if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, new Vector2(screen.x, screen.y), null, out local))
				{
					continue;
				}
				Text label = markerLabels[shown];
				((Component)label).gameObject.SetActive(true);
				label.text = texts[i];
				((Graphic)label).color = (colors != null && i < colors.Count) ? colors[i] : Ink;
				((Graphic)label).rectTransform.anchoredPosition = local;
				shown++;
			}
		}
		for (int j = shown; j < markerLabels.Length; j++)
		{
			((Component)markerLabels[j]).gameObject.SetActive(false);
		}
	}

	private static void EnsureMarkers()
	{
		if (markerLabels != null)
		{
			return;
		}
		EnsureFont();
		markerCanvas = new GameObject("valheim_mod_esp");
		UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object)(object)markerCanvas);
		Canvas canvas = markerCanvas.AddComponent<Canvas>();
		canvas.renderMode = (RenderMode)0;
		canvas.sortingOrder = 4500;
		CanvasScaler scaler = markerCanvas.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = (CanvasScaler.ScaleMode)1;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.matchWidthOrHeight = 0.5f;
		markerRoot = markerCanvas.GetComponent<RectTransform>();
		markerLabels = (Text[])(object)new Text[40];
		for (int i = 0; i < markerLabels.Length; i++)
		{
			GameObject mark = New("mark", markerCanvas.transform);
			RectTransform rect = mark.GetComponent<RectTransform>();
			rect.anchorMin = new Vector2(0.5f, 0.5f);
			rect.anchorMax = new Vector2(0.5f, 0.5f);
			rect.pivot = new Vector2(0.5f, 0f);
			rect.sizeDelta = new Vector2(280f, 22f);
			Text text = mark.AddComponent<Text>();
			text.font = font;
			text.fontSize = 15;
			text.fontStyle = (FontStyle)1;
			text.alignment = (TextAnchor)4;
			text.horizontalOverflow = (HorizontalWrapMode)1;
			text.verticalOverflow = (VerticalWrapMode)1;
			((Graphic)text).raycastTarget = false;
			Outline outline = mark.AddComponent<Outline>();
			outline.effectColor = new Color(0f, 0f, 0f, 0.92f);
			outline.effectDistance = new Vector2(1.25f, -1.25f);
			mark.SetActive(false);
			markerLabels[i] = text;
		}
	}

	private static void EnsureCatalog()
	{
		if ((UnityEngine.Object)(object)catalog != (UnityEngine.Object)null)
		{
			return;
		}
		Transform header;
		catalog = MakePopup("catalog", "Item list", new Vector2(420f, 560f), new Vector2(280f, 0f), out header, out catalogRows, out catalogScroll);
		header.GetComponent<LayoutElement>().preferredHeight = 78f;
		((UnityEvent<string>)(object)(catalogSearch = Field(header, "Search", "")).onValueChanged).AddListener((UnityAction<string>)delegate(string value)
		{
			catalogQuery = ((value == null) ? "" : value);
			RebuildCatalog();
		});
		catalog.SetActive(false);
	}

	private static void EnsureCarried()
	{
		if ((UnityEngine.Object)(object)carriedPop != (UnityEngine.Object)null)
		{
			return;
		}
		Transform header;
		ScrollRect scroll;
		carriedPop = MakePopup("carriedpop", "Carried items", new Vector2(460f, 480f), new Vector2(-280f, 20f), out header, out itemRows, out scroll);
		Header(header, "Q+ raises quality. Stack fills the pile. Fix repairs that one item.");
		header.GetComponent<LayoutElement>().preferredHeight = 28f;
		carriedPop.SetActive(false);
	}

	private static void EnsureBases()
	{
		if ((UnityEngine.Object)(object)basesPop != (UnityEngine.Object)null)
		{
			return;
		}
		Transform header;
		ScrollRect scroll;
		basesPop = MakePopup("basespop", "Bases", new Vector2(460f, 520f), new Vector2(280f, -30f), out header, out baseRows, out scroll);
		basesScroll = scroll;
		Header(header, "Drag the grip to reorder. Edit the name, then click away. Go teleports. Here saves where you stand.");
		header.GetComponent<LayoutElement>().preferredHeight = 28f;
		basesPop.SetActive(false);
	}

	private static GameObject MakePopup(string id, string title, Vector2 size, Vector2 pos, out Transform header, out Transform rows, out ScrollRect scroll)
	{
		GameObject popup = New(id, root.transform);
		RectTransform panel = popup.GetComponent<RectTransform>();
		panel.anchorMin = new Vector2(0.5f, 0.5f);
		panel.anchorMax = new Vector2(0.5f, 0.5f);
		panel.pivot = new Vector2(0.5f, 0.5f);
		panel.sizeDelta = size;
		panel.anchoredPosition = pos;
		Solid(popup, Window);
		GameObject titleBar = TopBar("title", popup.transform, 0f, 36f);
		Solid(titleBar, HeaderBg);
		Text titleText = TextOf(titleBar.transform, title, 16, (FontStyle)1, Ink, (TextAnchor)3);
		((Graphic)titleText).rectTransform.offsetMin = new Vector2(12f, 0f);
		((Graphic)titleText).rectTransform.offsetMax = new Vector2(-84f, 0f);
		RectTransform captured = panel;
		Drag(titleBar, (UnityAction<PointerEventData>)delegate(PointerEventData ped)
		{
			Nudge(captured, ped.delta);
		});
		Button close = Button(titleBar.transform, "Close", 64f, 24f);
		RectTransform closeRect = ((Component)close).GetComponent<RectTransform>();
		closeRect.anchorMin = new Vector2(1f, 0.5f);
		closeRect.anchorMax = new Vector2(1f, 0.5f);
		closeRect.pivot = new Vector2(1f, 0.5f);
		closeRect.anchoredPosition = new Vector2(-8f, 0f);
		closeRect.sizeDelta = new Vector2(64f, 24f);
		GameObject capturedPopup = popup;
		((UnityEvent)close.onClick).AddListener((UnityAction)delegate
		{
			capturedPopup.SetActive(false);
		});
		GameObject body = Stretch("body", popup.transform, 8f, 8f, 44f, 16f);
		VerticalLayoutGroup column = body.AddComponent<VerticalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)column).spacing = 6f;
		((HorizontalOrVerticalLayoutGroup)column).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)column).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)column).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)column).childForceExpandHeight = false;
		GameObject head = New("head", body.transform);
		LayoutElement headBox = head.AddComponent<LayoutElement>();
		headBox.flexibleHeight = 0f;
		VerticalLayoutGroup headColumn = head.AddComponent<VerticalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)headColumn).spacing = 4f;
		((HorizontalOrVerticalLayoutGroup)headColumn).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)headColumn).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)headColumn).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)headColumn).childForceExpandHeight = false;
		header = head.transform;
		GameObject scroller = New("scroll", body.transform);
		LayoutElement scrollBox = scroller.AddComponent<LayoutElement>();
		scrollBox.flexibleHeight = 1f;
		scrollBox.minHeight = 120f;
		scroll = scroller.AddComponent<ScrollRect>();
		scroll.horizontal = false;
		scroll.movementType = (ScrollRect.MovementType)2;
		scroll.scrollSensitivity = ValheimMod.menuScroll;
		extraScrolls.Add(scroll);
		GameObject viewport = Stretch("viewport", scroller.transform, 0f, 0f, 0f, 0f);
		viewport.AddComponent<RectMask2D>();
		Image hit = viewport.AddComponent<Image>();
		((Graphic)hit).color = new Color(0f, 0f, 0f, 0.01f);
		scroll.viewport = viewport.GetComponent<RectTransform>();
		GameObject content = Content(viewport.transform);
		scroll.content = content.GetComponent<RectTransform>();
		rows = content.transform;
		GameObject grip = New("resize", popup.transform);
		RectTransform gripRect = grip.GetComponent<RectTransform>();
		gripRect.anchorMin = new Vector2(1f, 0f);
		gripRect.anchorMax = new Vector2(1f, 0f);
		gripRect.pivot = new Vector2(1f, 0f);
		gripRect.sizeDelta = new Vector2(28f, 28f);
		gripRect.anchoredPosition = new Vector2(-4f, 4f);
		((Graphic)grip.AddComponent<Image>()).color = new Color(0f, 0f, 0f, 0f);
		Text gripMark = TextOf(grip.transform, "/", 18, (FontStyle)1, Muted, (TextAnchor)4);
		((Graphic)gripMark).rectTransform.anchorMin = Vector2.zero;
		((Graphic)gripMark).rectTransform.anchorMax = Vector2.one;
		((Graphic)gripMark).rectTransform.offsetMin = Vector2.zero;
		((Graphic)gripMark).rectTransform.offsetMax = Vector2.zero;
		Drag(grip, (UnityAction<PointerEventData>)delegate(PointerEventData ped)
		{
			Grow(captured, ped.delta);
		});
		return popup;
	}

	private static void Nudge(RectTransform target, Vector2 delta)
	{
		target.SetAsLastSibling();
		target.anchoredPosition += delta / PopupScale();
	}

	private static void Grow(RectTransform target, Vector2 delta)
	{
		Vector2 size = target.sizeDelta + new Vector2(delta.x, 0f - delta.y) / PopupScale();
		size.x = Mathf.Clamp(size.x, 320f, 920f);
		size.y = Mathf.Clamp(size.y, 280f, 900f);
		target.sizeDelta = size;
	}

	private static float PopupScale()
	{
		float num = root.GetComponent<Canvas>().scaleFactor;
		if (num < 0.01f)
		{
			num = 1f;
		}
		return num;
	}

	private static void RebuildCatalog()
	{
		if (catPrefabs.Count == 0)
		{
			ValheimMod.CollectItems(catPrefabs, catLabels, catKinds);
		}
		for (int num = catalogRows.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)((Component)catalogRows.GetChild(num)).gameObject);
		}
		if ((UnityEngine.Object)(object)catalogScroll != (UnityEngine.Object)null)
		{
			catalogScroll.scrollSensitivity = ValheimMod.menuScroll;
		}
		string text = catalogQuery == null ? "" : catalogQuery.Trim().ToLowerInvariant();
		if (ValheimMod.recentSpawns.Count > 0 && text.Length == 0)
		{
			Header(catalogRows, "Recent");
			for (int i = 0; i < ValheimMod.recentSpawns.Count; i++)
			{
				string recent = ValheimMod.recentSpawns[i];
				CatalogLine(recent, "", "Spawn this again.", recent);
			}
		}
		if (text.Length == 0)
		{
			Header(catalogRows, "Type at least 2 letters. Names only, not a dump of every item.");
			return;
		}
		if (text.Length < 2)
		{
			Header(catalogRows, "One more letter.");
			return;
		}
		int num2 = 0;
		for (int pass = 0; pass < 2; pass++)
		{
			for (int num3 = 0; num3 < catPrefabs.Count; num3++)
			{
				string prefab = catPrefabs[num3];
				string label = catLabels[num3];
				string labelLow = label.ToLowerInvariant();
				string prefabLow = prefab.ToLowerInvariant();
				bool nameHit = labelLow.IndexOf(text) >= 0;
				bool idHit = prefabLow.IndexOf(text) >= 0;
				if (pass == 0 && !nameHit)
				{
					continue;
				}
				if (pass == 1 && (nameHit || !idHit))
				{
					continue;
				}
				string captured = prefab;
				string shown = nameHit ? label : label + "  (" + prefab + ")";
				CatalogLine(shown, catKinds[num3], prefab, captured);
				num2++;
				if (num2 >= 40)
				{
					break;
				}
			}
			if (num2 >= 40)
			{
				break;
			}
		}
		if (num2 == 0)
		{
			Header(catalogRows, "No matches.");
		}
	}

	private static void CatalogLine(string label, string kind, string tip, string prefab)
	{
		GameObject row = New("pick", catalogRows);
		Solid(row, Row);
		LayoutElement box = row.AddComponent<LayoutElement>();
		box.minHeight = 32f;
		box.preferredHeight = 32f;
		Button button = row.AddComponent<Button>();
		Image graphic = row.GetComponent<Image>();
		((Selectable)button).targetGraphic = (Graphic)(object)graphic;
		Text name = TextOf(row.transform, label, 15, (FontStyle)0, Ink, (TextAnchor)3);
		((Graphic)name).rectTransform.offsetMin = new Vector2(12f, 0f);
		((Graphic)name).rectTransform.offsetMax = new Vector2(kind.Length == 0 ? -12f : -48f, 0f);
		if (kind.Length > 0)
		{
			Text tag = TextOf(row.transform, kind, 12, (FontStyle)0, Muted, (TextAnchor)5);
			((Graphic)tag).rectTransform.offsetMin = new Vector2(-52f, 0f);
			((Graphic)tag).rectTransform.offsetMax = new Vector2(-8f, 0f);
			((Graphic)tag).raycastTarget = false;
		}
		string captured = prefab;
		((UnityEvent)button.onClick).AddListener((UnityAction)delegate
		{
			ValheimMod.spawnName = captured;
			ValheimMod.Spawn();
		});
		Tip(row, tip);
	}

	public static void FillBases()
	{
		if ((UnityEngine.Object)(object)baseRows == (UnityEngine.Object)null)
		{
			return;
		}
		for (int num = baseRows.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)((Component)baseRows.GetChild(num)).gameObject);
		}
		string where = ValheimMod.BaseWhere();
		if (where.Length == 0)
		{
			Header(baseRows, "Join a world. Each server keeps its own bases.");
			return;
		}
		Header(baseRows, where);
		InputField newName = Field(baseRows, "New base name", ValheimMod.baseName);
		((UnityEvent<string>)(object)newName.onEndEdit).AddListener((UnityAction<string>)delegate(string value)
		{
			ValheimMod.baseName = value;
		});
		Action(baseRows, "New base here", "Stores where you are standing under the name above.", (UnityAction)delegate
		{
			ValheimMod.SaveBase();
		}, 39);
		if (ValheimMod.bases.Count == 0)
		{
			Header(baseRows, "No bases saved on this server.");
			return;
		}
		for (int i = 0; i < ValheimMod.bases.Count; i++)
		{
			int index = i;
			ValheimMod.BaseSpot spot = ValheimMod.bases[i];
			GameObject row = New("base", baseRows);
			Solid(row, Row);
			LayoutElement box = row.AddComponent<LayoutElement>();
			box.minHeight = 40f;
			box.preferredHeight = 40f;
			GameObject grip = New("grip", row.transform);
			RectTransform gripRect = grip.GetComponent<RectTransform>();
			gripRect.anchorMin = new Vector2(0f, 0.5f);
			gripRect.anchorMax = new Vector2(0f, 0.5f);
			gripRect.pivot = new Vector2(0f, 0.5f);
			gripRect.sizeDelta = new Vector2(28f, 28f);
			gripRect.anchoredPosition = new Vector2(6f, 0f);
			Image gripImage = grip.AddComponent<Image>();
			((Graphic)gripImage).color = new Color(0f, 0f, 0f, 0f);
			Text gripMark = TextOf(grip.transform, "::", 14, (FontStyle)1, Muted, (TextAnchor)4);
			((Graphic)gripMark).rectTransform.anchorMin = Vector2.zero;
			((Graphic)gripMark).rectTransform.anchorMax = Vector2.one;
			((Graphic)gripMark).rectTransform.offsetMin = Vector2.zero;
			((Graphic)gripMark).rectTransform.offsetMax = Vector2.zero;
			HookBaseDrag(grip, index);
			GameObject fieldGo = New("name", row.transform);
			RectTransform fieldRect = fieldGo.GetComponent<RectTransform>();
			fieldRect.anchorMin = new Vector2(0f, 0.5f);
			fieldRect.anchorMax = new Vector2(1f, 0.5f);
			fieldRect.pivot = new Vector2(0.5f, 0.5f);
			fieldRect.offsetMin = new Vector2(38f, -14f);
			fieldRect.offsetMax = new Vector2(-158f, 14f);
			Image fieldBg = fieldGo.AddComponent<Image>();
			((Graphic)fieldBg).color = new Color(0.1f, 0.11f, 0.13f, 1f);
			Text fieldText = TextOf(fieldGo.transform, spot.name, 15, (FontStyle)0, Ink, (TextAnchor)3);
			((Graphic)fieldText).rectTransform.offsetMin = new Vector2(8f, 0f);
			((Graphic)fieldText).rectTransform.offsetMax = new Vector2(-8f, 0f);
			InputField field = fieldGo.AddComponent<InputField>();
			field.textComponent = fieldText;
			field.text = spot.name;
			ArmInput(field);
			((UnityEvent<string>)(object)field.onEndEdit).AddListener((UnityAction<string>)delegate(string value)
			{
				ValheimMod.RenameBase(index, value);
			});
			PinButton(row.transform, "Go", 40f, 112f, "Teleport here. Inventory and skills stay.", (UnityAction)delegate
			{
				ValheimMod.TeleportBase(index);
			});
			PinButton(row.transform, "Here", 52f, 56f, "Save this base at your current position.", (UnityAction)delegate
			{
				ValheimMod.RepositionBase(index);
			});
			PinButton(row.transform, "X", 28f, 8f, "Delete this saved base.", (UnityAction)delegate
			{
				ValheimMod.RemoveBase(index);
			});
		}
	}

	private static void HookBaseDrag(GameObject grip, int index)
	{
		EventTrigger trigger = grip.AddComponent<EventTrigger>();
		int captured = index;
		AddForward(trigger, (EventTriggerType)13, (UnityAction<BaseEventData>)delegate
		{
			baseDragFrom = captured;
			if ((UnityEngine.Object)(object)basesScroll != (UnityEngine.Object)null)
			{
				basesScroll.vertical = false;
			}
		});
		AddForward(trigger, (EventTriggerType)14, (UnityAction<BaseEventData>)delegate(BaseEventData data)
		{
			if ((UnityEngine.Object)(object)basesScroll != (UnityEngine.Object)null)
			{
				basesScroll.vertical = true;
			}
			int from = baseDragFrom;
			baseDragFrom = -1;
			int target = BaseIndexAt((PointerEventData)data);
			if (from >= 0 && target >= 0 && from != target)
			{
				ValheimMod.MoveBase(from, target);
			}
		});
	}

	private static int BaseIndexAt(PointerEventData ped)
	{
		if ((UnityEngine.Object)(object)baseRows == (UnityEngine.Object)null)
		{
			return -1;
		}
		Camera cam = ped.pressEventCamera;
		int best = -1;
		float bestDist = 99999f;
		for (int i = 0; i < baseRows.childCount; i++)
		{
			RectTransform rect = (RectTransform)baseRows.GetChild(i);
			if (RectTransformUtility.RectangleContainsScreenPoint(rect, ped.position, cam))
			{
				return i;
			}
			Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, ((Transform)rect).position);
			float dist = Mathf.Abs(screen.y - ped.position.y);
			if (dist < bestDist)
			{
				bestDist = dist;
				best = i;
			}
		}
		return best;
	}
}
