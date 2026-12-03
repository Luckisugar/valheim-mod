using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
// Valheiman.Api is read-only. Rolls write through LootRoller and the gear envelope, not Grant or rune Apply.
public static partial class ValheimMod
{
	public class PovEntry
	{
		public object item;

		public string title;

		public string rarity;
	}

	public class PovPick
	{
		public string id;

		public string title;
	}

	public class PovBuff
	{
		public int index;

		public string title;
	}

	public class ServerLine
	{
		public string name;

		public string role;
	}

	private static int povOn = -1;

	private static int povXpDepth;

	private static float lastHealthSet = -1f;

	private static float lastStaminaSet = -1f;

	private static float lastEitrSet = -1f;

	private static float addedHealth;

	private static float addedStamina;

	private static float addedEitr;

	private static float holdHealth = -999f;

	private static float holdStamina = -999f;

	private static float holdEitr = -999f;

	private static readonly int[] povStatId = new int[]
	{
		170, 171, 560, 246, 247, 248, 0, 1, 2, 3, 4, 5, 110, 111, 127, 25, 113, 114, 115, 116, 142, 567
	};

	private static readonly float[] povStatAdd = new float[]
	{
		0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f
	};

	private static object povStatSet;

	public static bool PovOn()
	{
		if (povOn < 0)
		{
			povOn = (Quiet("Valheiman.Api.Pov") != null) ? 1 : 0;
		}
		return povOn == 1;
	}

	private static void PatchPov(Harmony harmony)
	{
		try
		{
			Type character = FindType("Character");
			Type person = FindType("Player");
			Hook(harmony, character, "UseEitr", "SkipOwnEitr", null, null);
			Hook(harmony, character, "HaveEitr", "HaveOwnEitr", null, null);
			Hook(harmony, character, "TryUseEitr", "HaveOwnEitr", null, null);
			Hook(harmony, person, "UseEitr", "SkipOwnEitr", null, null);
			Hook(harmony, person, "HaveEitr", "HaveOwnEitr", null, null);
			Hook(harmony, FindType("SEMan"), "ModifyEitrRegen", null, "ScaleEitrRegen", null);
			Hook(harmony, FindType("ZNet"), "GetOtherPublicPlayers", null, "ShowAllPlayers", null);
			PatchPovXp(harmony, Quiet("PassiveTree.Progress"), 6);
			PatchPovXp(harmony, Quiet("PassiveTree.CraftProgress"), 3);
			Hook(harmony, Quiet("PassiveTree.StatSet"), "Get", null, "PovStatGet", null);
		}
		catch (Exception ex)
		{
			Log("pov patches: " + ex.Message);
		}
	}

	private static void PatchPovXp(Harmony harmony, Type type, int count)
	{
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < methods.Length; i++)
		{
			if (methods[i].Name != "AddXp")
			{
				continue;
			}
			ParameterInfo[] parameters = methods[i].GetParameters();
			if (parameters.Length != count || parameters[0].ParameterType != typeof(float))
			{
				continue;
			}
			HarmonyMethod scaleXp = HM("ScalePovXp");
			HarmonyMethod endXp = HM("EndPovXp");
			if (scaleXp != null && endXp != null)
			{
				harmony.Patch(methods[i], scaleXp, null, null, endXp, null);
			}
			Log("patch " + type.Name + ".AddXp");
		}
	}

	public static bool SkipOwnEitr(object __instance)
	{
		if (!master || !eitr || player == null || __instance == null)
		{
			return true;
		}
		return !object.ReferenceEquals(__instance, player);
	}

	public static bool HaveOwnEitr(object __instance, ref bool __result)
	{
		if (!master || !eitr || player == null || __instance == null)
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

	public static void ScaleEitrRegen(object __instance, ref float __0)
	{
		if (!master || player == null || Math.Abs(eitrRegen - 1f) < 0.001f)
		{
			return;
		}
		Component seman = __instance as Component;
		Component body = player as Component;
		if (seman == null || body == null || seman.gameObject != body.gameObject)
		{
			return;
		}
		__0 *= eitrRegen;
	}

	public static void ScalePovXp(object __instance, ref float __0)
	{
		if (!LocalProgress(__instance))
		{
			return;
		}
		if (povXpDepth == 0 && master && Math.Abs(skillMul - 1f) > 0.001f)
		{
			__0 *= skillMul;
		}
		povXpDepth++;
	}

	public static void EndPovXp(object __instance)
	{
		if (!LocalProgress(__instance))
		{
			return;
		}
		if (povXpDepth > 0)
		{
			povXpDepth--;
		}
	}

	private static bool LocalProgress(object progress)
	{
		if (progress == null || player == null)
		{
			return false;
		}
		object who = FieldGet(progress, "player");
		if (who == null)
		{
			object owner = FieldGet(progress, "owner");
			who = (owner == null) ? null : FieldGet(owner, "player");
		}
		return object.ReferenceEquals(who, player);
	}

	public static void ShowAllPlayers(object __0)
	{
		try
		{
			if (!master || !mapPlayers || player == null)
			{
				return;
			}
			IList dest = __0 as IList;
			if (dest == null)
			{
				return;
			}
			object znet = Instance("ZNet");
			IList src = (znet == null) ? null : (FieldGet(znet, "m_players") as IList);
			if (src == null)
			{
				return;
			}
			Dictionary<string, Vector3> live = LivePlayers();
			string mine = Call(player, "GetPlayerName") as string;
			HashSet<string> seen = new HashSet<string>();
			for (int i = 0; i < dest.Count; i++)
			{
				string have = FieldGet(dest[i], "m_name") as string;
				if (have != null)
				{
					seen.Add(have);
				}
			}
			for (int j = 0; j < src.Count; j++)
			{
				object info = src[j];
				if (info == null)
				{
					continue;
				}
				string name = FieldGet(info, "m_name") as string;
				if (name == null || name.Length == 0 || seen.Contains(name))
				{
					continue;
				}
				if (mine != null && name == mine)
				{
					continue;
				}
				Vector3 pos = Vector3.zero;
				object raw = FieldGet(info, "m_position");
				if (raw is Vector3)
				{
					pos = (Vector3)raw;
				}
				Vector3 found;
				if (pos.magnitude < 1f && live.TryGetValue(name, out found))
				{
					pos = found;
				}
				if (pos.magnitude < 1f)
				{
					continue;
				}
				FieldSet(info, "m_position", pos);
				FieldSet(info, "m_publicPosition", true);
				object check = FieldGet(info, "m_position");
				if (!(check is Vector3) || ((Vector3)check).magnitude < 1f)
				{
					continue;
				}
				dest.Add(info);
				seen.Add(name);
			}
		}
		catch (Exception ex)
		{
			Log("map players: " + ex.Message);
		}
	}

	private static Dictionary<string, Vector3> LivePlayers()
	{
		Dictionary<string, Vector3> map = new Dictionary<string, Vector3>();
		object list = StaticField(FindType("Player"), "s_players");
		IList players = list as IList;
		if (players == null)
		{
			return map;
		}
		for (int i = 0; i < players.Count; i++)
		{
			object body = players[i];
			if (body == null || object.ReferenceEquals(body, player))
			{
				continue;
			}
			string name = Call(body, "GetPlayerName") as string;
			if (name == null || name.Length == 0 || map.ContainsKey(name))
			{
				continue;
			}
			object transform = body.GetType().GetProperty("transform").GetValue(body, null);
			object raw = transform.GetType().GetProperty("position").GetValue(transform, null);
			if (raw is Vector3)
			{
				map[name] = (Vector3)raw;
			}
		}
		return map;
	}

	private static void FieldSet(object target, string name, object value)
	{
		if (target == null)
		{
			return;
		}
		FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null)
		{
			field.SetValue(target, value);
		}
	}

	private static void ApplyExtraPools()
	{
		if (player == null)
		{
			return;
		}
		float healthCap = (master && healthSafe) ? HealthCap : -1f;
		BumpPool("GetMaxHealth", "SetMaxHealth", master ? extraHealth : 0f, healthCap, "health", ref addedHealth, ref lastHealthSet, ref holdHealth);
		BumpPool("GetMaxEitr", "SetMaxEitr", master ? extraEitr : 0f, -1f, "eitr", ref addedEitr, ref lastEitrSet, ref holdEitr);
	}

	private static void BumpPool(string get, string set, float extra, float cap, string label, ref float added, ref float lastSet, ref float held)
	{
		object curObj = Call(player, get);
		if (!(curObj is float))
		{
			return;
		}
		float current = (float)curObj;
		if (held > -900f && Math.Abs(extra - held) < 0.01f && lastSet >= 0f && Math.Abs(current - lastSet) < 0.5f)
		{
			return;
		}
		float vanilla = current;
		if (lastSet >= 0f && Math.Abs(current - lastSet) < 0.5f)
		{
			vanilla = current - added;
		}
		if (vanilla < 1f)
		{
			vanilla = 1f;
		}
		float next = vanilla + extra;
		if (cap > 0f && next > cap)
		{
			next = cap;
		}
		float after = current;
		if (Math.Abs(next - current) > 0.05f)
		{
			Call(player, set, next, false);
			object again = Call(player, get);
			if (again is float)
			{
				after = (float)again;
			}
		}
		if (Math.Abs(after - next) > 1f)
		{
			lastSet = after;
			added = 0f;
			if (label.Length > 0 && Math.Abs(extra - held) > 0.5f)
			{
				held = extra;
				Note(label + " held at " + after.ToString("0"));
			}
			return;
		}
		held = -999f;
		lastSet = after;
		added = after - vanilla;
		if (added < 0f)
		{
			added = 0f;
		}
	}

	public static List<ServerLine> ServerLines()
	{
		List<ServerLine> lines = new List<ServerLine>();
		try
		{
			object znet = Instance("ZNet");
			if (znet == null)
			{
				return lines;
			}
			IList src = FieldGet(znet, "m_players") as IList;
			if (src == null)
			{
				return lines;
			}
			string mine = (player == null) ? null : (Call(player, "GetPlayerName") as string);
			string host = ServerHost(znet);
			List<string> admins = AdminIds(znet);
			for (int i = 0; i < src.Count; i++)
			{
				object info = src[i];
				if (info == null)
				{
					continue;
				}
				string name = FieldGet(info, "m_name") as string;
				if (name == null || name.Length == 0)
				{
					continue;
				}
				string id = UserId(info);
				bool admin = IdListed(admins, id) || IdListed(admins, name) || AsBool(Call(znet, "IsAdmin", id)) || AsBool(Call(znet, "IsAdmin", name));
				if (!admin)
				{
					object user = FieldGet(info, "m_userInfo");
					object pid = (user == null) ? null : FieldGet(user, "m_id");
					admin = AsBool(Call(znet, "PlayerIsAdmin", pid));
				}
				string role = "";
				if (mine != null && name == mine)
				{
					role = "you";
				}
				if (host != null && host.Length > 0 && name == host)
				{
					role = (role.Length == 0) ? "host" : role + ", host";
				}
				if (admin)
				{
					role = (role.Length == 0) ? "admin" : role + ", admin";
				}
				ServerLine line = new ServerLine();
				line.name = name;
				line.role = role;
				lines.Add(line);
			}
		}
		catch (Exception ex)
		{
			Log("server list: " + ex.Message);
		}
		return lines;
	}

	public static string ServerTitle()
	{
		object znet = Instance("ZNet");
		if (znet == null)
		{
			return "Not connected";
		}
		if (AsBool(Call(znet, "IsCurrentServerDedicated")))
		{
			return "Dedicated server";
		}
		if (AsBool(Call(znet, "IsServer")))
		{
			return "You are hosting";
		}
		return "Connected";
	}

	private static string ServerHost(object znet)
	{
		object peer = Call(znet, "GetServerPeer");
		if (peer == null)
		{
			return "";
		}
		string name = FieldGet(peer, "m_playerName") as string;
		return (name == null) ? "" : name;
	}

	private static List<string> AdminIds(object znet)
	{
		List<string> ids = new List<string>();
		IList list = Call(znet, "GetAdminList") as IList;
		if (list == null)
		{
			return ids;
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
			{
				ids.Add(list[i].ToString());
			}
		}
		return ids;
	}

	private static bool IdListed(List<string> ids, string id)
	{
		if (id == null || id.Length == 0)
		{
			return false;
		}
		for (int i = 0; i < ids.Count; i++)
		{
			if (ids[i] == id)
			{
				return true;
			}
		}
		return false;
	}

	private static string UserId(object info)
	{
		object user = FieldGet(info, "m_userInfo");
		object id = (user == null) ? null : FieldGet(user, "m_id");
		return (id == null) ? "" : id.ToString();
	}

	public static List<PovEntry> PovEntries()
	{
		List<PovEntry> rows = new List<PovEntry>();
		if (player == null || !PovOn())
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
			object item = items[i];
			if (item == null || !PovGear(item))
			{
				continue;
			}
			PovEntry entry = new PovEntry();
			entry.item = item;
			entry.rarity = PovRarity(item);
			entry.title = PovTitle(item, entry.rarity);
			rows.Add(entry);
		}
		return rows;
	}

	private static bool PovGear(object item)
	{
		// Sockets.CanHave hides rings, belts, trinkets, and jewels. Those still roll.
		// Clearing pt.gear used to drop them out of the list.
		if (AsBool(InvokeStatic(Quiet("PassiveTree.Rarity"), "CanHave", item)))
		{
			return true;
		}
		IDictionary data = FieldGet(item, "m_customData") as IDictionary;
		return data != null && data.Contains("pt.gear");
	}

	public static string PovTitle(object item, string rarity)
	{
		object shared = FieldGet(item, "m_shared");
		string token = (shared == null) ? null : (FieldGet(shared, "m_name") as string);
		string name = NiceName(token, "Item");
		if (rarity == null || rarity.Length == 0 || rarity == "Common")
		{
			return name;
		}
		return rarity + " " + name;
	}

	public static string PovRarity(object item)
	{
		object rarity = InvokeStatic(Quiet("Valheiman.Api.Items"), "RarityOf", item);
		return (rarity == null) ? "Common" : rarity.ToString();
	}

	public static string PovBlurb(object item)
	{
		if (item == null)
		{
			return "";
		}
		Type items = Quiet("Valheiman.Api.Items");
		int level = 0;
		object lvl = InvokeStatic(items, "ItemLevel", item);
		if (lvl is int)
		{
			level = (int)lvl;
		}
		string text = PovRarity(item) + "  ·  item level " + level.ToString();
		if (AsBool(InvokeStatic(items, "IsCorrupted", item)))
		{
			text += "\nCorrupted";
		}
		if (!AsBool(InvokeStatic(items, "IsIdentified", item)))
		{
			text += "\nUnidentified";
		}
		text += "\n" + PovLines(InvokeStatic(items, "Implicits", item), "Implicit");
		text += PovLines(InvokeStatic(items, "Affixes", item), "Affix");
		text += PovSocketText(item);
		return text;
	}

	public static string PovSocketText(object item)
	{
		string kinds = PovKinds(item);
		string[] held = PovSigilContents(item);
		if (kinds.Length == 0 && (held == null || held.Length == 0))
		{
			return "\nNo sockets";
		}
		string text = "";
		int n = kinds.Length;
		if (held != null && held.Length > n)
		{
			n = held.Length;
		}
		for (int i = 0; i < n; i++)
		{
			char mark = (i < kinds.Length) ? kinds[i] : 'r';
			string slot = PovSocketWord(mark);
			string sigil = (held != null && i < held.Length) ? held[i] : "";
			if (sigil.Length > 0)
			{
				slot += "  ·  " + PovSigilTitle(sigil);
			}
			else
			{
				slot += "  ·  empty";
			}
			text += "\n" + (i + 1).ToString() + "  " + slot;
		}
		return text;
	}

	private static string PovLines(object listObj, string kind)
	{
		IList list = listObj as IList;
		if (list == null || list.Count == 0)
		{
			return "";
		}
		string text = "";
		for (int i = 0; i < list.Count; i++)
		{
			object row = list[i];
			if (row == null)
			{
				continue;
			}
			object body = Prop(row, "Text");
			string line = (body == null) ? "" : PovPlain(body.ToString());
			if (line.Length == 0)
			{
				continue;
			}
			object place = Prop(row, "Place");
			string where = (place == null) ? kind : place.ToString();
			text += "\n" + where + "  " + line;
		}
		return text;
	}

	public static void PovRoll(object item, string rarity, bool best)
	{
		PovRollAt(item, rarity, best, 0);
	}

	public static void PovRollAt(object item, string rarity, bool best, int level)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			if (level < 1)
			{
				level = 1;
				object lvl = InvokeStatic(Quiet("Valheiman.Api.Items"), "ItemLevel", item);
				if (lvl is int && (int)lvl > 0)
				{
					level = (int)lvl;
				}
			}
			Type kind = Quiet("PassiveTree.ItemRarity");
			object value = Enum.Parse(kind, rarity);
			object[] args = new object[] { item, level, value, 1f, new System.Random(), "", "" };
			object result = PovInvoke(Quiet("PassiveTree.Loot.LootRoller"), "Generate", args);
			string why = (args[6] is string) ? (string)args[6] : "";
			if (result is bool && !((bool)result))
			{
				Note((why.Length == 0) ? "roll refused" : why);
				return;
			}
			if (best)
			{
				PovMax(item);
			}
			Note(best ? "best " + rarity.ToLower() : rarity.ToLower() + " roll");
		}
		catch (Exception ex)
		{
			Note("roll: " + RootMessage(ex));
		}
	}

	public static void PovReforge(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			object[] args = new object[] { item, 1f, new System.Random(), "" };
			object result = PovInvoke(Quiet("PassiveTree.Loot.LootRoller"), "ReforgeMagic", args);
			string why = (args[3] is string) ? (string)args[3] : "";
			if (result is bool && !((bool)result))
			{
				Note((why.Length == 0) ? "reforge refused" : why);
				return;
			}
			Note("reforged");
		}
		catch (Exception ex)
		{
			Note("reforge: " + RootMessage(ex));
		}
	}

	public static void PovBest(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			if (!PovMax(item))
			{
				Note("nothing to raise");
				return;
			}
			Note("values raised");
		}
		catch (Exception ex)
		{
			Note("best: " + RootMessage(ex));
		}
	}

	private static bool PovMax(object item)
	{
		IList shown = InvokeStatic(Quiet("Valheiman.Api.Items"), "Affixes", item) as IList;
		object env = InvokeStatic(Quiet("PassiveTree.Loot.GearEnvelope"), "Of", item);
		IList affixes = (env == null) ? null : (FieldGet(env, "Affixes") as IList);
		if (shown == null || affixes == null || shown.Count == 0 || shown.Count != affixes.Count)
		{
			return false;
		}
		bool changed = false;
		for (int i = 0; i < shown.Count; i++)
		{
			object maxObj = Prop(shown[i], "Max");
			if (!(maxObj is float))
			{
				continue;
			}
			float max = (float)maxObj;
			IList mods = FieldGet(affixes[i], "Mods") as IList;
			if (mods == null || mods.Count != 1)
			{
				continue;
			}
			SetFloat(mods[0], "Value", max);
			changed = true;
		}
		if (changed)
		{
			Call(env, "Write", item);
		}
		return changed;
	}

	public static void PovAddSocket(object item, string kind)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			Type socks = Quiet("PassiveTree.Loot.ItemSockets");
			if (!AsBool(InvokeStatic(socks, "CanHave", item)))
			{
				Note("this item cannot take sockets");
				return;
			}
			char mark = 'r';
			string word = "runic";
			if (kind == "divine")
			{
				mark = 'd';
				word = "divine";
			}
			else if (kind == "corrupted")
			{
				mark = 'c';
				word = "corrupted";
			}
			string kinds = PovKinds(item);
			if (kinds.Length >= 4)
			{
				Note("four sockets is the cap");
				return;
			}
			PovInvoke(socks, "Write", new object[] { item, kinds + mark.ToString() });
			Note(word + " socket added");
		}
		catch (Exception ex)
		{
			Note("socket: " + RootMessage(ex));
		}
	}

	public static void PovDropSocket(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			string kinds = PovKinds(item);
			if (kinds.Length == 0)
			{
				Note("no sockets");
				return;
			}
			kinds = kinds.Substring(0, kinds.Length - 1);
			PovInvoke(Quiet("PassiveTree.Loot.ItemSockets"), "Write", new object[] { item, kinds });
			PovTrimSigils(item, kinds.Length);
			Note("last socket removed");
		}
		catch (Exception ex)
		{
			Note("socket: " + RootMessage(ex));
		}
	}

	public static void PovClearSockets(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			IDictionary data = PovData(item);
			if (data != null)
			{
				if (data.Contains("pt.sockets"))
				{
					data.Remove("pt.sockets");
				}
				if (data.Contains("pt.sigils"))
				{
					data.Remove("pt.sigils");
				}
			}
			Note("sockets cleared");
		}
		catch (Exception ex)
		{
			Note("sockets: " + RootMessage(ex));
		}
	}

	public static void PovSetLevel(object item, int level)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			if (level < 1)
			{
				level = 1;
			}
			if (level > 100)
			{
				level = 100;
			}
			object env = InvokeStatic(Quiet("PassiveTree.Loot.GearEnvelope"), "Of", item);
			if (env == null)
			{
				Note("roll the item first");
				return;
			}
			FieldInfo field = env.GetType().GetField("ItemLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field == null)
			{
				Note("level field missing");
				return;
			}
			field.SetValue(env, level);
			Call(env, "Write", item);
			Note("item level " + level.ToString());
		}
		catch (Exception ex)
		{
			Note("level: " + RootMessage(ex));
		}
	}

	public static List<PovPick> PovSigilPicks()
	{
		List<PovPick> rows = new List<PovPick>();
		try
		{
			Type socks = Quiet("PassiveTree.Loot.ItemSockets");
			Array list = StaticField(socks, "Sigils") as Array;
			if (list == null)
			{
				return rows;
			}
			for (int i = 0; i < list.Length; i++)
			{
				object row = list.GetValue(i);
				if (row == null)
				{
					continue;
				}
				string id = FieldGet(row, "Id") as string;
				if (id == null || id.Length == 0)
				{
					continue;
				}
				PovPick pick = new PovPick();
				pick.id = id;
				pick.title = PovSigilTitle(id);
				rows.Add(pick);
			}
		}
		catch (Exception ex)
		{
			Log("sigils: " + ex.Message);
		}
		return rows;
	}

	public static void PovInsertSigil(object item, string id)
	{
		try
		{
			if (!ReadyPov(item) || id == null || id.Length == 0)
			{
				return;
			}
			Type socks = Quiet("PassiveTree.Loot.ItemSockets");
			if (!AsBool(InvokeStatic(socks, "CanInsert", item, id)))
			{
				Note("no free socket that fits " + PovSigilTitle(id));
				return;
			}
			PovInvoke(socks, "Insert", new object[] { item, id });
			Note("sigil set");
		}
		catch (Exception ex)
		{
			Note("sigil: " + RootMessage(ex));
		}
	}

	public static void PovClearSigils(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			IDictionary data = PovData(item);
			if (data != null && data.Contains("pt.sigils"))
			{
				data.Remove("pt.sigils");
			}
			Note("sigils cleared");
		}
		catch (Exception ex)
		{
			Note("sigils: " + RootMessage(ex));
		}
	}

	public static List<PovPick> PovJewelPicks()
	{
		List<PovPick> rows = new List<PovPick>();
		try
		{
			Array list = StaticField(Quiet("PassiveTree.Jewels"), "All") as Array;
			if (list == null)
			{
				return rows;
			}
			for (int i = 0; i < list.Length; i++)
			{
				object row = list.GetValue(i);
				if (row == null)
				{
					continue;
				}
				string id = FieldGet(row, "Id") as string;
				string name = FieldGet(row, "Name") as string;
				if (id == null || id.Length == 0)
				{
					continue;
				}
				PovPick pick = new PovPick();
				pick.id = id;
				pick.title = (name != null && name.Length > 0) ? name : id;
				rows.Add(pick);
			}
		}
		catch (Exception ex)
		{
			Log("jewels: " + ex.Message);
		}
		return rows;
	}

	public static void PovGiveJewel(string id)
	{
		try
		{
			if (player == null || !PovOn() || id == null)
			{
				Note("jewel skipped");
				return;
			}
			Type jewels = Quiet("PassiveTree.Jewels");
			Array list = StaticField(jewels, "All") as Array;
			if (list == null)
			{
				Note("no jewel list");
				return;
			}
			object kind = null;
			for (int i = 0; i < list.Length; i++)
			{
				object row = list.GetValue(i);
				string rowId = (row == null) ? null : (FieldGet(row, "Id") as string);
				if (rowId == id)
				{
					kind = row;
					break;
				}
			}
			if (kind == null)
			{
				Note("jewel missing");
				return;
			}
			object gem = PovInvoke(jewels, "Blank", new object[] { kind });
			if (gem == null)
			{
				Note("jewel blank failed");
				return;
			}
			PovInvoke(jewels, "Give", new object[] { player, gem });
			Note("jewel added to the bag");
		}
		catch (Exception ex)
		{
			Note("jewel: " + RootMessage(ex));
		}
	}

	public static void PovGiveJewels()
	{
		try
		{
			if (player == null || !PovOn())
			{
				Note("jewel skipped");
				return;
			}
			PovInvoke(Quiet("PassiveTree.Jewels"), "SpawnAll", new object[] { player });
			Note("jewels added to the bag");
		}
		catch (Exception ex)
		{
			Note("jewels: " + RootMessage(ex));
		}
	}

	public static List<PovPick> PovAffixPicks()
	{
		List<PovPick> rows = new List<PovPick>();
		try
		{
			IDictionary map = StaticField(Quiet("PassiveTree.LootAffixes"), "defs") as IDictionary;
			if (map == null)
			{
				return rows;
			}
			foreach (DictionaryEntry entry in map)
			{
				string id = entry.Key as string;
				if (id == null || id.Length == 0)
				{
					continue;
				}
				PovPick pick = new PovPick();
				pick.id = id;
				pick.title = PovLabel(entry.Value, id);
				rows.Add(pick);
			}
			rows.Sort(delegate(PovPick a, PovPick b)
			{
				return string.Compare(a.title, b.title, StringComparison.OrdinalIgnoreCase);
			});
		}
		catch (Exception ex)
		{
			Log("affixes: " + ex.Message);
		}
		return rows;
	}

	public static List<PovBuff> PovBuffs(object item)
	{
		List<PovBuff> rows = new List<PovBuff>();
		try
		{
			IList affixes = PovAffixList(item);
			if (affixes == null)
			{
				return rows;
			}
			IList shown = InvokeStatic(Quiet("Valheiman.Api.Items"), "Affixes", item) as IList;
			int shownAt = 0;
			PovBuffRows(rows, affixes, shown, ref shownAt, "Prefix");
			PovBuffRows(rows, affixes, shown, ref shownAt, "Suffix");
			PovBuffRows(rows, affixes, shown, ref shownAt, null);
		}
		catch (Exception ex)
		{
			Log("buffs: " + ex.Message);
		}
		return rows;
	}

	private static void PovBuffRows(List<PovBuff> rows, IList affixes, IList shown, ref int shownAt, string place)
	{
		for (int i = 0; i < affixes.Count; i++)
		{
			if (affixes[i] == null)
			{
				continue;
			}
			string where = "";
			object spot = FieldGet(affixes[i], "Place");
			if (spot != null)
			{
				where = spot.ToString();
			}
			bool named = where == "Prefix" || where == "Suffix";
			if (place == null)
			{
				if (named)
				{
					continue;
				}
			}
			else if (where != place)
			{
				continue;
			}
			PovBuff row = new PovBuff();
			row.index = i;
			string text = "";
			if (place != null && shown != null && shownAt < shown.Count)
			{
				object body = Prop(shown[shownAt], "Text");
				string line = (body == null) ? "" : PovPlain(body.ToString());
				if (line.Length > 0)
				{
					text = where + "  " + line;
				}
				shownAt++;
			}
			if (text.Length == 0)
			{
				string id = FieldGet(affixes[i], "Def") as string;
				text = (id == null || id.Length == 0) ? "Property" : id;
				if (where.Length > 0)
				{
					text = where + "  " + text;
				}
			}
			row.title = text;
			rows.Add(row);
		}
	}

	public static List<PovPick> PovImplicits(object item)
	{
		List<PovPick> rows = new List<PovPick>();
		try
		{
			IList list = InvokeStatic(Quiet("Valheiman.Api.Items"), "Implicits", item) as IList;
			if (list == null)
			{
				return rows;
			}
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i] == null)
				{
					continue;
				}
				string id = Prop(list[i], "Id") as string;
				if (id == null || id.Length == 0)
				{
					continue;
				}
				object body = Prop(list[i], "Text");
				string line = (body == null) ? id : PovPlain(body.ToString());
				PovPick pick = new PovPick();
				pick.id = id;
				pick.title = "Implicit  " + line;
				rows.Add(pick);
			}
		}
		catch (Exception ex)
		{
			Log("implicits: " + ex.Message);
		}
		return rows;
	}

	public static void PovSetImplicit(object item, string id, float number)
	{
		try
		{
			if (!ReadyPov(item) || id == null || id.Length == 0 || !PovSane(number))
			{
				return;
			}
			int value = (int)Math.Round(number);
			IDictionary data = PovData(item);
			if (data == null)
			{
				data = new Dictionary<string, string>();
				FieldInfo field = item.GetType().GetField("m_customData", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field == null)
				{
					Note("this item has no data");
					return;
				}
				field.SetValue(item, data);
			}
			Dictionary<string, int> values = new Dictionary<string, int>();
			string raw = data.Contains("pt.implicit") ? (data["pt.implicit"] as string) : null;
			if (raw != null && raw.Length > 0)
			{
				string[] parts = raw.Split(new char[] { ',' });
				for (int i = 0; i < parts.Length; i++)
				{
					int cut = parts[i].IndexOf(':');
					int held;
					if (cut > 0 && int.TryParse(parts[i].Substring(cut + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out held))
					{
						values[parts[i].Substring(0, cut)] = held;
					}
				}
			}
			values[id] = value;
			string joined = "";
			foreach (KeyValuePair<string, int> pair in values)
			{
				if (joined.Length > 0)
				{
					joined += ",";
				}
				joined += pair.Key + ":" + pair.Value.ToString(CultureInfo.InvariantCulture);
			}
			data["pt.implicit"] = joined;
			PovWidenImplicit(item, id, value);
			Note("implicit set");
		}
		catch (Exception ex)
		{
			Note("implicit: " + RootMessage(ex));
		}
	}

	private static void PovWidenImplicit(object item, string id, int value)
	{
		Type impl = Quiet("PassiveTree.Implicits");
		if (impl == null)
		{
			return;
		}
		PovInvoke(impl, "Has", new object[] { item });
		FieldInfo field = impl.GetField("bases", BindingFlags.Static | BindingFlags.NonPublic);
		IDictionary bases = (field == null) ? null : (field.GetValue(null) as IDictionary);
		string key = PovInvoke(impl, "KeyOf", new object[] { item }) as string;
		if (bases == null || key == null || !bases.Contains(key))
		{
			return;
		}
		IList specs = bases[key] as IList;
		if (specs == null)
		{
			return;
		}
		for (int i = 0; i < specs.Count; i++)
		{
			object spec = specs[i];
			if (spec == null)
			{
				continue;
			}
			object def = FieldGet(spec, "Item1");
			string have = (def == null) ? null : (FieldGet(def, "Id") as string);
			if (have != id)
			{
				continue;
			}
			int min = Convert.ToInt32(FieldGet(spec, "Item2"));
			int max = Convert.ToInt32(FieldGet(spec, "Item3"));
			int nextMin = (value < min) ? value : min;
			int nextMax = (value > max) ? value : max;
			if (nextMin == min && nextMax == max)
			{
				return;
			}
			specs[i] = Activator.CreateInstance(spec.GetType(), new object[] { def, nextMin, nextMax });
			return;
		}
	}

	public static void PovSetBuff(object item, int index, float number)
	{
		try
		{
			if (!ReadyPov(item) || !PovSane(number))
			{
				return;
			}
			object env = PovEnvelope(item);
			IList affixes = (env == null) ? null : (FieldGet(env, "Affixes") as IList);
			if (affixes == null || index < 0 || index >= affixes.Count)
			{
				Note("that property is gone");
				return;
			}
			IList mods = FieldGet(affixes[index], "Mods") as IList;
			if (mods == null || mods.Count == 0)
			{
				Note("that property has no number");
				return;
			}
			for (int i = 0; i < mods.Count; i++)
			{
				PovWriteMod(mods[i], number);
			}
			Call(env, "Write", item);
			Note("value set");
		}
		catch (Exception ex)
		{
			Note("buff: " + RootMessage(ex));
		}
	}

	public static void PovDropBuff(object item, int index)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			object env = PovEnvelope(item);
			IList affixes = (env == null) ? null : (FieldGet(env, "Affixes") as IList);
			if (affixes == null || index < 0 || index >= affixes.Count)
			{
				Note("that property is gone");
				return;
			}
			affixes.RemoveAt(index);
			Call(env, "Write", item);
			Note("property removed");
		}
		catch (Exception ex)
		{
			Note("buff: " + RootMessage(ex));
		}
	}

	public static void PovWriteBuff(object item, string id, float number)
	{
		try
		{
			if (!ReadyPov(item) || id == null || id.Length == 0 || !PovSane(number))
			{
				return;
			}
			if (id == "buff.thorns")
			{
				id = "tree.thorns.c";
			}
			object env = PovEnvelope(item);
			if (env == null)
			{
				Note("roll a rarity first");
				return;
			}
			IList affixes = FieldGet(env, "Affixes") as IList;
			if (affixes == null)
			{
				Note("no property list");
				return;
			}
			for (int i = 0; i < affixes.Count; i++)
			{
				string have = (affixes[i] == null) ? null : (FieldGet(affixes[i], "Def") as string);
				if (have == id)
				{
					PovSetBuff(item, i, number);
					return;
				}
			}
			if (affixes.Count >= 16)
			{
				Note("sixteen buffs is the cap");
				return;
			}
			object def = PovAffixDef(id);
			if (def == null)
			{
				Note("that buff is not in this version");
				return;
			}
			object affix = PovMakeAffix(def, number);
			if (affix == null)
			{
				Note("could not build that buff");
				return;
			}
			affixes.Add(affix);
			Call(env, "Write", item);
			Note("buff added");
		}
		catch (Exception ex)
		{
			Note("buff: " + RootMessage(ex));
		}
	}

	public static List<PovPick> PovBuffPicks()
	{
		List<PovPick> rows = new List<PovPick>();
		try
		{
			Type catalog = Quiet("PassiveTree.Loot.LootCatalog");
			PovInvoke(catalog, "Ensure", new object[0]);
			IList list = StaticField(catalog, "Affixes") as IList;
			if (list == null)
			{
				return rows;
			}
			for (int i = 0; i < list.Count; i++)
			{
				object def = list[i];
				string id = (def == null) ? null : (FieldGet(def, "Id") as string);
				if (id == null || id.Length == 0 || id.StartsWith("tree."))
				{
					continue;
				}
				string text = FieldGet(def, "Text") as string;
				PovPick pick = new PovPick();
				pick.id = id;
				pick.title = PovBuffTitle(text, id);
				rows.Add(pick);
			}
			rows.Sort(delegate(PovPick a, PovPick b)
			{
				return string.Compare(a.title, b.title, StringComparison.OrdinalIgnoreCase);
			});
		}
		catch (Exception ex)
		{
			Log("buff list: " + ex.Message);
		}
		return rows;
	}

	private static object PovEnvelope(object item)
	{
		return InvokeStatic(Quiet("PassiveTree.Loot.GearEnvelope"), "Of", item);
	}

	private static IList PovAffixList(object item)
	{
		object env = PovEnvelope(item);
		return (env == null) ? null : (FieldGet(env, "Affixes") as IList);
	}

	private static object PovAffixDef(string id)
	{
		Type catalog = Quiet("PassiveTree.Loot.LootCatalog");
		PovInvoke(catalog, "Ensure", new object[0]);
		return PovInvoke(catalog, "Find", new object[] { id });
	}

	private static object PovMakeAffix(object def, float number)
	{
		Type envType = Quiet("PassiveTree.Loot.GearEnvelope");
		if (envType == null)
		{
			return null;
		}
		Type affixType = envType.GetNestedType("Affix");
		Type rawType = envType.GetNestedType("RawMod");
		if (affixType == null || rawType == null)
		{
			return null;
		}
		object affix = Activator.CreateInstance(affixType);
		PovSet(affix, "Def", FieldGet(def, "Id"));
		PovSet(affix, "Rev", FieldGet(def, "Rev"));
		PovSet(affix, "Tier", "T1");
		PovSet(affix, "Place", FieldGet(def, "Place"));
		PovSet(affix, "Target", FieldGet(def, "Target"));
		IList templates = FieldGet(def, "Mods") as IList;
		if (templates == null || templates.Count == 0)
		{
			return null;
		}
		IList mods = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(new Type[] { rawType }));
		for (int i = 0; i < templates.Count; i++)
		{
			object template = templates[i];
			if (template == null)
			{
				continue;
			}
			object raw = Activator.CreateInstance(rawType);
			object stat = FieldGet(template, "Stat");
			object form = FieldGet(template, "Form");
			if (stat == null || form == null)
			{
				continue;
			}
			float scale = 1f;
			object scaleObj = FieldGet(template, "Scale");
			if (scaleObj is float && (float)scaleObj != 0f)
			{
				scale = (float)scaleObj;
			}
			PovSet(raw, "Stat", Convert.ToInt32(stat));
			PovSet(raw, "Form", Convert.ToInt32(form));
			PovSet(raw, "Rolled", number);
			PovSet(raw, "Value", number * scale);
			Array overs = FieldGet(template, "Overs") as Array;
			if (overs != null && overs.Length > 0)
			{
				int[] copy = new int[overs.Length];
				for (int s = 0; s < overs.Length; s++)
				{
					copy[s] = Convert.ToInt32(overs.GetValue(s));
				}
				PovSet(raw, "Overs", copy);
			}
			mods.Add(raw);
		}
		if (mods.Count == 0)
		{
			return null;
		}
		PovSet(affix, "Mods", mods);
		return affix;
	}

	private static void PovWriteMod(object mod, float number)
	{
		float rolled = GetFloat(mod, "Rolled");
		float value = GetFloat(mod, "Value");
		float scale = (rolled != 0f) ? (value / rolled) : 1f;
		SetFloat(mod, "Rolled", number);
		SetFloat(mod, "Value", number * scale);
	}

	private static bool PovSane(float number)
	{
		if (float.IsNaN(number) || float.IsInfinity(number) || number > 1000000f || number < -1000000f)
		{
			Note("keep the number between -1000000 and 1000000");
			return false;
		}
		return true;
	}

	private static void PovSet(object target, string name, object value)
	{
		if (target == null)
		{
			return;
		}
		FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null)
		{
			field.SetValue(target, value);
		}
	}

	private static string PovBuffTitle(string text, string id)
	{
		if (text == null || text.Length == 0)
		{
			return id;
		}
		return PovPlain(text.Replace("{0}", "n"));
	}

	private static string PovPlain(string text)
	{
		if (text == null || text.IndexOf('<') < 0)
		{
			return (text == null) ? "" : text;
		}
		StringBuilder plain = new StringBuilder();
		bool tag = false;
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			if (c == '<')
			{
				tag = true;
			}
			else if (c == '>')
			{
				tag = false;
			}
			else if (!tag)
			{
				plain.Append(c);
			}
		}
		return plain.ToString();
	}

	public static void PovRandomBuff(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			object env = PovEnvelope(item);
			if (env == null)
			{
				Note("roll a rarity first");
				return;
			}
			IList affixes = FieldGet(env, "Affixes") as IList;
			if (affixes == null)
			{
				Note("no property list");
				return;
			}
			if (affixes.Count >= 16)
			{
				Note("sixteen buffs is the cap");
				return;
			}
			Type catalog = Quiet("PassiveTree.Loot.LootCatalog");
			PovInvoke(catalog, "Ensure", new object[0]);
			IList defs = StaticField(catalog, "Affixes") as IList;
			object tags = InvokeStatic(Quiet("PassiveTree.Loot.ItemTags"), "Of", item);
			int level = 1;
			object lvl = FieldGet(env, "ItemLevel");
			if (lvl is int && (int)lvl > 0)
			{
				level = (int)lvl;
			}
			List<string> have = new List<string>();
			List<string> groups = new List<string>();
			for (int i = 0; i < affixes.Count; i++)
			{
				if (affixes[i] == null)
				{
					continue;
				}
				string id = FieldGet(affixes[i], "Def") as string;
				if (id != null && id.Length > 0)
				{
					have.Add(id);
				}
				object definition = Prop(affixes[i], "Definition");
				string group = (definition == null) ? null : (FieldGet(definition, "Group") as string);
				if (group != null && group.Length > 0)
				{
					groups.Add(group);
				}
			}
			List<object> fits = new List<object>();
			float total = 0f;
			if (defs != null)
			{
				for (int d = 0; d < defs.Count; d++)
				{
					object def = defs[d];
					if (def == null)
					{
						continue;
					}
					string id = FieldGet(def, "Id") as string;
					if (id == null || id.Length == 0 || id.StartsWith("tree.") || IdListed(have, id))
					{
						continue;
					}
					string group = FieldGet(def, "Group") as string;
					if (group != null && group.Length > 0 && IdListed(groups, group))
					{
						continue;
					}
					float weight = GetFloat(def, "Weight");
					if (weight <= 0f || !AsBool(Call(def, "Fits", tags, level)))
					{
						continue;
					}
					fits.Add(def);
					total += weight;
				}
			}
			if (fits.Count == 0 || total <= 0f)
			{
				Note("no buff fits this item");
				return;
			}
			System.Random rng = new System.Random();
			double roll = rng.NextDouble() * total;
			object picked = fits[fits.Count - 1];
			for (int p = 0; p < fits.Count; p++)
			{
				roll -= GetFloat(fits[p], "Weight");
				if (roll < 0.0)
				{
					picked = fits[p];
					break;
				}
			}
			Type roller = Quiet("PassiveTree.Loot.LootRoller");
			object tier = PovInvoke(roller, "PickTier", new object[] { picked, level, 1f, rng });
			if (tier == null)
			{
				Note("no buff fits this item");
				return;
			}
			object mult = PovInvoke(roller, "MultFor", new object[] { picked, tags });
			float scale = (mult is float) ? (float)mult : 1f;
			object affix = PovInvoke(roller, "Materialize", new object[] { picked, tier, rng, scale });
			if (affix == null)
			{
				Note("could not roll a buff");
				return;
			}
			affixes.Add(affix);
			Call(env, "Write", item);
			Note("buff added");
		}
		catch (Exception ex)
		{
			Note("buff: " + RootMessage(ex));
		}
	}

	public static void PovAddAffix(object item, string id)
	{
		try
		{
			if (!ReadyPov(item) || id == null || id.Length == 0)
			{
				return;
			}
			object[] args = new object[] { item, id, null, 1f, new System.Random(), "" };
			object result = PovInvoke(Quiet("PassiveTree.Loot.LootRoller"), "AddAffix", args);
			string why = (args[5] is string) ? (string)args[5] : "";
			if (result is bool && !((bool)result))
			{
				Note((why.Length == 0) ? "affix refused" : why);
				return;
			}
			Note("affix added");
		}
		catch (Exception ex)
		{
			Note("affix: " + RootMessage(ex));
		}
	}

	public static void PovClear(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			IDictionary data = FieldGet(item, "m_customData") as IDictionary;
			if (data != null && data.Contains("pt.gear"))
			{
				data.Remove("pt.gear");
			}
			Note("properties cleared");
		}
		catch (Exception ex)
		{
			Note("clear: " + RootMessage(ex));
		}
	}

	public static void PovReset(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			IDictionary data = FieldGet(item, "m_customData") as IDictionary;
			if (data == null)
			{
				Note("already plain");
				return;
			}
			string[] keys = new string[]
			{
				"pt.gear",
				"pt.loot",
				"pt.sockets",
				"pt.sigils",
				"pt.ascend",
				"pt.sealed",
				"pt.unid",
				"pt.unique.rules",
				"pt.ilvl",
				"pt.jewel.balance532"
			};
			int removed = 0;
			for (int i = 0; i < keys.Length; i++)
			{
				if (data.Contains(keys[i]))
				{
					data.Remove(keys[i]);
					removed++;
				}
			}
			Note((removed == 0) ? "already plain" : "reset to plain");
		}
		catch (Exception ex)
		{
			Note("reset: " + RootMessage(ex));
		}
	}

	public static void PovDisenchant(object item)
	{
		try
		{
			if (!ReadyPov(item))
			{
				return;
			}
			Type kind = Quiet("PassiveTree.Loot.Disenchant");
			if (!AsBool(InvokeStatic(kind, "Can", item)))
			{
				Note("only magic or better can be disenchanted");
				return;
			}
			object inventory = Call(player, "GetInventory");
			Type drop = FindType("ItemDrop");
			Type action = typeof(Action<,>).MakeGenericType(new Type[] { drop, typeof(int) });
			MethodInfo closed = typeof(ValheimMod).GetMethod("TakePovReturn").MakeGenericMethod(new Type[] { drop });
			Delegate give = Delegate.CreateDelegate(action, closed);
			object result = PovInvoke(kind, "Do", new object[] { player, inventory, item, give });
			if (result is bool && !((bool)result))
			{
				Note("disenchant refused");
				return;
			}
			Note("disenchanted");
		}
		catch (Exception ex)
		{
			Note("disenchant: " + RootMessage(ex));
		}
	}

	public static void TakePovReturn<T>(T drop, int count)
	{
		Component comp = drop as Component;
		if (comp == null || count <= 0)
		{
			return;
		}
		object data = FieldGet(comp, "m_itemData");
		object prefab = (data == null) ? null : FieldGet(data, "m_dropPrefab");
		if (prefab != null)
		{
			SupplyStack(prefab, count);
		}
	}

	private static string PovKinds(object item)
	{
		string kinds = InvokeStatic(Quiet("PassiveTree.Loot.ItemSockets"), "Kinds", item) as string;
		return (kinds == null) ? "" : kinds;
	}

	private static string[] PovSigilContents(object item)
	{
		object raw = InvokeStatic(Quiet("PassiveTree.Loot.ItemSockets"), "Contents", item);
		return raw as string[];
	}

	private static string PovSocketWord(char mark)
	{
		if (mark == 'd')
		{
			return "Divine";
		}
		if (mark == 'c')
		{
			return "Corrupted";
		}
		return "Runic";
	}

	private static string PovSigilTitle(string id)
	{
		string name = InvokeStatic(Quiet("PassiveTree.Loot.ItemSockets"), "NameOf", id) as string;
		if (name != null && name.Length > 0 && name != id)
		{
			return name;
		}
		if (id.StartsWith("PT_Sigil"))
		{
			id = id.Substring(8);
		}
		return id;
	}

	private static void PovTrimSigils(object item, int keep)
	{
		string[] held = PovSigilContents(item);
		IDictionary data = PovData(item);
		if (data == null)
		{
			return;
		}
		if (held == null || held.Length == 0 || keep <= 0)
		{
			if (data.Contains("pt.sigils"))
			{
				data.Remove("pt.sigils");
			}
			return;
		}
		if (held.Length <= keep)
		{
			return;
		}
		string joined = held[0];
		for (int i = 1; i < keep; i++)
		{
			joined += "|" + held[i];
		}
		data["pt.sigils"] = joined;
	}

	private static IDictionary PovData(object item)
	{
		return (item == null) ? null : (FieldGet(item, "m_customData") as IDictionary);
	}

	private static string PovLabel(object row, string key)
	{
		if (row != null)
		{
			string[] names = new string[] { "Name", "Title", "Id", "Label" };
			for (int i = 0; i < names.Length; i++)
			{
				object value = Prop(row, names[i]);
				if (!(value is string))
				{
					value = FieldGet(row, names[i]);
				}
				string text = value as string;
				if (text != null && text.Length > 0)
				{
					return text;
				}
			}
		}
		return key;
	}

	private static bool ReadyPov(object item)
	{
		if (player == null || item == null || !PovOn())
		{
			Note("path skipped");
			return false;
		}
		return true;
	}

	private static object PovInvoke(Type type, string name, object[] args)
	{
		if (type == null)
		{
			return null;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		for (int i = 0; i < methods.Length; i++)
		{
			if (methods[i].Name != name || methods[i].GetParameters().Length != args.Length)
			{
				continue;
			}
			return methods[i].Invoke(null, args);
		}
		return null;
	}

	public static void PovStatGet(object __instance, object __0, ref float __result)
	{
		try
		{
			if (__instance == null || __0 == null)
			{
				return;
			}
			float extra = PovExtra(Convert.ToInt32(__0));
			if (extra == 0f || !PovOwnStats(__instance))
			{
				return;
			}
			__result += extra;
		}
		catch (Exception)
		{
		}
	}

	public static void PovSetStat(int id, float shown, bool percent)
	{
		float extra = percent ? shown / 100f : shown;
		if (extra < 0f)
		{
			extra = 0f;
		}
		PovPut(id, extra);
		PovRefreshStats(id == 170 || id == 171 || id == 560);
	}

	public static void PovSetResists(float shown)
	{
		float extra = shown / 100f;
		if (extra < 0f)
		{
			extra = 0f;
		}
		PovPut(113, extra);
		PovPut(114, extra);
		PovPut(115, extra);
		PovPut(116, extra);
		PovRefreshStats(false);
	}

	public static float PovStatShown(int id, bool percent)
	{
		float extra = PovExtra(id);
		if (percent)
		{
			return extra * 100f;
		}
		return extra;
	}

	public static void ReadPovStats(string text)
	{
		for (int i = 0; i < povStatAdd.Length; i++)
		{
			povStatAdd[i] = 0f;
		}
		if (text == null || text.Length == 0)
		{
			return;
		}
		string[] rows = text.Split(';');
		for (int r = 0; r < rows.Length; r++)
		{
			int cut = rows[r].IndexOf(':');
			if (cut <= 0)
			{
				continue;
			}
			int id;
			float extra;
			if (!int.TryParse(rows[r].Substring(0, cut), out id))
			{
				continue;
			}
			if (!float.TryParse(rows[r].Substring(cut + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out extra))
			{
				continue;
			}
			if (extra < 0f)
			{
				extra = 0f;
			}
			PovPut(id, extra);
		}
	}

	public static string WritePovStats()
	{
		StringBuilder builder = new StringBuilder();
		for (int i = 0; i < povStatId.Length; i++)
		{
			if (povStatAdd[i] == 0f)
			{
				continue;
			}
			if (builder.Length > 0)
			{
				builder.Append(';');
			}
			builder.Append(povStatId[i].ToString(CultureInfo.InvariantCulture));
			builder.Append(':');
			builder.Append(povStatAdd[i].ToString("0.####", CultureInfo.InvariantCulture));
		}
		return builder.ToString();
	}

	private static void PovRefreshStats(bool shield)
	{
		try
		{
			object progress = PovProgress();
			if (progress != null)
			{
				Call(progress, "RecomputeStats");
				povStatSet = FieldGet(progress, "Stats");
			}
			if (shield)
			{
				PovFillShield();
			}
		}
		catch (Exception ex)
		{
			Note("tree stat: " + RootMessage(ex));
		}
	}

	private static void PovFillShield()
	{
		Type type = Quiet("PassiveTree.EnergyShield");
		if (type == null)
		{
			return;
		}
		MethodInfo getter = type.GetMethod("get_Max", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		FieldInfo current = type.GetField("Current", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (getter == null || current == null)
		{
			return;
		}
		object maxObj = getter.Invoke(null, null);
		object nowObj = current.GetValue(null);
		if (!(maxObj is float) || !(nowObj is float))
		{
			return;
		}
		float max = (float)maxObj;
		if ((float)nowObj < max)
		{
			current.SetValue(null, max);
		}
	}

	private static bool PovOwnStats(object set)
	{
		if (object.ReferenceEquals(set, povStatSet))
		{
			return true;
		}
		object progress = PovProgress();
		object stats = (progress == null) ? null : FieldGet(progress, "Stats");
		if (stats != null)
		{
			povStatSet = stats;
		}
		return object.ReferenceEquals(set, povStatSet);
	}

	private static float PovExtra(int id)
	{
		for (int i = 0; i < povStatId.Length; i++)
		{
			if (povStatId[i] == id)
			{
				return povStatAdd[i];
			}
		}
		return 0f;
	}

	private static void PovPut(int id, float extra)
	{
		for (int i = 0; i < povStatId.Length; i++)
		{
			if (povStatId[i] == id)
			{
				povStatAdd[i] = extra;
				return;
			}
		}
	}

	public static void PovSkillPoints(int amount)
	{
		try
		{
			if (amount < 1)
			{
				return;
			}
			if (amount > 10000)
			{
				amount = 10000;
			}
			object progress = PovProgress();
			if (progress == null)
			{
				Note("skill points skipped, open a world first");
				return;
			}
			int before = PovInt(Call(progress, "get_AvailablePoints"));
			Call(progress, "AddBonusPoints", amount);
			int after = PovInt(Call(progress, "get_AvailablePoints"));
			Note("skill points " + before.ToString() + " -> " + after.ToString());
		}
		catch (Exception ex)
		{
			Note("skill points: " + RootMessage(ex));
		}
	}

	public static void PovCraftPoints(int amount)
	{
		try
		{
			if (amount < 1)
			{
				return;
			}
			if (amount > 10000)
			{
				amount = 10000;
			}
			object progress = PovProgress();
			object craft = (progress == null) ? null : FieldGet(progress, "Craft");
			if (craft == null)
			{
				Note("craft points skipped, open a world first");
				return;
			}
			IDictionary eureka = FieldGet(craft, "eureka") as IDictionary;
			if (eureka == null)
			{
				Note("craft points skipped, eureka map missing");
				return;
			}
			int before = PovInt(Call(craft, "get_Available"));
			string key = CraftPointKey();
			int have = 0;
			if (eureka.Contains(key) && eureka[key] is int)
			{
				have = (int)eureka[key];
			}
			int next = have + amount;
			if (next > 1000000)
			{
				next = 1000000;
			}
			eureka[key] = next;
			Call(craft, "SaveNow");
			Delegate changed = FieldGet(craft, "Changed") as Delegate;
			if (changed != null)
			{
				changed.DynamicInvoke(null);
			}
			int after = PovInt(Call(craft, "get_Available"));
			Note("craft points " + before.ToString() + " -> " + after.ToString());
		}
		catch (Exception ex)
		{
			Note("craft points: " + RootMessage(ex));
		}
	}

	public static string PovPointText()
	{
		try
		{
			object progress = PovProgress();
			if (progress == null)
			{
				return "Open a world to grant points.";
			}
			int skill = PovInt(Call(progress, "get_AvailablePoints"));
			object craft = FieldGet(progress, "Craft");
			int craftPoints = (craft == null) ? 0 : PovInt(Call(craft, "get_Available"));
			return "Unspent skill " + skill.ToString() + ", craft " + craftPoints.ToString();
		}
		catch (Exception ex)
		{
			return "Points unavailable. " + RootMessage(ex);
		}
	}

	private static object PovProgress()
	{
		Type type = Quiet("PassiveTree.Progress");
		if (type == null)
		{
			return null;
		}
		MethodInfo getter = type.GetMethod("get_Current", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (getter == null)
		{
			return null;
		}
		return getter.Invoke(null, null);
	}

	// Quest-point grant is empty in this PoV build, and level points are rebuilt from XP.
	// Available craft points already include the eureka map, and that map is saved as pt.craft.eureka.v2.
	private static string CraftPointKey()
	{
		Type catalog = Quiet("PassiveTree.CraftProgressionCatalog");
		object areas = StaticField(catalog, "Areas");
		IDictionary map = areas as IDictionary;
		if (map != null)
		{
			foreach (object area in map.Values)
			{
				if (area == null)
				{
					continue;
				}
				string text = FieldGet(area, "Profession") as string;
				if (text != null && text.Length > 0 && text.IndexOf(':') < 0 && text.IndexOf(',') < 0)
				{
					return text;
				}
			}
		}
		return "gift";
	}

	private static int PovInt(object value)
	{
		if (value is int)
		{
			return (int)value;
		}
		return 0;
	}
}
