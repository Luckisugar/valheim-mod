using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
// Shrinks pieces and terrain brushes that are far past normal building size.
// A scaled-up sign or a giant dig stamp can kill the client while the zone loads.
public static partial class ValheimMod
{
	private const float MaxPieceScale = 8f;

	private const float MaxBrush = 16f;

	private const float MinHeight = -120f;

	private const float MaxHeight = 400f;

	private static int guardTick;

	private static float pieceClock;

	private static readonly HashSet<int> guardSeen = new HashSet<int>();

	public static void ClampPiece(object __instance)
	{
		Component component = __instance as Component;
		if ((UnityEngine.Object)(object)component == (UnityEngine.Object)null)
		{
			return;
		}
		Transform transform = component.transform;
		Vector3 localScale = transform.localScale;
		if (Mathf.Abs(localScale.x) > MaxPieceScale || Mathf.Abs(localScale.y) > MaxPieceScale || Mathf.Abs(localScale.z) > MaxPieceScale)
		{
			transform.localScale = new Vector3(Mathf.Clamp(localScale.x, 0f - MaxPieceScale, MaxPieceScale), Mathf.Clamp(localScale.y, 0f - MaxPieceScale, MaxPieceScale), Mathf.Clamp(localScale.z, 0f - MaxPieceScale, MaxPieceScale));
			GuardLog(component, "shrank oversized piece " + ((UnityEngine.Object)component.gameObject).name);
		}
		Text[] array = component.GetComponentsInChildren<Text>(true);
		for (int i = 0; i < array.Length; i++)
		{
			Text text = array[i];
			if (!((UnityEngine.Object)(object)text == (UnityEngine.Object)null))
			{
				if (text.fontSize > 64)
				{
					text.fontSize = 32;
					GuardLog(component, "capped sign font on " + ((UnityEngine.Object)component.gameObject).name);
				}
				if (text.text != null && text.text.Length > 240)
				{
					text.text = text.text.Substring(0, 240);
					GuardLog(component, "trimmed sign text on " + ((UnityEngine.Object)component.gameObject).name);
				}
			}
		}
	}

	public static void ClampSignText(ref string __0)
	{
		if (__0 != null && __0.Length > 240)
		{
			__0 = __0.Substring(0, 240);
			Log("guard trimmed a sign string");
		}
	}

	public static void GuardTerrain(object __instance)
	{
		ClampPiece(__instance);
		Component component = __instance as Component;
		if ((UnityEngine.Object)(object)component == (UnityEngine.Object)null)
		{
			return;
		}
		Type type = FindType("SphereCollider");
		if (type == null)
		{
			return;
		}
		MethodInfo method = typeof(Component).GetMethod("GetComponent", new Type[1] { typeof(Type) });
		if (method == null)
		{
			return;
		}
		Component component2 = method.Invoke(component, new object[1] { type }) as Component;
		if ((UnityEngine.Object)(object)component2 == (UnityEngine.Object)null)
		{
			return;
		}
		PropertyInfo property = component2.GetType().GetProperty("radius");
		if (property != null && property.PropertyType == typeof(float))
		{
			float num = (float)property.GetValue(component2, null);
			if (num > MaxBrush)
			{
				property.SetValue(component2, MaxBrush, null);
				GuardLog(component, "capped terrain brush on " + ((UnityEngine.Object)component.gameObject).name);
			}
		}
	}

	public static void GuardHeights(object __instance)
	{
		if (__instance == null)
		{
			return;
		}
		FieldInfo[] fields = __instance.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < fields.Length; i++)
		{
			FieldInfo fieldInfo = fields[i];
			if (fieldInfo.FieldType != typeof(float[]))
			{
				continue;
			}
			float[] array = fieldInfo.GetValue(__instance) as float[];
			if (array == null || array.Length < 64)
			{
				continue;
			}
			int num = 0;
			for (int j = 0; j < array.Length; j++)
			{
				float num2 = array[j];
				if (float.IsNaN(num2) || float.IsInfinity(num2) || num2 < MinHeight || num2 > MaxHeight)
				{
					array[j] = Mathf.Clamp(float.IsNaN(num2) ? 30f : num2, MinHeight, MaxHeight);
					num++;
				}
			}
			if (num > 0)
			{
				Component component = __instance as Component;
				if ((UnityEngine.Object)(object)component != (UnityEngine.Object)null)
				{
					GuardLog(component, "clamped " + num + " terrain heights");
				}
				else
				{
					Log("guard clamped " + num + " terrain heights");
				}
			}
		}
	}

	public static void GuardSweep()
	{
		guardTick++;
		if (guardTick % 15 != 0)
		{
			return;
		}
		Sweep("Sign", false, false);
		Sweep("TerrainModifier", true, false);
		Sweep("Heightmap", false, true);
	}

	private static void Sweep(string typeName, bool terrain, bool heights)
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
			if (!(array[i] == (UnityEngine.Object)null))
			{
				if (heights)
				{
					GuardHeights(array[i]);
				}
				else if (terrain)
				{
					GuardTerrain(array[i]);
				}
				else
				{
					ClampPiece(array[i]);
				}
			}
		}
	}

	private static void GuardLog(Component component, string message)
	{
		int instanceID = component.GetInstanceID();
		if (!guardSeen.Contains(instanceID))
		{
			if (guardSeen.Count > 4000)
			{
				guardSeen.Clear();
			}
			guardSeen.Add(instanceID);
			Log("guard " + message);
		}
	}

	public static void StripNullPieces()
	{
		if (!stripPieces)
		{
			pieceClock = 0f;
			return;
		}
		pieceClock += 0.05f;
		if (pieceClock < 1f)
		{
			return;
		}
		pieceClock = 0f;
		try
		{
			Type type = FindType("PieceTable");
			if (type == null)
			{
				return;
			}
			UnityEngine.Object[] tables = Resources.FindObjectsOfTypeAll(type);
			if (tables == null)
			{
				return;
			}
			int dropped = 0;
			for (int t = 0; t < tables.Length; t++)
			{
				object table = tables[t];
				if (table == null)
				{
					continue;
				}
				IList pieces = FieldGet(table, "m_pieces") as IList;
				if (pieces == null)
				{
					continue;
				}
				for (int i = pieces.Count - 1; i >= 0; i--)
				{
					UnityEngine.Object piece = pieces[i] as UnityEngine.Object;
					if (piece == null)
					{
						pieces.RemoveAt(i);
						dropped++;
					}
				}
			}
			if (dropped > 0)
			{
				Log("dropped " + dropped + " null pieces");
			}
		}
		catch (Exception ex)
		{
			Log("null pieces: " + ex.Message);
		}
	}

	private static void PatchGuard(Harmony harmony)
	{
		GuardAwake(harmony, "Sign", "ClampPiece", "ClampPiece");
		GuardAwake(harmony, "ZNetView", null, "ClampPiece");
		PatchText(harmony, FindType("Sign"));
		GuardAwake(harmony, "TerrainModifier", "GuardTerrain", "GuardTerrain");
		GuardAwake(harmony, "Heightmap", null, "GuardHeights");
		PatchUnknownPrefabs(harmony);
		Log("guard on");
	}

	// A prefix that returns false skips every later patch and the original. Swallow the throw instead.
	public static Exception GuardCreateObject(object __instance, object __0, Exception __exception)
	{
		if (__exception == null || __instance == null || __0 == null || __0.GetType().Name != "ZDO")
		{
			return __exception;
		}
		try
		{
			object obj = Call(__0, "GetPrefab");
			if (!(obj is int))
			{
				return __exception;
			}
			int num = (int)obj;
			if (num == 0 || KnownPrefab(__instance, num))
			{
				return __exception;
			}
			NoteUnknown(num);
			return null;
		}
		catch (Exception)
		{
			return __exception;
		}
	}

	public static Exception GuardGetPrefab(object __instance, int __0, ref GameObject __result, Exception __exception)
	{
		if (__exception == null)
		{
			return null;
		}
		try
		{
			if (__0 == 0 || KnownPrefab(__instance, __0))
			{
				return __exception;
			}
			__result = null;
			NoteUnknown(__0);
			return null;
		}
		catch (Exception)
		{
			return __exception;
		}
	}

	private static int notedHash;

	private static void NoteUnknown(int hash)
	{
		if (notedHash != hash)
		{
			notedHash = hash;
			Log("guard dropped unknown prefab " + hash);
		}
	}

	private static bool KnownPrefab(object scene, int hash)
	{
		if (scene == null)
		{
			return true;
		}
		FieldInfo fieldInfo = Field(scene.GetType(), "m_namedPrefabs");
		if (fieldInfo == null)
		{
			return true;
		}
		object value = fieldInfo.GetValue(scene);
		System.Collections.IDictionary dictionary = value as System.Collections.IDictionary;
		if (dictionary == null)
		{
			return true;
		}
		return dictionary.Contains(hash);
	}

	private static void PatchUnknownPrefabs(Harmony harmony)
	{
		Type type = FindType("ZNetScene");
		if (type == null)
		{
			Log("guard missing ZNetScene");
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			ParameterInfo[] parameters = methodInfo.GetParameters();
			if (methodInfo.Name == "GetPrefab" && parameters.Length == 1 && parameters[0].ParameterType == typeof(int) && methodInfo.ReturnType == typeof(GameObject))
			{
				HarmonyMethod getPrefab = HM("GuardGetPrefab");
				if (getPrefab != null)
				{
					harmony.Patch(methodInfo, null, null, null, getPrefab, null);
					Log("guard patch GetPrefab");
				}
			}
			if (parameters.Length > 0 && parameters[0].ParameterType.Name == "ZDO" && methodInfo.Name == "CreateObject")
			{
				HarmonyMethod createObject = HM("GuardCreateObject");
				if (createObject != null)
				{
					harmony.Patch(methodInfo, null, null, null, createObject, null);
					Log("guard patch CreateObject");
				}
			}
		}
	}

	private static void GuardAwake(Harmony harmony, string typeName, string prefix, string postfix)
	{
		Type type = FindType(typeName);
		if (type == null)
		{
			Log("guard missing " + typeName);
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		int num = 0;
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.Name == "Awake" && methodInfo.GetParameters().Length == 0)
			{
				HarmonyMethod harmonyMethod = ((prefix == null) ? null : HM(prefix));
				HarmonyMethod harmonyMethod2 = ((postfix == null) ? null : HM(postfix));
				if ((prefix != null && harmonyMethod == null) || (postfix != null && harmonyMethod2 == null))
				{
					continue;
				}
				harmony.Patch(methodInfo, harmonyMethod, harmonyMethod2);
				num++;
			}
		}
		Log("guard patch " + typeName + ".Awake x" + num);
	}

	private static void PatchText(Harmony harmony, Type type)
	{
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			ParameterInfo[] parameters = methodInfo.GetParameters();
			if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string) && (methodInfo.Name == "SetText" || methodInfo.Name == "UpdateText"))
			{
				HarmonyMethod clampText = HM("ClampSignText");
				HarmonyMethod clampPiece = HM("ClampPiece");
				if (clampText == null || clampPiece == null)
				{
					continue;
				}
				harmony.Patch(methodInfo, clampText, clampPiece);
				Log("guard patch " + methodInfo.Name);
			}
		}
	}
}
