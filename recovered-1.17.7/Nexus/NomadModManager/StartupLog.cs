using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Logging;

namespace NomadModManager;

internal static class StartupLog
{
	private static readonly Dictionary<string, List<StartupProblem>> ByName = new Dictionary<string, List<StartupProblem>>();

	private static DateTime _time;

	private static long _size;

	private static readonly Regex Header = new Regex("^\\[(?<lvl>\\w+)\\s*:\\s*(?<src>[^\\]]*?)\\s*\\]\\s?(?<msg>.*)$");

	private static readonly Regex Bracketed = new Regex("\\[(?<name>[^\\[\\]]+?)(?: (?<ver>v?\\d[\\w.\\-+]*))?\\]");

	public static string LogPath => Path.Combine(Paths.BepInExRootPath, "LogOutput.log");

	public static bool UnityCompatInstalled
	{
		get
		{
			if (!File.Exists(Path.Combine(Path.Combine(Paths.PatcherPluginPath, "NomadUnityEngine"), "NomadUnityEngine.dll")))
			{
				return File.Exists(Path.Combine(Path.Combine(Paths.PatcherPluginPath, "NomadUnityCompat"), "NomadUnityCompat.dll"));
			}
			return true;
		}
	}

	public static bool AnyStrippedUnity => ByName.Values.Any((List<StartupProblem> l) => l.Any((StartupProblem p) => p.Kind == ProblemKind.StrippedUnity));

	public static void Refresh()
	{
		try
		{
			FileInfo fileInfo = new FileInfo(LogPath);
			if (!fileInfo.Exists)
			{
				ByName.Clear();
			}
			else
			{
				if (fileInfo.LastWriteTimeUtc == _time && fileInfo.Length == _size)
				{
					return;
				}
				_time = fileInfo.LastWriteTimeUtc;
				_size = fileInfo.Length;
				string text;
				using (FileStream stream = new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
				{
					using StreamReader streamReader = new StreamReader(stream);
					text = streamReader.ReadToEnd();
				}
				Parse(text);
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("Couldn't read the BepInEx log: " + ex.Message));
			}
		}
	}

	internal static void Parse(string text)
	{
		ByName.Clear();
		string[] array = text.Replace("\r", "").Split(new char[1] { '\n' });
		for (int i = 0; i < array.Length; i++)
		{
			Match match = Header.Match(array[i]);
			if (!match.Success)
			{
				continue;
			}
			string value = match.Groups["lvl"].Value;
			string text2 = match.Groups["src"].Value.Trim();
			string text3 = match.Groups["msg"].Value.Trim();
			List<string> list = new List<string>();
			for (int j = i + 1; j < array.Length && j < i + 40 && !Header.IsMatch(array[j]); j++)
			{
				list.Add(array[j]);
			}
			string text4 = text3 + "\n" + string.Join("\n", list.ToArray());
			if (text2.StartsWith("BepInEx") || text2.StartsWith("Ignite Loader"))
			{
				Match match2 = Bracketed.Match(text3);
				string text5 = (match2.Success ? match2.Groups["name"].Value.Trim() : null);
				if (text5 != null)
				{
					if (text3.StartsWith("Could not load") && text3.Contains("missing dependencies"))
					{
						string text6 = After(text3, "missing dependencies:");
						Add(text5, new StartupProblem
						{
							Kind = ProblemKind.MissingDependency,
							Blocking = true,
							Other = FirstGuid(text6),
							Title = "Needs " + Title(Friendly(FirstGuid(text6))),
							Detail = "It needs another mod that isn't installed or isn't switched on: " + text6 + "."
						});
					}
					else if (text3.StartsWith("Could not load") && text3.Contains("incompatible with"))
					{
						string text7 = After(text3, "incompatible with:");
						Add(text5, new StartupProblem
						{
							Kind = ProblemKind.Incompatible,
							Blocking = true,
							Other = FirstGuid(text7),
							Title = "Conflicts with " + Title(Friendly(FirstGuid(text7))),
							Detail = "Its author says it doesn't work together with " + text7 + ". Switch one of the two off."
						});
					}
					else if (text3.StartsWith("Skipping") && text3.Contains("newer version exists"))
					{
						string text8 = After(text3, "newer version exists").Trim(' ', '(', ')');
						Add(text5, new StartupProblem
						{
							Kind = ProblemKind.NewerCopy,
							Blocking = true,
							Other = text8,
							Title = "Another copy is newer",
							Detail = "This mod is installed twice, and BepInEx started the newer copy (" + text8 + ") instead of this one. You can remove this copy."
						});
					}
					else if (text3.StartsWith("Skipping") && text3.Contains("dependency that was not loaded"))
					{
						Add(text5, new StartupProblem
						{
							Kind = ProblemKind.DependencyNotLoaded,
							Blocking = true,
							Title = "A mod it needs didn't start",
							Detail = "It needs another mod that didn't start this time. Fix that mod first (it's marked in this list)."
						});
					}
					else if (text3.StartsWith("Skipping") && text3.Contains("process filters"))
					{
						Add(text5, new StartupProblem
						{
							Kind = ProblemKind.WrongProcess,
							Blocking = true,
							Title = "Made for a different game",
							Detail = "This mod says it only runs in another game, so BepInEx skipped it."
						});
					}
					else if ((value == "Error" || value == "Fatal") && (text3.StartsWith("Error loading") || text3.Contains("failed to load") || text3.StartsWith("Could not load")))
					{
						Add(text5, ErrorProblem(text5, text4, blocking: true));
					}
				}
			}
			else if ((value == "Error" || value == "Fatal") && text2.Length > 0)
			{
				Add(text2, ErrorProblem(text2, text4, text4.IndexOf("failed to start", StringComparison.OrdinalIgnoreCase) >= 0));
			}
		}
	}

	private static StartupProblem ErrorProblem(string name, string full, bool blocking)
	{
		Match match = Regex.Match(full, "(MissingMethodException|MissingFieldException|TypeLoadException)[^\\n]*?(UnityEngine[\\w.]*)");
		Match match2 = Regex.Match(full, "(?:Method|Field) not found: (?:\\S+ )?(UnityEngine\\.[\\w.]+)");
		if (match2.Success && match.Success)
		{
			match = match2;
		}
		if (match.Success)
		{
			return new StartupProblem
			{
				Kind = ProblemKind.StrippedUnity,
				Blocking = blocking,
				Plugin = name,
				Title = "Uses Unity code the game left out",
				Detail = "Nomad Drive's Unity files only contain what the game itself uses, and this mod needs more (" + match.Groups[match.Groups.Count - 1].Value.Replace("UnityEngine.", "") + "). " + (UnityCompatInstalled ? "Unity Compatibility puts it back: restart the game once so it can finish setting up." : "Unity Compatibility, part of BepInEx for Nomad Drive on Nexus Mods, puts it back.")
			};
		}
		string s = (from l in full.Split(new char[1] { '\n' })
			select l.Trim()).FirstOrDefault((string l) => l.Length > 0) ?? "";
		return new StartupProblem
		{
			Kind = ProblemKind.Error,
			Blocking = blocking,
			Plugin = name,
			Title = (blocking ? "Error while starting" : "Reported an error"),
			Detail = Clip(s, 220)
		};
	}

	private static void Add(string name, StartupProblem p)
	{
		p.Plugin = name;
		string text = ModCatalog.NameKey(name);
		if (text.Length != 0)
		{
			if (!ByName.TryGetValue(text, out var value))
			{
				value = (ByName[text] = new List<StartupProblem>());
			}
			if (!value.Any((StartupProblem x) => x.Kind == p.Kind && x.Title == p.Title))
			{
				value.Add(p);
			}
		}
	}

	public static List<StartupProblem> For(ModEntry m)
	{
		HashSet<string> hashSet = new HashSet<string> { ModCatalog.NameKey(m.Name) };
		foreach (var item2 in ModSettings.PluginsOf(m))
		{
			string item = item2.Name;
			hashSet.Add(ModCatalog.NameKey(item));
		}
		List<StartupProblem> list = new List<StartupProblem>();
		foreach (string item3 in hashSet)
		{
			if (item3.Length > 0 && ByName.TryGetValue(item3, out var value))
			{
				list.AddRange(value);
			}
		}
		return (from p in list
			orderby p.Blocking descending, p.Kind
			select p).ToList();
	}

	private static string After(string s, string marker)
	{
		int num = s.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
		if (num >= 0)
		{
			return s.Substring(num + marker.Length).Trim();
		}
		return "";
	}

	private static string FirstGuid(string list)
	{
		string text = list.Split(new char[1] { ',' })[0].Trim();
		int num = text.IndexOf(" (", StringComparison.Ordinal);
		return ((num > 0) ? text.Substring(0, num) : text).Trim();
	}

	public static string Friendly(string guid)
	{
		if (string.IsNullOrEmpty(guid) || guid.Contains(" "))
		{
			return guid ?? "";
		}
		string[] array = guid.Split(new char[1] { '.' });
		return ((array.Length >= 2) ? string.Join(" ", array.Skip(Math.Max(1, array.Length - 2)).ToArray()) : guid).Replace('_', ' ').Replace('-', ' ');
	}

	private static string Title(string s)
	{
		return string.Join(" ", (from w in (s ?? "").Split(new char[1] { ' ' })
			select (w.Length <= 0) ? w : (char.ToUpperInvariant(w[0]) + w.Substring(1))).ToArray());
	}

	private static string Clip(string s, int max)
	{
		if (s.Length > max)
		{
			return s.Substring(0, max - 1) + "…";
		}
		return s;
	}
}
