using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
public static partial class ValheimMod
{
	public static void FuelNearby()
	{
		try
		{
			int num = FeedStations(false);
			if (num >= 0)
			{
				Note("fueled " + num);
			}
		}
		catch (Exception ex)
		{
			Note("fuel: " + ex.Message);
		}
	}

	private const float FuelRange = 64f;

	private static int FeedStations(bool fill)
	{
		if (player == null)
		{
			if (!fill)
			{
				Note("fuel skipped, no local player");
			}
			return -1;
		}
		Vector3 origin = PlayerPos();
		List<Component> stations = new List<Component>();
		CollectFuel("Fireplace", origin, stations);
		CollectFuel("Smelter", origin, stations);
		if (stations.Count == 0)
		{
			return 0;
		}
		object inventory = Call(player, "GetInventory");
		Dictionary<string, int> before = SnapshotFuel(inventory, stations);
		int num = 0;
		bool blocked = false;
		try
		{
			for (int j = 0; j < stations.Count; j++)
			{
				Component station = stations[j];
				int guard = fill ? 30 : 1;
				bool fed = false;
				while (guard > 0 && !FuelFull(station))
				{
					guard--;
					object drop = FuelDrop(station);
					Component fuelPrefab = drop as Component;
					if ((UnityEngine.Object)(object)fuelPrefab == (UnityEngine.Object)null)
					{
						break;
					}
					float amount = FuelAmount(station);
					if (!SupplyStack(fuelPrefab.gameObject, 1))
					{
						blocked = true;
						break;
					}
					bool once = IsFireplace(station) ? FeedFire(station) : FeedSmelter(station);
					if (!once)
					{
						break;
					}
					fed = true;
					if (!fill || FuelAmount(station) <= amount)
					{
						break;
					}
				}
				if (fed)
				{
					num++;
				}
				if (blocked)
				{
					break;
				}
			}
			if (blocked && !fill)
			{
				Tell("Inventory full");
			}
			return num;
		}
		finally
		{
			RestoreFuel(inventory, before);
		}
	}

	public static void RepairNearby()
	{
		try
		{
			if (player == null)
			{
				Note("repair skipped, no local player");
				return;
			}
			Type type = FindType("WearNTear");
			if (type == null)
			{
				Note("repair skipped, no structures");
				return;
			}
			UnityEngine.Object[] array = UnityEngine.Object.FindObjectsByType(type, (FindObjectsSortMode)0);
			if (array == null)
			{
				Note("repaired 0");
				return;
			}
			Vector3 origin = PlayerPos();
			int num = 0;
			for (int i = 0; i < array.Length; i++)
			{
				Component component = array[i] as Component;
				if ((UnityEngine.Object)(object)component == (UnityEngine.Object)null)
				{
					continue;
				}
				if (Vector3.Distance(component.transform.position, origin) > 20f)
				{
					continue;
				}
				if (StructureHealth(component) >= 0.999f)
				{
					continue;
				}
				Call(component, "Repair");
				num++;
			}
			Note("repaired " + num);
		}
		catch (Exception ex)
		{
			Note("repair: " + ex.Message);
		}
	}

	private static float StructureHealth(Component piece)
	{
		object obj = Call(piece, "GetHealthPercentage");
		if (obj is float)
		{
			return (float)obj;
		}
		return 0f;
	}

	private static void CollectFuel(string typeName, Vector3 origin, List<Component> stations)
	{
		Type type = FindType(typeName);
		if (type == null)
		{
			return;
		}
		UnityEngine.Object[] array = UnityEngine.Object.FindObjectsByType(type, (FindObjectsSortMode)0);
		if (array == null)
		{
			return;
		}
		for (int i = 0; i < array.Length; i++)
		{
			Component component = array[i] as Component;
			if ((UnityEngine.Object)(object)component == (UnityEngine.Object)null)
			{
				continue;
			}
			if (Vector3.Distance(component.transform.position, origin) > FuelRange || FuelFull(component))
			{
				continue;
			}
			if (!IsFireplace(component) && FieldValue(component, "m_fuelItem") == null)
			{
				continue;
			}
			object drop = FuelDrop(component);
			Component prefab = drop as Component;
			if ((UnityEngine.Object)(object)prefab == (UnityEngine.Object)null)
			{
				continue;
			}
			stations.Add(component);
		}
	}

	private static object FuelDrop(Component station)
	{
		object fuel = FieldValue(station, "m_fuelItem");
		if (fuel != null)
		{
			return fuel;
		}
		object value = FieldValue(station, "m_conversion");
		IList list = value as IList;
		if (list == null || list.Count == 0 || list[0] == null)
		{
			return null;
		}
		return FieldValue(list[0], "m_from");
	}

	private static void Tell(string text)
	{
		Note(text);
		Type type = FindType("MessageHud");
		if (type == null)
		{
			return;
		}
		Type nested = type.GetNestedType("MessageType");
		if (nested == null)
		{
			return;
		}
		object kind = Enum.Parse(nested, "Center");
		Call(player, "Message", kind, text);
	}

	// Interact on a lit fireplace toggles it and does not spend fuel. UseItem is the refill path.
	private static bool FeedFire(Component fire)
	{
		object item = CarriedFuel(fire);
		if (item == null)
		{
			return false;
		}
		object obj = Call(fire, "UseItem", player, item);
		return obj is bool && (bool)obj;
	}

	private static bool FeedSmelter(Component smelter)
	{
		object item = CarriedFuel(smelter);
		if (item == null)
		{
			return false;
		}
		object obj = Call(smelter, "OnAddFuel", null, player, item);
		return obj is bool && (bool)obj;
	}

	private static object CarriedFuel(Component station)
	{
		object drop = FuelDrop(station);
		Component prefab = drop as Component;
		if ((UnityEngine.Object)(object)prefab == (UnityEngine.Object)null)
		{
			return null;
		}
		return FindCarriedPrefab(((UnityEngine.Object)prefab.gameObject).name);
	}

	private static bool IsFireplace(Component piece)
	{
		Type type = FindType("Fireplace");
		return type != null && piece != null && type.IsInstanceOfType(piece);
	}

	private static bool FuelFull(Component piece)
	{
		float max = FuelMax(piece);
		if (max <= 0f)
		{
			return true;
		}
		float amount = FuelAmount(piece);
		if (IsFireplace(piece))
		{
			if (FuelFlag(piece, "m_infiniteFuel", false) || !FuelFlag(piece, "m_canRefill", true))
			{
				return true;
			}
			return Mathf.CeilToInt(amount) >= max;
		}
		return amount > max - 1f;
	}

	private static float FuelMax(Component piece)
	{
		FieldInfo fieldInfo = Field(piece.GetType(), "m_maxFuel");
		if (fieldInfo == null)
		{
			return 0f;
		}
		object value = fieldInfo.GetValue(piece);
		if (value is float)
		{
			return (float)value;
		}
		if (value is int)
		{
			return (int)value;
		}
		return 0f;
	}

	private static bool FuelFlag(Component piece, string name, bool fallback)
	{
		FieldInfo fieldInfo = Field(piece.GetType(), name);
		if (fieldInfo == null || fieldInfo.FieldType != typeof(bool))
		{
			return fallback;
		}
		return (bool)fieldInfo.GetValue(piece);
	}

	private static Dictionary<string, int> SnapshotFuel(object inventory, List<Component> stations)
	{
		Dictionary<string, int> before = new Dictionary<string, int>();
		for (int i = 0; i < stations.Count; i++)
		{
			string name = SharedFuelName(FuelDrop(stations[i]));
			if (name.Length == 0 || before.ContainsKey(name))
			{
				continue;
			}
			before[name] = CountFuel(inventory, name);
		}
		return before;
	}

	private static void RestoreFuel(object inventory, Dictionary<string, int> before)
	{
		if (inventory == null || before == null)
		{
			return;
		}
		foreach (KeyValuePair<string, int> pair in before)
		{
			if (pair.Value < 0)
			{
				continue;
			}
			int now = CountFuel(inventory, pair.Key);
			if (now <= pair.Value)
			{
				continue;
			}
			int extra = now - pair.Value;
			Call(inventory, "RemoveItem", pair.Key, extra, -1, false);
			int left = CountFuel(inventory, pair.Key);
			if (left > pair.Value)
			{
				Log("fuel leftover " + pair.Key + " x" + (left - pair.Value));
			}
			else
			{
				Log("fuel put back " + pair.Key + " x" + extra);
			}
		}
	}

	private static string SharedFuelName(object drop)
	{
		object data = FieldValue(drop, "m_itemData");
		object shared = FieldValue(data, "m_shared");
		object name = FieldValue(shared, "m_name");
		return (name as string) ?? "";
	}

	private static int CountFuel(object inventory, string name)
	{
		object obj = Call(inventory, "CountItems", name, -1, false);
		if (obj is int)
		{
			return (int)obj;
		}
		return -1;
	}

	private static float FuelAmount(Component piece)
	{
		object view = FieldValue(piece, "m_nview");
		object zdo = Call(view, "GetZDO");
		object amount = Call(zdo, "GetFloat", "fuel", 0f);
		if (amount is float)
		{
			return (float)amount;
		}
		return 0f;
	}

	private static object FieldValue(object target, string name)
	{
		if (target == null)
		{
			return null;
		}
		FieldInfo fieldInfo = Field(target.GetType(), name);
		if (fieldInfo == null)
		{
			return null;
		}
		return fieldInfo.GetValue(target);
	}

}
