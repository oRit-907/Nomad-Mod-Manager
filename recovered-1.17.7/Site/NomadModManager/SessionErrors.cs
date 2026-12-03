using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace NomadModManager;

internal static class SessionErrors
{
	internal sealed class Entry
	{
		public string Source = "";

		public string Level = "";

		public string Text = "";

		public int Count;
	}

	private static readonly Regex Header = new Regex("^\\[(?<lvl>\\w+)\\s*:\\s*(?<src>[^\\]]*?)\\s*\\]\\s?(?<msg>.*)$");

	private static List<Entry> _cache;

	private static DateTime _time;

	private static long _size;

	public static List<Entry> Read()
	{
		try
		{
			FileInfo fileInfo = new FileInfo(StartupLog.LogPath);
			if (!fileInfo.Exists)
			{
				return new List<Entry>();
			}
			if (_cache != null && fileInfo.LastWriteTimeUtc == _time && fileInfo.Length == _size)
			{
				return _cache;
			}
			_time = fileInfo.LastWriteTimeUtc;
			_size = fileInfo.Length;
			string text;
			using (FileStream stream = new FileStream(fileInfo.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
			{
				using StreamReader streamReader = new StreamReader(stream);
				text = streamReader.ReadToEnd();
			}
			Dictionary<string, Entry> dictionary = new Dictionary<string, Entry>();
			List<Entry> list = new List<Entry>();
			string[] array = text.Replace("\r", "").Split(new char[1] { '\n' });
			foreach (string input in array)
			{
				Match match = Header.Match(input);
				if (!match.Success)
				{
					continue;
				}
				string value = match.Groups["lvl"].Value;
				if (value != "Error" && value != "Fatal" && value != "Warning")
				{
					continue;
				}
				string text2 = match.Groups["msg"].Value.Trim();
				if (text2.Length != 0 && !text2.StartsWith("Unable to start Unity log writer"))
				{
					string text3 = match.Groups["src"].Value.Trim();
					string key = value + "|" + text3 + "|" + text2;
					if (dictionary.TryGetValue(key, out var value2))
					{
						value2.Count++;
						continue;
					}
					value2 = (dictionary[key] = new Entry
					{
						Source = text3,
						Level = value,
						Text = ((text2.Length > 240) ? (text2.Substring(0, 239) + "…") : text2),
						Count = 1
					});
					list.Add(value2);
				}
			}
			return _cache = list.OrderBy((Entry e) => (e.Level == "Warning") ? 1 : 0).ToList();
		}
		catch
		{
			return _cache ?? new List<Entry>();
		}
	}
}
