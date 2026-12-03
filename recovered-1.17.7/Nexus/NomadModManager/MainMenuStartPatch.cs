using System;
using EvilCore.UI.MainMenu.Panels;
using HarmonyLib;

namespace NomadModManager;

[HarmonyPatch(typeof(MainMenuPanel), "Start")]
internal static class MainMenuStartPatch
{
	private static void Postfix(MainMenuPanel __instance)
	{
		ModManagerPlugin.I.MainMenu = __instance;
		try
		{
			MenuButton.Add(__instance);
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogError((object)("Couldn't add the Mods button: " + ex));
		}
	}
}
