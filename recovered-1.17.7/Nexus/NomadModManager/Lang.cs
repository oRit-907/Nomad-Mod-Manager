using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class Lang
{
	private static Dictionary<string, string> _words = new Dictionary<string, string>();

	private static readonly Dictionary<string, string> Memo = new Dictionary<string, string>();

	private static readonly Regex Digits = new Regex("\\d+");

	private static float _nextCheck;

	public static string Code { get; private set; } = "en";

	public static void Update(string setting)
	{
		if (!(Time.realtimeSinceStartup < _nextCheck))
		{
			_nextCheck = Time.realtimeSinceStartup + 5f;
			string text = (setting ?? "").Trim();
			if (text.Length == 0 || text.Equals("Game", StringComparison.OrdinalIgnoreCase))
			{
				text = GameLanguage();
			}
			text = Normalize(text);
			if (!(text == Code))
			{
				Code = text;
				Load();
			}
		}
	}

	private static string GameLanguage()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Locale selectedLocale = LocalizationSettings.SelectedLocale;
			object obj;
			if (selectedLocale == null)
			{
				obj = null;
			}
			else
			{
				LocaleIdentifier identifier = selectedLocale.Identifier;
				obj = identifier.Code;
			}
			if (obj == null)
			{
				obj = "en";
			}
			return (string)obj;
		}
		catch
		{
			return "en";
		}
	}

	private static string Normalize(string code)
	{
		code = code.ToLowerInvariant();
		if (code.StartsWith("zh"))
		{
			return "zh";
		}
		if (code.StartsWith("pt"))
		{
			return "pt";
		}
		string text = ((code.Length >= 2) ? code.Substring(0, 2) : code);
		if (!new string[11]
		{
			"de", "es", "fr", "it", "ja", "ko", "pl", "pt", "ru", "tr",
			"zh"
		}.Contains(text))
		{
			return "en";
		}
		return text;
	}

	private static void Load()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		if (Code != "en")
		{
			string[] array = new string[2]
			{
				"Lang.app." + Code + ".json",
				"Lang.menu." + Code + ".json"
			};
			foreach (string text in array)
			{
				try
				{
					using Stream stream = typeof(Lang).Assembly.GetManifestResourceStream(text);
					if (stream == null)
					{
						continue;
					}
					using StreamReader streamReader = new StreamReader(stream);
					Dictionary<string, string> dictionary2 = JsonConvert.DeserializeObject<Dictionary<string, string>>(streamReader.ReadToEnd());
					if (dictionary2 == null)
					{
						continue;
					}
					foreach (KeyValuePair<string, string> item in dictionary2)
					{
						if (!string.IsNullOrEmpty(item.Value))
						{
							dictionary[item.Key] = item.Value;
						}
					}
				}
				catch (Exception ex)
				{
					ManualLogSource log = ModManagerPlugin.Log;
					if (log != null)
					{
						log.LogDebug((object)("Translations " + text + ": " + ex.Message));
					}
				}
			}
		}
		_words = dictionary;
		Memo.Clear();
		ManualLogSource log2 = ModManagerPlugin.Log;
		if (log2 != null)
		{
			log2.LogInfo((object)((Code == "en") ? "Mods menu language: English." : $"Mods menu language: {Code} ({dictionary.Count} phrases)."));
		}
	}

	public static string T(string text)
	{
		if (string.IsNullOrEmpty(text) || _words.Count == 0)
		{
			return text;
		}
		if (Memo.TryGetValue(text, out var value))
		{
			return value;
		}
		string text2 = null;
		if (_words.TryGetValue(text, out var value2))
		{
			text2 = value2;
		}
		else if (text.IndexOfAny("0123456789".ToCharArray()) >= 0)
		{
			List<string> nums = new List<string>();
			string key = Digits.Replace(text, delegate(Match m)
			{
				nums.Add(m.Value);
				return "{" + (nums.Count - 1) + "}";
			});
			if (_words.TryGetValue(key, out var value3))
			{
				text2 = value3;
				for (int num = 0; num < nums.Count; num++)
				{
					text2 = text2.Replace("{" + num + "}", nums[num]);
				}
			}
		}
		text2 = text2 ?? text;
		if (Memo.Count > 4000)
		{
			Memo.Clear();
		}
		Memo[text] = text2;
		return text2;
	}

	public static GUIContent C(string text)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Expected O, but got Unknown
		return new GUIContent(T(text));
	}

	public static string F(string template, params object[] args)
	{
		try
		{
			return string.Format(T(template), args);
		}
		catch (FormatException)
		{
			return string.Format(template, args);
		}
	}
}
