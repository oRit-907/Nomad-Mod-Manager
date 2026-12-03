using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NomadModManager;

internal static class ModList
{
	private const string NetMarker = "*n";

	public static List<SharedMod> Mine(ModCatalog cat)
	{
		return (from m in cat.Mods
			where !m.IsSelf && Profiles.IsOn(m)
			select new SharedMod
			{
				Id = m.NexusId,
				Version = m.Version.TrimStart('v', 'V'),
				Name = m.Name,
				Net = NetCheck.Affects(m),
				SiteId = m.SiteId,
				SiteVersionId = m.SiteVersionId
			}).OrderBy<SharedMod, string>((SharedMod m) => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static string Clean(string s, int max)
	{
		return new string((s ?? "").Where((char c) => c != '|' && c != '@').Take(max).ToArray());
	}

	public static string Encode(List<SharedMod> mods, int maxLength = int.MaxValue)
	{
		int[] array = new int[3] { 40, 20, 0 };
		foreach (int nameLen in array)
		{
			string text = "1|*n|" + string.Join("|", mods.Select(delegate(SharedMod m)
			{
				string text2 = ((m.SiteId > 0) ? ("@s" + m.SiteId + ((m.SiteVersionId > 0) ? ("." + m.SiteVersionId) : "")) : "");
				string text3 = ((nameLen > 0 || m.Id <= 0 || text2.Length > 0) ? ("@" + Clean(m.Name, Math.Max(nameLen, (m.Id <= 0) ? 20 : 0))) : "");
				return (m.Net ? "!" : "") + ((m.Id > 0) ? m.Id.ToString() : "~") + "@" + Clean(m.Version, 16) + text3 + text2;
			}).ToArray());
			if (text.Length <= maxLength || nameLen == 0)
			{
				if (text.Length > maxLength)
				{
					return text.Substring(0, maxLength);
				}
				return text;
			}
		}
		return "1|";
	}

	public static List<SharedMod> Decode(string s)
	{
		List<SharedMod> list = new List<SharedMod>();
		if (string.IsNullOrEmpty(s) || !s.StartsWith("1|"))
		{
			return null;
		}
		bool flag = false;
		string[] array = s.Substring(2).Split(new char[1] { '|' });
		foreach (string text in array)
		{
			if (text.Length == 0)
			{
				continue;
			}
			if (text == "*n")
			{
				flag = true;
				continue;
			}
			string[] array2 = text.Split(new char[1] { '@' });
			SharedMod sharedMod = new SharedMod
			{
				Version = ((array2.Length > 1) ? array2[1] : ""),
				Name = ((array2.Length > 2) ? array2[2] : "")
			};
			if (array2.Length > 3 && array2[3].StartsWith("s"))
			{
				string[] array3 = array2[3].Substring(1).Split(new char[1] { '.' });
				int.TryParse(array3[0], out sharedMod.SiteId);
				if (array3.Length > 1)
				{
					int.TryParse(array3[1], out sharedMod.SiteVersionId);
				}
			}
			string text2 = array2[0];
			if (text2.StartsWith("!"))
			{
				sharedMod.Net = true;
				text2 = text2.Substring(1);
			}
			int.TryParse(text2, out sharedMod.Id);
			if (sharedMod.Id > 0 || sharedMod.Name.Length > 0 || sharedMod.SiteId > 0)
			{
				list.Add(sharedMod);
			}
		}
		if (!flag)
		{
			foreach (SharedMod item in list)
			{
				item.Net = true;
			}
		}
		return list;
	}

	public static string ToCode(List<SharedMod> mods)
	{
		return "NMM:" + Convert.ToBase64String(Encoding.UTF8.GetBytes(Encode(mods)));
	}

	public static string ToInviteLink(List<SharedMod> mods, string joinCode, string hostName)
	{
		string text = Convert.ToBase64String(Encoding.UTF8.GetBytes(Encode(mods, 1800))).TrimEnd(new char[1] { '=' }).Replace('+', '-')
			.Replace('/', '_');
		string text2 = Community.Site + "invite?c=" + text;
		if (!string.IsNullOrEmpty(joinCode))
		{
			text2 = text2 + "&j=" + Uri.EscapeDataString(joinCode);
		}
		if (!string.IsNullOrEmpty(hostName))
		{
			text2 = text2 + "&h=" + Uri.EscapeDataString((hostName.Length > 32) ? hostName.Substring(0, 32) : hostName);
		}
		return text2;
	}

	public static List<SharedMod> FromCode(string code)
	{
		try
		{
			code = (code ?? "").Trim();
			int num = code.IndexOf("invite?c=", StringComparison.OrdinalIgnoreCase);
			string text;
			if (num >= 0)
			{
				StringBuilder stringBuilder = new StringBuilder();
				text = code.Substring(num + 9);
				foreach (char c in text)
				{
					if (!char.IsLetterOrDigit(c) && c != '-' && c != '_')
					{
						break;
					}
					stringBuilder.Append(c);
				}
				string text2 = stringBuilder.ToString().Replace('-', '+').Replace('_', '/');
				text2 = text2.PadRight(text2.Length + (4 - text2.Length % 4) % 4, '=');
				return Decode(Encoding.UTF8.GetString(Convert.FromBase64String(text2)));
			}
			int num2 = code.IndexOf("NMM:", StringComparison.Ordinal);
			if (num2 < 0)
			{
				return null;
			}
			StringBuilder stringBuilder2 = new StringBuilder();
			text = code.Substring(num2 + 4);
			foreach (char c2 in text)
			{
				if (!char.IsLetterOrDigit(c2) && c2 != '+' && c2 != '/' && c2 != '=')
				{
					break;
				}
				stringBuilder2.Append(c2);
			}
			string s = stringBuilder2.ToString();
			return Decode(Encoding.UTF8.GetString(Convert.FromBase64String(s)));
		}
		catch
		{
			return null;
		}
	}
}
