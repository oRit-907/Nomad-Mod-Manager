using System;
using System.Linq;

namespace NomadModManager;

public static class NomadNet
{
	public static bool Online => LobbyMods.InLobby;

	public static bool IsHost => LobbyMods.IsHost;

	public static bool HostKnown
	{
		get
		{
			if (LobbyMods.Host == null)
			{
				return LobbyMods.Players.Any((LobbyMods.Player p) => p.IsHost && !p.IsMe && p.Mods != null);
			}
			return true;
		}
	}

	public static bool HostHas(string pluginGuid)
	{
		ModEntry modEntry = ModFor(pluginGuid);
		if (modEntry != null)
		{
			return NetGuard.HostHas(modEntry);
		}
		return false;
	}

	public static bool SafeToSend(string pluginGuid)
	{
		if (Online && !IsHost)
		{
			return HostHas(pluginGuid);
		}
		return true;
	}

	public static string[] PlayersWith(string pluginGuid)
	{
		ModEntry m = ModFor(pluginGuid);
		if (m == null)
		{
			return new string[0];
		}
		string key = ModCatalog.NameKey(m.Name);
		return (from p in LobbyMods.Players
			where p.Mods != null && p.Mods.Any((SharedMod x) => (m.NexusId > 0 && x.Id == m.NexusId) || ModCatalog.NameKey(x.Name) == key)
			select p.Name).ToArray();
	}

	private static ModEntry ModFor(string guid)
	{
		return ModManagerPlugin.I?.Catalog?.Mods.FirstOrDefault((ModEntry m) => m.Guids.Any((string g) => string.Equals(g, guid, StringComparison.OrdinalIgnoreCase)));
	}
}
