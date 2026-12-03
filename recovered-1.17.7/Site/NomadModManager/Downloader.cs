using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BepInEx;
using UnityEngine;

namespace NomadModManager;

internal static class Downloader
{
	public static readonly Version MinVersion = new Version(2, 4, 0);

	private static string _cached;

	private static float _nextSearch;

	public static readonly Version QueueVersion = new Version(2, 6, 8);

	private static bool _canQueue;

	private static float _canQueueUntil;

	public static readonly Version VersionPickVersion = new Version(2, 13, 0);

	public static readonly Version EndorseVersion = new Version(2, 7, 2);

	public static readonly Version CheckOnlyVersion = new Version(3, 0, 0);

	private static string RegFile
	{
		get
		{
			string text = Path.Combine(Pending.Dir(Paths.GameRootPath), "downloader.txt");
			try
			{
				string text2 = Path.Combine(Pending.LegacyDir(Paths.GameRootPath), "downloader.txt");
				if (File.Exists(text2))
				{
					Directory.CreateDirectory(Path.GetDirectoryName(text));
					if (File.Exists(text))
					{
						File.Delete(text);
					}
					File.Move(text2, text);
				}
			}
			catch
			{
			}
			return text;
		}
	}

	public static string ExePath
	{
		get
		{
			if (_cached != null && File.Exists(_cached))
			{
				return _cached;
			}
			try
			{
				if (File.Exists(RegFile))
				{
					string text = File.ReadAllText(RegFile).Trim();
					if (text.Length > 0 && File.Exists(text))
					{
						return _cached = text;
					}
				}
			}
			catch
			{
			}
			if (Time.realtimeSinceStartup < _nextSearch)
			{
				return null;
			}
			_nextSearch = Time.realtimeSinceStartup + 30f;
			string text2 = Search();
			if (text2 != null)
			{
				_cached = text2;
				try
				{
					Directory.CreateDirectory(Pending.Dir(Paths.GameRootPath));
					File.WriteAllText(RegFile, text2);
				}
				catch
				{
				}
				ModManagerPlugin.Log.LogInfo((object)("Found Nomad Mod Downloader at " + text2));
			}
			return text2;
		}
	}

	public static bool Available => ExePath != null;

	public static bool IsStoreCopy
	{
		get
		{
			string exePath = ExePath;
			if (exePath != null)
			{
				return exePath.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0;
			}
			return false;
		}
	}

	public static bool CanQueue
	{
		get
		{
			if (Time.realtimeSinceStartup < _canQueueUntil)
			{
				return _canQueue;
			}
			_canQueueUntil = Time.realtimeSinceStartup + 10f;
			string exePath = ExePath;
			int num;
			if (exePath != null)
			{
				Version version = VersionOf(exePath);
				if ((object)version != null)
				{
					num = ((version >= QueueVersion) ? 1 : 0);
					goto IL_0043;
				}
			}
			num = 0;
			goto IL_0043;
			IL_0043:
			_canQueue = (byte)num != 0;
			return (byte)num != 0;
		}
	}

	public static bool CanPickVersion
	{
		get
		{
			string exePath = ExePath;
			if (exePath != null)
			{
				Version version = VersionOf(exePath);
				if ((object)version != null)
				{
					return version >= VersionPickVersion;
				}
			}
			return false;
		}
	}

	public static bool CanEndorse
	{
		get
		{
			string exePath = ExePath;
			if (exePath != null)
			{
				Version version = VersionOf(exePath);
				if ((object)version != null && version >= EndorseVersion)
				{
					return version < CheckOnlyVersion;
				}
			}
			return false;
		}
	}

	public static bool InstallsMods
	{
		get
		{
			string exePath = ExePath;
			if (exePath != null)
			{
				Version version = VersionOf(exePath);
				if ((object)version != null)
				{
					return version < CheckOnlyVersion;
				}
				return true;
			}
			return false;
		}
	}

	public static void Register(string exe)
	{
		_cached = exe;
		try
		{
			Directory.CreateDirectory(Pending.Dir(Paths.GameRootPath));
			File.WriteAllText(RegFile, exe);
		}
		catch
		{
		}
	}

	public static Version VersionOf(string exe)
	{
		try
		{
			FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(exe);
			if (versionInfo.FileMajorPart > 0 || versionInfo.FileMinorPart > 0)
			{
				return new Version(versionInfo.FileMajorPart, versionInfo.FileMinorPart, versionInfo.FileBuildPart);
			}
		}
		catch
		{
		}
		try
		{
			string path = Path.Combine(Pending.Dir(Paths.GameRootPath), "downloader-version.txt");
			string text = Path.Combine(Pending.LegacyDir(Paths.GameRootPath), "downloader-version.txt");
			if (File.Exists(text))
			{
				path = text;
			}
			if (exe.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0 && File.Exists(path))
			{
				return new Version(File.ReadAllText(path).Trim());
			}
		}
		catch
		{
		}
		return null;
	}

	public static bool IsOutdated(out Version have)
	{
		have = null;
		string exePath = ExePath;
		if (exePath == null)
		{
			return false;
		}
		have = VersionOf(exePath);
		if (have != null)
		{
			return have < MinVersion;
		}
		return false;
	}

	private static string Search()
	{
		string path = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
		string text = Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "";
		List<string> list = new List<string>();
		string[] array = new string[9]
		{
			Path.Combine(path, "Desktop"),
			Path.Combine(path, "Downloads"),
			Path.Combine(path, "Documents"),
			Path.Combine(path, "OneDrive\\Desktop"),
			Path.Combine(path, "OneDrive\\Documents"),
			Path.Combine(text, "Programs"),
			Path.Combine(Path.Combine(text, "Programs"), "NomadModDownloader"),
			Environment.GetEnvironmentVariable("ProgramFiles") ?? "",
			Paths.GameRootPath
		};
		foreach (string text2 in array)
		{
			if (text2.Length > 0 && Directory.Exists(text2))
			{
				list.Add(text2);
			}
		}
		string text3 = Path.Combine(Path.Combine(Path.Combine(text, "Microsoft"), "WindowsApps"), "NomadModDownloader.exe");
		if (text.Length > 0 && File.Exists(text3))
		{
			return text3;
		}
		string text4 = null;
		Version version = null;
		foreach (string item in list)
		{
			foreach (string item2 in FindIn(item, 2))
			{
				Version version2 = VersionOf(item2) ?? new Version(0, 0);
				if (text4 == null || version2 > version)
				{
					text4 = item2;
					version = version2;
				}
			}
		}
		return text4;
	}

	private static IEnumerable<string> FindIn(string dir, int depth)
	{
		string[] array = new string[0];
		string[] dirs = new string[0];
		try
		{
			array = Directory.GetFiles(dir, "NomadModDownloader*.exe").Concat(Directory.GetFiles(dir, "CheckBepInEx*.exe")).ToArray();
		}
		catch
		{
		}
		string[] array2 = array;
		foreach (string text in array2)
		{
			string fileName = Path.GetFileName(text);
			if (!fileName.EndsWith(".old.exe", StringComparison.OrdinalIgnoreCase) && !fileName.EndsWith(".new.exe", StringComparison.OrdinalIgnoreCase))
			{
				yield return text;
			}
		}
		if (depth <= 0)
		{
			yield break;
		}
		try
		{
			dirs = Directory.GetDirectories(dir);
		}
		catch
		{
		}
		array2 = dirs;
		foreach (string text2 in array2)
		{
			string fileName2 = Path.GetFileName(text2);
			if (fileName2.StartsWith(".") || fileName2.Equals("node_modules", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			foreach (string item in FindIn(text2, depth - 1))
			{
				yield return item;
			}
		}
	}

	public static bool Show()
	{
		string exePath = ExePath;
		if (exePath == null)
		{
			return false;
		}
		try
		{
			Process.Start(new ProcessStartInfo(exePath, "")
			{
				UseShellExecute = true,
				WorkingDirectory = Path.GetDirectoryName(exePath)
			});
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static bool Install(int modId)
	{
		return Run("--game-install " + modId, $"install mod {modId}");
	}

	public static bool InstallFile(int modId, int fileId)
	{
		return Run($"--game-install {modId}:{fileId}", $"install file {fileId} of mod {modId}");
	}

	public static bool InstallMany(IEnumerable<int> modIds)
	{
		List<int> list = modIds.Where((int i) => i > 0).Distinct().ToList();
		if (list.Count == 0)
		{
			return true;
		}
		if (list.Count == 1)
		{
			return Install(list[0]);
		}
		return Run("--game-install " + string.Join(",", list.Select((int i) => i.ToString()).ToArray()), $"install {list.Count} mods");
	}

	public static bool InstallVersions(IEnumerable<(int ModId, string Version)> mods)
	{
		List<string> list = (from m in mods
			where m.ModId > 0
			group m by m.ModId into g
			select g.First() into m
			select m.ModId + (string.IsNullOrEmpty(m.Version) ? "" : ("@" + new string(m.Version.Where((char c) => char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_' || c == '+').ToArray())))).ToList();
		if (list.Count == 0)
		{
			return true;
		}
		return Run("--game-install " + string.Join(",", list.ToArray()), $"install {list.Count} mod(s) on exact versions");
	}

	public static bool ShowCheck()
	{
		if (!CanQueue)
		{
			return Show();
		}
		return Run("--game-check", "open Check BepInEx");
	}

	public static bool Endorse(int modId)
	{
		return Run($"--game-endorse {modId}", $"endorse mod {modId}");
	}

	private static bool Run(string args, string what)
	{
		string exePath = ExePath;
		if (exePath == null)
		{
			return false;
		}
		if ((args.StartsWith("--game-install") || args.StartsWith("--game-endorse")) && !InstallsMods)
		{
			return false;
		}
		try
		{
			Process.Start(new ProcessStartInfo(exePath, args)
			{
				UseShellExecute = true,
				WorkingDirectory = Path.GetDirectoryName(exePath)
			});
			ModManagerPlugin.Log.LogInfo((object)("Asked Check BepInEx (Nomad Mod Downloader) to " + what + "."));
			return true;
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("Couldn't start Check BepInEx: " + ex.Message));
			return false;
		}
	}
}
