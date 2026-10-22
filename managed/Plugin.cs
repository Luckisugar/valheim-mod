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
	public const int HotkeyCount = 45;

	private static bool ready;

	public static bool master;

	public static bool god;

	public static bool stamina;

	public static bool food;

	public static bool noFall;

	public static bool carry;

	public static bool keep;

	public static bool pickup;

	public static bool freeBuild;

	public static bool eitr;

	public static bool debuff;

	public static bool silent;

	public static bool tool;

	public static bool hud;

	public static bool map;

	public static bool fly;

	public static float speed = 1f;

	public static float skillMul = 1f;

	public static float damageMul = 1f;

	public static float damageRecv = 1f;

	public static float reach = 8f;

	public static int spawnAmount = 10;

	public static string spawnName = "Wood";

	public static bool freeCraft;

	public static bool ignoreStation;

	public static bool lessBuild;

	public static bool instakill;

	public static bool infiniteJump;

	public static bool fastBoat;

	public static bool unbreakable;

	public static bool ignoreInteract;

	public static bool noSkillCd;

	public static float jumpPower = 1f;

	public static float staminaRegen = 1f;

	public static float staminaDrain = 1f;

	public static float extraStamina;

	public static float healthRegen;

	public static float pickupRange = 2f;

	public static float menuScroll = 40f;

	public static bool espEnemy;

	public static bool espPlayer;

	public static bool espAnimal;

	public static bool espDrop;

	public class BaseSpot
	{
		public string name;

		public Vector3 pos;
	}

	public static readonly List<BaseSpot> bases = new List<BaseSpot>();

	public static string baseName = "Base";

	public static int[] keys = new int[HotkeyCount];

	private static bool[] keyPrev = new bool[HotkeyCount];

	private static bool keysReady;

	private static float baseRegen = -1f;

	private static float baseJump = -1f;

	private static float hpClock;

	private static Type playerType;

	private static object player;

	private static bool mapDone;

	private static bool flyLatched;

	private static bool godLatched;

	private static bool pickupLatched;

	private static float carryBase = -1f;

	private static float placeBase = -1f;

	private static float delayBase = -1f;

	private static bool saveReady;

	private static string savedDump = "";

	private static float saveClock;

	public static readonly List<string> recentSpawns = new List<string>();

	public static readonly List<object> carried = new List<object>();

	private static int espTick;

	private static float baseSpeed = -1f;

	private static float baseRun = -1f;

	private static float baseSwim = -1f;

	private static readonly string[] Debuffs = new string[10] { "Frost", "Poison", "Burning", "Wet", "Smoke", "Tared", "Harpooned", "Cold", "Freezing", "Lightning" };

	private static bool scrubbing;

	public static void Init()
	{
		try
		{
			LoadConfig();
			Harmony harmony = new Harmony("valheim.mod");
			playerType = FindType("Player");
			Patch(harmony, playerType, "UseStamina", "ScaleStamina");
			Patch(harmony, playerType, "UseEitr", "SkipEitr");
			Patch(harmony, playerType, "UnequipDeathDropItems", "SkipDeathDrop");
			PatchBool(harmony, playerType, "HaveRequirements", "Requirements");
			PatchPost(harmony, playerType, "GetMaxCarryWeight", typeof(float), "Carry");
			PatchPost(harmony, playerType, "GetMaxStamina", typeof(float), "MaxStamina");
			PatchPost(harmony, playerType, "GetJogSpeedFactor", typeof(float), "SpeedFactor");
			PatchPost(harmony, playerType, "GetRunSpeedFactor", typeof(float), "SpeedFactor");
			Type type = FindType("Skills");
			Patch(harmony, type, "OnDeath", "SkipDeathDrop");
			Patch(harmony, type, "LowerAllSkills", "SkipDeathDrop");
			PatchSkill(harmony);
			Type type2 = FindType("Character");
			Patch(harmony, type2, "AddNoise", "SkipNoise");
			Patch(harmony, type2, "UpdateNoise", "SkipNoise");
			Patch(harmony, type2, "Damage", "SkipGod");
			PatchIncoming(harmony, type2);
			Patch(harmony, FindType("Humanoid"), "DrainEquipedItemDurability", "SkipDurability");
			PatchPost(harmony, FindType("CraftingStation"), "HaveBuildStationInRange", typeof(bool), "Station");
			PatchPost(harmony, FindType("Fireplace"), "CanUseItems", typeof(bool), "InteractOk");
			PatchPost(harmony, FindType("Smelter"), "CanUseItems", typeof(bool), "InteractOk");
			PatchTool(harmony);
			PatchWeaponDamage(harmony);
			PatchCheatMarks(harmony);
			PatchGuard(harmony);
			ready = true;
			Log("valheim_mod ready. Insert opens the menu.");
		}
		catch (Exception ex)
		{
			Log("init failed: " + ex);
		}
	}

	public static void Tick()
	{
		if (!ready)
		{
			return;
		}
		try
		{
			ReadHotkeys();
			player = StaticField(playerType, "m_localPlayer");
			if (player != null)
			{
				ScrubCheatItems();
				GuardSweep();
			}
			UpdateEsp();
			if (player == null || !master)
			{
				if (!fly)
				{
					flyLatched = false;
				}
				return;
			}
			if (god)
			{
				SetBool(player, "m_godMode", true);
				godLatched = true;
				Heal();
			}
			else if (godLatched)
			{
				SetBool(player, "m_godMode", false);
				godLatched = false;
			}
			if (eitr)
			{
				Refill("m_eitr", "GetMaxEitr");
			}
			if (noFall)
			{
				SetFloat(player, "m_fallTimer", 0f);
				SetFloat(player, "m_fallSpeed", 0f);
				SetFloat(player, "m_maxAirAltitude", 0f);
			}
			ApplyJump();
			ApplyRegen();
			ApplyFly();
			ApplyBoat();
			ApplySkillCooldown();
			ApplyHealth();
			ApplyCarry();
			ApplyBuildReach();
			if (lessBuild)
			{
				FieldInfo fieldInfo = Field(player.GetType(), "m_placementGhost");
				if (fieldInfo != null && fieldInfo.GetValue(player) != null)
				{
					Call(player, "SetPlacementGhostValid", true);
				}
			}
			if (pickup)
			{
				SetBool(player, "m_enableAutoPickup", true);
				SetFloat(player, "m_autoPickupRange", pickupRange);
				pickupLatched = true;
			}
			else if (pickupLatched)
			{
				SetBool(player, "m_enableAutoPickup", false);
				pickupLatched = false;
			}
			if (silent)
			{
				SetFloat(player, "m_noiseRange", 0f);
				SetFloat(player, "m_stealthFactor", 0f);
				SetFloat(player, "m_stealthFactorTarget", 0f);
			}
			if (hud)
			{
				object obj = Instance("Hud");
				if (obj != null)
				{
					SetBool(obj, "m_userHidden", false);
				}
			}
			if (map && !mapDone)
			{
				object obj2 = Instance("Minimap");
				if (obj2 != null)
				{
					Call(obj2, "ExploreAll");
					mapDone = true;
					Log("map explored");
				}
			}
			if (debuff)
			{
				ClearDebuffs();
			}
			MaybeSave();
		}
		catch (Exception ex)
		{
			Log("tick: " + ex.Message);
		}
	}

}
