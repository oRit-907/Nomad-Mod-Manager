using System;
using System.Collections.Generic;
using System.Linq;

namespace NomadModManager;

internal sealed class ModDiff
{
	public readonly List<SharedMod> TheyHave = new List<SharedMod>();

	public readonly List<SharedMod> YouHave = new List<SharedMod>();

	public readonly List<(SharedMod Mine, SharedMod Theirs)> Versions = new List<(SharedMod, SharedMod)>();

	public bool Same
	{
		get
		{
			if (TheyHave.Count == 0 && YouHave.Count == 0)
			{
				return Versions.Count == 0;
			}
			return false;
		}
	}

	public IEnumerable<SharedMod> TheyHaveNet => TheyHave.Where((SharedMod m) => m.Net);

	public IEnumerable<SharedMod> YouHaveNet => YouHave.Where((SharedMod m) => m.Net);

	public IEnumerable<(SharedMod Mine, SharedMod Theirs)> VersionsNet => Versions.Where(((SharedMod Mine, SharedMod Theirs) v) => v.Mine.Net || v.Theirs.Net);

	public bool CanPlay
	{
		get
		{
			if (!TheyHaveNet.Any() && !YouHaveNet.Any())
			{
				return !VersionsNet.Any();
			}
			return false;
		}
	}

	public static ModDiff Of(List<SharedMod> mine, List<SharedMod> theirs)
	{
		ModDiff modDiff = new ModDiff();
		Dictionary<string, SharedMod> dictionary = (from sharedMod2 in mine
			group sharedMod2 by sharedMod2.Key).ToDictionary((IGrouping<string, SharedMod> g) => g.Key, (IGrouping<string, SharedMod> g) => g.First());
		Dictionary<string, SharedMod> dictionary2 = (from sharedMod2 in theirs
			group sharedMod2 by sharedMod2.Key).ToDictionary((IGrouping<string, SharedMod> g) => g.Key, (IGrouping<string, SharedMod> g) => g.First());
		foreach (SharedMod t in theirs)
		{
			SharedMod value;
			SharedMod sharedMod = (dictionary.TryGetValue(t.Key, out value) ? value : mine.FirstOrDefault((SharedMod y) => t.Name.Length > 0 && ModCatalog.NameKey(y.Name) == ModCatalog.NameKey(t.Name)));
			if (sharedMod == null)
			{
				modDiff.TheyHave.Add(t);
			}
			else if (!string.Equals(sharedMod.Version, t.Version, StringComparison.OrdinalIgnoreCase) && sharedMod.Version.Length > 0 && t.Version.Length > 0)
			{
				modDiff.Versions.Add((sharedMod, t));
			}
		}
		foreach (SharedMod m in mine)
		{
			if ((dictionary2.TryGetValue(m.Key, out var value2) ? value2 : theirs.FirstOrDefault((SharedMod y) => m.Name.Length > 0 && ModCatalog.NameKey(y.Name) == ModCatalog.NameKey(m.Name))) == null)
			{
				modDiff.YouHave.Add(m);
			}
		}
		return modDiff;
	}
}
