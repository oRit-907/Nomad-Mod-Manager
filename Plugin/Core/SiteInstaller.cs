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
    /// 2.0.0: only the Mods menu's own update (website edition). Downloads its file from nomaddrivemods.online, checks it
    /// against the site's SHA-256 and puts it in place with <see cref="ModInstaller"/>. The menu doesn't install other mods.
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
    }
}
