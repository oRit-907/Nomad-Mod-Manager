using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace NomadModManager
{
    /// <summary>Hands installs to Nomad Mod Downloader, which does the Nexus download the way Nexus requires.</summary>
    internal static class Downloader
    {
        /// <summary>First version that understands "--game-install".</summary>
        public static readonly Version MinVersion = new Version(2, 4, 0);
        private static string _cached;
        private static float _nextSearch;

        private static string RegFile
        {
            get
            {
                var file = Path.Combine(Pending.Dir(Paths.GameRootPath), "downloader.txt");
                // (Nomad Mod Downloader says where it is in the data folder's old place: taken over when it has)
                try
                {
                    var old = Path.Combine(Pending.LegacyDir(Paths.GameRootPath), "downloader.txt");
                    if (File.Exists(old)) { Directory.CreateDirectory(Path.GetDirectoryName(file)); if (File.Exists(file)) File.Delete(file); File.Move(old, file); }
                }
                catch { }
                return file;
            }
        }

        /// <summary>
        /// Where the downloader is: the path it registered, or a look through the usual places
        /// (Desktop, Downloads, Documents, Programs). Remembered once found.
        /// </summary>
        public static string ExePath
        {
            get
            {
                if (Edition.Nexus) return null;   // the Nexus edition doesn't hand anything to other apps
                if (_cached != null && File.Exists(_cached)) return _cached;
                try
                {
                    if (File.Exists(RegFile))
                    {
                        var p = File.ReadAllText(RegFile).Trim();
                        if (p.Length > 0 && File.Exists(p)) return _cached = p;
                    }
                }
                catch { }
                if (Time.realtimeSinceStartup < _nextSearch) return null;
                _nextSearch = Time.realtimeSinceStartup + 30f;
                var found = Search(); // (Process.GetProcessesByName is stripped from the game)
                if (found != null)
                {
                    _cached = found;
                    try { Directory.CreateDirectory(Pending.Dir(Paths.GameRootPath)); File.WriteAllText(RegFile, found); } catch { }
                    ModManagerPlugin.Log.LogInfo("Found Nomad Mod Downloader at " + found);
                }
                return found;
            }
        }

        public static bool Available => ExePath != null;

        /// <summary>
        /// The app was installed from the Microsoft Store (its alias in WindowsApps). The Store doesn't have it any more,
        /// so that copy never updates: players are pointed to the EXE on nomaddrivemods.online.
        /// </summary>
        public static bool IsStoreCopy => ExePath is string e && e.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Remembers where the app is (it does this itself on start, too).</summary>
        public static void Register(string exe)
        {
            _cached = exe;
            try { Directory.CreateDirectory(Pending.Dir(Paths.GameRootPath)); File.WriteAllText(RegFile, exe); } catch { }
        }

        public static Version VersionOf(string exe)
        {
            try
            {
                var v = FileVersionInfo.GetVersionInfo(exe);
                if (v.FileMajorPart > 0 || v.FileMinorPart > 0) return new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart);
            }
            catch { }
            // The Microsoft Store build is started through an alias (no version in it): the app writes its version next to downloader.txt.
            try
            {
                var f = Path.Combine(Pending.Dir(Paths.GameRootPath), "downloader-version.txt");
                var was = Path.Combine(Pending.LegacyDir(Paths.GameRootPath), "downloader-version.txt");   // (where the app still writes it)
                if (File.Exists(was)) f = was;
                if (exe.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0 && File.Exists(f)) return new Version(File.ReadAllText(f).Trim());
            }
            catch { }
            return null;
        }

        /// <summary>The downloader is there but too old to open a mod for the game.</summary>
        public static bool IsOutdated(out Version have)
        {
            have = null;
            var exe = ExePath;
            if (exe == null) return false;
            have = VersionOf(exe);
            return have != null && have < MinVersion;
        }

        private static string Search()
        {
            var home = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
            var local = Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "";
            var roots = new List<string>();
            foreach (var r in new[]
            {
                Path.Combine(home, "Desktop"), Path.Combine(home, "Downloads"), Path.Combine(home, "Documents"),
                Path.Combine(home, "OneDrive\\Desktop"), Path.Combine(home, "OneDrive\\Documents"),
                Path.Combine(local, "Programs"), Path.Combine(Path.Combine(local, "Programs"), "NomadModDownloader"), Environment.GetEnvironmentVariable("ProgramFiles") ?? "", Paths.GameRootPath
            })
                if (r.Length > 0 && Directory.Exists(r)) roots.Add(r);

            // The old Microsoft Store build's alias (the Store doesn't have the app any more; see IsStoreCopy)
            var alias = Path.Combine(Path.Combine(Path.Combine(local, "Microsoft"), "WindowsApps"), "NomadModDownloader.exe");
            if (local.Length > 0 && File.Exists(alias)) return alias;

            string best = null; Version bestV = null;
            foreach (var root in roots)
            {
                foreach (var exe in FindIn(root, 2))
                {
                    var v = VersionOf(exe) ?? new Version(0, 0);
                    if (best == null || v.CompareTo(bestV) > 0) { best = exe; bestV = v; }
                }
            }
            return best;
        }

        private static IEnumerable<string> FindIn(string dir, int depth)
        {
            string[] files = new string[0], dirs = new string[0];
            try { files = Directory.GetFiles(dir, "NomadModDownloader*.exe").Concat(Directory.GetFiles(dir, "CheckBepInEx*.exe")).ToArray(); } catch { }
            foreach (var f in files)
            {
                var n = Path.GetFileName(f);
                if (n.EndsWith(".old.exe", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".new.exe", StringComparison.OrdinalIgnoreCase)) continue;
                yield return f;
            }
            if (depth <= 0) yield break;
            try { dirs = Directory.GetDirectories(dir); } catch { }
            foreach (var d in dirs)
            {
                var name = Path.GetFileName(d);
                if (name.StartsWith(".") || name.Equals("node_modules", StringComparison.OrdinalIgnoreCase)) continue;
                foreach (var f in FindIn(d, depth - 1)) yield return f;
            }
        }

        /// <summary>Brings up the downloader (starting it if needed).</summary>
        public static bool Show()
        {
            var exe = ExePath;
            if (exe == null) return false;
            try { Process.Start(new ProcessStartInfo(exe, "") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) }); return true; }
            catch { return false; }
        }

        /// <summary>First version that takes several mods, a specific file ("mod:file") and "--game-check".</summary>
        public static readonly Version QueueVersion = new Version(2, 6, 8);

        /// <summary>The downloader can take several mods at once, a specific version, and open Check BepInEx.</summary>
        public static bool CanQueue
        {
            get
            {
                // Checked while drawing: cache it (reading the exe's version every frame is slow).
                if (Time.realtimeSinceStartup < _canQueueUntil) return _canQueue;
                _canQueueUntil = Time.realtimeSinceStartup + 10f;
                return _canQueue = ExePath is string e && VersionOf(e) is Version v && v >= QueueVersion;
            }
        }
        private static bool _canQueue;
        private static float _canQueueUntil;

        /// <summary>Opens the mod in the downloader (starting it if needed). Returns false if the downloader isn't installed.</summary>
        public static bool Install(int modId) => Run("--game-install " + modId, $"install mod {modId}");

        /// <summary>A specific file (version) of a mod. Needs <see cref="CanQueue"/>.</summary>
        public static bool InstallFile(int modId, int fileId) => Run($"--game-install {modId}:{fileId}", $"install file {fileId} of mod {modId}");

        /// <summary>Several mods one after the other (Update all, a profile's missing mods). Needs <see cref="CanQueue"/>.</summary>
        public static bool InstallMany(IEnumerable<int> modIds)
        {
            var ids = modIds.Where(i => i > 0).Distinct().ToList();
            if (ids.Count == 0) return true;
            if (ids.Count == 1) return Install(ids[0]);
            return Run("--game-install " + string.Join(",", ids.Select(i => i.ToString()).ToArray()), $"install {ids.Count} mods");
        }

        /// <summary>Downloader 2.13.0+: a mod on an exact version ("51@1.2.3"), matched to the Nexus file with that version.</summary>
        public static readonly Version VersionPickVersion = new Version(2, 13, 0);
        public static bool CanPickVersion => ExePath is string e && VersionOf(e) is Version v && v >= VersionPickVersion;

        /// <summary>Mods on exact versions, one after the other. Needs <see cref="CanPickVersion"/>.</summary>
        public static bool InstallVersions(IEnumerable<(int ModId, string Version)> mods)
        {
            var parts = mods.Where(m => m.ModId > 0).GroupBy(m => m.ModId).Select(g => g.First())
                .Select(m => m.ModId + (string.IsNullOrEmpty(m.Version) ? "" : "@" + new string(m.Version.Where(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_' || c == '+').ToArray()))).ToList();
            if (parts.Count == 0) return true;
            return Run("--game-install " + string.Join(",", parts.ToArray()), $"install {parts.Count} mod(s) on exact versions");
        }

        /// <summary>Opens the downloader on Check BepInEx (older versions just open).</summary>
        public static bool ShowCheck() => CanQueue ? Run("--game-check", "open Check BepInEx") : Show();

        /// <summary>Downloader 2.7.2+: opens a mod's page logged in, with Endorse highlighted.</summary>
        public static readonly Version EndorseVersion = new Version(2, 7, 2);
        public static bool CanEndorse => ExePath is string e && VersionOf(e) is Version v && v >= EndorseVersion && v < CheckOnlyVersion;
        public static bool Endorse(int modId) => Run($"--game-endorse {modId}", $"endorse mod {modId}");

        /// <summary>
        /// 3.0.0 on, the app is Check BepInEx: it checks and repairs BepInEx and installs this menu, but doesn't install
        /// mods or endorse any more (this menu does that itself). Older Nomad Mod Downloader versions still do.
        /// </summary>
        public static readonly Version CheckOnlyVersion = new Version(3, 0, 0);
        public static bool InstallsMods => ExePath is string e && (VersionOf(e) is not Version v || v < CheckOnlyVersion);

        private static bool Run(string args, string what)
        {
            var exe = ExePath;
            if (exe == null) return false;
            if ((args.StartsWith("--game-install") || args.StartsWith("--game-endorse")) && !InstallsMods) return false;
            try
            {
                Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) });
                ModManagerPlugin.Log.LogInfo($"Asked Check BepInEx (Nomad Mod Downloader) to {what}.");
                return true;
            }
            catch (Exception e)
            {
                ModManagerPlugin.Log.LogWarning("Couldn't start Check BepInEx: " + e.Message);
                return false;
            }
        }
    }

    /// <summary>Quits and starts the game again through Steam, so queued changes are applied at launch.</summary>
    internal static class Restarter
    {
        public static void Restart()
        {
            var pid = Process.GetCurrentProcess().Id;
            var appId = SteamAppId();
            var target = appId != null ? "steam://rungameid/" + appId : Paths.ExecutablePath;
            var script = $"Wait-Process -Id {pid} -ErrorAction SilentlyContinue; Start-Sleep -Seconds 2; Start-Process '{target.Replace("'", "''")}'";
            try
            {
                Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -Command \"" + script + "\"")
                { UseShellExecute = false, CreateNoWindow = true });
            }
            catch (Exception e)
            {
                ModManagerPlugin.Log.LogError("Couldn't set up the relaunch: " + e.Message);
            }
            ModManagerPlugin.Log.LogMessage("Restarting to apply mod changes.");
            Application.Quit();
        }

        private static string SteamAppId()
        {
            var env = Environment.GetEnvironmentVariable("SteamAppId") ?? Environment.GetEnvironmentVariable("SteamGameId");
            if (!string.IsNullOrEmpty(env) && env != "0") return env;
            try
            {
                var t = Type.GetType("Steamworks.SteamClient, Facepunch.Steamworks.Win64");
                var id = t?.GetProperty("AppId")?.GetValue(null, null);
                var v = id?.GetType().GetField("Value")?.GetValue(id);
                if (v != null && v.ToString() != "0") return v.ToString();
            }
            catch { }
            try
            {
                var f = Path.Combine(Paths.GameRootPath, "steam_appid.txt");
                if (File.Exists(f)) return File.ReadAllText(f).Trim();
            }
            catch { }
            return null;
        }
    }
}
