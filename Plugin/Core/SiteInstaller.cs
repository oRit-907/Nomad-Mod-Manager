using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace NomadModManager
{
    /// <summary>
    /// Website mods: downloads a file from nomaddrivemods.online, checks it against the site's SHA-256 and installs it
    /// with <see cref="ModInstaller"/> (as Nomad Mod Downloader does), and keeps the account's subscriptions installed.
    /// </summary>
    internal static class SiteInstaller
    {
        // ------------------------------------------------------------------
        // Installing

        public static int Busy;            // the mod being installed (0 = none)
        public static float Progress;
        public static string Status = "";

        /// <summary>Downloads a version (the newest if versionId is 0), checks it, and puts its files in place.</summary>
        public static IEnumerator Install(int modId, int versionId, Action<bool, string> done, bool sub = false)
        {
            if (Edition.Nexus) { done(false, "Website mods aren't part of the Nexus edition of the Mods menu."); yield break; }
            if (Busy != 0) { done(false, "Another mod is still installing."); yield break; }
            Busy = modId; Progress = 0; Status = "Getting the mod's details…";
            try
            {
                SiteDetails d = null; string err = null;
                yield return SiteApi.Details(modId, (x, e) => { d = x; err = e; });
                if (d == null) { done(false, err ?? "Couldn't load the mod."); yield break; }
                var v = versionId > 0 ? d.Versions.FirstOrDefault(x => x.Id == versionId) : d.Versions.FirstOrDefault();
                if (v == null || v.Download.Length == 0) { done(false, "That file isn't available."); yield break; }
                var ext = Path.GetExtension(v.File).ToLowerInvariant();
                if (ext == ".exe") { done(false, $"{d.Mod.Name}: that file is a program (.exe). The Mods menu only installs mods, never programs."); yield break; }
                if (ext != ".zip" && ext != ".dll")
                {
                    done(false, $"{d.Mod.Name} comes as a {ext} file, which the game can't unpack. Opened its page: download it there and install it by hand.");
                    Application.OpenURL(d.Mod.Page);
                    yield break;
                }

                // Download to BepInEx\NomadModManager\downloads
                var dir = Path.Combine(Pending.Dir(Paths.GameRootPath), "downloads");
                Directory.CreateDirectory(dir);
                var tmp = Path.Combine(dir, $"site-{modId}-{v.Id}{ext}");
                Status = $"Downloading {d.Mod.Name}…";
                using (var req = new UnityWebRequest(v.Download, "GET"))
                {
                    req.downloadHandler = new DownloadHandlerFile(tmp, false);
                    SiteAccount.Sign(req); // counts as the player's download, so the site tells them about updates
                    req.timeout = 600;
                    var op = req.SendWebRequest();
                    while (!op.isDone) { if (v.Size > 0) Progress = Mathf.Clamp01(req.downloadedBytes / (float)v.Size) * 0.9f; yield return null; }
                    if (req.result != UnityWebRequest.Result.Success) { try { File.Delete(tmp); } catch { } done(false, $"The download failed ({req.error})."); yield break; }
                }
                Progress = 0.92f; Status = "Checking the file…";
                yield return null;

                string result = null; var ok = false;
                Status = "Installing…";
                // 1.16.4: checked and unpacked away from the game's thread (a big mod used to freeze the game for about two seconds).
                var job = System.Threading.Tasks.Task.Run(() =>
                {
                    if (v.Sha256.Length == 64 && ModInstaller.Sha256(tmp) != v.Sha256) throw new InvalidOperationException("The download doesn't match the file on the site (it may have been cut off). Try again.");
                    return ModInstaller.InstallSiteFile(tmp, d, v, sub);
                });
                while (!job.IsCompleted) yield return null;
                try
                {
                    var restart = job.GetAwaiter().GetResult();
                    ok = true;
                    result = restart ? $"{d.Mod.Name} v{v.Version.TrimStart('v', 'V')} is installed — it replaces files in use, so it switches over when you restart."
                                     : $"{d.Mod.Name} v{v.Version.TrimStart('v', 'V')} is installed.";
                    Activity.Add($"Installed {d.Mod.Name} v{v.Version} from {SiteApi.HostName}");
                }
                catch (Exception e)
                {
                    result = $"Couldn't install {d.Mod.Name}: {e.Message}";
                    ModManagerPlugin.Log.LogWarning(result + "\n" + e);
                }
                finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } ModCatalog.ForgetFiles(); }
                Progress = 1f;
                done(ok, result);
            }
            finally { Busy = 0; Status = ""; }
        }

        // ------------------------------------------------------------------
        // Subscriptions: mods the player subscribed to on the website install, update and uninstall by themselves.

        public static bool Syncing;
        private static float _lastSync = -999f;

        /// <summary>
        /// Brings the game in line with the account's subscriptions: installs subscribed mods that are missing, updates
        /// them when the site has a newer file, and removes mods installed for a subscription the player ended.
        /// report(text, good) tells the player what happened; changed() runs when files changed.
        /// </summary>
        public static IEnumerator SyncSubscriptions(Action<string, bool> report, Action changed, bool force = false)
        {
            if (Edition.Nexus || Syncing || !SiteAccount.Has || Busy != 0) yield break;
            if (!force && Time.realtimeSinceStartup - _lastSync < 120f) yield break; // at most every 2 minutes
            Syncing = true; _lastSync = Time.realtimeSinceStartup;
            try
            {
                JObject j = null; long code = 0;
                yield return SiteAccount.Post("account.subscriptions", new Dictionary<string, string> { ["bep"] = Bep.Major.ToString() }, (x, c) => { j = x; code = c; });
                if (j == null || code != 200 || !(j["mods"] is JArray arr)) yield break;
                var subs = arr.Select(t => (Id: (int?)t["id"] ?? 0, VersionId: (int?)t["versionId"] ?? 0, Name: (string)t["name"] ?? "", Version: (string)t["version"] ?? "")).Where(t => t.Id > 0).ToList();
                var wanted = new HashSet<int>(subs.Select(s => s.Id));
                int added = 0, updated = 0, removed = 0;

                foreach (var s in subs)
                {
                    if (s.VersionId <= 0) continue;
                    if (ModEntry.IsLoaderName(s.Name)) continue;   // BepInEx: already there (Check BepInEx looks after it)
                    if (MatchHost.IsPinned(s.Id)) continue;   // held on a host's version until "Back to my mods"
                    var have = Manifest.Site().FirstOrDefault(m => m.SiteId == s.Id);
                    if (have != null && have.SiteVersionId == s.VersionId)
                    {
                        if (!have.Sub) { have.Sub = true; Manifest.Put(have); } // now kept by the subscription
                        continue;
                    }
                    // Never swap a newer copy for an older one: when the mod's own DLL (say a test build) is newer than the
                    // website's version, keep it and say so once.
                    if (have != null && s.Version.Length > 0)
                    {
                        var mine = InstalledDllVersion(have);
                        if (mine.Length > 0 && ModVersion.IsNewer(mine, s.Version))
                        {
                            if (_keptNewer.Add(s.Id + "|" + s.VersionId))
                                ModManagerPlugin.Log.LogMessage($"Subscription {s.Name}: kept your installed {mine}, it's newer than the website's {s.Version}.");
                            continue;
                        }
                        // The same version number (a file uploaded again): nothing to update.
                        if (ModVersion.Same(mine.Length > 0 ? mine : have.Version, s.Version)) continue;
                    }
                    var ok = false; string msg = null;
                    yield return Install(s.Id, s.VersionId, (o, m) => { ok = o; msg = m; }, sub: true);
                    if (ok) { if (have == null) added++; else updated++; }
                    else if (msg != null) ModManagerPlugin.Log.LogWarning("Subscription " + s.Name + ": " + msg);
                }

                foreach (var gone in Manifest.Site().Where(m => m.Sub && !wanted.Contains(m.SiteId)).ToList())
                {
                    ModInstaller.Uninstall(gone);
                    Activity.Add($"Removed {gone.Name} (unsubscribed on {SiteApi.HostName})");
                    removed++;
                }

                if (added + updated + removed > 0)
                {
                    changed?.Invoke();
                    report?.Invoke($"Subscriptions synced: {added} installed, {updated} updated, {removed} removed. Restart the game if a mod asks for it.", true);
                }
            }
            finally { Syncing = false; }
        }

        private static readonly HashSet<string> _keptNewer = new HashSet<string>();

        /// <summary>The version of the plugin a website install's DLLs hold (the running one, else read from the file).</summary>
        private static string InstalledDllVersion(InstalledMod mod)
        {
            try
            {
                var root = Paths.GameRootPath;
                var best = "";
                foreach (var rel in mod.Files.Where(f => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
                {
                    var full = Path.GetFullPath(ModInstaller.SafeJoin(root, rel));
                    foreach (var info in Bep.Plugins.Values)
                    {
                        if (info?.Location == null) continue;
                        if (!Path.GetFullPath(info.Location).Equals(full, StringComparison.OrdinalIgnoreCase)) continue;
                        var v = info.Metadata.Version.ToString();
                        if (best.Length == 0 || ModVersion.IsNewer(v, best)) best = v;
                    }
                }
                return best;
            }
            catch { return ""; }
        }
    }
}
