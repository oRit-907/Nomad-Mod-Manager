using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Configuration;

namespace NomadModManager;

internal static class HostSettings
{
	private static string _applied;

	private static readonly Dictionary<ConfigEntryBase, object> Originals = new Dictionary<ConfigEntryBase, object>();

	public static readonly List<string> UsingFor = new List<string>();

	public static string Build(ModCatalog cat)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (ModEntry item2 in cat.Mods.Where((ModEntry m) => !m.IsSelf && Profiles.IsOn(m) && Shared(m)))
		{
			foreach (var item3 in ModSettings.PluginsOf(item2))
			{
				string item = item3.Guid;
				ConfigFile val = ModSettings.LiveConfig(item);
				if (val == null)
				{
					continue;
				}
				foreach (ConfigDefinition item4 in val.Keys.ToList())
				{
					ConfigEntryBase val2;
					try
					{
						val2 = val[item4];
					}
					catch
					{
						continue;
					}
					if (!(val2.SettingType.Name == "KeyboardShortcut") && !(val2.SettingType.Name == "KeyCode"))
					{
						string s;
						try
						{
							s = TomlTypeConverter.ConvertToString(val2.BoxedValue, val2.SettingType);
						}
						catch
						{
							continue;
						}
						string text = Clean(item) + "\t" + Clean(item4.Section) + "\t" + Clean(item4.Key) + "\t" + Clean(s) + "\n";
						if (stringBuilder.Length + text.Length > 2900)
						{
							return stringBuilder.ToString();
						}
						stringBuilder.Append(text);
					}
				}
			}
		}
		return stringBuilder.ToString();
	}

	private static bool Shared(ModEntry m)
	{
		return HostPrefs.SharesSettings(m);
	}

	private static string Clean(string s)
	{
		return (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ')
			.Replace('\u0001', ' ');
	}

	public static void Apply(LobbyInfo info)
	{
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Expected O, but got Unknown
		if (info == null || info.Settings == _applied)
		{
			return;
		}
		Restore(quiet: true);
		_applied = info.Settings;
		if (string.IsNullOrEmpty(info.Settings))
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>();
		string[] array = info.Settings.Split(new char[1] { '\n' });
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(new char[1] { '\t' });
			if (array2.Length < 4)
			{
				continue;
			}
			ConfigFile val = ModSettings.LiveConfig(array2[0]);
			if (val == null)
			{
				continue;
			}
			ConfigEntryBase val2;
			try
			{
				val2 = val[new ConfigDefinition(array2[1], array2[2])];
			}
			catch
			{
				continue;
			}
			if (val2 == null)
			{
				continue;
			}
			try
			{
				object obj2 = TomlTypeConverter.ConvertToValue(array2[3], val2.SettingType);
				if (!object.Equals(obj2, val2.BoxedValue))
				{
					if (!Originals.ContainsKey(val2))
					{
						Originals[val2] = val2.BoxedValue;
					}
					Set(val, val2, obj2);
					hashSet.Add(Bep.Plugins.TryGetValue(array2[0], out var value) ? value.Metadata.Name : array2[0]);
				}
			}
			catch
			{
			}
		}
		UsingFor.Clear();
		UsingFor.AddRange(hashSet.OrderBy((string x) => x));
		if (UsingFor.Count > 0)
		{
			ModManagerPlugin.I?.Menu?.Toast("Using the host's settings for " + string.Join(", ", UsingFor.ToArray()) + " while you're in their game.", good: true);
		}
	}

	public static void Restore(bool quiet = false)
	{
		if (Originals.Count == 0)
		{
			_applied = null;
			UsingFor.Clear();
			return;
		}
		foreach (KeyValuePair<ConfigEntryBase, object> item in Originals.ToList())
		{
			try
			{
				Set(item.Key.ConfigFile, item.Key, item.Value);
			}
			catch
			{
			}
		}
		Originals.Clear();
		_applied = null;
		if (!quiet && UsingFor.Count > 0)
		{
			ModManagerPlugin.I?.Menu?.Toast("Your own settings are back for " + string.Join(", ", UsingFor.ToArray()) + ".", good: true);
		}
		UsingFor.Clear();
	}

	private static void Set(ConfigFile cf, ConfigEntryBase e, object value)
	{
		bool saveOnConfigSet = cf.SaveOnConfigSet;
		cf.SaveOnConfigSet = false;
		try
		{
			e.BoxedValue = value;
		}
		finally
		{
			cf.SaveOnConfigSet = saveOnConfigSet;
		}
	}
}
