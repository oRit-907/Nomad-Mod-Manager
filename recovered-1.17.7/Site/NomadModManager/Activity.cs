using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;

namespace NomadModManager;

internal static class Activity
{
	private static List<(DateTime Time, string Text)> _cache;

	private static string FilePath => Path.Combine(Pending.Dir(Paths.GameRootPath), "activity.log");

	public static void Add(string text)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text.Replace("\n", " ") + "\r\n");
			_cache = null;
			if (new FileInfo(FilePath).Length > 120000)
			{
				string[] array = File.ReadAllLines(FilePath);
				File.WriteAllLines(FilePath, array.Skip(Math.Max(0, array.Length - 300)).ToArray());
			}
		}
		catch
		{
		}
	}

	public static List<(DateTime Time, string Text)> Recent(int max = 200)
	{
		if (_cache != null)
		{
			return _cache;
		}
		List<(DateTime, string)> list = new List<(DateTime, string)>();
		try
		{
			if (File.Exists(FilePath))
			{
				string[] array = File.ReadAllLines(FilePath);
				foreach (string text in array)
				{
					if (text.Length >= 21 && DateTime.TryParse(text.Substring(0, 19), out var result))
					{
						list.Add((result, text.Substring(21)));
					}
				}
			}
		}
		catch
		{
		}
		list.Reverse();
		return _cache = list.Take(max).ToList();
	}
}
