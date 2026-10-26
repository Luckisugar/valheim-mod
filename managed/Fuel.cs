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

	private static void KeepFueled()
	{
		try
		{
			FeedStations(true);
		}
		catch (Exception ex)
		{
			Log("fuel: " + ex.Message);
		}
	}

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
		List<object> prefabs = new List<object>();
		List<string> names = new List<string>();
		List<int> counts = new List<int>();
		CollectFuel("Fireplace", origin, stations, prefabs, names, counts);
		CollectFuel("Smelter", origin, stations, prefabs, names, counts);
		if (stations.Count == 0)
		{
			return 0;
		}
		object inventory = Call(player, "GetInventory");
		if (!fill && !RoomFor(inventory, names, prefabs, counts))
		{
			Tell("Inventory full");
			return -1;
		}
		int num = 0;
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
				float before = FuelAmount(station);
				if (!SupplyStack(fuelPrefab.gameObject, 1))
				{
					if (!fill)
					{
						Tell("Inventory full");
					}
					return -1;
				}
				bool once = station.GetType().Name == "Smelter" ? FeedSmelter(station) : FeedFire(station);
				if (!once)
				{
					break;
				}
				fed = true;
				if (!fill || FuelAmount(station) <= before)
				{
					break;
				}
			}
			if (fed)
			{
				num++;
			}
		}
		return num;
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

	private static void CollectFuel(string typeName, Vector3 origin, List<Component> stations, List<object> prefabs, List<string> names, List<int> counts)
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
			if (Vector3.Distance(component.transform.position, origin) > 12f || FuelFull(component))
			{
				continue;
			}
			object drop = FuelDrop(component);
			Component prefab = drop as Component;
			if ((UnityEngine.Object)(object)prefab == (UnityEngine.Object)null)
			{
				continue;
			}
			string name = ((UnityEngine.Object)prefab.gameObject).name;
			stations.Add(component);
			int slot = names.IndexOf(name);
			if (slot < 0)
			{
				names.Add(name);
				prefabs.Add(prefab.gameObject);
				counts.Add(1);
			}
			else
			{
				counts[slot] = counts[slot] + 1;
			}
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

	private static bool RoomFor(object inventory, List<string> names, List<object> prefabs, List<int> counts)
	{
		if (inventory == null)
		{
			return false;
		}
		object slots = Call(inventory, "GetEmptySlots");
		int empty = ((slots is int) ? ((int)slots) : 0);
		int fresh = 0;
		for (int i = 0; i < prefabs.Count; i++)
		{
			object can = Call(inventory, "CanAddItem", prefabs[i], counts[i]);
			if (can is bool && !(bool)can)
			{
				return false;
			}
			if (FindCarriedPrefab(names[i]) == null)
			{
				fresh++;
			}
		}
		return fresh <= empty;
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

	private static bool FeedFire(Component fire)
	{
		object obj = Call(fire, "Interact", player, false, false);
		return obj is bool && (bool)obj;
	}

	private static bool FeedSmelter(Component smelter)
	{
		string name = "";
		object drop = FuelDrop(smelter);
		Component prefab = drop as Component;
		if ((UnityEngine.Object)(object)prefab != (UnityEngine.Object)null)
		{
			name = ((UnityEngine.Object)prefab.gameObject).name;
		}
		object item = FindCarriedPrefab(name);
		if (item == null)
		{
			return false;
		}
		string method = (FieldValue(smelter, "m_fuelItem") != null) ? "OnAddFuel" : "OnAddOre";
		object obj = Call(smelter, method, player, item);
		if (obj is bool)
		{
			return (bool)obj;
		}
		object obj2 = Call(smelter, method, null, player, item);
		return obj2 is bool && (bool)obj2;
	}

	private static bool FuelFull(Component piece)
	{
		float max = GetFloat(piece, "m_maxFuel");
		if (max <= 0f)
		{
			return false;
		}
		return FuelAmount(piece) >= max - 0.01f;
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
