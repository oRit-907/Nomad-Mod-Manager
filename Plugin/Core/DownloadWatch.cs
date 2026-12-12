using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace NomadModManager
{
    /// <summary>
    /// The player's Downloads folders, for Nexus files they download in their own web browser (as Nomad Mod Downloader's
    /// DownloadWatch). 1.13.1: looks at the watched Downloads folders once a second on a background thread (a big Downloads folder used
    /// to make the game stutter every second while the menu waited for a download). The menu reads the newest snapshot.
    /// </summary>
    internal sealed class DownloadWatch
    {
        internal sealed class Entry
        {
            public string Path;
            public long Length;
            public DateTime Written, Created;
            public bool CanOpen;   // (only checked for archives written since the watch started)
        }

        internal sealed class Snapshot
        {
            public readonly List<Entry> Archives = new List<Entry>();
            public bool Busy;      // a browser is still writing a download (.crdownload, .part…) in the last two minutes
            public int Number;
        }

        private static readonly string[] ArchiveExt = { ".zip", ".7z", ".rar", ".dll" };
        private static readonly string[] PartialExt = { ".crdownload", ".part", ".partial", ".download" };

        private readonly object _lock = new object();
        private Snapshot _latest = new Snapshot();
        private Thread _thread;
        private volatile bool _run;
        private List<string> _dirs = new List<string>();
        private DateTime _since;
        private int _number;

        public Snapshot Latest { get { lock (_lock) return _latest; } }

        public void Start(List<string> dirs, DateTime since)
        {
            Stop();
            _dirs = new List<string>(dirs);
            _since = since;
            lock (_lock) _latest = new Snapshot();
            _run = true;
            _thread = new Thread(Loop) { IsBackground = true, Name = "NomadModManager downloads", Priority = ThreadPriority.BelowNormal };
            _thread.Start();
        }

        public void Stop()
        {
            _run = false;
            _thread = null;
        }

        private void Loop()
        {
            while (_run)
            {
                try
                {
                    var snap = new Snapshot { Number = ++_number };
                    var now = DateTime.Now;
                    foreach (var dir in _dirs)
                    {
                        string[] files;
                        try { files = Directory.GetFiles(dir); } catch { continue; }
                        foreach (var path in files)
                        {
                            if (!_run) return;
                            var ext = (Path.GetExtension(path) ?? "").ToLowerInvariant();
                            try
                            {
                                var fi = new FileInfo(path);
                                var written = fi.LastWriteTimeUtc.ToLocalTime();
                                if (Array.IndexOf(PartialExt, ext) >= 0) { if ((now - written).TotalMinutes < 2) snap.Busy = true; continue; }
                                if (Array.IndexOf(ArchiveExt, ext) < 0) continue;
                                var created = File.GetCreationTimeUtc(path).ToLocalTime();
                                if ((now - written).TotalHours >= 24 && written < _since && created < _since) continue;   // old: neither new nor recent
                                var e = new Entry { Path = path, Length = fi.Length, Written = written, Created = created };
                                if ((e.Written >= _since || e.Created >= _since) && e.Length > 0)
                                {
                                    try { using (File.Open(e.Path, FileMode.Open, FileAccess.Read, FileShare.Read)) { } e.CanOpen = true; } catch { }
                                }
                                snap.Archives.Add(e);
                            }
                            catch { }
                        }
                    }
                    lock (_lock) _latest = snap;
                }
                catch { }
                for (var i = 0; i < 10 && _run; i++) Thread.Sleep(100);
            }
        }

        /// <summary>
        /// Every folder the player's web browsers save downloads to: the DownloadsFolder setting, the download folder set in
        /// Opera, Opera GX, Chrome, Edge, Brave, Vivaldi and Firefox, and Windows' own Downloads folder (which can be moved,
        /// e.g. to E:\Downloads). Looked up again each time a mod opens, so a changed browser setting counts.
        /// </summary>
        public static List<string> Folders()
        {
            var dirs = new List<string>();
            void Add(string d)
            {
                try
                {
                    d = Environment.ExpandEnvironmentVariables((d ?? "").Trim().Trim('"'));
                    if (d.Length > 0 && Directory.Exists(d) && !dirs.Any(x => string.Equals(x.TrimEnd('\\', '/'), d.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))) dirs.Add(d);
                }
                catch { }
            }
            Add(ModManagerPlugin.I?.DownloadsFolder?.Value);
            var roaming = Environment.GetEnvironmentVariable("APPDATA") ?? "";
            var local = Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "";
            // Chromium browsers keep it in their Preferences file: "download": { "default_directory": "..." }
            foreach (var pref in new[]
            {
                Path.Combine(roaming, @"Opera Software\Opera Stable\Preferences"),
                Path.Combine(roaming, @"Opera Software\Opera Stable\Default\Preferences"),
                Path.Combine(roaming, @"Opera Software\Opera GX Stable\Preferences"),
                Path.Combine(roaming, @"Opera Software\Opera GX Stable\Default\Preferences"),
                Path.Combine(local, @"Google\Chrome\User Data\Default\Preferences"),
                Path.Combine(local, @"Microsoft\Edge\User Data\Default\Preferences"),
                Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data\Default\Preferences"),
                Path.Combine(local, @"Vivaldi\User Data\Default\Preferences"),
            })
            {
                try
                {
                    if (!File.Exists(pref)) continue;
                    var j = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(pref));
                    Add((string)j.SelectToken("download.default_directory"));
                    Add((string)j.SelectToken("savefile.default_directory"));
                }
                catch { }
            }
            // Firefox: user_pref("browser.download.dir", "...") in each profile's prefs.js
            try
            {
                var profiles = Path.Combine(roaming, @"Mozilla\Firefox\Profiles");
                if (Directory.Exists(profiles))
                    foreach (var prof in Directory.GetDirectories(profiles))
                    {
                        var js = Path.Combine(prof, "prefs.js");
                        if (!File.Exists(js)) continue;
                        foreach (var line in GameFile.ReadAllLines(js))
                        {
                            if (line.IndexOf("\"browser.download.dir\"", StringComparison.Ordinal) < 0) continue;
                            var parts = line.Split('"');
                            if (parts.Length >= 4) Add(parts[3].Replace("\\\\", "\\"));
                        }
                    }
            }
            catch { }
            // Windows' Downloads folder, wherever it was moved to
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders"))
                    Add(k?.GetValue("{374DE290-123F-4565-9164-39C4925E467B}", null, Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames) as string);
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders"))
                    Add(k?.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") as string);
            }
            catch { }
            var home = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
            if (home.Length > 0) Add(Path.Combine(home, "Downloads"));
            return dirs;
        }
    }
}
