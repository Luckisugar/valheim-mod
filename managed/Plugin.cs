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
	public const int HotkeyCount = 63;

	private static bool ready;

	private static bool unloadAsked;

	private static bool shutdownDone;

	public static int unload;

	private static Harmony harmony;

	public static bool master;

	public static bool god;

	public static bool stamina;

	public static bool food;

	public static bool noFall;

	public static bool carry;

	public static bool zeroWeight;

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

	public static float extraHealth;

	public static float extraEitr;

	public static float eitrRegen = 1f;

	public static bool mapPlayers;

	public static float healthRegen;

	public static float pickupRange = 2f;

	public static float menuScroll = 40f;

	public static float itemWeight = 100f;

	public static bool espEnemy;

	public static bool espPlayer;

	public static bool espAnimal;

	public static bool espDrop;

	public static bool stripPieces;

	public class BaseSpot
	{
		public string name;

		public Vector3 pos;
	}

	public static readonly List<BaseSpot> bases = new List<BaseSpot>();

	private static readonly Dictionary<string, List<BaseSpot>> baseBooks = new Dictionary<string, List<BaseSpot>>();

	private static readonly List<BaseSpot> legacyBases = new List<BaseSpot>();

	private static string baseKey = "";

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
			if (!BindHarmony())
			{
				return;
			}
			playerType = FindType("Player");
			PatchGuard(harmony);
			PatchCosts(harmony);
			PatchSafe(harmony);
			PatchAccess(harmony);
			ready = true;
			Log("valheim_mod ready. Insert opens the menu. F10 unloads it.");
		}
		catch (Exception ex)
		{
			Log("init failed: " + ex);
		}
	}

	// The pack already loaded HarmonyX. A second copy detours the same methods and drops their patches.
	private static bool BindHarmony()
	{
		Assembly assembly = typeof(Harmony).Assembly;
		AssemblyName assemblyName = assembly.GetName();
		Version version = assemblyName.Version;
		string where = assembly.Location;
		if (where == null || where.Length == 0)
		{
			where = assemblyName.Name;
		}
		Log("harmony " + version + " " + where);
		if (version == null || version.Major < 2 || (version.Major == 2 && version.Minor < 9))
		{
			Log("harmony is not HarmonyX 2.9. patches skipped");
			return false;
		}
		harmony = new Harmony("valheim.mod");
		return true;
	}

	// HarmonyX 2.9 has no HarmonyMethod(Type, string). Look the callback up ourselves.
	public static HarmonyMethod HM(string name)
	{
		if (name == null || name.Length == 0)
		{
			return null;
		}
		MethodInfo[] methods = typeof(ValheimMod).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo found = null;
		for (int i = 0; i < methods.Length; i++)
		{
			if (methods[i].Name != name)
			{
				continue;
			}
			if (found != null)
			{
				Log("harmony method " + name + " is overloaded");
				return null;
			}
			found = methods[i];
		}
		if (found == null)
		{
			Log("harmony method missing " + name);
			return null;
		}
		return new HarmonyMethod(found);
	}

	public static void AskUnload()
	{
		if (!shutdownDone)
		{
			unloadAsked = true;
			Log("unload asked");
		}
	}

	// Unload all features and reset all flags to default values.
	// pls dont mess with this
	private static void DeactivateFeatures()
	{
		master = false;
		god = false;
		godSafe = false;
		stamina = false;
		food = false;
		noFall = false;
		carry = false;
		carrySafe = false;
		zeroWeight = false;
		keep = false;
		pickup = false;
		freeBuild = false;
		eitr = false;
		debuff = false;
		silent = false;
		tool = false;
		hud = false;
		map = false;
		mapSafe = false;
		mapDone = true;
		mapSafeDone = true;
		fly = false;
		flySafe = false;
		gliding = false;
		freeCraft = false;
		ignoreStation = false;
		lessBuild = false;
		instakill = false;
		instakillSafe = false;
		capDamage = false;
		infiniteJump = false;
		fastBoat = false;
		unbreakable = false;
		ignoreInteract = false;
		noSkillCd = false;
		espEnemy = false;
		espPlayer = false;
		espAnimal = false;
		espDrop = false;
		mapPlayers = false;
		stripPieces = false;
		staminaSafe = false;
		healthSafe = false;
		speedSafe = false;
		glideSafe = false;
		speed = 1f;
		skillMul = 1f;
		damageMul = 1f;
		damageRecv = 1f;
		reach = 8f;
		jumpPower = 1f;
		staminaRegen = 1f;
		staminaDrain = 1f;
		extraStamina = 0f;
		extraHealth = 0f;
		extraEitr = 0f;
		eitrRegen = 1f;
		healthRegen = 0f;
		itemWeight = 100f;
	}

	private static void RestorePlayer()
	{
		player = StaticField(playerType, "m_localPlayer");
		if (player == null)
		{
			return;
		}
		ReleaseBody();
		ApplyDirect();
		ApplyCarry();
		ApplyBuildReach();
		ApplyJump();
		ApplyRegen();
		ScrubFlags();
		FitFoodCaps();
		if (pickupLatched)
		{
			SetBool(player, "m_enableAutoPickup", false);
			pickupLatched = false;
		}
		SetBool(player, "m_debugFly", false);
		SetBool(player, "m_flying", false);
		SetBool(player, "m_godMode", false);
		SetBool(player, "m_noPlacementCost", false);
		godLatched = false;
	}

	private static void Shutdown()
	{
		if (shutdownDone)
		{
			return;
		}
		shutdownDone = true;
		ready = false;
		unloadAsked = false;
		try
		{
			SaveChests();
		}
		catch (Exception exSave)
		{
			Log("unload chests: " + exSave.Message);
		}
		bool patchesOff = false;
		try
		{
			DeactivateFeatures();
			RestorePlayer();
		}
		catch (Exception ex)
		{
			Log("unload restore: " + ex.Message);
		}
		try
		{
			ValheimMenu.DestroyUi();
		}
		catch (Exception ex2)
		{
			Log("unload ui: " + ex2.Message);
		}
		try
		{
			if (harmony != null)
			{
				harmony.UnpatchSelf();
			}
			patchesOff = true;
			Log("patches removed");
		}
		catch (Exception ex3)
		{
			Log("unload patches: " + ex3);
		}
		if (!patchesOff)
		{
			Log("unload aborted, dll stays loaded");
			return;
		}
		unload = 1;
		Log("dll unload armed");
	}

	public static int Tick()
	{
		if (!ready)
		{
			return unload;
		}
		try
		{
			ReadHotkeys();
			if (unloadAsked)
			{
				Shutdown();
				return unload;
			}
			player = StaticField(playerType, "m_localPlayer");
			SyncServerBases();
			WatchChests();
			if (player != null)
			{
				ScrubCheatItems();
				GuardSweep();
				ApplyDirect();
				ApplyCarry();
				ScrubFlags();
			}
			UpdateEsp();
			StripNullPieces();
			PumpFood();
			ValheimMenu.PumpServer();
			MaybeSave();
			if (player == null || !master)
			{
				return 0;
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
			ApplyBoat();
			ApplySkillCooldown();
			ApplyHealth();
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
			if (map && !mapSafe && !mapDone)
			{
				object obj2 = Instance("Minimap");
				if (obj2 != null)
				{
					Call(obj2, "ExploreAll");
					mapDone = true;
					Log("map explored");
				}
			}
			if (MapSafePending() && ExploreSafeMap())
			{
				MapSafeFinished();
			}
			if (debuff)
			{
				ClearDebuffs();
			}
		}
		catch (Exception ex)
		{
			Log("tick: " + ex.Message);
		}
		return 0;
	}

}
