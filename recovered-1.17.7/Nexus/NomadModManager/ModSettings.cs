using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using Mono.Cecil;
using Mono.Collections.Generic;

namespace NomadModManager;

internal sealed class ModSettings
{
	public string Guid = "";

	public string Title = "";

	public string File = "";

	public bool Live;

	public readonly List<Setting> Items = new List<Setting>();

	private static readonly Dictionary<string, (DateTime Time, List<(string Guid, string Name)> Plugins)> GuidCache = new Dictionary<string, (DateTime, List<(string, string)>)>(StringComparer.OrdinalIgnoreCase);

	public static List<ModSettings> For(ModEntry m)
	{
		List<ModSettings> list = new List<ModSettings>();
		foreach (var item3 in PluginsOf(m))
		{
			string item = item3.Guid;
			string item2 = item3.Name;
			ModSettings modSettings = Load(item, item2);
			if (modSettings != null && modSettings.Items.Count > 0)
			{
				list.Add(modSettings);
			}
		}
		return list;
	}

	public static bool Has(ModEntry m)
	{
		foreach (var item2 in PluginsOf(m))
		{
			string item = item2.Guid;
			if (System.IO.File.Exists(CfgPath(item)))
			{
				return true;
			}
			ConfigFile val = LiveConfig(item);
			if (val != null && val.Keys.Count > 0)
			{
				return true;
			}
		}
		return false;
	}

	public static string CfgPath(string guid)
	{
		return Path.Combine(Paths.ConfigPath, guid + ".cfg");
	}

	public static List<(string Guid, string Name)> PluginsOf(ModEntry m)
	{
		List<(string, string)> list = new List<(string, string)>();
		foreach (string g in m.Guids)
		{
			if (!list.Any(((string, string) x) => x.Item1 == g))
			{
				list.Add((g, Bep.Plugins.TryGetValue(g, out var value) ? value.Metadata.Name : m.Name));
			}
		}
		foreach (string item in m.Dlls.Concat(m.OffDlls))
		{
			foreach (var p in ReadPlugins(item))
			{
				if (!list.Any(((string, string) x) => x.Item1 == p.Guid))
				{
					list.Add(p);
				}
			}
		}
		return list;
	}

	private static List<(string Guid, string Name)> ReadPlugins(string dll)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Expected O, but got Unknown
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			DateTime lastWriteTimeUtc = System.IO.File.GetLastWriteTimeUtc(dll);
			if (GuidCache.TryGetValue(dll, out (DateTime, List<(string, string)>) value) && value.Item1 == lastWriteTimeUtc)
			{
				return value.Item2;
			}
			List<(string, string)> list = new List<(string, string)>();
			AssemblyDefinition val = AssemblyDefinition.ReadAssembly(dll, new ReaderParameters
			{
				ReadingMode = (ReadingMode)2
			});
			try
			{
				var enumerator = val.MainModule.Types.GetEnumerator();
				try
				{
					while (enumerator.MoveNext())
					{
						CustomAttribute val2 = ((IEnumerable<CustomAttribute>)enumerator.Current.CustomAttributes).FirstOrDefault((Func<CustomAttribute, bool>)((CustomAttribute x) => ((MemberReference)x.AttributeType).FullName == "BepInEx.BepInPlugin" && x.ConstructorArguments.Count == 3));
						object obj;
						CustomAttributeArgument val3;
						if (val2 == null)
						{
							obj = null;
						}
						else
						{
							val3 = val2.ConstructorArguments[0];
							obj = val3.Value;
						}
						if (obj is string { Length: >0 } text)
						{
							val3 = val2.ConstructorArguments[1];
							list.Add((text, (val3.Value as string) ?? text));
						}
					}
				}
				finally
				{
					((IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
				}
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
			GuidCache[dll] = (lastWriteTimeUtc, list);
			return list;
		}
		catch
		{
			return new List<(string, string)>();
		}
	}

	internal static ConfigFile LiveConfig(string guid)
	{
		try
		{
			if (!Bep.Plugins.TryGetValue(guid, out var value))
			{
				return null;
			}
			BaseUnityPlugin instance = value.Instance;
			return (instance != null) ? instance.Config : null;
		}
		catch
		{
			return null;
		}
	}

	public static ModSettings Load(string guid, string name)
	{
		ModSettings modSettings = new ModSettings
		{
			Guid = guid,
			Title = name,
			File = CfgPath(guid)
		};
		ConfigFile val = LiveConfig(guid);
		if (val != null && val.Keys.Count > 0)
		{
			modSettings.Live = true;
			try
			{
				if (!string.IsNullOrEmpty(val.ConfigFilePath))
				{
					modSettings.File = val.ConfigFilePath;
				}
			}
			catch
			{
			}
			foreach (ConfigDefinition item in val.Keys.ToList())
			{
				ConfigEntryBase e;
				try
				{
					e = val[item];
				}
				catch
				{
					continue;
				}
				modSettings.Items.Add(FromLive(e));
			}
		}
		else if (System.IO.File.Exists(modSettings.File))
		{
			modSettings.Items.AddRange(ParseFile(modSettings.File));
		}
		List<string> order = modSettings.Items.Select((Setting i) => i.Section).Distinct().ToList();
		List<Setting> collection = (from p in modSettings.Items.Select((Setting x, int i) => (x: x, i: i))
			orderby order.IndexOf(p.x.Section), p.i
			select p.x).ToList();
		modSettings.Items.Clear();
		modSettings.Items.AddRange(collection);
		return modSettings;
	}

	private static Setting FromLive(ConfigEntryBase e)
	{
		Setting obj = new Setting
		{
			Section = e.Definition.Section,
			Key = e.Definition.Key,
			Live = e
		};
		ConfigDescription description = e.Description;
		obj.Description = ((description != null) ? description.Description : null) ?? "";
		obj.TypeName = e.SettingType.Name;
		obj.Value = ToText(e.BoxedValue, e.SettingType);
		obj.Default = ToText(e.DefaultValue, e.SettingType);
		Setting setting = obj;
		if (e.SettingType.IsEnum)
		{
			setting.Options = Enum.GetNames(e.SettingType).ToList();
		}
		ConfigDescription description2 = e.Description;
		AcceptableValueBase val = ((description2 != null) ? description2.AcceptableValues : null);
		if (val != null)
		{
			Type type = ((object)val).GetType();
			if (type.Name.StartsWith("AcceptableValueRange"))
			{
				setting.Min = Setting.Num(Convert.ToString(type.GetProperty("MinValue")?.GetValue(val, null), CultureInfo.InvariantCulture));
				setting.Max = Setting.Num(Convert.ToString(type.GetProperty("MaxValue")?.GetValue(val, null), CultureInfo.InvariantCulture));
			}
			else if (type.Name.StartsWith("AcceptableValueList") && type.GetProperty("AcceptableValues")?.GetValue(val, null) is Array source)
			{
				setting.Options = (from object o in source
					select ToText(o, e.SettingType)).ToList();
			}
		}
		return setting;
	}

	private static string ToText(object v, Type t)
	{
		try
		{
			return TomlTypeConverter.ConvertToString(v, t);
		}
		catch
		{
			return Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
		}
	}

	public static List<Setting> ParseFile(string path)
	{
		List<Setting> list = new List<Setting>();
		string[] array;
		try
		{
			array = System.IO.File.ReadAllLines(path);
		}
		catch
		{
			return list;
		}
		string section = "";
		Setting setting = new Setting();
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			string text = array2[i].Trim();
			if (text.Length == 0)
			{
				continue;
			}
			if (text.StartsWith("[") && text.EndsWith("]"))
			{
				section = text.Substring(1, text.Length - 2);
				setting = new Setting();
				continue;
			}
			if (text.StartsWith("##"))
			{
				Setting setting2 = setting;
				setting2.Description = setting2.Description + ((setting.Description.Length > 0) ? " " : "") + text.Substring(2).Trim();
				continue;
			}
			if (text.StartsWith("#"))
			{
				string text2 = text.Substring(1).Trim();
				if (text2.StartsWith("Setting type:"))
				{
					setting.TypeName = text2.Substring("Setting type:".Length).Trim();
				}
				else if (text2.StartsWith("Default value:"))
				{
					setting.Default = text2.Substring("Default value:".Length).Trim();
				}
				else if (text2.StartsWith("Acceptable values:"))
				{
					setting.Options = (from x in text2.Substring("Acceptable values:".Length).Split(new char[1] { ',' })
						select x.Trim() into x
						where x.Length > 0
						select x).ToList();
				}
				else if (text2.StartsWith("Acceptable value range:"))
				{
					string[] array3 = text2.Substring("Acceptable value range:".Length).Trim().Replace("From", "")
						.Split(new string[1] { " to " }, StringSplitOptions.None);
					if (array3.Length == 2)
					{
						setting.Min = Setting.Num(array3[0]);
						setting.Max = Setting.Num(array3[1]);
					}
				}
				continue;
			}
			int num = text.IndexOf('=');
			if (num > 0)
			{
				setting.Section = section;
				setting.Key = text.Substring(0, num).Trim();
				setting.Value = text.Substring(num + 1).Trim();
				if (setting.TypeName == "Boolean" && setting.Options != null)
				{
					setting.Options = null;
				}
				list.Add(setting);
				setting = new Setting();
			}
		}
		return list;
	}

	public string Set(Setting s, string value)
	{
		if (s.Min.HasValue || s.Max.HasValue)
		{
			double? num = Setting.Num(value);
			if (!num.HasValue)
			{
				return "Not a number";
			}
			double value2 = num.Value;
			if (s.Min.HasValue && value2 < s.Min.Value)
			{
				value2 = s.Min.Value;
			}
			if (s.Max.HasValue && value2 > s.Max.Value)
			{
				value2 = s.Max.Value;
			}
			value = (s.IsInteger ? Math.Round(value2).ToString(CultureInfo.InvariantCulture) : Math.Round(value2, 4).ToString(CultureInfo.InvariantCulture));
		}
		else if (s.IsInteger)
		{
			double? num2 = Setting.Num(value);
			if (num2.HasValue)
			{
				double valueOrDefault = num2.GetValueOrDefault();
				value = Math.Round(valueOrDefault).ToString(CultureInfo.InvariantCulture);
			}
		}
		if (s.Live != null)
		{
			try
			{
				s.Live.BoxedValue = TomlTypeConverter.ConvertToValue(value, s.Live.SettingType);
				s.Live.ConfigFile.Save();
				s.Value = ToText(s.Live.BoxedValue, s.Live.SettingType);
				return null;
			}
			catch (Exception ex)
			{
				return "Couldn't use that value (" + ex.GetBaseException().Message + ")";
			}
		}
		try
		{
			List<string> list = System.IO.File.ReadAllLines(File).ToList();
			string text = "";
			for (int i = 0; i < list.Count; i++)
			{
				string text2 = list[i].Trim();
				if (text2.StartsWith("[") && text2.EndsWith("]"))
				{
					text = text2.Substring(1, text2.Length - 2);
				}
				else if (!(text != s.Section) && !text2.StartsWith("#"))
				{
					int num3 = text2.IndexOf('=');
					if (num3 > 0 && !(text2.Substring(0, num3).Trim() != s.Key))
					{
						list[i] = s.Key + " = " + value;
						System.IO.File.WriteAllLines(File, list.ToArray());
						s.Value = value;
						return null;
					}
				}
			}
			return "That setting isn't in the file any more";
		}
		catch (Exception ex2)
		{
			return "Couldn't save (" + ex2.Message + ")";
		}
	}

	public string Reset(Setting s)
	{
		return Set(s, s.Default);
	}
}
