using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Partial of ValheimMenu. csc /langversion:5. Keep new syntax out of these files.
public static partial class ValheimMenu
{
	private static GameObject enchantPop;

	private static Transform enchantHead;

	private static Transform enchantRows;

	private static object enchantPick;

	private static GameObject rarityPop;

	private static Transform rarityRows;

	private static GameObject augmentPop;

	private static Transform augmentRows;

	private static int augmentFocus = -1;

	private static GameObject disenchantPop;

	private static Transform disenchantRows;

	private static GameObject runePop;

	private static Transform runeRows;

	private static GameObject upgradePop;

	private static Transform upgradeRows;

	public static void ToggleEnchants()
	{
		if (!ValheimMod.EpicLootOn())
		{
			return;
		}
		EnsureEnchants();
		ShowPopup(enchantPop);
		if (enchantPop.activeSelf)
		{
			FillEnchants();
		}
	}

	private static void BuildEnchantPage()
	{
		Header(pages[6].transform, "EpicLoot");
		Action(pages[6].transform, "Open enchants", "Pick an item, then enchant, add or remove effects, disenchant, pull a rune, or set a value. This window does not charge. Recycle still returns materials.", (UnityAction)delegate
		{
			ToggleEnchants();
		}, 56);
	}

	private static void EnsureEnchants()
	{
		if ((UnityEngine.Object)(object)enchantPop != (UnityEngine.Object)null)
		{
			return;
		}
		ScrollRect scroll;
		enchantPop = MakePopup("enchants", "Enchants", new Vector2(760f, 560f), new Vector2(40f, -20f), out enchantHead, out enchantRows, out scroll);
		LayoutElement headBox = ((Component)enchantHead).GetComponent<LayoutElement>();
		headBox.flexibleHeight = 1f;
		headBox.minHeight = 168f;
		enchantPop.SetActive(false);
		rarityPop = SubPopup("enchantrarity", "Enchant", "Puts a rarity on this item. Random rolls the effects. Best keeps that roll and sets every value to its highest.", new Vector2(520f, 420f), new Vector2(360f, 70f), out rarityRows);
		augmentPop = SubPopup("augmentpop", "Augment", "Add, remove, or replace effects. Random rolls the value. Best takes the highest. Nothing is spent.", new Vector2(620f, 520f), new Vector2(340f, 16f), out augmentRows);
		disenchantPop = SubPopup("disenchantpop", "Disenchant", "Takes the enchant off and returns the sacrifice materials. It does not charge.", new Vector2(460f, 380f), new Vector2(410f, 50f), out disenchantRows);
		runePop = SubPopup("runepop", "Runes", "Pull an effect into a rune, or etch a rune you are carrying onto an effect. No extra material cost.", new Vector2(560f, 480f), new Vector2(370f, 10f), out runeRows);
		upgradePop = SubPopup("upgradepop", "Upgrade", "Random rolls a new value on that effect. Best sets the highest. It cannot fail.", new Vector2(560f, 420f), new Vector2(390f, 40f), out upgradeRows);
	}

	private static GameObject SubPopup(string id, string title, string hint, Vector2 size, Vector2 pos, out Transform rows)
	{
		Transform header;
		ScrollRect scroll;
		GameObject popup = MakePopup(id, title, size, pos, out header, out rows, out scroll);
		Header(header, hint);
		popup.SetActive(false);
		return popup;
	}

	private static void OpenSub(GameObject popup)
	{
		if (enchantPick == null)
		{
			ValheimMod.Note("select an item first");
			return;
		}
		popup.SetActive(true);
		popup.transform.SetAsLastSibling();
		FillSubs();
	}

	public static void FillEnchants()
	{
		if ((UnityEngine.Object)(object)enchantRows == (UnityEngine.Object)null)
		{
			return;
		}
		ClearRows(enchantRows);
		if (enchantPick != null)
		{
			enchantPick = ValheimMod.SameSlot(enchantPick);
		}
		List<ValheimMod.EnchantEntry> rows = ValheimMod.EnchantEntries();
		bool still = false;
		for (int s = 0; s < rows.Count; s++)
		{
			if (object.ReferenceEquals(rows[s].item, enchantPick))
			{
				still = true;
			}
		}
		if (!still)
		{
			enchantPick = null;
			augmentFocus = -1;
		}
		if (rows.Count == 0)
		{
			Header(enchantRows, "Nothing you are carrying can take an enchant, or you are not in a world yet.");
		}
		for (int i = 0; i < rows.Count; i++)
		{
			ValheimMod.EnchantEntry entry = rows[i];
			object captured = entry.item;
			bool enchanted = entry.kind == 1;
			GameObject row = New("enchant", enchantRows);
			Image bg = Solid(row, object.ReferenceEquals(captured, enchantPick) ? Track : Row);
			LayoutElement box = row.AddComponent<LayoutElement>();
			box.minHeight = 36f;
			box.preferredHeight = 36f;
			Text name = TextOf(row.transform, entry.title, 14, (FontStyle)0, Ink, (TextAnchor)3);
			((Graphic)name).rectTransform.offsetMin = new Vector2(10f, 0f);
			((Graphic)name).rectTransform.offsetMax = new Vector2(enchanted ? -104f : -12f, 0f);
			Button pick = row.AddComponent<Button>();
			((Selectable)pick).targetGraphic = (Graphic)(object)bg;
			((UnityEvent)pick.onClick).AddListener((UnityAction)delegate
			{
				enchantPick = captured;
				augmentFocus = -1;
				FillEnchants();
			});
			if (enchanted)
			{
				PinButton(row.transform, "Recycle", 88f, 8f, "Break this enchant down and return the sacrifice materials.", (UnityAction)delegate
				{
					enchantPick = captured;
					ValheimMod.DisenchantAt(captured);
					FillEnchants();
				});
			}
		}
		FillDetail();
		FillSubs();
	}

	private static void FillDetail()
	{
		ClearRows(enchantHead);
		if (enchantPick == null)
		{
			DetailTitle("No item selected");
			DetailStats("Pick an item below. Enchanted rows have Recycle, which breaks the enchant down.");
			return;
		}
		DetailTitle(ValheimMod.EnchantTitle(enchantPick));
		GameObject bar = New("acts", enchantHead);
		LayoutElement barBox = bar.AddComponent<LayoutElement>();
		barBox.minHeight = 32f;
		barBox.preferredHeight = 32f;
		HorizontalLayoutGroup group = bar.AddComponent<HorizontalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)group).spacing = 6f;
		((LayoutGroup)group).childAlignment = (TextAnchor)3;
		((HorizontalOrVerticalLayoutGroup)group).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)group).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)group).childForceExpandWidth = false;
		((HorizontalOrVerticalLayoutGroup)group).childForceExpandHeight = true;
		BarButton(bar.transform, "Enchant", "Put a rarity on this item. Choose a random roll or the best values.", (UnityAction)delegate
		{
			OpenSub(rarityPop);
		});
		BarButton(bar.transform, "Augment", "Add, remove, or replace effects. No cost.", (UnityAction)delegate
		{
			augmentFocus = -1;
			OpenSub(augmentPop);
		});
		BarButton(bar.transform, "Disenchant", "Take the enchant off and keep the materials it returns.", (UnityAction)delegate
		{
			OpenSub(disenchantPop);
		});
		BarButton(bar.transform, "Runes", "Pull an effect into a rune, or etch a rune onto an effect.", (UnityAction)delegate
		{
			OpenSub(runePop);
		});
		BarButton(bar.transform, "Upgrade", "Reroll one effect, or set it to its highest value.", (UnityAction)delegate
		{
			OpenSub(upgradePop);
		});
		DetailStats(ValheimMod.EnchantBlurb(enchantPick));
	}

	private static void DetailTitle(string text)
	{
		GameObject title = New("pick", enchantHead);
		LayoutElement box = title.AddComponent<LayoutElement>();
		box.minHeight = 28f;
		box.preferredHeight = 28f;
		Text label = TextOf(title.transform, text, 16, (FontStyle)1, Ink, (TextAnchor)3);
		((Graphic)label).rectTransform.offsetMin = new Vector2(4f, 0f);
		((Graphic)label).rectTransform.offsetMax = new Vector2(-4f, 0f);
	}

	private static void DetailStats(string text)
	{
		GameObject stats = New("stats", enchantHead);
		LayoutElement box = stats.AddComponent<LayoutElement>();
		box.flexibleHeight = 1f;
		box.minHeight = 48f;
		stats.AddComponent<RectMask2D>();
		Text body = TextOf(stats.transform, text, 14, (FontStyle)0, Ink, (TextAnchor)0);
		body.supportRichText = true;
		body.verticalOverflow = (VerticalWrapMode)1;
		body.horizontalOverflow = (HorizontalWrapMode)0;
		((Graphic)body).rectTransform.offsetMin = new Vector2(4f, 4f);
		((Graphic)body).rectTransform.offsetMax = new Vector2(-4f, -4f);
	}

	private static void BarButton(Transform parent, string text, string tip, UnityAction click)
	{
		Button button = Button(parent, text, 112f, 28f);
		RectTransform rect = ((Component)button).GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(0f, 0f);
		rect.anchorMax = new Vector2(0f, 1f);
		rect.pivot = new Vector2(0f, 0.5f);
		LayoutElement box = ((Component)button).gameObject.AddComponent<LayoutElement>();
		box.preferredWidth = 112f;
		box.minWidth = 96f;
		box.preferredHeight = 28f;
		box.minHeight = 28f;
		((UnityEvent)button.onClick).AddListener(click);
		Tip(((Component)button).gameObject, tip);
	}

	private static void FillSubs()
	{
		if ((UnityEngine.Object)(object)rarityPop != (UnityEngine.Object)null && rarityPop.activeSelf)
		{
			FillRarity();
		}
		if ((UnityEngine.Object)(object)augmentPop != (UnityEngine.Object)null && augmentPop.activeSelf)
		{
			FillAugment();
		}
		if ((UnityEngine.Object)(object)disenchantPop != (UnityEngine.Object)null && disenchantPop.activeSelf)
		{
			FillDisenchant();
		}
		if ((UnityEngine.Object)(object)runePop != (UnityEngine.Object)null && runePop.activeSelf)
		{
			FillRunes();
		}
		if ((UnityEngine.Object)(object)upgradePop != (UnityEngine.Object)null && upgradePop.activeSelf)
		{
			FillUpgrade();
		}
	}

	private static void FillRarity()
	{
		ClearRows(rarityRows);
		if (enchantPick == null)
		{
			Header(rarityRows, "Select an item first.");
			return;
		}
		EnchantLine(rarityRows, ValheimMod.EnchantTitle(enchantPick), null, null, null);
		int count = ValheimMod.RarityCount();
		for (int r = 0; r < count; r++)
		{
			int rarity = r;
			string label = ValheimMod.RarityName(r);
			object item = enchantPick;
			ChoiceLine(rarityRows, label, "Random", "Roll this rarity. The effects and values are both random.", (UnityAction)delegate
			{
				ValheimMod.EnchantAt(item, rarity, false);
				FillEnchants();
			}, "Best", "Roll the effects, then set every value to its highest.", (UnityAction)delegate
			{
				ValheimMod.EnchantAt(item, rarity, true);
				FillEnchants();
			});
		}
	}

	private static void FillAugment()
	{
		ClearRows(augmentRows);
		if (enchantPick == null || !ValheimMod.IsEnchanted(enchantPick))
		{
			Header(augmentRows, "Enchant the item first.");
			return;
		}
		List<ValheimMod.EffectRow> effects = ValheimMod.EffectRows(enchantPick);
		if (augmentFocus == -1)
		{
			if (effects.Count == 0)
			{
				Header(augmentRows, "No effects yet. Add one.");
			}
			for (int i = 0; i < effects.Count; i++)
			{
				ValheimMod.EffectRow effect = effects[i];
				int index = effect.index;
				object item = enchantPick;
				ChoiceLine(augmentRows, effect.title, "Remove", "Take this effect off. The item stays enchanted.", (UnityAction)delegate
				{
					ValheimMod.RemoveEffect(item, index);
					augmentFocus = -1;
					FillEnchants();
				}, "Change", "Pick a different effect for this slot.", (UnityAction)delegate
				{
					augmentFocus = index;
					FillAugment();
				});
			}
			object addItem = enchantPick;
			EnchantLine(augmentRows, "Add an effect", "Add", "Put another effect on this item.", (UnityAction)delegate
			{
				enchantPick = addItem;
				augmentFocus = -2;
				FillAugment();
			});
			return;
		}
		EnchantLine(augmentRows, "Back to this item's effects", "Effects", "Show the effects again.", (UnityAction)delegate
		{
			augmentFocus = -1;
			FillAugment();
		});
		List<object> defs = ValheimMod.SlottableDefs(enchantPick);
		if (defs.Count == 0)
		{
			Header(augmentRows, "EpicLoot has no effects loaded.");
			return;
		}
		for (int d = 0; d < defs.Count; d++)
		{
			object def = defs[d];
			object item = enchantPick;
			int index = augmentFocus;
			string span = ValheimMod.DefSpan(def, item);
			string label = ValheimMod.DefLabel(def);
			if (span.Length > 0)
			{
				label = label + "  " + span;
			}
			ChoiceLine(augmentRows, label, "Random", "Roll a value in the range shown.", (UnityAction)delegate
			{
				ValheimMod.ApplyEffect(item, index, def, false);
				augmentFocus = -1;
				FillEnchants();
			}, "Best", "Set this effect to the high end of that range.", (UnityAction)delegate
			{
				ValheimMod.ApplyEffect(item, index, def, true);
				augmentFocus = -1;
				FillEnchants();
			});
		}
	}

	private static void FillDisenchant()
	{
		ClearRows(disenchantRows);
		if (enchantPick == null || !ValheimMod.IsEnchanted(enchantPick))
		{
			Header(disenchantRows, "Enchant the item first.");
			return;
		}
		List<string> lines = ValheimMod.DisenchantLines(enchantPick);
		for (int i = 0; i < lines.Count; i++)
		{
			EnchantLine(disenchantRows, lines[i], null, null, null);
		}
		object item = enchantPick;
		EnchantLine(disenchantRows, "Break this enchant down", "Confirm", "Remove the enchant and return the materials.", (UnityAction)delegate
		{
			ValheimMod.DisenchantAt(item);
			FillEnchants();
		});
	}

	private static void FillRunes()
	{
		ClearRows(runeRows);
		if (enchantPick == null || !ValheimMod.IsEnchanted(enchantPick))
		{
			Header(runeRows, "Enchant the item first.");
			return;
		}
		EnchantLine(runeRows, ValheimMod.ExtractModeText(), null, null, null);
		List<ValheimMod.EffectRow> effects = ValheimMod.EffectRows(enchantPick);
		bool any = false;
		for (int i = 0; i < effects.Count; i++)
		{
			if (!effects[i].extract)
			{
				continue;
			}
			any = true;
			int index = effects[i].index;
			object item = enchantPick;
			EnchantLine(runeRows, effects[i].title, "Extract", "Pull this effect off into a rune.", (UnityAction)delegate
			{
				ValheimMod.ExtractAt(item, index);
				FillEnchants();
			});
		}
		if (!any)
		{
			Header(runeRows, "No effect on this item can become a rune.");
		}
		Header(runeRows, "Etch a rune you are carrying");
		List<ValheimMod.BagRow> bag = ValheimMod.RuneBag();
		if (bag.Count == 0)
		{
			Header(runeRows, "No etched runestones in your bag.");
			return;
		}
		if (effects.Count == 0)
		{
			Header(runeRows, "This item has no effect slot to etch onto.");
			return;
		}
		for (int b = 0; b < bag.Count; b++)
		{
			object rune = bag[b].item;
			EnchantLine(runeRows, bag[b].title, null, null, null);
			for (int s = 0; s < effects.Count; s++)
			{
				int index = effects[s].index;
				object item = enchantPick;
				object stone = rune;
				EnchantLine(runeRows, "Onto " + effects[s].title, "Etch", "Etch this rune over that effect.", (UnityAction)delegate
				{
					ValheimMod.EtchAt(item, stone, index);
					FillEnchants();
				});
			}
		}
	}

	private static void FillUpgrade()
	{
		ClearRows(upgradeRows);
		if (enchantPick == null || !ValheimMod.IsEnchanted(enchantPick))
		{
			Header(upgradeRows, "Enchant the item first.");
			return;
		}
		List<ValheimMod.EffectRow> effects = ValheimMod.EffectRows(enchantPick);
		if (effects.Count == 0)
		{
			Header(upgradeRows, "This enchant has no effects.");
			return;
		}
		for (int e = 0; e < effects.Count; e++)
		{
			int index = effects[e].index;
			object item = enchantPick;
			ChoiceLine(upgradeRows, effects[e].title, "Random", "Roll a new value for this same effect.", (UnityAction)delegate
			{
				ValheimMod.RerollEffect(item, index, false);
				FillEnchants();
			}, "Best", "Set this effect to its highest value.", (UnityAction)delegate
			{
				ValheimMod.RerollEffect(item, index, true);
				FillEnchants();
			});
		}
	}

	private static void ChoiceLine(Transform parent, string title, string left, string leftTip, UnityAction leftClick, string right, string rightTip, UnityAction rightClick)
	{
		GameObject row = New("eline", parent);
		Solid(row, Row);
		LayoutElement box = row.AddComponent<LayoutElement>();
		box.minHeight = 36f;
		box.preferredHeight = 36f;
		Text name = TextOf(row.transform, title, 14, (FontStyle)0, Ink, (TextAnchor)3);
		((Graphic)name).rectTransform.offsetMin = new Vector2(10f, 0f);
		((Graphic)name).rectTransform.offsetMax = new Vector2(-180f, 0f);
		if (left != null && left.Length > 0 && leftClick != null)
		{
			PinButton(row.transform, left, 76f, 84f, leftTip, leftClick);
		}
		if (right != null && right.Length > 0 && rightClick != null)
		{
			PinButton(row.transform, right, 72f, 8f, rightTip, rightClick);
		}
	}

	private static void EnchantLine(Transform parent, string title, string button, string tip, UnityAction click)
	{
		GameObject row = New("eline", parent);
		Solid(row, Row);
		LayoutElement box = row.AddComponent<LayoutElement>();
		box.minHeight = 36f;
		box.preferredHeight = 36f;
		bool hasButton = button != null && button.Length > 0 && click != null;
		Text name = TextOf(row.transform, title, 14, (FontStyle)0, Ink, (TextAnchor)3);
		((Graphic)name).rectTransform.offsetMin = new Vector2(10f, 0f);
		((Graphic)name).rectTransform.offsetMax = new Vector2(hasButton ? -112f : -12f, 0f);
		if (hasButton)
		{
			PinButton(row.transform, button, 96f, 8f, tip, click);
		}
	}

	private static void ClearRows(Transform parent)
	{
		if ((UnityEngine.Object)(object)parent == (UnityEngine.Object)null)
		{
			return;
		}
		for (int num = parent.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)((Component)parent.GetChild(num)).gameObject);
		}
	}

	// Drops rows under a search box and leaves the box itself in place, so the caret stays.
	private static void ClearTail(Transform parent, Transform keep)
	{
		if ((UnityEngine.Object)(object)parent == (UnityEngine.Object)null || (UnityEngine.Object)(object)keep == (UnityEngine.Object)null)
		{
			return;
		}
		List<GameObject> drop = new List<GameObject>();
		bool seen = false;
		for (int i = 0; i < parent.childCount; i++)
		{
			Transform child = parent.GetChild(i);
			if (!seen)
			{
				if (child == keep)
				{
					seen = true;
				}
				continue;
			}
			drop.Add(((Component)child).gameObject);
		}
		for (int j = 0; j < drop.Count; j++)
		{
			UnityEngine.Object.DestroyImmediate((UnityEngine.Object)(object)drop[j]);
		}
	}
}
