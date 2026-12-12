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
    // =====================================================================
    // Where mods come from, laid out like Nomad Mod Downloader's Core/Catalog.cs:
    //   SiteApi       nomaddrivemods.online's public JSON API (its files download directly; every one passed VirusTotal)
    //   NexusApi      Nexus Mods' public API, Nomad Drive only (Core/NexusApi.cs)
    //   DownloadWatch the player's Downloads folders, for Nexus files they download in their own browser (Core/DownloadWatch.cs)
    // =====================================================================

    internal sealed class SiteMod
    {
        public int Id;
        public string Name = "", Summary = "", Category = Categories.Misc, Author = "", Version = "";
        public int VersionId, Downloads, Endorsements;
        public int NexusId;   // the same mod on Nexus Mods, when the author linked it (0 = not linked)
        public long Updated;
        public string Thumb = "", Page = "";
        public string Card = "", Header = "";   // the author's square card picture and wide header banner ("" = none)
        public string[] Dlls = new string[0];   // name keys of the plugin files in the mod's download (since 1.17.1)

        public static SiteMod Parse(JToken t) => new SiteMod
        {
            Id = (int?)t["id"] ?? 0,
            Name = (string)t["name"] ?? "",
            Summary = (string)t["summary"] ?? "",
            Category = (string)t["category"] ?? Categories.Misc,
            Author = (string)t["author"] ?? "",
            Version = (string)t["version"] ?? "",
            NexusId = (int?)t["nexusId"] ?? 0,
            VersionId = (int?)t["versionId"] ?? 0,
            Downloads = (int?)t["downloads"] ?? 0,
            Endorsements = (int?)t["endorsements"] ?? 0,
            Updated = (long?)t["updated"] ?? 0,
            Thumb = (string)t["thumb"] ?? "",
            Card = (string)t["card"] ?? "",
            Header = (string)t["header"] ?? "",
            Page = (string)t["page"] ?? "",
            Dlls = (t["dlls"] as JArray)?.Select(d => ModCatalog.NameKey((string)d)).ToArray() ?? new string[0],
        };
    }

    internal sealed class SiteVersion
    {
        public int Id;
        public string Version = "", Changelog = "", File = "", Sha256 = "", Download = "";
        public long Size, Created;
    }

    internal sealed class SiteRequirement
    {
        public int Id;                 // a mod on the site (0 = off-site)
        public string Name = "", Note = "", Url = "";
    }

    internal sealed class SiteDetails
    {
        public SiteMod Mod;
        public string Description = "", Requirements = "";
        public List<SiteVersion> Versions = new List<SiteVersion>();
        public List<SiteRequirement> Requires = new List<SiteRequirement>();
        public List<KeyValuePair<string, string>> Images = new List<KeyValuePair<string, string>>(); // picture URL, its label
        public bool Endorsed, Mine, Subscribed;     // for the player's website account (false without one)
        public bool BugReports = true;              // players can report bugs on the mod's page (the author can turn it off)
    }

    /// <summary>nomaddrivemods.online's public JSON API (pages/api.php).</summary>
    internal static class SiteApi
    {
        /// <summary>
        /// Whether the website has a newer version than the one installed. A mod can have several files for the same version
        /// (BepInEx 5 and BepInEx 6), and the listing names the newest file, so a higher file id alone isn't an update:
        /// when both version numbers are known, the version number decides.
        /// </summary>
        public static bool SiteNewer(int latestId, string latestVersion, int installedId, string installedVersion)
        {
            if (latestId <= installedId) return false;
            if ((latestVersion ?? "").Trim().Length == 0 || (installedVersion ?? "").Trim().Length == 0) return true;
            return ModVersion.IsNewer(latestVersion, installedVersion);
        }

        public const string DefaultSite = "https://nomaddrivemods.online/";
        public static readonly string[] SortNames = { "Updated", "Newest", "Popular", "Endorsed" };
        private static readonly string[] SortKeys = { "updated", "new", "downloads", "endorsed" };

        /// <summary>The site's address (from the config), ending in "/". Falls back to http:// if https:// can't be reached.</summary>
        public static string Site = DefaultSite;
        private static bool _triedHttp;

        public static string HostName { get { try { return new Uri(Site).Host; } catch { return Site; } } }

        /// <summary>No secure certificate yet: switch to plain http once. True if it switched.</summary>
        public static bool TryHttpFallback()
        {
            if (_triedHttp || !Site.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return false;
            _triedHttp = true;
            Site = "http://" + Site.Substring(8);
            return true;
        }

        // ------------------------------------------------------------------
        // Reading the site

        internal static IEnumerator GetJson(string query, Action<JObject> ok, Action<string> fail)
        {
            if (Edition.Nexus) { fail("The website isn't part of the Nexus edition of the Mods menu."); yield break; }
            for (var attempt = 0; attempt < 2; attempt++)
            {
                // (&_= keeps a cache between here and the website from answering with an old copy: 1.17.6)
                using (var req = UnityWebRequest.Get(Site + "index.php?p=api&" + query + "&_=" + DateTime.UtcNow.Ticks))
                {
                    req.timeout = 20;
                    SiteAccount.Sign(req); // lets the site say whether this player endorsed the mod
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        JObject json = null;
                        try { json = JObject.Parse(req.downloadHandler.text); } catch { }
                        if (json == null) { fail($"{HostName} sent something that isn't a mod list. Is the address in the config right?"); yield break; }
                        ok(json);
                        yield break;
                    }
                    // No secure certificate yet: try plain http once.
                    if (attempt == 0 && !_triedHttp && Site.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && req.responseCode == 0)
                    {
                        _triedHttp = true;
                        Site = "http://" + Site.Substring(8);
                        continue;
                    }
                    var err = req.responseCode == 404 ? "Mod not found" : $"Couldn't reach {HostName} ({req.error})";
                    fail(err);
                    yield break;
                }
            }
        }

        public static IEnumerator Search(string text, int sort, string category, int page, Action<List<SiteMod>, int, Dictionary<string, int>, string> done)
        {
            var q = "do=mods&per=48&page=" + page + "&sort=" + SortKeys[Mathf.Clamp(sort, 0, SortKeys.Length - 1)];
            if (!string.IsNullOrEmpty(text?.Trim())) q += "&q=" + Uri.EscapeDataString(text.Trim());
            if (!string.IsNullOrEmpty(category)) q += "&cat=" + Uri.EscapeDataString(category);
            JObject json = null; string err = null;
            yield return GetJson(q, j => json = j, e => err = e);
            if (err != null) { done(null, 0, null, err); yield break; }
            var list = (json["mods"] as JArray ?? new JArray()).Select(SiteMod.Parse).Where(m => m.Id > 0 && m.VersionId > 0).ToList();
            var counts = new Dictionary<string, int>();
            foreach (var c in json["categories"] as JArray ?? new JArray()) counts[(string)c["name"] ?? ""] = (int?)c["count"] ?? 0;
            done(list, (int?)json["total"] ?? list.Count, counts, null);
        }

        public static IEnumerator Details(int id, Action<SiteDetails, string> done)
        {
            JObject json = null; string err = null;
            yield return GetJson("do=mod&id=" + id, j => json = j, e => err = e);
            if (err != null) { done(null, err); yield break; }
            // The site's descriptions are BBCode; it also sends a plain-text copy for games.
            var d = new SiteDetails
            {
                Mod = SiteMod.Parse(json),
                Description = (string)json["descriptionText"] ?? (string)json["description"] ?? "",
                Requirements = (string)json["requirementsText"] ?? (string)json["requirements"] ?? "",
                Endorsed = (bool?)json["endorsed"] ?? false,
                Subscribed = (bool?)json["subscribed"] ?? false,
                Mine = (bool?)json["mine"] ?? false,
                BugReports = (bool?)json["bugReports"] ?? true,
            };
            var labels = (json["imageLabels"] as JArray ?? new JArray()).Select(x => (string)x ?? "").ToList();
            var pics = (json["images"] as JArray ?? new JArray()).Select(x => (string)x ?? "").ToList();
            for (var i = 0; i < pics.Count; i++)
                if (pics[i].Length > 0) d.Images.Add(new KeyValuePair<string, string>(pics[i], i < labels.Count ? labels[i] : ""));
            foreach (var q in json["requires"] as JArray ?? new JArray())
                d.Requires.Add(new SiteRequirement { Id = (int?)q["id"] ?? 0, Name = (string)q["name"] ?? "", Note = (string)q["note"] ?? "", Url = (string)q["page"] ?? "" });
            foreach (var q in json["requiresOffsite"] as JArray ?? new JArray())
                d.Requires.Add(new SiteRequirement { Name = (string)q["name"] ?? "", Note = (string)q["note"] ?? "", Url = (string)q["url"] ?? "" });
            foreach (var v in json["versions"] as JArray ?? new JArray())
                d.Versions.Add(new SiteVersion
                {
                    Id = (int?)v["id"] ?? 0, Version = (string)v["version"] ?? "", Changelog = (string)v["changelog"] ?? "",
                    File = (string)v["file"] ?? "", Sha256 = ((string)v["sha256"] ?? "").ToLowerInvariant(), Download = (string)v["download"] ?? "",
                    Size = (long?)v["size"] ?? 0, Created = (long?)v["created"] ?? 0,
                });
            done(d, null);
        }

        /// <summary>The latest version of each installed website mod, for updates.</summary>
        public static IEnumerator Check(IEnumerable<int> ids, Action<List<SiteMod>> done, IEnumerable<int> nexusIds = null, IEnumerable<string> names = null)
        {
            if (Edition.Nexus) { done(new List<SiteMod>()); yield break; }   // Nexus edition: updates come from Nexus only
            var list = ids.Distinct().ToList();
            var nx = (nexusIds ?? Enumerable.Empty<int>()).Distinct().Take(200).ToList();
            var nm = (names ?? Enumerable.Empty<string>()).Distinct().Take(200).ToList();
            if (list.Count == 0 && nx.Count == 0 && nm.Count == 0) { done(new List<SiteMod>()); yield break; }
            JObject json = null;
            var q = "do=check&ids=" + string.Join(",", list.Select(i => i.ToString()).ToArray());
            if (nx.Count > 0) q += "&nexus=" + string.Join(",", nx.Select(i => i.ToString()).ToArray());
            if (nm.Count > 0) q += "&names=" + Uri.EscapeDataString(string.Join(",", nm.ToArray()));
            yield return GetJson(q, j => json = j, e => { });
            done(json == null ? new List<SiteMod>() : (json["mods"] as JArray ?? new JArray()).Select(SiteMod.Parse).ToList());
        }
    }
}
