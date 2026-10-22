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
	private class EspMark
	{
		public UnityEngine.Object target;

		public int kind;

		public string name;

		public float dist;
	}

	private static readonly List<EspMark> espMarks = new List<EspMark>();

	private static readonly List<string> espTexts = new List<string>();

	private static readonly List<Vector3> espSpots = new List<Vector3>();

	private static readonly List<Color> espTints = new List<Color>();

	// Positions update every tick. The object list is rebuilt every 20 ticks.
	// The overlay canvas is separate from the menu, so names show before Insert is pressed.
	private static void UpdateEsp()
	{
		bool active = player != null && master && (espEnemy || espPlayer || espAnimal || espDrop);
		if (!active)
		{
			espMarks.Clear();
			espTick = 0;
			PublishEsp();
			return;
		}
		espTick++;
		if (espTick == 1 || espTick % 20 == 0)
		{
			ScanEsp();
		}
		PublishEsp();
	}

	private static void ScanEsp()
	{
		espMarks.Clear();
		Vector3 origin = PlayerPos();
		if (espEnemy || espPlayer || espAnimal)
		{
			CollectCharacters(origin);
		}
		if (espDrop)
		{
			CollectDrops(origin);
		}
		espMarks.Sort(delegate(EspMark a, EspMark b)
		{
			return a.dist.CompareTo(b.dist);
		});
		if (espMarks.Count > 40)
		{
			espMarks.RemoveRange(40, espMarks.Count - 40);
		}
	}

	private static void PublishEsp()
	{
		espTexts.Clear();
		espSpots.Clear();
		espTints.Clear();
		if (player == null)
		{
			ValheimMenu.ShowMarkers(espTexts, espSpots, espTints);
			return;
		}
		Vector3 origin = PlayerPos();
		for (int i = 0; i < espMarks.Count; i++)
		{
			EspMark mark = espMarks[i];
			if (mark.target == (UnityEngine.Object)null)
			{
				continue;
			}
			Vector3 pos = ObjectPos(mark.target);
			float dist = Vector3.Distance(origin, pos);
			float limit = (mark.kind == 3) ? 40f : 80f;
			if (dist > limit)
			{
				continue;
			}
			float lift = (mark.kind == 3) ? 0.4f : 1.6f;
			espTexts.Add(mark.name + "  " + dist.ToString("0") + "m");
			espSpots.Add(pos + Vector3.up * lift);
			espTints.Add(EspColor(mark.kind));
		}
		ValheimMenu.ShowMarkers(espTexts, espSpots, espTints);
	}

	private static Color EspColor(int kind)
	{
		if (kind == 1)
		{
			return new Color(0.45f, 0.78f, 1f, 1f);
		}
		if (kind == 2)
		{
			return new Color(0.55f, 0.86f, 0.45f, 1f);
		}
		if (kind == 3)
		{
			return new Color(0.95f, 0.82f, 0.4f, 1f);
		}
		return new Color(0.95f, 0.38f, 0.32f, 1f);
	}

	private static Vector3 PlayerPos()
	{
		object value = player.GetType().GetProperty("transform").GetValue(player, null);
		return (Vector3)value.GetType().GetProperty("position").GetValue(value, null);
	}

	private static Vector3 ObjectPos(object obj)
	{
		object value = obj.GetType().GetProperty("transform").GetValue(obj, null);
		return (Vector3)value.GetType().GetProperty("position").GetValue(value, null);
	}

	private static void CollectCharacters(Vector3 origin)
	{
		Type type = FindType("Character");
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
			UnityEngine.Object val = array[i];
			if (val == (UnityEngine.Object)null || object.ReferenceEquals(val, player))
			{
				continue;
			}
			object health = Call(val, "GetHealth");
			if (health is float && (float)health <= 0f)
			{
				continue;
			}
			Vector3 pos = ObjectPos(val);
			float dist = Vector3.Distance(origin, pos);
			if (dist > 80f)
			{
				continue;
			}
			object faction = Call(val, "GetFaction");
			string factionName = ((faction != null) ? faction.ToString() : "");
			bool isPlayer = val.GetType().Name == "Player" || factionName == "Players";
			bool isAnimal = factionName == "Animals";
			if ((isPlayer && !espPlayer) || (isAnimal && !espAnimal) || (!isPlayer && !isAnimal && !espEnemy))
			{
				continue;
			}
			object hover = Call(val, "GetHoverName");
			string raw = ((hover != null) ? hover.ToString() : val.GetType().Name);
			EspMark mark = new EspMark();
			mark.target = val;
			mark.kind = isPlayer ? 1 : (isAnimal ? 2 : 0);
			mark.name = NiceName(raw, raw);
			mark.dist = dist;
			espMarks.Add(mark);
		}
	}

	private static void CollectDrops(Vector3 origin)
	{
		Type type = FindType("ItemDrop");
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
			UnityEngine.Object val = array[i];
			if (val == (UnityEngine.Object)null)
			{
				continue;
			}
			Vector3 pos = ObjectPos(val);
			float dist = Vector3.Distance(origin, pos);
			if (dist > 40f)
			{
				continue;
			}
			object hover = Call(val, "GetHoverName");
			string raw = ((hover != null) ? hover.ToString() : "Drop");
			EspMark mark = new EspMark();
			mark.target = val;
			mark.kind = 3;
			mark.name = NiceName(raw, raw);
			mark.dist = dist;
			espMarks.Add(mark);
		}
	}

	public static void SaveBase()
	{
		if (player == null)
		{
			Note("base skipped, no local player");
			return;
		}
		string text = CleanBaseName(baseName);
		Vector3 pos = PlayerPos();
		for (int i = 0; i < bases.Count; i++)
		{
			if (string.Equals(bases[i].name, text, StringComparison.OrdinalIgnoreCase))
			{
				bases[i].pos = pos;
				Note("base moved " + text);
				ValheimMenu.FillBases();
				return;
			}
		}
		if (bases.Count >= 24)
		{
			Note("base list is full");
			return;
		}
		BaseSpot baseSpot = new BaseSpot();
		baseSpot.name = text;
		baseSpot.pos = pos;
		bases.Add(baseSpot);
		Note("base " + text);
		ValheimMenu.FillBases();
	}

	public static void TeleportBase(int index)
	{
		if (player == null || index < 0 || index >= bases.Count)
		{
			Note("teleport skipped");
			return;
		}
		BaseSpot baseSpot = bases[index];
		object value = player.GetType().GetProperty("transform").GetValue(player, null);
		Quaternion val = (Quaternion)value.GetType().GetProperty("rotation").GetValue(value, null);
		Vector3 pos = baseSpot.pos;
		pos.y += 0.2f;
		Call(player, "TeleportTo", pos, val, true);
		Note("teleport " + baseSpot.name);
	}

	public static void TeleportLast()
	{
		TeleportBase(bases.Count - 1);
	}

	public static void RenameBase(int index, string name)
	{
		if (index < 0 || index >= bases.Count)
		{
			return;
		}
		bases[index].name = CleanBaseName(name);
		Note("base renamed " + bases[index].name);
	}

	public static void RepositionBase(int index)
	{
		if (player == null || index < 0 || index >= bases.Count)
		{
			Note("reposition skipped");
			return;
		}
		bases[index].pos = PlayerPos();
		Note("base repositioned " + bases[index].name);
	}

	public static void MoveBase(int from, int to)
	{
		if (from < 0 || to < 0 || from >= bases.Count || to >= bases.Count || from == to)
		{
			return;
		}
		BaseSpot baseSpot = bases[from];
		bases.RemoveAt(from);
		if (to > from)
		{
			to--;
		}
		if (to < 0)
		{
			to = 0;
		}
		if (to > bases.Count)
		{
			to = bases.Count;
		}
		bases.Insert(to, baseSpot);
		Note("base order " + baseSpot.name);
		ValheimMenu.FillBases();
	}

	public static void RemoveBase(int index)
	{
		if (index < 0 || index >= bases.Count)
		{
			return;
		}
		Note("base removed " + bases[index].name);
		bases.RemoveAt(index);
		ValheimMenu.FillBases();
	}

	public static void ClearBases()
	{
		bases.Clear();
		Note("bases cleared");
		ValheimMenu.FillBases();
	}

	private static string CleanBaseName(string name)
	{
		if (name == null)
		{
			name = "";
		}
		name = name.Replace("|", " ").Replace("\r", " ").Replace("\n", " ").Trim();
		if (name.Length == 0)
		{
			name = "Base";
		}
		if (name.Length > 32)
		{
			name = name.Substring(0, 32);
		}
		return name;
	}
}
