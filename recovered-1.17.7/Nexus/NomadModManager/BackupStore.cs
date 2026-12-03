using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace NomadModManager;

internal static class BackupStore
{
	internal sealed class Entry
	{
		public string Rel;

		public string Hash;

		public string Holder;

		public long Size;

		public long Time;
	}

	internal sealed class Info
	{
		public string Dir = "";

		public string Reason = "";

		public DateTime Time;

		public long Size;

		public int Files;

		public bool Auto;

		public bool Whole;
	}

	internal sealed class Made
	{
		public string Dir;

		public int Files;

		public int Copied;

		public long Size;

		public bool Same;
	}

	public const string ListName = ".backup-files.txt";

	public const string ReasonName = ".backup-reason.txt";

	private static readonly object Gate = new object();

	private static bool OurFile(string name)
	{
		if (!name.Equals(".backup-files.txt", StringComparison.OrdinalIgnoreCase))
		{
			return name.Equals(".backup-reason.txt", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static string Name(string dir)
	{
		return Path.GetFileName(dir.TrimEnd('\\', '/'));
	}

	private static DateTime TimeOf(string dir)
	{
		string path = Path.Combine(dir, ".backup-reason.txt");
		try
		{
			return File.Exists(path) ? File.GetLastWriteTime(path) : Directory.GetCreationTime(dir);
		}
		catch
		{
			return DateTime.MinValue;
		}
	}

	private static List<string> Dirs(string backups)
	{
		if (!Directory.Exists(backups))
		{
			return new List<string>();
		}
		return Directory.GetDirectories(backups).OrderByDescending(TimeOf).ThenByDescending<string, string>((string d) => Name(d), StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private static bool Inside(string rel)
	{
		if (string.IsNullOrEmpty(rel) || rel.IndexOf(':') >= 0 || rel[0] == '/' || rel[0] == '\\')
		{
			return false;
		}
		string[] array = rel.Split('/', '\\');
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == "..")
			{
				return false;
			}
		}
		return true;
	}

	private static List<Entry> ReadList(string dir)
	{
		string path = Path.Combine(dir, ".backup-files.txt");
		if (!File.Exists(path))
		{
			return null;
		}
		List<Entry> list = new List<Entry>();
		string[] array = File.ReadAllLines(path);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(new char[1] { '\t' });
			if (array2.Length >= 5 && long.TryParse(array2[1], out var result) && long.TryParse(array2[2], out var result2) && Inside(array2[0]) && Inside(array2[4]) && array2[4].IndexOfAny(new char[2] { '/', '\\' }) < 0)
			{
				list.Add(new Entry
				{
					Rel = array2[0],
					Size = result,
					Time = result2,
					Hash = array2[3],
					Holder = array2[4]
				});
			}
		}
		return list;
	}

	private static void WriteList(string dir, List<Entry> list)
	{
		string text = Path.Combine(dir, ".backup-files.txt");
		string text2 = text + ".tmp";
		File.WriteAllLines(text2, list.Select((Entry e) => e.Rel + "\t" + e.Size + "\t" + e.Time + "\t" + e.Hash + "\t" + e.Holder).ToArray());
		if (File.Exists(text))
		{
			File.Delete(text);
		}
		File.Move(text2, text);
	}

	private static string HashOf(string file)
	{
		using FileStream inputStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(inputStream)).Replace("-", "");
	}

	private static string CopyHashed(string from, string to)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(to));
		File.Copy(from, to, overwrite: true);
		return HashOf(to);
	}

	private static List<Entry> Adopt(string dir)
	{
		string holder = Name(dir);
		string text = dir.TrimEnd('\\', '/');
		List<Entry> list = new List<Entry>();
		string[] files = Directory.GetFiles(text, "*", SearchOption.AllDirectories);
		foreach (string text2 in files)
		{
			if (!OurFile(Path.GetFileName(text2)))
			{
				try
				{
					FileInfo fileInfo = new FileInfo(text2);
					list.Add(new Entry
					{
						Rel = text2.Substring(text.Length).TrimStart('\\', '/').Replace('\\', '/'),
						Size = fileInfo.Length,
						Time = fileInfo.LastWriteTimeUtc.Ticks,
						Hash = HashOf(text2),
						Holder = holder
					});
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
		}
		WriteList(dir, list);
		return list;
	}

	private static long OwnSize(string dir, out int files)
	{
		long num = 0L;
		files = 0;
		try
		{
			string[] files2 = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
			foreach (string text in files2)
			{
				if (!OurFile(Path.GetFileName(text)))
				{
					files++;
					try
					{
						num += new FileInfo(text).Length;
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
		return num;
	}

	private static void Explain(string backups)
	{
		try
		{
			string path = Path.Combine(backups, "READ ME.txt");
			if (!File.Exists(path))
			{
				File.WriteAllText(path, "Save backups made by the Mods menu (Nomad Mod Manager).\r\n\r\nEach folder is one backup. To save room, a backup holds only the save files that had changed since the backup\r\nbefore it. The file .backup-files.txt in it lists every save file and the folder its copy is in.\r\n\r\nTo put a backup back: Mods menu > Activity > Save backups > Restore (at the main menu).\r\nTo remove backups, use the Delete buttons there. Deleting a folder here by hand can take files away from\r\nthe newer backups that share them.\r\n");
			}
		}
		catch
		{
		}
	}

	public static Made Create(string backups, List<(string Full, string Rel)> files, string reason, bool automatic, DateTime now)
	{
		lock (Gate)
		{
			Directory.CreateDirectory(backups);
			Dictionary<string, Entry> dictionary = null;
			List<string> list = Dirs(backups);
			foreach (string item in list)
			{
				List<Entry> list2 = null;
				try
				{
					list2 = ReadList(item);
				}
				catch
				{
				}
				if (list2 == null && item == list[0])
				{
					try
					{
						list2 = Adopt(item);
					}
					catch
					{
					}
				}
				if (list2 == null)
				{
					continue;
				}
				dictionary = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
				foreach (Entry item2 in list2)
				{
					dictionary[item2.Rel] = item2;
				}
				break;
			}
			Explain(backups);
			string text = now.ToString("yyyy-MM-dd_HH-mm-ss");
			string text2 = Path.Combine(backups, text + (automatic ? "_auto" : ""));
			int num = 2;
			while (Directory.Exists(text2))
			{
				text2 = Path.Combine(backups, text + "_" + num + (automatic ? "_auto" : ""));
				num++;
			}
			string holder = Name(text2);
			List<Entry> list3 = new List<Entry>();
			List<(string, Entry)> list4 = new List<(string, Entry)>();
			foreach (var (text3, text4) in files)
			{
				FileInfo fileInfo;
				try
				{
					fileInfo = new FileInfo(text3);
					if (!fileInfo.Exists)
					{
						continue;
					}
				}
				catch
				{
					continue;
				}
				Entry entry = new Entry
				{
					Rel = text4.Replace('\\', '/'),
					Size = fileInfo.Length,
					Time = fileInfo.LastWriteTimeUtc.Ticks,
					Holder = holder
				};
				Entry value = null;
				if (dictionary != null && dictionary.TryGetValue(entry.Rel, out value) && value.Size == entry.Size && File.Exists(Path.Combine(backups, value.Holder, value.Rel)))
				{
					if (value.Time == entry.Time)
					{
						entry.Hash = value.Hash;
						entry.Holder = value.Holder;
						list3.Add(entry);
						continue;
					}
					try
					{
						entry.Hash = HashOf(text3);
					}
					catch (IOException)
					{
						continue;
					}
					catch (UnauthorizedAccessException)
					{
						continue;
					}
					if (entry.Hash == value.Hash)
					{
						entry.Holder = value.Holder;
						list3.Add(entry);
						continue;
					}
				}
				list4.Add((text3, entry));
			}
			Made made = new Made
			{
				Files = list3.Count + list4.Count,
				Copied = list4.Count
			};
			if (list4.Count == 0 && dictionary != null && list3.Count == dictionary.Count)
			{
				made.Same = true;
				if (automatic)
				{
					return made;
				}
			}
			if (made.Files == 0)
			{
				return made;
			}
			Directory.CreateDirectory(text2);
			foreach (var (text5, entry2) in list4)
			{
				try
				{
					entry2.Hash = CopyHashed(text5, Path.Combine(text2, entry2.Rel));
					made.Size += entry2.Size;
					list3.Add(entry2);
				}
				catch (IOException)
				{
					made.Copied--;
					made.Files--;
				}
				catch (UnauthorizedAccessException)
				{
					made.Copied--;
					made.Files--;
				}
			}
			WriteList(text2, list3);
			File.WriteAllText(Path.Combine(text2, ".backup-reason.txt"), reason ?? "");
			made.Dir = text2;
			return made;
		}
	}

	public static List<Info> List(string backups)
	{
		List<Info> list = new List<Info>();
		try
		{
			foreach (string item in Dirs(backups))
			{
				Info info = new Info
				{
					Dir = item,
					Time = TimeOf(item),
					Auto = Name(item).EndsWith("_auto", StringComparison.OrdinalIgnoreCase)
				};
				try
				{
					string path = Path.Combine(item, ".backup-reason.txt");
					if (File.Exists(path))
					{
						info.Reason = File.ReadAllText(path).Trim();
					}
				}
				catch
				{
				}
				info.Size = OwnSize(item, out var files);
				List<Entry> list2 = null;
				try
				{
					list2 = ReadList(item);
				}
				catch
				{
				}
				info.Whole = list2 == null;
				info.Files = list2?.Count ?? files;
				list.Add(info);
			}
		}
		catch
		{
		}
		return list;
	}

	public static long TotalSize(string backups)
	{
		long num = 0L;
		try
		{
			if (Directory.Exists(backups))
			{
				string[] files = Directory.GetFiles(backups, "*", SearchOption.AllDirectories);
				foreach (string fileName in files)
				{
					try
					{
						num += new FileInfo(fileName).Length;
					}
					catch
					{
					}
				}
			}
		}
		catch
		{
		}
		return num;
	}

	public static void Remove(string backups, string dir)
	{
		lock (Gate)
		{
			if (!Directory.Exists(dir))
			{
				return;
			}
			string name = Name(dir);
			List<string> list = (from d in Dirs(backups)
				where !Name(d).Equals(name, StringComparison.OrdinalIgnoreCase)
				select d).Reverse().ToList();
			List<(string, List<Entry>, bool)> list2 = new List<(string, List<Entry>, bool)>();
			foreach (string item in list)
			{
				List<Entry> list3 = null;
				try
				{
					list3 = ReadList(item);
				}
				catch
				{
				}
				if (list3 != null)
				{
					list2.Add((item, list3, false));
				}
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			bool flag = false;
			for (int num = 0; num < list2.Count; num++)
			{
				var (text, list4, flag2) = list2[num];
				foreach (Entry item2 in list4)
				{
					if (!item2.Holder.Equals(name, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					if (!dictionary.TryGetValue(item2.Rel, out var value))
					{
						string text2 = Path.Combine(dir, item2.Rel);
						string text3 = Path.Combine(text, item2.Rel);
						try
						{
							if (File.Exists(text2))
							{
								Directory.CreateDirectory(Path.GetDirectoryName(text3));
								if (File.Exists(text3))
								{
									File.Delete(text3);
								}
								File.Move(text2, text3);
							}
							else if (!File.Exists(text3))
							{
								continue;
							}
						}
						catch
						{
							flag = true;
							continue;
						}
						value = Name(text);
						dictionary[item2.Rel] = value;
					}
					item2.Holder = value;
					flag2 = true;
				}
				if (flag2)
				{
					try
					{
						WriteList(text, list4);
					}
					catch
					{
						flag = true;
					}
				}
			}
			if (flag)
			{
				return;
			}
			try
			{
				Directory.Delete(dir, recursive: true);
			}
			catch
			{
			}
		}
	}

	public static int Prune(string backups, int keep, long maxBytes)
	{
		lock (Gate)
		{
			int num = 0;
			try
			{
				keep = Math.Max(1, keep);
				List<string> list = (from d in Dirs(backups)
					where Name(d).EndsWith("_auto", StringComparison.OrdinalIgnoreCase)
					select d).ToList();
				while (list.Count > keep)
				{
					Remove(backups, list[list.Count - 1]);
					if (Directory.Exists(list[list.Count - 1]))
					{
						break;
					}
					list.RemoveAt(list.Count - 1);
					num++;
				}
				int files;
				while (maxBytes > 0 && list.Count > 1 && list.Sum((string d) => OwnSize(d, out files)) > maxBytes)
				{
					Remove(backups, list[list.Count - 1]);
					if (!Directory.Exists(list[list.Count - 1]))
					{
						list.RemoveAt(list.Count - 1);
						num++;
						continue;
					}
					break;
				}
			}
			catch
			{
			}
			return num;
		}
	}

	public static int RemoveAutomatic(string backups)
	{
		lock (Gate)
		{
			int num = 0;
			foreach (string item in (from d in Dirs(backups)
				where Name(d).EndsWith("_auto", StringComparison.OrdinalIgnoreCase)
				select d).Reverse().ToList())
			{
				Remove(backups, item);
				if (!Directory.Exists(item))
				{
					num++;
				}
			}
			return num;
		}
	}

	public static List<(string Rel, string Copy)> Files(string backups, string dir)
	{
		List<(string, string)> list = new List<(string, string)>();
		List<Entry> list2 = ReadList(dir);
		if (list2 != null)
		{
			foreach (Entry item in list2)
			{
				list.Add((item.Rel, Path.Combine(backups, item.Holder, item.Rel)));
			}
			return list;
		}
		string[] files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
		foreach (string text in files)
		{
			if (!OurFile(Path.GetFileName(text)))
			{
				list.Add((text.Substring(dir.Length).TrimStart('\\', '/'), text));
			}
		}
		return list;
	}

	public static int Restore(string backups, string dir, string saves)
	{
		lock (Gate)
		{
			int num = 0;
			foreach (var (path, text) in Files(backups, dir))
			{
				if (File.Exists(text))
				{
					string text2 = Path.Combine(saves, path);
					Directory.CreateDirectory(Path.GetDirectoryName(text2));
					File.Copy(text, text2, overwrite: true);
					num++;
				}
			}
			return num;
		}
	}
}
