using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace NomadModManager
{
    /// <summary>
    /// Keeps mods from getting you kicked in multiplayer.
    ///
    /// Nomad Drive's networking (Mirror) disconnects a player the moment they send a message the host doesn't know.
    /// Some mods send their own messages as soon as you join (Sleep Anywhere says "hello" to the host, for example),
    /// so joining a host who doesn't have that mod drops you about a second after connecting.
    ///
    /// As a guest: a mod's own messages only go out once the host is known to have that mod (from the lobby mod
    /// check). Until then they're held back: that mod's multiplayer extras wait, but you stay in the game.
    /// As a host: an unknown message from a guest is ignored instead of kicking them.
    /// </summary>
    internal static class NetGuard
    {
        private static Harmony _harmony;
        private static bool _ready, _failed;
        private static Type _connToServer, _netServer, _netMessage;
        private static MethodInfo _sendGeneric;
        private static PropertyInfo _serverActive;
        private static readonly HashSet<Assembly> Seen = new HashSet<Assembly>();
        private static readonly HashSet<Type> Patched = new HashSet<Type>();
        private static readonly HashSet<string> Told = new HashSet<string>();
        /// <summary>Mods whose messages were held back in this game (for the join doctor).</summary>
        internal static readonly HashSet<string> Held = new HashSet<string>();
        internal static void ForgetHeld() { Held.Clear(); Told.Clear(); lock (ModCache) ModCache.Clear(); }
        private static float _nextScan;
        private static string _gameDir;

        /// <summary>Called every frame; does its work every few seconds.</summary>
        public static void Tick()
        {
            if (_failed || Time.realtimeSinceStartup < _nextScan) return;
            _nextScan = Time.realtimeSinceStartup + 3f;
            try
            {
                if (!_ready && !Setup()) return;
                Tolerant();
                PatchNewMessageTypes();
            }
            catch (Exception e)
            {
                _failed = true;
                ModManagerPlugin.Log?.LogWarning("Multiplayer kick protection is off: " + e.Message);
            }
        }

        private static bool Setup()
        {
            var mirror = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Mirror");
            if (mirror == null) return false;
            _connToServer = mirror.GetType("Mirror.NetworkConnectionToServer");
            _netServer = mirror.GetType("Mirror.NetworkServer");
            _netMessage = mirror.GetType("Mirror.NetworkMessage");
            var conn = mirror.GetType("Mirror.NetworkConnection");
            _sendGeneric = conn?.GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault(m => m.Name == "Send" && m.IsGenericMethodDefinition);
            _serverActive = _netServer?.GetProperty("active", BindingFlags.Static | BindingFlags.Public);
            if (_connToServer == null || _netServer == null || _netMessage == null || _sendGeneric == null)
                throw new Exception("this version of the game's networking isn't recognised");
            GameDir();
            _harmony = new Harmony(ModManagerPlugin.Guid + ".netguard");
            // A mod's own networked objects call the host with Commands: a host without the mod can't run them.
            var nb = mirror.GetType("Mirror.NetworkBehaviour");
            var sendCmd = nb?.GetMethod("SendCommandInternal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (sendCmd != null)
            {
                try { _harmony.Patch(sendCmd, prefix: new HarmonyMethod(typeof(NetGuard), nameof(CommandPrefix))); }
                catch (Exception e) { ModManagerPlugin.Log?.LogInfo("Couldn't guard mods' Commands: " + e.Message); }
            }
            _ready = true;
            ModManagerPlugin.Log?.LogInfo("Multiplayer kick protection is on.");
            return true;
        }

        /// <summary>Host side: a guest's unknown message is ignored, not a reason to kick them.</summary>
        private static void Tolerant()
        {
            var f = _netServer.GetField("exceptionsDisconnect", BindingFlags.Static | BindingFlags.Public);
            if (f != null && (bool)f.GetValue(null)) f.SetValue(null, false);
        }

        /// <summary>Finds network messages that mods define and guards sending them to the host.</summary>
        private static void PatchNewMessageTypes()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!Seen.Add(asm) || !IsMod(asm)) continue;
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                catch { continue; }
                foreach (var t in types)
                {
                    if (!t.IsValueType || t.IsGenericTypeDefinition || !_netMessage.IsAssignableFrom(t) || !Patched.Add(t)) continue;
                    try
                    {
                        _harmony.Patch(_sendGeneric.MakeGenericMethod(t), prefix: new HarmonyMethod(typeof(NetGuard), nameof(SendPrefix)));
                    }
                    catch (Exception e) { ModManagerPlugin.Log?.LogInfo($"Couldn't guard {t.FullName}: {e.Message}"); }
                }
            }
        }

        internal static bool Ready => _ready;

        /// <summary>
        /// True when this assembly is a mod's, not the game's own.
        /// 1.16.2: the game's own code (Assembly-CSharp, EvilCore.* and anything else in Nomad Drive_Data\Managed) is
        /// never a mod. Until now it was judged by where the file was loaded from, and Assembly-CSharp rewritten in memory
        /// (by a patcher or a loader) has no file, so it counted as a mod: its Commands were held back and as a guest
        /// you stayed connected and could move, but nothing you used worked.
        /// </summary>
        internal static bool IsMod(Assembly asm)
        {
            if (asm == null) return false;
            lock (ModCache)
                if (ModCache.TryGetValue(asm, out var known)) return known;
            var mod = Judge(asm);
            lock (ModCache) ModCache[asm] = mod;
            return mod;
        }

        /// <summary>IsMod's answer per assembly (it runs on every Command the game sends).</summary>
        private static readonly Dictionary<Assembly, bool> ModCache = new Dictionary<Assembly, bool>();

        private static bool Judge(Assembly asm)
        {
            try
            {
                if (asm.IsDynamic) return false;
                var name = asm.GetName().Name;
                if (name == "Mirror" || name.StartsWith("Mirror.", StringComparison.Ordinal) || name.StartsWith("Unity", StringComparison.Ordinal)
                    || name.StartsWith("System", StringComparison.Ordinal) || name == "mscorlib" || name.StartsWith("BepInEx", StringComparison.Ordinal) || name.StartsWith("IgniteLoader", StringComparison.Ordinal) || name == "MelonLoader" || name == "Tomlet"
                    || name.StartsWith("NomadModManager", StringComparison.Ordinal)) return false;
                if (IsGameAssembly(name)) return false;
                // A mod the Mods menu knows (it installed it, or it's in the plugins folder): a mod wherever it was loaded from.
                if (ModFor(asm) != null) return true;
                var loc = asm.Location;
                // Loaded from memory: a mod started without a restart is renamed Name_liveN. Anything else loaded from memory
                // isn't known to be a mod, so it isn't treated as one (that would block the game's own interactions).
                if (string.IsNullOrEmpty(loc)) return name.IndexOf("_live", StringComparison.Ordinal) > 0;
                // From outside the game's own data folder (BepInEx\plugins, for example): a mod.
                var gameDir = GameDir();
                return gameDir != null && !Norm(Path.GetFullPath(loc)).StartsWith(gameDir, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static string _managedDir;
        private static readonly Dictionary<string, bool> GameNames = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The game's own code: Assembly-CSharp*, EvilCore*, or a file of that name in Nomad Drive_Data\Managed.</summary>
        private static bool IsGameAssembly(string name)
        {
            if (name.StartsWith("Assembly-CSharp", StringComparison.OrdinalIgnoreCase) || name.StartsWith("EvilCore", StringComparison.OrdinalIgnoreCase)) return true;
            lock (GameNames)
            {
                if (GameNames.TryGetValue(name, out var known)) return known;
                bool game = false;
                try
                {
                    if (_managedDir == null) _managedDir = Path.Combine(Path.GetFullPath(Application.dataPath), "Managed");
                    game = File.Exists(Path.Combine(_managedDir, name + ".dll"));
                }
                catch { }
                GameNames[name] = game;
                return game;
            }
        }

        private static string GameDir()
        {
            if (_gameDir == null)
            {
                try { _gameDir = Norm(Path.GetFullPath(Application.dataPath)); } catch { return null; }
            }
            return _gameDir;
        }

        /// <summary>Same separators and a closing one, so C:/Games/x and C:\Games\x\ match (Proton and some Steam libraries differ).</summary>
        private static string Norm(string p) => p.Replace('/', '\\').TrimEnd('\\') + "\\";

        /// <summary>Runs before a mod's message is sent. False holds it back.</summary>
        private static bool SendPrefix(object __instance, MethodBase __originalMethod)
        {
            try
            {
                // Only messages from a guest to a remote host can get you kicked.
                if (__instance == null || __instance.GetType() != _connToServer) return true;
                if (_serverActive != null && (bool)_serverActive.GetValue(null, null)) return true;
                var t = __originalMethod.GetGenericArguments()[0];
                var mod = ModFor(t.Assembly);
                if (HostHasOrSelf(mod)) return true;
                var name = mod?.Name ?? t.Assembly.GetName().Name;
                Held.Add(name);
                if (Told.Add(name))
                {
                    ModManagerPlugin.Log?.LogInfo($"Held back {t.Name} from {name}: the host hasn't shown they have that mod, and sending it would get you kicked.");
                    ModManagerPlugin.I?.Menu?.Toast($"{name}'s multiplayer features are paused in this game: the host doesn't seem to have it, and its messages would get you kicked.", false);
                }
                return false;
            }
            catch { return true; }
        }

        /// <summary>Runs before a networked object sends a Command to the host. False holds it back.</summary>
        private static bool CommandPrefix(object __instance)
        {
            try
            {
                if (__instance == null || (_serverActive != null && (bool)_serverActive.GetValue(null, null))) return true;   // you're the host
                var asm = __instance.GetType().Assembly;
                if (!IsMod(asm)) return true;   // the game's own objects
                var mod = ModFor(asm);
                if (HostHasOrSelf(mod)) return true;
                var name = mod?.Name ?? asm.GetName().Name;
                Held.Add(name);
                if (Told.Add(name + "|cmd"))
                    ModManagerPlugin.Log?.LogInfo($"Held back a Command from {name}: the host doesn't have that mod, so it can't run it.");
                return false;
            }
            catch { return true; }
        }

        internal static ModEntry ModFor(Assembly asm)
        {
            var cat = ModManagerPlugin.I?.Catalog;
            if (cat == null) return null;
            var name = asm.GetName().Name;
            var live = name.IndexOf("_live", StringComparison.Ordinal);
            if (live > 0) name = name.Substring(0, live);   // a mod started without a restart is renamed Name_liveN
            return cat.Mods.FirstOrDefault(m => m.Dlls.Any(d => string.Equals(Path.GetFileNameWithoutExtension(d), name, StringComparison.OrdinalIgnoreCase)));
        }

        // ------------------------------------------------------------------
        // Mods that check for the host themselves (since 1.17.4). A mod that talks to the host through the game's own
        // paint-sync messages (RestorationNetworkSync) says hello and only sends once the host's copy answers, so it
        // can't get anyone kicked and works whether or not the host has the Mods menu. Safe join and kick protection
        // leave those mods alone instead of going by the host's list.

        private static HashSet<Assembly> _selfChecking;
        private static float _selfAt;
        private static bool _selfLogged;

        private static void FindSelfChecking()
        {
            var now = Time.realtimeSinceStartup;
            if (_selfChecking != null && now - _selfAt < 10f && now >= _selfAt) return;
            _selfAt = now;
            var found = new HashSet<Assembly>();
            try
            {
                foreach (var m in typeof(NomadDrive.Features.Restoration.RestorationNetworkSync).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name.IndexOf("ReceiveTexture", StringComparison.Ordinal) < 0 && m.Name.IndexOf("SyncTexture", StringComparison.Ordinal) < 0) continue;
                    var p = Harmony.GetPatchInfo(m);
                    if (p == null) continue;
                    foreach (var x in p.Prefixes.Concat(p.Postfixes))
                        if (x.PatchMethod?.DeclaringType != null) found.Add(x.PatchMethod.DeclaringType.Assembly);
                }
            }
            catch { }
            _selfChecking = found;
            if (!_selfLogged && found.Count > 0)
            {
                _selfLogged = true;
                var names = found.Select(a => ModFor(a)?.Name ?? a.GetName().Name).Distinct().OrderBy(n => n, StringComparer.OrdinalIgnoreCase);
                ModManagerPlugin.Log?.LogInfo("Mods that check for the host themselves (never paused when you join): " + string.Join(", ", names) + ".");
            }
        }

        internal static bool SelfChecking(ModEntry m)
        {
            if (m == null) return false;
            FindSelfChecking();
            return _selfChecking.Any(a => { try { return ModFor(a) == m; } catch { return false; } });
        }

        /// <summary>Safe join pauses a mod only if it touches multiplayer and doesn't check for the host itself.</summary>
        internal static bool Pausable(ModEntry m) => NetCheck.AffectsCached(m) && !SelfChecking(m);

        /// <summary>Kick protection lets a mod's own messages through if the host has it, or if it checks for the host itself.</summary>
        internal static bool HostHasOrSelf(ModEntry m) => HostHas(m) || SelfChecking(m);

        /// <summary>The host shared their mod list (they have the Mods menu) and it has this mod.</summary>
        internal static bool HostHas(ModEntry mod)
        {
            if (LobbyMods.Error != null) return true;   // the lobby check can't work: don't block anything
            if (mod == null) return false;
            var host = LobbyMods.Players.FirstOrDefault(p => p.IsHost && !p.IsMe);
            var list = host?.Mods ?? LobbyMods.Host?.Mods;
            if (list == null) return false;
            var key = ModCatalog.NameKey(mod.Name);
            return list.Any(h => (mod.NexusId > 0 && h.Id == mod.NexusId) || (h.Name.Length > 0 && ModCatalog.NameKey(h.Name) == key));
        }
    }
}
