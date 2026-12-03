using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using HarmonyLib;
using UnityEngine;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
public static partial class ValheimMod
{
	public static void Spawn()
	{
		try
		{
			if (player == null)
			{
				Note("spawn skipped, no local player");
				return;
			}
			Type type = FindType("ObjectDB");
			object obj = StaticField(type, "instance");
			if (obj == null)
			{
				obj = StaticField(type, "m_instance");
			}
			if (obj == null)
			{
				Note("spawn skipped, no ObjectDB");
				return;
			}
			object obj2 = null;
			MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (!(methodInfo.Name != "GetItemPrefab"))
				{
					ParameterInfo[] parameters = methodInfo.GetParameters();
					if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string))
					{
						obj2 = methodInfo.Invoke(obj, new object[1] { spawnName });
						break;
					}
				}
			}
			if (obj2 == null)
			{
				Note("unknown item " + spawnName);
				return;
			}
			object obj3 = Call(player, "GetInventory");
			if (obj3 == null)
			{
				Note("spawn skipped, no inventory");
				return;
			}
			MethodInfo[] methods2 = obj3.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo2 in methods2)
			{
				if (!(methodInfo2.Name != "AddItem"))
				{
					ParameterInfo[] parameters2 = methodInfo2.GetParameters();
					if (parameters2.Length == 2 && parameters2[1].ParameterType == typeof(int))
					{
						methodInfo2.Invoke(obj3, new object[2] { obj2, spawnAmount });
						RememberSpawn(spawnName);
						Note("spawned " + spawnName + " x" + spawnAmount);
						return;
					}
				}
			}
			Note("spawn failed, AddItem missing");
		}
		catch (Exception ex)
		{
			Note("spawn: " + ex.Message);
		}
	}

	private static void RememberSpawn(string name)
	{
		if (name != null && name.Length != 0)
		{
			recentSpawns.Remove(name);
			recentSpawns.Insert(0, name);
			while (recentSpawns.Count > 8)
			{
				recentSpawns.RemoveAt(recentSpawns.Count - 1);
			}
		}
	}

	public static void CollectItems(List<string> prefabs, List<string> labels, List<string> kinds)
	{
		try
		{
			object obj = StaticField(FindType("ObjectDB"), "instance");
			if (obj == null)
			{
				return;
			}
			IEnumerable enumerable = Field(obj.GetType(), "m_items").GetValue(obj) as IEnumerable;
			if (enumerable == null)
			{
				return;
			}
			List<string> seen = new List<string>();
			foreach (object item2 in enumerable)
			{
				if (item2 == null)
				{
					continue;
				}
				object obj2 = ItemDataOf(item2);
				if (obj2 == null)
				{
					continue;
				}
				FieldInfo field = obj2.GetType().GetField("m_shared", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field == null)
				{
					continue;
				}
				object value = field.GetValue(obj2);
				if (value != null)
				{
					PropertyInfo property = item2.GetType().GetProperty("name");
					string text = ((property != null) ? ((string)property.GetValue(item2, null)) : "");
					FieldInfo field2 = value.GetType().GetField("m_name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					string text2 = ((field2 != null) ? (field2.GetValue(value) as string) : text);
					FieldInfo field3 = value.GetType().GetField("m_itemType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					string item = ((field3 != null) ? field3.GetValue(value).ToString() : "Item");
					if (text != null && text.Length != 0)
					{
						string key = text.ToLowerInvariant();
						if (seen.Contains(key))
						{
							continue;
						}
						seen.Add(key);
						prefabs.Add(text);
						labels.Add(NiceName(text2, text));
						kinds.Add(ShortKind(item));
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log("item list: " + ex.Message);
		}
	}

	public static List<string> InventoryLines()
	{
		List<string> list = new List<string>();
		carried.Clear();
		if (player == null)
		{
			return list;
		}
		object obj = Call(player, "GetInventory");
		IList list2 = ((obj != null) ? (Call(obj, "GetAllItems") as IList) : null);
		if (list2 == null)
		{
			return list;
		}
		foreach (object item in list2)
		{
			if (item == null)
			{
				continue;
			}
			carried.Add(item);
			list.Add(ItemLabel(item));
		}
		return list;
	}

	public static string ItemLabel(object item)
	{
		object shared = SharedOf(item);
		string text = "item";
		if (shared != null)
		{
			FieldInfo field2 = shared.GetType().GetField("m_name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field2 != null && field2.GetValue(shared) != null)
			{
				text = NiceName(field2.GetValue(shared).ToString(), text);
			}
		}
		int stack = IntField(item, "m_stack", 1);
		int quality = IntField(item, "m_quality", 1);
		FieldInfo dura = item.GetType().GetField("m_durability", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		string duraText = "";
		if (dura != null && dura.FieldType == typeof(float))
		{
			duraText = "  " + ((float)dura.GetValue(item)).ToString("0");
		}
		return text + "   x" + stack + "   q" + quality + duraText;
	}

	public static void RaiseQuality(object item)
	{
		object shared = SharedOf(item);
		int max = 4;
		if (shared != null)
		{
			max = IntField(shared, "m_maxQuality", 4);
			if (max < 1)
			{
				max = 1;
			}
		}
		int quality = IntField(item, "m_quality", 1);
		if (quality < max)
		{
			SetInt(item, "m_quality", quality + 1);
		}
		RepairOne(item);
		TouchInventory();
	}

	public static void FillStack(object item)
	{
		object shared = SharedOf(item);
		int max = IntField(shared, "m_maxStackSize", 1);
		if (max < 1)
		{
			max = 1;
		}
		SetInt(item, "m_stack", max);
		TouchInventory();
	}

	public static void RepairOne(object item)
	{
		if (item == null)
		{
			return;
		}
		MethodInfo method = item.GetType().GetMethod("GetMaxDurability", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		if (method == null)
		{
			return;
		}
		object obj = method.Invoke(item, null);
		if (obj is float)
		{
			FieldInfo field = item.GetType().GetField("m_durability", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				field.SetValue(item, obj);
			}
		}
		TouchInventory();
	}

	private static object SharedOf(object item)
	{
		if (item == null)
		{
			return null;
		}
		FieldInfo field = item.GetType().GetField("m_shared", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field == null)
		{
			return null;
		}
		return field.GetValue(item);
	}

	private static int IntField(object target, string name, int fallback)
	{
		if (target == null)
		{
			return fallback;
		}
		FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null && field.FieldType == typeof(int))
		{
			return (int)field.GetValue(target);
		}
		return fallback;
	}

	private static void SetInt(object target, string name, int value)
	{
		FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null && field.FieldType == typeof(int))
		{
			field.SetValue(target, value);
		}
	}

	private static void TouchInventory()
	{
		object inventory = Call(player, "GetInventory");
		if (inventory != null)
		{
			Call(inventory, "Changed");
		}
	}

	private static string ShortKind(string kind)
	{
		if (kind == null || kind.Length == 0)
		{
			return "";
		}
		if (kind == "TwoHandedWeapon")
		{
			return "2H";
		}
		if (kind == "OneHandedWeapon")
		{
			return "1H";
		}
		if (kind == "TwoHandedWeaponLeft")
		{
			return "2H";
		}
		if (kind == "Attach_Atgeir" || kind == "None")
		{
			return "";
		}
		return kind;
	}

	private static string NiceName(string token, string fallback)
	{
		if (token == null || token.Length == 0)
		{
			return fallback;
		}
		object loc = Instance("Localization");
		if (loc != null && token.IndexOf('$') >= 0)
		{
			object localized = Call(loc, "Localize", token);
			if (localized is string && ((string)localized).Length > 0)
			{
				return (string)localized;
			}
		}
		return token;
	}

	private class FoodOption
	{
		public object prefab;

		public string prefabName;

		public string label;

		public float health;

		public float stamina;

		public float eitr;

		public float score;
	}

	public static void EatRandom()
	{
		EatOneFood(false);
	}

	public static void EatBest()
	{
		FillStomach();
	}

	private static List<FoodOption> eatQueue;

	private static int eatIndex;

	private static float eatClock;

	private static readonly StringBuilder eatBuilt = new StringBuilder();

	public static void FillStomach()
	{
		try
		{
			if (player == null)
			{
				Note("fill skipped, no local player");
				return;
			}
			List<FoodOption> foods = CollectFoods();
			if (foods.Count == 0)
			{
				Note("no food found");
				return;
			}
			List<FoodOption> chosen = new List<FoodOption>();
			AddBestFood(foods, chosen, 0);
			AddBestFood(foods, chosen, 1);
			AddBestFood(foods, chosen, 2);
			while (chosen.Count < 3)
			{
				FoodOption extra = BestRemainingFood(foods, chosen);
				if (extra == null)
				{
					break;
				}
				chosen.Add(extra);
			}
			ClearFoods();
			eatQueue = chosen;
			eatIndex = 0;
			eatClock = 0.35f;
			eatBuilt.Length = 0;
			Note("stomach emptied");
		}
		catch (Exception ex)
		{
			Note("eat: " + ex.Message);
		}
	}

	public static void PumpFood()
	{
		if (eatQueue == null || eatIndex >= eatQueue.Count || player == null)
		{
			return;
		}
		eatClock -= 0.05f;
		if (eatClock > 0f)
		{
			return;
		}
		FoodOption food = eatQueue[eatIndex];
		eatIndex++;
		eatClock = 0.35f;
		if (EatPrefab(food.prefab, food.prefabName))
		{
			if (eatBuilt.Length > 0)
			{
				eatBuilt.Append(", ");
			}
			eatBuilt.Append(food.label);
		}
		if (eatIndex >= eatQueue.Count)
		{
			if (eatBuilt.Length == 0)
			{
				Note("eat failed, could not add food");
			}
			else
			{
				Note("stomach filled: " + eatBuilt.ToString());
			}
			eatQueue = null;
		}
	}

	private static void EatOneFood(bool best)
	{
		try
		{
			if (player == null)
			{
				Note("eat skipped, no local player");
				return;
			}
			List<FoodOption> foods = CollectFoods();
			if (foods.Count == 0)
			{
				Note("no food found");
				return;
			}
			FoodOption pick = foods[0];
			if (best)
			{
				for (int i = 1; i < foods.Count; i++)
				{
					if (foods[i].score > pick.score)
					{
						pick = foods[i];
					}
				}
			}
			else
			{
				pick = foods[UnityEngine.Random.Range(0, foods.Count)];
			}
			if (!EatPrefab(pick.prefab, pick.prefabName))
			{
				Note("eat refused " + pick.label);
				return;
			}
			Note("ate " + pick.label);
		}
		catch (Exception ex)
		{
			Note("eat: " + ex.Message);
		}
	}

	private static bool EatPrefab(object prefab, string prefabName)
	{
		FieldInfo fieldInfo = Field(player.GetType(), "m_foods");
		IList list = ((fieldInfo != null) ? (fieldInfo.GetValue(player) as IList) : null);
		if (list != null && list.Count >= 3)
		{
			list.RemoveAt(0);
			Call(player, "UpdateFood", 0f, true);
		}
		if (!GivePrefab(prefab, 1))
		{
			return false;
		}
		object item = FindCarriedPrefab(prefabName);
		if (item == null || !ConsumeFood(item))
		{
			return false;
		}
		return true;
	}

	private static void AddBestFood(List<FoodOption> foods, List<FoodOption> chosen, int stat)
	{
		FoodOption best = null;
		float bestValue = 0f;
		for (int i = 0; i < foods.Count; i++)
		{
			FoodOption food = foods[i];
			if (FoodChosen(chosen, food.prefabName))
			{
				continue;
			}
			float value = food.health;
			if (stat == 1)
			{
				value = food.stamina;
			}
			else if (stat == 2)
			{
				value = food.eitr;
			}
			if (value > bestValue)
			{
				bestValue = value;
				best = food;
			}
		}
		if (best != null)
		{
			chosen.Add(best);
		}
	}

	private static FoodOption BestRemainingFood(List<FoodOption> foods, List<FoodOption> chosen)
	{
		FoodOption best = null;
		for (int i = 0; i < foods.Count; i++)
		{
			FoodOption food = foods[i];
			if (FoodChosen(chosen, food.prefabName))
			{
				continue;
			}
			if (best == null || food.score > best.score)
			{
				best = food;
			}
		}
		return best;
	}

	private static bool FoodChosen(List<FoodOption> chosen, string prefabName)
	{
		for (int i = 0; i < chosen.Count; i++)
		{
			if (chosen[i].prefabName == prefabName)
			{
				return true;
			}
		}
		return false;
	}

	private static List<FoodOption> CollectFoods()
	{
		List<FoodOption> list = new List<FoodOption>();
		Type type = FindType("ObjectDB");
		object obj = StaticField(type, "instance");
		if (obj == null)
		{
			return list;
		}
		FieldInfo fieldInfo = Field(type, "m_items");
		if (fieldInfo == null)
		{
			return list;
		}
		IEnumerable enumerable = fieldInfo.GetValue(obj) as IEnumerable;
		if (enumerable == null)
		{
			return list;
		}
		foreach (object item in enumerable)
		{
			if (item == null)
			{
				continue;
			}
			object data = ItemDataOf(item);
			if (data == null)
			{
				continue;
			}
			FieldInfo sharedField = data.GetType().GetField("m_shared", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (sharedField == null)
			{
				continue;
			}
			object shared = sharedField.GetValue(data);
			if (shared == null)
			{
				continue;
			}
			float health = FoodStat(shared, "m_food");
			float stamina = FoodStat(shared, "m_foodStamina");
			float eitr = FoodStat(shared, "m_foodEitr");
			float score = health + stamina + eitr;
			if (score <= 0f)
			{
				continue;
			}
			UnityEngine.Object prefabObject = item as UnityEngine.Object;
			if (prefabObject != (UnityEngine.Object)null && RawFood(prefabObject.name))
			{
				continue;
			}
			if (prefabObject == (UnityEngine.Object)null)
			{
				continue;
			}
			string prefabName = prefabObject.name;
			int existing = -1;
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].prefabName == prefabName)
				{
					existing = i;
					break;
				}
			}
			if (existing >= 0 && score <= list[existing].score)
			{
				continue;
			}
			if (existing >= 0)
			{
				list.RemoveAt(existing);
			}
			FieldInfo nameField = shared.GetType().GetField("m_name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			string token = ((nameField != null) ? (nameField.GetValue(shared) as string) : null);
			FoodOption option = new FoodOption();
			option.prefab = item;
			option.prefabName = prefabName;
			option.label = NiceName(token, prefabName);
			option.health = health;
			option.stamina = stamina;
			option.eitr = eitr;
			option.score = score;
			list.Add(option);
		}
		return list;
	}

	private static readonly HashSet<string> rawFood = new HashSet<string>();

	private static bool rawFoodReady;

	private static bool RawFood(string prefabName)
	{
		if (prefabName == null)
		{
			return false;
		}
		string lower = prefabName.ToLowerInvariant();
		if (lower.Contains("dough") || lower.Contains("batter") || lower.Contains("uncooked"))
		{
			return true;
		}
		EnsureRawFood();
		return rawFood.Contains(prefabName);
	}

	private static void EnsureRawFood()
	{
		if (rawFoodReady)
		{
			return;
		}
		Type sceneType = FindType("ZNetScene");
		object scene = (sceneType == null) ? null : StaticField(sceneType, "instance");
		object prefabs = (scene == null) ? null : FieldGet(scene, "m_namedPrefabs");
		IDictionary table = prefabs as IDictionary;
		if (table == null)
		{
			return;
		}
		rawFoodReady = true;
		Type station = FindType("CookingStation");
		if (station == null)
		{
			return;
		}
		foreach (object prefab in table.Values)
		{
			if (prefab == null)
			{
				continue;
			}
			object cook = Call(prefab, "GetComponent", station);
			IList conversion = (cook == null) ? null : (FieldGet(cook, "m_conversion") as IList);
			if (conversion == null)
			{
				continue;
			}
			for (int i = 0; i < conversion.Count; i++)
			{
				object from = FieldGet(conversion[i], "m_from");
				Component cooked = from as Component;
				string foodName = null;
				if (cooked != null)
				{
					foodName = cooked.gameObject.name;
				}
				else
				{
					UnityEngine.Object drop = from as UnityEngine.Object;
					if (drop != (UnityEngine.Object)null)
					{
						foodName = drop.name;
					}
				}
				if (foodName != null && foodName.Length > 0)
				{
					rawFood.Add(foodName);
				}
			}
		}
	}

	private static float FoodStat(object share, string name)
	{
		FieldInfo field = share.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null && field.FieldType == typeof(float))
		{
			return (float)field.GetValue(share);
		}
		return 0f;
	}

	private static bool GivePrefab(object prefab, int amount)
	{
		object inventory = Call(player, "GetInventory");
		if (inventory == null || prefab == null)
		{
			return false;
		}
		MethodInfo[] methods = inventory.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.Name == "AddItem")
			{
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 2 && parameters[1].ParameterType == typeof(int))
				{
					object added = methodInfo.Invoke(inventory, new object[2] { prefab, amount });
					if (added is bool)
					{
						return (bool)added;
					}
					return true;
				}
			}
		}
		return false;
	}

	// Same AddItem path as the item spawner. Remembers the prefab so it shows in recent spawns.
	private static bool SupplyStack(object prefab, int amount)
	{
		if (amount <= 0 || !GivePrefab(prefab, amount))
		{
			return false;
		}
		UnityEngine.Object obj = prefab as UnityEngine.Object;
		if (obj != (UnityEngine.Object)null)
		{
			RememberSpawn(obj.name);
		}
		return true;
	}

	private static object FindCarriedPrefab(string prefabName)
	{
		object inventory = Call(player, "GetInventory");
		if (inventory == null)
		{
			return null;
		}
		object obj = Call(inventory, "GetAllItems");
		IList list = obj as IList;
		if (list == null)
		{
			return null;
		}
		for (int i = list.Count - 1; i >= 0; i--)
		{
			object item = list[i];
			if (item == null)
			{
				continue;
			}
			FieldInfo fieldInfo = item.GetType().GetField("m_dropPrefab", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			UnityEngine.Object drop = ((fieldInfo != null) ? (fieldInfo.GetValue(item) as UnityEngine.Object) : null);
			if ((UnityEngine.Object)drop != (UnityEngine.Object)null && ((UnityEngine.Object)drop).name == prefabName)
			{
				return item;
			}
		}
		return null;
	}

	private static bool ConsumeFood(object item)
	{
		object inventory = Call(player, "GetInventory");
		MethodInfo[] methods = player.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.Name != "UseItem")
			{
				continue;
			}
			ParameterInfo[] parameters = methodInfo.GetParameters();
			if (parameters.Length == 3 && parameters[2].ParameterType == typeof(bool))
			{
				object obj = methodInfo.Invoke(player, new object[3] { inventory, item, false });
				if (obj is bool)
				{
					return (bool)obj;
				}
				return true;
			}
		}
		object obj2 = Call(player, "EatFood", item);
		if (obj2 is bool)
		{
			return (bool)obj2;
		}
		return obj2 != null;
	}

	private static object ItemDataOf(object prefab)
	{
		object obj = null;
		MethodInfo[] methods = prefab.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!(methodInfo.Name != "GetComponent"))
			{
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 1 && parameters[0].ParameterType == typeof(Type))
				{
					obj = methodInfo.Invoke(prefab, new object[1] { FindType("ItemDrop") });
					break;
				}
			}
		}
		if (obj == null)
		{
			return null;
		}
		FieldInfo field = obj.GetType().GetField("m_itemData", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (!(field == null))
		{
			return field.GetValue(obj);
		}
		return null;
	}

	public static void EmptyStomach()
	{
		if (player == null)
		{
			Note("empty skipped, no local player");
			return;
		}
		ClearFoods();
		Note("stomach emptied");
	}

	// Clearing the list alone leaves the health bar where it was. UpdateFood pushes base values.
	private static void ClearFoods()
	{
		Call(player, "ClearFood");
		FieldInfo fieldInfo = Field(player.GetType(), "m_foods");
		if (fieldInfo != null)
		{
			object value = fieldInfo.GetValue(player);
			if (value != null)
			{
				MethodInfo method = value.GetType().GetMethod("Clear");
				if (method != null)
				{
					method.Invoke(value, null);
				}
			}
		}
		Call(player, "UpdateFood", 0f, true);
	}

	public static void UnlockAll()
	{
		try
		{
			if (player == null)
			{
				return;
			}
			object obj = StaticField(FindType("ObjectDB"), "instance");
			if (obj == null)
			{
				Note("unlock: no object db");
				return;
			}
			object known = Field(player.GetType(), "m_knownRecipes").GetValue(player);
			MethodInfo add = known.GetType().GetMethod("Add");
			IEnumerable enumerable = Field(obj.GetType(), "m_recipes").GetValue(obj) as IEnumerable;
			int num = 0;
			foreach (object item in enumerable)
			{
				FieldInfo itemField = item.GetType().GetField("m_item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				object prefab = itemField == null ? null : itemField.GetValue(item);
				object data = ItemDataOf(prefab);
				object shared = SharedOf(data);
				if (shared == null)
				{
					continue;
				}
				FieldInfo nameField = shared.GetType().GetField("m_name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				string name = nameField == null ? null : nameField.GetValue(shared) as string;
				if (name != null && name.Length > 0)
				{
					add.Invoke(known, new object[] { name });
					num++;
				}
			}
			ClearNotes();
			Note("recipes " + num);
		}
		catch (Exception ex)
		{
			Note("unlock: " + ex.Message);
		}
	}

	public static void ForgetAll()
	{
		if (player == null)
		{
			return;
		}
		FieldInfo fieldInfo = Field(player.GetType(), "m_knownRecipes");
		if (!(fieldInfo == null))
		{
			object value = fieldInfo.GetValue(player);
			MethodInfo method = value.GetType().GetMethod("Clear");
			if (method != null)
			{
				method.Invoke(value, null);
			}
			Note("recipes forgotten");
		}
	}

	public static void ClearNotes()
	{
		object obj = Instance("MessageHud");
		if (obj == null)
		{
			Note("notifications: no hud");
			return;
		}
		Call(obj, "HideAll");
		Call(obj, "ClearUnlockQueue");
		ClearCollection(obj, "m_unlockMsgQueue");
		ClearCollection(obj, "m_msgQeue");
		ClearCollection(obj, "m_biomeFoundQueue");
		FieldInfo shown = obj.GetType().GetField("m_unlockMessages", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (shown != null)
		{
			IList list = shown.GetValue(obj) as IList;
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					object row = list[i];
					if (row is UnityEngine.Object)
					{
						UnityEngine.Object.Destroy((UnityEngine.Object)row);
					}
				}
				list.Clear();
			}
		}
		Note("notifications cleared");
	}

	private static void ClearCollection(object target, string name)
	{
		FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field == null)
		{
			return;
		}
		object value = field.GetValue(target);
		if (value != null)
		{
			MethodInfo clear = value.GetType().GetMethod("Clear");
			if (clear != null)
			{
				clear.Invoke(value, null);
			}
		}
	}

	public static void RepairInventory()
	{
		try
		{
			object target = Call(player, "GetInventory");
			IEnumerable enumerable = Call(target, "GetAllItems") as IEnumerable;
			foreach (object item in enumerable)
			{
				MethodInfo method = item.GetType().GetMethod("GetMaxDurability", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
				if (!(method == null))
				{
					object obj = method.Invoke(item, null);
					FieldInfo field = item.GetType().GetField("m_durability", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					if (field != null && obj is float)
					{
						field.SetValue(item, obj);
					}
				}
			}
			Note("inventory repaired");
		}
		catch (Exception ex)
		{
			Note("repair: " + ex.Message);
		}
	}

	public static void RefreshPlayer()
	{
		if (player != null)
		{
			Heal();
			ClearDebuffs();
			Note("player refreshed");
		}
	}

	public static void MaxTemporary()
	{
		if (player == null)
		{
			return;
		}
		object obj = Call(player, "GetSEMan");
		if (obj == null)
		{
			return;
		}
		MethodInfo[] methods = obj.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!(methodInfo.Name != "AddStatusEffect"))
			{
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string))
				{
					methodInfo.Invoke(obj, new object[1] { "Rested" });
					Note("rested applied");
					return;
				}
			}
		}
		Note("rested effect was not found");
	}
}
