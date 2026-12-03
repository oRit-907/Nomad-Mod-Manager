using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using NomadDrive.Features.Restoration;
using NomadModManager;
using UnityEngine;
using Object = UnityEngine.Object;
using Logger = BepInEx.Logging.Logger;

namespace AkoRit;

internal static class MmQuiet
{
	private static bool skipping;

	private static long lastSig;

	private static float lastFull;

	private static int logged;

	private static ManualLogSource log;

	private static volatile bool sigBusy;

	private static volatile bool sigReady;

	private static long sigResult;

	private static List<SiteInstall> ownList;

	private static Dictionary<string, SiteInstall> owners;

	private static HashSet<Assembly> selfChecking;

	private static float selfAt;

	private static bool selfLogged;

	public static long Signature()
	{
		long num = 17L;
		string[] fileSystemEntries;
		try
		{
			fileSystemEntries = Directory.GetFileSystemEntries(Paths.PluginPath);
		}
		catch
		{
			return lastSig;
		}
		num = num * 31 + fileSystemEntries.Length;
		num = num * 31 + Stamp(Path.Combine(Path.Combine(Paths.PluginPath, "NomadModManager"), "data"));
		num = num * 31 + Stamp(Path.Combine(Path.Combine(Path.Combine(Paths.PluginPath, "NomadModManager"), "data"), "pending.txt"));
		num = num * 31 + Stamp(Path.Combine(Path.Combine(Paths.BepInExRootPath, "NomadModManager"), "pending.txt"));
		num = num * 31 + Stamp(Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NomadModDownloader"), "installed.json"));
		num = num * 31 + Count(Paths.ConfigPath, "*.nmm-new") + Count(Paths.PatcherPluginPath, "*.nmm-new");
		try
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			int num2 = 0;
			for (int i = 0; i < assemblies.Length; i++)
			{
				try
				{
					if (!assemblies[i].IsDynamic && !string.IsNullOrEmpty(assemblies[i].Location))
					{
						num2++;
					}
				}
				catch
				{
				}
			}
			num = num * 31 + num2;
		}
		catch
		{
		}
		for (int j = 0; j < fileSystemEntries.Length; j++)
		{
			try
			{
				if (Directory.Exists(fileSystemEntries[j]))
				{
					num = num * 31 + Count(fileSystemEntries[j], "*.nmm-new");
					string[] files = Directory.GetFiles(fileSystemEntries[j], "*.dll*");
					num = num * 31 + files.Length;
					for (int k = 0; k < files.Length; k++)
					{
						try
						{
							num = num * 31 + File.GetLastWriteTimeUtc(files[k]).Ticks + new FileInfo(files[k]).Length;
						}
						catch
						{
						}
					}
				}
				else if (fileSystemEntries[j].IndexOf(".dll", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					num = num * 31 + File.GetLastWriteTimeUtc(fileSystemEntries[j]).Ticks + new FileInfo(fileSystemEntries[j]).Length;
				}
			}
			catch
			{
			}
		}
		return num;
	}

	public static void SigWork()
	{
		try
		{
			sigResult = Signature();
			sigReady = true;
		}
		catch
		{
		}
		sigBusy = false;
	}

	public static long Stamp(string p)
	{
		try
		{
			if (File.Exists(p))
			{
				return File.GetLastWriteTimeUtc(p).Ticks + new FileInfo(p).Length;
			}
			if (Directory.Exists(p))
			{
				return Directory.GetLastWriteTimeUtc(p).Ticks;
			}
		}
		catch
		{
		}
		return 0L;
	}

	public static long Count(string dir, string pattern)
	{
		try
		{
			return Directory.Exists(dir) ? Directory.GetFiles(dir, pattern).Length : 0;
		}
		catch
		{
			return 0L;
		}
	}

	public static SiteInstall OwnerOf(List<SiteInstall> installed, string rel)
	{
		if (installed == null || rel == null)
		{
			return null;
		}
		if (installed != ownList || owners == null)
		{
			owners = new Dictionary<string, SiteInstall>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < installed.Count; i++)
			{
				SiteInstall siteInstall = installed[i];
				if (siteInstall == null || siteInstall.Files == null)
				{
					continue;
				}
				for (int j = 0; j < siteInstall.Files.Count; j++)
				{
					string text = siteInstall.Files[j];
					if (!string.IsNullOrEmpty(text))
					{
						Own(text, siteInstall);
						if (text.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase))
						{
							Own(text.Substring(0, text.Length - 9), siteInstall);
						}
						for (int num = text.IndexOf('/'); num > 0; num = text.IndexOf('/', num + 1))
						{
							Own(text.Substring(0, num), siteInstall);
						}
					}
				}
			}
			ownList = installed;
		}
		string key = rel.Replace('\\', '/').Trim(new char[1] { '/' });
		if (!owners.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	public static void Own(string key, SiteInstall m)
	{
		if (!owners.ContainsKey(key))
		{
			owners[key] = m;
		}
	}

	public static bool MenuOpen()
	{
		try
		{
			ModManagerPlugin i = ModManagerPlugin.I;
			return (Object)(object)i != (Object)null && i.Menu != null && i.Menu.IsOpen;
		}
		catch
		{
			return false;
		}
	}

	public static void Note(string why, double ms)
	{
		if (logged >= 12)
		{
			return;
		}
		logged++;
		try
		{
			if (log == null)
			{
				log = Logger.CreateLogSource("Nomad Mod Manager");
			}
			log.LogInfo((object)("Mod scan (" + why + ") took " + ms.ToString("0") + " ms" + ((logged == 12) ? "; no more of these lines this session." : ".")));
		}
		catch
		{
		}
	}

	public static void PollRefresh(ModCatalog cat)
	{
		skipping = false;
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		bool flag = true;
		try
		{
			flag = cat.AtMainMenu == null || cat.AtMainMenu();
		}
		catch
		{
		}
		bool flag2 = MenuOpen();
		string text = null;
		long num;
		if (lastFull > 0f && !flag && !flag2)
		{
			if (!sigReady)
			{
				if (!sigBusy)
				{
					sigBusy = true;
					try
					{
						Thread thread = new Thread(SigWork);
						thread.IsBackground = true;
						thread.Priority = ThreadPriority.BelowNormal;
						thread.Name = "Nomad Mod Manager file check";
						thread.Start();
					}
					catch
					{
						sigBusy = false;
					}
				}
				skipping = true;
				return;
			}
			sigReady = false;
			num = sigResult;
			if (num == lastSig)
			{
				skipping = true;
				return;
			}
			text = "a mod's files changed";
		}
		else
		{
			sigReady = false;
			num = Signature();
			if (lastFull <= 0f)
			{
				text = "first";
			}
			else if (num != lastSig)
			{
				text = "a mod's files changed";
			}
			else if (realtimeSinceStartup - lastFull >= 30f)
			{
				text = "menu, every 30 s";
			}
		}
		if (text == null)
		{
			skipping = true;
			return;
		}
		lastSig = num;
		lastFull = realtimeSinceStartup;
		Stopwatch stopwatch = Stopwatch.StartNew();
		cat.Refresh();
		Note(text, stopwatch.Elapsed.TotalMilliseconds);
	}

	public static void PollStart(ModCatalog cat, bool force, bool liveOnly)
	{
		if (!skipping)
		{
			cat.StartNewMods(force, liveOnly);
		}
	}

	public static void PollApply(ModCatalog cat)
	{
		if (!skipping)
		{
			cat.ApplyWaiting();
		}
	}

	public static void FindSelfChecking()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (selfChecking != null && realtimeSinceStartup - selfAt < 10f && realtimeSinceStartup >= selfAt)
		{
			return;
		}
		selfAt = realtimeSinceStartup;
		HashSet<Assembly> hashSet = new HashSet<Assembly>();
		try
		{
			MethodInfo[] methods = typeof(RestorationNetworkSync).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			for (int i = 0; i < methods.Length; i++)
			{
				string name = methods[i].Name;
				if (name.IndexOf("ReceiveTexture", StringComparison.Ordinal) < 0 && name.IndexOf("SyncTexture", StringComparison.Ordinal) < 0)
				{
					continue;
				}
				Patches patchInfo = Harmony.GetPatchInfo((MethodBase)methods[i]);
				if (patchInfo == null)
				{
					continue;
				}
				foreach (Patch prefix in patchInfo.Prefixes)
				{
					if (prefix.PatchMethod != null && prefix.PatchMethod.DeclaringType != null)
					{
						hashSet.Add(prefix.PatchMethod.DeclaringType.Assembly);
					}
				}
				foreach (Patch postfix in patchInfo.Postfixes)
				{
					if (postfix.PatchMethod != null && postfix.PatchMethod.DeclaringType != null)
					{
						hashSet.Add(postfix.PatchMethod.DeclaringType.Assembly);
					}
				}
			}
		}
		catch
		{
		}
		selfChecking = hashSet;
		if (selfLogged || hashSet.Count <= 0)
		{
			return;
		}
		selfLogged = true;
		try
		{
			if (log == null)
			{
				log = Logger.CreateLogSource("Nomad Mod Manager");
			}
			List<string> list = new List<string>();
			foreach (Assembly item2 in hashSet)
			{
				ModEntry modEntry = NetGuard.ModFor(item2);
				string item = ((modEntry != null) ? modEntry.Name : item2.GetName().Name);
				if (!list.Contains(item))
				{
					list.Add(item);
				}
			}
			list.Sort(StringComparer.OrdinalIgnoreCase);
			log.LogInfo((object)("Mods that check for the host themselves (never paused when you join): " + string.Join(", ", list.ToArray()) + "."));
		}
		catch
		{
		}
	}

	public static bool SelfChecking(ModEntry m)
	{
		if (m == null)
		{
			return false;
		}
		FindSelfChecking();
		foreach (Assembly item in selfChecking)
		{
			try
			{
				if (NetGuard.ModFor(item) == m)
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	public static bool Pausable(ModEntry m)
	{
		if (NetCheck.AffectsCached(m))
		{
			return !SelfChecking(m);
		}
		return false;
	}

	public static bool HostHasOrSelf(ModEntry m)
	{
		if (!NetGuard.HostHas(m))
		{
			return SelfChecking(m);
		}
		return true;
	}
}
