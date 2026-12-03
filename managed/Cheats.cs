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
	private static void Heal()
	{
		object obj = Call(player, "GetMaxHealth");
		if (obj is float)
		{
			Call(player, "SetHealth", (float)obj);
		}
	}

	private static void Refill(string fieldName, string getter)
	{
		object obj = Call(player, getter);
		if (obj is float)
		{
			SetFloat(player, fieldName, (float)obj);
		}
	}

	private static void HoldFood()
	{
		FieldInfo fieldInfo = Field(player.GetType(), "m_foods");
		if (fieldInfo == null)
		{
			return;
		}
		IEnumerable enumerable = fieldInfo.GetValue(player) as IEnumerable;
		if (enumerable == null)
		{
			return;
		}
		foreach (object item in enumerable)
		{
			if (item != null)
			{
				FieldInfo field = item.GetType().GetField("m_time", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null && field.FieldType == typeof(float))
				{
					field.SetValue(item, 9999f);
				}
			}
		}
	}

	private static void ApplyJump()
	{
		if (baseJump < 0f)
		{
			baseJump = GetFloat(player, "m_jumpForce");
		}
		if (baseJump > 0f)
		{
			SetFloat(player, "m_jumpForce", baseJump * jumpPower);
		}
		if (infiniteJump && (GetAsyncKeyState(32) & 0x8000) != 0)
		{
			SetBool(player, "m_groundContact", true);
			SetFloat(player, "m_jumpTimer", 0f);
			SetFloat(player, "m_lastGroundTouch", 0f);
		}
	}

	private static void ApplyRegen()
	{
		if (baseRegen < 0f)
		{
			baseRegen = GetFloat(player, "m_staminaRegen");
		}
		if (baseRegen > 0f)
		{
			SetFloat(player, "m_staminaRegen", baseRegen * staminaRegen);
		}
	}

	private static void ApplyHealth()
	{
		if (healthRegen <= 0f)
		{
			return;
		}
		hpClock += 0.05f;
		if (hpClock < 1f)
		{
			return;
		}
		hpClock = 0f;
		object obj = Call(player, "GetHealth");
		object obj2 = Call(player, "GetMaxHealth");
		if (obj is float && obj2 is float)
		{
			float num = (float)obj + healthRegen;
			if (num > (float)obj2)
			{
				num = (float)obj2;
			}
			Call(player, "SetHealth", num);
		}
	}

	private static void ApplyBoat()
	{
		if (!fastBoat)
		{
			return;
		}
		Type type = FindType("Ship");
		if (type == null)
		{
			return;
		}
		MethodInfo method = type.GetMethod("GetLocalShip", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (method == null)
		{
			return;
		}
		object obj = method.Invoke(null, null);
		if (obj == null)
		{
			return;
		}
		FieldInfo field = obj.GetType().GetField("m_body", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field == null)
		{
			return;
		}
		bool forward = BoolField(obj, "m_forwardPressed");
		bool back = BoolField(obj, "m_backwardPressed");
		if (!forward && !back)
		{
			return;
		}
		object value = field.GetValue(obj);
		if (value == null)
		{
			return;
		}
		PropertyInfo property = value.GetType().GetProperty("velocity");
		PropertyInfo property2 = obj.GetType().GetProperty("transform");
		object value2 = property2.GetValue(obj, null);
		Vector3 val2 = (Vector3)value2.GetType().GetProperty("forward").GetValue(value2, null);
		if (back && !forward)
		{
			val2 = -val2;
		}
		property.SetValue(value, val2 * 22f, null);
	}

	private static void ApplySkillCooldown()
	{
		if (noSkillCd)
		{
			SetFloat(player, "m_guardianPowerCooldown", 0f);
			SetFloat(player, "m_guardianPowerCooldownTimer", 0f);
		}
	}

	private static void ApplyCarry()
	{
		bool huge = master && carry && !carrySafe;
		bool legal = master && carrySafe;
		if (huge || legal)
		{
			if (carryBase < 0f)
			{
				carryBase = GetFloat(player, "m_maxCarryWeight");
				if (carryBase <= 0f || carryBase > 2000f)
				{
					carryBase = 300f;
				}
			}
			if (huge)
			{
				SetFloat(player, "m_maxCarryWeight", 100000000f);
			}
			else
			{
				FitCarryField();
			}
		}
		else if (carryBase >= 0f)
		{
			SetFloat(player, "m_maxCarryWeight", carryBase);
			carryBase = -1f;
		}
	}

	private static void ApplyBuildReach()
	{
		if (freeBuild)
		{
			if (placeBase < 0f)
			{
				placeBase = GetFloat(player, "m_maxPlaceDistance");
				delayBase = GetFloat(player, "m_placeDelay");
			}
			SetFloat(player, "m_placeDelay", 0f);
			SetFloat(player, "m_maxPlaceDistance", reach);
		}
		else if (placeBase >= 0f)
		{
			SetFloat(player, "m_maxPlaceDistance", placeBase);
			SetFloat(player, "m_placeDelay", delayBase);
			placeBase = -1f;
		}
	}

	private static void ClearDebuffs()
	{
		object obj = Call(player, "GetSEMan");
		if (obj == null)
		{
			return;
		}
		IEnumerable enumerable = Call(obj, "GetStatusEffects") as IEnumerable;
		if (enumerable == null)
		{
			return;
		}
		List<object> list = new List<object>();
		foreach (object item in enumerable)
		{
			if (item == null)
			{
				continue;
			}
			FieldInfo field = item.GetType().GetField("m_name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			string text = ((field == null) ? "" : (field.GetValue(item) as string));
			if (text == null)
			{
				text = "";
			}
			string[] debuffs = Debuffs;
			foreach (string value in debuffs)
			{
				if (text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					list.Add(item);
					break;
				}
			}
		}
		foreach (object item2 in list)
		{
			RemoveEffect(obj, item2);
		}
	}

	private static void RemoveEffect(object seman, object effect)
	{
		MethodInfo[] methods = seman.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (!(methodInfo.Name != "RemoveStatusEffect"))
			{
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 2 && parameters[0].ParameterType.IsInstanceOfType(effect) && parameters[1].ParameterType == typeof(bool))
				{
					methodInfo.Invoke(seman, new object[2] { effect, false });
					break;
				}
			}
		}
	}

	private static void SetDamage(object hit, float amount, bool replace)
	{
		FieldInfo field = hit.GetType().GetField("m_damage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field == null)
		{
			return;
		}
		object value = field.GetValue(hit);
		if (value == null)
		{
			return;
		}
		FieldInfo[] fields = value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			if (fieldInfo.FieldType != typeof(float))
			{
				continue;
			}
			float num = (float)fieldInfo.GetValue(value);
			if (replace)
			{
				if (fieldInfo.Name.IndexOf("damage", StringComparison.OrdinalIgnoreCase) >= 0 || fieldInfo.Name.IndexOf("blunt", StringComparison.OrdinalIgnoreCase) >= 0 || fieldInfo.Name.IndexOf("slash", StringComparison.OrdinalIgnoreCase) >= 0 || fieldInfo.Name.IndexOf("pierce", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					fieldInfo.SetValue(value, amount);
				}
			}
			else if (num > 0f)
			{
				fieldInfo.SetValue(value, num * amount);
			}
		}
		field.SetValue(hit, value);
	}
}
