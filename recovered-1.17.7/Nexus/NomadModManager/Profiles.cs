using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Newtonsoft.Json;

namespace NomadModManager;

internal static class Profiles
{
	private static string FilePath => Path.Combine(Pending.Dir(Paths.GameRootPath), "profiles.json");

	public static List<Profile> Load()
	{
		try
		{
			if (!File.Exists(FilePath))
			{
				return new List<Profile>();
			}
			List<Profile> list = JsonConvert.DeserializeObject<List<Profile>>(File.ReadAllText(FilePath)) ?? new List<Profile>();
			foreach (Profile item in list)
			{
				if (item?.On == null)
				{
					continue;
				}
				foreach (ProfileMod item2 in item.On)
				{
					if (item2 != null)
					{
						item2.Rel = LoaderPaths.Here(item2.Rel);
					}
				}
			}
			return list;
		}
		catch
		{
			return new List<Profile>();
		}
	}

	public static void Save(List<Profile> list)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			File.WriteAllText(FilePath, JsonConvert.SerializeObject((object)list, (Formatting)1));
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("Couldn't save profiles: " + ex.Message));
		}
	}

	public static bool IsOn(ModEntry m)
	{
		if (m.State != ModState.Disabled && m.State != ModState.WillDisable)
		{
			return m.State != ModState.WillRemove;
		}
		return false;
	}

	public static Profile Capture(string name, ModCatalog cat)
	{
		List<Profile> list = Load();
		list.RemoveAll((Profile p) => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
		Profile profile = new Profile
		{
			Name = name,
			Saved = DateTime.Now,
			On = (from m in cat.Mods
				where !m.IsSelf && IsOn(m)
				select new ProfileMod
				{
					Rel = m.Rel,
					Name = m.Name,
					NexusId = m.NexusId
				}).ToList()
		};
		list.Add(profile);
		Save(list);
		return profile;
	}

	public static void Delete(string name)
	{
		List<Profile> list = Load();
		list.RemoveAll((Profile p) => p.Name == name);
		Save(list);
	}

	public static (int Changed, List<ProfileMod> Missing) Apply(Profile p, ModCatalog cat)
	{
		int num = 0;
		HashSet<string> hashSet = new HashSet<string>(p.On.Select((ProfileMod x) => x.Rel), StringComparer.OrdinalIgnoreCase);
		foreach (ModEntry item2 in cat.Mods.ToList())
		{
			if (!item2.IsSelf && !item2.IsLoader && item2.State != ModState.WillRemove)
			{
				bool flag = IsOn(item2);
				if (hashSet.Contains(item2.Rel) && !flag)
				{
					cat.Enable(item2);
					num++;
				}
				else if (!hashSet.Contains(item2.Rel) && flag && item2.State != ModState.Library)
				{
					cat.Disable(item2);
					num++;
				}
			}
		}
		List<ProfileMod> item = p.On.Where((ProfileMod x) => !cat.Mods.Any((ModEntry m) => m.Rel.Equals(x.Rel, StringComparison.OrdinalIgnoreCase))).ToList();
		return (Changed: num, Missing: item);
	}
}
