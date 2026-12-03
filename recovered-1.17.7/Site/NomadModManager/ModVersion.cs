using System;
using System.Collections.Generic;

namespace NomadModManager;

public static class ModVersion
{
	private sealed class Parsed
	{
		public readonly List<long> Numbers = new List<long>();

		public int Letter;

		public int Stage = 5;

		public long StageNumber;
	}

	public static int Compare(string a, string b)
	{
		return TryCompare(a, b).GetValueOrDefault();
	}

	public static int? TryCompare(string a, string b)
	{
		Parsed parsed = Parse(a);
		Parsed parsed2 = Parse(b);
		if (parsed == null || parsed2 == null)
		{
			return null;
		}
		int num = Math.Max(parsed.Numbers.Count, parsed2.Numbers.Count);
		for (int i = 0; i < num; i++)
		{
			long num2 = ((i < parsed.Numbers.Count) ? parsed.Numbers[i] : 0);
			long num3 = ((i < parsed2.Numbers.Count) ? parsed2.Numbers[i] : 0);
			if (num2 != num3)
			{
				return (num2 >= num3) ? 1 : (-1);
			}
		}
		if (parsed.Letter != parsed2.Letter)
		{
			return (parsed.Letter >= parsed2.Letter) ? 1 : (-1);
		}
		if (parsed.Stage != parsed2.Stage)
		{
			return (parsed.Stage >= parsed2.Stage) ? 1 : (-1);
		}
		if (parsed.StageNumber != parsed2.StageNumber)
		{
			return (parsed.StageNumber >= parsed2.StageNumber) ? 1 : (-1);
		}
		return 0;
	}

	public static bool IsNewer(string latest, string current)
	{
		return TryCompare(latest, current).GetValueOrDefault() > 0;
	}

	public static bool Same(string a, string b)
	{
		return TryCompare(a, b) == 0;
	}

	public static string Clean(string v)
	{
		v = (v ?? "").Trim();
		if (v.StartsWith("version", StringComparison.OrdinalIgnoreCase))
		{
			v = v.Substring(7).Trim();
		}
		if (v.Length > 1 && (v[0] == 'v' || v[0] == 'V') && char.IsDigit(v[1]))
		{
			v = v.Substring(1);
		}
		return v;
	}

	private static Parsed Parse(string s)
	{
		s = Clean(s).ToLowerInvariant();
		if (s.Length == 0 || !char.IsDigit(s[0]))
		{
			return null;
		}
		Parsed parsed = new Parsed();
		int i;
		for (i = 0; i < s.Length; i++)
		{
			int num = i;
			long num2 = 0L;
			for (; i < s.Length && char.IsDigit(s[i]) && i - num < 15; i++)
			{
				num2 = num2 * 10 + (s[i] - 48);
			}
			if (i == num)
			{
				break;
			}
			parsed.Numbers.Add(num2);
			if (i + 1 >= s.Length || (s[i] != '.' && s[i] != '_' && s[i] != ',') || !char.IsDigit(s[i + 1]))
			{
				break;
			}
		}
		if (parsed.Numbers.Count == 0)
		{
			return null;
		}
		string text = s.Substring(i);
		if (text.Length > 0 && char.IsLetter(text[0]) && (text.Length == 1 || !char.IsLetter(text[1])))
		{
			parsed.Letter = text[0] - 97 + 1;
			text = text.Substring(1);
		}
		string text2 = "";
		int j;
		for (j = 0; j < text.Length && !char.IsLetter(text[j]); j++)
		{
		}
		while (j < text.Length && char.IsLetter(text[j]))
		{
			text2 += text[j++];
		}
		int num3;
		switch (text2)
		{
		case "alpha":
		case "a":
			num3 = 1;
			break;
		case "b":
		case "beta":
			num3 = 2;
			break;
		case "test":
		case "pre":
		case "wip":
		case "dev":
		case "nightly":
		case "preview":
		case "snapshot":
		case "experimental":
			num3 = 3;
			break;
		case "rc":
			num3 = 4;
			break;
		case "patch":
		case "fix":
		case "hotfix":
			num3 = 6;
			break;
		default:
			num3 = 5;
			break;
		}
		if (num3 != 5)
		{
			parsed.Stage = num3;
			long num4 = 0L;
			for (; j < text.Length && !char.IsDigit(text[j]) && !char.IsLetter(text[j]); j++)
			{
			}
			while (j < text.Length && char.IsDigit(text[j]) && num4 < 1000000)
			{
				num4 = num4 * 10 + (text[j++] - 48);
			}
			parsed.StageNumber = num4;
		}
		return parsed;
	}
}
