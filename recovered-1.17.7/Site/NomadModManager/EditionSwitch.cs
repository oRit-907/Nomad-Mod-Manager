using System;
using System.IO;
using BepInEx;

namespace NomadModManager;

internal static class EditionSwitch
{
	public static string Notice { get; private set; } = "";

	private static string FilePath => Path.Combine(Pending.Dir(Paths.GameRootPath), "edition.txt");

	public static void Check()
	{
		string text = "website";
		try
		{
			string text2 = (File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : "");
			if (text2.Length > 0 && text2 != text)
			{
				Notice = "Switched to the website edition of the Mods menu: your mods, profiles, settings and save backups are all here, and your website subscriptions and account work again.";
				Activity.Add("Switched to the website edition of the Mods menu");
				ModManagerPlugin.Log.LogMessage((object)Notice);
			}
			if (text2 != text)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
				File.WriteAllText(FilePath, text);
			}
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogDebug((object)("Edition check: " + ex.Message));
		}
	}

	public static string Take()
	{
		string notice = Notice;
		Notice = "";
		return notice;
	}
}
