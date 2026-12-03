using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NomadModManager;

internal static class Pending
{
	public const string NewSuffix = ".nmm-new";

	public const string OffSuffix = ".disabled";

	public static string Dir(string gameRoot)
	{
		return Path.Combine(Path.Combine(Path.Combine(Path.Combine(gameRoot, LoaderPaths.Dir), "plugins"), "NomadModManager"), "data");
	}

	public static string LegacyDir(string gameRoot)
	{
		return Path.Combine(Path.Combine(gameRoot, LoaderPaths.Dir), "NomadModManager");
	}

	public static string ListFile(string gameRoot)
	{
		return Path.Combine(Dir(gameRoot), "pending.txt");
	}

	private static string LegacyListFile(string gameRoot)
	{
		return Path.Combine(LegacyDir(gameRoot), "pending.txt");
	}

	public static bool InData(string gameRoot, string path)
	{
		try
		{
			string text = Path.GetFullPath(Dir(gameRoot)).TrimEnd(new char[1] { Path.DirectorySeparatorChar });
			string fullPath = Path.GetFullPath(path);
			int result;
			if (!fullPath.Equals(text, StringComparison.OrdinalIgnoreCase))
			{
				char directorySeparatorChar = Path.DirectorySeparatorChar;
				result = (fullPath.StartsWith(text + directorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? 1 : 0);
			}
			else
			{
				result = 1;
			}
			return (byte)result != 0;
		}
		catch
		{
			return false;
		}
	}

	public static List<string> FilesOutsideData(string gameRoot, string dir, string pattern)
	{
		List<string> list = new List<string>();
		List<string> list2 = new List<string> { dir };
		while (list2.Count > 0)
		{
			string path = list2[list2.Count - 1];
			list2.RemoveAt(list2.Count - 1);
			if (!InData(gameRoot, path))
			{
				try
				{
					list.AddRange(Directory.GetFiles(path, pattern));
				}
				catch
				{
				}
				try
				{
					list2.AddRange(Directory.GetDirectories(path));
				}
				catch
				{
				}
			}
		}
		return list;
	}

	public static string Migrate(string gameRoot)
	{
		if (!LoaderPaths.Dir.Equals("BepInEx", StringComparison.OrdinalIgnoreCase))
		{
			return BringOver(gameRoot);
		}
		string text = LegacyDir(gameRoot);
		if (!Directory.Exists(text))
		{
			return null;
		}
		string text2 = Dir(gameRoot);
		Directory.CreateDirectory(Path.GetDirectoryName(text2));
		if (!Directory.Exists(text2))
		{
			try
			{
				Directory.Move(text, text2);
				return "The Mods menu's data folder is now BepInEx\\plugins\\NomadModManager\\data (moved from BepInEx\\NomadModManager).";
			}
			catch
			{
			}
		}
		Directory.CreateDirectory(text2);
		int num = MoveInto(text, text2, top: true);
		try
		{
			if (!Directory.EnumerateFileSystemEntries(text).Any())
			{
				Directory.Delete(text);
			}
		}
		catch
		{
		}
		if (num <= 0)
		{
			return null;
		}
		return $"Took {num} file(s) over from BepInEx\\NomadModManager into the Mods menu's data folder.";
	}

	private static string BringOver(string gameRoot)
	{
		string text = Dir(gameRoot);
		if (Directory.Exists(text))
		{
			return null;
		}
		string[] array = LoaderPaths.OtherLoaderData(gameRoot);
		if (array == null)
		{
			return null;
		}
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			if (!Directory.Exists(text2))
			{
				continue;
			}
			List<string> list = new List<string>();
			List<string> list2 = new List<string> { text2 };
			while (list2.Count > 0)
			{
				string text3 = list2[list2.Count - 1];
				list2.RemoveAt(list2.Count - 1);
				try
				{
					list.AddRange(Directory.GetFiles(text3));
				}
				catch
				{
				}
				try
				{
					string[] directories = Directory.GetDirectories(text3);
					foreach (string text4 in directories)
					{
						if (!(text3 == text2) || !Path.GetFileName(text4).Equals("save-backups", StringComparison.OrdinalIgnoreCase))
						{
							list2.Add(text4);
						}
					}
				}
				catch
				{
				}
			}
			string text5 = Path.GetFullPath(text2).TrimEnd(new char[1] { Path.DirectorySeparatorChar });
			char directorySeparatorChar = Path.DirectorySeparatorChar;
			string text6 = text5 + directorySeparatorChar;
			int num = 0;
			foreach (string item in list)
			{
				try
				{
					string fullPath = Path.GetFullPath(item);
					if (!fullPath.StartsWith(text6, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					string text7 = fullPath.Substring(text6.Length);
					string fileName = Path.GetFileName(text7);
					if (!fileName.Equals("pending.txt", StringComparison.OrdinalIgnoreCase) && !fileName.EndsWith(".nmm-new", StringComparison.OrdinalIgnoreCase))
					{
						string text8 = Path.Combine(text, text7);
						if (!File.Exists(text8))
						{
							Directory.CreateDirectory(Path.GetDirectoryName(text8));
							File.Copy(item, text8, overwrite: false);
							num++;
						}
					}
				}
				catch
				{
				}
			}
			if (num > 0)
			{
				return $"Copied what the Mods menu kept on BepInEx ({num} file(s)) to {LoaderPaths.PluginsShown}\\NomadModManager\\data. The BepInEx folder is left as it is.";
			}
		}
		return null;
	}

	private static int MoveInto(string from, string to, bool top)
	{
		int num = 0;
		string[] files = Directory.GetFiles(from);
		foreach (string text in files)
		{
			try
			{
				string fileName = Path.GetFileName(text);
				string text2 = Path.Combine(to, fileName);
				if (top && fileName.Equals("pending.txt", StringComparison.OrdinalIgnoreCase))
				{
					File.AppendAllLines(text2, File.ReadAllLines(text));
					File.Delete(text);
					num++;
				}
				else if (top && (fileName.Equals("downloader.txt", StringComparison.OrdinalIgnoreCase) || fileName.Equals("downloader-version.txt", StringComparison.OrdinalIgnoreCase)))
				{
					if (File.Exists(text2))
					{
						File.Delete(text2);
					}
					File.Move(text, text2);
					num++;
				}
				else if (!File.Exists(text2))
				{
					File.Move(text, text2);
					num++;
				}
				else if (new FileInfo(text2).Length == new FileInfo(text).Length)
				{
					File.Delete(text);
				}
			}
			catch
			{
			}
		}
		files = Directory.GetDirectories(from);
		foreach (string text3 in files)
		{
			try
			{
				string text4 = Path.Combine(to, Path.GetFileName(text3));
				if (!Directory.Exists(text4))
				{
					Directory.Move(text3, text4);
					num++;
					continue;
				}
				num += MoveInto(text3, text4, top: false);
				if (!Directory.EnumerateFileSystemEntries(text3).Any())
				{
					Directory.Delete(text3);
				}
			}
			catch
			{
			}
		}
		return num;
	}

	public static string Norm(string rel)
	{
		return rel.Replace('\\', '/').Trim(new char[1] { '/' });
	}

	public static string Full(string gameRoot, string rel)
	{
		rel = LoaderPaths.Map(rel);
		if (rel.Length == 0 || rel.Split(new char[1] { '/' }).Any((string s) => s == ".." || s.Contains(":")))
		{
			throw new InvalidOperationException("Unsafe path: " + rel);
		}
		string fullPath = Path.GetFullPath(Path.Combine(gameRoot, rel.Replace('/', Path.DirectorySeparatorChar)));
		string text = Path.GetFullPath(Path.Combine(gameRoot, LoaderPaths.Dir)).TrimEnd(new char[1] { Path.DirectorySeparatorChar });
		char directorySeparatorChar = Path.DirectorySeparatorChar;
		string value = text + directorySeparatorChar;
		if (!fullPath.StartsWith(value, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("Path is outside " + LoaderPaths.Dir + ": " + rel);
		}
		return fullPath;
	}

	public static List<KeyValuePair<string, string>> Read(string gameRoot)
	{
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		try
		{
			List<string> list2 = new List<string>();
			string[] array = new string[2]
			{
				ListFile(gameRoot),
				LegacyListFile(gameRoot)
			};
			foreach (string path in array)
			{
				if (File.Exists(path))
				{
					list2.AddRange(File.ReadAllLines(path));
				}
			}
			foreach (string item in list2)
			{
				string text = item.Trim();
				int num = text.IndexOf('|');
				if (num > 0)
				{
					string text2 = text.Substring(0, num).Trim().ToLowerInvariant();
					string text3 = Norm(text.Substring(num + 1));
					if (text3.Length != 0 && (!(text2 != "remove") || !(text2 != "disable") || !(text2 != "enable")))
					{
						list.Add(new KeyValuePair<string, string>(text2, text3));
					}
				}
			}
		}
		catch
		{
		}
		return list;
	}

	public static void Write(string gameRoot, List<KeyValuePair<string, string>> ops)
	{
		Directory.CreateDirectory(Dir(gameRoot));
		string path = ListFile(gameRoot);
		try
		{
			string path2 = LegacyListFile(gameRoot);
			if (File.Exists(path2))
			{
				File.Delete(path2);
			}
		}
		catch
		{
		}
		if (ops.Count == 0)
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		else
		{
			File.WriteAllLines(path, ops.Select((KeyValuePair<string, string> o) => o.Key + "|" + o.Value).ToArray());
		}
	}

	public static void Add(string gameRoot, string op, string rel)
	{
		rel = Norm(rel);
		List<KeyValuePair<string, string>> list = Read(gameRoot);
		if (op == "disable" && list.RemoveAll((KeyValuePair<string, string> o) => Same(o) && o.Key == "enable") > 0)
		{
			Write(gameRoot, list);
			return;
		}
		if (op == "enable" && list.RemoveAll((KeyValuePair<string, string> o) => Same(o) && o.Key == "disable") > 0)
		{
			Write(gameRoot, list);
			return;
		}
		if (op == "remove")
		{
			list.RemoveAll(Same);
		}
		if (!list.Any((KeyValuePair<string, string> o) => Same(o) && o.Key == op))
		{
			list.Add(new KeyValuePair<string, string>(op, rel));
		}
		Write(gameRoot, list);
		bool Same(KeyValuePair<string, string> o)
		{
			return o.Value.Equals(rel, StringComparison.OrdinalIgnoreCase);
		}
	}

	public static void Cancel(string gameRoot, string op, string rel)
	{
		rel = Norm(rel);
		List<KeyValuePair<string, string>> list = Read(gameRoot);
		list.RemoveAll((KeyValuePair<string, string> o) => o.Key == op && o.Value.Equals(rel, StringComparison.OrdinalIgnoreCase));
		Write(gameRoot, list);
	}

	public static List<string> StagedFiles(string gameRoot)
	{
		List<string> list = new List<string>();
		string[] array = new string[3] { "plugins", "patchers", "config" };
		foreach (string path in array)
		{
			string text = Path.Combine(Path.Combine(gameRoot, LoaderPaths.Dir), path);
			if (Directory.Exists(text))
			{
				list.AddRange(FilesOutsideData(gameRoot, text, "*.nmm-new"));
			}
		}
		try
		{
			string path2 = Path.Combine(Dir(gameRoot), "native");
			if (Directory.Exists(path2))
			{
				list.AddRange(Directory.GetFiles(path2, "*.nmm-new"));
			}
		}
		catch
		{
		}
		return list;
	}

	public static bool HasWork(string gameRoot)
	{
		if (Read(gameRoot).Count <= 0)
		{
			return StagedFiles(gameRoot).Count > 0;
		}
		return true;
	}

	public static int ApplyAll(string gameRoot, Action<string> log)
	{
		int num = 0;
		List<KeyValuePair<string, string>> source = Read(gameRoot);
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		foreach (KeyValuePair<string, string> item in source.Where((KeyValuePair<string, string> o) => o.Key == "remove"))
		{
			try
			{
				string text = Full(gameRoot, item.Value);
				string[] files;
				if (Directory.Exists(text))
				{
					if (!Directory.Exists(Dir(gameRoot)) || !InData(gameRoot, Path.Combine(text, "data")) || InData(gameRoot, text))
					{
						Directory.Delete(text, recursive: true);
					}
					else
					{
						files = Directory.GetFiles(text);
						for (int num2 = 0; num2 < files.Length; num2++)
						{
							File.Delete(files[num2]);
						}
						files = Directory.GetDirectories(text);
						foreach (string path in files)
						{
							if (!InData(gameRoot, path))
							{
								Directory.Delete(path, recursive: true);
							}
						}
						log("Kept the Mods menu's data folder (save backups and sign-ins).");
					}
				}
				files = new string[2]
				{
					text,
					text + ".disabled"
				};
				foreach (string path2 in files)
				{
					if (File.Exists(path2))
					{
						File.Delete(path2);
					}
				}
				log("Removed " + item.Value);
				num++;
			}
			catch (InvalidOperationException ex)
			{
				log("Dropped unsafe entry: " + ex.Message);
			}
			catch (Exception ex2)
			{
				log("Couldn't remove " + item.Value + ": " + ex2.Message);
				list.Add(item);
			}
		}
		foreach (string item2 in StagedFiles(gameRoot))
		{
			try
			{
				string text2 = item2.Substring(0, item2.Length - ".nmm-new".Length);
				if (!File.Exists(text2) && File.Exists(text2 + ".disabled"))
				{
					text2 += ".disabled";
				}
				if (File.Exists(text2))
				{
					File.Delete(text2);
				}
				File.Move(item2, text2);
				log("Updated " + Path.GetFileName(text2));
				num++;
			}
			catch (Exception ex3)
			{
				log("Couldn't update " + Path.GetFileName(item2) + ": " + ex3.Message);
			}
		}
		foreach (KeyValuePair<string, string> item3 in source.Where((KeyValuePair<string, string> o) => o.Key == "disable" || o.Key == "enable"))
		{
			try
			{
				SetEnabled(Full(gameRoot, item3.Value), item3.Key == "enable");
				log(((item3.Key == "enable") ? "Enabled " : "Disabled ") + item3.Value);
				num++;
			}
			catch (InvalidOperationException ex4)
			{
				log("Dropped unsafe entry: " + ex4.Message);
			}
			catch (Exception ex5)
			{
				log("Couldn't " + item3.Key + " " + item3.Value + ": " + ex5.Message);
				list.Add(item3);
			}
		}
		try
		{
			Write(gameRoot, list);
		}
		catch
		{
		}
		return num;
	}

	private static bool InDataOf(string modFolder, string file)
	{
		if (!Path.GetFileName(modFolder.TrimEnd(Path.DirectorySeparatorChar, '/')).Equals("NomadModManager", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string text = Path.Combine(Path.GetFullPath(modFolder), "data");
		char directorySeparatorChar = Path.DirectorySeparatorChar;
		string value = text + directorySeparatorChar;
		return Path.GetFullPath(file).StartsWith(value, StringComparison.OrdinalIgnoreCase);
	}

	public static void SetEnabled(string full, bool enabled)
	{
		IEnumerable<string> source = ((!Directory.Exists(full)) ? new string[2]
		{
			full,
			full + ".disabled"
		} : (from f in Directory.GetFiles(full, "*", SearchOption.AllDirectories)
			where !InDataOf(full, f)
			select f));
		foreach (string item in source.ToList())
		{
			if (!enabled && item.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && File.Exists(item))
			{
				if (File.Exists(item + ".disabled"))
				{
					File.Delete(item + ".disabled");
				}
				File.Move(item, item + ".disabled");
			}
			else if (enabled && item.EndsWith(".dll.disabled", StringComparison.OrdinalIgnoreCase) && File.Exists(item))
			{
				string text = item.Substring(0, item.Length - ".disabled".Length);
				if (File.Exists(text))
				{
					File.Delete(text);
				}
				File.Move(item, text);
			}
		}
	}
}
