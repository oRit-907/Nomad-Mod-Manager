using System;
using System.Collections.Generic;
using System.IO;

namespace NomadModManager;

internal sealed class ModEntry
{
	public string Rel = "";

	public string Full = "";

	public bool IsFolder;

	public string Name = "";

	public string Version = "";

	public string Author = "";

	public string Summary = "";

	public string Category = "Miscellaneous";

	public ModState State;

	public string Note = "";

	public bool UpdateStaged;

	public bool InUse;

	public bool LiveLater;

	public bool IsSelf;

	public int NexusId;

	public string NexusVersion = "";

	public int SiteId;

	public int SiteVersionId;

	public int SiteLatestId;

	public string SiteInstalledVersion = "";

	public string UpdateFrom = "Nexus";

	public string SiteLatest = "";

	public string NexusLatest = "";

	public int AltSiteId;

	public bool UpdateFromOther;

	private bool _updateAvailable;

	private static readonly string[] HiddenAuthorsBuiltIn = new string[1] { "changeYYL" };

	public readonly List<string> Dlls = new List<string>();

	public readonly List<string> OffDlls = new List<string>();

	public readonly List<string> Guids = new List<string>();

	public bool UpdateAvailable
	{
		get
		{
			if (_updateAvailable)
			{
				return !IsLoader;
			}
			return false;
		}
		set
		{
			_updateAvailable = value;
		}
	}

	public bool IsLoader
	{
		get
		{
			if (!IsLoaderName(Name) && !IsLoaderName(Path.GetFileName(Full)))
			{
				return NexusId == 7;
			}
			return true;
		}
	}

	public bool CanRestartFix
	{
		get
		{
			if (!LiveLater)
			{
				if (State != ModState.NeedsRestart && State != ModState.WillDisable && State != ModState.WillEnable && State != ModState.WillRemove && State != ModState.Failed)
				{
					return UpdateStaged;
				}
				return true;
			}
			return false;
		}
	}

	public static bool IsLoaderName(string n)
	{
		n = (n ?? "").Replace(" ", "").Replace("_", "").Replace("-", "")
			.Replace(".", "");
		if (!n.StartsWith("BepInEx", StringComparison.OrdinalIgnoreCase) && !n.StartsWith("IgniteLoader", StringComparison.OrdinalIgnoreCase) && n.IndexOf("UnityCompat", StringComparison.OrdinalIgnoreCase) < 0 && !n.Equals("BepInExPack", StringComparison.OrdinalIgnoreCase))
		{
			return n.IndexOf("BepInExPack", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return true;
	}

	public static bool IsHiddenAuthor(string author)
	{
		author = (author ?? "").Trim();
		if (author.Length == 0)
		{
			return false;
		}
		string[] hiddenAuthorsBuiltIn = HiddenAuthorsBuiltIn;
		for (int i = 0; i < hiddenAuthorsBuiltIn.Length; i++)
		{
			if (string.Equals(hiddenAuthorsBuiltIn[i], author, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		hiddenAuthorsBuiltIn = (ModManagerPlugin.I?.HiddenAuthors?.Value ?? "").Split(',', ';');
		foreach (string text in hiddenAuthorsBuiltIn)
		{
			if (text.Trim().Length > 0 && string.Equals(text.Trim(), author, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	public static bool HiddenFromBrowse(string name, string author)
	{
		if (!IsBepInExPackName(name))
		{
			return IsHiddenAuthor(author);
		}
		return true;
	}

	public static bool IsBepInExPackName(string n)
	{
		n = (n ?? "").Replace(" ", "").Replace("_", "").Replace("-", "")
			.Replace(".", "");
		if (n.IndexOf("BepInExPack", StringComparison.OrdinalIgnoreCase) < 0 && !n.StartsWith("BepInEx", StringComparison.OrdinalIgnoreCase))
		{
			return n.StartsWith("IgniteLoader", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
