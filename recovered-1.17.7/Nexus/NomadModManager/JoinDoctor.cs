using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using UnityEngine;

namespace NomadModManager;

internal static class JoinDoctor
{
	[CompilerGenerated]
	private static class _003C_003EO
	{
		public static Application.LogCallback _003C0_003E__OnLog;
	}

	public static DropReport Last;

	private static bool _hooked;

	private static bool _connected;

	private static bool _remoteBye;

	private static bool _lost;

	private static float _nextPlayersCopy;

	private static float _connectedAt;

	private static int _syncErrors;

	private static readonly List<string> Lines = new List<string>();

	private static PropertyInfo _clientConnected;

	private static PropertyInfo _serverActive;

	private static Func<bool> _isConnected;

	private static Func<bool> _isHost;

	private static LobbyInfo _hostInfo;

	private static List<LobbyMods.Player> _players = new List<LobbyMods.Player>();

	public static void Tick()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		try
		{
			if (!_hooked)
			{
				object obj = _003C_003EO._003C0_003E__OnLog;
				if (obj == null)
				{
					Application.LogCallback val = OnLog;
					_003C_003EO._003C0_003E__OnLog = val;
					obj = (object)val;
				}
				Application.logMessageReceived += (Application.LogCallback)obj;
				_hooked = true;
			}
			if (_clientConnected == null)
			{
				Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "Mirror");
				if (assembly == null)
				{
					return;
				}
				_clientConnected = assembly.GetType("Mirror.NetworkClient")?.GetProperty("isConnected", BindingFlags.Static | BindingFlags.Public);
				_serverActive = assembly.GetType("Mirror.NetworkServer")?.GetProperty("active", BindingFlags.Static | BindingFlags.Public);
				if (_clientConnected == null)
				{
					return;
				}
				_isConnected = SafeJoin.Getter(_clientConnected);
				_isHost = ((_serverActive != null) ? SafeJoin.Getter(_serverActive) : ((Func<bool>)(() => false)));
			}
			bool flag = !_isHost() && _isConnected();
			if (flag)
			{
				if (LobbyMods.Host != null)
				{
					_hostInfo = LobbyMods.Host;
				}
				if (LobbyMods.Players.Count > 0 && Time.realtimeSinceStartup >= _nextPlayersCopy)
				{
					_players = LobbyMods.Players.ToList();
					_nextPlayersCopy = Time.realtimeSinceStartup + 2f;
				}
			}
			if (flag && !_connected)
			{
				_connected = true;
				_connectedAt = Time.realtimeSinceStartup;
				_remoteBye = (_lost = false);
				_syncErrors = 0;
				Lines.Clear();
				NetGuard.ForgetHeld();
			}
			else if (!flag && _connected)
			{
				_connected = false;
				Diagnose(Time.realtimeSinceStartup - _connectedAt);
			}
		}
		catch
		{
		}
	}

	private static void OnLog(string text, string stack, LogType type)
	{
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Invalid comparison between Unknown and I4
		if (_connected && !string.IsNullOrEmpty(text))
		{
			string text2 = text.Trim();
			bool flag = false;
			if (text2 == "Disconnected." || text2.Contains("Received internal message: DISCONNECT"))
			{
				_remoteBye = true;
				flag = true;
			}
			if (text2.IndexOf("ConnectionLost", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("Timeout", StringComparison.Ordinal) >= 0)
			{
				_lost = true;
				flag = true;
			}
			if ((text2.Contains("OnDeserialize") || text2.Contains("Deserialize")) && (text2.Contains("mismatch") || text2.Contains("failed") || text2.Contains("Exception")))
			{
				_syncErrors++;
				flag = true;
			}
			if (text2.StartsWith("Held back "))
			{
				flag = true;
			}
			if ((int)type == 4)
			{
				flag = true;
			}
			if (flag && Lines.Count < 40)
			{
				Lines.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + ((text2.Length > 300) ? (text2.Substring(0, 300) + "…") : text2));
			}
		}
	}

	private static void Diagnose(float secs)
	{
		ModCatalog modCatalog = ModManagerPlugin.I?.Catalog;
		LobbyMods.Player player = _players.FirstOrDefault((LobbyMods.Player p) => p.IsHost && !p.IsMe);
		DropReport dropReport = new DropReport
		{
			When = DateTime.Now,
			Seconds = secs,
			Host = (player?.Name ?? "the host"),
			HostInfo = _hostInfo,
			Log = Lines.ToList()
		};
		List<SharedMod> source = ((modCatalog != null) ? LobbyMods.Mine(modCatalog) : new List<SharedMod>());
		List<SharedMod> list = _hostInfo?.Mods ?? player?.Mods?.Where((SharedMod m) => m.Net).ToList();
		List<ModEntry> list2 = modCatalog?.Mods.Where((ModEntry m) => !m.IsSelf && Profiles.IsOn(m) && NetCheck.Why(m) == 3).ToList() ?? new List<ModEntry>();
		if (_syncErrors > 0)
		{
			dropReport.Title = "The world didn't load the same on both sides";
			dropReport.Why = "Your game and the host's read the world differently. That happens when a mod that changes how the world is synced is on one side but not the other, or on different versions.";
			if (list2.Count > 0)
			{
				dropReport.Fixes.Add("Mods of yours that change world syncing: " + string.Join(", ", list2.Select((ModEntry m) => m.Name).ToArray()) + ". Make sure the host has the same version, or switch them off for this game.");
			}
		}
		else if (_remoteBye && secs < 15f)
		{
			dropReport.Title = "The host removed you right after you joined";
			dropReport.Why = "The host's game ended your connection within seconds. That's almost always mods: something your game sent the host's game didn't understand, or the host is set to remove players without the right mods.";
			if (NetGuard.Held.Count > 0)
			{
				dropReport.Fixes.Add("Held back so they couldn't get you kicked: " + string.Join(", ", NetGuard.Held.ToArray()) + ".");
			}
			if (list != null)
			{
				ModDiff modDiff = ModDiff.Of(source.Where((SharedMod m) => m.Net).ToList(), list);
				if (modDiff.TheyHaveNet.Any())
				{
					dropReport.Fixes.Add("The host has mods you don't: " + string.Join(", ", modDiff.TheyHaveNet.Select((SharedMod m) => m.Name).ToArray()) + ". Use Match host.");
				}
				if (modDiff.YouHaveNet.Any())
				{
					dropReport.Fixes.Add("You have mods the host doesn't: " + string.Join(", ", modDiff.YouHaveNet.Select((SharedMod m) => m.Name).ToArray()) + ". Match host switches them off for this game.");
				}
			}
			else
			{
				dropReport.Fixes.Add("The host doesn't have the Mods menu, so their mods can't be checked. Try switching off your mods marked with a red X, or ask the host which mods they use.");
			}
		}
		else if (_remoteBye)
		{
			dropReport.Title = "The host ended the game or removed you";
			dropReport.Why = $"You were in for {Mathf.RoundToInt(secs)} seconds, then the host's game closed the connection. The host may have quit, gone back to the menu or kicked you.";
		}
		else
		{
			if (!_lost)
			{
				return;
			}
			dropReport.Title = "The connection dropped";
			dropReport.Why = "The connection between you and the host stopped working (nothing came through for too long). This is usually the network, not mods.";
			dropReport.Fixes.Add("Try again, pick a game with a lower ping, or ask the host to check their connection.");
		}
		if (list2.Count > 0 && _syncErrors == 0 && list == null)
		{
			dropReport.Fixes.Add("Mods of yours that change world syncing (they must match the host): " + string.Join(", ", list2.Select((ModEntry m) => m.Name).ToArray()) + ".");
		}
		Last = dropReport;
		ManualLogSource log = ModManagerPlugin.Log;
		if (log != null)
		{
			log.LogInfo((object)("Join doctor: " + dropReport.Title + " — " + dropReport.Why));
		}
		ModManagerPlugin.I?.Menu?.Toast("Dropped from the game: " + dropReport.Title.ToLowerInvariant() + ". Open Mods > Multiplayer to see why.", good: false);
	}
}
