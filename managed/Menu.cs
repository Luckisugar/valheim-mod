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
	private static Color Window = new Color(0.09f, 0.1f, 0.12f, 0.96f);

	private static Color HeaderBg = new Color(0.14f, 0.15f, 0.18f, 1f);

	private static Color Row = new Color(0.16f, 0.17f, 0.2f, 1f);

	private static Color Track = new Color(0.24f, 0.25f, 0.29f, 1f);

	private static Color Accent = new Color(0.72f, 0.78f, 0.84f, 1f);

	private static Color Ink = new Color(0.93f, 0.94f, 0.95f, 1f);

	private static Color Muted = new Color(0.62f, 0.63f, 0.66f, 1f);

	private static readonly string[] ThemeNames = new string[8] { "Ash", "Iron", "Mead", "Night", "Bone", "Moss", "Ember", "Sea" };

	private static readonly Color[] ThemeWindow = new Color[8]
	{
		new Color(0.09f, 0.1f, 0.12f, 0.96f),
		new Color(0.12f, 0.13f, 0.14f, 0.96f),
		new Color(0.07f, 0.08f, 0.1f, 0.96f),
		new Color(0.05f, 0.07f, 0.12f, 0.96f),
		new Color(0.17f, 0.14f, 0.11f, 0.96f),
		new Color(0.07f, 0.11f, 0.08f, 0.96f),
		new Color(0.14f, 0.08f, 0.07f, 0.96f),
		new Color(0.06f, 0.1f, 0.14f, 0.96f)
	};

	private static readonly Color[] ThemeAccent = new Color[8]
	{
		new Color(0.72f, 0.78f, 0.84f, 1f),
		new Color(0.62f, 0.7f, 0.76f, 1f),
		new Color(0.86f, 0.76f, 0.55f, 1f),
		new Color(0.45f, 0.64f, 0.95f, 1f),
		new Color(0.93f, 0.84f, 0.68f, 1f),
		new Color(0.55f, 0.78f, 0.48f, 1f),
		new Color(0.93f, 0.55f, 0.32f, 1f),
		new Color(0.45f, 0.78f, 0.82f, 1f)
	};

	private static readonly Color[] ThemeInk = new Color[8]
	{
		new Color(0.93f, 0.94f, 0.95f, 1f),
		new Color(0.9f, 0.91f, 0.9f, 1f),
		new Color(0.93f, 0.91f, 0.86f, 1f),
		new Color(0.9f, 0.93f, 0.97f, 1f),
		new Color(0.96f, 0.93f, 0.86f, 1f),
		new Color(0.9f, 0.95f, 0.88f, 1f),
		new Color(0.97f, 0.92f, 0.88f, 1f),
		new Color(0.9f, 0.95f, 0.96f, 1f)
	};

	public static bool outlineOn = true;

	public static bool marksOn = true;

	private static readonly List<Image> bgImages = new List<Image>();

	private static readonly List<Image> headerImages = new List<Image>();

	private static readonly List<Image> rowImages = new List<Image>();

	private static readonly List<Image> trackImages = new List<Image>();

	private static readonly List<Image> accentImages = new List<Image>();

	private static readonly List<Image> inkImages = new List<Image>();

	private static readonly List<Text> inkTexts = new List<Text>();

	private static readonly List<Text> mutedTexts = new List<Text>();

	private static readonly List<Text> accentTexts = new List<Text>();

	private static readonly List<Outline> outlines = new List<Outline>();

	private static Font markFont;

	private static Text[] tabMarks;

	private static int currentTab;

	private static ScrollRect menuScrollRect;

	private static ScrollRect catalogScroll;

	private static Transform itemRows;

	private static Transform baseRows;

	private static GameObject carriedPop;

	private static GameObject basesPop;

	private static ScrollRect basesScroll;

	private static int baseDragFrom = -1;

	private static readonly List<ScrollRect> extraScrolls = new List<ScrollRect>();

	private static GameObject catalog;

	private static InputField catalogSearch;

	private static Transform catalogRows;

	private static readonly List<string> catPrefabs = new List<string>();

	private static readonly List<string> catLabels = new List<string>();

	private static readonly List<string> catKinds = new List<string>();

	private static string catalogQuery = "";

	private static Text[] markerLabels;

	private static RectTransform markerRoot;

	private static readonly Vector2 MinSize = new Vector2(560f, 540f);

	private static readonly Vector2 MaxSize = new Vector2(980f, 1000f);

	private static GameObject root;

	private static RectTransform window;

	private static GameObject pageMain;

	private static GameObject pageFun;

	private static GameObject pageSettings;

	private static GameObject[] pages;

	private static Image[] tabImages;

	private static Text[] tabLabels;

	private static bool open;

	private static bool cursorHeld;

	private static CursorLockMode savedLock;

	private static bool savedVisible;

	private static Font font;

	private static Toggle[] boundToggles = (Toggle[])(object)new Toggle[ValheimMod.HotkeyCount];

	private static int waitingKey = -1;

	private static readonly string[] HotkeyLabels = new string[ValheimMod.HotkeyCount]
	{
		"Open menu", "Enable mod", "God mode", "No eitr drain", "No fall damage", "Undetectable", "Clear debuffs", "Infinite jumps", "No boss-power cooldown", "No carry limit",
		"Keep inventory and skills", "Auto-pickup", "Unbreakable items", "HUD stays on", "Map reveal", "Fly", "Zero inventory weight", "Free build", "Free crafting", "Ignore bench and forge",
		"Less restrictive building", "Ignore tool tier", "Ignore interact restrictions", "Fast boat", "Instakill", "ESP enemies", "ESP players", "ESP animals", "ESP drops", "Eat something",
		"Fill stomach", "Empty stomach", "Refresh player", "Max temporary stats", "Repair and refuel inventory", "Clear notifications", "Unlock all recipes", "Forget all recipes", "Spawn typed item", "New base here",
		"Teleport to last base", "Fuel nearby fires", "Repair nearby", "Open item list", "Show carried items",
		"God mode (Safe)", "No carry limit (Safe)", "Fly (Safe)", "Instakill (Safe)", "Cap damage (Safe)", "Map reveal (Safe)", "Stamina cap (Safe)", "Health cap (Safe)", "Move speed (Safe)", "Teleport (Safe)",
		"Open bases", "Open enchants", "Unload mod", "Drop null pieces",
		"Open ghost chest", "Open delete chest", "Players on map", "Open path"
	};

	private static Text[] keyLabels;

	private static Text tipLabel;

	private static Text statusLabel;

	private static Text baseServerLabel;

	private static string statusText = "Hover a row to see what it does.";

	private static Image[] presetImages;

	private static Text[] presetLabels;

	private static GameObject markerCanvas;

	public static void CloseIfOpen()
	{
		if (open)
		{
			Toggle();
		}
	}

	public static void Toggle()
	{
		try
		{
			if ((UnityEngine.Object)(object)root == (UnityEngine.Object)null)
			{
				Build();
			}
			open = !open;
			((Component)window).gameObject.SetActive(open);
			if (open)
			{
				if (!cursorHeld)
				{
					savedLock = Cursor.lockState;
					savedVisible = Cursor.visible;
					cursorHeld = true;
				}
				Cursor.lockState = (CursorLockMode)0;
				Cursor.visible = true;
				ValheimMod.Log("menu open");
			}
			else if (cursorHeld)
			{
				Cursor.lockState = savedLock;
				Cursor.visible = savedVisible;
				cursorHeld = false;
				ValheimMod.Log("menu closed");
			}
		}
		catch (Exception ex)
		{
			ValheimMod.Log("menu: " + ex);
		}
	}

	public static void DestroyUi()
	{
		try
		{
			if (cursorHeld)
			{
				Cursor.lockState = savedLock;
				Cursor.visible = savedVisible;
				cursorHeld = false;
			}
		}
		catch (Exception)
		{
		}
		DestroyGo(root);
		root = null;
		DestroyGo(markerCanvas);
		markerCanvas = null;
		GameObject events = GameObject.Find("valheim_mod_events");
		if ((UnityEngine.Object)(object)events != (UnityEngine.Object)null)
		{
			UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)events);
		}
		open = false;
	}

	private static void DestroyGo(GameObject go)
	{
		if ((UnityEngine.Object)(object)go != (UnityEngine.Object)null)
		{
			UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)go);
		}
	}

	private static void Build()
	{
		ValheimMod.EnsureKeys();
		EnsureFont();
		ApplyTheme();
		if ((UnityEngine.Object)(object)UnityEngine.Object.FindAnyObjectByType<EventSystem>() == (UnityEngine.Object)null)
		{
			GameObject val = new GameObject("valheim_mod_events");
			UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object)(object)val);
			val.AddComponent<EventSystem>();
			val.AddComponent<StandaloneInputModule>();
		}
		root = new GameObject("valheim_mod_menu");
		UnityEngine.Object.DontDestroyOnLoad((UnityEngine.Object)(object)root);
		Canvas val2 = root.AddComponent<Canvas>();
		val2.renderMode = (RenderMode)0;
		val2.sortingOrder = 5000;
		CanvasScaler val3 = root.AddComponent<CanvasScaler>();
		val3.uiScaleMode = (CanvasScaler.ScaleMode)1;
		val3.referenceResolution = new Vector2(1920f, 1080f);
		val3.matchWidthOrHeight = 0.5f;
		root.AddComponent<GraphicRaycaster>();
		GameObject val4 = New("window", root.transform);
		window = val4.GetComponent<RectTransform>();
		window.anchorMin = new Vector2(0.5f, 0.5f);
		window.anchorMax = new Vector2(0.5f, 0.5f);
		window.pivot = new Vector2(0.5f, 0.5f);
		window.sizeDelta = new Vector2(700f, 760f);
		window.anchoredPosition = new Vector2(0f, 20f);
		Solid(val4, HeaderBg);
		GameObject val5 = Stretch("panel", val4.transform, 1f, 1f, 1f, 1f);
		Solid(val5, Window);
		GameObject val6 = TopBar("title", val5.transform, 0f, 46f);
		Solid(val6, HeaderBg);
		Text val7 = TextOf(val6.transform, "Valheim", 18, (FontStyle)1, Ink, (TextAnchor)3);
		RectTransform rectTransform = ((Graphic)val7).rectTransform;
		rectTransform.offsetMin = new Vector2(16f, 0f);
		rectTransform.offsetMax = new Vector2(-48f, 0f);
		Drag(val6, Move);
		Button val8 = Button(val6.transform, "Close", 72f, 28f);
		RectTransform component = ((Component)val8).GetComponent<RectTransform>();
		component.anchorMin = new Vector2(1f, 0.5f);
		component.anchorMax = new Vector2(1f, 0.5f);
		component.pivot = new Vector2(1f, 0.5f);
		component.anchoredPosition = new Vector2(-10f, 0f);
		component.sizeDelta = new Vector2(72f, 28f);
		((UnityEvent)val8.onClick).AddListener((UnityAction)delegate
		{
			if (open)
			{
				Toggle();
			}
		});
		GameObject statusBar = TopBar("status", val5.transform, 46f, 26f);
		Solid(statusBar, HeaderBg);
		statusLabel = TextOf(statusBar.transform, statusText, 13, (FontStyle)1, Accent, (TextAnchor)3);
		((Graphic)statusLabel).rectTransform.offsetMin = new Vector2(16f, 0f);
		((Graphic)statusLabel).rectTransform.offsetMax = new Vector2(-12f, 0f);
		GameObject rail = New("rail", val5.transform);
		RectTransform railRect = rail.GetComponent<RectTransform>();
		railRect.anchorMin = new Vector2(0f, 0f);
		railRect.anchorMax = new Vector2(0f, 1f);
		railRect.pivot = new Vector2(0f, 1f);
		railRect.offsetMin = new Vector2(0f, 0f);
		railRect.offsetMax = new Vector2(124f, -72f);
		Solid(rail, HeaderBg);
		VerticalLayoutGroup railLayout = rail.AddComponent<VerticalLayoutGroup>();
		((LayoutGroup)railLayout).padding = new RectOffset(8, 8, 8, 8);
		((HorizontalOrVerticalLayoutGroup)railLayout).spacing = 4f;
		((LayoutGroup)railLayout).childAlignment = (TextAnchor)1;
		((HorizontalOrVerticalLayoutGroup)railLayout).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)railLayout).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)railLayout).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)railLayout).childForceExpandHeight = false;
		tabImages = (Image[])(object)new Image[9];
		tabLabels = (Text[])(object)new Text[9];
		MakeTab(rail.transform, "You", 0);
		MakeTab(rail.transform, "Move", 1);
		MakeTab(rail.transform, "Craft", 2);
		MakeTab(rail.transform, "Items", 3);
		MakeTab(rail.transform, "World", 4);
		if (ValheimMod.EpicLootOn())
		{
			MakeTab(rail.transform, "Enchant", 6);
		}
		if (ValheimMod.PovOn())
		{
			MakeTab(rail.transform, "Path", 7);
		}
		MakeTab(rail.transform, "Server", 8);
		GameObject spacer = New("spacer", rail.transform);
		LayoutElement spacerLayout = spacer.AddComponent<LayoutElement>();
		spacerLayout.flexibleHeight = 1f;
		spacerLayout.minHeight = 12f;
		MakeTab(rail.transform, "Gear", 5);
		PaintMarks();
		GameObject val11 = Stretch("scroll", val5.transform, 132f, 8f, 72f, 64f);
		ScrollRect val12 = val11.AddComponent<ScrollRect>();
		val12.horizontal = false;
		val12.movementType = (ScrollRect.MovementType)2;
		val12.scrollSensitivity = ValheimMod.menuScroll;
		menuScrollRect = val12;
		GameObject val13 = Stretch("viewport", val11.transform, 0f, 0f, 0f, 0f);
		val13.AddComponent<RectMask2D>();
		((Graphic)val13.AddComponent<Image>()).color = new Color(0f, 0f, 0f, 0.01f);
		val12.viewport = val13.GetComponent<RectTransform>();
		pages = (GameObject[])(object)new GameObject[9];
		for (int num = 0; num < pages.Length; num++)
		{
			pages[num] = Content(val13.transform);
		}
		pageMain = pages[0];
		pageFun = pages[1];
		pageSettings = pages[5];
		val12.content = pageMain.GetComponent<RectTransform>();
		Header(pageMain.transform, "Switches");
		ToggleRow(pageMain.transform, "Enable mod", ValheimMod.master, "Turns every other checked feature on. Off leaves the game alone.", delegate(bool value)
		{
			ValheimMod.master = value;
		}, 1);
		ToggleRow(pageMain.transform, "God mode", ValheimMod.god, "Sets the god flag and heals you. That flag is a kick. God mode (Safe) blocks hits without it.", delegate(bool value)
		{
			ValheimMod.SetGod(value);
			SyncToggles();
		}, 2);
		ToggleRow(pageMain.transform, "God mode (Safe)", ValheimMod.godSafe, "Heals you and cancels hits without the god flag. The god flag is a kick.", delegate(bool value)
		{
			ValheimMod.SetGodSafe(value);
			SyncToggles();
		}, 45);
		ToggleRow(pageMain.transform, "No eitr drain", ValheimMod.eitr, "Eitr skills do not spend eitr.", delegate(bool value)
		{
			ValheimMod.eitr = value;
		}, 3);
		ToggleRow(pageMain.transform, "No fall damage", ValheimMod.noFall, "Clears fall speed so landings do not hurt.", delegate(bool value)
		{
			ValheimMod.noFall = value;
		}, 4);
		ToggleRow(pageMain.transform, "Undetectable", ValheimMod.silent, "Sets your noise to zero and your stealth factor to hidden. This is detection, not a mute button.", delegate(bool value)
		{
			ValheimMod.silent = value;
		}, 5);
		ToggleRow(pageMain.transform, "Clear debuffs", ValheimMod.debuff, "Removes frost, poison, fire, wet, smoke, and tar from you while it is on.", delegate(bool value)
		{
			ValheimMod.debuff = value;
		}, 6);
		ToggleRow(pageMain.transform, "Infinite jumps", ValheimMod.infiniteJump, "Jump again while you are in the air. Hold jump.", delegate(bool value)
		{
			ValheimMod.infiniteJump = value;
		}, 7);
		ToggleRow(pageMain.transform, "No boss-power cooldown", ValheimMod.noSkillCd, "Boss powers can be used again immediately.", delegate(bool value)
		{
			ValheimMod.noSkillCd = value;
		}, 8);
		Header(pageMain.transform, "Carry");
		ToggleRow(pageMain.transform, "No carry limit", ValheimMod.carry, "Sets your max carry to 100000000. Anything over 5000 is flagged. Turning it off restores the previous limit.", delegate(bool value)
		{
			ValheimMod.SetCarry(value);
			SyncToggles();
		}, 9);
		ToggleRow(pageMain.transform, "No carry limit (Safe)", ValheimMod.carrySafe, "Sets max carry to 5000, the server check's limit. The other option sets 100000000.", delegate(bool value)
		{
			ValheimMod.SetCarrySafe(value);
			SyncToggles();
		}, 46);
		ToggleRow(pageMain.transform, "Zero inventory weight", ValheimMod.zeroWeight, "Your carried weight is reported as 0. Max carry stays where it is. Turning it off shows the real total again.", delegate(bool value)
		{
			ValheimMod.zeroWeight = value;
		}, 16);
		SliderRow(pageMain.transform, "Item weight %", ValheimMod.itemWeight, 0f, 100f, "0", delegate(float value)
		{
			ValheimMod.itemWeight = Mathf.Clamp(value, 0f, 100f);
		}, "Scales each item's own weight. 100 is normal. 0 makes items weightless. Max carry stays where it is.");
		ToggleRow(pageMain.transform, "Keep inventory and skills", ValheimMod.keep, "Death does not drop your items or lower skills.", delegate(bool value)
		{
			ValheimMod.keep = value;
		}, 10);
		ToggleRow(pageMain.transform, "Unbreakable items", ValheimMod.unbreakable, "Equipped tools and weapons do not lose durability.", delegate(bool value)
		{
			ValheimMod.unbreakable = value;
		}, 12);
		ToggleRow(pageMain.transform, "HUD stays on", ValheimMod.hud, "Stops the HUD from hiding.", delegate(bool value)
		{
			ValheimMod.hud = value;
		}, 13);
		Header(pageMain.transform, "Health and stamina");
		SliderRow(pageMain.transform, "Health per second", ValheimMod.healthRegen, 0f, 100f, "0", delegate(float value)
		{
			ValheimMod.healthRegen = value;
		});
		ToggleRow(pageMain.transform, "Health cap (Safe)", ValheimMod.healthSafe, "Keeps max health at 1000. Anything above that is flagged.", delegate(bool value)
		{
			ValheimMod.healthSafe = value;
		}, 52);
		SliderRow(pageMain.transform, "Extra health", ValheimMod.extraHealth, 0f, 400f, "0", delegate(float value)
		{
			ValheimMod.extraHealth = value;
		});
		SliderRow(pageMain.transform, "Extra stamina", ValheimMod.extraStamina, 0f, 400f, "0", delegate(float value)
		{
			ValheimMod.extraStamina = value;
		});
		SliderRow(pageMain.transform, "Extra eitr", ValheimMod.extraEitr, 0f, 400f, "0", delegate(float value)
		{
			ValheimMod.extraEitr = value;
		});
		ToggleRow(pageMain.transform, "Stamina cap (Safe)", ValheimMod.staminaSafe, "Keeps max stamina at 1000. Anything above that is flagged.", delegate(bool value)
		{
			ValheimMod.staminaSafe = value;
		}, 51);
		SliderRow(pageMain.transform, "Eitr regen", ValheimMod.eitrRegen, 0f, 10f, "0.00", delegate(float value)
		{
			ValheimMod.eitrRegen = value;
		});
		SliderRow(pageMain.transform, "Stamina regen", ValheimMod.staminaRegen, 0f, 10f, "0.00", delegate(float value)
		{
			ValheimMod.staminaRegen = value;
		});
		SliderRow(pageMain.transform, "Stamina drain", ValheimMod.staminaDrain, 0f, 5f, "0.00", delegate(float value)
		{
			ValheimMod.staminaDrain = value;
		});
		Header(pageMain.transform, "Actions");
		Action(pageMain.transform, "Eat something", "Eats one random finished food through the normal consume path. Dough, batter, and other cooking ingredients are skipped. Makes a free slot if you are already full.", (UnityAction)delegate
		{
			ValheimMod.EatRandom();
		}, 29);
		Action(pageMain.transform, "Fill stomach", "Empties your stomach, then eats the best health, stamina, and eitr foods one at a time so each one lands. Skips dough, batter, and other cooking ingredients.", (UnityAction)delegate
		{
			ValheimMod.FillStomach();
		}, 30);
		Action(pageMain.transform, "Empty stomach", "Removes every food and sets health, stamina, and eitr back to their base values.", (UnityAction)delegate
		{
			ValheimMod.EmptyStomach();
		}, 31);
		Action(pageMain.transform, "Refresh player", "Heals you and strips debuffs.", (UnityAction)delegate
		{
			ValheimMod.RefreshPlayer();
		}, 32);
		Action(pageMain.transform, "Max temporary stats", "Tries to apply the rested buff.", (UnityAction)delegate
		{
			ValheimMod.MaxTemporary();
		}, 33);
		Action(pageMain.transform, "Repair and refuel inventory", "Sets every carried item's durability back to full.", (UnityAction)delegate
		{
			ValheimMod.RepairInventory();
		}, 34);
		Action(pageMain.transform, "Fuel nearby fires", "Adds one wood, resin, or coal within 64 meters, then uses the normal fuel action. Anything the fire does not take is removed. Ore is left alone.", (UnityAction)delegate
		{
			ValheimMod.FuelNearby();
		}, 41);
		Action(pageMain.transform, "Repair nearby", "Repairs damaged buildings and other structures within 20 meters. Uses the game's own repair, which does not spend materials.", (UnityAction)delegate
		{
			ValheimMod.RepairNearby();
		}, 42);
		Action(pageMain.transform, "Clear notifications", "Hides center-screen messages and dumps the recipe popup queue.", (UnityAction)delegate
		{
			ValheimMod.ClearNotes();
		}, 35);
		Header(pageFun.transform, "Movement");
		ToggleRow(pageFun.transform, "Fly", ValheimMod.fly, "Sets the console fly flag. That flag is a kick. Fly (Safe) does not set it.", delegate(bool value)
		{
			ValheimMod.SetFly(value);
			SyncToggles();
		}, 15);
		ToggleRow(pageFun.transform, "Fly (Safe)", ValheimMod.flySafe, "Flies from the camera without the console fly flag. Space up, Ctrl down. Speed stays at 36.", delegate(bool value)
		{
			ValheimMod.SetFlySafe(value);
			SyncToggles();
		}, 47);
		ToggleRow(pageFun.transform, "Move speed (Safe)", ValheimMod.speedSafe, "Keeps walk, run, and swim at 36 or below. The movement check watches speed 50 and a 200 unit jump.", delegate(bool value)
		{
			ValheimMod.speedSafe = value;
		}, 53);
		SliderRow(pageFun.transform, "Move speed", ValheimMod.speed, 0.2f, 8f, "0.00", delegate(float value)
		{
			ValheimMod.speed = value;
		});
		SliderRow(pageFun.transform, "Jump power", ValheimMod.jumpPower, 0.2f, 8f, "0.00", delegate(float value)
		{
			ValheimMod.jumpPower = value;
		});
		ToggleRow(pageFun.transform, "Fast boat", ValheimMod.fastBoat, "While you hold forward or back on the boat you are steering, that direction runs much faster than the sail. Letting go leaves the boat alone.", delegate(bool value)
		{
			ValheimMod.fastBoat = value;
		}, 23);
		ToggleRow(pageFun.transform, "Auto-pickup", ValheimMod.pickup, "Picks up nearby drops while on. Off stops it.", delegate(bool value)
		{
			ValheimMod.pickup = value;
		}, 11);
		SliderRow(pageFun.transform, "Pickup range", ValheimMod.pickupRange, 1f, 40f, "0", delegate(float value)
		{
			ValheimMod.pickupRange = value;
		});
		ToggleRow(pageFun.transform, "Map reveal", ValheimMod.map, "Calls ExploreAll. That call is watched. This does not un-explore when you turn it off.", delegate(bool value)
		{
			ValheimMod.SetMap(value);
			SyncToggles();
		}, 14);
		ToggleRow(pageFun.transform, "Map reveal (Safe)", ValheimMod.mapSafe, "Fills the explored map without calling ExploreAll. Does not un-explore when you turn it off.", delegate(bool value)
		{
			ValheimMod.SetMapSafe(value);
			SyncToggles();
		}, 50);
		Header(pages[2].transform, "Building and crafting");
		ToggleRow(pages[2].transform, "Drop null pieces", ValheimMod.stripPieces, "Removes empty slots from piece tables. MyLittleUI crashes on spawn when one of those slots is null. Does not need Enable mod. Turn it on before you join.", delegate(bool value)
		{
			ValheimMod.stripPieces = value;
		}, 58);
		ToggleRow(pages[2].transform, "Free build", ValheimMod.freeBuild, "When you place a piece, the item spawner adds that piece's materials, then the game spends them. It does not teach recipes.", delegate(bool value)
		{
			ValheimMod.freeBuild = value;
		}, 17);
		ToggleRow(pages[2].transform, "Free crafting", ValheimMod.freeCraft, "When you craft, the item spawner adds the recipe's materials, then the game spends them. Benches and forges still apply. With EpicLoot, enchanting, runes, and upgrading the enchanting table do the same. Materials you already have are still used.", delegate(bool value)
		{
			ValheimMod.freeCraft = value;
		}, 18);
		ToggleRow(pages[2].transform, "Ignore bench and forge", ValheimMod.ignoreStation, "Build and craft without a workbench, forge, or other station.", delegate(bool value)
		{
			ValheimMod.ignoreStation = value;
		}, 19);
		ToggleRow(pages[2].transform, "Less restrictive building", ValheimMod.lessBuild, "Allows the ghost where support, water, or collision would normally block it.", delegate(bool value)
		{
			ValheimMod.lessBuild = value;
		}, 20);
		SliderRow(pages[2].transform, "Build reach", ValheimMod.reach, 8f, 80f, "0", delegate(float value)
		{
			ValheimMod.reach = value;
		});
		ToggleRow(pages[2].transform, "Ignore tool tier", ValheimMod.tool, "Hits count as a high tool tier, so a sword can damage rock.", delegate(bool value)
		{
			ValheimMod.tool = value;
		}, 21);
		ToggleRow(pages[2].transform, "Ignore interact restrictions", ValheimMod.ignoreInteract, "Use doors, chests, and wards without the key or permission. Does not refuel fires.", delegate(bool value)
		{
			ValheimMod.ignoreInteract = value;
		}, 22);
		ToggleRow(pages[2].transform, "Instakill", ValheimMod.instakill, "Writes 100000 into every damage type. A hit over 55000 is flagged.", delegate(bool value)
		{
			ValheimMod.SetInstakill(value);
			SyncToggles();
		}, 24);
		ToggleRow(pages[2].transform, "Instakill (Safe)", ValheimMod.instakillSafe, "One hit totals 54000, under the 55000 check.", delegate(bool value)
		{
			ValheimMod.SetInstakillSafe(value);
			SyncToggles();
		}, 48);
		ToggleRow(pages[2].transform, "Cap damage (Safe)", ValheimMod.capDamage, "Scales a hit down when its total would pass 55000. Covers the damage slider and instakill.", delegate(bool value)
		{
			ValheimMod.capDamage = value;
		}, 49);
		SliderRow(pages[2].transform, "Damage dealt", ValheimMod.damageMul, 0f, 10f, "0.00", delegate(float value)
		{
			ValheimMod.damageMul = value;
		}, "Scales damage your hits deal. 1 is normal. Cap damage (Safe) keeps the hit total under 55000.");
		SliderRow(pages[2].transform, "Damage received", ValheimMod.damageRecv, 0f, 10f, "0.00", delegate(float value)
		{
			ValheimMod.damageRecv = value;
		}, "Scales damage your character takes. 1 is normal, 0 is none.");
		SliderRow(pages[2].transform, "Skill gain", ValheimMod.skillMul, 1f, 50f, "0.0", delegate(float value)
		{
			ValheimMod.skillMul = value;
		});
		Action(pages[2].transform, "Unlock all recipes", "Teaches every recipe without the popup spam. Free craft no longer does this on its own.", (UnityAction)delegate
		{
			ValheimMod.UnlockAll();
		}, 36);
		Action(pages[2].transform, "Forget all recipes", "Clears your known recipe list.", (UnityAction)delegate
		{
			ValheimMod.ForgetAll();
		}, 37);
		Header(pages[3].transform, "Spawn");
		InputField val14 = Field(pages[3].transform, "Item name", ValheimMod.spawnName);
		((UnityEvent<string>)(object)val14.onEndEdit).AddListener((UnityAction<string>)delegate(string value)
		{
			ValheimMod.spawnName = value;
		});
		InputField val15 = Field(pages[3].transform, "Amount", ValheimMod.spawnAmount.ToString());
		((UnityEvent<string>)(object)val15.onEndEdit).AddListener((UnityAction<string>)delegate(string value)
		{
			int result;
			if (int.TryParse(value, out result) && result > 0)
			{
				ValheimMod.spawnAmount = result;
			}
		});
		Action(pages[3].transform, "Spawn into inventory", "Adds the typed item.", (UnityAction)delegate
		{
			ValheimMod.Spawn();
		}, 38);
		Action(pages[3].transform, "Open item list", "Search the game's items. Recent spawns are at the top.", (UnityAction)delegate
		{
			ToggleList();
		}, 43);
		Action(pages[3].transform, "Show carried items", "Opens a window of what you are carrying. Each row can raise quality, fill the stack, or repair that one item.", (UnityAction)delegate
		{
			ToggleCarried();
		}, 44);
		Header(pages[3].transform, "Chests");
		Action(pages[3].transform, "Open ghost chest", "Opens one 8 by 12 chest. Clicking it again does not make another. Saved on this PC for this character and world.", (UnityAction)delegate
		{
			ValheimMod.OpenGhost();
		}, 59);
		Action(pages[3].transform, "Open delete chest", "Opens an 8 by 2 chest anywhere. Items still in it when the window closes are destroyed.", (UnityAction)delegate
		{
			ValheimMod.OpenTrash();
		}, 60);
		Header(pages[4].transform, "Names and distance");
		ToggleRow(pages[4].transform, "Enemies", ValheimMod.espEnemy, "Red names for monsters within 80 meters. Enable mod has to be on.", delegate(bool value)
		{
			ValheimMod.espEnemy = value;
		}, 25);
		ToggleRow(pages[4].transform, "Players", ValheimMod.espPlayer, "Blue names for other players within 80 meters.", delegate(bool value)
		{
			ValheimMod.espPlayer = value;
		}, 26);
		ToggleRow(pages[4].transform, "Players on map", ValheimMod.mapPlayers, "Shows other players on your map and minimap, including people who hid themselves. Only your map changes.", delegate(bool value)
		{
			ValheimMod.mapPlayers = value;
		}, 61);
		ToggleRow(pages[4].transform, "Animals", ValheimMod.espAnimal, "Green names for animals within 80 meters.", delegate(bool value)
		{
			ValheimMod.espAnimal = value;
		}, 27);
		ToggleRow(pages[4].transform, "Drops", ValheimMod.espDrop, "Gold names for items on the ground within 40 meters.", delegate(bool value)
		{
			ValheimMod.espDrop = value;
		}, 28);
		Header(pages[4].transform, "Bases");
		GameObject serverLine = New("server", pages[4].transform);
		LayoutElement serverLayout = serverLine.AddComponent<LayoutElement>();
		serverLayout.minHeight = 22f;
		serverLayout.preferredHeight = 22f;
		baseServerLabel = TextOf(serverLine.transform, "Bases are kept per server.", 13, (FontStyle)0, Muted, (TextAnchor)3);
		((Graphic)baseServerLabel).rectTransform.offsetMin = new Vector2(12f, 0f);
		Action(pages[4].transform, "Teleport to last base", "Goes to the last base in this server's list.", (UnityAction)delegate
		{
			ValheimMod.TeleportLast();
		}, 40);
		Action(pages[4].transform, "Clear bases", "Removes bases saved on this server.", (UnityAction)delegate
		{
			ValheimMod.ClearBases();
		}, -1);
		Action(pages[4].transform, "Open bases", "Opens this server's bases. Go there with your inventory and skills. A portal and a bed are not used.", (UnityAction)delegate
		{
			ToggleBases();
		}, 55);
		ToggleRow(pages[4].transform, "Teleport (Safe)", ValheimMod.glideSafe, "Glides to the base at 36 speed. A direct teleport is blocked and does not kick.", delegate(bool value)
		{
			ValheimMod.glideSafe = value;
		}, 54);
		if (ValheimMod.PovOn())
		{
			BuildPathPage();
		}
		BuildServerPage();
		ThemeRow(pages[5].transform);
		ToggleRow(pages[5].transform, "Button outlines", outlineOn, "Draws a thin edge on buttons and tabs.", delegate(bool value)
		{
			SetOutline(value);
		}, -1);
		ToggleRow(pages[5].transform, "Tab marks", marksOn, "Puts a small symbol on each tab. Turn this off if a symbol shows as a box.", delegate(bool value)
		{
			SetMarks(value);
		}, -1);
		if (ValheimMod.EpicLootOn())
		{
			BuildEnchantPage();
		}
		Header(pages[5].transform, "Menu");
		MenuKeyRow(pages[5].transform);
		Action(pages[5].transform, "Unload mod", "Turns every feature off, removes the patches, and unloads this DLL. F10 until you bind another key. Inject again to bring it back. Saved settings stay in the config.", (UnityAction)delegate
		{
			ValheimMod.AskUnload();
		}, 57);
		Header(pageSettings.transform, "Tuning");
		SliderRow(pageSettings.transform, "Menu scroll speed", ValheimMod.menuScroll, 10f, 1000f, "0", delegate(float value)
		{
			ValheimMod.menuScroll = value;
			if ((UnityEngine.Object)(object)menuScrollRect != (UnityEngine.Object)null)
			{
				menuScrollRect.scrollSensitivity = value;
			}
			if ((UnityEngine.Object)(object)catalogScroll != (UnityEngine.Object)null)
			{
				catalogScroll.scrollSensitivity = value;
			}
			for (int i = 0; i < extraScrolls.Count; i++)
			{
				if ((UnityEngine.Object)(object)extraScrolls[i] != (UnityEngine.Object)null)
				{
					extraScrolls[i].scrollSensitivity = value;
				}
			}
		});
		GameObject val16 = New("resize", val5.transform);
		RectTransform component2 = val16.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(1f, 0f);
		component2.anchorMax = new Vector2(1f, 0f);
		component2.pivot = new Vector2(1f, 0f);
		component2.sizeDelta = new Vector2(28f, 28f);
		component2.anchoredPosition = new Vector2(-4f, 4f);
		((Graphic)val16.AddComponent<Image>()).color = new Color(0f, 0f, 0f, 0f);
		Text val17 = TextOf(val16.transform, "/", 18, (FontStyle)1, Muted, (TextAnchor)4);
		((Graphic)val17).rectTransform.anchorMin = Vector2.zero;
		((Graphic)val17).rectTransform.anchorMax = Vector2.one;
		((Graphic)val17).rectTransform.offsetMin = Vector2.zero;
		((Graphic)val17).rectTransform.offsetMax = Vector2.zero;
		val17.alignment = (TextAnchor)4;
		Drag(val16, Resize);
		Show(0, val12);
		((Component)window).gameObject.SetActive(false);
	}

	private static void Move(PointerEventData ped)
	{
		float num = root.GetComponent<Canvas>().scaleFactor;
		if (num < 0.01f)
		{
			num = 1f;
		}
		RectTransform obj = window;
		obj.anchoredPosition += ped.delta / num;
	}

	private static void Resize(PointerEventData ped)
	{
		float num = root.GetComponent<Canvas>().scaleFactor;
		if (num < 0.01f)
		{
			num = 1f;
		}
		Vector2 sizeDelta = window.sizeDelta + new Vector2(ped.delta.x, 0f - ped.delta.y) / num;
		sizeDelta.x = Mathf.Clamp(sizeDelta.x, MinSize.x, MaxSize.x);
		sizeDelta.y = Mathf.Clamp(sizeDelta.y, MinSize.y, MaxSize.y);
		window.sizeDelta = sizeDelta;
	}

	private static void Show(int index, ScrollRect scroll)
	{
		for (int i = 0; i < pages.Length; i++)
		{
			pages[i].SetActive(i == index);
		}
		scroll.content = pages[index].GetComponent<RectTransform>();
		scroll.scrollSensitivity = ValheimMod.menuScroll;
		scroll.verticalNormalizedPosition = 1f;
		currentTab = index;
		if (index == 8)
		{
			FillServer();
		}
		Color val = (Color)((Accent.grayscale > 0.55f) ? new Color(0.1f, 0.08f, 0.06f, 1f) : Ink);
		for (int j = 0; j < tabImages.Length; j++)
		{
			if ((UnityEngine.Object)(object)tabImages[j] == (UnityEngine.Object)null)
			{
				continue;
			}
			((Graphic)tabImages[j]).color = ((j == index) ? Accent : Row);
			((Graphic)tabLabels[j]).color = ((j == index) ? val : Ink);
		}
	}

	private static void MakeTab(Transform parent, string text, int index)
	{
		GameObject val = New(text, parent);
		Image val2 = Solid(val, Row);
		Rim(val2);
		LayoutElement layout = val.AddComponent<LayoutElement>();
		layout.minHeight = 34f;
		layout.preferredHeight = 34f;
		Button val3 = val.AddComponent<Button>();
		((Selectable)val3).targetGraphic = (Graphic)(object)val2;
		ColorBlock colors = ((Selectable)val3).colors;
		colors.fadeDuration = 0.05f;
		((Selectable)val3).colors = colors;
		if (tabMarks == null)
		{
			tabMarks = (Text[])(object)new Text[9];
		}
		GameObject markGo = New("mark", val.transform);
		RectTransform markRect = markGo.GetComponent<RectTransform>();
		markRect.anchorMin = new Vector2(0f, 0f);
		markRect.anchorMax = new Vector2(0f, 1f);
		markRect.pivot = new Vector2(0f, 0.5f);
		markRect.sizeDelta = new Vector2(22f, 0f);
		markRect.anchoredPosition = new Vector2(4f, 0f);
		Text mark = markGo.AddComponent<Text>();
		mark.font = (UnityEngine.Object)(object)markFont != (UnityEngine.Object)null ? markFont : font;
		mark.fontSize = 14;
		mark.alignment = (TextAnchor)4;
		((Graphic)mark).color = Accent;
		((Graphic)mark).raycastTarget = false;
		mark.text = "";
		accentTexts.Add(mark);
		tabMarks[index] = mark;
		Text val4 = TextOf(val.transform, text, 14, (FontStyle)0, Ink, (TextAnchor)3);
		((Graphic)val4).rectTransform.offsetMin = new Vector2(28f, 0f);
		((Graphic)val4).rectTransform.offsetMax = new Vector2(-8f, 0f);
		tabImages[index] = val2;
		tabLabels[index] = val4;
		int captured = index;
		((UnityEvent)val3.onClick).AddListener((UnityAction)delegate
		{
			Show(captured, menuScrollRect);
		});
	}

	public static void SetBaseServer(string where)
	{
		if ((UnityEngine.Object)(object)baseServerLabel == (UnityEngine.Object)null)
		{
			return;
		}
		if (where == null || where.Length == 0)
		{
			baseServerLabel.text = "Join a world. Bases stay on that server.";
		}
		else
		{
			baseServerLabel.text = "This server: " + where;
		}
	}

	public static void Status(string text)
	{
		if (text == null || text.Length == 0)
		{
			return;
		}
		statusText = text;
		if ((UnityEngine.Object)(object)statusLabel != (UnityEngine.Object)null)
		{
			statusLabel.text = text;
		}
	}

	public static void StatusHotkey(int id, bool on)
	{
		if (id >= 0 && id < HotkeyLabels.Length)
		{
			Status(HotkeyLabels[id] + (on ? " on" : " off"));
		}
	}

	private static void ThemeRow(Transform parent)
	{
		Header(parent, "Theme");
		presetImages = (Image[])(object)new Image[ThemeNames.Length];
		presetLabels = (Text[])(object)new Text[ThemeNames.Length];
		int half = (ThemeNames.Length + 1) / 2;
		ThemeButtons(parent, 0, half);
		ThemeButtons(parent, half, ThemeNames.Length);
		PaintPresets();
	}

	private static void ThemeButtons(Transform parent, int from, int to)
	{
		GameObject row = New("themes", parent);
		LayoutElement rowLayout = row.AddComponent<LayoutElement>();
		rowLayout.minHeight = 36f;
		rowLayout.preferredHeight = 36f;
		HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)layout).spacing = 6f;
		((HorizontalOrVerticalLayoutGroup)layout).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)layout).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)layout).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)layout).childForceExpandHeight = true;
		for (int i = from; i < to; i++)
		{
			int captured = i;
			string themeName = ThemeNames[i];
			GameObject buttonObject = New(themeName, row.transform);
			Image image = Solid(buttonObject, Row);
			Rim(image);
			Button button = buttonObject.AddComponent<Button>();
			((Selectable)button).targetGraphic = (Graphic)(object)image;
			Text label = TextOf(buttonObject.transform, themeName, 13, (FontStyle)1, Ink, (TextAnchor)4);
			presetImages[i] = image;
			presetLabels[i] = label;
			((UnityEvent)button.onClick).AddListener((UnityAction)delegate
			{
				ApplyPreset(captured);
			});
			Tip(buttonObject, themeName + " colors for this window.");
		}
	}

	private static void ApplyPreset(int index)
	{
		Window = ThemeWindow[index];
		Accent = ThemeAccent[index];
		Ink = ThemeInk[index];
		ApplyTheme();
		Status(ThemeNames[index] + " theme");
	}

	private static void PaintPresets()
	{
		if (presetImages == null)
		{
			return;
		}
		int match = -1;
		for (int i = 0; i < ThemeNames.Length; i++)
		{
			if (Near(Window, ThemeWindow[i]) && Near(Accent, ThemeAccent[i]) && Near(Ink, ThemeInk[i]))
			{
				match = i;
				break;
			}
		}
		Color dark = new Color(0.1f, 0.08f, 0.06f, 1f);
		Color onText = (Color)((Accent.grayscale > 0.55f) ? dark : Ink);
		for (int j = 0; j < presetImages.Length; j++)
		{
			if ((UnityEngine.Object)(object)presetImages[j] == (UnityEngine.Object)null)
			{
				continue;
			}
			((Graphic)presetImages[j]).color = ((j == match) ? Accent : Row);
			if ((UnityEngine.Object)(object)presetLabels[j] != (UnityEngine.Object)null)
			{
				((Graphic)presetLabels[j]).color = ((j == match) ? onText : Ink);
			}
		}
	}

	private static bool Near(Color a, Color b)
	{
		return Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;
	}

	private static GameObject Content(Transform viewport)
	{
		GameObject val = New("content", viewport);
		RectTransform component = val.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0f, 1f);
		component.anchorMax = new Vector2(1f, 1f);
		component.pivot = new Vector2(0.5f, 1f);
		component.anchoredPosition = Vector2.zero;
		component.sizeDelta = new Vector2(0f, 0f);
		VerticalLayoutGroup val2 = val.AddComponent<VerticalLayoutGroup>();
		((LayoutGroup)val2).padding = new RectOffset(12, 12, 12, 18);
		((HorizontalOrVerticalLayoutGroup)val2).spacing = 8f;
		((LayoutGroup)val2).childAlignment = (TextAnchor)0;
		((HorizontalOrVerticalLayoutGroup)val2).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)val2).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)val2).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)val2).childForceExpandHeight = false;
		ContentSizeFitter val3 = val.AddComponent<ContentSizeFitter>();
		val3.horizontalFit = (ContentSizeFitter.FitMode)0;
		val3.verticalFit = (ContentSizeFitter.FitMode)2;
		return val;
	}

}
