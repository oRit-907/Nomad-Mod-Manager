using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using NomadModManager;
using UnityEngine;

namespace AkoRit;

internal static class MmMatch
{
	private static bool tried;

	private static Dictionary<int, string[]> siteDlls;

	private static Dictionary<string, string[]> localDlls;

	private static FieldInfo siteField;

	public static void Tick()
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected O, but got Unknown
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Expected O, but got Unknown
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Expected O, but got Unknown
		if (tried)
		{
			return;
		}
		tried = true;
		try
		{
			siteDlls = new Dictionary<int, string[]>();
			localDlls = new Dictionary<string, string[]>();
			Harmony val = new Harmony("akorit.nomadmodmanager.match");
			val.Patch((MethodBase)typeof(SiteMod).GetMethod("Parse", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic), (HarmonyMethod)null, new HarmonyMethod(typeof(MmMatch).GetMethod("ParsePost")), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			val.Patch((MethodBase)typeof(ModCatalog).GetProperty("NexusOnlyNames", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetGetMethod(nonPublic: true), (HarmonyMethod)null, new HarmonyMethod(typeof(MmMatch).GetMethod("NamesPost")), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			val.Patch((MethodBase)typeof(ModCatalog).GetMethod("CrossCheck", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), new HarmonyMethod(typeof(MmMatch).GetMethod("CrossPre")), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			siteField = typeof(ModCatalog).GetField("_site", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[Nomad Mod Manager] matching mods by their files: " + ex.Message));
		}
	}

	public static void ParsePost(JToken t, SiteMod __result)
	{
		try
		{
			if (__result == null || t == null)
			{
				return;
			}
			JToken obj = t[(object)"dlls"];
			JArray val = (JArray)(object)((obj is JArray) ? obj : null);
			if (val != null)
			{
				string[] array = new string[((JContainer)val).Count];
				for (int i = 0; i < ((JContainer)val).Count; i++)
				{
					array[i] = ModCatalog.NameKey((string)val[i]);
				}
				siteDlls[__result.Id] = array;
			}
		}
		catch
		{
		}
	}

	public static void NamesPost(ModCatalog __instance, ref IEnumerable<string> __result)
	{
		try
		{
			List<string> list = new List<string>();
			IEnumerator enumerator = ((IEnumerable)__result).GetEnumerator();
			while (enumerator.MoveNext())
			{
				list.Add((string)enumerator.Current);
			}
			List<ModEntry> mods = __instance.Mods;
			for (int i = 0; i < mods.Count; i++)
			{
				if (list.Count >= 190)
				{
					break;
				}
				ModEntry modEntry = mods[i];
				if (modEntry.SiteId > 0 || modEntry.IsSelf)
				{
					continue;
				}
				string[] array = Local(modEntry);
				for (int j = 0; j < array.Length && j < 4; j++)
				{
					string item = array[j] + "~dll";
					if (array[j].Length >= 3 && !list.Contains(item))
					{
						list.Add(item);
					}
				}
			}
			__result = list;
		}
		catch
		{
		}
	}

	public static void CrossPre(ModCatalog __instance, ModEntry m)
	{
		try
		{
			if (m == null || m.SiteId > 0 || m.IsSelf || siteField == null || !(siteField.GetValue(__instance) is IDictionary { Count: not 0 } dictionary))
			{
				return;
			}
			string[] array = Local(m);
			if (array.Length == 0)
			{
				return;
			}
			SiteMod siteMod = null;
			int num = 0;
			IEnumerator enumerator = dictionary.Values.GetEnumerator();
			while (enumerator.MoveNext())
			{
				if (!(enumerator.Current is SiteMod siteMod2) || !siteDlls.TryGetValue(siteMod2.Id, out var value) || value.Length == 0)
				{
					continue;
				}
				bool flag = false;
				for (int i = 0; i < value.Length; i++)
				{
					if (flag)
					{
						break;
					}
					for (int j = 0; j < array.Length; j++)
					{
						if (value[i] == array[j] && !Shared(value[i], siteMod2.Id))
						{
							flag = true;
							break;
						}
					}
				}
				if (flag)
				{
					siteMod = siteMod2;
					num++;
				}
			}
			if (num == 1)
			{
				if (m.NexusId == 0 && siteMod.NexusId > 0)
				{
					m.NexusId = siteMod.NexusId;
				}
				if (m.Author.Length == 0 || m.Author == "Unknown author")
				{
					m.Author = siteMod.Author;
				}
				if (ModCatalog.NameKey(m.Name) != ModCatalog.NameKey(siteMod.Name) && m.NexusId == 0)
				{
					m.Name = siteMod.Name;
				}
			}
		}
		catch
		{
		}
	}

	public static bool Shared(string key, int owner)
	{
		IEnumerator enumerator = siteDlls.Keys.GetEnumerator();
		while (enumerator.MoveNext())
		{
			int num = (int)enumerator.Current;
			if (num == owner)
			{
				continue;
			}
			string[] array = siteDlls[num];
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i] == key)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static string[] Local(ModEntry m)
	{
		string text = m.Full ?? "";
		if (localDlls.TryGetValue(text, out var value))
		{
			return value;
		}
		List<string> list = new List<string>();
		try
		{
			if (m.IsFolder && Directory.Exists(text))
			{
				string[] files = Directory.GetFiles(text, "*.dll", SearchOption.AllDirectories);
				for (int i = 0; i < files.Length; i++)
				{
					if (list.Count >= 8)
					{
						break;
					}
					list.Add(ModCatalog.NameKey(Path.GetFileNameWithoutExtension(files[i])));
				}
			}
			else
			{
				string fileName = Path.GetFileName(text);
				int num = fileName.IndexOf(".dll", StringComparison.OrdinalIgnoreCase);
				if (num > 0)
				{
					list.Add(ModCatalog.NameKey(fileName.Substring(0, num)));
				}
			}
		}
		catch
		{
		}
		value = list.ToArray();
		localDlls[text] = value;
		return value;
	}
}
