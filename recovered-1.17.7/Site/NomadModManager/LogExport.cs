using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace NomadModManager;

internal static class LogExport
{
	public static string Run(ModCatalog cat)
	{
		string gameRootPath = Paths.GameRootPath;
		List<(string Name, byte[] Data)> files = new List<(string, byte[])>();
		Text("README.txt", Readme());
		Text("system.txt", SystemInfo2());
		Text("mods.txt", ModsText(cat));
		Text("errors-this-session.txt", string.Join("\n", (from e in SessionErrors.Read()
			select "[" + e.Level + "] " + e.Source + ": " + e.Text + ((e.Count > 1) ? $"  (x{e.Count})" : "")).ToArray()));
		Text("activity.txt", string.Join("\n", (from a in Activity.Recent(400)
			select a.Time.ToString("yyyy-MM-dd HH:mm:ss") + "  " + a.Text).ToArray()));
		Text("multiplayer.txt", Multiplayer());
		string dir = LoaderPaths.Dir;
		Copy(dir + "/LogOutput.log", StartupLog.LogPath);
		Copy(dir + "/LogOutput.log.1", Path.Combine(Paths.BepInExRootPath, "LogOutput.log.1"));
		if (LoaderPaths.IsIgnite)
		{
			Copy(dir + "/IgniteLoader.cfg", Paths.BepInExConfigPath);
			Copy(dir + "/LoaderStatus.txt", Path.Combine(Paths.BepInExRootPath, "LoaderStatus.txt"));
			Copy(dir + "/CompatibilityReport.txt", Path.Combine(Paths.BepInExRootPath, "CompatibilityReport.txt"));
		}
		else
		{
			Copy("BepInEx/BepInEx.cfg", Path.Combine(Paths.ConfigPath, "BepInEx.cfg"));
		}
		Copy("doorstop_config.ini", Path.Combine(gameRootPath, "doorstop_config.ini"));
		string text = null;
		try
		{
			text = Application.consoleLogPath;
		}
		catch
		{
		}
		Copy("Unity/Player.log", text);
		if (!string.IsNullOrEmpty(text))
		{
			Copy("Unity/Player-prev.log", Path.Combine(Path.GetDirectoryName(text) ?? "", "Player-prev.log"));
		}
		Copy("NomadModManager/pending.txt", Path.Combine(Pending.Dir(gameRootPath), "pending.txt"));
		string path = "NomadDrive-logs-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm") + ".zip";
		string text2 = null;
		try
		{
			text2 = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
		}
		catch
		{
		}
		if (string.IsNullOrEmpty(text2) || !Directory.Exists(text2))
		{
			text2 = gameRootPath;
		}
		string text3 = Path.Combine(text2, path);
		Zip.Write(text3, files);
		Activity.Add("Exported logs to " + text3);
		return text3;
		void Copy(string name, string text4)
		{
			try
			{
				if (string.IsNullOrEmpty(text4) || !File.Exists(text4))
				{
					return;
				}
				using FileStream stream = new FileStream(text4, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				using StreamReader streamReader = new StreamReader(stream);
				Text(name, streamReader.ReadToEnd());
			}
			catch (Exception ex)
			{
				Text(name + ".unreadable.txt", "Couldn't read " + text4 + ": " + ex.Message);
			}
		}
		void Text(string name, string text4)
		{
			files.Add((name, Encoding.UTF8.GetBytes(Redact(text4))));
		}
	}

	private static string Redact(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text ?? "";
		}
		string userName = Environment.UserName;
		if (!string.IsNullOrEmpty(userName) && userName.Length > 1)
		{
			text = text.Replace("\\" + userName + "\\", "\\<user>\\").Replace("/" + userName + "/", "/<user>/");
			string environmentVariable = Environment.GetEnvironmentVariable("USERPROFILE");
			if (!string.IsNullOrEmpty(environmentVariable))
			{
				text = text.Replace(environmentVariable, "C:\\Users\\<user>");
			}
		}
		return text;
	}

	private static string Readme()
	{
		return "Nomad Drive logs, exported by the Mods menu (Nomad Mod Manager 1.17.0) on " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ".\n\nSend this zip to the mod's author (Nexus Bugs tab, the website's Report a bug, or Discord).\nYour Windows user name was replaced with <user>.\n\nsystem.txt               game, Unity, mod loader and Windows versions\nmods.txt                 every mod: on/off, version, where it came from, its plugins, whether it changes multiplayer\nerrors-this-session.txt  errors and warnings from the mod log, grouped\nactivity.txt             installs, updates and switches made in the Mods menu\nmultiplayer.txt          the lobby, other players' mods, the last drop report, Safe join\n" + (LoaderPaths.Dir + "/LogOutput.log").PadRight(25) + "the full mod log of this session (.1 = the one before)\nUnity/Player.log         Unity's own log (Player-prev.log = the session before)\n";
	}

	private static string SystemInfo2()
	{
		StringBuilder sb = new StringBuilder();
		L("Game version", Application.version);
		L("Unity", Application.unityVersion);
		L(LoaderPaths.Name, LoaderPaths.IsIgnite ? LoaderPaths.Version : ("v" + typeof(Chainloader).Assembly.GetName().Version));
		L("Mods menu", "1.17.7");
		try
		{
			L("Windows", SystemInfo.operatingSystem);
			L("CPU", SystemInfo.processorType);
			L("RAM (MB)", SystemInfo.systemMemorySize);
			L("GPU", SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceVersion + ")");
		}
		catch
		{
		}
		L("Screen", Screen.width + "x" + Screen.height);
		L("Exported", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
		L("Time in game (s)", Mathf.RoundToInt(Time.realtimeSinceStartup));
		return sb.ToString();
		void L(string k, object v)
		{
			sb.Append(k.PadRight(22)).Append(v).Append('\n');
		}
	}

	private static string ModsText(ModCatalog cat)
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (cat != null)
		{
			foreach (ModEntry item in cat.Mods.OrderBy<ModEntry, string>((ModEntry m) => m.Name, StringComparer.OrdinalIgnoreCase))
			{
				string value = ((item.SiteId > 0) ? $"website #{item.SiteId} (file {item.SiteVersionId})" : ((item.NexusId > 0) ? $"Nexus #{item.NexusId}" : "installed by hand"));
				stringBuilder.Append(Profiles.IsOn(item) ? "[on]  " : "[off] ").Append(item.Name).Append("  v")
					.Append(item.Version.TrimStart('v', 'V'))
					.Append("  — ")
					.Append(value)
					.Append("  — by ")
					.Append(item.Author)
					.Append('\n');
				stringBuilder.Append("      state: ").Append(item.State).Append(item.InUse ? ", loaded" : "")
					.Append(item.UpdateAvailable ? (", update available (" + item.NexusVersion + ")") : "")
					.Append('\n');
				int num = NetCheck.Why(item);
				if (num != 0)
				{
					stringBuilder.Append("      multiplayer: ").Append(NetCheck.Explain(num)).Append('\n');
				}
				foreach (string dll in item.Dlls)
				{
					stringBuilder.Append("      dll: ").Append(Rel(dll)).Append('\n');
				}
				foreach (string guid in item.Guids)
				{
					stringBuilder.Append("      plugin: ").Append(guid).Append('\n');
				}
				if (item.Note.Length > 0)
				{
					stringBuilder.Append("      note: ").Append(item.Note).Append('\n');
				}
			}
		}
		stringBuilder.Append("\nLoaded plugins (BepInEx):\n");
		foreach (PluginInfo item2 in Chainloader.PluginInfos.Values.OrderBy((PluginInfo p) => p.Metadata.Name))
		{
			stringBuilder.Append("  ").Append(item2.Metadata.Name).Append(" ")
				.Append(item2.Metadata.Version)
				.Append("  [")
				.Append(item2.Metadata.GUID)
				.Append("]  ")
				.Append(Rel(item2.Location))
				.Append('\n');
		}
		return stringBuilder.ToString();
	}

	private static string Multiplayer()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("In a lobby: ").Append(LobbyMods.InLobby).Append((!LobbyMods.InLobby) ? "" : (LobbyMods.IsHost ? " (host)" : " (guest)"))
			.Append('\n');
		if (LobbyMods.Error != null)
		{
			stringBuilder.Append("Lobby check off: ").Append(LobbyMods.Error).Append('\n');
		}
		foreach (LobbyMods.Player player in LobbyMods.Players)
		{
			stringBuilder.Append("Player ").Append(player.Name).Append(player.IsHost ? " (host)" : "")
				.Append(player.IsMe ? " (you)" : "")
				.Append(": ")
				.Append((player.Mods == null) ? "no Mods menu" : string.Join(", ", player.Mods.Select((SharedMod m) => m.Name + " v" + m.Version + (m.Net ? " [mp]" : "")).ToArray()))
				.Append('\n');
		}
		stringBuilder.Append("Safe join: ").Append(SafeJoin.On ? "on" : "off").Append(SafeJoin.Engaged ? (", active — paused: " + string.Join(", ", SafeJoin.PausedMods.ToArray())) : "")
			.Append('\n');
		if (NetGuard.Held.Count > 0)
		{
			stringBuilder.Append("Held back this game: ").Append(string.Join(", ", NetGuard.Held.ToArray())).Append('\n');
		}
		DropReport last = JoinDoctor.Last;
		if (last != null)
		{
			stringBuilder.Append("\nLast drop: ").Append(last.When.ToString("HH:mm")).Append(" joining ")
				.Append(last.Host)
				.Append(" after ")
				.Append(Mathf.RoundToInt(last.Seconds))
				.Append(" s\n");
			stringBuilder.Append(last.Title).Append("\n").Append(last.Why)
				.Append('\n');
			foreach (string fix in last.Fixes)
			{
				stringBuilder.Append("- ").Append(fix).Append('\n');
			}
			foreach (string item in last.Log)
			{
				stringBuilder.Append("  ").Append(item).Append('\n');
			}
		}
		return stringBuilder.ToString();
	}

	private static string Rel(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return "";
		}
		string text = Paths.GameRootPath.TrimEnd('\\', '/');
		char directorySeparatorChar = Path.DirectorySeparatorChar;
		string text2 = text + directorySeparatorChar;
		if (!path.StartsWith(text2, StringComparison.OrdinalIgnoreCase))
		{
			return path;
		}
		return path.Substring(text2.Length);
	}
}
