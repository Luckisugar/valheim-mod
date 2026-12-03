using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
// EpicLoot's table dialogs need EnchantingTableUI.instance. This window does not open that UI.
// It writes the magic item directly. This menu does not charge. Recycle still returns the sacrifice materials.
public static partial class ValheimMod
{
	public class EnchantEntry
	{
		public object item;

		public string title;

		public int kind;

		public int index;

		public bool canDisenchant;

		public bool canSwap;
	}

	private static int epicLoot = -1;

	public static bool EpicLootOn()
	{
		if (epicLoot < 0)
		{
			epicLoot = (Quiet("EpicLoot.ItemDataExtensions") != null) ? 1 : 0;
		}
		return epicLoot == 1;
	}

	private static void PatchEnchant(Harmony harmony)
	{
		if (!EpicLootOn())
		{
			return;
		}
		Hook(harmony, Quiet("EpicLoot_UnityLib.EnchantingTableUIPanelBase"), "LocalPlayerCanAffordCost", "FreeEnchantCost", null, null);
		PatchEnchantPay(harmony);
	}

	private static int enchantPay;

	private static void PatchEnchantPay(Harmony harmony)
	{
		Type root = Quiet("EpicLoot.EpicLoot");
		if (root == null)
		{
			return;
		}
		Type[] types;
		try
		{
			types = root.Assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			types = ex.Types;
		}
		if (types == null)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < types.Length; i++)
		{
			Type type = types[i];
			if (type == null)
			{
				continue;
			}
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
			for (int j = 0; j < methods.Length; j++)
			{
				string methodName = methods[j].Name;
				if (methodName != "DoMainAction" && methodName != "TryPayCost")
				{
					continue;
				}
				try
				{
					HarmonyMethod beginPay = HM("BeginEnchantPay");
					HarmonyMethod endPay = HM("EndEnchantPay");
					if (beginPay != null && endPay != null)
					{
						harmony.Patch(methods[j], beginPay, null, null, endPay, null);
					}
					num++;
				}
				catch (Exception ex)
				{
					Log("enchant pay patch: " + ex.Message);
				}
			}
		}
		Type manage = Quiet("EpicLoot.InventoryManagement");
		if (manage != null)
		{
			MethodInfo[] pay = manage.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
			for (int k = 0; k < pay.Length; k++)
			{
				if (pay[k].Name != "RemoveItem")
				{
					continue;
				}
				ParameterInfo[] parameters = pay[k].GetParameters();
				if (parameters.Length < 2 || parameters[0].ParameterType != typeof(string))
				{
					continue;
				}
				HarmonyMethod supplyPay = HM("SupplyEnchantItem");
				if (supplyPay != null)
				{
					harmony.Patch(pay[k], supplyPay);
				}
				Log("patch enchant RemoveItem");
			}
		}
		Log("patch enchant pay x" + num);
	}

	public static void BeginEnchantPay()
	{
		enchantPay++;
	}

	public static void EndEnchantPay()
	{
		if (enchantPay > 0)
		{
			enchantPay--;
		}
	}

	public static void SupplyEnchantItem(string __0, int __1)
	{
		try
		{
			if (enchantPay <= 0 || !master || !freeCraft || player == null)
			{
				return;
			}
			if (__0 == null || __0.Length == 0 || __1 <= 0)
			{
				return;
			}
			object db = Instance("ObjectDB");
			object prefab = (db == null) ? null : Call(db, "GetItemPrefab", __0);
			if (prefab == null)
			{
				return;
			}
			object drop = Call(prefab, "GetComponent", FindType("ItemDrop"));
			object inventory = Call(player, "GetInventory");
			string token = ResourceName(drop);
			int have = 0;
			if (token != null && token.Length > 0)
			{
				have = CountResource(inventory, token, drop);
			}
			int missing = __1 - have;
			if (missing > 0)
			{
				SupplyStack(prefab, missing);
			}
		}
		catch (Exception ex)
		{
			Log("enchant supply: " + ex.Message);
		}
	}

	public static bool FreeEnchantCost(ref bool __result)
	{
		if (!master || !freeCraft)
		{
			return true;
		}
		__result = true;
		return false;
	}

	public static int RarityCount()
	{
		Type type = Quiet("EpicLoot.ItemRarity");
		if (type == null || !type.IsEnum)
		{
			return 0;
		}
		return Enum.GetValues(type).Length;
	}

	public static string RarityLabel(int index)
	{
		object value = RarityValue(index);
		if (value == null)
		{
			return "";
		}
		string name = value.ToString();
		if (name == "Legendary")
		{
			return "Leg";
		}
		if (name == "Mythic")
		{
			return "Myth";
		}
		if (name == "Ancient")
		{
			return "Anc";
		}
		return name;
	}

	public static List<EnchantEntry> EnchantEntries()
	{
		List<EnchantEntry> rows = new List<EnchantEntry>();
		if (player == null || !EpicLootOn())
		{
			return rows;
		}
		object inventory = Call(player, "GetInventory");
		IList items = (inventory == null) ? null : (Call(inventory, "GetAllItems") as IList);
		if (items == null)
		{
			return rows;
		}
		Type extensions = Quiet("EpicLoot.ItemDataExtensions");
		Type loot = Quiet("EpicLoot.EpicLoot");
		for (int i = 0; i < items.Count; i++)
		{
			object item = items[i];
			if (item == null)
			{
				continue;
			}
			object magic = InvokeStatic(extensions, "GetMagicItem", item);
			bool plain = magic == null && AsBool(InvokeStatic(loot, "CanBeMagicItem", item));
			if (magic == null && !plain)
			{
				continue;
			}
			EnchantEntry head = new EnchantEntry();
			head.item = item;
			head.kind = (magic == null) ? 0 : 1;
			head.canDisenchant = magic != null && AsBool(InvokeStatic(extensions, "CanBeDisenchanted", item));
			head.canSwap = magic != null && AsBool(InvokeStatic(extensions, "CanBeAugmented", item));
			head.title = MagicTitle(item, magic);
			rows.Add(head);
		}
		return rows;
	}

	public static void EnchantAt(object item, int rarityIndex, bool best)
	{
		try
		{
			if (!ReadyEnchant())
			{
				return;
			}
			object rarity = RarityValue(rarityIndex);
			if (rarity == null || item == null)
			{
				return;
			}
			object magic = InvokeStatic(Quiet("EpicLoot.LootRoller"), "RollMagicItem", rarity, item, 0f, 1f);
			if (magic == null)
			{
				Note("enchant failed");
				return;
			}
			if (best)
			{
				MaxEffects(magic, rarity);
			}
			InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "SaveMagicItem", item, magic);
			TouchMagic(item, "Enchant");
			Note(best ? "enchanted at best values" : "enchanted");
		}
		catch (Exception ex)
		{
			Note("enchant: " + RootMessage(ex));
		}
	}

	public static void DisenchantAt(object item)
	{
		try
		{
			if (!ReadyEnchant() || item == null)
			{
				return;
			}
			Type extensions = Quiet("EpicLoot.ItemDataExtensions");
			object products = InvokeStatic(Quiet("EpicLoot.Crafting.EnchantCostsHelper"), "GetSacrificeProducts", item);
			object magic = InvokeStatic(extensions, "GetMagicItem", item);
			IList sockets = InvokeStatic(Quiet("EpicLoot.CraftingV2.EnchantingUIController"), "ReclaimSockets", magic) as IList;
			if (!CanGive(products as IList) || !CanTakeAll(sockets))
			{
				return;
			}
			if (!GiveSocketItems(sockets) || !GiveConfigs(products as IList))
			{
				Note("inventory full");
				return;
			}
			if (!StripMagic(item))
			{
				Note("could not remove the enchant");
				return;
			}
			TouchMagic(item, "Disenchant");
			Note("disenchanted");
		}
		catch (Exception ex)
		{
			Note("disenchant: " + RootMessage(ex));
		}
	}

	private static void ApplySwap(object item, object magic, int effectIndex, object effect)
	{
		if (effect == null)
		{
			Note("no new effect");
			return;
		}
		Call(magic, "ReplaceEffect", effectIndex, effect);
		MethodInfo mark = magic.GetType().GetMethod("SetEffectAsAugmented", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (mark != null)
		{
			mark.Invoke(magic, new object[] { effectIndex });
		}
		RefreshRareName(item, magic);
		InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "SaveMagicItem", item, magic);
		TouchMagic(item, "Augment");
		Note("effect swapped");
	}

	private static bool ReadyEnchant()
	{
		if (!EpicLootOn())
		{
			Note("EpicLoot is not loaded");
			return false;
		}
		if (!master)
		{
			Note("enable the mod first");
			return false;
		}
		if (player == null)
		{
			Note("not in a world");
			return false;
		}
		return true;
	}

	private static object RarityValue(int index)
	{
		Type type = Quiet("EpicLoot.ItemRarity");
		if (type == null || !type.IsEnum)
		{
			return null;
		}
		Array values = Enum.GetValues(type);
		if (index < 0 || index >= values.Length)
		{
			return null;
		}
		return values.GetValue(index);
	}

	private static string MagicTitle(object item, object magic)
	{
		string title = ItemLabel(item);
		if (magic == null)
		{
			return title;
		}
		object rarity = FieldGet(magic, "Rarity");
		string name = (rarity == null) ? "" : rarity.ToString();
		object shown = InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "GetDisplayName", item);
		int split = title.IndexOf("   ");
		if (shown is string && ((string)shown).Length > 0 && split >= 0)
		{
			title = NiceName((string)shown, (string)shown) + title.Substring(split);
		}
		if (name.Length == 0)
		{
			return title;
		}
		return name + "  " + title;
	}

	private static string EffectLine(object magic, object effect)
	{
		if (effect == null)
		{
			return "effect";
		}
		object rarity = FieldGet(magic, "Rarity");
		MethodInfo[] methods = magic.GetType().GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < methods.Length; i++)
		{
			if (methods[i].Name != "GetEffectText")
			{
				continue;
			}
			ParameterInfo[] parameters = methods[i].GetParameters();
			if (parameters.Length != 4 || !parameters[0].ParameterType.IsInstanceOfType(effect))
			{
				continue;
			}
			object text = null;
			try
			{
				text = methods[i].Invoke(null, new object[] { effect, rarity, false, "" });
			}
			catch (Exception)
			{
				continue;
			}
			if (text is string && ((string)text).Length > 0)
			{
				return (string)text;
			}
		}
		string kind = "";
		PropertyInfo property = effect.GetType().GetProperty("EffectType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property != null && property.GetValue(effect, null) != null)
		{
			kind = property.GetValue(effect, null).ToString();
		}
		float value = 0f;
		FieldInfo field = effect.GetType().GetField("EffectValue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null && field.FieldType == typeof(float))
		{
			value = (float)field.GetValue(effect);
		}
		return kind + " " + value.ToString("0.##");
	}

	private static IList DisenchantCost(object item)
	{
		Type helper = Quiet("EpicLoot.Crafting.EnchantCostsHelper");
		object config = StaticField(helper, "Config");
		object table = FieldGet(config, "DisenchantCosts");
		object rarity = InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "GetRarity", item);
		if (table == null || rarity == null)
		{
			return null;
		}
		return Call(table, "GetForRarity", rarity) as IList;
	}

	private static IList AugmentCost(object item, object magic, int effectIndex)
	{
		Type helper = Quiet("EpicLoot.Crafting.EnchantCostsHelper");
		if (EffectMarked(magic, effectIndex))
		{
			object one = InvokeStatic(helper, "GetReAugmentCost", item, effectIndex);
			if (one == null)
			{
				return null;
			}
			ArrayList list = new ArrayList();
			list.Add(one);
			return list;
		}
		object rarity = FieldGet(magic, "Rarity");
		return InvokeStatic(helper, "GetAugmentCost", item, rarity, effectIndex) as IList;
	}

	private static bool EffectMarked(object magic, int index)
	{
		MethodInfo method = magic.GetType().GetMethod("IsEffectAugmented", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (method != null)
		{
			object marked = method.Invoke(magic, new object[] { index });
			return marked is bool && (bool)marked;
		}
		IList list = FieldGet(magic, "AugmentedEffectIndices") as IList;
		if (list == null)
		{
			return false;
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] is int && (int)list[i] == index)
			{
				return true;
			}
		}
		return false;
	}

	private static bool Pay(IList configs, bool free)
	{
		if (configs == null)
		{
			if (free)
			{
				return true;
			}
			Note("cost unavailable");
			return false;
		}
		object inventory = Call(player, "GetInventory");
		if (inventory == null)
		{
			Note("no inventory");
			return false;
		}
		for (int i = 0; i < configs.Count; i++)
		{
			string name;
			int amount;
			if (!ConfigAmount(configs[i], out name, out amount) || amount <= 0)
			{
				continue;
			}
			if (!free && Owned(inventory, name) < amount)
			{
				Note("missing " + name);
				return false;
			}
		}
		for (int j = 0; j < configs.Count; j++)
		{
			string name;
			int amount;
			if (!ConfigAmount(configs[j], out name, out amount) || amount <= 0)
			{
				continue;
			}
			int left = amount;
			string token = SharedToken(name);
			RemoveNamed(inventory, token, ref left);
			if (token != name)
			{
				RemoveNamed(inventory, name, ref left);
			}
		}
		return true;
	}

	private static int Owned(object inventory, string prefabName)
	{
		string token = SharedToken(prefabName);
		int owned = CountNamed(inventory, token);
		if (token != prefabName)
		{
			owned += CountNamed(inventory, prefabName);
		}
		return owned;
	}

	private static int CountNamed(object inventory, string name)
	{
		if (inventory == null || name == null || name.Length == 0)
		{
			return 0;
		}
		int have = 0;
		for (int quality = 1; quality <= 10; quality++)
		{
			object counted = Call(inventory, "CountItems", name, quality, true);
			if (counted is int)
			{
				have += (int)counted;
			}
		}
		return have;
	}

	private static void RemoveNamed(object inventory, string name, ref int left)
	{
		if (left <= 0 || name == null || name.Length == 0)
		{
			return;
		}
		for (int quality = 1; quality <= 10 && left > 0; quality++)
		{
			object counted = Call(inventory, "CountItems", name, quality, true);
			int have = (counted is int) ? (int)counted : 0;
			if (have <= 0)
			{
				continue;
			}
			int take = (have < left) ? have : left;
			Call(inventory, "RemoveItem", name, take, quality, true);
			left -= take;
		}
	}

	private static bool CanGive(IList configs)
	{
		if (configs == null)
		{
			return true;
		}
		object inventory = Call(player, "GetInventory");
		for (int i = 0; i < configs.Count; i++)
		{
			string name;
			int amount;
			if (!ConfigAmount(configs[i], out name, out amount) || amount <= 0)
			{
				continue;
			}
			GameObject prefab = PrefabOf(name);
			if (prefab == null)
			{
				Note("missing item " + name);
				return false;
			}
			object can = Call(inventory, "CanAddItem", prefab, amount);
			if (can is bool && !(bool)can)
			{
				Note("inventory full");
				return false;
			}
		}
		return true;
	}

	private static bool CanTakeAll(IList elements)
	{
		if (elements == null)
		{
			return true;
		}
		for (int i = 0; i < elements.Count; i++)
		{
			object item = (elements[i] == null) ? null : FieldGet(elements[i], "Item");
			if (item == null)
			{
				continue;
			}
			object can = Call(Call(player, "GetInventory"), "CanAddItem", item);
			if (can is bool && !(bool)can)
			{
				Note("inventory full");
				return false;
			}
		}
		return true;
	}

	private static bool GiveSocketItems(IList elements)
	{
		if (elements == null)
		{
			return true;
		}
		for (int i = 0; i < elements.Count; i++)
		{
			object item = (elements[i] == null) ? null : FieldGet(elements[i], "Item");
			if (item == null)
			{
				continue;
			}
			if (!GiveOne(item))
			{
				return false;
			}
		}
		return true;
	}

	private static bool GiveOne(object item)
	{
		if (item == null)
		{
			return false;
		}
		object inventory = Call(player, "GetInventory");
		if (inventory == null)
		{
			return false;
		}
		MethodInfo[] methods = inventory.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		for (int m = 0; m < methods.Length; m++)
		{
			if (methods[m].Name != "AddItem")
			{
				continue;
			}
			ParameterInfo[] parameters = methods[m].GetParameters();
			if (parameters.Length != 1 || !parameters[0].ParameterType.IsInstanceOfType(item))
			{
				continue;
			}
			object result = methods[m].Invoke(inventory, new object[] { item });
			return !(result is bool) || (bool)result;
		}
		return false;
	}

	private static bool GiveConfigs(IList configs)
	{
		if (configs == null)
		{
			return true;
		}
		for (int i = 0; i < configs.Count; i++)
		{
			string name;
			int amount;
			if (!ConfigAmount(configs[i], out name, out amount) || amount <= 0)
			{
				continue;
			}
			GameObject prefab = PrefabOf(name);
			if (prefab == null || !GivePrefab(prefab, amount))
			{
				return false;
			}
		}
		return true;
	}

	private static bool ConfigAmount(object config, out string name, out int amount)
	{
		name = null;
		amount = 0;
		if (config == null)
		{
			return false;
		}
		name = FieldGet(config, "Item") as string;
		if (name == null || name.Length == 0)
		{
			name = FieldGet(config, "prefab") as string;
		}
		object value = FieldGet(config, "Amount");
		if (!(value is int))
		{
			value = FieldGet(config, "amount");
		}
		if (value is int)
		{
			amount = (int)value;
		}
		return name != null && name.Length > 0;
	}

	private static string SharedToken(string prefabName)
	{
		if (prefabName == null || prefabName.Length == 0)
		{
			return "";
		}
		GameObject prefab = PrefabOf(prefabName);
		if (prefab == null)
		{
			return prefabName;
		}
		Type dropType = FindType("ItemDrop");
		if (dropType == null)
		{
			return prefabName;
		}
		Component drop = prefab.GetComponent(dropType);
		object data = FieldGet(drop, "m_itemData");
		object shared = FieldGet(data, "m_shared");
		string token = FieldGet(shared, "m_name") as string;
		if (token == null || token.Length == 0)
		{
			return prefabName;
		}
		return token;
	}

	private static GameObject PrefabOf(string name)
	{
		object prefab = Call(Instance("ObjectDB"), "GetItemPrefab", name);
		return prefab as GameObject;
	}

	private static bool StripMagic(object item)
	{
		Type extensions = Quiet("EpicLoot.Data.ItemExtensions");
		Type component = Quiet("EpicLoot.MagicItemComponent");
		object info = InvokeStatic(extensions, "Data", item);
		if (info == null || component == null)
		{
			return false;
		}
		MethodInfo[] methods = info.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < methods.Length; i++)
		{
			if (methods[i].Name != "Remove" || !methods[i].IsGenericMethodDefinition)
			{
				continue;
			}
			ParameterInfo[] parameters = methods[i].GetParameters();
			if (parameters.Length != 1 || parameters[0].ParameterType != typeof(string))
			{
				continue;
			}
			object removed = methods[i].MakeGenericMethod(component).Invoke(info, new object[] { "" });
			return removed is bool && (bool)removed;
		}
		return false;
	}

	private static void TouchMagic(object item, string reason)
	{
		InvokeStatic(Quiet("EpicLoot.API"), "RaiseMagicItemChanged", item, reason);
		InvokeStatic(Quiet("EpicLoot.EquipmentEffectCache"), "Reset", player);
	}

	public static string RarityName(int index)
	{
		object value = RarityValue(index);
		if (value == null)
		{
			return "";
		}
		return value.ToString();
	}

	public static string EnchantTitle(object item)
	{
		return MagicTitle(item, MagicOf(item));
	}

	public static bool IsEnchanted(object item)
	{
		return MagicOf(item) != null;
	}

	public static string EnchantBlurb(object item)
	{
		object magic = MagicOf(item);
		if (magic == null)
		{
			return "Not enchanted yet. Enchant rolls a rarity onto it.";
		}
		try
		{
			object tip = Call(magic, "GetTooltip");
			if (tip is string && ((string)tip).Length > 0)
			{
				return (string)tip;
			}
		}
		catch (Exception)
		{
		}
		IList effects = FieldGet(magic, "Effects") as IList;
		if (effects == null || effects.Count == 0)
		{
			return "Enchanted, with no effects.";
		}
		string text = "";
		for (int i = 0; i < effects.Count; i++)
		{
			if (text.Length > 0)
			{
				text += "\n";
			}
			text += EffectLine(magic, effects[i]);
		}
		return text;
	}

	public static string EnchantPrice(object item, int rarityIndex)
	{
		object rarity = RarityValue(rarityIndex);
		if (item == null || rarity == null)
		{
			return "";
		}
		object cost = InvokeStatic(Quiet("EpicLoot.Crafting.EnchantCostsHelper"), "GetEnchantCost", item, rarity);
		return JoinCosts(cost as IList);
	}

	public class EffectRow
	{
		public int index;

		public string title;

		public bool augment;

		public bool extract;

		public bool temper;
	}

	public class BagRow
	{
		public object item;

		public string title;
	}

	public static List<EffectRow> EffectRows(object item)
	{
		List<EffectRow> rows = new List<EffectRow>();
		object magic = MagicOf(item);
		if (magic == null)
		{
			return rows;
		}
		IList effects = FieldGet(magic, "Effects") as IList;
		if (effects == null)
		{
			return rows;
		}
		bool augment = AsBool(InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "CanBeAugmented", item));
		Type temper = Quiet("EpicLoot.TemperData");
		Type runes = Quiet("EpicLoot.CraftingV2.EnchantingUIController");
		for (int i = 0; i < effects.Count; i++)
		{
			EffectRow row = new EffectRow();
			row.index = i;
			row.title = EffectLine(magic, effects[i]);
			row.augment = augment;
			row.extract = AsBool(InvokeStatic(runes, "CanRunifyEffect", magic, i));
			row.temper = AsBool(InvokeStatic(temper, "IsTemperable", magic, effects[i]));
			rows.Add(row);
		}
		return rows;
	}

	public static List<BagRow> RuneBag()
	{
		List<BagRow> rows = new List<BagRow>();
		if (player == null)
		{
			return rows;
		}
		object inventory = Call(player, "GetInventory");
		IList items = (inventory == null) ? null : (Call(inventory, "GetAllItems") as IList);
		if (items == null)
		{
			return rows;
		}
		for (int i = 0; i < items.Count; i++)
		{
			if (!IsRune(items[i]))
			{
				continue;
			}
			BagRow row = new BagRow();
			row.item = items[i];
			row.title = EnchantTitle(items[i]);
			rows.Add(row);
		}
		return rows;
	}

	public static string ExtractModeText()
	{
		object mode = InvokeStatic(Quiet("EpicLoot.CraftingV2.EnchantingUIController"), "GetRuneExtractMode");
		string name = (mode == null) ? "" : mode.ToString();
		if (name == "KeepItem")
		{
			return "Extract keeps the effect on the item.";
		}
		if (name == "ReduceEnchantsAndRarity")
		{
			return "Extract pulls the effect off and drops the rarity.";
		}
		if (name == "DestroyItem")
		{
			return "Extract destroys the item and returns its sockets.";
		}
		return "Extract pulls that one effect off the item.";
	}

	public static List<string> DisenchantLines(object item)
	{
		List<string> lines = new List<string>();
		if (item == null || MagicOf(item) == null)
		{
			lines.Add("That item is not enchanted.");
			return lines;
		}
		object products = InvokeStatic(Quiet("EpicLoot.Crafting.EnchantCostsHelper"), "GetSacrificeProducts", item);
		AddCostLines(lines, "Returns", products as IList);
		IList sockets = InvokeStatic(Quiet("EpicLoot.CraftingV2.EnchantingUIController"), "ReclaimSockets", MagicOf(item)) as IList;
		if (sockets != null)
		{
			for (int i = 0; i < sockets.Count; i++)
			{
				object socketItem = (sockets[i] == null) ? null : FieldGet(sockets[i], "Item");
				if (socketItem != null)
				{
					lines.Add("Returns socket  " + ItemLabel(socketItem));
				}
			}
		}
		if (lines.Count == 0)
		{
			lines.Add("Nothing to return. The enchant still comes off.");
		}
		return lines;
	}

	public static List<string> AugmentPriceLines(object item, int index)
	{
		List<string> lines = new List<string>();
		AddCostLines(lines, "Costs", AugmentCost(item, MagicOf(item), index));
		return lines;
	}

	public static List<string> UpgradeLines(object item)
	{
		List<string> lines = new List<string>();
		object magic = MagicOf(item);
		if (magic == null)
		{
			lines.Add("That item is not enchanted.");
			return lines;
		}
		object rarity = FieldGet(magic, "Rarity");
		Type man = Quiet("EpicLoot.TemperMan");
		if (rarity != null && man != null && !AsBool(InvokeStatic(man, "IsTemperableRarity", rarity)))
		{
			lines.Add(rarity.ToString() + " items cannot be upgraded.");
			return lines;
		}
		IList reqs = (man == null) ? null : (InvokeStatic(man, "GetResolvedRequirements", rarity) as IList);
		AddCostLines(lines, "Costs", reqs);
		lines.Add("A failed upgrade lowers an effect.");
		return lines;
	}

	public static List<string> RunePriceLines(object item, bool etch)
	{
		List<string> lines = new List<string>();
		AddCostLines(lines, "Costs", RuneCost(item, etch));
		return lines;
	}

	public static object SameSlot(object item)
	{
		if (item == null || player == null)
		{
			return item;
		}
		object inventory = Call(player, "GetInventory");
		IList items = (inventory == null) ? null : (Call(inventory, "GetAllItems") as IList);
		if (items == null)
		{
			return item;
		}
		for (int i = 0; i < items.Count; i++)
		{
			if (object.ReferenceEquals(items[i], item))
			{
				return items[i];
			}
		}
		int x;
		int y;
		if (!SlotOf(item, out x, out y))
		{
			return item;
		}
		for (int j = 0; j < items.Count; j++)
		{
			int ix;
			int iy;
			if (SlotOf(items[j], out ix, out iy) && ix == x && iy == y)
			{
				return items[j];
			}
		}
		return item;
	}

	public static List<object> AugmentDefs(object item, int index)
	{
		List<object> defs = new List<object>();
		try
		{
			return AugmentDefsInner(item, index);
		}
		catch (Exception ex)
		{
			Note("augment: " + RootMessage(ex));
			return defs;
		}
	}

	private static List<object> AugmentDefsInner(object item, int index)
	{
		List<object> defs = new List<object>();
		object magic = MagicOf(item);
		if (magic == null)
		{
			return defs;
		}
		Type recipeType = Quiet("EpicLoot.Crafting.AugmentHelper+AugmentRecipe");
		if (recipeType == null)
		{
			return defs;
		}
		object recipe = Activator.CreateInstance(recipeType);
		FieldInfo indexField = Field(recipeType, "EffectIndex");
		FieldInfo fromField = Field(recipeType, "FromItem");
		if (indexField != null)
		{
			indexField.SetValue(recipe, index);
		}
		if (fromField != null)
		{
			fromField.SetValue(recipe, item);
		}
		object rarity = FieldGet(magic, "Rarity");
		IList list = InvokeStatic(Quiet("EpicLoot.Crafting.AugmentHelper"), "GetAvailableAugments", recipe, item, magic, rarity) as IList;
		if (list == null)
		{
			return defs;
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
			{
				defs.Add(list[i]);
			}
		}
		return defs;
	}

	public static string DefLabel(object def)
	{
		if (def == null)
		{
			return "effect";
		}
		object name = Call(def, "GetName");
		if (name is string && ((string)name).Length > 0)
		{
			return (string)name;
		}
		object kind = Prop(def, "Type");
		if (kind != null)
		{
			return kind.ToString();
		}
		return "effect";
	}

	public static string DefSpan(object def, object item)
	{
		float min;
		float max;
		if (!ValueRange(def, item, out min, out max))
		{
			return "";
		}
		if (min == max)
		{
			return min.ToString("0.##");
		}
		return min.ToString("0.##") + "-" + max.ToString("0.##");
	}

	public static List<object> SlottableDefs(object item)
	{
		List<object> defs = new List<object>();
		List<object> all = new List<object>();
		try
		{
			object table = StaticField(Quiet("EpicLoot.MagicItemEffectDefinitions"), "AllDefinitions");
			IDictionary map = table as IDictionary;
			if (map == null)
			{
				return defs;
			}
			foreach (DictionaryEntry entry in map)
			{
				object def = entry.Value;
				if (def == null)
				{
					continue;
				}
				all.Add(def);
				if (FitsSlot(def, item))
				{
					defs.Add(def);
				}
			}
			if (defs.Count == 0)
			{
				defs = all;
			}
			defs.Sort(delegate(object a, object b)
			{
				return string.Compare(DefLabel(a), DefLabel(b), StringComparison.OrdinalIgnoreCase);
			});
		}
		catch (Exception ex)
		{
			Note("effects: " + RootMessage(ex));
		}
		return defs;
	}

	public static void ApplyEffect(object item, int index, object def, bool best)
	{
		try
		{
			if (!ReadyEnchant() || item == null || def == null)
			{
				return;
			}
			object magic = MagicOf(item);
			if (magic == null)
			{
				Note("that item has no enchant");
				return;
			}
			object rarity = FieldGet(magic, "Rarity");
			object effect = MakeEffect(def, rarity, LegendaryId(magic), best);
			if (effect == null)
			{
				Note("no new effect");
				return;
			}
			if (index >= 0)
			{
				Call(magic, "ReplaceEffect", index, effect);
			}
			else
			{
				IList effects = FieldGet(magic, "Effects") as IList;
				if (effects == null)
				{
					Note("that item has no enchant");
					return;
				}
				effects.Add(effect);
			}
			RefreshRareName(item, magic);
			InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "SaveMagicItem", item, magic);
			TouchMagic(item, "Augment");
			Note(best ? "best effect set" : "effect rolled");
		}
		catch (Exception ex)
		{
			Note("augment: " + RootMessage(ex));
		}
	}

	public static void RemoveEffect(object item, int index)
	{
		try
		{
			if (!ReadyEnchant() || item == null)
			{
				return;
			}
			object magic = MagicOf(item);
			IList effects = (magic == null) ? null : (FieldGet(magic, "Effects") as IList);
			if (effects == null || index < 0 || index >= effects.Count)
			{
				Note("that effect is gone");
				return;
			}
			Call(magic, "RemoveEffectAt", index);
			RefreshRareName(item, magic);
			InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "SaveMagicItem", item, magic);
			TouchMagic(item, "Augment");
			Note("effect removed");
		}
		catch (Exception ex)
		{
			Note("remove: " + RootMessage(ex));
		}
	}

	public static void RerollEffect(object item, int index, bool best)
	{
		try
		{
			object magic = MagicOf(item);
			IList effects = (magic == null) ? null : (FieldGet(magic, "Effects") as IList);
			if (effects == null || index < 0 || index >= effects.Count || effects[index] == null)
			{
				Note("that effect is gone");
				return;
			}
			object kind = Prop(effects[index], "EffectType");
			string type = (kind == null) ? "" : kind.ToString();
			object def = InvokeStatic(Quiet("EpicLoot.MagicItemEffectDefinitions"), "Get", type);
			if (def == null)
			{
				Note("that effect has no definition");
				return;
			}
			ApplyEffect(item, index, def, best);
		}
		catch (Exception ex)
		{
			Note("upgrade: " + RootMessage(ex));
		}
	}

	private static void MaxEffects(object magic, object rarity)
	{
		IList effects = FieldGet(magic, "Effects") as IList;
		if (effects == null)
		{
			return;
		}
		string legendary = LegendaryId(magic);
		Type defs = Quiet("EpicLoot.MagicItemEffectDefinitions");
		for (int i = 0; i < effects.Count; i++)
		{
			object effect = effects[i];
			if (effect == null)
			{
				continue;
			}
			object kind = Prop(effect, "EffectType");
			string type = (kind == null) ? "" : kind.ToString();
			object def = InvokeStatic(defs, "Get", type);
			float value;
			if (def == null || !BestValue(def, rarity, legendary, out value))
			{
				continue;
			}
			FieldInfo field = Field(effect.GetType(), "EffectValue");
			if (field != null && field.FieldType == typeof(float))
			{
				field.SetValue(effect, value);
			}
		}
	}

	private static object MakeEffect(object def, object rarity, string legendary, bool best)
	{
		if (!best)
		{
			return InvokeStatic(Quiet("EpicLoot.LootRoller"), "RollEffect", def, rarity, null, 1f);
		}
		object kind = Prop(def, "Type");
		string type = (kind == null) ? "" : kind.ToString();
		float value;
		if (type.Length == 0 || !BestValue(def, rarity, legendary, out value))
		{
			return InvokeStatic(Quiet("EpicLoot.LootRoller"), "RollEffect", def, rarity, null, 1f);
		}
		Type effectType = Quiet("EpicLoot.MagicItemEffect");
		if (effectType == null)
		{
			return null;
		}
		return Activator.CreateInstance(effectType, new object[] { type, value });
	}

	private static bool ValueRange(object def, object item, out float min, out float max)
	{
		min = 0f;
		max = 0f;
		object magic = MagicOf(item);
		object rarity = (magic == null) ? null : FieldGet(magic, "Rarity");
		object values = RollRange(def, rarity, LegendaryId(magic));
		if (values == null)
		{
			return false;
		}
		object low = FieldGet(values, "MinValue");
		object high = FieldGet(values, "MaxValue");
		if (!(low is float) || !(high is float))
		{
			return false;
		}
		min = (float)low;
		max = (float)high;
		return true;
	}

	private static bool BestValue(object def, object rarity, string legendary, out float value)
	{
		value = 0f;
		object values = RollRange(def, rarity, legendary);
		if (values == null)
		{
			return false;
		}
		object low = FieldGet(values, "MinValue");
		object high = FieldGet(values, "MaxValue");
		object step = FieldGet(values, "Increment");
		if (!(low is float) || !(high is float))
		{
			return false;
		}
		float increment = (step is float) ? (float)step : 0f;
		value = (increment == 0f) ? (float)low : (float)high;
		return true;
	}

	private static object RollRange(object def, object rarity, string legendary)
	{
		if (def == null || rarity == null)
		{
			return null;
		}
		if (legendary == null)
		{
			legendary = "";
		}
		object values = InvokeStatic(Quiet("EpicLoot.MagicItemEffectDefinitions"), "GetRollRange", def, rarity, legendary, null);
		if (values == null)
		{
			values = Call(def, "GetValuesForRarity", rarity);
		}
		return values;
	}

	private static string LegendaryId(object magic)
	{
		if (magic == null)
		{
			return "";
		}
		object id = FieldGet(magic, "LegendaryID");
		return (id is string) ? (string)id : "";
	}

	private static bool FitsSlot(object def, object item)
	{
		if (item == null)
		{
			return false;
		}
		object req = FieldGet(def, "Requirements");
		if (req == null)
		{
			return true;
		}
		object allowed = Call(req, "AllowByItemType", item);
		if (allowed is bool && !(bool)allowed)
		{
			return false;
		}
		object excluded = Call(req, "ExcludeByItemType", item);
		if (excluded is bool && (bool)excluded)
		{
			return false;
		}
		if (!SkillOk(req, item) || !NameOk(req, item))
		{
			return false;
		}
		return true;
	}

	private static bool SkillOk(object req, object item)
	{
		object shared = FieldGet(item, "m_shared");
		object skill = FieldGet(shared, "m_skillType");
		IList allow = FieldGet(req, "AllowedSkillTypes") as IList;
		if (allow != null && allow.Count > 0 && !ListHas(allow, skill))
		{
			return false;
		}
		IList deny = FieldGet(req, "ExcludedSkillTypes") as IList;
		if (deny != null && deny.Count > 0 && ListHas(deny, skill))
		{
			return false;
		}
		return true;
	}

	private static bool NameOk(object req, object item)
	{
		object shared = FieldGet(item, "m_shared");
		string sharedName = FieldGet(shared, "m_name") as string;
		object prefab = FieldGet(item, "m_dropPrefab");
		string prefabName = (prefab == null) ? null : (Prop(prefab, "name") as string);
		IList allow = FieldGet(req, "AllowedItemNames") as IList;
		if (allow != null && allow.Count > 0 && !NameListed(allow, sharedName, prefabName))
		{
			return false;
		}
		IList deny = FieldGet(req, "ExcludedItemNames") as IList;
		if (deny != null && deny.Count > 0 && NameListed(deny, sharedName, prefabName))
		{
			return false;
		}
		return true;
	}

	private static bool NameListed(IList list, string a, string b)
	{
		for (int i = 0; i < list.Count; i++)
		{
			string entry = list[i] as string;
			if (entry == null)
			{
				continue;
			}
			if (a != null && entry == a)
			{
				return true;
			}
			if (b != null && entry == b)
			{
				return true;
			}
		}
		return false;
	}

	private static bool ListHas(IList list, object value)
	{
		if (value == null)
		{
			return false;
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (value.Equals(list[i]))
			{
				return true;
			}
		}
		return false;
	}

	public static void TemperAt(object item, int index)
	{
		try
		{
			if (!ReadyEnchant() || item == null)
			{
				return;
			}
			object magic = MagicOf(item);
			IList effects = (magic == null) ? null : (FieldGet(magic, "Effects") as IList);
			if (effects == null || index < 0 || index >= effects.Count)
			{
				Note("that effect is gone");
				return;
			}
			if (!AsBool(InvokeStatic(Quiet("EpicLoot.TemperData"), "IsTemperable", magic, effects[index])))
			{
				Note("that effect cannot be upgraded");
				return;
			}
			object rarity = FieldGet(magic, "Rarity");
			IList reqs = InvokeStatic(Quiet("EpicLoot.TemperMan"), "GetResolvedRequirements", rarity) as IList;
			if (!Pay(reqs, master && freeCraft))
			{
				return;
			}
			object kind = Prop(effects[index], "EffectType");
			string effectType = (kind == null) ? "" : kind.ToString();
			object data = Activator.CreateInstance(Quiet("EpicLoot.TemperData"), new object[] { item, effectType });
			Call(data, "RollOutcome");
			object flag = Prop(data, "success");
			if (flag is bool && (bool)flag)
			{
				Call(data, "OnSuccess");
				Note("upgrade landed");
			}
			else
			{
				Call(data, "OnFail");
				Note("upgrade failed");
			}
			object updated = Call(data, "GetUpdatedMagicItem");
			if (updated != null)
			{
				InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "SaveMagicItem", item, updated);
			}
			TouchMagic(item, "Augment");
		}
		catch (Exception ex)
		{
			Note("upgrade: " + RootMessage(ex));
		}
	}

	public static void ExtractAt(object item, int index)
	{
		try
		{
			if (!ReadyEnchant() || item == null)
			{
				return;
			}
			object magic = MagicOf(item);
			Type controller = Quiet("EpicLoot.CraftingV2.EnchantingUIController");
			if (magic == null || !AsBool(InvokeStatic(controller, "CanRunifyEffect", magic, index)))
			{
				Note("that effect cannot become a rune");
				return;
			}
			object rune = InvokeStatic(controller, "BuildEnchantedRune", item, index, 0f);
			if (rune == null)
			{
				Note("the rune could not be built");
				return;
			}
			object inventory = Call(player, "GetInventory");
			object can = Call(inventory, "CanAddItem", rune);
			if (can is bool && !(bool)can)
			{
				Note("inventory full");
				return;
			}
			object mode = InvokeStatic(controller, "GetRuneExtractMode");
			string modeName = (mode == null) ? "ReduceEnchants" : mode.ToString();
			IList sockets = null;
			if (modeName == "DestroyItem")
			{
				sockets = InvokeStatic(controller, "ReclaimSockets", magic) as IList;
				if (!CanTakeAll(sockets))
				{
					return;
				}
			}
			if (modeName == "DestroyItem")
			{
				if (!GiveSocketItems(sockets))
				{
					Note("inventory full");
					return;
				}
				Call(inventory, "RemoveItem", item, 1);
			}
			else if (modeName == "ReduceEnchantsAndRarity")
			{
				InvokeStatic(controller, "ReduceItemAfterRuneExtract", item, index, true);
			}
			else if (modeName != "KeepItem")
			{
				InvokeStatic(controller, "ReduceItemAfterRuneExtract", item, index, false);
			}
			if (!GiveOne(rune))
			{
				Note("inventory full");
				return;
			}
			TouchMagic(item, "Augment");
			Note("rune pulled");
		}
		catch (Exception ex)
		{
			Note("rune: " + RootMessage(ex));
		}
	}

	public static void EtchAt(object item, object rune, int index)
	{
		try
		{
			if (!ReadyEnchant() || item == null || rune == null)
			{
				return;
			}
			if (MagicOf(item) == null)
			{
				Note("enchant the item before etching");
				return;
			}
			Type controller = Quiet("EpicLoot.CraftingV2.EnchantingUIController");
			object result = InvokeStatic(controller, "BuildRuneEtchResult", item, rune, index);
			if (result == null)
			{
				Note("that rune does not fit");
				return;
			}
			Call(Call(player, "GetInventory"), "RemoveItem", rune, 1);
			InvokeStatic(controller, "ApplyRuneEtch", item, result);
			TouchMagic(item, "Augment");
			Note("rune etched");
		}
		catch (Exception ex)
		{
			Note("etch: " + RootMessage(ex));
		}
	}

	private static void RefreshRareName(object item, object magic)
	{
		object rarity = FieldGet(magic, "Rarity");
		if (rarity == null || rarity.ToString() != "Rare")
		{
			return;
		}
		object name = InvokeStatic(Quiet("EpicLoot.MagicItemNames"), "GetNameForItem", item, magic);
		if (!(name is string) || ((string)name).Length == 0)
		{
			return;
		}
		FieldInfo field = Field(magic.GetType(), "DisplayName");
		if (field != null)
		{
			field.SetValue(magic, name);
		}
	}

	private static bool SlotOf(object item, out int x, out int y)
	{
		x = 0;
		y = 0;
		object pos = FieldGet(item, "m_gridPos");
		if (pos == null)
		{
			return false;
		}
		object px = FieldGet(pos, "x");
		object py = FieldGet(pos, "y");
		if (!(px is int) || !(py is int))
		{
			return false;
		}
		x = (int)px;
		y = (int)py;
		return true;
	}

	private static object MagicOf(object item)
	{
		if (item == null)
		{
			return null;
		}
		return InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "GetMagicItem", item);
	}

	private static bool IsRune(object item)
	{
		object prefab = FieldGet(item, "m_dropPrefab");
		GameObject go = prefab as GameObject;
		if (go != null && go.name != null && go.name.StartsWith("EtchedRunestone", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		string name = FieldGet(FieldGet(item, "m_shared"), "m_name") as string;
		return name != null && name.IndexOf("runestone", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static IList RuneCost(object item, bool etch)
	{
		object rarity = InvokeStatic(Quiet("EpicLoot.ItemDataExtensions"), "GetRarity", item);
		Type actions = Quiet("EpicLoot.CraftingV2.RuneActions");
		if (rarity == null || actions == null)
		{
			return null;
		}
		object operation = Enum.Parse(actions, etch ? "Etch" : "Extract");
		return InvokeStatic(Quiet("EpicLoot.Crafting.EnchantCostsHelper"), "GetRuneCost", item, rarity, operation) as IList;
	}

	private static void AddCostLines(List<string> lines, string prefix, IList configs)
	{
		if (configs == null || configs.Count == 0)
		{
			lines.Add(prefix + "  none");
			return;
		}
		bool any = false;
		for (int i = 0; i < configs.Count; i++)
		{
			string name;
			int amount;
			if (!ConfigAmount(configs[i], out name, out amount) || amount <= 0)
			{
				continue;
			}
			any = true;
			lines.Add(prefix + "  " + NiceName(name, name) + " x" + amount);
		}
		if (!any)
		{
			lines.Add(prefix + "  none");
		}
	}

	private static string JoinCosts(IList configs)
	{
		if (configs == null || configs.Count == 0)
		{
			return "no cost";
		}
		string text = "";
		for (int i = 0; i < configs.Count; i++)
		{
			string name;
			int amount;
			if (!ConfigAmount(configs[i], out name, out amount) || amount <= 0)
			{
				continue;
			}
			if (text.Length > 0)
			{
				text += ", ";
			}
			text += NiceName(name, name) + " x" + amount;
		}
		if (text.Length == 0)
		{
			return "no cost";
		}
		return text;
	}

	private static object Prop(object target, string name)
	{
		if (target == null)
		{
			return null;
		}
		PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property == null)
		{
			return null;
		}
		return property.GetValue(target, null);
	}

	private static bool AsBool(object value)
	{
		return value is bool && (bool)value;
	}

	private static string RootMessage(Exception ex)
	{
		if (ex is TargetInvocationException && ex.InnerException != null)
		{
			return ex.InnerException.Message;
		}
		return ex.Message;
	}

	private static object InvokeStatic(Type type, string name, params object[] args)
	{
		if (type == null)
		{
			return null;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < methods.Length; i++)
		{
			if (methods[i].Name != name)
			{
				continue;
			}
			ParameterInfo[] parameters = methods[i].GetParameters();
			if (parameters.Length != args.Length)
			{
				continue;
			}
			bool match = true;
			for (int j = 0; j < parameters.Length; j++)
			{
				if (args[j] == null)
				{
					continue;
				}
				if (!parameters[j].ParameterType.IsInstanceOfType(args[j]) && parameters[j].ParameterType != args[j].GetType())
				{
					match = false;
				}
			}
			if (!match)
			{
				continue;
			}
			return methods[i].Invoke(null, args);
		}
		return null;
	}
}
