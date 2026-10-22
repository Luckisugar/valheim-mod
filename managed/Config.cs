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
			case "carry":
				carry = Flag(text4);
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
					baseSpot.name = "Base " + (bases.Count + 1);
					baseSpot.pos = new Vector3(Float(array2[0], 0f), Float(array2[1], 0f), Float(array2[2], 0f));
					bases.Add(baseSpot);
				}
				break;
			}
			case "base":
			{
				int pipe = text4.IndexOf('|');
				if (pipe > 0)
				{
					string[] array3 = text4.Substring(0, pipe).Split(',');
					string text5 = text4.Substring(pipe + 1).Trim();
					if (array3.Length == 3 && text5.Length > 0)
					{
						BaseSpot baseSpot2 = new BaseSpot();
						baseSpot2.name = text5;
						baseSpot2.pos = new Vector3(Float(array3[0], 0f), Float(array3[1], 0f), Float(array3[2], 0f));
						bases.Add(baseSpot2);
					}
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
			}
		}
		saveReady = true;
		savedDump = DumpSettings();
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
		stringBuilder.Append("nofall=").Append(noFall ? "1" : "0").Append("\r\n");
		stringBuilder.Append("speed=").Append(speed.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("fly=").Append(fly ? "1" : "0").Append("\r\n");
		stringBuilder.Append("carry=").Append(carry ? "1" : "0").Append("\r\n");
		stringBuilder.Append("skill=").Append(skillMul.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("spawn=").Append(spawnName).Append("\r\n");
		stringBuilder.Append("spawn_amount=").Append(spawnAmount).Append("\r\n");
		stringBuilder.Append("hud=").Append(hud ? "1" : "0").Append("\r\n");
		stringBuilder.Append("map=").Append(map ? "1" : "0").Append("\r\n");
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
		stringBuilder.Append("jumpinf=").Append(infiniteJump ? "1" : "0").Append("\r\n");
		stringBuilder.Append("boat=").Append(fastBoat ? "1" : "0").Append("\r\n");
		stringBuilder.Append("unbreakable=").Append(unbreakable ? "1" : "0").Append("\r\n");
		stringBuilder.Append("interact=").Append(ignoreInteract ? "1" : "0").Append("\r\n");
		stringBuilder.Append("skillcd=").Append(noSkillCd ? "1" : "0").Append("\r\n");
		stringBuilder.Append("jump=").Append(jumpPower.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("staminaregen=").Append(staminaRegen.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("staminadrain=").Append(staminaDrain.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("extrastamina=").Append(extraStamina.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("healthregen=").Append(healthRegen.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("pickuprange=").Append(pickupRange.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("scroll=").Append(menuScroll.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
		stringBuilder.Append("espenemy=").Append(espEnemy ? "1" : "0").Append("\r\n");
		stringBuilder.Append("espplayer=").Append(espPlayer ? "1" : "0").Append("\r\n");
		stringBuilder.Append("espanimal=").Append(espAnimal ? "1" : "0").Append("\r\n");
		stringBuilder.Append("espdrop=").Append(espDrop ? "1" : "0").Append("\r\n");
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
		for (int j = 0; j < bases.Count; j++)
		{
			BaseSpot baseSpot = bases[j];
			stringBuilder.Append("base=").Append(baseSpot.pos.x.ToString(CultureInfo.InvariantCulture)).Append(",")
				.Append(baseSpot.pos.y.ToString(CultureInfo.InvariantCulture))
				.Append(",")
				.Append(baseSpot.pos.z.ToString(CultureInfo.InvariantCulture))
				.Append("|")
				.Append(baseSpot.name)
				.Append("\r\n");
		}
		for (int k = 0; k < recentSpawns.Count; k++)
		{
			stringBuilder.Append("recent=").Append(recentSpawns[k]).Append("\r\n");
		}
		stringBuilder.Append("theme=").Append(ValheimMenu.ThemeText()).Append("\r\n");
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
