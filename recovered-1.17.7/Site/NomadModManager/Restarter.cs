using System;
using System.Diagnostics;
using System.IO;
using BepInEx;
using UnityEngine;

namespace NomadModManager;

internal static class Restarter
{
	public static void Restart()
	{
		int id = Process.GetCurrentProcess().Id;
		string text = SteamAppId();
		string text2 = ((text != null) ? ("steam://rungameid/" + text) : Paths.ExecutablePath);
		string text3 = string.Format("Wait-Process -Id {0} -ErrorAction SilentlyContinue; Start-Sleep -Seconds 2; Start-Process '{1}'", id, text2.Replace("'", "''"));
		try
		{
			Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -Command \"" + text3 + "\"")
			{
				UseShellExecute = false,
				CreateNoWindow = true
			});
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogError((object)("Couldn't set up the relaunch: " + ex.Message));
		}
		ModManagerPlugin.Log.LogMessage((object)"Restarting to apply mod changes.");
		Application.Quit();
	}

	private static string SteamAppId()
	{
		string text = Environment.GetEnvironmentVariable("SteamAppId") ?? Environment.GetEnvironmentVariable("SteamGameId");
		if (!string.IsNullOrEmpty(text) && text != "0")
		{
			return text;
		}
		try
		{
			object obj = Type.GetType("Steamworks.SteamClient, Facepunch.Steamworks.Win64")?.GetProperty("AppId")?.GetValue(null, null);
			object obj2 = obj?.GetType().GetField("Value")?.GetValue(obj);
			if (obj2 != null && obj2.ToString() != "0")
			{
				return obj2.ToString();
			}
		}
		catch
		{
		}
		try
		{
			string path = Path.Combine(Paths.GameRootPath, "steam_appid.txt");
			if (File.Exists(path))
			{
				return File.ReadAllText(path).Trim();
			}
		}
		catch
		{
		}
		return null;
	}
}
