using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Partial of ValheimMod. csc /langversion:5. Keep new syntax out of these files.
// Menu options write fields. They do not detour the methods those checks watch.
public static partial class ValheimMod
{
	private static float baseStamina = -1f;

	private static float seenStamina = -1f;

	private static float seenHealth = -1f;

	private static bool costLatched;

	private static int directTick;

	private static int tombTicks;

	private static bool keepArmed;

	private static readonly List<object> keptItems = new List<object>();

	private static readonly Dictionary<string, float> keptSkills = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> seenSkill = new Dictionary<string, float>();

	private static readonly Dictionary<object, Dictionary<string, float>> weightBase = new Dictionary<object, Dictionary<string, float>>();

	private static readonly Dictionary<object, Dictionary<string, float>> damageBase = new Dictionary<object, Dictionary<string, float>>();

	private static readonly Dictionary<object, int> tierBase = new Dictionary<object, int>();

	private static readonly Dictionary<int, float> stationRange = new Dictionary<int, float>();

	private static void ApplyDirect()
	{
		ApplyMotion();
		ApplyPools();
		ApplyNoCost();
		ApplySharedItems();
		ApplySkills();
		ApplyKeep();
		directTick++;
		if (directTick >= 20)
		{
			directTick = 0;
			ApplyStations();
			ApplyFuelBypass();
		}
		if (tombTicks > 0)
		{
			tombTicks--;
			ClearNearTombs();
		}
	}

	private static void ApplyMotion()
	{
		RememberMove();
		float scale = (master && speed > 0f) ? speed : 1f;
		WriteBase("m_speed", baseSpeed, LimitSpeed(baseSpeed, scale));
		WriteBase("m_runSpeed", baseRun, LimitSpeed(baseRun, scale));
		WriteBase("m_swimSpeed", baseSwim, LimitSpeed(baseSwim, scale));
	}

	private static void RememberMove()
	{
		if (baseSpeed < 0f)
		{
			float num = GetFloat(player, "m_speed");
			if (num > 0f)
			{
				baseSpeed = num;
			}
		}
		if (baseRun < 0f)
		{
			float num2 = GetFloat(player, "m_runSpeed");
			if (num2 > 0f)
			{
				baseRun = num2;
			}
		}
		if (baseSwim < 0f)
		{
			float num3 = GetFloat(player, "m_swimSpeed");
			if (num3 > 0f)
			{
				baseSwim = num3;
			}
		}
	}

	private static void WriteBase(string name, float baseline, float scale)
	{
		if (baseline > 0f)
		{
			SetFloat(player, name, baseline * scale);
		}
	}

	private static void ApplyPools()
	{
		if (baseStamina < 0f)
		{
			float num = GetFloat(player, "m_maxStamina");
			if (num > 0f)
			{
				baseStamina = num;
			}
		}
		if (baseStamina > 0f)
		{
			float extra = (master && extraStamina > 0f) ? extraStamina : 0f;
			float nextMax = baseStamina + extra;
			if (master && staminaSafe && nextMax > StaminaCap)
			{
				nextMax = StaminaCap;
			}
			SetFloat(player, "m_maxStamina", nextMax);
		}
		float staminaNow = GetFloat(player, "m_stamina");
		if (master && seenStamina >= 0f && staminaNow < seenStamina && Math.Abs(staminaDrain - 1f) > 0.001f)
		{
			float dropped = seenStamina - staminaNow;
			staminaNow += dropped * (1f - staminaDrain);
			if (staminaNow < 0f)
			{
				staminaNow = 0f;
			}
			object cap = Call(player, "GetMaxStamina");
			if (cap is float && staminaNow > (float)cap)
			{
				staminaNow = (float)cap;
			}
			SetFloat(player, "m_stamina", staminaNow);
		}
		if (master && staminaSafe && staminaNow > StaminaCap)
		{
			staminaNow = StaminaCap;
			SetFloat(player, "m_stamina", staminaNow);
		}
		seenStamina = staminaNow;
		float healthNow = GetFloat(player, "m_health");
		bool shield = godSafe || Math.Abs(damageRecv - 1f) > 0.001f;
		float recv = godSafe ? 0f : damageRecv;
		if (master && seenHealth > 0f && healthNow < seenHealth && shield)
		{
			float droppedHp = seenHealth - healthNow;
			float next = healthNow + droppedHp * (1f - recv);
			if (next < 0f)
			{
				next = 0f;
			}
			if (recv <= 0f && next < seenHealth)
			{
				next = seenHealth;
			}
			if (next > 0f)
			{
				Call(player, "SetHealth", next);
				healthNow = next;
			}
		}
		if (master && healthSafe && healthNow > HealthCap)
		{
			Call(player, "SetHealth", HealthCap);
			healthNow = HealthCap;
		}
		seenHealth = healthNow;
	}

	private static void ApplyNoCost()
	{
		// Free build and free craft spawn the materials and let the game spend them.
		// The no-cost flag would skip that spend, so it stays off while either is on.
		bool owned = costLatched || (master && (freeBuild || freeCraft));
		if (!owned)
		{
			return;
		}
		if (BoolField(player, "m_noPlacementCost"))
		{
			SetBool(player, "m_noPlacementCost", false);
		}
		costLatched = false;
	}

	private static void ApplySharedItems()
	{
		bool scaleWeight = master && itemWeight < 100f;
		bool scaleDamage = master && (instakill || instakillSafe || capDamage || Math.Abs(damageMul - 1f) > 0.001f);
		bool scaleTier = master && tool;
		if (!scaleWeight)
		{
			RestoreFloats(weightBase);
		}
		if (!scaleDamage)
		{
			RestoreDamage();
		}
		if (!scaleTier)
		{
			RestoreTier();
		}
		object inventory = Call(player, "GetInventory");
		IList items = (inventory == null) ? null : (Call(inventory, "GetAllItems") as IList);
		if (items != null)
		{
			foreach (object item in items)
			{
				if (item == null)
				{
					continue;
				}
				object shared = FieldGet(item, "m_shared");
				if (scaleWeight && shared != null)
				{
					ScaleFloats(weightBase, shared, itemWeight / 100f, "weight");
				}
				bool worn = BoolField(item, "m_equipped") || BoolField(item, "m_equiped");
				if (worn && shared != null && scaleTier)
				{
					ScaleTier(shared);
				}
				if (worn && shared != null && scaleDamage)
				{
					ScaleDamage(shared);
				}
				if (master && unbreakable && worn)
				{
					FillDurability(item);
				}
			}
		}
		if (inventory != null)
		{
			Call(inventory, "UpdateTotalWeight");
		}
		if (master && zeroWeight && inventory != null)
		{
			SetFloat(inventory, "m_totalWeight", 0f);
		}
	}

	private static void ScaleFloats(Dictionary<object, Dictionary<string, float>> saved, object owner, float scale, string namePart)
	{
		Dictionary<string, float> known;
		if (!saved.TryGetValue(owner, out known))
		{
			known = new Dictionary<string, float>();
			FieldInfo[] fields = owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				if (fieldInfo.FieldType == typeof(float) && fieldInfo.Name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					known[fieldInfo.Name] = (float)fieldInfo.GetValue(owner);
				}
			}
			saved[owner] = known;
		}
		foreach (KeyValuePair<string, float> pair in known)
		{
			FieldInfo fieldInfo2 = owner.GetType().GetField(pair.Key, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo2 != null)
			{
				fieldInfo2.SetValue(owner, pair.Value * scale);
			}
		}
	}

	private static void RestoreFloats(Dictionary<object, Dictionary<string, float>> saved)
	{
		if (saved.Count == 0)
		{
			return;
		}
		foreach (KeyValuePair<object, Dictionary<string, float>> entry in saved)
		{
			if (entry.Key == null)
			{
				continue;
			}
			foreach (KeyValuePair<string, float> pair in entry.Value)
			{
				FieldInfo fieldInfo = entry.Key.GetType().GetField(pair.Key, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (fieldInfo != null)
				{
					fieldInfo.SetValue(entry.Key, pair.Value);
				}
			}
		}
		saved.Clear();
	}

	private static void ScaleDamage(object shared)
	{
		FieldInfo fieldInfo = shared.GetType().GetField("m_damages", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (fieldInfo == null)
		{
			return;
		}
		object box = fieldInfo.GetValue(shared);
		if (box == null)
		{
			return;
		}
		Dictionary<string, float> known;
		if (!damageBase.TryGetValue(shared, out known))
		{
			known = new Dictionary<string, float>();
			FieldInfo[] fields = box.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo field in fields)
			{
				if (field.FieldType == typeof(float))
				{
					known[field.Name] = (float)field.GetValue(box);
				}
			}
			damageBase[shared] = known;
		}
		foreach (KeyValuePair<string, float> pair in known)
		{
			FieldInfo field = box.GetType().GetField(pair.Key, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field == null)
			{
				continue;
			}
			float next = (instakill && !instakillSafe) ? 100000f : pair.Value * damageMul;
			field.SetValue(box, next);
		}
		if (instakillSafe)
		{
			FitBox(box, true);
		}
		else if (capDamage)
		{
			FitBox(box, false);
		}
		fieldInfo.SetValue(shared, box);
	}

	private static void RestoreDamage()
	{
		if (damageBase.Count == 0)
		{
			return;
		}
		foreach (KeyValuePair<object, Dictionary<string, float>> entry in damageBase)
		{
			if (entry.Key == null)
			{
				continue;
			}
			FieldInfo fieldInfo = entry.Key.GetType().GetField("m_damages", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo == null)
			{
				continue;
			}
			object box = fieldInfo.GetValue(entry.Key);
			if (box == null)
			{
				continue;
			}
			foreach (KeyValuePair<string, float> pair in entry.Value)
			{
				FieldInfo field = box.GetType().GetField(pair.Key, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null)
				{
					field.SetValue(box, pair.Value);
				}
			}
			fieldInfo.SetValue(entry.Key, box);
		}
		damageBase.Clear();
	}

	private static void ScaleTier(object shared)
	{
		FieldInfo fieldInfo = shared.GetType().GetField("m_toolTier", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (fieldInfo == null || fieldInfo.FieldType != typeof(int))
		{
			return;
		}
		if (!tierBase.ContainsKey(shared))
		{
			tierBase[shared] = (int)fieldInfo.GetValue(shared);
		}
		fieldInfo.SetValue(shared, 100);
	}

	private static void RestoreTier()
	{
		foreach (KeyValuePair<object, int> pair in tierBase)
		{
			if (pair.Key == null)
			{
				continue;
			}
			FieldInfo fieldInfo = pair.Key.GetType().GetField("m_toolTier", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo != null)
			{
				fieldInfo.SetValue(pair.Key, pair.Value);
			}
		}
		tierBase.Clear();
	}

	private static void FillDurability(object item)
	{
		MethodInfo method = item.GetType().GetMethod("GetMaxDurability", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		if (method == null)
		{
			return;
		}
		object obj = method.Invoke(item, null);
		if (obj is float)
		{
			FieldInfo field = item.GetType().GetField("m_durability", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null && field.FieldType == typeof(float))
			{
				field.SetValue(item, obj);
			}
		}
	}

	private static void ApplySkills()
	{
		object skills = Call(player, "GetSkills");
		IList list = SkillList(skills);
		if (list == null)
		{
			return;
		}
		bool scale = master && Math.Abs(skillMul - 1f) > 0.001f;
		foreach (object skill in list)
		{
			if (skill == null)
			{
				continue;
			}
			string key = SkillKey(skill);
			float acc = GetFloat(skill, "m_accumulator");
			float prior;
			if (scale && seenSkill.TryGetValue(key, out prior) && acc > prior)
			{
				acc = prior + (acc - prior) * skillMul;
				SetFloat(skill, "m_accumulator", acc);
			}
			seenSkill[key] = acc;
		}
	}

	private static void ApplyKeep()
	{
		if (!master || !keep)
		{
			keepArmed = false;
			keptItems.Clear();
			return;
		}
		object deadObj = Call(player, "IsDead");
		bool dead = deadObj is bool && (bool)deadObj;
		if (!dead)
		{
			CaptureKeep();
			keepArmed = true;
			return;
		}
		if (!keepArmed)
		{
			return;
		}
		object inventory = Call(player, "GetInventory");
		IList left = (inventory == null) ? null : (Call(inventory, "GetAllItems") as IList);
		if (left != null && left.Count > 0)
		{
			return;
		}
		RestoreKeep(inventory);
		keepArmed = false;
		tombTicks = 40;
		ClearNearTombs();
	}

	private static void CaptureKeep()
	{
		keptItems.Clear();
		keptSkills.Clear();
		object inventory = Call(player, "GetInventory");
		IList items = (inventory == null) ? null : (Call(inventory, "GetAllItems") as IList);
		if (items != null)
		{
			foreach (object item in items)
			{
				object clone = Call(item, "Clone");
				if (clone != null)
				{
					keptItems.Add(clone);
				}
			}
		}
		object skills = Call(player, "GetSkills");
		IList list = SkillList(skills);
		if (list == null)
		{
			return;
		}
		foreach (object skill in list)
		{
			if (skill != null)
			{
				keptSkills[SkillKey(skill)] = GetFloat(skill, "m_level");
			}
		}
	}

	private static void RestoreKeep(object inventory)
	{
		if (inventory != null)
		{
			for (int i = 0; i < keptItems.Count; i++)
			{
				Call(inventory, "AddItem", keptItems[i]);
			}
		}
		object skills = Call(player, "GetSkills");
		IList list = SkillList(skills);
		if (list == null)
		{
			return;
		}
		foreach (object skill in list)
		{
			if (skill == null)
			{
				continue;
			}
			float level;
			if (keptSkills.TryGetValue(SkillKey(skill), out level))
			{
				SetFloat(skill, "m_level", level);
			}
		}
	}

	private static void ClearNearTombs()
	{
		Type type = FindType("TombStone");
		if (type == null)
		{
			return;
		}
		UnityEngine.Object[] array = UnityEngine.Object.FindObjectsByType(type, (FindObjectsSortMode)0);
		if (array == null)
		{
			return;
		}
		Vector3 origin = PlayerPos();
		for (int i = 0; i < array.Length; i++)
		{
			Component component = array[i] as Component;
			if (component == null || Vector3.Distance(component.transform.position, origin) > 8f)
			{
				continue;
			}
			UnityEngine.Object.Destroy(component.gameObject);
		}
	}

	private static void ApplyStations()
	{
		Type type = FindType("CraftingStation");
		if (type == null)
		{
			return;
		}
		bool widen = master && ignoreStation;
		UnityEngine.Object[] array = UnityEngine.Object.FindObjectsByType(type, (FindObjectsSortMode)0);
		if (array == null)
		{
			return;
		}
		if (!widen && stationRange.Count == 0)
		{
			return;
		}
		for (int i = 0; i < array.Length; i++)
		{
			Component component = array[i] as Component;
			if (component == null)
			{
				continue;
			}
			FieldInfo fieldInfo = Field(component.GetType(), "m_range");
			if (fieldInfo == null || fieldInfo.FieldType != typeof(float))
			{
				continue;
			}
			int id = component.GetInstanceID();
			if (widen)
			{
				if (!stationRange.ContainsKey(id))
				{
					stationRange[id] = (float)fieldInfo.GetValue(component);
				}
				fieldInfo.SetValue(component, 80f);
			}
			else
			{
				float prior;
				if (stationRange.TryGetValue(id, out prior))
				{
					fieldInfo.SetValue(component, prior);
				}
			}
		}
		if (!widen)
		{
			stationRange.Clear();
		}
	}

	private static void ApplyFuelBypass()
	{
		if (!master || !ignoreInteract)
		{
			return;
		}
		KeepFueled();
	}

	private static IList SkillList(object skills)
	{
		if (skills == null)
		{
			return null;
		}
		FieldInfo fieldInfo = Field(skills.GetType(), "m_skillData");
		if (fieldInfo == null)
		{
			fieldInfo = Field(skills.GetType(), "m_skills");
		}
		if (fieldInfo == null)
		{
			return null;
		}
		return fieldInfo.GetValue(skills) as IList;
	}

	private static string SkillKey(object skill)
	{
		FieldInfo fieldInfo = Field(skill.GetType(), "m_skill");
		if (fieldInfo != null && fieldInfo.GetValue(skill) != null)
		{
			return fieldInfo.GetValue(skill).ToString();
		}
		return skill.GetHashCode().ToString();
	}

	private static object FieldGet(object target, string name)
	{
		FieldInfo fieldInfo = Field(target.GetType(), name);
		if (fieldInfo == null)
		{
			return null;
		}
		return fieldInfo.GetValue(target);
	}

	private static bool BoolField(object target, string name)
	{
		FieldInfo fieldInfo = Field(target.GetType(), name);
		return fieldInfo != null && fieldInfo.FieldType == typeof(bool) && (bool)fieldInfo.GetValue(target);
	}
}
