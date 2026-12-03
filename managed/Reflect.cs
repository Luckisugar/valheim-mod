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
	private static readonly Dictionary<string, Type> typeCache = new Dictionary<string, Type>();

	// Does not log or cache. EpicLoot is optional, so a miss must stay quiet.
	private static Type Quiet(string name)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			Type type = null;
			try
			{
				type = assemblies[i].GetType(name, false);
			}
			catch
			{
				continue;
			}
			if (type != null)
			{
				return type;
			}
		}
		return null;
	}

	private static Type FindType(string name)
	{
		Type cached;
		if (typeCache.TryGetValue(name, out cached))
		{
			return cached;
		}
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			Type type = null;
			try
			{
				type = assembly.GetType(name, false);
			}
			catch
			{
				continue;
			}
			if (type != null)
			{
				typeCache[name] = type;
				return type;
			}
		}
		typeCache[name] = null;
		Log("type missing " + name);
		return null;
	}

	private static object Instance(string typeName)
	{
		return StaticField(FindType(typeName), "instance");
	}

	private static object StaticField(Type type, string name)
	{
		if (type == null)
		{
			return null;
		}
		FieldInfo fieldInfo = Field(type, name);
		if (fieldInfo != null)
		{
			return fieldInfo.GetValue(null);
		}
		PropertyInfo property = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (property != null)
		{
			return property.GetValue(null, null);
		}
		return null;
	}

	private static FieldInfo Field(Type type, string name)
	{
		while (type != null)
		{
			FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field;
			}
			type = type.BaseType;
		}
		return null;
	}

	private static void SetBool(object target, string name, bool value)
	{
		FieldInfo fieldInfo = Field(target.GetType(), name);
		if (fieldInfo != null && fieldInfo.FieldType == typeof(bool))
		{
			fieldInfo.SetValue(target, value);
		}
	}

	private static void SetFloat(object target, string name, float value)
	{
		FieldInfo fieldInfo = Field(target.GetType(), name);
		if (fieldInfo != null && fieldInfo.FieldType == typeof(float))
		{
			fieldInfo.SetValue(target, value);
		}
	}

	private static float GetFloat(object target, string name)
	{
		FieldInfo fieldInfo = Field(target.GetType(), name);
		if (fieldInfo != null && fieldInfo.FieldType == typeof(float))
		{
			return (float)fieldInfo.GetValue(target);
		}
		return 0f;
	}

	private static object Call(object target, string name, params object[] args)
	{
		if (target == null)
		{
			return null;
		}
		Type type = target.GetType();
		while (type != null)
		{
			MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.Name != name)
				{
					continue;
				}
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length != args.Length)
				{
					continue;
				}
				bool flag = true;
				for (int j = 0; j < parameters.Length; j++)
				{
					if (args[j] != null && !parameters[j].ParameterType.IsInstanceOfType(args[j]) && parameters[j].ParameterType != args[j].GetType())
					{
						flag = false;
					}
				}
				if (flag)
				{
					return methodInfo.Invoke(target, args);
				}
			}
			type = type.BaseType;
		}
		return null;
	}

	public static void Log(string text)
	{
		try
		{
			Process currentProcess = Process.GetCurrentProcess();
			string directoryName = Path.GetDirectoryName(currentProcess.MainModule.FileName);
			string path = Path.Combine(directoryName, "valheim-mod.log");
			byte[] bytes = Encoding.UTF8.GetBytes(DateTime.Now.ToString("HH:mm:ss ") + text + "\r\n");
			using (FileStream stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
			{
				stream.Write(bytes, 0, bytes.Length);
			}
		}
		catch
		{
		}
	}

	public static void Note(string text)
	{
		Log(text);
		ValheimMenu.Status(text);
	}
}
