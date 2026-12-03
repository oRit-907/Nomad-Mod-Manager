using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NomadModManager;

internal static class Conflicts
{
	internal sealed class Clash
	{
		public string Method = "";

		public List<string> Owners = new List<string>();
	}

	private static List<Clash> _cache;

	private static float _at = -100f;

	public static List<Clash> All()
	{
		if (_cache != null && Time.realtimeSinceStartup - _at < 15f)
		{
			return _cache;
		}
		_at = Time.realtimeSinceStartup;
		List<Clash> list = new List<Clash>();
		try
		{
			foreach (MethodBase item in Harmony.GetAllPatchedMethods().ToList())
			{
				Patches patchInfo = Harmony.GetPatchInfo(item);
				if (patchInfo != null)
				{
					List<string> list2 = patchInfo.Prefixes.Select((Patch p) => p.owner).Concat(patchInfo.Transpilers.Select((Patch p) => p.owner)).Where(IsModOwner)
						.Distinct<string>(StringComparer.OrdinalIgnoreCase)
						.ToList();
					List<string> list3 = list2.Concat(patchInfo.Postfixes.Select((Patch p) => p.owner).Where(IsModOwner)).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToList();
					int num = patchInfo.Transpilers.Select((Patch p) => p.owner).Where(IsModOwner).Distinct<string>(StringComparer.OrdinalIgnoreCase)
						.Count();
					if (list2.Count >= 2 || (num >= 1 && list3.Count >= 2))
					{
						list.Add(new Clash
						{
							Method = (item.DeclaringType?.Name ?? "?") + "." + item.Name,
							Owners = list3
						});
					}
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogDebug((object)("Conflict scan: " + ex.Message));
			}
		}
		return _cache = list;
	}

	private static bool IsModOwner(string owner)
	{
		if (!string.IsNullOrEmpty(owner) && !owner.StartsWith("BepInEx", StringComparison.OrdinalIgnoreCase) && !owner.StartsWith("IgniteLoader", StringComparison.OrdinalIgnoreCase) && !owner.StartsWith("HarmonyX", StringComparison.OrdinalIgnoreCase) && owner.IndexOf("nomadmodmanager", StringComparison.OrdinalIgnoreCase) < 0 && owner.IndexOf("unitycompat", StringComparison.OrdinalIgnoreCase) < 0 && owner.IndexOf("bepinex5compat", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return owner.IndexOf("bepinex6compat", StringComparison.OrdinalIgnoreCase) < 0;
		}
		return false;
	}

	private static bool Owns(ModEntry m, string owner)
	{
		return m.Guids.Any((string g) => owner.Equals(g, StringComparison.OrdinalIgnoreCase) || owner.StartsWith(g + ".", StringComparison.OrdinalIgnoreCase) || (owner.StartsWith(g, StringComparison.OrdinalIgnoreCase) && g.Length >= 8));
	}

	public static List<(string Other, List<string> Methods)> For(ModEntry m, IEnumerable<ModEntry> mods)
	{
		if (m.Guids.Count == 0)
		{
			return new List<(string, List<string>)>();
		}
		Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
		List<ModEntry> source = mods.ToList();
		foreach (Clash item in All())
		{
			if (!item.Owners.Any((string owner) => Owns(m, owner)))
			{
				continue;
			}
			foreach (string o in item.Owners.Where((string owner) => !Owns(m, owner)))
			{
				string key = source.FirstOrDefault((ModEntry x) => x != m && Owns(x, o))?.Name ?? NameOfOwner(o);
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<string>());
				}
				if (!value.Contains(item.Method))
				{
					value.Add(item.Method);
				}
			}
		}
		return dictionary.Select((KeyValuePair<string, List<string>> kv) => (Key: kv.Key, Value: kv.Value)).ToList();
	}

	private static string NameOfOwner(string owner)
	{
		foreach (KeyValuePair<string, PluginInfo> plugin in Bep.Plugins)
		{
			if (owner.StartsWith(plugin.Key, StringComparison.OrdinalIgnoreCase))
			{
				return plugin.Value.Metadata.Name;
			}
		}
		foreach (Bep.Other otherPlugin in Bep.OtherPlugins)
		{
			if (owner.StartsWith(otherPlugin.Guid, StringComparison.OrdinalIgnoreCase))
			{
				return otherPlugin.Name;
			}
		}
		return owner;
	}
}
