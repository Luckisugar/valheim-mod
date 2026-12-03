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
	private static string ConfigPath()
	{
		Process currentProcess = Process.GetCurrentProcess();
		string directoryName = Path.GetDirectoryName(currentProcess.MainModule.FileName);
		return Path.Combine(directoryName, "valheim-mod.cfg");
	}

	private static void LoadConfig()
	{
		EnsureKeys();
		string path = ConfigPath();
		if (!File.Exists(path))
		{
			return;
		}
		string[] array = File.ReadAllLines(path);
		foreach (string text in array)
		{
			string text2 = text.Trim();
			if (text2.Length == 0 || text2[0] == '#')
			{
				continue;
			}
			int num = text2.IndexOf('=');
			if (num <= 0)
			{
				continue;
			}
			string text3 = text2.Substring(0, num).Trim();
			string text4 = text2.Substring(num + 1).Trim();
			switch (text3)
			{
			case "master":
				master = Flag(text4);
				continue;
			case "god":
				god = Flag(text4);
				continue;
			case "godsafe":
				godSafe = Flag(text4);
				continue;
			case "stamina":
				stamina = Flag(text4);
				continue;
			case "food":
				food = Flag(text4);
				continue;
			case "nofall":
				noFall = Flag(text4);
				continue;
			case "speed":
				speed = Float(text4, speed);
				continue;
			case "fly":
				fly = Flag(text4);
				continue;
			case "flysafe":
				flySafe = Flag(text4);
				continue;
			case "carry":
				carry = Flag(text4);
				continue;
			case "carrysafe":
				carrySafe = Flag(text4);
				continue;
			case "zeroweight":
				zeroWeight = Flag(text4);
				continue;
			case "itemweight":
				itemWeight = Float(text4, itemWeight);
				if (itemWeight < 0f)
				{
					itemWeight = 0f;
				}
				if (itemWeight > 100f)
				{
					itemWeight = 100f;
				}
				continue;
			case "skill":
				skillMul = Float(text4, skillMul);
				continue;
			case "spawn":
				spawnName = text4;
				continue;
			case "spawn_amount":
				spawnAmount = (int)Float(text4, spawnAmount);
				continue;
			case "hud":
				hud = Flag(text4);
				continue;
			case "map":
				map = Flag(text4);
				continue;
			case "mapsafe":
				mapSafe = Flag(text4);
				continue;
			case "keep":
				keep = Flag(text4);
				continue;
			case "pickup":
				pickup = Flag(text4);
				continue;
			case "freebuild":
				freeBuild = Flag(text4);
				continue;
			case "eitr":
				eitr = Flag(text4);
				continue;
			case "debuff":
				debuff = Flag(text4);
				continue;
			case "damage":
				damageMul = Float(text4, damageMul);
				continue;
			case "received":
				damageRecv = Float(text4, damageRecv);
				continue;
			case "silent":
				silent = Flag(text4);
				continue;
			case "reach":
				reach = Float(text4, reach);
				continue;
			case "tool":
				tool = Flag(text4);
				continue;
			case "freecraft":
				freeCraft = Flag(text4);
				continue;
			case "station":
				ignoreStation = Flag(text4);
				continue;
			case "lessbuild":
				lessBuild = Flag(text4);
				continue;
			case "instakill":
				instakill = Flag(text4);
				continue;
			case "instakillsafe":
				instakillSafe = Flag(text4);
				continue;
			case "capdamage":
				capDamage = Flag(text4);
				continue;
			case "jumpinf":
				infiniteJump = Flag(text4);
				continue;
			case "boat":
				fastBoat = Flag(text4);
				continue;
			case "unbreakable":
				unbreakable = Flag(text4);
				continue;
			case "interact":
				ignoreInteract = Flag(text4);
				continue;
			case "skillcd":
				noSkillCd = Flag(text4);
				continue;
			case "jump":
				jumpPower = Float(text4, jumpPower);
				continue;
			case "staminaregen":
				staminaRegen = Float(text4, staminaRegen);
				continue;
			case "staminadrain":
				staminaDrain = Float(text4, staminaDrain);
				continue;
			case "extrastamina":
				extraStamina = Float(text4, extraStamina);
				continue;
			case "extrahealth":
				extraHealth = Float(text4, extraHealth);
				continue;
			case "extraeitr":
				extraEitr = Float(text4, extraEitr);
				continue;
			case "eitrregen":
				eitrRegen = Float(text4, eitrRegen);
				continue;
			case "mapplayers":
				mapPlayers = Flag(text4);
				continue;
			case "staminasafe":
				staminaSafe = Flag(text4);
				continue;
			case "healthsafe":
				healthSafe = Flag(text4);
				continue;
			case "speedsafe":
				speedSafe = Flag(text4);
				continue;
			case "glidesafe":
				glideSafe = Flag(text4);
				continue;
			case "healthregen":
				healthRegen = Float(text4, healthRegen);
				continue;
			case "pickuprange":
				pickupRange = Float(text4, pickupRange);
				continue;
			case "scroll":
				menuScroll = Float(text4, menuScroll);
				continue;
			case "espenemy":
				espEnemy = Flag(text4);
				continue;
			case "espplayer":
				espPlayer = Flag(text4);
				continue;
			case "espanimal":
				espAnimal = Flag(text4);
				continue;
			case "espdrop":
				espDrop = Flag(text4);
				continue;
			case "nullpieces":
				stripPieces = Flag(text4);
				continue;
			}
			if (text3.StartsWith("key") && text3.Length > 3)
			{
				int result;
				if (int.TryParse(text3.Substring(3), out result) && result >= 0 && result < HotkeyCount)
				{
					keys[result] = (int)Float(text4, keys[result]);
				}
				continue;
			}
			switch (text3)
			{
			case "wp":
			{
				string[] array2 = text4.Split(',');
				if (array2.Length == 3)
				{
					BaseSpot baseSpot = new BaseSpot();
					baseSpot.name = "Base " + (legacyBases.Count + 1);
					baseSpot.pos = new Vector3(Float(array2[0], 0f), Float(array2[1], 0f), Float(array2[2], 0f));
					legacyBases.Add(baseSpot);
				}
				break;
			}
			case "base":
				AddStoredBase("", text4);
				break;
			case "svbase":
			{
				int cut = text4.IndexOf('|');
				if (cut > 0)
				{
					AddStoredBase(text4.Substring(0, cut), text4.Substring(cut + 1));
				}
				break;
			}
			case "basename":
				if (text4.Length > 0)
				{
					baseName = text4;
				}
				break;
			case "recent":
				if (text4.Length > 0 && !recentSpawns.Contains(text4))
				{
					recentSpawns.Add(text4);
				}
				break;
			case "theme":
				ValheimMenu.ReadTheme(text4);
				break;
			case "outline":
				ValheimMenu.outlineOn = Flag(text4);
				break;
			case "marks":
				ValheimMenu.marksOn = Flag(text4);
				break;
			case "povstats":
				ValheimMod.ReadPovStats(text4);
				break;
			}
		}
		PreferSafe();
		for (int i = 0; i < HotkeyCount; i++)
		{
			if (i != 57 && keys[57] != 0 && keys[i] == keys[57])
			{
				keys[57] = 0;
				break;
			}
		}
		saveReady = true;
		savedDump = DumpSettings();
	}

	private static void AddStoredBase(string key, string body)
	{
		int pipe = body.IndexOf('|');
		if (pipe <= 0)
		{
			return;
		}
		string[] parts = body.Substring(0, pipe).Split(',');
		string name = body.Substring(pipe + 1).Trim();
		if (parts.Length != 3 || name.Length == 0)
		{
			return;
		}
		BaseSpot spot = new BaseSpot();
		spot.name = name;
		spot.pos = new Vector3(Float(parts[0], 0f), Float(parts[1], 0f), Float(parts[2], 0f));
		if (key == null || key.Length == 0)
		{
			legacyBases.Add(spot);
			return;
		}
		List<BaseSpot> book;
		if (!baseBooks.TryGetValue(key, out book))
		{
			book = new List<BaseSpot>();
			baseBooks[key] = book;
		}
		if (book.Count >= 24)
		{
			return;
		}
		book.Add(spot);
	}

	private static void AppendBaseLine(StringBuilder stringBuilder, string prefix, BaseSpot spot)
	{
		stringBuilder.Append(prefix).Append(spot.pos.x.ToString(CultureInfo.InvariantCulture)).Append(",")
			.Append(spot.pos.y.ToString(CultureInfo.InvariantCulture))
			.Append(",")
			.Append(spot.pos.z.ToString(CultureInfo.InvariantCulture))
			.Append("|")
			.Append(spot.name)
			.Append("\r\n");
	}

	private static void MaybeSave()
	{
		if (!saveReady)
		{
			saveReady = true;
			savedDump = DumpSettings();
			return;
		}
		saveClock += 0.05f;
		if (saveClock < 1f)
		{
			return;
		}
		saveClock = 0f;
		string text = DumpSettings();
		if (text == savedDump)
		{
			return;
		}
		savedDump = text;
		try
		{
			File.WriteAllText(ConfigPath(), text);
			Log("settings saved");
		}
		catch (Exception ex)
		{
			Log("settings: " + ex.Message);
		}
	}

	private static string DumpSettings()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("master=").Append(master ? "1" : "0").Append("\r\n");
		stringBuilder.Append("god=").Append(god ? "1" : "0").Append("\r\n");
		stringBuilder.Append("godsafe=").Append(godSafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("nofall=").Append(noFall ? "1" : "0").Append("\r\n");
		stringBuilder.Append("speed=").Append(speed.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("fly=").Append(fly ? "1" : "0").Append("\r\n");
		stringBuilder.Append("flysafe=").Append(flySafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("carry=").Append(carry ? "1" : "0").Append("\r\n");
		stringBuilder.Append("carrysafe=").Append(carrySafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("speedsafe=").Append(speedSafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("glidesafe=").Append(glideSafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("zeroweight=").Append(zeroWeight ? "1" : "0").Append("\r\n");
		stringBuilder.Append("itemweight=").Append(itemWeight.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("skill=").Append(skillMul.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("spawn=").Append(spawnName).Append("\r\n");
		stringBuilder.Append("spawn_amount=").Append(spawnAmount).Append("\r\n");
		stringBuilder.Append("hud=").Append(hud ? "1" : "0").Append("\r\n");
		stringBuilder.Append("map=").Append(map ? "1" : "0").Append("\r\n");
		stringBuilder.Append("mapsafe=").Append(mapSafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("keep=").Append(keep ? "1" : "0").Append("\r\n");
		stringBuilder.Append("pickup=").Append(pickup ? "1" : "0").Append("\r\n");
		stringBuilder.Append("freebuild=").Append(freeBuild ? "1" : "0").Append("\r\n");
		stringBuilder.Append("eitr=").Append(eitr ? "1" : "0").Append("\r\n");
		stringBuilder.Append("debuff=").Append(debuff ? "1" : "0").Append("\r\n");
		stringBuilder.Append("damage=").Append(damageMul.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("received=").Append(damageRecv.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("silent=").Append(silent ? "1" : "0").Append("\r\n");
		stringBuilder.Append("reach=").Append(reach.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("tool=").Append(tool ? "1" : "0").Append("\r\n");
		stringBuilder.Append("freecraft=").Append(freeCraft ? "1" : "0").Append("\r\n");
		stringBuilder.Append("station=").Append(ignoreStation ? "1" : "0").Append("\r\n");
		stringBuilder.Append("lessbuild=").Append(lessBuild ? "1" : "0").Append("\r\n");
		stringBuilder.Append("instakill=").Append(instakill ? "1" : "0").Append("\r\n");
		stringBuilder.Append("instakillsafe=").Append(instakillSafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("capdamage=").Append(capDamage ? "1" : "0").Append("\r\n");
		stringBuilder.Append("jumpinf=").Append(infiniteJump ? "1" : "0").Append("\r\n");
		stringBuilder.Append("boat=").Append(fastBoat ? "1" : "0").Append("\r\n");
		stringBuilder.Append("unbreakable=").Append(unbreakable ? "1" : "0").Append("\r\n");
		stringBuilder.Append("interact=").Append(ignoreInteract ? "1" : "0").Append("\r\n");
		stringBuilder.Append("skillcd=").Append(noSkillCd ? "1" : "0").Append("\r\n");
		stringBuilder.Append("jump=").Append(jumpPower.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("staminaregen=").Append(staminaRegen.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("staminadrain=").Append(staminaDrain.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("extrastamina=").Append(extraStamina.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("extrahealth=").Append(extraHealth.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("extraeitr=").Append(extraEitr.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("eitrregen=").Append(eitrRegen.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("mapplayers=").Append(mapPlayers ? "1" : "0").Append("\r\n");
		stringBuilder.Append("staminasafe=").Append(staminaSafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("healthsafe=").Append(healthSafe ? "1" : "0").Append("\r\n");
		stringBuilder.Append("healthregen=").Append(healthRegen.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("pickuprange=").Append(pickupRange.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("scroll=").Append(menuScroll.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("espenemy=").Append(espEnemy ? "1" : "0").Append("\r\n");
		stringBuilder.Append("espplayer=").Append(espPlayer ? "1" : "0").Append("\r\n");
		stringBuilder.Append("espanimal=").Append(espAnimal ? "1" : "0").Append("\r\n");
		stringBuilder.Append("espdrop=").Append(espDrop ? "1" : "0").Append("\r\n");
		stringBuilder.Append("nullpieces=").Append(stripPieces ? "1" : "0").Append("\r\n");
		for (int i = 0; i < HotkeyCount; i++)
		{
			if (keys[i] > 0)
			{
				stringBuilder.Append("key").Append(i).Append("=")
					.Append(keys[i])
					.Append("\r\n");
			}
		}
		stringBuilder.Append("basename=").Append(baseName.Replace("\r", " ").Replace("\n", " ")).Append("\r\n");
		RememberBases();
		foreach (KeyValuePair<string, List<BaseSpot>> pair in baseBooks)
		{
			List<BaseSpot> list = pair.Value;
			for (int j = 0; j < list.Count; j++)
			{
				AppendBaseLine(stringBuilder, "svbase=" + pair.Key + "|", list[j]);
			}
		}
		for (int legacy = 0; legacy < legacyBases.Count; legacy++)
		{
			AppendBaseLine(stringBuilder, "base=", legacyBases[legacy]);
		}
		for (int k = 0; k < recentSpawns.Count; k++)
		{
			stringBuilder.Append("recent=").Append(recentSpawns[k]).Append("\r\n");
		}
		stringBuilder.Append("theme=").Append(ValheimMenu.ThemeText()).Append("\r\n");
		stringBuilder.Append("outline=").Append(ValheimMenu.outlineOn ? "1" : "0").Append("\r\n");
		stringBuilder.Append("marks=").Append(ValheimMenu.marksOn ? "1" : "0").Append("\r\n");
		stringBuilder.Append("povstats=").Append(ValheimMod.WritePovStats()).Append("\r\n");
		return stringBuilder.ToString();
	}

	private static bool Flag(string value)
	{
		if (!(value == "1"))
		{
			return value.Equals("true", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static float Float(string value, float fallback)
	{
		float result;
		if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
		{
			return result;
		}
		return fallback;
	}
}
