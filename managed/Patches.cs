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
	public static bool SkipStamina()
	{
		if (master)
		{
			return !stamina;
		}
		return true;
	}

	public static bool SkipEitr()
	{
		if (master)
		{
			return !eitr;
		}
		return true;
	}

	public static bool SkipDeathDrop()
	{
		if (master)
		{
			return !keep;
		}
		return true;
	}

	public static bool SkipNoise(object __instance)
	{
		if (!master || !silent || __instance == null || player == null)
		{
			return true;
		}
		return !object.ReferenceEquals(__instance, player);
	}

	public static bool SkipGod(object __instance)
	{
		if (!master || !god || __instance == null || player == null)
		{
			return true;
		}
		return !object.ReferenceEquals(__instance, player);
	}

	public static bool Requirements(object[] __args, ref bool __result)
	{
		if (!master || player == null)
		{
			return true;
		}
		if (__args != null)
		{
			for (int i = 0; i < __args.Length; i++)
			{
				object arg = __args[i];
				if (arg is bool && (bool)arg)
				{
					return true;
				}
				if (arg != null && arg.GetType().IsEnum && arg.ToString() == "IsKnown")
				{
					return true;
				}
			}
		}
		FieldInfo fieldInfo = Field(player.GetType(), "m_placementGhost");
		bool flag = fieldInfo != null && fieldInfo.GetValue(player) != null;
		if (flag && freeBuild)
		{
			__result = true;
			return false;
		}
		if (!flag && freeCraft)
		{
			__result = true;
			return false;
		}
		return true;
	}

	public static void ScaleStamina(ref float __0)
	{
		if (master)
		{
			__0 *= staminaDrain;
		}
	}

	public static bool SkipDurability()
	{
		if (master)
		{
			return !unbreakable;
		}
		return true;
	}

	public static void SpeedFactor(ref float __result)
	{
		if (master && speed > 0f)
		{
			__result *= speed;
		}
	}

	public static void MaxStamina(ref float __result)
	{
		if (master)
		{
			__result += extraStamina;
		}
	}

	public static void Station(ref bool __result)
	{
		if (master && ignoreStation)
		{
			__result = true;
		}
	}

	public static void InteractOk(ref bool __result)
	{
		if (master && ignoreInteract)
		{
			__result = true;
		}
	}

	public static bool ForceTool(ref bool __result)
	{
		if (!master || !tool)
		{
			return true;
		}
		__result = true;
		return false;
	}

	public static void ScaleItemWeight(ref float __result)
	{
		if (!master || itemWeight >= 100f)
		{
			return;
		}
		__result *= itemWeight / 100f;
	}

	public static void ZeroWeight(object __instance, ref float __result)
	{
		if (!master || !zeroWeight || player == null || __instance == null)
		{
			return;
		}
		object inventory = Call(player, "GetInventory");
		if (inventory != null && object.ReferenceEquals(__instance, inventory))
		{
			__result = 0f;
		}
	}

	public static void SkillPrefix(ref float __1)
	{
		if (master && skillMul != 1f)
		{
			__1 *= skillMul;
		}
	}

	public static void DamagePrefix(object __instance, object hitData)
	{
		if (!master || hitData == null || !IsLocalAttack(__instance))
		{
			return;
		}
		if (tool)
		{
			FieldInfo field = hitData.GetType().GetField("m_toolTier", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null && field.FieldType == typeof(int))
			{
				field.SetValue(hitData, 100);
			}
		}
		if (instakill)
		{
			SetDamage(hitData, 100000f, true);
		}
		else if (damageMul != 1f)
		{
			SetDamage(hitData, damageMul, false);
		}
	}

	public static void ScaleTaken(object __instance, object hit)
	{
		if (!master || damageRecv == 1f || hit == null || player == null)
		{
			return;
		}
		if (!object.ReferenceEquals(__instance, player))
		{
			return;
		}
		SetDamage(hit, damageRecv, false);
	}

	private static bool IsLocalAttack(object attack)
	{
		if (attack == null || player == null)
		{
			return false;
		}
		FieldInfo fieldInfo = Field(attack.GetType(), "m_character");
		if (fieldInfo == null)
		{
			return false;
		}
		return object.ReferenceEquals(fieldInfo.GetValue(attack), player);
	}

	private static void PatchCheatMarks(Harmony harmony)
	{
		Type type = FindType("Achievements");
		PatchPost(harmony, type, "IsCheatedAtAll", typeof(bool), "NeverCheated");
		Type type2 = FindType("Inventory");
		PatchNamed(harmony, type2, "AddItem", "AfterAdd", false);
		Type type3 = FindNested("ItemDrop", "ItemData");
		PatchNamed(harmony, type3, "GetTooltip", "StripCheatTip", true);
	}

	private static void PatchNamed(Harmony harmony, Type type, string method, string postfix, bool requireString)
	{
		if (type == null)
		{
			Log("missing type for " + method);
			return;
		}
		int num = 0;
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!(methodInfo.Name != method) && (!requireString || !(methodInfo.ReturnType != typeof(string))))
			{
				HarmonyMethod after = HM(postfix);
				if (after == null)
				{
					continue;
				}
				harmony.Patch(methodInfo, null, after);
				num++;
			}
		}
		Log("patch " + method + " x" + num);
	}

	public static void NeverCheated(ref bool __result)
	{
		__result = false;
	}

	public static void AfterAdd(object __instance)
	{
		if (scrubbing || __instance == null)
		{
			return;
		}
		scrubbing = true;
		try
		{
			if (ScrubInventory(__instance))
			{
				Call(__instance, "Changed");
			}
		}
		finally
		{
			scrubbing = false;
		}
	}

	public static void StripCheatTip(object __instance, ref string __result)
	{
		if (__instance != null)
		{
			SetBool(__instance, "m_cheated", false);
		}
		if (string.IsNullOrEmpty(__result))
		{
			return;
		}
		string text = "cheating means";
		int num = __result.IndexOf(text, StringComparison.OrdinalIgnoreCase);
		if (num >= 0)
		{
			int num2 = __result.LastIndexOf('\n', num);
			if (num2 < 0)
			{
				num2 = 0;
			}
			int num3 = num + text.Length;
			int num4 = __result.IndexOf("</color>", num3, StringComparison.OrdinalIgnoreCase);
			if (num4 >= 0)
			{
				num3 = num4 + 8;
			}
			if (num3 > __result.Length)
			{
				num3 = __result.Length;
			}
			__result = __result.Remove(num2, num3 - num2);
		}
	}

	private static void ScrubCheatItems()
	{
		Type type = FindType("PlayerProfile");
		if (type != null)
		{
			PropertyInfo property = type.GetProperty("s_bypassCheatChecks", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null && property.CanWrite)
			{
				property.SetValue(null, true, null);
			}
		}
		object obj = Call(player, "GetInventory");
		if (obj != null && ScrubInventory(obj))
		{
			Call(obj, "Changed");
		}
	}

	private static bool ScrubInventory(object inventory)
	{
		IList list = Call(inventory, "GetAllItems") as IList;
		if (list == null)
		{
			return false;
		}
		bool result = false;
		foreach (object item in list)
		{
			if (item != null)
			{
				FieldInfo fieldInfo = Field(item.GetType(), "m_cheated");
				if (fieldInfo != null && fieldInfo.FieldType == typeof(bool) && (bool)fieldInfo.GetValue(item))
				{
					fieldInfo.SetValue(item, false);
					result = true;
				}
			}
		}
		return result;
	}

	private static Type FindNested(string outer, string inner)
	{
		Type type = FindType(outer);
		if (type == null)
		{
			return null;
		}
		Type[] nestedTypes = type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
		foreach (Type type2 in nestedTypes)
		{
			if (type2.Name == inner)
			{
				return type2;
			}
		}
		Log("type missing " + outer + "." + inner);
		return null;
	}

	private static void Patch(Harmony harmony, Type type, string method, string prefix)
	{
		if (type == null)
		{
			Log("missing type for " + method);
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		int num = 0;
		MethodInfo[] array = methods;
		foreach (MethodInfo methodInfo in array)
		{
			if (!(methodInfo.Name != method))
			{
				HarmonyMethod before = HM(prefix);
				if (before == null)
				{
					continue;
				}
				harmony.Patch(methodInfo, before);
				num++;
			}
		}
		Log("patch " + method + " x" + num);
	}

	private static void PatchBool(Harmony harmony, Type type, string method, string prefix)
	{
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.Name == method && methodInfo.ReturnType == typeof(bool))
			{
				HarmonyMethod before = HM(prefix);
				if (before != null)
				{
					harmony.Patch(methodInfo, before);
				}
			}
		}
	}

	private static void PatchItemWeight(Harmony harmony)
	{
		Type type = FindNested("ItemDrop", "ItemData");
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		int num = 0;
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.ReturnType != typeof(float))
			{
				continue;
			}
			if (methodInfo.Name != "GetWeight" && methodInfo.Name != "GetNonStackedWeight")
			{
				continue;
			}
			HarmonyMethod scaleWeight = HM("ScaleItemWeight");
			if (scaleWeight == null)
			{
				continue;
			}
			harmony.Patch(methodInfo, null, scaleWeight);
			num++;
		}
		Log("patch item weight x" + num);
	}

	private static void PatchPost(Harmony harmony, Type type, string method, Type ret, string postfix)
	{
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.Name == method && methodInfo.ReturnType == ret && methodInfo.GetParameters().Length == 0)
			{
				HarmonyMethod after = HM(postfix);
				if (after != null)
				{
					harmony.Patch(methodInfo, null, after);
				}
			}
		}
	}

	private static void PatchSkill(Harmony harmony)
	{
		Type type = FindType("Skills");
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!(methodInfo.Name != "RaiseSkill"))
			{
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 2 && parameters[1].ParameterType == typeof(float))
				{
					HarmonyMethod skill = HM("SkillPrefix");
					if (skill == null)
					{
						continue;
					}
					harmony.Patch(methodInfo, skill);
					Log("patch RaiseSkill");
				}
			}
		}
	}

	private static void PatchTool(Harmony harmony)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			Type[] types;
			try
			{
				types = assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException ex)
			{
				types = ex.Types;
			}
			catch
			{
				continue;
			}
			if (types == null)
			{
				continue;
			}
			Type[] array = types;
			foreach (Type type in array)
			{
				if (!(type == null))
				{
					MethodInfo method;
					try
					{
						method = type.GetMethod("CheckToolTier", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					}
					catch
					{
						continue;
					}
					if (method != null && method.ReturnType == typeof(bool))
					{
						HarmonyMethod forceTool = HM("ForceTool");
						if (forceTool == null)
						{
							continue;
						}
						harmony.Patch(method, forceTool);
						Log("patch CheckToolTier on " + type.Name);
					}
				}
			}
		}
	}

	private static void PatchIncoming(Harmony harmony, Type type)
	{
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!(methodInfo.Name != "Damage") && methodInfo.GetParameters().Length == 1)
			{
				HarmonyMethod scaleTaken = HM("ScaleTaken");
				if (scaleTaken == null)
				{
					continue;
				}
				harmony.Patch(methodInfo, scaleTaken);
				Log("patch Damage received");
			}
		}
	}

	private static void PatchWeaponDamage(Harmony harmony)
	{
		Type type = FindType("Attack");
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!(methodInfo.Name != "ModifyDamage") && methodInfo.GetParameters().Length == 2)
			{
				HarmonyMethod damage = HM("DamagePrefix");
				if (damage == null)
				{
					continue;
				}
				harmony.Patch(methodInfo, damage);
				Log("patch ModifyDamage");
			}
		}
	}
}
