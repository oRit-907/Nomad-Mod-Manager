using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using Mono.Cecil;
using Mono.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal sealed class ModCatalog
{
	private readonly HashSet<string> _startupDlls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, HotVerdict> _verdicts = new Dictionary<string, HotVerdict>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> _hotLoaded = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, (long Size, DateTime Time, int Seen)> _settle = new Dictionary<string, (long, DateTime, int)>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, (DateTime Time, string Name, string Version)> _meta = new Dictionary<string, (DateTime, string, string)>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<int, (string Version, string Author, string Name, string Summary)> _nexus = new Dictionary<int, (string, string, string, string)>();

	private readonly Dictionary<int, SiteMod> _site = new Dictionary<int, SiteMod>();

	private JArray _downloaderManifest;

	private DateTime _manifestTime;

	public bool AutoStart = true;

	private readonly Dictionary<string, (DateTime Time, bool Plugin, bool Live)> _inspect = new Dictionary<string, (DateTime, bool, bool)>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> _stoppedLive = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> _ranThisSession = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, DateTime> _swappedStaged = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	public const string UnknownAuthor = "Unknown author";

	private readonly Dictionary<string, int> _byName = new Dictionary<string, int>();

	public bool UpdatesChecked;

	private static HashSet<string> _loadedPaths;

	private static int _loadedCount = -1;

	private static readonly Dictionary<string, (DateTime Stamp, float When, List<string> Files)> FileCache = new Dictionary<string, (DateTime, float, List<string>)>(StringComparer.OrdinalIgnoreCase);

	public const string AtMenu = "at the main menu";

	public Func<bool> AtMainMenu = () => false;

	private readonly Dictionary<string, (DateTime Time, string Why)> _blockers = new Dictionary<string, (DateTime, string)>(StringComparer.OrdinalIgnoreCase);

	private bool _reloading;

	private JArray _appManifest;

	public List<ModEntry> Mods { get; private set; } = new List<ModEntry>();

	public string GameRoot => Paths.GameRootPath;

	public IEnumerable<int> NexusIds => (from m in Mods
		where m.NexusId > 0
		select m.NexusId).Distinct();

	public IEnumerable<int> SiteIds => (from m in Mods
		where m.SiteId > 0
		select m.SiteId).Distinct();

	public IEnumerable<int> NexusOnlyIds => (from m in Mods
		where m.SiteId == 0 && m.NexusId > 0 && !m.IsSelf
		select m.NexusId).Distinct();

	public IEnumerable<string> NexusOnlyNames => (from m in Mods
		where m.SiteId == 0 && !m.IsSelf && m.Author.Length > 0 && m.Author != "Unknown author"
		select NameKey(m.Name) + "~" + NameKey(m.Author) into k
		where k.Length > 4 && !k.EndsWith("~")
		select k).Distinct();

	public int RestartItems => Mods.Count((ModEntry m) => m.CanRestartFix && !IsHotReady(m));

	public int ReloadItems => Mods.Count((ModEntry m) => (m.LiveLater || IsHotReady(m)) && !OnlineHold(m));

	public int HeldOnline => Mods.Count((ModEntry m) => (m.LiveLater || IsHotReady(m)) && OnlineHold(m));

	public int UpdateCount => Mods.Count((ModEntry m) => m.UpdateAvailable && !m.UpdateStaged);

	public event Action<string, bool> Toast;

	public void SnapshotStartup()
	{
		try
		{
			foreach (string item in Pending.FilesOutsideData(Paths.GameRootPath, Paths.PluginPath, "*.dll"))
			{
				_startupDlls.Add(Path.GetFullPath(item));
			}
		}
		catch
		{
		}
	}

	public bool KnowsNexus(int id)
	{
		return _nexus.ContainsKey(id);
	}

	public void ForgetVerdicts()
	{
		_verdicts.Clear();
	}

	public bool IsSiteInstalled(int siteId)
	{
		return Mods.Any((ModEntry m) => m.SiteId == siteId && m.State != ModState.WillRemove);
	}

	public ModEntry SiteEntry(int siteId)
	{
		return Mods.FirstOrDefault((ModEntry m) => m.SiteId == siteId && m.State != ModState.WillRemove);
	}

	public void SetSiteInfo(SiteMod m)
	{
		if (m != null && m.Id > 0)
		{
			// keep the newest version heard of: a list from earlier (or a cached one) mustn't take an update back
			if (_site.TryGetValue(m.Id, out var had) && had != null && (had.VersionId > m.VersionId || (had.VersionId == m.VersionId && ModVersion.IsNewer(had.Version, m.Version))))
			{
				return;
			}
			_site[m.Id] = m;
		}
	}

	public bool IsInstalled(int nexusId)
	{
		return Mods.Any((ModEntry m) => m.NexusId == nexusId && m.State != ModState.WillRemove);
	}

	public static string NameKey(string name)
	{
		StringBuilder stringBuilder = new StringBuilder();
		string text = name ?? "";
		foreach (char c in text)
		{
			if (char.IsLetterOrDigit(c))
			{
				stringBuilder.Append(char.ToLowerInvariant(c));
			}
		}
		return stringBuilder.ToString();
	}

	public void LearnNames(IEnumerable<NexusMod> mods)
	{
		foreach (NexusMod mod in mods)
		{
			string text = NameKey(mod.Name);
			if (text.Length >= 4 && !_byName.ContainsKey(text))
			{
				_byName[text] = mod.Id;
			}
		}
	}

	public void SetNexusInfo(int id, string version, string author, string name, string summary = null)
	{
		(string, string, string, string) value;
		string text = summary ?? (_nexus.TryGetValue(id, out value) ? value.Item4 : "");
		// keep the newest version heard of: a search result or an older list mustn't take an update back
		if (_nexus.TryGetValue(id, out var had) && had.Item1.Length > 0 && ModVersion.IsNewer(had.Item1, version ?? ""))
		{
			version = had.Item1;
		}
		_nexus[id] = (version ?? "", author ?? "", name ?? "", text ?? "");
	}

	public static bool IsHotReady(ModEntry m)
	{
		if (m.State == ModState.NeedsRestart)
		{
			if (!m.Note.StartsWith("Starting"))
			{
				return m.Note == "Ready to start";
			}
			return true;
		}
		return false;
	}

	public void RefreshNow()
	{
		ForgetFiles();
		Refresh();
	}

	internal static void ForgetFiles()
	{
		FileCache.Clear();
	}

	public void Refresh()
	{
		ReadDownloaderManifest();
		List<KeyValuePair<string, string>> source = Pending.Read(GameRoot);
		List<string> source2 = Pending.StagedFiles(GameRoot).Select(Path.GetFullPath).ToList();
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		if (_loadedPaths == null || assemblies.Length != _loadedCount)
		{
			_loadedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			Assembly[] array = assemblies;
			foreach (Assembly assembly in array)
			{
				try
				{
					if (!assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
					{
						_loadedPaths.Add(Path.GetFullPath(assembly.Location));
					}
				}
				catch
				{
				}
			}
			_loadedCount = assemblies.Length;
		}
		HashSet<string> loadedPaths = _loadedPaths;
		List<ModEntry> list = new List<ModEntry>();
		if (!Directory.Exists(Paths.PluginPath))
		{
			Mods = list;
			return;
		}
		Community.Installed();
		string[] fileSystemEntries = Directory.GetFileSystemEntries(Paths.PluginPath);
		foreach (string path in fileSystemEntries)
		{
			string full = Path.GetFullPath(path);
			bool isDir = Directory.Exists(full);
			string fileName = Path.GetFileName(full);
			if (!isDir)
			{
				if (fileName.EndsWith(".dll.disabled", StringComparison.OrdinalIgnoreCase))
				{
					full = full.Substring(0, full.Length - ".disabled".Length);
				}
				else if (!fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (list.Any((ModEntry modEntry2) => modEntry2.Full.Equals(full, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
			}
			ModEntry m = new ModEntry
			{
				Full = full,
				IsFolder = isDir,
				Rel = LoaderPaths.Plugins + "/" + Path.GetFileName(full)
			};
			List<string> source3 = (isDir ? SafeFiles(full) : new List<string>
			{
				full,
				full + ".disabled"
			}.Where(File.Exists).ToList());
			m.Dlls.AddRange(source3.Where((string f) => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)));
			m.OffDlls.AddRange(source3.Where((string f) => f.EndsWith(".dll.disabled", StringComparison.OrdinalIgnoreCase)));
			if (m.Dlls.Count == 0 && m.OffDlls.Count == 0)
			{
				continue;
			}
			m.UpdateStaged = source2.Any(delegate(string s)
			{
				bool num;
				if (!isDir)
				{
					num = s.StartsWith(full, StringComparison.OrdinalIgnoreCase);
				}
				else
				{
					string text4 = full;
					char directorySeparatorChar2 = Path.DirectorySeparatorChar;
					num = s.StartsWith(text4 + directorySeparatorChar2, StringComparison.OrdinalIgnoreCase);
				}
				return num && !AlreadyLive(s);
			});
			m.InUse = m.Dlls.Concat(m.OffDlls.Select((string d) => d.Substring(0, d.Length - ".disabled".Length))).Any((string d) => loadedPaths.Contains(d));
			foreach (PluginInfo value7 in Bep.Plugins.Values)
			{
				if (value7 == null || value7.Location == null || (Object)(object)value7.Instance == (Object)null)
				{
					continue;
				}
				string fullPath = Path.GetFullPath(value7.Location);
				if (!fullPath.Equals(full, StringComparison.OrdinalIgnoreCase))
				{
					string text = full;
					char directorySeparatorChar = Path.DirectorySeparatorChar;
					if (!fullPath.StartsWith(text + directorySeparatorChar, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
				}
				m.Guids.Add(value7.Metadata.GUID);
				if (m.Name.Length == 0)
				{
					m.Name = value7.Metadata.Name;
					m.Version = value7.Metadata.Version.ToString();
				}
			}
			foreach (Bep.Other otherPlugin in Bep.OtherPlugins)
			{
				if (!otherPlugin.Running || otherPlugin.Location.Length == 0 || m.Guids.Contains(otherPlugin.Guid))
				{
					continue;
				}
				string fullPath2;
				try
				{
					fullPath2 = Path.GetFullPath(otherPlugin.Location);
				}
				catch
				{
					continue;
				}
				if (!fullPath2.Equals(full, StringComparison.OrdinalIgnoreCase))
				{
					string text2 = full;
					char directorySeparatorChar = Path.DirectorySeparatorChar;
					if (!fullPath2.StartsWith(text2 + directorySeparatorChar, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
				}
				m.Guids.Add(otherPlugin.Guid);
				if (m.Name.Length == 0)
				{
					m.Name = otherPlugin.Name;
					m.Version = otherPlugin.Version;
				}
			}
			if (m.Name.Length == 0)
			{
				ReadMeta(m);
			}
			if (m.Name.Length == 0)
			{
				m.Name = Path.GetFileNameWithoutExtension(full);
			}
			m.IsSelf = m.Guids.Contains("akorit.nomadmodmanager");
			SiteInstall siteInstall = null;
			if (siteInstall != null)
			{
				m.SiteId = siteInstall.Id;
				m.SiteVersionId = siteInstall.VersionId;
				m.UpdateFrom = Community.HostName;
				m.SiteInstalledVersion = siteInstall.Version ?? "";
				if (m.Version.Length == 0)
				{
					m.Version = siteInstall.Version;
				}
				if (siteInstall.Author.Length > 0)
				{
					m.Author = siteInstall.Author;
				}
				if (_site.TryGetValue(siteInstall.Id, out var value))
				{
					m.SiteLatestId = value.VersionId;
					m.NexusVersion = value.Version;
					m.Summary = value.Summary;
					m.UpdateAvailable = Community.SiteNewer(value.VersionId, value.Version, siteInstall.VersionId, m.Version);
				}
			}
			else
			{
				MatchDownloader(m);
			}
			if (m.SiteId == 0 && m.NexusId == 0 && _byName.TryGetValue(NameKey(m.Name), out var value2))
			{
				m.NexusId = value2;
			}
			if (m.IsSelf && m.NexusId == 0)
			{
				m.NexusId = 51;
			}
			if (m.SiteId == 0 && m.NexusId > 0 && _nexus.TryGetValue(m.NexusId, out (string, string, string, string) value3))
			{
				m.NexusVersion = value3.Item1;
				if (value3.Item2.Length > 0)
				{
					m.Author = value3.Item2;
				}
				m.Summary = value3.Item4;
				ModEntry modEntry = m;
				_ = m.IsSelf;
				modEntry.UpdateAvailable = IsNewer(value3.Item1, m.Version);
			}
			if (!m.IsSelf)
			{
				CrossCheck(m);
			}
			if (!UpdatesChecked)
			{
				m.UpdateAvailable = false;
			}
			m.Category = (m.IsSelf ? "Tools & Frameworks" : ((m.SiteId > 0 && _site.TryGetValue(m.SiteId, out var value4)) ? value4.Category : ((m.NexusId > 0 && _nexus.TryGetValue(m.NexusId, out (string, string, string, string) value5) && value5.Item3.Length > 0) ? Categories.Classify(value5.Item3, value5.Item4) : Categories.Classify(m.Name, string.Join(" ", m.Guids.ToArray())))));
			string key = source.FirstOrDefault((KeyValuePair<string, string> o) => o.Value.Equals(m.Rel, StringComparison.OrdinalIgnoreCase)).Key;
			if (m.InUse)
			{
				_ranThisSession.Add(full);
			}
			if (_stoppedLive.Contains(full) && m.Guids.Count == 0)
			{
				m.State = ModState.Disabled;
				m.Note = "Off now — no restart needed";
			}
			else
			{
				switch (key)
				{
				case "remove":
					m.State = ModState.WillRemove;
					break;
				case "disable":
					m.State = ModState.WillDisable;
					break;
				case "enable":
					m.State = ModState.WillEnable;
					break;
				default:
					if (m.Guids.Count > 0)
					{
						string value6;
						bool flag = m.Dlls.Any((string d) => _hotLoaded.TryGetValue(d, out value6) && value6.Length == 0);
						m.State = (flag ? ModState.StartedNow : ModState.Running);
						if (m.Dlls.Count == 0 && m.OffDlls.Count > 0)
						{
							m.State = ModState.WillDisable;
						}
					}
					else if (m.Dlls.Count == 0)
					{
						m.State = ModState.Disabled;
					}
					else
					{
						ClassifyNotRunning(m);
					}
					break;
				}
			}
			if (m.State == ModState.WillDisable || m.State == ModState.WillEnable || m.State == ModState.WillRemove || m.UpdateStaged)
			{
				string text3 = (_stoppedLive.Contains(full) ? "" : LiveBlocker(m, m.State == ModState.WillDisable || m.State == ModState.WillRemove));
				m.LiveLater = text3 == null || text3 == "at the main menu";
			}
			list.Add(m);
		}
		Mods = list.OrderBy((ModEntry x) => Categories.Rank(x.Category)).ThenBy<ModEntry, string>((ModEntry x) => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private void ClassifyNotRunning(ModEntry m)
	{
		List<string> list = m.Dlls.Where((string d) => !_startupDlls.Contains(d)).ToList();
		if (list.Count == 0)
		{
			bool flag = m.Dlls.Select(GetVerdict).Any((HotVerdict v) => v != null && !v.NotAPlugin);
			m.State = (flag ? ModState.NotLoaded : ModState.Library);
			m.Note = (flag ? (LoaderPaths.Name + " didn't start it — check " + LoaderPaths.LogShown) : "Support files only");
			return;
		}
		foreach (string item in list)
		{
			if (_hotLoaded.TryGetValue(item, out var value) && value.Length > 0)
			{
				m.State = ModState.Failed;
				m.Note = value;
				return;
			}
		}
		if (list.Any((string d) => !Settled(d)))
		{
			m.State = ModState.Settling;
			m.Note = "Finishing install…";
			return;
		}
		List<HotVerdict> list2 = (from v in (from v in list.Select(GetVerdict)
				where v != null
				select v).ToList()
			where !v.NotAPlugin
			select v).ToList();
		if (list2.Count == 0)
		{
			m.State = ModState.Library;
			m.Note = "Support files only";
			return;
		}
		if (list2.All((HotVerdict v) => v.WrongGame))
		{
			m.State = ModState.NotLoaded;
			m.Note = "Made for a different game";
			return;
		}
		HotVerdict hotVerdict = list2.FirstOrDefault((HotVerdict v) => !v.CanLoad && !v.WrongGame);
		if (hotVerdict != null)
		{
			m.State = ModState.NeedsRestart;
			m.Note = hotVerdict.Reason;
		}
		else
		{
			m.State = ModState.NeedsRestart;
			m.Note = (AutoStart ? "Starting…" : "Ready to start");
		}
	}

	public void StartNewMods(bool force = false, bool liveOnly = false)
	{
		if (!AutoStart && !force)
		{
			return;
		}
		foreach (ModEntry item in Mods.Where((ModEntry x) => x.State == ModState.NeedsRestart && (x.Note.StartsWith("Starting") || x.Note == "Ready to start") && (!liveOnly || CanGoLive(x))).ToList())
		{
			TryStart(item);
		}
	}

	public bool OnlineHold(ModEntry m)
	{
		if (LobbyMods.InLobby)
		{
			Func<bool> atMainMenu = AtMainMenu;
			if (atMainMenu == null || !atMainMenu())
			{
				return NetCheck.AffectsCached(m);
			}
		}
		return false;
	}

	public void TryStart(ModEntry m)
	{
		if (OnlineHold(m))
		{
			m.Note = "Starting when you leave the online game (it changes multiplayer)";
			return;
		}
		List<string> list = m.Dlls.Where((string d) => !_startupDlls.Contains(d) && !_hotLoaded.ContainsKey(d)).ToList();
		List<HotVerdict> list2 = (from v in list.Select(GetVerdict)
			where v?.CanLoad ?? false
			select v).ToList();
		List<string> list3 = new List<string>();
		foreach (HotVerdict item in list2)
		{
			try
			{
				list3.AddRange((item.Fresh || Inspect(item.Dll).Live) ? HotLoader.LoadFresh(new(string, string)[1] { (item.Dll, item.Dll) }) : HotLoader.Load(item));
				_ranThisSession.Add(m.Full);
				_hotLoaded[item.Dll] = "";
			}
			catch (Exception ex)
			{
				string text = ex.InnerException?.Message ?? ex.Message;
				_hotLoaded[item.Dll] = "Couldn't start: " + text;
				ModManagerPlugin.Log.LogError((object)$"Hot-load of {Path.GetFileName(item.Dll)} failed: {ex}");
				this.Toast?.Invoke(m.Name + " couldn't start now — it will start after a restart.", arg2: false);
			}
		}
		foreach (string item2 in list)
		{
			_startupDlls.Remove(item2);
		}
		if (list3.Count > 0)
		{
			ModManagerPlugin.Log.LogMessage((object)("Started without a restart: " + string.Join(", ", list3.ToArray())));
			this.Toast?.Invoke(m.Name + " is on — no restart needed.", arg2: true);
		}
		Refresh();
	}

	private bool Protected(ModEntry m, string what)
	{
		if (!m.IsLoader)
		{
			return false;
		}
		this.Toast?.Invoke(m.Name + " is part of BepInEx, which every mod runs on, so it can't be " + what + " here. To repair or update BepInEx, reinstall BepInEx for Nomad Drive from Nexus Mods.", arg2: false);
		return true;
	}

	public void Disable(ModEntry m)
	{
		if (Protected(m, "switched off"))
		{
			return;
		}
		SaveBackups.Create("before switching off " + m.Name, automatic: true);
		Activity.Add("Switched off " + m.Name);
		if (m.State == ModState.WillEnable)
		{
			Pending.Cancel(GameRoot, "enable", m.Rel);
			Refresh();
			return;
		}
		if (m.Guids.Count > 0)
		{
			string text = LiveBlocker(m, stopping: true);
			if (text == null)
			{
				DisableLive(m);
				Refresh();
				return;
			}
			Pending.Add(GameRoot, "disable", m.Rel);
			this.Toast?.Invoke((text == "at the main menu") ? (m.Name + " turns off when you go to the main menu — no restart needed.") : (m.Name + " turns off when you restart (" + text + ")."), arg2: true);
		}
		else if (m.InUse)
		{
			Pending.Add(GameRoot, "disable", m.Rel);
			this.Toast?.Invoke(m.Name + " turns off when you restart.", arg2: true);
		}
		else
		{
			try
			{
				Pending.SetEnabled(m.Full, enabled: false);
			}
			catch
			{
				Pending.Add(GameRoot, "disable", m.Rel);
			}
		}
		Refresh();
	}

	public void Enable(ModEntry m)
	{
		SaveBackups.Create("before switching on " + m.Name, automatic: true);
		Activity.Add("Switched on " + m.Name);
		if (_stoppedLive.Remove(m.Full))
		{
			Pending.Cancel(GameRoot, "disable", m.Rel);
			Refresh();
			StartLive(Find(m) ?? m);
			return;
		}
		if (m.State == ModState.WillDisable)
		{
			Pending.Cancel(GameRoot, "disable", m.Rel);
			Refresh();
			return;
		}
		if (m.InUse || _ranThisSession.Contains(m.Full))
		{
			string text = LiveBlocker(m);
			if (text == null)
			{
				try
				{
					Pending.SetEnabled(m.Full, enabled: true);
				}
				catch
				{
					Pending.Add(GameRoot, "enable", m.Rel);
					this.Toast?.Invoke(m.Name + " turns on when you restart.", arg2: true);
					Refresh();
					return;
				}
				Refresh();
				StartLive(Find(m) ?? m);
			}
			else
			{
				Pending.Add(GameRoot, "enable", m.Rel);
				this.Toast?.Invoke((text == "at the main menu") ? (m.Name + " turns on when you go to the main menu — no restart needed.") : (m.Name + " turns on when you restart (" + text + ")."), arg2: true);
				Refresh();
			}
			return;
		}
		try
		{
			Pending.SetEnabled(m.Full, enabled: true);
			foreach (string offDll in m.OffDlls)
			{
				string text2 = offDll.Substring(0, offDll.Length - ".disabled".Length);
				_startupDlls.Remove(text2);
				MarkSettled(text2);
			}
		}
		catch
		{
			Pending.Add(GameRoot, "enable", m.Rel);
		}
		Refresh();
		ModEntry modEntry = Mods.FirstOrDefault((ModEntry x) => x.Full.Equals(m.Full, StringComparison.OrdinalIgnoreCase));
		if (modEntry != null && modEntry.State == ModState.NeedsRestart && modEntry.Note.StartsWith("Starting"))
		{
			TryStart(modEntry);
		}
		else if (modEntry != null && modEntry.State == ModState.NeedsRestart)
		{
			this.Toast?.Invoke(m.Name + " needs a restart to turn on (" + modEntry.Note + ").", arg2: false);
		}
	}

	public void Remove(ModEntry m)
	{
		if (Protected(m, "removed"))
		{
			return;
		}
		SaveBackups.Create("before removing " + m.Name, automatic: true);
		Activity.Add("Removed " + m.Name);
		if (m.Guids.Count > 0 || m.InUse)
		{
			string text = ((m.Guids.Count > 0) ? LiveBlocker(m, stopping: true) : "its files are in use");
			if (text == null)
			{
				RemoveLive(m);
				Refresh();
				return;
			}
			Pending.Add(GameRoot, "remove", m.Rel);
			this.Toast?.Invoke((text == "at the main menu") ? (m.Name + " is removed when you go to the main menu — no restart needed.") : (m.Name + " is removed when you restart."), arg2: true);
		}
		else
		{
			DeleteFiles(m);
		}
		Refresh();
	}

	public void UndoRemove(ModEntry m)
	{
		Pending.Cancel(GameRoot, "remove", m.Rel);
		Activity.Add("Kept " + m.Name + " (undid removing it)");
		Refresh();
	}

	private void DeleteFiles(ModEntry m)
	{
		try
		{
			if (m.IsFolder)
			{
				Directory.Delete(m.Full, recursive: true);
			}
			string[] array = new string[2]
			{
				m.Full,
				m.Full + ".disabled"
			};
			foreach (string path in array)
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			this.Toast?.Invoke("Removed " + m.Name + ".", arg2: true);
		}
		catch
		{
			Pending.Add(GameRoot, "remove", m.Rel);
			this.Toast?.Invoke(m.Name + " is removed when you restart.", arg2: true);
		}
	}

	private static bool Locked(string file)
	{
		try
		{
			using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
			{
				return false;
			}
		}
		catch (FileNotFoundException)
		{
			return false;
		}
		catch
		{
			return true;
		}
	}

	private ModEntry Find(ModEntry m)
	{
		return Mods.FirstOrDefault((ModEntry x) => x.Full.Equals(m.Full, StringComparison.OrdinalIgnoreCase));
	}

	private (bool Plugin, bool Live) Inspect(string dll)
	{
		DateTime lastWriteTimeUtc;
		try
		{
			lastWriteTimeUtc = File.GetLastWriteTimeUtc(dll);
		}
		catch
		{
			return (Plugin: false, Live: false);
		}
		if (_inspect.TryGetValue(dll, out (DateTime, bool, bool) value) && value.Item1 == lastWriteTimeUtc)
		{
			return (Plugin: value.Item2, Live: value.Item3);
		}
		(bool, bool) result = HotLoader.Inspect(dll);
		_inspect[dll] = (lastWriteTimeUtc, result.Item1, result.Item2);
		return result;
	}

	private string Blocker(string dll)
	{
		DateTime lastWriteTimeUtc;
		try
		{
			lastWriteTimeUtc = File.GetLastWriteTimeUtc(dll);
		}
		catch
		{
			return null;
		}
		if (_blockers.TryGetValue(dll, out (DateTime, string) value) && value.Item1 == lastWriteTimeUtc)
		{
			return value.Item2;
		}
		string text = HotLoader.RefreshBlocker(dll);
		_blockers[dll] = (lastWriteTimeUtc, text);
		return text;
	}

	public bool CanGoLive(ModEntry m)
	{
		return LiveBlocker(m, stopping: false, anywhereOnly: true) == null;
	}

	public string LiveBlocker(ModEntry m, bool stopping = false, bool anywhereOnly = false)
	{
		if (m.IsSelf)
		{
			return "the Mods menu itself";
		}
		if (OnlineHold(m))
		{
			return "at the main menu";
		}
		GameObject manager;
		IDictionary other = Bep.OtherDict(out manager);
		if (m.Guids.Any((string g) => !Bep.Plugins.ContainsKey(g) && (other == null || !other.Contains(g))))
		{
			return "started by another loader";
		}
		List<string> list = m.Dlls.Concat(m.OffDlls).ToList();
		List<string> second = list.Select((string d) => d + ".nmm-new").Where(File.Exists).ToList();
		List<string> list2 = (from d in list.Concat(second)
			where Inspect(d).Plugin
			select d).ToList();
		if (list2.Count == 0)
		{
			if (!m.InUse)
			{
				return "Support files only";
			}
			return "its files are in use";
		}
		if (stopping)
		{
			List<string> list3 = (from x in DependentsOf(m, hardOnly: true)
				select x.Name).ToList();
			if (list3.Count > 0)
			{
				return "needed by " + string.Join(", ", list3.ToArray());
			}
		}
		if (list2.All((string d) => Inspect(d).Live))
		{
			return null;
		}
		if (anywhereOnly)
		{
			return "at the main menu";
		}
		bool ranBefore = m.InUse || m.Guids.Count > 0 || _ranThisSession.Contains(m.Full);
		string text = list2.Select(Blocker).FirstOrDefault((string x) => x != null && (!ranBefore || !x.StartsWith("Changes game startup code")));
		if (text != null)
		{
			return text;
		}
		if (!AtMainMenu() && !_reloading)
		{
			return "at the main menu";
		}
		return null;
	}

	public int ReloadNow()
	{
		_reloading = true;
		try
		{
			Refresh();
			StartNewMods(force: true);
			ApplyWaiting();
			Refresh();
		}
		finally
		{
			_reloading = false;
		}
		int restartItems = RestartItems;
		int heldOnline = HeldOnline;
		string text = ((restartItems == 0) ? "Mods reloaded — no restart needed." : $"Mods reloaded. {restartItems} change(s) still need a restart.");
		if (heldOnline > 0)
		{
			text += $" {heldOnline} multiplayer mod(s) change when you're back at the main menu.";
		}
		this.Toast?.Invoke(text, restartItems == 0);
		return restartItems;
	}

	private List<ModEntry> DependentsOf(ModEntry m, bool hardOnly)
	{
		HashSet<string> mine = new HashSet<string>(m.Guids);
		if (mine.Count == 0)
		{
			return new List<ModEntry>();
		}
		PluginInfo value;
		return Mods.Where((ModEntry x) => x != m && x.Guids.Count > 0 && x.Guids.Any((string g) => Bep.Plugins.TryGetValue(g, out value) && value != null && value.Dependencies.Any((BepInDependency d) => mine.Contains(d.DependencyGUID) && (!hardOnly || ((int)d.Flags & 1) > 0)))).ToList();
	}

	private void StopLive(ModEntry m)
	{
		_ranThisSession.Add(m.Full);
		List<string> list = HotLoader.Stop(m.Guids);
		foreach (string dll in m.Dlls)
		{
			_hotLoaded.Remove(dll);
		}
		if (list.Count > 0)
		{
			ModManagerPlugin.Log.LogMessage((object)("Stopped without a restart: " + string.Join(", ", list.ToArray())));
		}
	}

	private void DisableLive(ModEntry m)
	{
		StopLive(m);
		Pending.Cancel(GameRoot, "disable", m.Rel);
		try
		{
			Pending.SetEnabled(m.Full, enabled: false);
		}
		catch
		{
			Pending.Add(GameRoot, "disable", m.Rel);
			_stoppedLive.Add(m.Full);
		}
		this.Toast?.Invoke(m.Name + " is off — no restart needed.", arg2: true);
	}

	private void RemoveLive(ModEntry m)
	{
		StopLive(m);
		Pending.Cancel(GameRoot, "remove", m.Rel);
		if (m.Dlls.Concat(m.OffDlls).Any(Locked))
		{
			Pending.Add(GameRoot, "remove", m.Rel);
			_stoppedLive.Add(m.Full);
			this.Toast?.Invoke(m.Name + " is off now; its files are deleted next time the game starts.", arg2: true);
		}
		else
		{
			DeleteFiles(m);
		}
	}

	private List<string> StagedFor(ModEntry m)
	{
		return Pending.StagedFiles(GameRoot).Select(Path.GetFullPath).Where(delegate(string s)
		{
			if (!m.IsFolder)
			{
				return s.StartsWith(m.Full, StringComparison.OrdinalIgnoreCase);
			}
			string full = m.Full;
			char directorySeparatorChar = Path.DirectorySeparatorChar;
			return s.StartsWith(full + directorySeparatorChar, StringComparison.OrdinalIgnoreCase);
		})
			.ToList();
	}

	private bool AlreadyLive(string staged)
	{
		try
		{
			DateTime value;
			return _swappedStaged.TryGetValue(staged, out value) && value == File.GetLastWriteTimeUtc(staged);
		}
		catch
		{
			return false;
		}
	}

	private bool StartLive(ModEntry m, bool update = false, List<ModEntry> with = null)
	{
		List<ModEntry> list = new List<ModEntry> { m };
		if (with != null)
		{
			list.AddRange(with.Where((ModEntry x) => x != m));
		}
		List<(string, string)> list2 = new List<(string, string)>();
		foreach (ModEntry item in list)
		{
			foreach (string dll in item.Dlls)
			{
				string text = dll + ".nmm-new";
				string text2 = (File.Exists(text) ? text : dll);
				if (Inspect(text2).Plugin)
				{
					list2.Add((dll, text2));
				}
			}
		}
		List<string> list3 = new List<string>();
		string text3 = null;
		if (list2.Count > 0)
		{
			try
			{
				list3 = HotLoader.LoadFresh(list2);
				foreach (var item2 in list2)
				{
					_hotLoaded[item2.Item1] = "";
					_startupDlls.Remove(item2.Item1);
					if (item2.Item2 != item2.Item1)
					{
						try
						{
							_swappedStaged[item2.Item2] = File.GetLastWriteTimeUtc(item2.Item2);
						}
						catch
						{
						}
					}
				}
			}
			catch (Exception ex)
			{
				text3 = ex.InnerException?.Message ?? ex.Message;
				foreach (var item3 in list2)
				{
					_hotLoaded[item3.Item1] = "Couldn't start: " + text3;
					_startupDlls.Remove(item3.Item1);
				}
				ModManagerPlugin.Log.LogWarning((object)("Couldn't start " + m.Name + " without a restart: " + ex));
			}
		}
		foreach (ModEntry item4 in list)
		{
			_ranThisSession.Add(item4.Full);
		}
		Refresh();
		if (list3.Count == 0)
		{
			this.Toast?.Invoke(m.Name + " couldn't start now (" + (text3 ?? "nothing to start") + "). Restart the game to turn it on.", arg2: false);
			return false;
		}
		ModManagerPlugin.Log.LogMessage((object)((update ? "Updated" : "Started") + " without a restart: " + string.Join(", ", list3.ToArray())));
		this.Toast?.Invoke(update ? (m.Name + " is updated — no restart needed.") : (m.Name + " is on — no restart needed."), arg2: true);
		return true;
	}

	public void ApplyWaiting()
	{
		foreach (ModEntry item in Mods.Where((ModEntry x) => x.UpdateStaged && (x.State == ModState.Running || x.State == ModState.StartedNow)).ToList())
		{
			if (LiveBlocker(item) != null)
			{
				continue;
			}
			List<string> list = StagedFor(item);
			if (list.Count == 0 || list.Any((string s) => !Settled(s)))
			{
				continue;
			}
			List<ModEntry> list2 = (from x in DependentsOf(item, hardOnly: false)
				where LiveBlocker(x) == null
				select x).ToList();
			StopLive(item);
			foreach (ModEntry item2 in list2)
			{
				StopLive(item2);
			}
			foreach (string item3 in list)
			{
				string text = item3.Substring(0, item3.Length - ".nmm-new".Length);
				try
				{
					if (File.Exists(text))
					{
						File.Delete(text);
					}
					File.Move(item3, text);
				}
				catch
				{
				}
			}
			Refresh();
			StartLive(Find(item) ?? item, update: true, list2.Select((ModEntry d) => Find(d) ?? d).ToList());
		}
		foreach (ModEntry item4 in Mods.Where((ModEntry x) => x.State == ModState.WillDisable || x.State == ModState.WillEnable || x.State == ModState.WillRemove).ToList())
		{
			if (_stoppedLive.Contains(item4.Full) || (item4.State == ModState.WillEnable && !item4.InUse && !_ranThisSession.Contains(item4.Full)) || LiveBlocker(item4, item4.State != ModState.WillEnable) != null)
			{
				continue;
			}
			if (item4.State == ModState.WillDisable && item4.Guids.Count > 0)
			{
				DisableLive(item4);
			}
			else if (item4.State == ModState.WillRemove && item4.Guids.Count > 0)
			{
				RemoveLive(item4);
			}
			else
			{
				if (item4.State != ModState.WillEnable)
				{
					continue;
				}
				Pending.Cancel(GameRoot, "enable", item4.Rel);
				try
				{
					Pending.SetEnabled(item4.Full, enabled: true);
				}
				catch
				{
					Pending.Add(GameRoot, "enable", item4.Rel);
					continue;
				}
				Refresh();
				StartLive(Find(item4) ?? item4);
			}
			Refresh();
		}
	}

	private HotVerdict GetVerdict(string dll)
	{
		if (_verdicts.TryGetValue(dll, out var value))
		{
			return value;
		}
		try
		{
			value = HotLoader.Check(dll);
		}
		catch (Exception ex)
		{
			value = new HotVerdict
			{
				Dll = dll,
				Reason = "Couldn't inspect: " + ex.Message
			};
		}
		_verdicts[dll] = value;
		return value;
	}

	private bool Settled(string dll)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(dll);
			(long, DateTime) tuple = (fileInfo.Length, fileInfo.LastWriteTimeUtc);
			if (_settle.TryGetValue(dll, out (long, DateTime, int) value) && value.Item1 == tuple.Item1 && value.Item2 == tuple.Item2)
			{
				if (value.Item3 >= 1)
				{
					return (DateTime.UtcNow - tuple.Item2).TotalSeconds > 1.5;
				}
				_settle[dll] = (value.Item1, value.Item2, value.Item3 + 1);
				return false;
			}
			_settle[dll] = (tuple.Item1, tuple.Item2, 0);
			_verdicts.Remove(dll);
			return false;
		}
		catch
		{
			return false;
		}
	}

	private void MarkSettled(string dll)
	{
		_settle.Remove(dll);
	}

	private void ReadMeta(ModEntry m)
	{
		string text = m.Dlls.Concat(m.OffDlls).FirstOrDefault((string d) => GetVerdictName(d) != null);
		if (text != null)
		{
			(DateTime, string, string) tuple = _meta[text];
			m.Name = tuple.Item2;
			m.Version = tuple.Item3;
		}
	}

	private string GetVerdictName(string dll)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(dll);
			if (_meta.TryGetValue(dll, out (DateTime, string, string) value) && value.Item1 == lastWriteTimeUtc)
			{
				return value.Item2;
			}
			string text = null;
			string item = "";
			AssemblyDefinition val = AssemblyDefinition.ReadAssembly(dll, TypeLoader.ReaderParameters);
			try
			{
				var enumerator = val.MainModule.Types.GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						CustomAttribute val2 = ((IEnumerable<CustomAttribute>)enumerator.Current.CustomAttributes).FirstOrDefault((Func<CustomAttribute, bool>)((CustomAttribute x) => ((MemberReference)x.AttributeType).FullName == "BepInEx.BepInPlugin" && x.ConstructorArguments.Count == 3));
						if (val2 != null)
						{
							CustomAttributeArgument val3 = val2.ConstructorArguments[1];
							text = val3.Value as string;
							val3 = val2.ConstructorArguments[2];
							item = (val3.Value as string) ?? "";
							break;
						}
					}
				}
				finally
				{
					((IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
				}
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
			_meta[dll] = (lastWriteTimeUtc, text, item);
			return text;
		}
		catch
		{
			return null;
		}
	}

	private void ReadDownloaderManifest()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Expected O, but got Unknown
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		JArray val = new JArray();
		try
		{
			string path = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NomadModDownloader"), "installed.json");
			if (File.Exists(path))
			{
				DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
				if (_appManifest == null || lastWriteTimeUtc != _manifestTime)
				{
					_appManifest = (JArray)JObject.Parse(File.ReadAllText(path))["Mods"];
					_manifestTime = lastWriteTimeUtc;
				}
				foreach (JToken item in (JArray)(((object)_appManifest) ?? ((object)new JArray())))
				{
					val.Add(item.DeepClone());
				}
			}
			else
			{
				_appManifest = null;
			}
		}
		catch
		{
			_appManifest = null;
		}
		foreach (JToken item2 in Community.NexusInstalled())
		{
			val.Add(item2);
		}
		_downloaderManifest = ((((JContainer)val).Count > 0) ? val : null);
	}

	private void MatchDownloader(ModEntry m)
	{
		if (_downloaderManifest == null)
		{
			return;
		}
		foreach (JObject item in ((IEnumerable)_downloaderManifest).OfType<JObject>())
		{
			JToken obj = item["Files"];
			JArray val = (JArray)(object)((obj is JArray) ? obj : null);
			if (val != null && ((IEnumerable<JToken>)val).Select((JToken f) => LoaderPaths.Here(((string)f) ?? "")).Any((string f) => f.Equals(m.Rel, StringComparison.OrdinalIgnoreCase) || f.StartsWith(m.Rel + "/", StringComparison.OrdinalIgnoreCase)))
			{
				m.NexusId = ((int?)item["ModId"]).GetValueOrDefault();
				string text = (string)item["Version"];
				if (!string.IsNullOrEmpty(text) && m.Version.Length == 0)
				{
					m.Version = text;
				}
				if (m.NexusId > 0 && !string.IsNullOrEmpty(text))
				{
					m.Version = text;
				}
				break;
			}
		}
	}

	private static List<string> SafeFiles(string dir)
	{
		DateTime dateTime;
		try
		{
			dateTime = Directory.GetLastWriteTimeUtc(dir);
		}
		catch
		{
			dateTime = DateTime.MinValue;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (FileCache.TryGetValue(dir, out (DateTime, float, List<string>) value) && value.Item1 == dateTime && realtimeSinceStartup - value.Item2 < 15f)
		{
			return value.Item3;
		}
		List<string> list;
		try
		{
			list = Pending.FilesOutsideData(Paths.GameRootPath, dir, "*").Select(Path.GetFullPath).ToList();
		}
		catch
		{
			list = new List<string>();
		}
		FileCache[dir] = (dateTime, realtimeSinceStartup, list);
		return list;
	}

	public static bool IsNewer(string latest, string current)
	{
		return ModVersion.IsNewer(latest, current);
	}

	private void CrossCheck(ModEntry m)
	{
		SiteMod value = null;
		if (m.SiteId > 0)
		{
			_site.TryGetValue(m.SiteId, out value);
		}
		else
		{
			string key = NameKey(m.Name);
			string author = NameKey(m.Author);
			value = _site.Values.FirstOrDefault((SiteMod s) => m.NexusId > 0 && s.NexusId == m.NexusId) ?? ((author.Length > 0) ? _site.Values.FirstOrDefault((SiteMod s) => NameKey(s.Name) == key && NameKey(s.Author) == author) : null);
			if (value != null)
			{
				m.AltSiteId = value.Id;
			}
		}
		if (m.NexusId == 0 && value != null && value.NexusId > 0)
		{
			m.NexusId = value.NexusId;
		}
		m.SiteLatest = value?.Version ?? "";
		ModEntry modEntry = m;
		object nexusLatest;
		if (m.NexusId > 0 && _nexus.TryGetValue(m.NexusId, out (string, string, string, string) value2))
		{
			(nexusLatest, _, _, _) = value2;
		}
		else
		{
			nexusLatest = "";
		}
		modEntry.NexusLatest = (string)nexusLatest;
		string text = (ModVersion.IsNewer(m.SiteInstalledVersion, m.Version) ? m.SiteInstalledVersion : m.Version);
		bool flag = value != null && ((m.SiteId > 0) ? Community.SiteNewer(value.VersionId, value.Version, m.SiteVersionId, text) : ModVersion.IsNewer(value.Version, text));
		bool flag2 = m.NexusLatest.Length > 0 && ModVersion.IsNewer(m.NexusLatest, text);
		if (flag && flag2)
		{
			if (ModVersion.IsNewer(m.NexusLatest, value.Version))
			{
				flag = false;
			}
			else
			{
				flag2 = false;
			}
		}
		bool flag3 = m.SiteId > 0;
		if (flag)
		{
			m.UpdateAvailable = true;
			m.NexusVersion = value.Version;
			m.UpdateFrom = Community.HostName;
			m.UpdateFromOther = !flag3;
			m.SiteLatestId = value.VersionId;
		}
		else if (flag2)
		{
			m.UpdateAvailable = true;
			m.NexusVersion = m.NexusLatest;
			m.UpdateFrom = "Nexus";
			m.UpdateFromOther = flag3;
		}
		else
		{
			m.UpdateAvailable = false;
			m.UpdateFromOther = false;
		}
	}
}
