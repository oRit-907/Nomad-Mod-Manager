using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using Newtonsoft.Json;

namespace NomadModManager;

internal static class MatchHost
{
	internal sealed class Want
	{
		public int SiteId;

		public int SiteVersionId;

		public int NexusId;

		public string Version = "";

		public string Name = "";
	}

	private sealed class State
	{
		public Dictionary<int, int> Site = new Dictionary<int, int>();

		public Dictionary<int, string> Nexus = new Dictionary<int, string>();

		public Dictionary<int, string> Names = new Dictionary<int, string>();

		public List<int> Pinned = new List<int>();
	}

	public const string SavedProfile = "My mods (before matching a host)";

	private static State _state;

	private static bool HasProfile => Profiles.Load().Any((Profile p) => p.Name == "My mods (before matching a host)");

	public static bool HasSaved
	{
		get
		{
			if (!HasProfile)
			{
				return Load().Site.Count + Load().Nexus.Count > 0;
			}
			return true;
		}
	}

	private static string StatePath => Path.Combine(Pending.Dir(Paths.GameRootPath), "match-host.json");

	private static State Load()
	{
		if (_state != null)
		{
			return _state;
		}
		try
		{
			if (File.Exists(StatePath))
			{
				_state = JsonConvert.DeserializeObject<State>(File.ReadAllText(StatePath));
			}
		}
		catch
		{
		}
		return _state ?? (_state = new State());
	}

	private static void Save()
	{
		try
		{
			State state = Load();
			if (state.Site.Count == 0 && state.Nexus.Count == 0 && state.Pinned.Count == 0)
			{
				if (File.Exists(StatePath))
				{
					File.Delete(StatePath);
				}
			}
			else
			{
				File.WriteAllText(StatePath, JsonConvert.SerializeObject((object)state, (Formatting)1));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("Couldn't save the match-host state: " + ex.Message));
			}
		}
	}

	public static bool IsPinned(int siteId)
	{
		if (siteId > 0)
		{
			return Load().Pinned.Contains(siteId);
		}
		return false;
	}

	private static bool SameVersion(string a, string b)
	{
		if (!string.Equals((a ?? "").TrimStart('v', 'V'), (b ?? "").TrimStart('v', 'V'), StringComparison.OrdinalIgnoreCase))
		{
			return ModVersion.TryCompare(a, b) == 0;
		}
		return true;
	}

	public static string Run(ModCatalog cat, List<SharedMod> hostMods, Action<List<Want>> getSite, Action<List<Want>, string> getNexus, out List<string> notFound)
	{
		notFound = new List<string>();
		if (!HasProfile)
		{
			Profiles.Capture("My mods (before matching a host)", cat);
		}
		State state = Load();
		int num = 0;
		int num2 = 0;
		List<Want> list = new List<Want>();
		List<Want> list2 = new List<Want>();
		foreach (SharedMod hostMod in hostMods)
		{
			ModEntry modEntry = Find(cat, hostMod);
			if (modEntry != null)
			{
				if (!Profiles.IsOn(modEntry))
				{
					cat.Enable(modEntry);
					num++;
				}
				if (hostMod.Version.Length == 0 || SameVersion(hostMod.Version, modEntry.Version))
				{
					continue;
				}
				if (modEntry.SiteId > 0 && modEntry.SiteVersionId > 0)
				{
					if (!state.Site.ContainsKey(modEntry.SiteId))
					{
						state.Site[modEntry.SiteId] = modEntry.SiteVersionId;
					}
					state.Names[modEntry.SiteId] = modEntry.Name;
				}
				else if (modEntry.NexusId > 0 && !state.Nexus.ContainsKey(modEntry.NexusId))
				{
					state.Nexus[modEntry.NexusId] = modEntry.Version.TrimStart('v', 'V');
				}
			}
			if (hostMod.SiteId > 0 && hostMod.SiteVersionId > 0)
			{
				list.Add(new Want
				{
					SiteId = hostMod.SiteId,
					SiteVersionId = hostMod.SiteVersionId,
					Version = hostMod.Version,
					Name = hostMod.Name
				});
				if (!state.Pinned.Contains(hostMod.SiteId))
				{
					state.Pinned.Add(hostMod.SiteId);
				}
			}
			else if (hostMod.Id > 0)
			{
				list2.Add(new Want
				{
					NexusId = hostMod.Id,
					Version = hostMod.Version,
					Name = hostMod.Name
				});
			}
			else if (modEntry == null)
			{
				notFound.Add(hostMod.Name);
			}
		}
		foreach (ModEntry m in cat.Mods.Where((ModEntry modEntry2) => !modEntry2.IsSelf && !modEntry2.IsLoader && Profiles.IsOn(modEntry2) && modEntry2.State != ModState.Library && NetCheck.AffectsCached(modEntry2)).ToList())
		{
			if (!hostMods.Any((SharedMod h) => Same(m, h)))
			{
				cat.Disable(m);
				num2++;
			}
		}
		Save();
		if (list.Count > 0)
		{
			getSite(list);
		}
		if (list2.Count > 0)
		{
			getNexus(list2, $"{list2.Count} mod(s) to match the host");
		}
		List<string> list3 = new List<string>();
		if (num > 0)
		{
			list3.Add($"switched on {num}");
		}
		if (num2 > 0)
		{
			list3.Add($"switched off {num2}");
		}
		if (list.Count > 0)
		{
			list3.Add($"getting {list.Count} from the website on the host's versions");
		}
		if (list2.Count > 0)
		{
			list3.Add($"opening {list2.Count} from Nexus Mods on the host's versions");
		}
		if (list3.Count != 0)
		{
			return "Matching the host: " + string.Join(", ", list3.ToArray()) + ".";
		}
		return "Your multiplayer mods already match the host's.";
	}

	public static string Back(ModCatalog cat, Action<List<Want>> getSite, Action<List<Want>, string> getNexus)
	{
		State st = Load();
		Profile profile = Profiles.Load().FirstOrDefault((Profile x) => x.Name == "My mods (before matching a host)");
		if (profile == null && st.Site.Count == 0 && st.Nexus.Count == 0)
		{
			st.Pinned.Clear();
			Save();
			return "There's no saved setup to go back to.";
		}
		int num = 0;
		List<ProfileMod> list = new List<ProfileMod>();
		if (profile != null)
		{
			(num, list) = Profiles.Apply(profile, cat);
			Profiles.Delete("My mods (before matching a host)");
		}
		string value;
		List<Want> list2 = st.Site.Select((KeyValuePair<int, int> kv) => new Want
		{
			SiteId = kv.Key,
			SiteVersionId = kv.Value,
			Name = (st.Names.TryGetValue(kv.Key, out value) ? value : ("mod #" + kv.Key))
		}).ToList();
		List<Want> list3 = st.Nexus.Select((KeyValuePair<int, string> kv) => new Want
		{
			NexusId = kv.Key,
			Version = kv.Value,
			Name = "mod #" + kv.Key
		}).ToList();
		st.Site.Clear();
		st.Nexus.Clear();
		st.Pinned.Clear();
		st.Names.Clear();
		Save();
		if (list2.Count > 0)
		{
			getSite(list2);
		}
		if (list3.Count > 0)
		{
			getNexus(list3, $"your own version of {list3.Count} mod(s)");
		}
		string text = ((num == 0 && list2.Count + list3.Count == 0) ? "You're already on your own mods." : $"Back to your own mods ({num} change(s))");
		if (list2.Count + list3.Count > 0)
		{
			text += $", putting back your own version of {list2.Count + list3.Count} mod(s)";
		}
		return text + "." + ((list.Count > 0) ? $" {list.Count} aren't installed any more." : "");
	}

	private static ModEntry Find(ModCatalog cat, SharedMod h)
	{
		return cat.Mods.FirstOrDefault((ModEntry m) => !m.IsSelf && Same(m, h));
	}

	private static bool Same(ModEntry m, SharedMod h)
	{
		if ((h.Id <= 0 || m.NexusId != h.Id) && (h.SiteId <= 0 || (m.SiteId != h.SiteId && m.AltSiteId != h.SiteId)))
		{
			if (h.Name.Length > 0)
			{
				return ModCatalog.NameKey(m.Name) == ModCatalog.NameKey(h.Name);
			}
			return false;
		}
		return true;
	}
}
