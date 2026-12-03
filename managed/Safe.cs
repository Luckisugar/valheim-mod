using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
// Caps from the 25 Oct server notes: a hit over 55000, max health over 1000,
// max stamina over 1000, max carry over 5000, and the console fly / god flags.
// Movement samples also compare speed with 50 and horizontal distance with 200.
// 36 per second stays under 50, and 36 * 5 seconds is 180, under that 200 sample.
public static partial class ValheimMod
{
	private const float HitCap = 54000f;

	private const float HealthCap = 1000f;

	private const float StaminaCap = 1000f;

	private const float CarryCap = 5000f;

	private const float SpeedCap = 36f;

	public static bool godSafe;

	public static bool carrySafe;

	public static bool flySafe;

	public static bool instakillSafe;

	public static bool capDamage;

	public static bool mapSafe;

	public static bool staminaSafe;

	public static bool healthSafe;

	public static bool speedSafe;

	public static bool glideSafe;

	private static bool mapSafeDone;

	private static bool gliding;

	private static bool flyBodyHeld;

	private static bool softenLand;

	private static bool carryOverLogged;

	private static bool foodCapLogged;

	private static float savedBaseHp = -1f;

	private static float savedBaseStamina = -1f;

	private static bool scrubLoggedFly;

	private static bool scrubLoggedGod;

	private static Vector3 glideTarget;

	public static void SetGod(bool value)
	{
		god = value;
		if (value)
		{
			godSafe = false;
		}
	}

	public static void SetGodSafe(bool value)
	{
		godSafe = value;
		if (value)
		{
			god = false;
		}
	}

	public static void SetCarry(bool value)
	{
		carry = value;
		if (value)
		{
			carrySafe = false;
		}
	}

	public static void SetCarrySafe(bool value)
	{
		carrySafe = value;
		if (value)
		{
			carry = false;
		}
	}

	public static void SetFly(bool value)
	{
		fly = value;
		if (value)
		{
			flySafe = false;
		}
	}

	public static void SetFlySafe(bool value)
	{
		flySafe = value;
		if (value)
		{
			fly = false;
		}
	}

	public static void SetInstakill(bool value)
	{
		instakill = value;
		if (value)
		{
			instakillSafe = false;
		}
	}

	public static void SetInstakillSafe(bool value)
	{
		instakillSafe = value;
		if (value)
		{
			instakill = false;
		}
	}

	public static void SetMap(bool value)
	{
		map = value;
		if (value)
		{
			mapSafe = false;
		}
	}

	public static void SetMapSafe(bool value)
	{
		mapSafe = value;
		if (value)
		{
			map = false;
			mapDone = false;
		}
	}

	public static void PreferSafe()
	{
		if (godSafe)
		{
			god = false;
		}
		if (carrySafe)
		{
			carry = false;
		}
		if (flySafe)
		{
			fly = false;
		}
		if (instakillSafe)
		{
			instakill = false;
		}
		if (mapSafe)
		{
			map = false;
		}
	}

	public static float LimitSpeed(float baseline, float scale)
	{
		if (!master || !speedSafe || baseline <= 0.01f)
		{
			return scale;
		}
		float limited = SpeedCap / baseline;
		if (scale > limited)
		{
			return limited;
		}
		return scale;
	}

	public static void FitCarryField()
	{
		if (player == null)
		{
			return;
		}
		// Getter is (m_maxCarryWeight after status effects) * Game.m_carryWeightRate.
		// The field itself also has to stay at or under the cap. 5000 is legal.
		float rate = CarryRate();
		SetFloat(player, "m_maxCarryWeight", CarryCap);
		for (int i = 0; i < 4; i++)
		{
			object gotObj = Call(player, "GetMaxCarryWeight");
			if (!(gotObj is float))
			{
				return;
			}
			float got = (float)gotObj;
			if (got <= CarryCap)
			{
				carryOverLogged = false;
				return;
			}
			float field = GetFloat(player, "m_maxCarryWeight");
			float next = field - (got - CarryCap) / rate;
			if (next < 0f)
			{
				next = 0f;
			}
			if (next > CarryCap)
			{
				next = CarryCap;
			}
			if (next >= field - 0.01f)
			{
				break;
			}
			SetFloat(player, "m_maxCarryWeight", next);
		}
		object left = Call(player, "GetMaxCarryWeight");
		if (left is float && (float)left > CarryCap && !carryOverLogged)
		{
			Log("carry still over 5000 after the field fit");
			carryOverLogged = true;
		}
	}

	private static float CarryRate()
	{
		Type game = FindType("Game");
		if (game == null)
		{
			return 1f;
		}
		FieldInfo field = game.GetField("m_carryWeightRate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (field == null || field.FieldType != typeof(float))
		{
			return 1f;
		}
		object value = field.GetValue(null);
		if (value is float && (float)value > 0.01f)
		{
			return (float)value;
		}
		return 1f;
	}

	private static void FitFoodCaps()
	{
		if (player == null)
		{
			return;
		}
		if (master && healthSafe)
		{
			FitFoodBase("m_baseHP", "m_health", HealthCap, true);
		}
		else if (savedBaseHp >= 0f)
		{
			SetFloat(player, "m_baseHP", savedBaseHp);
			savedBaseHp = -1f;
		}
		if (master && staminaSafe)
		{
			FitFoodBase("m_baseStamina", "m_stamina", StaminaCap, false);
		}
		else if (savedBaseStamina >= 0f)
		{
			SetFloat(player, "m_baseStamina", savedBaseStamina);
			savedBaseStamina = -1f;
		}
	}

	private static void FitFoodBase(string baseField, string foodField, float cap, bool health)
	{
		float saved = health ? savedBaseHp : savedBaseStamina;
		if (saved < 0f)
		{
			saved = GetFloat(player, baseField);
			if (health)
			{
				savedBaseHp = saved;
			}
			else
			{
				savedBaseStamina = saved;
			}
		}
		float food = SumFood(foodField);
		float b = GetFloat(player, baseField);
		if (b + food > cap)
		{
			float next = cap - food;
			if (next < 0f)
			{
				next = 0f;
			}
			if (next < b)
			{
				SetFloat(player, baseField, next);
			}
			if (health)
			{
				Call(player, "SetMaxHealth", cap, false);
			}
			else
			{
				SetFloat(player, "m_maxStamina", cap);
				float now = GetFloat(player, "m_stamina");
				if (now > cap)
				{
					SetFloat(player, "m_stamina", cap);
				}
			}
			if (food > cap && !foodCapLogged)
			{
				Log("food alone is over the safe cap");
				foodCapLogged = true;
			}
		}
	}

	private static float SumFood(string fieldName)
	{
		FieldInfo listField = Field(player.GetType(), "m_foods");
		if (listField == null)
		{
			return 0f;
		}
		System.Collections.IEnumerable list = listField.GetValue(player) as System.Collections.IEnumerable;
		if (list == null)
		{
			return 0f;
		}
		float sum = 0f;
		foreach (object item in list)
		{
			if (item == null)
			{
				continue;
			}
			FieldInfo field = item.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null && field.FieldType == typeof(float))
			{
				sum += (float)field.GetValue(item);
			}
		}
		return sum;
	}

	private static void ScrubFlags()
	{
		bool holdFly = master && fly && !flySafe && !gliding;
		if (holdFly)
		{
			if (!BoolField(player, "m_debugFly"))
			{
				SetBool(player, "m_debugFly", true);
			}
			scrubLoggedFly = false;
		}
		else
		{
			if (BoolField(player, "m_debugFly"))
			{
				SetBool(player, "m_debugFly", false);
				if (!scrubLoggedFly)
				{
					Log("cleared m_debugFly");
					scrubLoggedFly = true;
				}
			}
		}
		if (master && flySafe && BoolField(player, "m_flying"))
		{
			SetBool(player, "m_flying", false);
		}
		bool holdGod = master && god && !godSafe;
		if (holdGod)
		{
			if (!BoolField(player, "m_godMode"))
			{
				SetBool(player, "m_godMode", true);
			}
			godLatched = true;
			scrubLoggedGod = false;
			Heal();
		}
		else
		{
			if (godLatched || BoolField(player, "m_godMode"))
			{
				SetBool(player, "m_godMode", false);
				if (!scrubLoggedGod)
				{
					Log("cleared m_godMode");
					scrubLoggedGod = true;
				}
			}
			godLatched = false;
		}
		if (master && godSafe)
		{
			Heal();
			ClearFall();
		}
		if (master && healthSafe)
		{
			object cur = Call(player, "GetHealth");
			if (cur is float && (float)cur > HealthCap)
			{
				Call(player, "SetHealth", HealthCap);
			}
		}
		FitFoodCaps();
	}

	private static void ClearFall()
	{
		SetFloat(player, "m_fallTimer", 0f);
		SetFloat(player, "m_fallSpeed", 0f);
		SetFloat(player, "m_maxAirAltitude", 0f);
	}

	public static void ClampOutgoing(object __instance, object[] __args)
	{
		try
		{
			if (!master || __args == null || !IsLocalAttack(__instance))
			{
				return;
			}
			if (!instakillSafe && !capDamage)
			{
				return;
			}
			for (int i = 0; i < __args.Length; i++)
			{
				if (IsHit(__args[i]))
				{
					FitDamage(__args[i], instakillSafe);
				}
			}
		}
		catch (Exception ex)
		{
			Log("safe hit: " + ex.Message);
		}
	}

	public static void BeforeDamage(object __instance, object[] __args)
	{
		try
		{
			if (!master || __args == null)
			{
				return;
			}
			for (int i = 0; i < __args.Length; i++)
			{
				object arg = __args[i];
				if (!IsHit(arg))
				{
					continue;
				}
				if (godSafe && player != null && __instance != null && object.ReferenceEquals(__instance, player))
				{
					SetDamage(arg, 0f, false);
					continue;
				}
				if ((instakillSafe || capDamage) && AttackerIsLocal(arg))
				{
					FitDamage(arg, instakillSafe);
				}
			}
		}
		catch (Exception ex)
		{
			Log("safe damage: " + ex.Message);
		}
	}

	public static void AfterPhysics(object __instance)
	{
		try
		{
			if (player == null || __instance == null || !object.ReferenceEquals(__instance, player))
			{
				return;
			}
			if (softenLand && !flySafe && !gliding)
			{
				ClearFall();
				if (BoolField(player, "m_groundContact"))
				{
					softenLand = false;
				}
			}
			if (!master || (!flySafe && !gliding))
			{
				ReleaseBody();
				return;
			}
			if (BoolField(player, "m_debugFly"))
			{
				SetBool(player, "m_debugFly", false);
			}
			if (BoolField(player, "m_flying"))
			{
				SetBool(player, "m_flying", false);
			}
			ClearFall();
			softenLand = true;
			Vector3 wish = flySafe ? FlyWish() : GlideWish();
			PushBody(wish);
		}
		catch (Exception ex)
		{
			Log("safe move: " + ex.Message);
		}
	}

	public static bool ExploreSafeMap()
	{
		object map = Instance("Minimap");
		if (map == null)
		{
			Log("safe map missing");
			return false;
		}
		FieldInfo field = Field(map.GetType(), "m_explored");
		if (field == null)
		{
			Log("safe map has no m_explored");
			return false;
		}
		Array bits = field.GetValue(map) as Array;
		if (bits == null)
		{
			Log("safe map empty");
			return false;
		}
		int found = -1;
		if (bits is bool[])
		{
			bool[] explored = (bool[])bits;
			for (int i = 0; i < explored.Length; i++)
			{
				if (explored[i] && found < 0)
				{
					found = i;
				}
				explored[i] = true;
			}
		}
		else if (bits is byte[])
		{
			byte[] explored2 = (byte[])bits;
			for (int j = 0; j < explored2.Length; j++)
			{
				if (explored2[j] != 0 && found < 0)
				{
					found = j;
				}
				explored2[j] = byte.MaxValue;
			}
		}
		else
		{
			Log("safe map field " + bits.GetType().Name);
			return false;
		}
		PaintFog(map, bits.Length, found);
		Log("safe map filled " + bits.Length);
		return true;
	}

	public static bool MapSafePending()
	{
		if (!mapSafe)
		{
			mapSafeDone = false;
			return false;
		}
		return !mapSafeDone;
	}

	public static void MapSafeFinished()
	{
		mapSafeDone = true;
	}

	private static void PatchSafe(Harmony harmony)
	{
		if (!PatchMove(harmony, "Player"))
		{
			PatchMove(harmony, "Character");
		}
		// Do not patch GetMaxCarryWeight, GetMaxHealth, or GetMaxStamina.
		// The server compares those method bodies and pops "Native memory hook".
		PatchModify(harmony);
		PatchDamageType(harmony, "Character");
		PatchDamageType(harmony, "Player");
		PatchDamageType(harmony, "Destructible");
		PatchDamageType(harmony, "TreeBase");
		PatchDamageType(harmony, "TreeLog");
		PatchDamageType(harmony, "MineRock5");
		PatchDamageType(harmony, "WearNTear");
		Log("safe caps on");
	}

	private static void PatchModify(Harmony harmony)
	{
		Type type = FindType("Attack");
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			if (methodInfo.Name != "ModifyDamage")
			{
				continue;
			}
			try
			{
				HarmonyMethod postfix = HM("ClampOutgoing");
				if (postfix == null)
				{
					continue;
				}
				postfix.priority = Priority.Last;
				harmony.Patch(methodInfo, null, postfix);
				Log("safe ModifyDamage");
			}
			catch (Exception ex)
			{
				Log("safe ModifyDamage: " + ex.Message);
			}
		}
	}

	private static void PatchDamageType(Harmony harmony, string typeName)
	{
		Type type = FindType(typeName);
		if (type == null)
		{
			return;
		}
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		int num = 0;
		foreach (MethodInfo methodInfo in methods)
		{
			if (!IsDamageName(methodInfo.Name))
			{
				continue;
			}
			try
			{
				HarmonyMethod prefix = HM("BeforeDamage");
				if (prefix == null)
				{
					continue;
				}
				harmony.Patch(methodInfo, prefix);
				num++;
			}
			catch (Exception ex)
			{
				Log("safe patch " + typeName + "." + methodInfo.Name + ": " + ex.Message);
			}
		}
		if (num > 0)
		{
			Log("safe damage " + typeName + " x" + num);
		}
	}

	private static bool PatchMove(Harmony harmony, string typeName)
	{
		Type type = FindType(typeName);
		if (type == null)
		{
			return false;
		}
		MethodInfo method = type.GetMethod("FixedUpdate", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (method == null)
		{
			return false;
		}
		try
		{
			HarmonyMethod postfix = HM("AfterPhysics");
			if (postfix == null)
			{
				return false;
			}
			postfix.priority = Priority.Last;
			harmony.Patch(method, null, postfix);
			Log("safe move " + typeName);
			return true;
		}
		catch (Exception ex)
		{
			Log("safe move " + typeName + ": " + ex.Message);
			return false;
		}
	}

	private static bool IsDamageName(string name)
	{
		if (name == "Damage")
		{
			return true;
		}
		if (name.StartsWith("RPC_") && name.IndexOf("Damage", StringComparison.Ordinal) >= 0)
		{
			return true;
		}
		return false;
	}

	private static bool IsHit(object hit)
	{
		if (hit == null)
		{
			return false;
		}
		FieldInfo field = hit.GetType().GetField("m_damage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		return field != null;
	}

	private static bool AttackerIsLocal(object hit)
	{
		if (hit == null || player == null)
		{
			return false;
		}
		object who = Call(hit, "GetAttacker");
		if (who != null && object.ReferenceEquals(who, player))
		{
			return true;
		}
		object raw = FieldGet(hit, "m_attacker");
		return raw != null && object.ReferenceEquals(raw, player);
	}

	private static void FitDamage(object hit, bool lift)
	{
		FieldInfo field = hit.GetType().GetField("m_damage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field == null)
		{
			return;
		}
		object box = field.GetValue(hit);
		if (box == null)
		{
			return;
		}
		FitBox(box, lift);
		field.SetValue(hit, box);
	}

	private static void FitBox(object box, bool lift)
	{
		if (box == null)
		{
			return;
		}
		FieldInfo[] fields = box.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		float sum = 0f;
		int first = -1;
		for (int i = 0; i < fields.Length; i++)
		{
			if (fields[i].FieldType != typeof(float))
			{
				continue;
			}
			if (first < 0)
			{
				first = i;
			}
			float num = (float)fields[i].GetValue(box);
			if (num > 0f)
			{
				sum += num;
			}
		}
		if (first < 0)
		{
			return;
		}
		if (sum <= 0f)
		{
			if (lift)
			{
				fields[first].SetValue(box, HitCap);
			}
			return;
		}
		if (lift && sum < HitCap)
		{
			ScalePositive(fields, box, HitCap / sum);
			return;
		}
		if (sum > HitCap)
		{
			ScalePositive(fields, box, HitCap / sum);
		}
	}

	private static void ScalePositive(FieldInfo[] fields, object box, float gain)
	{
		for (int i = 0; i < fields.Length; i++)
		{
			if (fields[i].FieldType != typeof(float))
			{
				continue;
			}
			float num = (float)fields[i].GetValue(box);
			if (num > 0f)
			{
				fields[i].SetValue(box, num * gain);
			}
		}
	}

	private static float KeyAxis(int vk)
	{
		if ((GetAsyncKeyState(vk) & 0x8000) != 0)
		{
			return 1f;
		}
		return 0f;
	}

	private static Vector3 FlyWish()
	{
		if (ValheimMenu.WaitingForKey())
		{
			return Vector3.zero;
		}
		Vector3 forward = Vector3.forward;
		Vector3 right = Vector3.right;
		object cam = Instance("GameCamera");
		if (cam != null)
		{
			PropertyInfo transformProp = cam.GetType().GetProperty("transform");
			object tr = (transformProp == null) ? null : transformProp.GetValue(cam, null);
			if (tr != null)
			{
				forward = (Vector3)tr.GetType().GetProperty("forward").GetValue(tr, null);
				right = (Vector3)tr.GetType().GetProperty("right").GetValue(tr, null);
			}
		}
		right.y = 0f;
		if (right.sqrMagnitude < 0.0001f)
		{
			right = Vector3.right;
		}
		else
		{
			right.Normalize();
		}
		float forwardKey = KeyAxis(87) - KeyAxis(83);
		float strafe = KeyAxis(68) - KeyAxis(65);
		float up = KeyAxis(32);
		if (KeyAxis(162) > 0f || KeyAxis(17) > 0f)
		{
			up -= 1f;
		}
		Vector3 wish = forward * forwardKey + right * strafe;
		wish.y += up;
		return CapVelocity(wish);
	}

	private static Vector3 GlideWish()
	{
		Vector3 delta = glideTarget - PlayerPos();
		if (delta.magnitude < 1.5f)
		{
			gliding = false;
			return Vector3.zero;
		}
		return CapVelocity(delta);
	}

	private static Vector3 CapVelocity(Vector3 wish)
	{
		if (wish.sqrMagnitude < 0.0001f)
		{
			return Vector3.zero;
		}
		if (wish.sqrMagnitude > 1f)
		{
			wish.Normalize();
		}
		wish *= SpeedCap;
		Vector3 flat = wish;
		flat.y = 0f;
		if (flat.magnitude > SpeedCap)
		{
			flat = flat.normalized * SpeedCap;
			wish.x = flat.x;
			wish.z = flat.z;
		}
		if (wish.y > SpeedCap)
		{
			wish.y = SpeedCap;
		}
		if (wish.y < 0f - SpeedCap)
		{
			wish.y = 0f - SpeedCap;
		}
		return wish;
	}

	private static void PushBody(Vector3 wish)
	{
		object body = FieldGet(player, "m_body");
		if (body == null)
		{
			NudgeTransform(wish);
			return;
		}
		PropertyInfo kin = body.GetType().GetProperty("isKinematic");
		bool kinematic = kin != null && kin.PropertyType == typeof(bool) && (bool)kin.GetValue(body, null);
		if (kinematic)
		{
			PropertyInfo pos = body.GetType().GetProperty("position");
			if (pos != null)
			{
				Vector3 point = (Vector3)pos.GetValue(body, null);
				pos.SetValue(body, point + wish * Time.fixedDeltaTime, null);
			}
			return;
		}
		PropertyInfo grav = body.GetType().GetProperty("useGravity");
		if (grav != null && grav.PropertyType == typeof(bool))
		{
			grav.SetValue(body, false, null);
			flyBodyHeld = true;
		}
		PropertyInfo vel = body.GetType().GetProperty("velocity");
		if (vel != null)
		{
			vel.SetValue(body, wish, null);
		}
	}

	private static void NudgeTransform(Vector3 wish)
	{
		PropertyInfo transformProp = player.GetType().GetProperty("transform");
		if (transformProp == null)
		{
			return;
		}
		object tr = transformProp.GetValue(player, null);
		if (tr == null)
		{
			return;
		}
		PropertyInfo pos = tr.GetType().GetProperty("position");
		if (pos == null)
		{
			return;
		}
		Vector3 point = (Vector3)pos.GetValue(tr, null);
		pos.SetValue(tr, point + wish * Time.fixedDeltaTime, null);
	}

	private static void ReleaseBody()
	{
		if (!flyBodyHeld || player == null)
		{
			flyBodyHeld = false;
			return;
		}
		object body = FieldGet(player, "m_body");
		if (body != null)
		{
			PropertyInfo grav = body.GetType().GetProperty("useGravity");
			if (grav != null && grav.PropertyType == typeof(bool))
			{
				grav.SetValue(body, true, null);
			}
			PropertyInfo vel = body.GetType().GetProperty("velocity");
			if (vel != null)
			{
				vel.SetValue(body, Vector3.zero, null);
			}
		}
		flyBodyHeld = false;
	}

	private static void PaintFog(object map, int length, int found)
	{
		FieldInfo field = Field(map.GetType(), "m_fogTexture");
		if (field == null)
		{
			return;
		}
		Texture2D texture = field.GetValue(map) as Texture2D;
		if ((UnityEngine.Object)(object)texture == (UnityEngine.Object)null)
		{
			return;
		}
		if (texture.width * texture.height != length)
		{
			Log("safe map texture size skipped");
			return;
		}
		try
		{
			Color revealed = Color.white;
			if (found >= 0)
			{
				int x = found % texture.width;
				int y = found / texture.width;
				revealed = texture.GetPixel(x, y);
			}
			Color[] pixels = new Color[length];
			for (int i = 0; i < pixels.Length; i++)
			{
				pixels[i] = revealed;
			}
			texture.SetPixels(pixels);
			texture.Apply(false);
		}
		catch (Exception ex)
		{
			Log("safe map paint: " + ex.Message);
		}
	}

	public static void BeginGlide(Vector3 pos, string name)
	{
		glideTarget = pos;
		gliding = true;
		Note("glide " + name);
	}
}
