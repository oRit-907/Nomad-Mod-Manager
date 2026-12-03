using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;

namespace NomadModManager;

internal static class HostPrefs
{
	private static ConfigEntry<string> _notRequired;

	private static ConfigEntry<string> _shareSettings;

	private static void Bind()
	{
		if (_notRequired == null)
		{
			ConfigFile config = ((BaseUnityPlugin)ModManagerPlugin.I).Config;
			_notRequired = config.Bind<string>("Multiplayer", "NotRequired", "", "When you host: mods that change multiplayer which guests don't have to have (comma-separated; managed in Mods > Multiplayer).");
			_shareSettings = config.Bind<string>("Multiplayer", "ShareSettings", "", "When you host: mods whose settings guests use while they're in your game (comma-separated; managed in Mods > Multiplayer).");
		}
	}

	public static string KeyOf(ModEntry m)
	{
		if (m.NexusId <= 0)
		{
			return "~" + ModCatalog.NameKey(m.Name);
		}
		return "#" + m.NexusId;
	}

	private static HashSet<string> Set(ConfigEntry<string> e)
	{
		return new HashSet<string>(from x in (e.Value ?? "").Split(new char[1] { ',' })
			select x.Trim() into x
			where x.Length > 0
			select x, StringComparer.OrdinalIgnoreCase);
	}

	private static void Put(ConfigEntry<string> e, string key, bool on)
	{
		HashSet<string> hashSet = Set(e);
		if (on)
		{
			hashSet.Add(key);
		}
		else
		{
			hashSet.Remove(key);
		}
		e.Value = string.Join(",", hashSet.OrderBy((string x) => x).ToArray());
		LobbyMods.Changed();
	}

	public static bool IsRequired(SharedMod m)
	{
		Bind();
		return !Set(_notRequired).Contains(m.Key);
	}

	public static bool IsRequired(ModEntry m)
	{
		Bind();
		return !Set(_notRequired).Contains(KeyOf(m));
	}

	public static void SetRequired(ModEntry m, bool on)
	{
		Bind();
		Put(_notRequired, KeyOf(m), !on);
	}

	public static bool SharesSettings(ModEntry m)
	{
		Bind();
		return Set(_shareSettings).Contains(KeyOf(m));
	}

	public static void SetShareSettings(ModEntry m, bool on)
	{
		Bind();
		Put(_shareSettings, KeyOf(m), on);
	}
}
