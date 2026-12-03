using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Partial of ValheimMenu. csc /langversion:5. Keep new syntax out of these files.
public static partial class ValheimMenu
{
	private static GameObject povPop;

	private static Transform povHead;

	private static Transform povRows;

	private static object povPick;

	private static GameObject povRarityPop;

	private static Transform povRarityRows;

	private static GameObject povSocketPop;

	private static Transform povSocketRows;

	private static GameObject povSigilPop;

	private static Transform povSigilRows;

	private static GameObject povJewelPop;

	private static Transform povJewelRows;

	private static GameObject povAffixPop;

	private static Transform povAffixRows;

	private static GameObject povTunePop;

	private static Transform povTuneRows;

	private static GameObject povBuffPop;

	private static Transform povBuffRows;

	private static string povLevel = "";

	private static string povAffixFilter = "";

	private static string povBuffAmount = "100";

	private static InputField povAffixSearch;

	private static InputField povBuffSearch;

	private static string povBuffFilter = "";

	private static bool povFilling;

	private static Transform serverRows;

	private static float serverClock;

	public static void TogglePath()
	{
		if (!ValheimMod.PovOn())
		{
			return;
		}
		EnsurePath();
		ShowPopup(povPop);
		if (povPop.activeSelf)
		{
			FillPath();
		}
	}

	private static void BuildPathPage()
	{
		Header(pages[7].transform, "Path of Valheiman");
		Action(pages[7].transform, "Open path", "Pick a piece of gear. Set its rarity, level, sockets, sigils, jewels, affixes, and buff numbers. Nothing is spent.", (UnityAction)delegate
		{
			TogglePath();
		}, 62);
		Header(pages[7].transform, "Points");
		Action(pages[7].transform, "Skill points +1", "Adds one unspent passive-tree point.", (UnityAction)delegate
		{
			ValheimMod.PovSkillPoints(1);
			RefreshPathPoints();
		}, -1);
		Action(pages[7].transform, "Skill points +10", "Adds ten unspent passive-tree points.", (UnityAction)delegate
		{
			ValheimMod.PovSkillPoints(10);
			RefreshPathPoints();
		}, -1);
		Action(pages[7].transform, "Craft points +1", "Adds one unspent craft-tree point.", (UnityAction)delegate
		{
			ValheimMod.PovCraftPoints(1);
			RefreshPathPoints();
		}, -1);
		Action(pages[7].transform, "Craft points +10", "Adds ten unspent craft-tree points.", (UnityAction)delegate
		{
			ValheimMod.PovCraftPoints(10);
			RefreshPathPoints();
		}, -1);
		Header(pages[7].transform, "Tree stats");
		PovSlider("Rune shield", 170, 10000f, false, "Flat rune shield added on top of the tree. 0 leaves the tree value alone.");
		PovSlider("Rune shield %", 171, 300f, true, "Percent rune shield. 20 is +20%.");
		PovSlider("Shield regen %", 560, 300f, true, "How fast rune shield refills. 20 is +20%.");
		PovSlider("Might", 246, 500f, false, "Might from the tree, added on top.");
		PovSlider("Finesse", 247, 500f, false, "Finesse from the tree, added on top.");
		PovSlider("Spirit", 248, 500f, false, "Spirit from the tree, added on top.");
		PovSlider("Health", 0, 2000f, false, "Flat life from the tree.");
		PovSlider("Health %", 1, 300f, true, "Percent life. 20 is +20%.");
		PovSlider("Stamina", 2, 2000f, false, "Flat stamina from the tree.");
		PovSlider("Stamina %", 3, 300f, true, "Percent stamina. 20 is +20%.");
		PovSlider("Eitr", 4, 2000f, false, "Flat eitr from the tree.");
		PovSlider("Eitr %", 5, 300f, true, "Percent eitr. 20 is +20%.");
		PovSlider("Armor", 110, 2000f, false, "Flat armor from the tree.");
		PovSlider("Armor %", 111, 300f, true, "Percent armor. 20 is +20%.");
		PovSlider("Move speed %", 127, 200f, true, "Percent move speed. 20 is +20%.");
		PovSlider("Crit chance %", 25, 100f, true, "Crit chance. 20 is +20%.");
		SliderRow(pages[7].transform, "Elemental resist %", ValheimMod.PovStatShown(113, true), 0f, 75f, "0", delegate(float value)
		{
			ValheimMod.PovSetResists(value);
		}, "Fire, frost, lightning, and poison resist. 20 is +20% each.");
		PovSlider("Carry weight", 142, 3000f, false, "Flat carry weight from the tree.");
		PovSlider("Thorns", 567, 1000f, false, "Flat thorns from the tree.");
	}

	private static void PovSlider(string caption, int id, float max, bool percent, string tip)
	{
		SliderRow(pages[7].transform, caption, ValheimMod.PovStatShown(id, percent), 0f, max, "0", delegate(float value)
		{
			ValheimMod.PovSetStat(id, value, percent);
		}, tip);
	}

	private static void RefreshPathPoints()
	{
		if ((UnityEngine.Object)(object)povPop != (UnityEngine.Object)null && povPop.activeSelf)
		{
			FillPath();
		}
	}

	private static void EnsurePath()
	{
		if ((UnityEngine.Object)(object)povPop != (UnityEngine.Object)null)
		{
			return;
		}
		ScrollRect scroll;
		povPop = MakePopup("pathpop", "Path", new Vector2(760f, 560f), new Vector2(40f, -20f), out povHead, out povRows, out scroll);
		povPop.SetActive(false);
		povRarityPop = SubPopup("pathrarity", "Rarity", "Magic, Rare, Unique, and Legendary. Random rolls the properties. Best then raises each single value.", new Vector2(560f, 460f), new Vector2(360f, 40f), out povRarityRows);
		povSocketPop = SubPopup("pathsockets", "Sockets", "Runic is ordinary. Divine makes the sigil stronger. Corrupted takes a blight sigil. Up to four.", new Vector2(520f, 420f), new Vector2(380f, 20f), out povSocketRows);
		povSigilPop = SubPopup("pathsigils", "Sigils", "Puts a sigil into a free socket that fits it. The sigil item is not spent.", new Vector2(560f, 520f), new Vector2(340f, 8f), out povSigilRows);
		povJewelPop = SubPopup("pathjewels", "Jewels", "Adds a jewel to your bag. Socket it on the passive tree the usual way.", new Vector2(520f, 520f), new Vector2(400f, 0f), out povJewelRows);
		povAffixPop = SubPopup("pathaffix", "Affixes", "Adds one property by its id. Raise on the main window pushes current values to their top.", new Vector2(560f, 520f), new Vector2(300f, -10f), out povAffixRows);
		povBuffPop = SubPopup("pathbuff", "Buffs", "Type a number, then set one already on the item or add another. Health, eitr, strength, thorns, and weapon damage all take that number.", new Vector2(620f, 560f), new Vector2(280f, -20f), out povBuffRows);
		povTunePop = SubPopup("pathtune", "Tune", "Item level, reforge, raise, clear, reset to plain, or break the item down.", new Vector2(480f, 460f), new Vector2(420f, 30f), out povTuneRows);
	}

	public static void FillPath()
	{
		if ((UnityEngine.Object)(object)povRows == (UnityEngine.Object)null)
		{
			return;
		}
		ClearRows(povRows);
		if (povPick != null)
		{
			povPick = ValheimMod.SameSlot(povPick);
		}
		List<ValheimMod.PovEntry> rows = ValheimMod.PovEntries();
		bool still = false;
		for (int s = 0; s < rows.Count; s++)
		{
			if (object.ReferenceEquals(rows[s].item, povPick))
			{
				still = true;
			}
		}
		if (!still)
		{
			povPick = null;
		}
		if (rows.Count == 0)
		{
			Header(povRows, "No gear in the bag can take Path of Valheiman properties.");
		}
		for (int i = 0; i < rows.Count; i++)
		{
			ValheimMod.PovEntry entry = rows[i];
			object captured = entry.item;
			GameObject row = New("pov", povRows);
			Image bg = Solid(row, object.ReferenceEquals(captured, povPick) ? Track : Row);
			LayoutElement box = row.AddComponent<LayoutElement>();
			box.minHeight = 36f;
			box.preferredHeight = 36f;
			Text name = TextOf(row.transform, entry.title, 14, (FontStyle)0, Ink, (TextAnchor)3);
			((Graphic)name).rectTransform.offsetMin = new Vector2(10f, 0f);
			((Graphic)name).rectTransform.offsetMax = new Vector2(-12f, 0f);
			Button pick = row.AddComponent<Button>();
			((Selectable)pick).targetGraphic = (Graphic)(object)bg;
			((UnityEvent)pick.onClick).AddListener((UnityAction)delegate
			{
				povPick = captured;
				FillPath();
			});
		}
		FillPathDetail();
		FillPovSubs();
	}

	private static void FillPathDetail()
	{
		ClearRows(povHead);
		if (povPick == null)
		{
			PathTitle("No item selected");
			PathNote("Pick a piece of gear below.");
			return;
		}
		PathTitle(ValheimMod.PovTitle(povPick, ValheimMod.PovRarity(povPick)));
		GameObject wrap = New("acts", povHead);
		LayoutElement wrapBox = wrap.AddComponent<LayoutElement>();
		wrapBox.minHeight = 64f;
		wrapBox.preferredHeight = 64f;
		wrapBox.flexibleHeight = 0f;
		VerticalLayoutGroup column = wrap.AddComponent<VerticalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)column).spacing = 4f;
		((HorizontalOrVerticalLayoutGroup)column).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)column).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)column).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)column).childForceExpandHeight = false;
		GameObject top = New("top", wrap.transform);
		LayoutElement topBox = top.AddComponent<LayoutElement>();
		topBox.minHeight = 30f;
		topBox.preferredHeight = 30f;
		HorizontalLayoutGroup topGroup = top.AddComponent<HorizontalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)topGroup).spacing = 6f;
		((HorizontalOrVerticalLayoutGroup)topGroup).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)topGroup).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)topGroup).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)topGroup).childForceExpandHeight = false;
		PathBar(top.transform, "Rarity", "Choose Magic, Rare, Unique, or Legendary.", (UnityAction)delegate
		{
			OpenPov(povRarityPop);
		});
		PathBar(top.transform, "Sockets", "Add or remove runic, divine, and corrupted sockets.", (UnityAction)delegate
		{
			OpenPov(povSocketPop);
		});
		PathBar(top.transform, "Sigils", "Put a sigil into a free socket.", (UnityAction)delegate
		{
			OpenPov(povSigilPop);
		});
		PathBar(top.transform, "Jewels", "Add a jewel to your bag.", (UnityAction)delegate
		{
			OpenPov(povJewelPop);
		});
		GameObject bottom = New("bottom", wrap.transform);
		LayoutElement bottomBox = bottom.AddComponent<LayoutElement>();
		bottomBox.minHeight = 30f;
		bottomBox.preferredHeight = 30f;
		HorizontalLayoutGroup bottomGroup = bottom.AddComponent<HorizontalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)bottomGroup).spacing = 6f;
		((HorizontalOrVerticalLayoutGroup)bottomGroup).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)bottomGroup).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)bottomGroup).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)bottomGroup).childForceExpandHeight = false;
		PathBar(bottom.transform, "Affixes", "Add a specific property.", (UnityAction)delegate
		{
			OpenPov(povAffixPop);
		});
		PathBar(bottom.transform, "Buffs", "Set the numbers, or add health, eitr, strength, thorns, or weapon damage.", (UnityAction)delegate
		{
			OpenPov(povBuffPop);
		});
		PathBar(bottom.transform, "Tune", "Item level, reforge, raise, clear, or disenchant.", (UnityAction)delegate
		{
			OpenPov(povTunePop);
		});
		PathNote(ValheimMod.PovBlurb(povPick));
	}

	private static void OpenPov(GameObject popup)
	{
		if (povPick == null)
		{
			ValheimMod.Note("select an item first");
			return;
		}
		popup.SetActive(true);
		popup.transform.SetAsLastSibling();
		FillPovSubs();
	}

	private static void FillPovSubs()
	{
		if ((UnityEngine.Object)(object)povRarityPop != (UnityEngine.Object)null && povRarityPop.activeSelf)
		{
			FillPovRarity();
		}
		if ((UnityEngine.Object)(object)povSocketPop != (UnityEngine.Object)null && povSocketPop.activeSelf)
		{
			FillPovSockets();
		}
		if ((UnityEngine.Object)(object)povSigilPop != (UnityEngine.Object)null && povSigilPop.activeSelf)
		{
			FillPovSigils();
		}
		if ((UnityEngine.Object)(object)povJewelPop != (UnityEngine.Object)null && povJewelPop.activeSelf)
		{
			FillPovJewels();
		}
		if ((UnityEngine.Object)(object)povAffixPop != (UnityEngine.Object)null && povAffixPop.activeSelf)
		{
			FillPovAffixes();
		}
		if ((UnityEngine.Object)(object)povBuffPop != (UnityEngine.Object)null && povBuffPop.activeSelf)
		{
			FillPovBuffs();
		}
		if ((UnityEngine.Object)(object)povTunePop != (UnityEngine.Object)null && povTunePop.activeSelf)
		{
			FillPovTune();
		}
	}

	private static void FillPovRarity()
	{
		ClearRows(povRarityRows);
		if (povPick == null)
		{
			Header(povRarityRows, "Select an item first.");
			return;
		}
		EnchantLine(povRarityRows, ValheimMod.PovTitle(povPick, ValheimMod.PovRarity(povPick)), null, null, null);
		PathLevelField(povRarityRows);
		string[] names = new string[] { "Magic", "Rare", "Unique", "Legendary" };
		for (int i = 0; i < names.Length; i++)
		{
			string rarity = names[i];
			object item = povPick;
			ChoiceLine(povRarityRows, rarity, "Random", "Roll this rarity. Empty level keeps the item's current level.", (UnityAction)delegate
			{
				ValheimMod.PovRollAt(item, rarity, false, PathLevel());
				FillPath();
			}, "Best", "Roll it, then set each single-value affix to its maximum.", (UnityAction)delegate
			{
				ValheimMod.PovRollAt(item, rarity, true, PathLevel());
				FillPath();
			});
		}
	}

	private static void FillPovSockets()
	{
		ClearRows(povSocketRows);
		if (povPick == null)
		{
			Header(povSocketRows, "Select an item first.");
			return;
		}
		object item = povPick;
		EnchantLine(povSocketRows, ValheimMod.PovSocketText(item).Replace("\n", "  "), null, null, null);
		EnchantLine(povSocketRows, "Add a runic socket", "Add", "Ordinary socket.", (UnityAction)delegate
		{
			ValheimMod.PovAddSocket(item, "runic");
			FillPath();
		});
		EnchantLine(povSocketRows, "Add a divine socket", "Add", "A sigil in a divine socket is stronger.", (UnityAction)delegate
		{
			ValheimMod.PovAddSocket(item, "divine");
			FillPath();
		});
		EnchantLine(povSocketRows, "Add a corrupted socket", "Add", "Takes a blight sigil.", (UnityAction)delegate
		{
			ValheimMod.PovAddSocket(item, "corrupted");
			FillPath();
		});
		EnchantLine(povSocketRows, "Remove the last socket", "Remove", "Drops the last socket and a sigil sitting in it.", (UnityAction)delegate
		{
			ValheimMod.PovDropSocket(item);
			FillPath();
		});
		EnchantLine(povSocketRows, "Clear sockets and sigils", "Clear", "Removes every socket and sigil on this item.", (UnityAction)delegate
		{
			ValheimMod.PovClearSockets(item);
			FillPath();
		});
	}

	private static void FillPovSigils()
	{
		ClearRows(povSigilRows);
		if (povPick == null)
		{
			Header(povSigilRows, "Select an item first.");
			return;
		}
		object item = povPick;
		EnchantLine(povSigilRows, "Clear sigils, keep the sockets", "Clear", "Empties the sockets.", (UnityAction)delegate
		{
			ValheimMod.PovClearSigils(item);
			FillPath();
		});
		List<ValheimMod.PovPick> rows = ValheimMod.PovSigilPicks();
		if (rows.Count == 0)
		{
			Header(povSigilRows, "No sigil list yet. Open a world with Path of Valheiman loaded.");
			return;
		}
		for (int i = 0; i < rows.Count; i++)
		{
			string id = rows[i].id;
			EnchantLine(povSigilRows, rows[i].title, "Set", "Put this sigil in the first free socket that fits.", (UnityAction)delegate
			{
				ValheimMod.PovInsertSigil(item, id);
				FillPath();
			});
		}
	}

	private static void FillPovJewels()
	{
		ClearRows(povJewelRows);
		EnchantLine(povJewelRows, "One of every jewel", "Give all", "Adds every jewel kind to your bag.", (UnityAction)delegate
		{
			ValheimMod.PovGiveJewels();
		});
		List<ValheimMod.PovPick> rows = ValheimMod.PovJewelPicks();
		if (rows.Count == 0)
		{
			Header(povJewelRows, "No jewel list yet. Open a world with Path of Valheiman loaded.");
			return;
		}
		for (int i = 0; i < rows.Count; i++)
		{
			string id = rows[i].id;
			EnchantLine(povJewelRows, rows[i].title, "Give", "Adds this jewel to your bag.", (UnityAction)delegate
			{
				ValheimMod.PovGiveJewel(id);
			});
		}
	}

	private static void FillPovAffixes()
	{
		ClearRows(povAffixRows);
		povAffixSearch = null;
		if (povPick == null)
		{
			Header(povAffixRows, "Select an item first.");
			return;
		}
		object item = povPick;
		povFilling = true;
		povAffixSearch = Field(povAffixRows, "Search affixes", povAffixFilter);
		povFilling = false;
		((UnityEvent<string>)(object)povAffixSearch.onValueChanged).AddListener((UnityAction<string>)delegate(string value)
		{
			if (povFilling)
			{
				return;
			}
			povAffixFilter = value;
			ShowAffixMatches(item);
		});
		ShowAffixMatches(item);
	}

	private static void ShowAffixMatches(object item)
	{
		if ((UnityEngine.Object)(object)povAffixSearch == (UnityEngine.Object)null)
		{
			return;
		}
		ClearTail(povAffixRows, ((Component)povAffixSearch).transform);
		List<ValheimMod.PovPick> rows = ValheimMod.PovAffixPicks();
		string filter = povAffixFilter.Trim().ToLowerInvariant();
		int shown = 0;
		for (int i = 0; i < rows.Count; i++)
		{
			if (filter.Length > 0 && rows[i].title.ToLowerInvariant().IndexOf(filter) < 0 && rows[i].id.ToLowerInvariant().IndexOf(filter) < 0)
			{
				continue;
			}
			shown++;
			if (shown > 80)
			{
				Header(povAffixRows, "Showing 80. Type more of the name.");
				break;
			}
			string id = rows[i].id;
			EnchantLine(povAffixRows, rows[i].title, "Add", id, (UnityAction)delegate
			{
				ValheimMod.PovAddAffix(item, id);
				FillPath();
			});
		}
		if (rows.Count == 0)
		{
			Header(povAffixRows, "No affix list yet.");
		}
	}

	private static void FillPovBuffs()
	{
		ClearRows(povBuffRows);
		povBuffSearch = null;
		if (povPick == null)
		{
			Header(povBuffRows, "Select an item first.");
			return;
		}
		object item = povPick;
		Header(povBuffRows, "The number is written as you type it. It can sit past the normal roll.");
		povFilling = true;
		InputField amount = Field(povBuffRows, "Amount", povBuffAmount);
		povFilling = false;
		((UnityEvent<string>)(object)amount.onValueChanged).AddListener((UnityAction<string>)delegate(string value)
		{
			if (!povFilling)
			{
				povBuffAmount = value;
			}
		});
		List<ValheimMod.PovPick> implicits = ValheimMod.PovImplicits(item);
		if (implicits.Count > 0)
		{
			Header(povBuffRows, "Implicits");
		}
		for (int h = 0; h < implicits.Count; h++)
		{
			string implicitId = implicits[h].id;
			EnchantLine(povBuffRows, implicits[h].title, "Set", "Write the amount onto this base line. Jewels, rings, belts, and staves keep these even with no rolled rarity.", (UnityAction)delegate
			{
				float number;
				if (!BuffAmount(out number))
				{
					return;
				}
				ValheimMod.PovSetImplicit(item, implicitId, number);
				FillPath();
			});
		}
		List<ValheimMod.PovBuff> have = ValheimMod.PovBuffs(item);
		if (have.Count == 0)
		{
			Header(povBuffRows, "Nothing on this item yet. Roll a rarity, or add one below.");
		}
		for (int i = 0; i < have.Count; i++)
		{
			int index = have[i].index;
			ChoiceLine(povBuffRows, have[i].title, "Set", "Write the amount onto this property.", (UnityAction)delegate
			{
				float number;
				if (!BuffAmount(out number))
				{
					return;
				}
				ValheimMod.PovSetBuff(item, index, number);
				FillPath();
			}, "Drop", "Remove this property.", (UnityAction)delegate
			{
				ValheimMod.PovDropBuff(item, index);
				FillPath();
			});
		}
		Header(povBuffRows, "Add");
		EnchantLine(povBuffRows, "Add a random valid buff", "Roll", "Picks a property this item can roll. A full item still gets one, up to sixteen. It ignores the amount above.", (UnityAction)delegate
		{
			ValheimMod.PovRandomBuff(item);
			FillPath();
		});
		string[] ids = new string[]
		{
			"gear.max-health", "gear.max-stamina", "gear.max-eitr", "weapon.might", "weapon.finesse", "weapon.spirit", "buff.thorns",
			"weapon.added-poison", "weapon.added-fire", "weapon.added-frost", "weapon.added-lightning", "weapon.added-spirit",
			"weapon.added-blunt", "weapon.added-slash", "weapon.added-pierce"
		};
		string[] names = new string[]
		{
			"Maximum health", "Maximum stamina", "Maximum eitr", "Strength", "Finesse", "Spirit", "Thorns damage",
			"Poison damage", "Fire damage", "Frost damage", "Lightning damage", "Spirit damage",
			"Blunt damage", "Slashing damage", "Piercing damage"
		};
		for (int n = 0; n < ids.Length; n++)
		{
			string id = ids[n];
			EnchantLine(povBuffRows, names[n], "Add", "Put this on the item at the amount above. Adding it again overwrites the number.", (UnityAction)delegate
			{
				float number;
				if (!BuffAmount(out number))
				{
					return;
				}
				ValheimMod.PovWriteBuff(item, id, number);
				FillPath();
			});
		}
		Header(povBuffRows, "Any other property");
		povFilling = true;
		povBuffSearch = Field(povBuffRows, "Search", povBuffFilter);
		povFilling = false;
		((UnityEvent<string>)(object)povBuffSearch.onValueChanged).AddListener((UnityAction<string>)delegate(string value)
		{
			if (povFilling)
			{
				return;
			}
			povBuffFilter = value;
			ShowBuffMatches(item);
		});
		ShowBuffMatches(item);
	}

	private static void ShowBuffMatches(object item)
	{
		if ((UnityEngine.Object)(object)povBuffSearch == (UnityEngine.Object)null)
		{
			return;
		}
		ClearTail(povBuffRows, ((Component)povBuffSearch).transform);
		string filter = povBuffFilter.Trim().ToLowerInvariant();
		if (filter.Length == 0)
		{
			Header(povBuffRows, "Search if the one you want is not listed above.");
			return;
		}
		List<ValheimMod.PovPick> rows = ValheimMod.PovBuffPicks();
		int shown = 0;
		for (int p = 0; p < rows.Count; p++)
		{
			if (rows[p].title.ToLowerInvariant().IndexOf(filter) < 0 && rows[p].id.ToLowerInvariant().IndexOf(filter) < 0)
			{
				continue;
			}
			shown++;
			if (shown > 60)
			{
				Header(povBuffRows, "Showing 60. Type more of the name.");
				break;
			}
			string id = rows[p].id;
			EnchantLine(povBuffRows, rows[p].title, "Add", id, (UnityAction)delegate
			{
				float number;
				if (!BuffAmount(out number))
				{
					return;
				}
				ValheimMod.PovWriteBuff(item, id, number);
				FillPath();
			});
		}
		if (shown == 0)
		{
			Header(povBuffRows, "No property matches.");
		}
	}

	private static bool BuffAmount(out float number)
	{
		if (!float.TryParse(povBuffAmount.Trim(), out number))
		{
			ValheimMod.Note("type a number, like 100");
			return false;
		}
		return true;
	}

	private static void PathBar(Transform parent, string text, string tip, UnityAction click)
	{
		Button button = Button(parent, text, 100f, 28f);
		LayoutElement box = ((Component)button).gameObject.AddComponent<LayoutElement>();
		box.preferredWidth = 100f;
		box.flexibleWidth = 1f;
		box.minWidth = 72f;
		box.preferredHeight = 28f;
		box.minHeight = 28f;
		((UnityEvent)button.onClick).AddListener(click);
		Tip(((Component)button).gameObject, tip);
	}

	private static void FillPovTune()
	{
		ClearRows(povTuneRows);
		if (povPick == null)
		{
			Header(povTuneRows, "Select an item first.");
			return;
		}
		object item = povPick;
		PathLevelField(povTuneRows);
		EnchantLine(povTuneRows, "Write the item level", "Set", "Stores the level on the item. It does not reroll.", (UnityAction)delegate
		{
			ValheimMod.PovSetLevel(item, PathLevel());
			FillPath();
		});
		EnchantLine(povTuneRows, "Reforge the magic properties", "Reforge", "Replaces the properties on a magic item.", (UnityAction)delegate
		{
			ValheimMod.PovReforge(item);
			FillPath();
		});
		EnchantLine(povTuneRows, "Raise current values", "Raise", "Sets each single-value affix to its maximum.", (UnityAction)delegate
		{
			ValheimMod.PovBest(item);
			FillPath();
		});
		EnchantLine(povTuneRows, "Clear rolled properties", "Clear", "Removes the gear data. Epic Loot data stays.", (UnityAction)delegate
		{
			ValheimMod.PovClear(item);
			FillPath();
		});
		EnchantLine(povTuneRows, "Reset to a plain item", "Reset", "Strips rarity, affixes, sockets, sigils, seals, and item level. The item and its Epic Loot data stay.", (UnityAction)delegate
		{
			ValheimMod.PovReset(item);
			FillPath();
		});
		EnchantLine(povTuneRows, "Disenchant", "Break", "Breaks the item down and gives the materials.", (UnityAction)delegate
		{
			ValheimMod.PovDisenchant(item);
			FillPath();
		});
	}

	private static void PathLevelField(Transform parent)
	{
		povFilling = true;
		InputField field = Field(parent, "Item level 1-100", povLevel);
		povFilling = false;
		((UnityEvent<string>)(object)field.onValueChanged).AddListener((UnityAction<string>)delegate(string value)
		{
			if (!povFilling)
			{
				povLevel = value;
			}
		});
	}

	private static int PathLevel()
	{
		int level;
		if (!int.TryParse(povLevel.Trim(), out level))
		{
			return 0;
		}
		if (level < 1)
		{
			return 1;
		}
		if (level > 100)
		{
			return 100;
		}
		return level;
	}

	private static void PathTitle(string text)
	{
		GameObject title = New("pick", povHead);
		LayoutElement box = title.AddComponent<LayoutElement>();
		box.minHeight = 26f;
		box.preferredHeight = 26f;
		box.flexibleHeight = 0f;
		Text label = TextOf(title.transform, text, 16, (FontStyle)1, Ink, (TextAnchor)3);
		((Graphic)label).rectTransform.offsetMin = new Vector2(4f, 0f);
		((Graphic)label).rectTransform.offsetMax = new Vector2(-4f, 0f);
	}

	private static void PathNote(string text)
	{
		if (text == null)
		{
			text = "";
		}
		int lines = 1;
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] == '\n')
			{
				lines++;
			}
		}
		float height = 10f + lines * 18f;
		if (height < 40f)
		{
			height = 40f;
		}
		if (height > 132f)
		{
			height = 132f;
		}
		GameObject stats = New("stats", povHead);
		Solid(stats, Row);
		LayoutElement box = stats.AddComponent<LayoutElement>();
		box.minHeight = height;
		box.preferredHeight = height;
		box.flexibleHeight = 0f;
		Text body = TextOf(stats.transform, text, 14, (FontStyle)0, Ink, (TextAnchor)0);
		body.supportRichText = false;
		body.verticalOverflow = (VerticalWrapMode)0;
		body.horizontalOverflow = (HorizontalWrapMode)0;
		((Graphic)body).rectTransform.offsetMin = new Vector2(8f, 4f);
		((Graphic)body).rectTransform.offsetMax = new Vector2(-8f, -4f);
	}

	private static void BuildServerPage()
	{
		Header(pages[8].transform, "Who is online");
		GameObject body = New("serverbody", pages[8].transform);
		LayoutElement box = body.AddComponent<LayoutElement>();
		box.minHeight = 40f;
		VerticalLayoutGroup layout = body.AddComponent<VerticalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)layout).spacing = 4f;
		((HorizontalOrVerticalLayoutGroup)layout).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)layout).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)layout).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)layout).childForceExpandHeight = false;
		serverRows = body.transform;
		FillServer();
	}

	public static void PumpServer()
	{
		if (currentTab != 8 || (UnityEngine.Object)(object)serverRows == (UnityEngine.Object)null)
		{
			return;
		}
		serverClock += 0.05f;
		if (serverClock < 1f)
		{
			return;
		}
		serverClock = 0f;
		FillServer();
	}

	public static void FillServer()
	{
		if ((UnityEngine.Object)(object)serverRows == (UnityEngine.Object)null)
		{
			return;
		}
		ClearRows(serverRows);
		Header(serverRows, ValheimMod.ServerTitle());
		List<ValheimMod.ServerLine> lines = ValheimMod.ServerLines();
		int admins = 0;
		for (int i = 0; i < lines.Count; i++)
		{
			if (lines[i].role != null && lines[i].role.IndexOf("admin") >= 0)
			{
				admins++;
			}
		}
		if (admins == 0)
		{
			Header(serverRows, "No admins online. A moderator list is not sent to clients.");
		}
		else
		{
			Header(serverRows, "Admins online: " + admins.ToString());
		}
		if (lines.Count == 0)
		{
			Header(serverRows, "Nobody else is listed yet.");
			return;
		}
		for (int j = 0; j < lines.Count; j++)
		{
			string text = lines[j].name;
			if (lines[j].role != null && lines[j].role.Length > 0)
			{
				text += "  ·  " + lines[j].role;
			}
			GameObject row = New("online", serverRows);
			Solid(row, Row);
			LayoutElement box = row.AddComponent<LayoutElement>();
			box.minHeight = 32f;
			box.preferredHeight = 32f;
			Text name = TextOf(row.transform, text, 14, (FontStyle)0, Ink, (TextAnchor)3);
			((Graphic)name).rectTransform.offsetMin = new Vector2(10f, 0f);
			((Graphic)name).rectTransform.offsetMax = new Vector2(-10f, 0f);
		}
	}
}
