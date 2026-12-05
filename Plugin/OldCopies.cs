#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using BepInEx;
using Mono.Cecil;

namespace NomadModManager;

/// <summary>
/// Keeps an updated mod from starting twice. A new version doesn't always land on top of the old one: the old copy
/// may sit in another folder (installed by hand, by another manager, or under an older folder name), and then both
/// copies of the same plugin are in BepInEx\plugins. After an install, every other copy of the plugins it brings is
/// turned off (renamed to .dll.disabled, so it can be turned back on); at start-up, any plugin found twice keeps its
/// newest copy and the older ones are turned off.
/// </summary>
internal static class OldCopies
{
	private static readonly Dictionary<string, (DateTime At, string[] Guids, Version Ver)> Meta = new Dictionary<string, (DateTime, string[], Version)>(StringComparer.OrdinalIgnoreCase);

	private static readonly object Gate = new object();

	/// <summary>The plugin ids a DLL declares and its (highest) version; none for a library that isn't a plugin.</summary>
	private static (string[] Guids, Version Ver) Read(string dll)
	{
		DateTime at = File.GetLastWriteTimeUtc(dll);
		lock (Gate)
		{
			if (Meta.TryGetValue(dll, out var m) && m.At == at)
			{
				return (m.Guids, m.Ver);
			}
		}
		List<string> guids = new List<string>();
		Version best = new Version(0, 0);
		try
		{
			using AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll, new ReaderParameters { ReadSymbols = false, InMemory = true });
			foreach (TypeDefinition t in All(asm.MainModule.Types))
			{
				foreach (CustomAttribute a in t.CustomAttributes)
				{
					if (a.AttributeType.FullName != "BepInEx.BepInPlugin" || a.ConstructorArguments.Count != 3) continue;
					string g = a.ConstructorArguments[0].Value as string;
					if (string.IsNullOrEmpty(g)) continue;
					guids.Add(g);
					if (Version.TryParse(Clean(a.ConstructorArguments[2].Value as string), out Version v) && v.CompareTo(best) > 0) best = v;
				}
			}
		}
		catch
		{
		}
		var r = (guids.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), best);
		lock (Gate)
		{
			Meta[dll] = (at, r.Item1, r.best);
		}
		return r;
	}

	private static IEnumerable<TypeDefinition> All(IEnumerable<TypeDefinition> types)
	{
		foreach (TypeDefinition t in types)
		{
			yield return t;
			if (!t.HasNestedTypes) continue;
			foreach (TypeDefinition n in All(t.NestedTypes)) yield return n;
		}
	}

	private static string Clean(string v)
	{
		v = (v ?? "").Trim();
		int i = 0;
		while (i < v.Length && (char.IsDigit(v[i]) || v[i] == '.')) i++;
		v = v.Substring(0, i).Trim('.');
		if (v.Length == 0) return "0.0";
		return v.Contains('.') ? v : v + ".0";
	}

	/// <summary>Every plugin DLL in BepInEx\plugins that would start (not .disabled, not in a hidden or backup folder).</summary>
	private static List<string> PluginDlls()
	{
		List<string> list = new List<string>();
		string root = Paths.PluginPath;
		if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return list;
		// (a List as the stack: the game's own System.dll has no Stack<T>)
		List<string> dirs = new List<string> { root };
		while (dirs.Count > 0)
		{
			string d = dirs[dirs.Count - 1];
			dirs.RemoveAt(dirs.Count - 1);
			string[] files, subs;
			try { files = Directory.GetFiles(d, "*.dll"); subs = Directory.GetDirectories(d); }
			catch { continue; }
			list.AddRange(files);
			foreach (string s in subs)
			{
				string n = Path.GetFileName(s);
				if (n.StartsWith(".") || n.IndexOf("backup", StringComparison.OrdinalIgnoreCase) >= 0) continue;
				dirs.Add(s);
			}
		}
		return list;
	}

	private static string Rel(string full)
	{
		string root = Path.GetFullPath(Paths.GameRootPath).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
		string f = Path.GetFullPath(full);
		return (f.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? f.Substring(root.Length) : f).Replace('\\', '/');
	}

	/// <summary>Turns a DLL off: renamed to .disabled now if Windows allows it (it isn't loaded), else on the next start.</summary>
	private static bool TurnOff(string dll, string what)
	{
		string rel = Rel(dll);
		try
		{
			string off = dll + Pending.OffSuffix;
			if (File.Exists(off)) File.Delete(off);
			File.Move(dll, off);
			ModManagerPlugin.Log?.LogInfo("Turned off an old copy of " + what + ": " + rel);
			return true;
		}
		catch
		{
		}
		try
		{
			Pending.Add(Paths.GameRootPath, "disable", rel);
			ModManagerPlugin.Log?.LogInfo("An old copy of " + what + " is turned off on the next start: " + rel);
			return true;
		}
		catch (Exception e)
		{
			ModManagerPlugin.Log?.LogWarning("Couldn't turn off the old copy " + rel + ": " + e.Message);
			return false;
		}
	}

	/// <summary>After an install: the plugins in the new DLLs (game-relative paths) run only from there; any other copy
	/// of them is turned off. Returns how many old copies were turned off.</summary>
	public static int AfterInstall(IEnumerable<string> writtenRel, string modName)
	{
		int n = 0;
		try
		{
			string root = Paths.GameRootPath;
			HashSet<string> keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> guids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string rel in writtenRel ?? Enumerable.Empty<string>())
			{
				if (!rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
				string full = Path.GetFullPath(Path.Combine(root, rel));
				keep.Add(full);
				string read = File.Exists(full + Pending.NewSuffix) ? full + Pending.NewSuffix : full;   // staged until the next start
				if (File.Exists(read)) foreach (string g in Read(read).Guids) guids.Add(g);
			}
			if (guids.Count == 0) return 0;
			foreach (string dll in PluginDlls())
			{
				if (keep.Contains(Path.GetFullPath(dll))) continue;
				string[] its = Read(dll).Guids;
				// only a DLL whose plugins all come with the new version: a bundle that also carries others stays
				if (its.Length == 0 || !its.All(guids.Contains)) continue;
				if (TurnOff(dll, modName)) n++;
			}
			if (n > 0) Activity.Add($"Turned off {n} old cop{(n == 1 ? "y" : "ies")} of {modName} left from before the update");
		}
		catch (Exception e)
		{
			ModManagerPlugin.Log?.LogWarning("Checking for old copies of " + modName + ": " + e.Message);
		}
		return n;
	}

	/// <summary>At start-up (in the background): a plugin found in more than one DLL keeps its newest copy (highest
	/// version, then the newest file); the others are turned off from the next start.</summary>
	public static void SweepInBackground()
	{
		Thread t = new Thread(() =>
		{
			try
			{
				Thread.Sleep(4000);
				Dictionary<string, List<(string Dll, Version Ver, DateTime At)>> byGuid = new Dictionary<string, List<(string, Version, DateTime)>>(StringComparer.OrdinalIgnoreCase);
				Dictionary<string, string[]> guidsOf = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
				foreach (string dll in PluginDlls())
				{
					var (gs, ver) = Read(dll);
					guidsOf[dll] = gs;
					foreach (string g in gs)
					{
						if (!byGuid.TryGetValue(g, out var l)) byGuid[g] = l = new List<(string, Version, DateTime)>();
						l.Add((dll, ver, File.GetLastWriteTimeUtc(dll)));
					}
				}
				HashSet<string> older = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (var kv in byGuid.Where(k => k.Value.Count > 1))
				{
					var newest = kv.Value.OrderByDescending(x => x.Ver).ThenByDescending(x => x.At).First();
					foreach (var x in kv.Value) if (x.Dll != newest.Dll) older.Add(x.Dll);
				}
				foreach (string dll in older)
				{
					// as after an install: only a DLL whose every plugin has a newer copy elsewhere
					if (!guidsOf[dll].All(g => byGuid[g].Any(x => !older.Contains(x.Dll)))) continue;
					TurnOff(dll, string.Join(", ", guidsOf[dll]));
				}
			}
			catch (Exception e)
			{
				ModManagerPlugin.Log?.LogWarning("Checking for duplicate mods: " + e.Message);
			}
		});
		t.IsBackground = true;
		t.Name = "NomadModManager old copies";
		t.Start();
	}
}
