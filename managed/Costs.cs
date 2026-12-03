using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
// Free build, free craft, and refuel spawn the missing items, then the game spends them.
public static partial class ValheimMod
{
	private static bool craftSupply;

	private static void PatchCosts(Harmony harmony)
	{
		Type type = FindType("Player");
		Patch(harmony, type, "HaveRequirements", "SupplyBuildCheck");
		Patch(harmony, type, "HaveRequirementItems", "SupplyCraftCheck");
		Patch(harmony, type, "ConsumeResources", "SupplyBeforeConsume");
		Type gui = FindType("InventoryGui");
		if (gui == null)
		{
			Log("missing InventoryGui");
			return;
		}
		MethodInfo[] methods = gui.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.Name == "DoCrafting" && methodInfo.GetParameters().Length == 1)
			{
				HarmonyMethod begin = HM("BeginCraft");
				HarmonyMethod end = HM("EndCraft");
				if (begin != null && end != null)
				{
					harmony.Patch(methodInfo, begin, end);
				}
				Log("patch DoCrafting");
			}
		}
	}

	public static void BeginCraft()
	{
		craftSupply = master && freeCraft && player != null;
	}

	public static void EndCraft()
	{
		craftSupply = false;
	}

	public static void SupplyBuildCheck(object __instance, object[] __args)
	{
		try
		{
			if (!master || !freeBuild || player == null || __instance == null || __args == null || __args.Length < 2)
			{
				return;
			}
			if (!object.ReferenceEquals(__instance, player))
			{
				return;
			}
			object piece = __args[0];
			object mode = __args[1];
			if (piece == null || mode == null || mode.ToString() != "CanBuild")
			{
				return;
			}
			if (piece.GetType().Name != "Piece")
			{
				return;
			}
			if (!PlacePressed() || !PieceMatchesGhost(piece))
			{
				return;
			}
			SupplyRequirements(FieldGet(piece, "m_resources"), 0, 1, false, false);
		}
		catch (Exception ex)
		{
			Log("supply build: " + ex.Message);
		}
	}

	// The craft button stays dead unless this check passes. Spawn happens later, inside DoCrafting.
	public static bool SupplyCraftCheck(object __instance, bool __1, ref bool __result)
	{
		if (!master || !freeCraft || __1 || player == null || __instance == null)
		{
			return true;
		}
		if (!object.ReferenceEquals(__instance, player))
		{
			return true;
		}
		__result = true;
		return false;
	}

	public static void SupplyBeforeConsume(object __instance, object __0, int __1, int __2, int __3)
	{
		try
		{
			if (!master || player == null || __instance == null || __0 == null)
			{
				return;
			}
			if (!object.ReferenceEquals(__instance, player))
			{
				return;
			}
			bool onlyOne = false;
			if (craftSupply)
			{
				onlyOne = CraftWantsOne();
			}
			else if (!(freeBuild && PlacePressed()))
			{
				return;
			}
			int mult = __3;
			if (mult < 1)
			{
				mult = 1;
			}
			SupplyRequirements(__0, __1, mult, onlyOne, craftSupply);
		}
		catch (Exception ex)
		{
			Log("supply consume: " + ex.Message);
		}
	}

	private static bool CraftWantsOne()
	{
		object gui = Instance("InventoryGui");
		object recipe = (gui == null) ? null : FieldGet(gui, "m_craftRecipe");
		return recipe != null && BoolField(recipe, "m_requireOnlyOneIngredient");
	}

	private static bool PlacePressed()
	{
		return ButtonDown("Attack") || ButtonDown("JoyPlace");
	}

	private static bool ButtonDown(string name)
	{
		Type type = FindType("ZInput");
		if (type == null)
		{
			return false;
		}
		MethodInfo method = type.GetMethod("GetButtonDown", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(string) }, null);
		if (method == null)
		{
			return false;
		}
		object obj = method.Invoke(null, new object[] { name });
		return obj is bool && (bool)obj;
	}

	private static bool PieceMatchesGhost(object piece)
	{
		object ghost = FieldGet(player, "m_placementGhost");
		if (ghost == null)
		{
			return false;
		}
		object ghostPiece = Call(ghost, "GetComponent", FindType("Piece"));
		if (ghostPiece == null)
		{
			return false;
		}
		if (ObjectName(ghostPiece) == ObjectName(piece))
		{
			return true;
		}
		object left = FieldGet(piece, "m_name");
		object right = FieldGet(ghostPiece, "m_name");
		return left is string && right is string && (string)left == (string)right;
	}

	private static string ObjectName(object target)
	{
		UnityEngine.Object obj = target as UnityEngine.Object;
		if (obj == (UnityEngine.Object)null)
		{
			Component component = target as Component;
			if (component == null)
			{
				return "";
			}
			obj = component.gameObject;
		}
		string name = obj.name;
		if (name == null)
		{
			return "";
		}
		if (name.EndsWith("(Clone)"))
		{
			return name.Substring(0, name.Length - 7);
		}
		return name;
	}

	private static void SupplyRequirements(object requirements, int quality, int multiplier, bool onlyOne, bool useStation)
	{
		IList list = requirements as IList;
		if (list == null)
		{
			return;
		}
		object inventory = Call(player, "GetInventory");
		if (inventory == null)
		{
			return;
		}
		object station = useStation ? Call(player, "GetCurrentCraftingStation") : null;
		int bestMissing = 0;
		object bestPrefab = null;
		for (int i = 0; i < list.Count; i++)
		{
			object req = list[i];
			if (req == null || !RequirementApplies(req, station))
			{
				continue;
			}
			object resItem = FieldGet(req, "m_resItem");
			Component drop = resItem as Component;
			if (drop == null)
			{
				continue;
			}
			string name = ResourceName(resItem);
			if (name == null || name.Length == 0)
			{
				continue;
			}
			int need = RequiredAmount(req, quality, multiplier);
			if (need <= 0)
			{
				continue;
			}
			int missing = need - CountResource(inventory, name, resItem);
			if (missing <= 0)
			{
				if (onlyOne)
				{
					return;
				}
				continue;
			}
			if (onlyOne)
			{
				if (bestPrefab == null || missing < bestMissing)
				{
					bestMissing = missing;
					bestPrefab = drop.gameObject;
				}
				continue;
			}
			SupplyStack(drop.gameObject, missing);
		}
		if (onlyOne && bestPrefab != null && bestMissing > 0)
		{
			SupplyStack(bestPrefab, bestMissing);
		}
	}

	private static bool RequirementApplies(object req, object station)
	{
		bool upgrader = BoolField(req, "m_upgraderResource");
		if (station == null)
		{
			return !upgrader;
		}
		return BoolField(station, "m_upgrader") == upgrader;
	}

	private static string ResourceName(object resItem)
	{
		object data = FieldGet(resItem, "m_itemData");
		object shared = FieldGet(data, "m_shared");
		if (shared == null)
		{
			return null;
		}
		return FieldGet(shared, "m_name") as string;
	}

	private static int RequiredAmount(object req, int quality, int multiplier)
	{
		object got = Call(req, "GetAmount", quality);
		int amount = (got is int) ? (int)got : 0;
		if (amount < 0)
		{
			amount = 0;
		}
		if (multiplier < 1)
		{
			multiplier = 1;
		}
		long total = (long)amount * multiplier;
		if (total > 100000L)
		{
			total = 100000L;
		}
		return (int)total;
	}

	private static int CountResource(object inventory, string name, object resItem)
	{
		object data = FieldGet(resItem, "m_itemData");
		object shared = FieldGet(data, "m_shared");
		int maxQ = IntField(shared, "m_maxQuality", 1);
		if (maxQ < 1)
		{
			maxQ = 1;
		}
		if (maxQ > 10)
		{
			maxQ = 10;
		}
		int have = 0;
		for (int q = 1; q <= maxQ; q++)
		{
			object counted = Call(inventory, "CountItems", name, q, true);
			if (counted is int)
			{
				have += (int)counted;
			}
		}
		return have;
	}
}
