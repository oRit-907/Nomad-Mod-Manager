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
    internal sealed class NexusMod
    {
        public int Id;
        public string Name = "";
        public string Summary = "";
        public string Version = "";
        public string Author = "";
        public long Downloads;
        public long Endorsements;
        public string Thumb = "";
        public bool Hidden;            // not something to install: nobody has downloaded it, or its files are only programs (.exe)
        public string Category = "";   // our own category (Nexus files every Nomad Drive mod as Miscellaneous)
        public string PageUrl => $"https://www.nexusmods.com/{NexusApi.GameDomain}/mods/{Id}";
    }

    internal sealed class NexusFile
    {
        public int Id;
        public string Name = "", Version = "", Category = "", Description = "";
        public DateTime Date;
        public long Size;
        public bool Primary;
        public List<string> Changelog = new List<string>();
        public bool IsCurrent => Category == "MAIN" || Category == "OPTIONAL" || Category == "UPDATE" || Category == "MISCELLANEOUS";
    }

    internal sealed class NexusRequirement
    {
        public int ModId;            // 0 = not a Nomad Drive mod on Nexus
        public string Name = "", Url = "", Notes = "";
        public bool External;
    }

    /// <summary>A mod's full page: description, files (with changelogs) and requirements.</summary>
    internal sealed class NexusDetails
    {
        public NexusMod Mod;
        public string Description = "";
        public string Picture = "";
        public DateTime Updated;
        public readonly List<KeyValuePair<string, string>> Images = new List<KeyValuePair<string, string>>(); // picture URL, its label
        public readonly List<NexusFile> Files = new List<NexusFile>();
        public readonly List<NexusRequirement> Requirements = new List<NexusRequirement>();
    }

    /// <summary>Browses Nexus with the public v2 GraphQL API (no login needed), Nomad Drive only.</summary>
    internal sealed class NexusFileInfo
    {
        public int Id;
        public string Name = "", Version = "", FileName = "", Category = "";
        public long Date;
    }

    internal static class NexusApi
    {
        public const string GameDomain = "nomaddrive";
        public const int GameId = 9724;
        public const int DownloaderModId = 51;
        private const string Url = "https://api.nexusmods.com/v2/graphql";
        private const string Fields = "modId name summary version author downloads endorsements thumbnailUrl modCategory { name }";

        private static readonly string[] SortKeys = { "updatedAt", "downloads", "endorsements", "createdAt" };

        private static readonly HashSet<string> ProgramExt = new HashSet<string> { "exe", "msi" };
        private static readonly HashSet<string> OldCategories = new HashSet<string> { "ARCHIVED", "OLD_VERSION", "REMOVED", "DELETED" };
        private static readonly Dictionary<string, Texture2D> Thumbs = new Dictionary<string, Texture2D>();
        private static readonly HashSet<string> ThumbLoading = new HashSet<string>();

        /// <summary>The name and author of one Nexus mod (for the install record).</summary>
        public static IEnumerator Info(int modId, Action<string, string, string> done)
        {
            string name = "", author = "", version = "";
            yield return Query($"query {{ mod(modId: {modId}, gameId: {GameId}) {{ name author version }} }}", null, d =>
            {
                name = (string)d?["mod"]?["name"] ?? ""; author = (string)d?["mod"]?["author"] ?? ""; version = (string)d?["mod"]?["version"] ?? "";
            }, e => { });
            done(name, author, version);
        }

        internal static IEnumerator Query(string query, JObject vars, Action<JToken> ok, Action<string> fail)
        {
            var body = new JObject { ["query"] = query };
            if (vars != null) body["variables"] = vars;
            using (var req = new UnityWebRequest(Url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None)));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Application-Name", "NomadModManager");
                req.SetRequestHeader("Application-Version", ModManagerPlugin.Version);
                req.timeout = 20;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { fail("Couldn't reach Nexus Mods (" + req.error + ")"); yield break; }
                JObject root;
                try { root = JObject.Parse(req.downloadHandler.text); }
                catch { fail("Nexus sent something unexpected"); yield break; }
                if (root["errors"] is JArray errs && errs.Count > 0) { fail("Nexus: " + (string)errs[0]["message"]); yield break; }
                ok(root["data"]);
            }
        }

        private static NexusMod Parse(JToken n) => Classified(ParseRaw(n));

        private static NexusMod ParseRaw(JToken n) => new NexusMod
        {
            Id = (int?)n["modId"] ?? 0,
            Name = Html((string)n["name"] ?? ""),
            Summary = Html((string)n["summary"] ?? "").Replace("<br />", " ").Replace("\n", " ").Trim(),
            Version = (string)n["version"] ?? "",
            Author = (string)n["author"] ?? "",
            Downloads = (long?)n["downloads"] ?? 0,
            Endorsements = (long?)n["endorsements"] ?? 0,
            Thumb = (string)n["thumbnailUrl"] ?? ""
        };

        private static NexusMod Classified(NexusMod m) { m.Category = Categories.Classify(m.Name, m.Summary); return m; }

        /// <summary>Decodes the HTML entities Nexus uses in names and summaries (System.Net.WebUtility is stripped from the game).</summary>
        internal static string Html(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('&') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (var i = 0; i < s.Length; i++)
            {
                var semi = s[i] == '&' ? s.IndexOf(';', i) : -1;
                if (semi > i && semi - i <= 10)
                {
                    var ent = s.Substring(i + 1, semi - i - 1);
                    string rep = null;
                    switch (ent)
                    {
                        case "amp": rep = "&"; break;
                        case "lt": rep = "<"; break;
                        case "gt": rep = ">"; break;
                        case "quot": rep = "\""; break;
                        case "apos": rep = "'"; break;
                        case "nbsp": rep = " "; break;
                        default:
                            if (ent.StartsWith("#x") && int.TryParse(ent.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out var hx)) rep = char.ConvertFromUtf32(hx);
                            else if (ent.StartsWith("#") && int.TryParse(ent.Substring(1), out var dc)) rep = char.ConvertFromUtf32(dc);
                            break;
                    }
                    if (rep != null) { sb.Append(rep); i = semi; continue; }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }
}
