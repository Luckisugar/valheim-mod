using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
// The chest objects stay unnamed as world pieces. Container.Awake needs a ZDO, so it is skipped.
public static partial class ValheimMod
{
	private const int GhostWidth = 8;

	private const int GhostHeight = 12;

	private const int TrashWidth = 8;

	private const int TrashHeight = 2;

	private static readonly Dictionary<string, string> ghostSaved = new Dictionary<string, string>();

	private static readonly Dictionary<string, string> trashSaved = new Dictionary<string, string>();

	private static object ghostInventory;

	private static object trashInventory;

	private static Component ghostContainer;

	private static Component trashContainer;

	private static string chestLiveKey = "";

	private static bool chestFileLoaded;

	private static bool chestDirty;

	private static bool chestLoading;

	private static bool chestWatching;

	private static bool trashOpen;

	private static bool ghostOpen;

	private static float chestSaveClock;

	private static float chestGridSpace = -1f;

	private static bool chestRelayout;

	private static bool chestFitting;

	private static bool chestRectSaved;

	private static bool chestFrameApplied;

	private static bool chestButtonsApplied;

	private static Vector2 chestOffsetMin;

	private static Vector2 chestOffsetMax;

	private static Vector2 chestSizeDelta;

	private static Vector2 chestAnchorMin;

	private static Vector2 chestAnchorMax;

	private static bool gridWidgetSaved;

	private static Vector2 gridWidgetMin;

	private static Vector2 gridWidgetMax;

	private static Vector2 gridWidgetPivot;

	private static Vector2 gridWidgetPos;

	private static Vector2 gridWidgetSize;

	private static bool buttonSeatSaved;

	private static Vector2 takeMin;

	private static Vector2 takeMax;

	private static Vector2 takePivot;

	private static Vector2 takePos;

	private static Vector2 takeSize;

	private static Vector2 stackMin;

	private static Vector2 stackMax;

	private static Vector2 stackPivot;

	private static Vector2 stackPos;

	private static Vector2 stackSize;

	public static void OpenGhost()
	{
		OpenHeld(false);
	}

	public static void OpenTrash()
	{
		OpenHeld(true);
	}

	public static void SaveChests()
	{
		try
		{
			if (!chestFileLoaded && !chestDirty && ghostInventory == null)
			{
				return;
			}
			SaveChestFileNow();
		}
		catch (Exception ex)
		{
			Log("chest save: " + ex.Message);
		}
	}

	public static bool ChestAwake(object __instance)
	{
		Component component = __instance as Component;
		if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null && component.gameObject.name.StartsWith("valheim-mod-chest"))
		{
			return false;
		}
		return true;
	}

	public static bool ChestIsOwner(object __instance, ref bool __result)
	{
		if (!IsHeldChest(__instance))
		{
			return true;
		}
		__result = true;
		return false;
	}

	public static bool ChestSkipUse(object __instance)
	{
		return !IsHeldChest(__instance);
	}

	public static void ParkChests(object __instance)
	{
		try
		{
			if (chestFitting)
			{
				return;
			}
			object current = FieldValue(__instance, "m_currentContainer");
			object grid = FieldValue(__instance, "m_containerGrid");
			Component widget = grid as Component;
			RectTransform panel = FieldValue(__instance, "m_container") as RectTransform;
			if (IsGhostContainer(current))
			{
				if ((UnityEngine.Object)(object)widget != (UnityEngine.Object)null)
				{
					widget.transform.localScale = Vector3.one;
				}
				RememberPanel(panel);
				ApplyIronFrame(panel, widget);
				chestFrameApplied = true;
			}
			else if (chestFrameApplied)
			{
				RestoreIronFrame(panel, widget);
				chestFrameApplied = false;
			}
			if (!IsHeldChest(current))
			{
				return;
			}
			Park(current as Component);
		}
		catch (Exception ex)
		{
			Log("chest park: " + ex.Message);
		}
	}

	public static void FitChestGrid(object __instance)
	{
		try
		{
			if (chestFitting)
			{
				return;
			}
			object current = FieldValue(__instance, "m_currentContainer");
			if (IsGhostContainer(current))
			{
				SeatButtons(__instance);
				chestButtonsApplied = true;
				if (chestRelayout)
				{
					chestRelayout = false;
					chestFitting = true;
					try
					{
						Canvas.ForceUpdateCanvases();
						object grid = FieldValue(__instance, "m_containerGrid");
						object inventory = (grid == null) ? null : FieldValue(grid, "m_inventory");
						if (grid != null && inventory != null && player != null)
						{
							FieldSet(grid, "m_width", -1);
							FieldSet(grid, "m_height", -1);
							Call(grid, "UpdateInventory", inventory, player, null);
						}
					}
					finally
					{
						chestFitting = false;
					}
				}
			}
			else if (chestButtonsApplied)
			{
				RestoreButtons(__instance);
				chestButtonsApplied = false;
			}
		}
		catch (Exception ex)
		{
			Log("chest fit: " + ex.Message);
		}
	}

	public static void WatchChests()
	{
		if (chestWatching)
		{
			return;
		}
		chestWatching = true;
		try
		{
			if (ghostInventory == null && trashInventory == null)
			{
				return;
			}
			string next = ChestKey();
			if (next.Length > 0 && next != chestLiveKey)
			{
				SwitchTo(next);
			}
			Park(ghostContainer);
			Park(trashContainer);
			object current = CurrentContainer();
			bool trashNow = trashContainer != null && object.ReferenceEquals(current, trashContainer);
			if (trashOpen && !trashNow)
			{
				WipeTrash();
				SaveChestFileNow();
			}
			trashOpen = trashNow;
			bool ghostNow = ghostContainer != null && object.ReferenceEquals(current, ghostContainer);
			if (ghostOpen && !ghostNow)
			{
				SaveChestFileNow();
			}
			else if (chestDirty)
			{
				chestSaveClock += 0.05f;
				if (chestSaveClock >= 0.5f)
				{
					SaveChestFileNow();
				}
			}
			ghostOpen = ghostNow;
		}
		catch (Exception ex)
		{
			Log("chest: " + ex.Message);
		}
		finally
		{
			chestWatching = false;
		}
	}

	private static void OpenHeld(bool trash)
	{
		try
		{
			if (player == null)
			{
				Note("chest skipped, no local player");
				return;
			}
			string key = ChestKey();
			if (key.Length == 0)
			{
				Note("chest skipped, no world");
				return;
			}
			LoadChestFile();
			if (ghostInventory == null || trashInventory == null)
			{
				ghostInventory = MakeInventory("Ghost chest", GhostWidth, GhostHeight);
				trashInventory = MakeInventory("Delete chest", TrashWidth, TrashHeight);
				chestLiveKey = "";
			}
			if (ghostInventory == null || trashInventory == null)
			{
				Note("chest skipped, inventory missing");
				return;
			}
			if (key != chestLiveKey)
			{
				SwitchTo(key);
			}
			EnsureContainers();
			Component container = trash ? trashContainer : ghostContainer;
			if ((UnityEngine.Object)(object)container == (UnityEngine.Object)null)
			{
				Note("chest skipped, window missing");
				return;
			}
			Park(container);
			object gui = Instance("InventoryGui");
			if (gui == null)
			{
				Note("chest skipped, no inventory window");
				return;
			}
			ValheimMenu.CloseIfOpen();
			Call(gui, "Show", container, 1);
			Cursor.lockState = (CursorLockMode)0;
			Cursor.visible = true;
			WatchChests();
			Note(trash ? "delete chest" : "ghost chest");
		}
		catch (Exception ex)
		{
			Note("chest: " + ex.Message);
		}
	}

	private static void SwitchTo(string key)
	{
		if (chestLiveKey.Length > 0)
		{
			CaptureLive();
			SaveChestFileNow();
		}
		chestLiveKey = key;
		chestLoading = true;
		try
		{
			Call(ghostInventory, "RemoveAll");
			Call(trashInventory, "RemoveAll");
		}
		finally
		{
			chestLoading = false;
		}
		string packed;
		if (ghostSaved.TryGetValue(key, out packed))
		{
			Unpack(ghostInventory, packed);
		}
		if (trashSaved.TryGetValue(key, out packed))
		{
			Unpack(trashInventory, packed);
		}
		Point(ghostContainer, ghostInventory);
		Point(trashContainer, trashInventory);
	}

	private static void EnsureContainers()
	{
		if ((UnityEngine.Object)(object)ghostContainer == (UnityEngine.Object)null)
		{
			ghostContainer = MakeContainer("valheim-mod-chest-ghost", "Ghost chest", GhostWidth, GhostHeight);
		}
		if ((UnityEngine.Object)(object)trashContainer == (UnityEngine.Object)null)
		{
			trashContainer = MakeContainer("valheim-mod-chest-delete", "Delete chest", TrashWidth, TrashHeight);
		}
		Point(ghostContainer, ghostInventory);
		Point(trashContainer, trashInventory);
	}

	private static Component MakeContainer(string objectName, string title, int width, int height)
	{
		Type type = FindType("Container");
		if (type == null)
		{
			return null;
		}
		GameObject go = new GameObject(objectName);
		UnityEngine.Object.DontDestroyOnLoad(go);
		go.hideFlags = (HideFlags)1;
		Component component = go.AddComponent(type) as Component;
		FieldInfo nameField = Field(type, "m_name");
		if (nameField != null)
		{
			nameField.SetValue(component, title);
		}
		FieldInfo widthField = Field(type, "m_width");
		if (widthField != null)
		{
			widthField.SetValue(component, width);
		}
		FieldInfo heightField = Field(type, "m_height");
		if (heightField != null)
		{
			heightField.SetValue(component, height);
		}
		return component;
	}

	private static object MakeInventory(string title, int width, int height)
	{
		Type type = FindType("Inventory");
		if (type == null)
		{
			return null;
		}
		ConstructorInfo ctor = type.GetConstructor(new Type[4]
		{
			typeof(string),
			typeof(Sprite),
			typeof(int),
			typeof(int)
		});
		if (ctor == null)
		{
			Log("chest missing inventory ctor");
			return null;
		}
		object inventory = ctor.Invoke(new object[4] { title, null, width, height });
		FieldInfo field = type.GetField("m_onChanged", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null)
		{
			Action prior = field.GetValue(inventory) as Action;
			field.SetValue(inventory, (Action)Delegate.Combine(prior, new Action(MarkChestDirty)));
		}
		return inventory;
	}

	private static void Point(Component container, object inventory)
	{
		if ((UnityEngine.Object)(object)container == (UnityEngine.Object)null || inventory == null)
		{
			return;
		}
		FieldInfo field = Field(container.GetType(), "m_inventory");
		if (field != null)
		{
			field.SetValue(container, inventory);
		}
	}

	private static void WipeTrash()
	{
		if (trashInventory == null)
		{
			return;
		}
		chestLoading = true;
		try
		{
			Call(trashInventory, "RemoveAll");
		}
		finally
		{
			chestLoading = false;
		}
		chestDirty = true;
	}

	private static void MarkChestDirty()
	{
		if (!chestLoading)
		{
			chestDirty = true;
		}
	}

	private static void Park(Component container)
	{
		Component body = player as Component;
		if ((UnityEngine.Object)(object)container == (UnityEngine.Object)null || (UnityEngine.Object)(object)body == (UnityEngine.Object)null)
		{
			return;
		}
		container.transform.position = body.transform.position;
	}

	private static object CurrentContainer()
	{
		object gui = Instance("InventoryGui");
		return FieldValue(gui, "m_currentContainer");
	}

	private static bool IsHeldChest(object instance)
	{
		if (instance == null)
		{
			return false;
		}
		if (ghostContainer != null && object.ReferenceEquals(instance, ghostContainer))
		{
			return true;
		}
		return trashContainer != null && object.ReferenceEquals(instance, trashContainer);
	}

	private static string ChestKey()
	{
		string world = CurrentServerKey();
		if (world.Length == 0)
		{
			return "";
		}
		Type gameType = FindType("Game");
		object game = StaticField(gameType, "instance");
		object profile = Call(game, "GetPlayerProfile");
		object idObj = Call(profile, "GetPlayerID");
		if (idObj is long)
		{
			return world + "c" + ((long)idObj).ToString(CultureInfo.InvariantCulture);
		}
		if (idObj is ulong)
		{
			return world + "c" + ((ulong)idObj).ToString(CultureInfo.InvariantCulture);
		}
		return "";
	}

	private static string ChestPath()
	{
		return Path.Combine(Path.GetDirectoryName(ConfigPath()), "valheim-mod-chests.cfg");
	}

	private static void LoadChestFile()
	{
		if (chestFileLoaded)
		{
			return;
		}
		chestFileLoaded = true;
		string path = ChestPath();
		if (!File.Exists(path))
		{
			return;
		}
		string[] lines = File.ReadAllLines(path);
		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i].Trim();
			if (line.Length == 0 || line[0] == '#')
			{
				continue;
			}
			string[] parts = line.Split(new char[1] { '|' }, 3);
			if (parts.Length < 3 || parts[1].Length == 0)
			{
				continue;
			}
			if (parts[0] == "g")
			{
				ghostSaved[parts[1]] = parts[2];
			}
			else if (parts[0] == "d")
			{
				trashSaved[parts[1]] = parts[2];
			}
		}
	}

	private static void SaveChestFileNow()
	{
		if (!chestFileLoaded)
		{
			LoadChestFile();
		}
		CaptureLive();
		Dictionary<string, bool> keys = new Dictionary<string, bool>();
		foreach (string key in ghostSaved.Keys)
		{
			keys[key] = true;
		}
		foreach (string key2 in trashSaved.Keys)
		{
			keys[key2] = true;
		}
		StringBuilder builder = new StringBuilder();
		builder.AppendLine("# Ghost and delete chests. One line per character and world.");
		foreach (string key3 in keys.Keys)
		{
			string ghost;
			if (ghostSaved.TryGetValue(key3, out ghost) && ghost.Length > 0)
			{
				builder.Append("g|");
				builder.Append(key3);
				builder.Append('|');
				builder.AppendLine(ghost);
			}
			string trash;
			if (trashSaved.TryGetValue(key3, out trash) && trash.Length > 0)
			{
				builder.Append("d|");
				builder.Append(key3);
				builder.Append('|');
				builder.AppendLine(trash);
			}
		}
		File.WriteAllText(ChestPath(), builder.ToString(), new UTF8Encoding(false));
		chestDirty = false;
		chestSaveClock = 0f;
	}

	private static void CaptureLive()
	{
		if (chestLiveKey.Length == 0)
		{
			return;
		}
		if (ghostInventory != null)
		{
			ghostSaved[chestLiveKey] = Pack(ghostInventory);
		}
		if (trashInventory != null)
		{
			trashSaved[chestLiveKey] = Pack(trashInventory);
		}
	}

	private static string Pack(object inventory)
	{
		Type type = FindType("ZPackage");
		if (type == null || inventory == null)
		{
			return "";
		}
		object pkg = Activator.CreateInstance(type);
		Call(inventory, "Save", pkg);
		object text = Call(pkg, "GetBase64");
		return (text as string) ?? "";
	}

	private static void Unpack(object inventory, string packed)
	{
		if (inventory == null || packed == null || packed.Length == 0)
		{
			return;
		}
		try
		{
			Type type = FindType("ZPackage");
			ConstructorInfo ctor = (type == null) ? null : type.GetConstructor(new Type[1] { typeof(string) });
			if (ctor == null)
			{
				Log("chest missing package ctor");
				return;
			}
			object pkg = ctor.Invoke(new object[1] { packed });
			chestLoading = true;
			try
			{
				Call(inventory, "Load", pkg);
			}
			finally
			{
				chestLoading = false;
			}
		}
		catch (Exception ex)
		{
			Log("chest load: " + ex.Message);
			chestLoading = true;
			try
			{
				Call(inventory, "RemoveAll");
			}
			finally
			{
				chestLoading = false;
			}
		}
	}

	private static bool GhostIsOpen()
	{
		object current = CurrentContainer();
		return ghostContainer != null && object.ReferenceEquals(current, ghostContainer);
	}

	private static bool IsGhostContainer(object instance)
	{
		return ghostContainer != null && object.ReferenceEquals(instance, ghostContainer);
	}


	private static float GridSpace(object grid)
	{
		if (chestGridSpace < 0f && grid != null)
		{
			chestGridSpace = GetFloat(grid, "m_elementSpace");
		}
		if (chestGridSpace <= 0f)
		{
			chestGridSpace = 70f;
		}
		return chestGridSpace;
	}

	private static void RememberPanel(RectTransform panel)
	{
		if (chestRectSaved || (UnityEngine.Object)(object)panel == (UnityEngine.Object)null)
		{
			return;
		}
		chestRectSaved = true;
		chestOffsetMin = panel.offsetMin;
		chestOffsetMax = panel.offsetMax;
		chestSizeDelta = panel.sizeDelta;
		chestAnchorMin = panel.anchorMin;
		chestAnchorMax = panel.anchorMax;
	}

	private static void ApplyIronFrame(RectTransform panel, Component grid)
	{
		if ((UnityEngine.Object)(object)panel == (UnityEngine.Object)null || (UnityEngine.Object)(object)grid == (UnityEngine.Object)null)
		{
			return;
		}
		ReleaseChestView(grid);
		DropNamed(panel, "valheim-mod-chest-hbar");
		DropNamed(panel, "valheim-mod-chest-vbar");
		Canvas.ForceUpdateCanvases();
		float space = GridSpace(grid);
		float gridW = GhostWidth * space;
		float gridH = GhostHeight * space;
		RectTransform gridRect = grid.GetComponent<RectTransform>();
		bool resized = false;
		if ((UnityEngine.Object)(object)gridRect != (UnityEngine.Object)null)
		{
			if (!gridWidgetSaved)
			{
				gridWidgetSaved = true;
				gridWidgetMin = gridRect.anchorMin;
				gridWidgetMax = gridRect.anchorMax;
				gridWidgetPivot = gridRect.pivot;
				gridWidgetPos = gridRect.anchoredPosition;
				gridWidgetSize = gridRect.sizeDelta;
			}
			resized = Mathf.Abs(gridRect.rect.width - gridW) > 2f || Mathf.Abs(gridRect.rect.height - gridH) > 2f;
			SetRectSize(gridRect, gridW, gridH);
		}
		SetRectSize(panel, gridW + 80f, gridH + 150f);
		if (resized)
		{
			FieldSet(grid, "m_width", -1);
			FieldSet(grid, "m_height", -1);
			chestRelayout = true;
		}
	}

	private static void SetRectSize(RectTransform rect, float width, float height)
	{
		if ((UnityEngine.Object)(object)rect == (UnityEngine.Object)null)
		{
			return;
		}
		RectTransform parentRect = rect.parent as RectTransform;
		float parentW = 0f;
		float parentH = 0f;
		if ((UnityEngine.Object)(object)parentRect != (UnityEngine.Object)null)
		{
			parentW = parentRect.rect.width;
			parentH = parentRect.rect.height;
		}
		float spanX = rect.anchorMax.x - rect.anchorMin.x;
		float spanY = rect.anchorMax.y - rect.anchorMin.y;
		rect.sizeDelta = new Vector2(width - parentW * spanX, height - parentH * spanY);
	}

	private static void ReleaseChestView(Component grid)
	{
		RectTransform root = FieldValue(grid, "m_gridRoot") as RectTransform;
		if ((UnityEngine.Object)(object)root == (UnityEngine.Object)null)
		{
			return;
		}
		Transform parent = root.parent;
		if ((UnityEngine.Object)(object)parent == (UnityEngine.Object)null || parent.name != "valheim-mod-chest-view")
		{
			return;
		}
		root.SetParent(grid.transform, false);
		UnityEngine.Object.Destroy((UnityEngine.Object)(object)((Component)parent).gameObject);
	}

	private static void RestoreIronFrame(RectTransform panel, Component grid)
	{
		if (chestRectSaved && (UnityEngine.Object)(object)panel != (UnityEngine.Object)null && object.ReferenceEquals(panel.gameObject, ((Component)(FieldValue(Instance("InventoryGui"), "m_container") as Component)).gameObject))
		{
			panel.anchorMin = chestAnchorMin;
			panel.anchorMax = chestAnchorMax;
			panel.offsetMin = chestOffsetMin;
			panel.offsetMax = chestOffsetMax;
			panel.sizeDelta = chestSizeDelta;
		}
		if ((UnityEngine.Object)(object)grid == (UnityEngine.Object)null || !object.ReferenceEquals(grid, FieldValue(Instance("InventoryGui"), "m_containerGrid")))
		{
			return;
		}
		RectTransform gridRect = grid.GetComponent<RectTransform>();
		if (gridWidgetSaved && (UnityEngine.Object)(object)gridRect != (UnityEngine.Object)null)
		{
			gridRect.anchorMin = gridWidgetMin;
			gridRect.anchorMax = gridWidgetMax;
			gridRect.pivot = gridWidgetPivot;
			gridRect.anchoredPosition = gridWidgetPos;
			gridRect.sizeDelta = gridWidgetSize;
		}
	}

	private static void DropNamed(RectTransform panel, string name)
	{
		if ((UnityEngine.Object)(object)panel == (UnityEngine.Object)null)
		{
			return;
		}
		List<GameObject> drop = new List<GameObject>();
		Transform[] found = panel.GetComponentsInChildren<Transform>(true);
		for (int i = 0; i < found.Length; i++)
		{
			if (found[i].name == name)
			{
				drop.Add(found[i].gameObject);
			}
		}
		for (int j = 0; j < drop.Count; j++)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)drop[j]);
		}
	}

	private static void SeatButtons(object gui)
	{
		SeatOne(FieldValue(gui, "m_takeAllButton"), true);
		SeatOne(FieldValue(gui, "m_stackAllButton"), false);
	}

	private static void SeatOne(object button, bool take)
	{
		Component widget = button as Component;
		if ((UnityEngine.Object)(object)widget == (UnityEngine.Object)null)
		{
			return;
		}
		RectTransform rect = widget.GetComponent<RectTransform>();
		if ((UnityEngine.Object)(object)rect == (UnityEngine.Object)null)
		{
			return;
		}
		if (!buttonSeatSaved)
		{
			buttonSeatSaved = true;
			RectTransform takeRect = ButtonRect(Instance("InventoryGui"), "m_takeAllButton");
			RectTransform stackRect = ButtonRect(Instance("InventoryGui"), "m_stackAllButton");
			if ((UnityEngine.Object)(object)takeRect != (UnityEngine.Object)null)
			{
				takeMin = takeRect.anchorMin;
				takeMax = takeRect.anchorMax;
				takePivot = takeRect.pivot;
				takePos = takeRect.anchoredPosition;
				takeSize = takeRect.sizeDelta;
			}
			if ((UnityEngine.Object)(object)stackRect != (UnityEngine.Object)null)
			{
				stackMin = stackRect.anchorMin;
				stackMax = stackRect.anchorMax;
				stackPivot = stackRect.pivot;
				stackPos = stackRect.anchoredPosition;
				stackSize = stackRect.sizeDelta;
			}
		}
		float side = take ? 0f : 1f;
		rect.anchorMin = new Vector2(side, 0f);
		rect.anchorMax = new Vector2(side, 0f);
		rect.pivot = new Vector2(side, 0f);
		rect.anchoredPosition = new Vector2(take ? 16f : -16f, 18f);
	}

	private static RectTransform ButtonRect(object gui, string field)
	{
		Component widget = FieldValue(gui, field) as Component;
		if ((UnityEngine.Object)(object)widget == (UnityEngine.Object)null)
		{
			return null;
		}
		return widget.GetComponent<RectTransform>();
	}

	private static void RestoreButtons(object gui)
	{
		if (!buttonSeatSaved)
		{
			return;
		}
		RestoreOne(ButtonRect(gui, "m_takeAllButton"), takeMin, takeMax, takePivot, takePos, takeSize);
		RestoreOne(ButtonRect(gui, "m_stackAllButton"), stackMin, stackMax, stackPivot, stackPos, stackSize);
	}

	private static void RestoreOne(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
	{
		if ((UnityEngine.Object)(object)rect == (UnityEngine.Object)null)
		{
			return;
		}
		rect.anchorMin = min;
		rect.anchorMax = max;
		rect.pivot = pivot;
		rect.anchoredPosition = pos;
		rect.sizeDelta = size;
	}
}
