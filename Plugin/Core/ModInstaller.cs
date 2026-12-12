using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using BepInEx;
using Newtonsoft.Json.Linq;

namespace NomadModManager
{
    // =====================================================================
    // Installing mods, laid out like Nomad Mod Downloader's Core/ModInstaller.cs:
    //   InstalledMod / Manifest  what the menu installed (community.json for website mods, nexus.json for Nexus mods,
    //                            in BepInEx\NomadModManager; the same files Nomad Mod Downloader reads, in the same shape)
    //   InstallPlan / Analyze    where each file of a download goes (writes nothing)
    //   Install / Uninstall      puts the files in place, backs up what they replace, rolls back on failure
    // The game is always running here, so a DLL that's already there (loaded by the game) is written next to it as
    // *.nmm-new and swapped in at the next start (Shared/Pending.cs).
    // =====================================================================

    /// <summary>One mod the menu installed, from the website or from Nexus Mods (the Downloader's InstalledMod).</summary>
    internal sealed class InstalledMod
    {
        public string Id = "";                // "site:{SiteId}" or "{ModId}:{FileId}", as in Nomad Mod Downloader
        public int SiteId, SiteVersionId;     // from nomaddrivemods.online (0 = not from the site)
        public int ModId, FileId;             // from Nexus Mods (0 = not from Nexus)
        public string Name = "", Author = "", Version = "", FileName = "";
        public DateTime InstalledAt;
        public List<string> Files = new List<string>();     // relative to the game folder, '/' separated
        public List<string> Backups = new List<string>();   // files it replaced, kept in BepInEx\NomadModManager\backups\<Id>
        public bool Sub;                      // website: installed for a subscription (kept updated, removed on unsubscribe)

        public bool FromSite => SiteId > 0;

        public InstalledMod Copy() => new InstalledMod
        {
            Id = Id, SiteId = SiteId, SiteVersionId = SiteVersionId, ModId = ModId, FileId = FileId, Name = Name, Author = Author,
            Version = Version, FileName = FileName, InstalledAt = InstalledAt, Files = new List<string>(Files), Backups = new List<string>(Backups), Sub = Sub,
        };
    }

    /// <summary>
    /// The menu's install records. Website mods live in community.json and Nexus mods in nexus.json (both read by
    /// Nomad Mod Downloader too, so their keys stay as they were). Each file is read again only when it changed;
    /// callers always get their own copies.
    /// </summary>
    internal static class Manifest
    {
        private static readonly object Lock = new object();
        private static string SitePath => Path.Combine(Pending.Dir(Paths.GameRootPath), "community.json");
        private static string NexusPath => Path.Combine(Pending.Dir(Paths.GameRootPath), "nexus.json");

        private sealed class Cached { public string Path; public DateTime Stamp; public List<InstalledMod> Mods; public JArray Raw; }
        private static Cached _site, _nexus;

        /// <summary>Website installs.</summary>
        public static List<InstalledMod> Site() => Read(true).Select(m => m.Copy()).ToList();

        /// <summary>Nexus installs.</summary>
        public static List<InstalledMod> Nexus() => Read(false).Select(m => m.Copy()).ToList();

        public static List<InstalledMod> All() => Site().Concat(Nexus()).ToList();

        /// <summary>nexus.json's records as they are on disk (for matching folders to Nexus mods with the Downloader's records).</summary>
        public static JArray NexusJson()
        {
            lock (Lock) { Read(false); return (JArray)(_nexus?.Raw?.DeepClone() ?? new JArray()); }
        }

        private static List<InstalledMod> Read(bool site)
        {
            lock (Lock)
            {
                var path = site ? SitePath : NexusPath;
                var c = site ? _site : _nexus;
                try
                {
                    if (!File.Exists(path)) { c = new Cached { Path = path, Stamp = DateTime.MinValue, Mods = new List<InstalledMod>(), Raw = new JArray() }; }
                    else
                    {
                        var stamp = File.GetLastWriteTimeUtc(path);
                        if (c == null || c.Path != path || c.Stamp != stamp)
                        {
                            var raw = JObject.Parse(File.ReadAllText(path))["Mods"] as JArray ?? new JArray();
                            c = new Cached { Path = path, Stamp = stamp, Raw = raw, Mods = raw.OfType<JObject>().Select(t => Parse(t, site)).Where(m => m != null).ToList() };
                        }
                    }
                }
                catch { c = new Cached { Path = path, Stamp = DateTime.MinValue, Mods = new List<InstalledMod>(), Raw = new JArray() }; }
                if (site) _site = c; else _nexus = c;
                return c.Mods;
            }
        }

        private static InstalledMod Parse(JObject t, bool site)
        {
            List<string> Strings(string key) => (t[key] as JArray ?? new JArray()).Select(f => (string)f).Where(f => !string.IsNullOrEmpty(f)).Select(LoaderPaths.Here).ToList();
            if (site)
            {
                var id = (int?)t["Id"] ?? 0;
                if (id <= 0) return null;
                return new InstalledMod
                {
                    Id = "site:" + id, SiteId = id, SiteVersionId = (int?)t["VersionId"] ?? 0, Name = (string)t["Name"] ?? "", Author = (string)t["Author"] ?? "",
                    Version = (string)t["Version"] ?? "", Files = Strings("Files"), Backups = Strings("Backups"), Sub = (bool?)t["Sub"] ?? false,
                };
            }
            var modId = (int?)t["ModId"] ?? 0;
            if (modId <= 0) return null;
            var fileId = (int?)t["FileId"] ?? 0;
            DateTime.TryParse((string)t["InstalledAt"] ?? "", null, System.Globalization.DateTimeStyles.RoundtripKind, out var at);
            return new InstalledMod
            {
                Id = (string)t["Id"] ?? (modId + ":" + fileId), ModId = modId, FileId = fileId, Name = (string)t["Name"] ?? "", Author = (string)t["Author"] ?? "",
                FileName = (string)t["FileName"] ?? "", Version = (string)t["Version"] ?? "", InstalledAt = at, Files = Strings("Files"), Backups = Strings("Backups"),
            };
        }

        private static JObject ToJson(InstalledMod m) => m.FromSite
            ? new JObject
            {
                ["Id"] = m.SiteId, ["VersionId"] = m.SiteVersionId, ["Name"] = m.Name, ["Author"] = m.Author, ["Version"] = m.Version,
                ["Files"] = new JArray(m.Files.ToArray()), ["Backups"] = new JArray(m.Backups.ToArray()), ["Sub"] = m.Sub,
            }
            : new JObject
            {
                ["Id"] = m.ModId + ":" + m.FileId, ["ModId"] = m.ModId, ["FileId"] = m.FileId, ["Name"] = m.Name, ["Author"] = m.Author, ["FileName"] = m.FileName,
                ["Version"] = m.Version, ["InstalledAt"] = (m.InstalledAt == default(DateTime) ? DateTime.UtcNow : m.InstalledAt).ToString("o"),
                ["Files"] = new JArray(m.Files.ToArray()), ["Backups"] = new JArray(m.Backups.ToArray()), ["From"] = "NomadModManager",
            };

        private static void Write(string path, IEnumerable<InstalledMod> mods)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, new JObject { ["Mods"] = new JArray(mods.Select(ToJson).ToArray()) }.ToString());
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        /// <summary>Adds or replaces a record (matched by site id, or by Nexus mod id).</summary>
        public static void Put(InstalledMod mod)
        {
            lock (Lock)
            {
                var site = mod.FromSite;
                var list = Read(site).Select(m => m.Copy()).ToList();
                list.RemoveAll(m => Same(m, mod));
                list.Add(mod.Copy());
                Write(site ? SitePath : NexusPath, list);
            }
        }

        /// <summary>Forgets a record.</summary>
        public static void Forget(InstalledMod mod)
        {
            lock (Lock)
            {
                var site = mod.FromSite;
                var list = Read(site).Select(m => m.Copy()).ToList();
                if (list.RemoveAll(m => Same(m, mod)) > 0) Write(site ? SitePath : NexusPath, list);
            }
        }

        /// <summary>Takes files away from other records (a new install took them over), and drops records left with none.</summary>
        public static void Disown(IEnumerable<string> rels, InstalledMod newOwner)
        {
            var set = new HashSet<string>(rels.Select(Pending.Norm), StringComparer.OrdinalIgnoreCase);
            lock (Lock)
            {
                foreach (var site in new[] { true, false })
                {
                    var list = Read(site).Select(m => m.Copy()).ToList();
                    var changed = false;
                    foreach (var m in list.Where(m => !Same(m, newOwner)))
                        if (m.Files.RemoveAll(set.Contains) > 0) changed = true;
                    if (!changed) continue;
                    list.RemoveAll(m => m.Files.Count == 0);   // (the Downloader's DropSuperseded)
                    Write(site ? SitePath : NexusPath, list);
                }
            }
        }

        /// <summary>Forgets records whose files are all gone (removed in the menu, or by hand). True if any were.</summary>
        public static bool Reconcile()
        {
            var root = Paths.GameRootPath;
            bool Here(string rel)
            {
                try { var f = ModInstaller.SafeJoin(root, rel); return File.Exists(f) || File.Exists(f + Pending.OffSuffix) || File.Exists(f + Pending.NewSuffix); }
                catch { return false; }
            }
            var any = false;
            lock (Lock)
            {
                foreach (var site in new[] { true, false })
                {
                    var list = Read(site).Select(m => m.Copy()).ToList();
                    var gone = list.RemoveAll(m => m.Files.Count > 0 && !m.Files.Any(Here));
                    if (gone == 0) continue;
                    Write(site ? SitePath : NexusPath, list);
                    any = true;
                }
            }
            return any;
        }

        private static bool Same(InstalledMod a, InstalledMod b) =>
            a.FromSite == b.FromSite && (a.FromSite ? a.SiteId == b.SiteId : a.ModId == b.ModId);

        // ---- which record owns a file or folder

        private static List<InstalledMod> _ownersOf;
        private static Dictionary<string, InstalledMod> _owners;

        /// <summary>
        /// The installed mod that owns a file or folder (it, a file inside it, or it switched off). The files go into
        /// one lookup per list (1.17.3), instead of comparing every mod against every file of every installed mod.
        /// </summary>
        public static InstalledMod OwnerOf(List<InstalledMod> installed, string rel)
        {
            if (installed == null || rel == null) return null;
            if (!ReferenceEquals(installed, _ownersOf) || _owners == null)
            {
                _owners = new Dictionary<string, InstalledMod>(StringComparer.OrdinalIgnoreCase);
                void Own(string key, InstalledMod m) { if (!_owners.ContainsKey(key)) _owners[key] = m; }
                foreach (var m in installed)
                {
                    if (m?.Files == null) continue;
                    foreach (var f in m.Files)
                    {
                        if (string.IsNullOrEmpty(f)) continue;
                        Own(f, m);
                        if (f.EndsWith(Pending.OffSuffix, StringComparison.OrdinalIgnoreCase)) Own(f.Substring(0, f.Length - Pending.OffSuffix.Length), m);
                        for (var k = f.IndexOf('/'); k > 0; k = f.IndexOf('/', k + 1)) Own(f.Substring(0, k), m);
                    }
                }
                _ownersOf = installed;
            }
            return _owners.TryGetValue(Pending.Norm(rel), out var found) ? found : null;
        }
    }

    internal enum InstallKind
    {
        PluginFolder,     // loose files with a plugin DLL: the mod's own folder in BepInEx\plugins
        BepInExLayout,    // laid out from the game folder (.../BepInEx/plugins/...)
        BepInExSubdirs,   // starts at plugins/, patchers/ or config/
        LoaderPack,       // BepInEx itself and nothing else (never installed here)
    }

    /// <summary>Where each file of a download goes (the Downloader's InstallPlan). Made by <see cref="ModInstaller.Analyze"/>.</summary>
    internal sealed class InstallPlan
    {
        public InstallKind Kind;
        public string SourceFile = "";
        public string Ext = "";
        public bool IsArchive;
        /// <summary>archive entry name (or "" for a bare .dll) -> where it goes, relative to the game folder (the running loader's folders)</summary>
        public readonly Dictionary<string, string> Map = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly List<string> Skipped = new List<string>();
        /// <summary>The download bundles BepInEx; its BepInEx files are left out (they're in <see cref="Skipped"/>).</summary>
        public bool SkippedBepInEx;
        /// <summary>Programs (.exe) in the download that were left out: the menu never installs programs.</summary>
        public readonly List<string> SkippedPrograms = new List<string>();
        public string TargetDescription = "";
        /// <summary>.7z / .rar: every file, read into memory once by Analyze (the game's .NET can only read them front to back).</summary>
        internal Dictionary<string, byte[]> Unpacked;
    }

    internal static class ModInstaller
    {
        private static readonly HashSet<string> Junk = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".DS_Store", "Thumbs.db", "desktop.ini" };
        private static readonly HashSet<string> DocExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".txt", ".md", ".url", ".png", ".jpg", ".jpeg", ".gif", ".pdf", ".html", ".htm", ".rtf", ".webp" };
        private static readonly HashSet<string> BepSubdirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "plugins", "patchers", "config", "monomod" };
        private static readonly HashSet<string> LoaderRootFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "winhttp.dll", "version.dll", "doorstop_config.ini", ".doorstop_version", "changelog.txt", "run_bepinex.sh", "libdoorstop.so", "libdoorstop.dylib" };
        // (1.16.0: Ignite Loader's own folders and files too. A mod's zip never replaces either loader.)
        private static readonly string[] LoaderFolders = { "BepInEx/core/", "BepInEx/cache/", "BepInEx/unity-libs/", "BepInEx/interop/", "dotnet/", "doorstop_libs/",
            "IgniteLoader/loader/", "IgniteLoader/runtime/", "IgniteLoader/cache/", "IgniteLoader/licenses/" };

        public static string Norm(string p) => Pending.Norm(p ?? "");

        /// <summary>Game folder + relative path, refusing anything that would land outside it.</summary>
        public static string SafeJoin(string root, string rel)
        {
            rel = Norm(rel);
            if (rel.Length == 0 || Path.IsPathRooted(rel) || rel.Split('/').Any(s => s == ".." || s.Contains(":")))
                throw new InvalidOperationException("Refusing an unsafe path in the file: " + rel);
            var full = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
            var rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Refusing an unsafe path in the file: " + rel);
            return full;
        }

        /// <summary>A mod's name as a folder name.</summary>
        public static string ModFolderName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' }))
                name = (name ?? "").Replace(c, '_');
            name = (name ?? "").Trim().TrimEnd('.');
            return string.IsNullOrEmpty(name) ? "mod" : name;
        }

        /// <summary>Part of the loader itself (BepInEx's core and caches, its own settings file), not part of a mod.</summary>
        public static bool IsLoaderFile(string rel) =>
            LoaderRootFiles.Contains(rel) || LoaderFolders.Any(f => rel.StartsWith(f, StringComparison.OrdinalIgnoreCase))
            || rel.Equals("BepInEx/config/BepInEx.cfg", StringComparison.OrdinalIgnoreCase) || rel.Equals("BepInEx/LogOutput.log", StringComparison.OrdinalIgnoreCase)
            || rel.Equals("IgniteLoader/config/AkoRit/IgniteLoader.cfg", StringComparison.OrdinalIgnoreCase) || rel.Equals("IgniteLoader/LogOutput.log", StringComparison.OrdinalIgnoreCase);

        private static bool IsRootDoc(string rel) => rel.IndexOf('/') < 0 && DocExt.Contains(Path.GetExtension(rel));

        public static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }

        // ------------------------------------------------------------------ Analyze

        /// <summary>
        /// Looks inside a downloaded file and decides where everything goes. Writes nothing. dllName names a bare .dll
        /// (the file's name on the website or on Nexus). The same rules as Nomad Mod Downloader: programs (.exe) and a
        /// bundled BepInEx are left out, and a zip laid out for either loader goes into the running one's folders.
        /// </summary>
        public static InstallPlan Analyze(string file, string modName, string dllName = null)
        {
            var ext = Path.GetExtension(file).ToLowerInvariant();
            var plan = new InstallPlan { SourceFile = file, Ext = ext };
            var folder = LoaderPaths.Plugins + "/" + ModFolderName(modName);

            if (ext == ".exe") throw new InvalidOperationException($"{modName}: that file is a program (.exe). The Mods menu only installs mods, never programs.");
            if (ext == ".dll")
            {
                var name = string.IsNullOrEmpty(dllName) || !dllName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? Path.GetFileName(file) : dllName;
                plan.Kind = InstallKind.PluginFolder;
                plan.Map[""] = folder + "/" + ModFolderName(Path.GetFileName(name));
                plan.TargetDescription = folder.Replace('/', '\\');
                return plan;
            }
            if (ext != ".zip" && !Unpack.Handles(ext)) throw new InvalidOperationException("That file can't be installed here (only .zip, .7z, .rar and .dll).");

            plan.IsArchive = true;
            List<string> keys;
            if (Unpack.Handles(ext)) { plan.Unpacked = Unpack.ReadAll(file); keys = plan.Unpacked.Keys.ToList(); }
            else using (var zip = new MiniZip(file)) keys = zip.Entries.Select(e => e.Name).ToList();

            var entries = keys.Select(k => (Key: k, Path: Norm(k)))
                .Where(e => e.Path.Length > 0 && !e.Key.EndsWith("/") && !e.Path.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase) && !Junk.Contains(Path.GetFileName(e.Path)))
                .ToList();
            // Programs (.exe) inside a mod are never installed.
            foreach (var exe in entries.Where(e => e.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).ToList())
            {
                plan.SkippedPrograms.Add(exe.Path);
                plan.Skipped.Add(exe.Path);
                entries.Remove(exe);
            }
            if (entries.Count == 0)
                throw new InvalidOperationException(plan.SkippedPrograms.Count > 0 ? "This download only has programs (.exe) in it. The Mods menu only installs mods, never programs." : "The archive is empty.");

            // Strip wrapper folders like "MyMod-1.2/" that every entry shares.
            var paths = entries.Select(e => e.Path).ToList();
            while (true)
            {
                var segs = paths.Select(p => p.Split('/')).ToList();
                if (segs.Any(s => s.Length < 2)) break;
                var first = segs[0][0];
                if (!segs.All(s => s[0].Equals(first, StringComparison.OrdinalIgnoreCase))) break;
                if (LoaderPaths.IsLoaderDirName(first) || BepSubdirs.Contains(first) || first.EndsWith("_Data", StringComparison.OrdinalIgnoreCase)) break;
                paths = paths.Select(p => p.Substring(p.IndexOf('/') + 1)).ToList();
            }
            var items = entries.Select((e, i) => (e.Key, Rel: paths[i])).ToList();

            // 1) BepInEx's own files. A mod that bundles BepInEx: they're left out (a bundled copy could replace yours with
            //    another version) and the rest is installed as the mod. Only BepInEx and nothing else: a BepInEx pack.
            if (items.Any(i => IsLoaderFile(LoaderPaths.ToBepInExLayout(i.Rel))))
            {
                var mod = items.Where(i => !IsLoaderFile(LoaderPaths.ToBepInExLayout(i.Rel)) && !IsRootDoc(i.Rel)).ToList();
                if (!mod.Any(i => i.Rel.Contains("/") || i.Rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
                {
                    plan.Kind = InstallKind.LoaderPack;
                    throw new InvalidOperationException("This download is BepInEx itself. BepInEx isn't installed or updated from the Mods menu.");
                }
                foreach (var i in items.Where(i => IsLoaderFile(LoaderPaths.ToBepInExLayout(i.Rel)))) plan.Skipped.Add(i.Rel);
                plan.SkippedBepInEx = true;
                items = items.Where(i => !IsLoaderFile(LoaderPaths.ToBepInExLayout(i.Rel))).ToList();
            }

            // 2) Laid out from the game folder: .../BepInEx/plugins/... (or IgniteLoader/plugins/...)
            var withBep = items.Select(i => (i.Key, i.Rel, Idx: Array.FindIndex(i.Rel.Split('/'), s => LoaderPaths.IsLoaderDirName(s)))).Where(x => x.Idx >= 0).ToList();
            if (withBep.Count > 0)
            {
                var depth = withBep.Select(x => x.Idx).Min();
                var prefixSegs = withBep.First(x => x.Idx == depth).Rel.Split('/').Take(depth).ToArray();
                var prefix = prefixSegs.Length == 0 ? "" : string.Join("/", prefixSegs) + "/";
                plan.Kind = InstallKind.BepInExLayout;
                foreach (var i in items)
                {
                    if (!i.Rel.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { plan.Skipped.Add(i.Rel); continue; }
                    var rel = LoaderPaths.ToBepInExLayout(i.Rel.Substring(prefix.Length));
                    if (IsRootDoc(rel) || IsLoaderFile(rel)) { plan.Skipped.Add(i.Rel); continue; }
                    plan.Map[i.Key] = LoaderPaths.Map(rel);
                }
                plan.TargetDescription = "the game folder, using the mod's own " + LoaderPaths.Name + " layout";
                return Checked(plan);
            }

            // 3) Starts at plugins/ patchers/ config/
            if (items.Any(i => i.Rel.Contains("/") && BepSubdirs.Contains(i.Rel.Split('/')[0])))
            {
                plan.Kind = InstallKind.BepInExSubdirs;
                foreach (var i in items)
                {
                    var first = i.Rel.Split('/')[0];
                    if (i.Rel.Contains("/") && BepSubdirs.Contains(first)) plan.Map[i.Key] = LoaderPaths.Dir + "/" + i.Rel;
                    else if (IsRootDoc(i.Rel)) plan.Skipped.Add(i.Rel);
                    else plan.Map[i.Key] = folder + "/" + i.Rel;
                }
                plan.TargetDescription = LoaderPaths.PluginsShown + " (and the folders the mod includes)";
                return Checked(plan);
            }

            // 4) Loose files: the mod's own folder in BepInEx\plugins
            if (!items.Any(i => i.Rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("The file has no plugin (.dll) in it, so it can't be installed automatically. Check the mod's page for how to install it.");
            plan.Kind = InstallKind.PluginFolder;
            foreach (var i in items) plan.Map[i.Key] = folder + "/" + i.Rel;
            plan.TargetDescription = folder.Replace('/', '\\');
            return Checked(plan);
        }

        /// <summary>Every path is checked before anything is written.</summary>
        private static InstallPlan Checked(InstallPlan plan)
        {
            if (plan.Map.Count == 0) throw new InvalidOperationException("There's nothing in this file that can be installed.");
            var root = Paths.GameRootPath;
            foreach (var rel in plan.Map.Values) SafeJoin(root, rel);
            return plan;
        }

        // ------------------------------------------------------------------ Install

        private static string BackupRoot(string id) => Path.Combine(Path.Combine(Pending.Dir(Paths.GameRootPath), "backups"), ModFolderName(id.Replace(':', '_')));

        /// <summary>
        /// Copies the planned files into the game folder and records the install. Files it replaces that belong to
        /// something else (another mod, or one you added by hand) are backed up first, and put back on uninstall.
        /// Files the previous version had that this one doesn't are removed. If anything fails, what was written is
        /// taken away again and the replaced files are put back. staged: some files wait for a restart (they replace
        /// files in use).
        /// </summary>
        public static InstalledMod Install(InstallPlan plan, InstalledMod meta, out bool staged)
        {
            if (plan.Map.Count == 0) throw new InvalidOperationException("Nothing in this download can be installed.");
            var root = Paths.GameRootPath;
            var mine = meta.FromSite ? Manifest.Site() : Manifest.Nexus();
            var previous = mine.FirstOrDefault(m => meta.FromSite ? m.SiteId == meta.SiteId : m.ModId == meta.ModId);
            var everyone = Manifest.All();
            var backupRoot = BackupRoot(meta.Id);
            var written = new List<string>();      // relative paths written (their real file, or the *.nmm-new beside it)
            var createdNew = new List<string>();   // full paths of files that didn't exist before
            var backedUp = new List<string>();
            var dests = plan.Map.ToDictionary(kv => kv.Key, kv => (Rel: Norm(kv.Value), Full: SafeJoin(root, kv.Value)));
            var anyStaged = false;

            try
            {
                // Back up what's there first (unless it's this mod's own older copy).
                foreach (var d in dests.Values)
                {
                    var existing = File.Exists(d.Full) ? d.Full : File.Exists(d.Full + Pending.OffSuffix) ? d.Full + Pending.OffSuffix : null;
                    if (existing == null) continue;
                    if (previous != null && previous.Files.Any(f => f.Equals(d.Rel, StringComparison.OrdinalIgnoreCase))) continue;
                    var bak = SafeJoin(backupRoot, d.Rel);
                    if (!File.Exists(bak))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(bak));
                        File.Copy(existing, bak, true);
                    }
                    backedUp.Add(d.Rel);
                }

                void Put(string rel, string full, Action<Stream> write)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(full));
                    var exists = File.Exists(full) || File.Exists(full + Pending.OffSuffix);
                    if (!exists) createdNew.Add(full);
                    var inLoader = LoaderPaths.InLoader(rel);
                    // A DLL that's already there is loaded by the game: the new one waits next to it and is swapped in at launch.
                    var target = exists && inLoader && rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? full + Pending.NewSuffix : full;
                    try { using (var fs = File.Create(target)) write(fs); }
                    catch (IOException) when (target == full && inLoader && exists)
                    {
                        target = full + Pending.NewSuffix;
                        using (var fs = File.Create(target)) write(fs);
                    }
                    if (target != full) anyStaged = true;
                    written.Add(rel);
                }

                if (!plan.IsArchive)
                {
                    var single = dests[""];
                    Put(single.Rel, single.Full, s => { using (var src = File.OpenRead(plan.SourceFile)) src.CopyTo(s); });
                }
                else if (plan.Unpacked != null)
                {
                    foreach (var kv in plan.Unpacked)
                        if (dests.TryGetValue(kv.Key, out var d)) { var bytes = kv.Value; Put(d.Rel, d.Full, s => s.Write(bytes, 0, bytes.Length)); }
                }
                else
                {
                    using (var zip = new MiniZip(plan.SourceFile))
                        foreach (var e in zip.Entries)
                            if (dests.TryGetValue(e.Name, out var d)) Put(d.Rel, d.Full, s => zip.Extract(e, s));
                }
                var missing = dests.Values.Select(v => v.Rel).Count(r => !written.Contains(r, StringComparer.OrdinalIgnoreCase));
                if (missing > 0) throw new InvalidOperationException($"{missing} file(s) could not be unpacked from the download.");

                // Files the old version had that the new one doesn't: removed (now, or at launch if they're in use).
                var now = new HashSet<string>(written, StringComparer.OrdinalIgnoreCase);
                if (previous != null)
                    foreach (var old in previous.Files.Where(f => !now.Contains(f)))
                    {
                        try
                        {
                            var full = SafeJoin(root, old);
                            if (File.Exists(full)) { try { File.Delete(full); } catch { Pending.Add(root, "remove", old); } }
                        }
                        catch { }
                    }

                meta.Files = now.ToList();
                // Reinstalling keeps the backups of the first install, so uninstalling still puts the originals back.
                meta.Backups = backedUp.Concat(previous?.Backups ?? new List<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                meta.InstalledAt = DateTime.UtcNow;
                if (previous != null && meta.FromSite) meta.Sub = meta.Sub || previous.Sub;
                Manifest.Put(meta);
                Manifest.Disown(meta.Files, meta);   // files another record had now belong to this one
                OldCopies.AfterInstall(meta.Files, meta.Name);   // the old version mustn't start too, wherever it sits (1.17.6)
                staged = anyStaged;
                return meta;
            }
            catch
            {
                // Roll back: take away what was written, put back what was replaced.
                foreach (var rel in written)
                {
                    try
                    {
                        var full = SafeJoin(root, rel);
                        TryDelete(full + Pending.NewSuffix);
                        if (createdNew.Contains(full)) TryDelete(full);
                    }
                    catch { }
                }
                foreach (var rel in backedUp)
                {
                    try { var bak = SafeJoin(backupRoot, rel); if (File.Exists(bak)) File.Copy(bak, SafeJoin(root, rel), true); } catch { }
                }
                CleanEmptyDirs(written);
                throw;
            }
        }

        /// <summary>Installs a file downloaded from the website. Returns true if some files wait for a restart.</summary>
        public static bool InstallSiteFile(string path, SiteDetails d, SiteVersion v, bool sub = false)
        {
            var plan = Analyze(path, d.Mod.Name, Path.GetFileName(v.File));
            Install(plan, new InstalledMod
            {
                Id = "site:" + d.Mod.Id, SiteId = d.Mod.Id, SiteVersionId = v.Id, Name = d.Mod.Name, Author = d.Mod.Author, Version = v.Version, Sub = sub,
            }, out var staged);
            return staged;
        }

        /// <summary>Installs a file the player downloaded from Nexus (a .zip, .7z, .rar or .dll). Returns true if some files wait for a restart.</summary>
        public static bool InstallNexusFile(string path, int modId, int fileId, string modName, string author, string version, string fileName)
        {
            var plan = Analyze(path, modName, fileName);
            Install(plan, new InstalledMod
            {
                Id = modId + ":" + fileId, ModId = modId, FileId = fileId, Name = modName, Author = author, Version = version, FileName = fileName ?? "",
            }, out var staged);
            return staged;
        }

        // ------------------------------------------------------------------ Uninstall

        /// <summary>
        /// Deletes an installed mod's files (or removes them at the next launch if they're in use), puts back the files
        /// it replaced, and forgets it.
        /// </summary>
        public static void Uninstall(InstalledMod mod)
        {
            var root = Paths.GameRootPath;
            foreach (var rel in mod.Files)
            {
                try
                {
                    var full = SafeJoin(root, rel);
                    foreach (var f in new[] { full, full + Pending.OffSuffix, full + Pending.NewSuffix })
                        if (File.Exists(f)) { try { File.Delete(f); } catch { Pending.Add(root, "remove", Pending.Norm(rel)); } }
                }
                catch { }
            }
            Forget(mod);
            CleanEmptyDirs(mod.Files);
        }

        /// <summary>
        /// After a mod's files are gone (Uninstall, or the menu's Remove): puts back the files it replaced and forgets
        /// its record.
        /// </summary>
        public static void Forget(InstalledMod mod)
        {
            var root = Paths.GameRootPath;
            var backupRoot = BackupRoot(mod.Id);
            foreach (var rel in mod.Backups)
            {
                try
                {
                    var bak = SafeJoin(backupRoot, rel);
                    if (!File.Exists(bak)) continue;
                    var dest = SafeJoin(root, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    // (a file still in use comes back at the next launch)
                    File.Copy(bak, File.Exists(dest) ? dest + Pending.NewSuffix : dest, true);
                }
                catch { }
            }
            try { if (Directory.Exists(backupRoot)) Directory.Delete(backupRoot, true); } catch { }
            Manifest.Forget(mod);
        }

        /// <summary>Removes folders the files leave empty, up to (not including) the loader's own folders.</summary>
        public static void CleanEmptyDirs(IEnumerable<string> rels)
        {
            var root = Paths.GameRootPath;
            var keep = new HashSet<string>(new[] { root, Path.Combine(root, LoaderPaths.Dir), Path.Combine(root, LoaderPaths.Plugins.Replace('/', Path.DirectorySeparatorChar)),
                    Path.Combine(Path.Combine(root, LoaderPaths.Dir), "patchers"), Path.Combine(Path.Combine(root, LoaderPaths.Dir), "config") }
                .Select(p => Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar)), StringComparer.OrdinalIgnoreCase);
            var dirs = new List<string>();
            foreach (var r in rels ?? Enumerable.Empty<string>())
                try { dirs.Add(Path.GetDirectoryName(SafeJoin(root, r))); } catch { }
            foreach (var start in dirs.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(d => d.Length))
            {
                var d = start;
                while (!string.IsNullOrEmpty(d) && !keep.Contains(d.TrimEnd(Path.DirectorySeparatorChar)) && d.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        if (Directory.Exists(d) && !Directory.GetFileSystemEntries(d).Any()) Directory.Delete(d, false);
                        else break;
                    }
                    catch { break; }
                    d = Path.GetDirectoryName(d);
                }
            }
        }

        private static bool TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); return true; } catch { return false; } }
    }
}
