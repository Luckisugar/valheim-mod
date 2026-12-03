using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
// Station checks read m_buildRange and m_currentStation. Writing m_range does nothing.
// The piece station field is cleared only for the duration of the check, then put back.
public static partial class ValheimMod
{
	private static void PatchAccess(Harmony harmony)
	{
		try
		{
			Type playerType = FindType("Player");
			Hook(harmony, playerType, "HaveRequirements", "HideCheckedPiece", null, "RestoreStation");
			Hook(harmony, playerType, "CheckCanRemovePiece", "HideCheckedPiece", null, "RestoreStation");
			Hook(harmony, playerType, "UpdatePlacementGhost", "HideGhostPiece", null, "RestoreStation");
			Hook(harmony, playerType, "RequiredCraftingStation", "SkipStationNeed", null, null);
			Hook(harmony, playerType, "KnowStationLevel", null, "KnowAnyStation", null);
			Hook(harmony, playerType, "HaveUniqueKey", null, "AllowSelf", null);
			Type stations = FindType("CraftingStation");
			Hook(harmony, stations, "HaveBuildStationInRange", null, "AnyStation", null);
			Hook(harmony, stations, "FindClosestStationInRange", null, "AnyStation", null);
			Hook(harmony, FindType("StationExtension"), "FindClosestStationInRange", null, "AnyExtension", null);
			Hook(harmony, FindType("Hud"), "SetupPieceInfo", "HideCheckedPiece", null, "RestoreStation");
			Hook(harmony, FindType("Hud"), "Update", "SteadyBars", null, null);
			Hook(harmony, FindType("Door"), "HaveKey", null, "AllowKey", null);
			Hook(harmony, FindType("Container"), "CheckAccess", null, "AllowAccess", null);
			Hook(harmony, FindType("Container"), "Awake", "ChestAwake", null, null);
			Hook(harmony, FindType("Container"), "IsOwner", "ChestIsOwner", null, null);
			Hook(harmony, FindType("Container"), "SetInUse", "ChestSkipUse", null, null);
			Hook(harmony, FindType("InventoryGui"), "UpdateContainer", "ParkChests", "FitChestGrid", null);
			Hook(harmony, FindType("InventoryGui"), "Hide", null, "WatchChests", null);
			Hook(harmony, FindType("InventoryGui"), "CloseContainer", null, "WatchChests", null);
			Hook(harmony, FindType("PrivateArea"), "CheckAccess", null, "AllowAccess", null);
			if (!PatchTakeInput(harmony, playerType))
			{
				PatchTakeInput(harmony, FindType("Character"));
			}
			PatchEnchant(harmony);
			PatchPov(harmony);
		}
		catch (Exception ex)
		{
			Log("access patches: " + ex.Message);
		}
	}

	private static void Hook(Harmony harmony, Type type, string method, string prefix, string postfix, string finalizer)
	{
		if (type == null)
		{
			Log("missing type for " + method);
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		int num = 0;
		for (int i = 0; i < methods.Length; i++)
		{
			if (methods[i].Name != method)
			{
				continue;
			}
			HarmonyMethod pre = (prefix == null) ? null : HM(prefix);
			HarmonyMethod post = (postfix == null) ? null : HM(postfix);
			HarmonyMethod final = (finalizer == null) ? null : HM(finalizer);
			if ((prefix != null && pre == null) || (postfix != null && post == null) || (finalizer != null && final == null))
			{
				continue;
			}
			try
			{
				harmony.Patch(methods[i], pre, post, null, final, null);
				num++;
			}
			catch (Exception ex)
			{
				Log("patch " + method + " failed: " + ex.Message);
			}
		}
		Log("patch " + method + " x" + num);
	}

	public static void HideCheckedPiece(object __0, ref object __state)
	{
		try
		{
			StashStation(__0, ref __state);
		}
		catch (Exception ex)
		{
			Log("station hide: " + ex.Message);
		}
	}

	public static void HideGhostPiece(object __instance, ref object __state)
	{
		try
		{
			object ghost = FieldGet(__instance, "m_placementGhost");
			StashStation(ComponentOf(ghost, "Piece"), ref __state);
			// StationExtension.m_craftingStation must stay. UpdatePlacementGhost
			// reads it to find the bench. Clearing it throws, and the ghost
			// never leaves the player's feet.
		}
		catch (Exception ex)
		{
			Log("ghost station: " + ex.Message);
		}
	}

	public static Exception RestoreStation(object __state, Exception __exception)
	{
		List<object[]> box = __state as List<object[]>;
		if (box == null)
		{
			return __exception;
		}
		for (int i = box.Count - 1; i >= 0; i--)
		{
			object[] row = box[i];
			FieldInfo fieldInfo = row[1] as FieldInfo;
			if (fieldInfo != null)
			{
				fieldInfo.SetValue(row[0], row[2]);
			}
		}
		return __exception;
	}

	public static bool SkipStationNeed(ref bool __result)
	{
		if (!master || !ignoreStation)
		{
			return true;
		}
		__result = true;
		return false;
	}

	public static void KnowAnyStation(ref bool __result)
	{
		if (master && ignoreStation)
		{
			__result = true;
		}
	}

	public static void AnyStation(ref object __result)
	{
		if (!master || !ignoreStation || __result != null)
		{
			return;
		}
		object station = FirstStation();
		if (station != null)
		{
			__result = station;
		}
	}

	public static void AnyExtension(object __instance, ref object __result)
	{
		if (!master || !ignoreStation || __result != null)
		{
			return;
		}
		object required = FieldGet(__instance, "m_craftingStation");
		if (required != null)
		{
			__result = required;
			return;
		}
		object station = FirstStation();
		if (station != null)
		{
			__result = station;
		}
	}

	public static void AllowKey(object __0, ref bool __result)
	{
		if (!master || !ignoreInteract || player == null)
		{
			return;
		}
		if (__0 != null && !object.ReferenceEquals(__0, player))
		{
			return;
		}
		__result = true;
	}

	public static void AllowSelf(object __instance, ref bool __result)
	{
		if (!master || !ignoreInteract || player == null)
		{
			return;
		}
		if (!object.ReferenceEquals(__instance, player))
		{
			return;
		}
		__result = true;
	}

	public static void AllowAccess(ref bool __result)
	{
		if (master && ignoreInteract)
		{
			__result = true;
		}
	}

	// A postfix so other mods still run. False here only means "no walking" while one of our boxes is focused.
	public static void BlockMovement(ref bool __result)
	{
		if (ValheimMenu.Typing())
		{
			__result = false;
		}
	}

	private static bool PatchTakeInput(Harmony harmony, Type type)
	{
		if (type == null)
		{
			return false;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		bool patched = false;
		for (int i = 0; i < methods.Length; i++)
		{
			if (methods[i].Name != "TakeInput" || methods[i].ReturnType != typeof(bool) || methods[i].GetParameters().Length != 0)
			{
				continue;
			}
			HarmonyMethod after = HM("BlockMovement");
			if (after == null)
			{
				return false;
			}
			try
			{
				harmony.Patch(methods[i], null, after, null, null, null);
				Log("patch " + type.Name + ".TakeInput");
				patched = true;
			}
			catch (Exception ex)
			{
				Log("patch TakeInput failed: " + ex.Message);
			}
		}
		return patched;
	}

	private static void StashStation(object piece, ref object state)
	{
		if (!master || !ignoreStation || piece == null)
		{
			return;
		}
		string name = piece.GetType().Name;
		if (name != "Piece" && name != "StationExtension")
		{
			return;
		}
		FieldInfo fieldInfo = Field(piece.GetType(), "m_craftingStation");
		if (fieldInfo == null)
		{
			return;
		}
		object prior = fieldInfo.GetValue(piece);
		if (prior == null)
		{
			return;
		}
		fieldInfo.SetValue(piece, null);
		List<object[]> box = state as List<object[]>;
		if (box == null)
		{
			box = new List<object[]>();
			state = box;
		}
		box.Add(new object[] { piece, fieldInfo, prior });
	}

	private static object ComponentOf(object host, string typeName)
	{
		GameObject go = host as GameObject;
		if (go == null)
		{
			Component component = host as Component;
			if (component != null)
			{
				go = component.gameObject;
			}
		}
		if (go == null)
		{
			return null;
		}
		Type type = FindType(typeName);
		if (type == null)
		{
			return null;
		}
		return go.GetComponent(type);
	}

	private static object FirstStation()
	{
		Type type = FindType("CraftingStation");
		IList list = StaticField(type, "m_allStations") as IList;
		if (list == null)
		{
			return null;
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
			{
				return list[i];
			}
		}
		return null;
	}
}
