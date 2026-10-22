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
	private static bool KeyDown(int vk, ref bool prev)
	{
		bool flag = (GetAsyncKeyState(vk) & 0x8000) != 0;
		bool result = flag && !prev;
		prev = flag;
		return result;
	}

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vKey);

	public static void EnsureKeys()
	{
		if (!keysReady)
		{
			keysReady = true;
			keys[0] = 45;
			keys[1] = 117;
			keys[15] = 118;
			keys[38] = 119;
		}
	}

	public static void SetKey(int id, int code)
	{
		EnsureKeys();
		if (id < 0 || id >= HotkeyCount)
		{
			return;
		}
		for (int i = 0; i < HotkeyCount; i++)
		{
			if (i != id && keys[i] == code)
			{
				keys[i] = 0;
			}
		}
		keys[id] = code;
		Log("hotkey " + id + " = " + code);
	}

	public static bool HotkeyOn(int id)
	{
		switch (id)
		{
		case 1:
			return master;
		case 2:
			return god;
		case 3:
			return eitr;
		case 4:
			return noFall;
		case 5:
			return silent;
		case 6:
			return debuff;
		case 7:
			return infiniteJump;
		case 8:
			return noSkillCd;
		case 9:
			return carry;
		case 10:
			return keep;
		case 11:
			return pickup;
		case 12:
			return unbreakable;
		case 13:
			return hud;
		case 14:
			return map;
		case 15:
			return fly;
		case 16:
			return false;
		case 17:
			return freeBuild;
		case 18:
			return freeCraft;
		case 19:
			return ignoreStation;
		case 20:
			return lessBuild;
		case 21:
			return tool;
		case 22:
			return ignoreInteract;
		case 23:
			return fastBoat;
		case 24:
			return instakill;
		case 25:
			return espEnemy;
		case 26:
			return espPlayer;
		case 27:
			return espAnimal;
		case 28:
			return espDrop;
		default:
			return false;
		}
	}

	private static void SetHotkey(int id, bool value)
	{
		switch (id)
		{
		case 1:
			master = value;
			break;
		case 2:
			god = value;
			break;
		case 3:
			eitr = value;
			break;
		case 4:
			noFall = value;
			break;
		case 5:
			silent = value;
			break;
		case 6:
			debuff = value;
			break;
		case 7:
			infiniteJump = value;
			break;
		case 8:
			noSkillCd = value;
			break;
		case 9:
			carry = value;
			break;
		case 10:
			keep = value;
			break;
		case 11:
			pickup = value;
			break;
		case 12:
			unbreakable = value;
			break;
		case 13:
			hud = value;
			break;
		case 14:
			map = value;
			break;
		case 15:
			fly = value;
			break;
		case 17:
			freeBuild = value;
			break;
		case 18:
			freeCraft = value;
			break;
		case 19:
			ignoreStation = value;
			break;
		case 20:
			lessBuild = value;
			break;
		case 21:
			tool = value;
			break;
		case 22:
			ignoreInteract = value;
			break;
		case 23:
			fastBoat = value;
			break;
		case 24:
			instakill = value;
			break;
		case 25:
			espEnemy = value;
			break;
		case 26:
			espPlayer = value;
			break;
		case 27:
			espAnimal = value;
			break;
		case 28:
			espDrop = value;
			break;
		}
		Log("hotkey " + id + (value ? " on" : " off"));
		ValheimMenu.StatusHotkey(id, value);
	}

	private static void RunAction(int id)
	{
		switch (id)
		{
		case 29:
			EatRandom();
			break;
		case 30:
			FillStomach();
			break;
		case 31:
			EmptyStomach();
			break;
		case 32:
			RefreshPlayer();
			break;
		case 33:
			MaxTemporary();
			break;
		case 34:
			RepairInventory();
			break;
		case 35:
			ClearNotes();
			break;
		case 36:
			UnlockAll();
			break;
		case 37:
			ForgetAll();
			break;
		case 38:
			Spawn();
			break;
		case 39:
			SaveBase();
			break;
		case 40:
			TeleportLast();
			break;
		case 41:
			FuelNearby();
			break;
		case 42:
			RepairNearby();
			break;
		case 43:
			ValheimMenu.ToggleList();
			break;
		case 44:
			ValheimMenu.ToggleCarried();
			break;
		}
	}

	private static void ReadHotkeys()
	{
		EnsureKeys();
		if (ValheimMenu.WaitingForKey())
		{
			int num = ValheimMenu.PollKey();
			if (num > 0)
			{
				ValheimMenu.AssignKey(num);
			}
			return;
		}
		for (int i = 0; i < HotkeyCount; i++)
		{
			if (keys[i] > 0 && KeyDown(keys[i], ref keyPrev[i]))
			{
				if (i == 0)
				{
					ValheimMenu.Toggle();
					continue;
				}
				if (i >= 29)
				{
					RunAction(i);
					continue;
				}
				SetHotkey(i, !HotkeyOn(i));
				ValheimMenu.SyncToggles();
			}
		}
	}
}
