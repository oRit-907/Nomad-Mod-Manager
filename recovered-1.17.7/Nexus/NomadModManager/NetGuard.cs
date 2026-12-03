using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AkoRit;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NomadModManager;

internal static class NetGuard
{
	private static Harmony _harmony;

	private static bool _ready;

	private static bool _failed;

	private static Type _connToServer;

	private static Type _netServer;

	private static Type _netMessage;

	private static MethodInfo _sendGeneric;

	private static PropertyInfo _serverActive;

	private static readonly HashSet<Assembly> Seen = new HashSet<Assembly>();

	private static readonly HashSet<Type> Patched = new HashSet<Type>();

	private static readonly HashSet<string> Told = new HashSet<string>();

	internal static readonly HashSet<string> Held = new HashSet<string>();

	private static float _nextScan;

	private static string _gameDir;

	private static readonly Dictionary<Assembly, bool> ModCache = new Dictionary<Assembly, bool>();

	private static string _managedDir;

	private static readonly Dictionary<string, bool> GameNames = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

	internal static bool Ready => _ready;

	internal static void ForgetHeld()
	{
		Held.Clear();
		Told.Clear();
		lock (ModCache)
		{
			ModCache.Clear();
		}
	}

	public static void Tick()
	{
		if (_failed || Time.realtimeSinceStartup < _nextScan)
		{
			return;
		}
		_nextScan = Time.realtimeSinceStartup + 3f;
		try
		{
			if (_ready || Setup())
			{
				Tolerant();
				PatchNewMessageTypes();
			}
		}
		catch (Exception ex)
		{
			_failed = true;
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("Multiplayer kick protection is off: " + ex.Message));
			}
		}
	}

	private static bool Setup()
	{
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Expected O, but got Unknown
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Expected O, but got Unknown
		Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "Mirror");
		if (assembly == null)
		{
			return false;
		}
		_connToServer = assembly.GetType("Mirror.NetworkConnectionToServer");
		_netServer = assembly.GetType("Mirror.NetworkServer");
		_netMessage = assembly.GetType("Mirror.NetworkMessage");
		_sendGeneric = assembly.GetType("Mirror.NetworkConnection")?.GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault((MethodInfo m) => m.Name == "Send" && m.IsGenericMethodDefinition);
		_serverActive = _netServer?.GetProperty("active", BindingFlags.Static | BindingFlags.Public);
		if (_connToServer == null || _netServer == null || _netMessage == null || _sendGeneric == null)
		{
			throw new Exception("this version of the game's networking isn't recognised");
		}
		GameDir();
		_harmony = new Harmony("akorit.nomadmodmanager.netguard");
		MethodInfo methodInfo = assembly.GetType("Mirror.NetworkBehaviour")?.GetMethod("SendCommandInternal", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (methodInfo != null)
		{
			try
			{
				_harmony.Patch((MethodBase)methodInfo, new HarmonyMethod(typeof(NetGuard), "CommandPrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			}
			catch (Exception ex)
			{
				ManualLogSource log = ModManagerPlugin.Log;
				if (log != null)
				{
					log.LogInfo((object)("Couldn't guard mods' Commands: " + ex.Message));
				}
			}
		}
		_ready = true;
		ManualLogSource log2 = ModManagerPlugin.Log;
		if (log2 != null)
		{
			log2.LogInfo((object)"Multiplayer kick protection is on.");
		}
		return true;
	}

	private static void Tolerant()
	{
		FieldInfo field = _netServer.GetField("exceptionsDisconnect", BindingFlags.Static | BindingFlags.Public);
		if (field != null && (bool)field.GetValue(null))
		{
			field.SetValue(null, false);
		}
	}

	private static void PatchNewMessageTypes()
	{
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Expected O, but got Unknown
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			if (!Seen.Add(assembly) || !IsMod(assembly))
			{
				continue;
			}
			Type[] array;
			try
			{
				array = assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException ex)
			{
				array = ex.Types.Where((Type t) => t != null).ToArray();
			}
			catch
			{
				continue;
			}
			Type[] array2 = array;
			foreach (Type type in array2)
			{
				if (!type.IsValueType || type.IsGenericTypeDefinition || !_netMessage.IsAssignableFrom(type) || !Patched.Add(type))
				{
					continue;
				}
				try
				{
					_harmony.Patch((MethodBase)_sendGeneric.MakeGenericMethod(type), new HarmonyMethod(typeof(NetGuard), "SendPrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				}
				catch (Exception ex2)
				{
					ManualLogSource log = ModManagerPlugin.Log;
					if (log != null)
					{
						log.LogInfo((object)("Couldn't guard " + type.FullName + ": " + ex2.Message));
					}
				}
			}
		}
	}

	internal static bool IsMod(Assembly asm)
	{
		if (asm == null)
		{
			return false;
		}
		lock (ModCache)
		{
			if (ModCache.TryGetValue(asm, out var value))
			{
				return value;
			}
		}
		bool flag = Judge(asm);
		lock (ModCache)
		{
			ModCache[asm] = flag;
			return flag;
		}
	}

	private static bool Judge(Assembly asm)
	{
		try
		{
			if (asm.IsDynamic)
			{
				return false;
			}
			string name = asm.GetName().Name;
			if (name == "Mirror" || name.StartsWith("Mirror.", StringComparison.Ordinal) || name.StartsWith("Unity", StringComparison.Ordinal) || name.StartsWith("System", StringComparison.Ordinal) || name == "mscorlib" || name.StartsWith("BepInEx", StringComparison.Ordinal) || name.StartsWith("IgniteLoader", StringComparison.Ordinal) || name == "MelonLoader" || name == "Tomlet" || name.StartsWith("NomadModManager", StringComparison.Ordinal))
			{
				return false;
			}
			if (IsGameAssembly(name))
			{
				return false;
			}
			if (ModFor(asm) != null)
			{
				return true;
			}
			string location = asm.Location;
			if (string.IsNullOrEmpty(location))
			{
				return name.IndexOf("_live", StringComparison.Ordinal) > 0;
			}
			string text = GameDir();
			return text != null && !Norm(Path.GetFullPath(location)).StartsWith(text, StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	private static bool IsGameAssembly(string name)
	{
		if (name.StartsWith("Assembly-CSharp", StringComparison.OrdinalIgnoreCase) || name.StartsWith("EvilCore", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		lock (GameNames)
		{
			if (GameNames.TryGetValue(name, out var value))
			{
				return value;
			}
			bool flag = false;
			try
			{
				if (_managedDir == null)
				{
					_managedDir = Path.Combine(Path.GetFullPath(Application.dataPath), "Managed");
				}
				flag = File.Exists(Path.Combine(_managedDir, name + ".dll"));
			}
			catch
			{
			}
			GameNames[name] = flag;
			return flag;
		}
	}

	private static string GameDir()
	{
		if (_gameDir == null)
		{
			try
			{
				_gameDir = Norm(Path.GetFullPath(Application.dataPath));
			}
			catch
			{
				return null;
			}
		}
		return _gameDir;
	}

	private static string Norm(string p)
	{
		return p.Replace('/', '\\').TrimEnd(new char[1] { '\\' }) + "\\";
	}

	private static bool SendPrefix(object __instance, MethodBase __originalMethod)
	{
		try
		{
			if (__instance == null || __instance.GetType() != _connToServer)
			{
				return true;
			}
			if (_serverActive != null && (bool)_serverActive.GetValue(null, null))
			{
				return true;
			}
			Type type = __originalMethod.GetGenericArguments()[0];
			ModEntry modEntry = ModFor(type.Assembly);
			if (MmQuiet.HostHasOrSelf(modEntry))
			{
				return true;
			}
			string text = modEntry?.Name ?? type.Assembly.GetName().Name;
			Held.Add(text);
			if (Told.Add(text))
			{
				ManualLogSource log = ModManagerPlugin.Log;
				if (log != null)
				{
					log.LogInfo((object)("Held back " + type.Name + " from " + text + ": the host hasn't shown they have that mod, and sending it would get you kicked."));
				}
				ModManagerPlugin.I?.Menu?.Toast(text + "'s multiplayer features are paused in this game: the host doesn't seem to have it, and its messages would get you kicked.", good: false);
			}
			return false;
		}
		catch
		{
			return true;
		}
	}

	private static bool CommandPrefix(object __instance)
	{
		try
		{
			if (__instance == null || (_serverActive != null && (bool)_serverActive.GetValue(null, null)))
			{
				return true;
			}
			Assembly assembly = __instance.GetType().Assembly;
			if (!IsMod(assembly))
			{
				return true;
			}
			ModEntry modEntry = ModFor(assembly);
			if (MmQuiet.HostHasOrSelf(modEntry))
			{
				return true;
			}
			string text = modEntry?.Name ?? assembly.GetName().Name;
			Held.Add(text);
			if (Told.Add(text + "|cmd"))
			{
				ManualLogSource log = ModManagerPlugin.Log;
				if (log != null)
				{
					log.LogInfo((object)("Held back a Command from " + text + ": the host doesn't have that mod, so it can't run it."));
				}
			}
			return false;
		}
		catch
		{
			return true;
		}
	}

	internal static ModEntry ModFor(Assembly asm)
	{
		ModCatalog modCatalog = ModManagerPlugin.I?.Catalog;
		if (modCatalog == null)
		{
			return null;
		}
		string name = asm.GetName().Name;
		int num = name.IndexOf("_live", StringComparison.Ordinal);
		if (num > 0)
		{
			name = name.Substring(0, num);
		}
		return modCatalog.Mods.FirstOrDefault((ModEntry m) => m.Dlls.Any((string d) => string.Equals(Path.GetFileNameWithoutExtension(d), name, StringComparison.OrdinalIgnoreCase)));
	}

	internal static bool HostHas(ModEntry mod)
	{
		if (LobbyMods.Error != null)
		{
			return true;
		}
		if (mod == null)
		{
			return false;
		}
		List<SharedMod> list = LobbyMods.Players.FirstOrDefault((LobbyMods.Player p) => p.IsHost && !p.IsMe)?.Mods ?? LobbyMods.Host?.Mods;
		if (list == null)
		{
			return false;
		}
		string key = ModCatalog.NameKey(mod.Name);
		return list.Any((SharedMod h) => (mod.NexusId > 0 && h.Id == mod.NexusId) || (h.Name.Length > 0 && ModCatalog.NameKey(h.Name) == key));
	}
}
