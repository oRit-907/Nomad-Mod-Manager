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

        public static readonly string[] SortNames = { "Updated", "Downloads", "Endorsed", "Newest" };
        private static readonly string[] SortKeys = { "updatedAt", "downloads", "endorsements", "createdAt" };

        private static readonly HashSet<string> ProgramExt = new HashSet<string> { "exe", "msi" };
        private static readonly HashSet<string> OldCategories = new HashSet<string> { "ARCHIVED", "OLD_VERSION", "REMOVED", "DELETED" };
        private static readonly Dictionary<string, Texture2D> Thumbs = new Dictionary<string, Texture2D>();
        private static readonly HashSet<string> ThumbLoading = new HashSet<string>();

        public static IEnumerator Search(string text, int sort, int offset, int count, Action<List<NexusMod>, int, string> done)
        {
            var filter = new JObject { ["gameDomainName"] = new JArray(new JObject { ["value"] = GameDomain, ["op"] = "EQUALS" }) };
            if (!string.IsNullOrEmpty(text?.Trim()))
                filter["name"] = new JArray(new JObject { ["value"] = text.Trim(), ["op"] = "WILDCARD" });
            var sortArr = new JArray(new JObject { [SortKeys[Mathf.Clamp(sort, 0, 3)]] = new JObject { ["direction"] = "DESC" } });
            var vars = new JObject { ["f"] = filter, ["s"] = sortArr, ["o"] = offset, ["c"] = count };
            const string q = "query($f: ModsFilter, $s: [ModsSort!], $o: Int, $c: Int) { mods(filter: $f, sort: $s, offset: $o, count: $c) { totalCount nodes { " + Fields + " } } }";

            JToken data = null; string err = null;
            yield return Query(q, vars, d => data = d, e => err = e);
            if (err != null) { done(null, 0, err); yield break; }
            var list = (data?["mods"]?["nodes"] as JArray ?? new JArray()).Select(Parse).ToList();
            foreach (var m in list) if (m.Downloads == 0 || ModEntry.HiddenFromBrowse(m.Name, m.Author)) m.Hidden = true;

            // Mods with no file to download, or whose current files are all programs (.exe/.msi): one request for the whole page.
            var check = list.Where(m => !m.Hidden).Select(m => m.Id).ToList();
            if (check.Count > 0)
            {
                var sb = new StringBuilder("query {");
                foreach (var id in check) sb.Append($" m{id}: modFiles(modId: {id}, gameId: {GameId}) {{ category detectedFileExtension sizeInBytes }}");
                sb.Append(" }");
                JToken files = null;
                yield return Query(sb.ToString(), null, d => files = d, e => { });
                if (files is JObject fo)
                    foreach (var m in list)
                    {
                        if (!(fo["m" + m.Id] is JArray arr)) continue;
                        // A current file with no size is a placeholder Nexus has nothing behind; it can't be downloaded.
                        var current = arr.Where(f => !OldCategories.Contains(((string)f["category"] ?? "").ToUpperInvariant())
                                                     && long.TryParse((string)f["sizeInBytes"], out var bytes) && bytes > 0).ToList();
                        if (current.Count == 0) { m.Hidden = true; continue; }
                        if (current.All(f => ProgramExt.Contains(((string)f["detectedFileExtension"] ?? "").ToLowerInvariant()))) m.Hidden = true;
                    }
            }
            done(list, (int?)data?["mods"]?["totalCount"] ?? list.Count, null);
        }

        /// <summary>Latest version and author of several mods in one request.</summary>
        /// <remarks>40 mods a request; more go in further requests (1.17.6: before, mods past the first 40 were never checked).</remarks>
        public static IEnumerator Lookup(IEnumerable<int> ids, Action<List<NexusMod>> done)
        {
            var all = ids.Distinct().ToList();
            var result = new List<NexusMod>();
            for (var start = 0; start < all.Count; start += 40)
            {
                var sb = new StringBuilder("query {");
                foreach (var id in all.Skip(start).Take(40)) sb.Append($" m{id}: mod(modId: {id}, gameId: {GameId}) {{ {Fields} }}");
                sb.Append(" }");
                JToken data = null;
                yield return Query(sb.ToString(), null, d => data = d, e => ModManagerPlugin.Log.LogWarning("Update check failed: " + e));
                if (data is JObject o) foreach (var p in o.Properties()) if (p.Value is JObject) result.Add(Parse(p.Value));
            }
            done(result);
        }

        /// <summary>Everything on a mod's page, in one request.</summary>
        public static IEnumerator Details(int id, Action<NexusDetails, string> done)
        {
            var q = $"query {{ mod(modId: {id}, gameId: {GameId}) {{ {Fields} description pictureUrl updatedAt modRequirements {{ nexusRequirements {{ nodes {{ modId modName gameId externalRequirement url notes }} }} }} }} "
                    + $"modFiles(modId: {id}, gameId: {GameId}) {{ fileId name version category date description changelogText primary sizeInBytes }} }}";
            JToken data = null; string err = null;
            yield return Query(q, null, d => data = d, e => err = e);
            if (err != null || data?["mod"] == null) { done(null, err ?? "Nexus didn't send the mod's page"); yield break; }
            var d2 = new NexusDetails { Mod = Parse(data["mod"]) };
            d2.Description = BbText(Html((string)data["mod"]["description"] ?? ""));
            d2.Picture = (string)data["mod"]["pictureUrl"] ?? "";
            // Nexus's API only gives the main picture; pictures put in the description with [img] count too.
            if (d2.Picture.Length > 0) d2.Images.Add(new KeyValuePair<string, string>(d2.Picture, "Main picture"));
            foreach (System.Text.RegularExpressions.Match im in new System.Text.RegularExpressions.Regex(@"\[img[^\]]*\]\s*(https?://[^\[\s]+?)\s*\[/img\]", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Matches(Html((string)data["mod"]["description"] ?? "")))
                AddImage(d2, im.Groups[1].Value, "");
            if (DateTime.TryParse((string)data["mod"]["updatedAt"], null, System.Globalization.DateTimeStyles.None, out var up)) d2.Updated = up;
            foreach (var n in data["mod"]["modRequirements"]?["nexusRequirements"]?["nodes"] as JArray ?? new JArray())
            {
                var ext = (bool?)n["externalRequirement"] ?? false;
                var game = (string)n["gameId"];
                d2.Requirements.Add(new NexusRequirement
                {
                    ModId = !ext && (game == null || game == GameId.ToString()) ? int.TryParse((string)n["modId"], out var mid) ? mid : 0 : 0,
                    Name = Html((string)n["modName"] ?? ""), Url = (string)n["url"] ?? "", Notes = Html((string)n["notes"] ?? ""), External = ext,
                });
            }
            foreach (var f in data["modFiles"] as JArray ?? new JArray())
            {
                var file = new NexusFile
                {
                    Id = (int?)f["fileId"] ?? 0,
                    Name = Html((string)f["name"] ?? ""), Version = (string)f["version"] ?? "", Category = ((string)f["category"] ?? "").ToUpperInvariant(),
                    Description = BbText(Html((string)f["description"] ?? "")), Size = (long?)f["sizeInBytes"] ?? 0, Primary = (bool?)f["primary"] ?? false,
                };
                var secs = (long?)f["date"] ?? 0;
                file.Date = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(secs).ToLocalTime();
                if (f["changelogText"] is JArray cl) file.Changelog.AddRange(cl.Select(x => BbText(Html((string)x ?? ""))).Where(x => x.Length > 0));
                d2.Files.Add(file);
            }
            d2.Files.Sort((a, b) => b.IsCurrent != a.IsCurrent ? (b.IsCurrent ? 1 : -1) : b.Date.CompareTo(a.Date));
            done(d2, null);
        }

        /// <summary>Adds a picture to a mod's Images tab unless it is already there.</summary>
        public static void AddImage(NexusDetails d, string url, string label)
        {
            if (string.IsNullOrEmpty(url) || d.Images.Any(i => string.Equals(i.Key, url, StringComparison.OrdinalIgnoreCase))) return;
            d.Images.Add(new KeyValuePair<string, string>(url, label ?? ""));
        }

        /// <summary>Nexus descriptions are BBCode with &lt;br /&gt; line breaks: turn them into plain text with bullets.</summary>
        public static string BbText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", "");
            if (s.IndexOf("<br", StringComparison.OrdinalIgnoreCase) >= 0) s = s.Replace("\n", ""); // the <br />s are the line breaks
            s = s.Replace("<br />", "\n").Replace("<br/>", "\n").Replace("<br>", "\n");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[img[^\]]*\].*?\[/img\]", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[youtube\].*?\[/youtube\]", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[\*\]", "\n•  ");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[/\*\]", "");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[/?list[^\]]*\]", "\n");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[line\]", "\n――――――\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[/?(heading|center|quote|spoiler|code)[^\]]*\]", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\[/?[a-zA-Z]+(=[^\]]*)?\]", "");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"<[^>]+>", "");
            var lines = s.Split('\n').Select(l => l.Trim()).ToList();
            var sb = new StringBuilder();
            var blank = 0;
            foreach (var l in lines)
            {
                if (l.Length == 0 || l == "•") { if (++blank == 1 && sb.Length > 0) sb.Append('\n'); continue; }
                blank = 0;
                sb.Append(l).Append('\n');
            }
            return sb.ToString().Trim();
        }

        /// <summary>A Nexus mod's files: (file id, name, version, file name), newest first. For naming what the player downloaded.</summary>
        public static IEnumerator Files(int modId, Action<List<NexusFileInfo>> done)
        {
            var list = new List<NexusFileInfo>();
            yield return Query($"query {{ modFiles(modId: {modId}, gameId: {GameId}) {{ fileId name version uri date category }} }}", null, d =>
            {
                foreach (var f in d?["modFiles"] as JArray ?? new JArray())
                    list.Add(new NexusFileInfo { Id = (int?)f["fileId"] ?? 0, Name = (string)f["name"] ?? "", Version = (string)f["version"] ?? "", FileName = (string)f["uri"] ?? "",
                                                 Date = (long?)f["date"] ?? 0, Category = (string)f["category"] ?? "" });
            }, e => { });
            done(list.OrderByDescending(f => f.Date).ToList());
        }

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

        /// <summary>The mod's thumbnail, or null while it loads (or if it's a format Unity can't read).</summary>
        // 1.13.1: when used, so the least recently shown pictures can be let go (at most ThumbLimit kept).
        private static readonly Dictionary<string, float> ThumbUsed = new Dictionary<string, float>();
        private const int ThumbLimit = 160;

        public static Texture2D Thumb(MonoBehaviour host, string url)
        {
            if (string.IsNullOrEmpty(url)) return null;
            if (Thumbs.TryGetValue(url, out var t)) { ThumbUsed[url] = Time.unscaledTime; return t; }
            if (ThumbLoading.Add(url)) host.StartCoroutine(LoadThumb(url));
            return null;
        }

        private static int _thumbGen;

        /// <summary>Over the limit: the pictures not shown for the longest go (only ones not shown in the last 10 s).</summary>
        private static void TrimThumbs()
        {
            if (Thumbs.Count <= ThumbLimit) return;
            var now = Time.unscaledTime;
            foreach (var url in ThumbUsed.Where(kv => now - kv.Value > 10f).OrderBy(kv => kv.Value).Take(Thumbs.Count - ThumbLimit).Select(kv => kv.Key).ToList())
            {
                if (Thumbs.TryGetValue(url, out var tex) && tex != null) UnityEngine.Object.Destroy(tex);
                Thumbs.Remove(url); ThumbUsed.Remove(url); ThumbLoading.Remove(url);
            }
        }

        /// <summary>Forgets the pictures it has (the Refresh button), so changed ones load again.</summary>
        public static void ClearThumbs(Func<string, bool> which)
        {
            foreach (var url in Thumbs.Keys.Where(which).ToList())
            {
                if (Thumbs[url] != null) UnityEngine.Object.Destroy(Thumbs[url]);
                Thumbs.Remove(url);
                ThumbUsed.Remove(url);
                ThumbLoading.Remove(url);
            }
            _thumbGen++;
        }

        private static int _thumbFrame = -1;

        private static IEnumerator LoadThumb(string url)
        {
            // After a refresh, ask past any cached copy of the picture.
            var fetch = _thumbGen > 0 ? url + (url.Contains("?") ? "&" : "?") + "r=" + _thumbGen : url;
            using (var req = UnityWebRequest.Get(fetch))
            {
                req.timeout = 20;
                yield return req.SendWebRequest();
                Texture2D tex = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var data = req.downloadHandler.data;
                    if (WebP.IsWebP(data)) // Nexus serves WebP
                    {
                        // 1.16.4: decoded away from the game's thread and shrunk to thumbnail size; one texture a frame.
                        int w = 0, h = 0;
                        var job = System.Threading.Tasks.Task.Run(() => WebP.DecodeRaw(data, 640, out w, out h));
                        while (!job.IsCompleted) yield return null;
                        var raw = job.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? job.Result : null;
                        while (Time.frameCount == _thumbFrame) yield return null;
                        _thumbFrame = Time.frameCount;
                        if (raw != null && w > 0 && h > 0)
                        {
                            try
                            {
                                tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                                tex.LoadRawTextureData(raw);
                                tex.Apply(false, true);
                            }
                            catch { if (tex != null) UnityEngine.Object.Destroy(tex); tex = null; }
                        }
                    }
                    else
                    {
                        while (Time.frameCount == _thumbFrame) yield return null;
                        _thumbFrame = Time.frameCount;
                        tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        if (!tex.LoadImage(data)) { UnityEngine.Object.Destroy(tex); tex = null; }
                    }
                    if (tex != null)
                    {
                        tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear; UnityEngine.Object.DontDestroyOnLoad(tex);
                        // Only the graphics card's copy is needed to draw it: the copy in memory is let go.
                        if (tex.isReadable) { try { tex.Apply(false, true); } catch { } }
                    }
                }
                Thumbs[url] = tex;
                ThumbUsed[url] = Time.unscaledTime;
                TrimThumbs();
            }
        }
    }
}
