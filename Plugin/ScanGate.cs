#nullable disable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using BepInEx;
using UnityEngine;

namespace NomadModManager
{
    /// <summary>
    /// Decides when the full mod scan (<see cref="ModCatalog.Refresh"/>) runs (since 1.17.3).
    /// The scan took 60-300 ms and made 20-170 MB of garbage each time, and it ran every few seconds. Now it runs only
    /// when something it reads changed: a mod's DLL, a staged update, the waiting-changes list, the downloader's list,
    /// a mod loaded without a restart. At the main menu or with the Mods menu open it also runs every 30 seconds.
    /// In a world the file check runs on a background thread and there is no timed scan.
    /// Anything done in the Mods menu still refreshes right away (the menu calls Refresh itself).
    /// </summary>
    internal static class ScanGate
    {
        private static long _lastSig;
        private static float _lastFull;
        private static int _logged;
        private static volatile bool _sigBusy, _sigReady;
        private static long _sigResult;

        /// <summary>Runs the scan if it's due. False: nothing changed, so new mods and waiting changes needn't be looked at either.</summary>
        public static bool Refresh(ModCatalog cat, bool atMenu, bool menuOpen)
        {
            var now = Time.realtimeSinceStartup;
            long sig;
            string why = null;
            if (_lastFull > 0 && !atMenu && !menuOpen)
            {
                // In a world: the signature is worked out on a background thread; the scan runs only if it changed.
                if (!_sigReady)
                {
                    if (!_sigBusy)
                    {
                        _sigBusy = true;
                        try
                        {
                            new Thread(() =>
                            {
                                try { _sigResult = Signature(); _sigReady = true; } catch { }
                                _sigBusy = false;
                            }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Nomad Mod Manager file check" }.Start();
                        }
                        catch { _sigBusy = false; }
                    }
                    return false;
                }
                _sigReady = false;
                sig = _sigResult;
                if (sig == _lastSig) return false;
                why = "a mod's files changed";
            }
            else
            {
                _sigReady = false;
                sig = Signature();
                if (_lastFull <= 0) why = "first";
                else if (sig != _lastSig) why = "a mod's files changed";
                else if (now - _lastFull >= 30f) why = "menu, every 30 s";
            }
            if (why == null) return false;
            _lastSig = sig;
            _lastFull = now;
            var sw = Stopwatch.StartNew();
            cat.Refresh();
            if (_logged < 12)
            {
                _logged++;
                ModManagerPlugin.Log.LogInfo($"Mod scan ({why}) took {sw.Elapsed.TotalMilliseconds:0} ms{(_logged == 12 ? "; no more of these lines this session." : ".")}");
            }
            return true;
        }

        /// <summary>A number that changes when anything the scan reads changes. Safe on a background thread.</summary>
        private static long Signature()
        {
            long sig = 17;
            string[] entries;
            try { entries = Directory.GetFileSystemEntries(Paths.PluginPath); }
            catch { return _lastSig; }
            sig = sig * 31 + entries.Length;
            var data = Path.Combine(Path.Combine(Paths.PluginPath, "NomadModManager"), "data");
            sig = sig * 31 + Stamp(data);
            sig = sig * 31 + Stamp(Path.Combine(data, "pending.txt"));
            sig = sig * 31 + Stamp(Path.Combine(Path.Combine(Paths.BepInExRootPath, "NomadModManager"), "pending.txt"));
            sig = sig * 31 + Stamp(Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NomadModDownloader"), "installed.json"));
            sig = sig * 31 + Count(Paths.ConfigPath, "*.nmm-new") + Count(Paths.PatcherPluginPath, "*.nmm-new");
            // Mods loaded without a restart; not the code Harmony and other mods make while the game runs.
            try { sig = sig * 31 + AppDomain.CurrentDomain.GetAssemblies().Count(a => { try { return !a.IsDynamic && !string.IsNullOrEmpty(a.Location); } catch { return false; } }); }
            catch { }
            foreach (var e in entries)
            {
                try
                {
                    if (Directory.Exists(e))
                    {
                        sig = sig * 31 + Count(e, "*.nmm-new");
                        var files = Directory.GetFiles(e, "*.dll*");
                        sig = sig * 31 + files.Length;
                        foreach (var f in files) sig = sig * 31 + Stamp(f);
                    }
                    else if (e.IndexOf(".dll", StringComparison.OrdinalIgnoreCase) >= 0) sig = sig * 31 + Stamp(e);
                }
                catch { }
            }
            return sig;
        }

        private static long Stamp(string p)
        {
            try
            {
                var f = new FileInfo(p);
                if (f.Exists) return f.LastWriteTimeUtc.Ticks + f.Length;
                if (Directory.Exists(p)) return Directory.GetLastWriteTimeUtc(p).Ticks;
            }
            catch { }
            return 0;
        }

        private static long Count(string dir, string pattern)
        {
            try { return Directory.Exists(dir) ? Directory.GetFiles(dir, pattern).Length : 0; }
            catch { return 0; }
        }
    }
}
