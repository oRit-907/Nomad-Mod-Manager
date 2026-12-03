using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using AkoRit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class SafeJoin
{
	private sealed class Paused
	{
		public MethodBase Original;

		public MethodInfo Patch;

		public string Owner;

		public string Mod;

		public int Kind;

		public int Priority;

		public string[] Before;

		public string[] After;
	}

	private static readonly List<Paused> Held = new List<Paused>();

	public static readonly List<string> PausedMods = new List<string>();

	private static ConfigEntry<bool> _on;

	private static PropertyInfo _clientActive;

	private static PropertyInfo _serverActive;

	private static Func<bool> _isClient;

	private static Func<bool> _isServer;

	private static bool _setup;

	private static bool _failed;

	private static float _nextTolerant;

	private static readonly string[] SyncNames = new string[4] { "OnSerialize", "OnDeserialize", "SerializeSyncVars", "DeserializeSyncVars" };

	public static bool HostUnknown { get; private set; }

	public static bool Engaged { get; private set; }

	public static bool On
	{
		get
		{
			Bind();
			return _on.Value;
		}
		set
		{
			Bind();
			_on.Value = value;
		}
	}

	internal static Func<bool> Getter(PropertyInfo p)
	{
		try
		{
			return (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), p.GetGetMethod());
		}
		catch
		{
			return () => (bool)p.GetValue(null, null);
		}
	}

	private static bool IsSync(MethodBase m)
	{
		if (!SyncNames.Contains(m.Name) && !m.Name.StartsWith("UserCode_", StringComparison.Ordinal))
		{
			return m.Name.StartsWith("InvokeUserCode_", StringComparison.Ordinal);
		}
		return true;
	}

	private static void Bind()
	{
		if (_on == null)
		{
			_on = ((BaseUnityPlugin)ModManagerPlugin.I).Config.Bind<bool>("Multiplayer", "SafeJoin", true, "When you join someone else's game: pause the multiplayer parts of mods the host doesn't have, so you don't get dropped (they come back when you leave).");
		}
	}

	public static void Tick()
	{
		if (_failed)
		{
			return;
		}
		try
		{
			if (_setup || Setup())
			{
				bool flag = _isClient() && !_isServer();
				if (flag && !Engaged && On)
				{
					Engage();
				}
				else if (!flag && Engaged)
				{
					Release();
				}
				if (Time.realtimeSinceStartup >= _nextTolerant)
				{
					_nextTolerant = Time.realtimeSinceStartup + 5f;
					Tolerant();
				}
			}
		}
		catch (Exception ex)
		{
			_failed = true;
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("Safe join is off: " + ex.Message));
			}
			try
			{
				Release();
			}
			catch
			{
			}
		}
	}

	private static bool Setup()
	{
		Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "Mirror");
		if (assembly == null)
		{
			return false;
		}
		Type type = assembly.GetType("Mirror.NetworkClient");
		Type? type2 = assembly.GetType("Mirror.NetworkServer");
		_clientActive = type?.GetProperty("active", BindingFlags.Static | BindingFlags.Public);
		_serverActive = type2?.GetProperty("active", BindingFlags.Static | BindingFlags.Public);
		if (_clientActive == null || _serverActive == null)
		{
			throw new Exception("this version of the game's networking isn't recognised");
		}
		_isClient = Getter(_clientActive);
		_isServer = Getter(_serverActive);
		_setup = true;
		return true;
	}

	private static void Tolerant()
	{
		Type? declaringType = _clientActive.DeclaringType;
		FieldInfo field = declaringType.GetField("exceptionsDisconnect", BindingFlags.Static | BindingFlags.Public);
		if (field != null && field.FieldType == typeof(bool) && (bool)field.GetValue(null))
		{
			field.SetValue(null, false);
		}
		PropertyInfo property = declaringType.GetProperty("exceptionsDisconnect", BindingFlags.Static | BindingFlags.Public);
		if (property != null && property.CanWrite && property.PropertyType == typeof(bool) && (bool)property.GetValue(null, null))
		{
			property.SetValue(null, false, null);
		}
	}

	private static void Engage()
	{
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		Engaged = true;
		Held.Clear();
		PausedMods.Clear();
		if (LobbyMods.Error != null)
		{
			return;
		}
		List<SharedMod> hostMods = LobbyMods.HostModsNow();
		HostUnknown = hostMods == null;
		ModCatalog modCatalog = ModManagerPlugin.I?.Catalog;
		if (modCatalog == null)
		{
			return;
		}
		foreach (MethodBase item in Harmony.GetAllPatchedMethods().ToList())
		{
			try
			{
				if (item.DeclaringType == null || !IsSync(item) || NetGuard.IsMod(item.DeclaringType.Assembly))
				{
					continue;
				}
				Patches patchInfo = Harmony.GetPatchInfo(item);
				if (patchInfo == null)
				{
					continue;
				}
				ReadOnlyCollection<Patch>[] array = new ReadOnlyCollection<Patch>[4] { patchInfo.Prefixes, patchInfo.Postfixes, patchInfo.Transpilers, patchInfo.Finalizers };
				for (int i = 0; i < array.Length; i++)
				{
					foreach (Patch item2 in array[i].ToList())
					{
						MethodInfo patchMethod = item2.PatchMethod;
						ModEntry modEntry = ((patchMethod?.DeclaringType != null) ? NetGuard.ModFor(patchMethod.DeclaringType.Assembly) : null);
						if (modEntry != null && !modEntry.IsSelf && !modEntry.IsLoader && !HostHas(modEntry) && MmQuiet.Pausable(modEntry))
						{
							new Harmony(item2.owner).Unpatch(item, patchMethod);
							Held.Add(new Paused
							{
								Original = item,
								Patch = patchMethod,
								Owner = item2.owner,
								Mod = modEntry.Name,
								Kind = i,
								Priority = item2.priority,
								Before = item2.before,
								After = item2.after
							});
							if (!PausedMods.Contains(modEntry.Name))
							{
								PausedMods.Add(modEntry.Name);
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				ManualLogSource log = ModManagerPlugin.Log;
				if (log != null)
				{
					log.LogInfo((object)("Safe join couldn't pause a patch on " + item?.Name + ": " + ex.Message));
				}
			}
		}
		foreach (ModEntry item3 in modCatalog.Mods.Where((ModEntry m) => !m.IsSelf && !m.IsLoader && Profiles.IsOn(m) && MmQuiet.Pausable(m) && !HostHas(m)))
		{
			if (!PausedMods.Contains(item3.Name))
			{
				PausedMods.Add(item3.Name);
			}
		}
		PausedMods.Sort(StringComparer.OrdinalIgnoreCase);
		if (PausedMods.Count > 0)
		{
			string text = (HostUnknown ? "This host doesn't have mods (or the Mods menu)" : "The host doesn't have some of your mods");
			ManualLogSource log2 = ModManagerPlugin.Log;
			if (log2 != null)
			{
				log2.LogInfo((object)string.Format("Safe join: paused {0} sync patch(es); multiplayer parts paused for {1}.", Held.Count, string.Join(", ", PausedMods.ToArray())));
			}
			Activity.Add("Safe join: paused the multiplayer parts of " + string.Join(", ", PausedMods.ToArray()));
			ModManagerPlugin.I?.Menu?.Toast(text + ": paused the multiplayer parts of " + string.Join(", ", PausedMods.ToArray()) + " so you don't get dropped. They come back when you leave.", good: true);
		}
		bool HostHas(ModEntry m)
		{
			if (hostMods != null)
			{
				return hostMods.Any((SharedMod h) => (m.NexusId > 0 && h.Id == m.NexusId) || (h.SiteId > 0 && (m.SiteId == h.SiteId || m.AltSiteId == h.SiteId)) || (h.Name.Length > 0 && ModCatalog.NameKey(h.Name) == ModCatalog.NameKey(m.Name)));
			}
			return false;
		}
	}

	private static void Release()
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected O, but got Unknown
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Expected O, but got Unknown
		Engaged = false;
		HostUnknown = false;
		foreach (Paused item in Held)
		{
			try
			{
				HarmonyMethod val = new HarmonyMethod(item.Patch)
				{
					priority = item.Priority,
					before = item.Before,
					after = item.After
				};
				Harmony val2 = new Harmony(item.Owner);
				switch (item.Kind)
				{
				case 0:
					val2.Patch(item.Original, val, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
					break;
				case 1:
					val2.Patch(item.Original, (HarmonyMethod)null, val, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
					break;
				case 2:
					val2.Patch(item.Original, (HarmonyMethod)null, (HarmonyMethod)null, val, (HarmonyMethod)null, (HarmonyMethod)null);
					break;
				default:
					val2.Patch(item.Original, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, val, (HarmonyMethod)null);
					break;
				}
			}
			catch (Exception ex)
			{
				ManualLogSource log = ModManagerPlugin.Log;
				if (log != null)
				{
					log.LogWarning((object)("Safe join couldn't put back " + item.Mod + "'s patch on " + item.Original?.Name + ": " + ex.Message + ". Restart the game to be sure."));
				}
			}
		}
		if (Held.Count > 0)
		{
			ManualLogSource log2 = ModManagerPlugin.Log;
			if (log2 != null)
			{
				log2.LogInfo((object)$"Safe join: put back {Held.Count} patch(es).");
			}
		}
		Held.Clear();
		PausedMods.Clear();
	}
}
