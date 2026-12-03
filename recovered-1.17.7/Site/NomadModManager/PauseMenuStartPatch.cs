using System;
using EvilCore.UI.GameMenu.Panels;
using HarmonyLib;

namespace NomadModManager;

[HarmonyPatch(typeof(GameMenuRootPanel), "Start")]
internal static class PauseMenuStartPatch
{
	private static void Postfix(GameMenuRootPanel __instance)
	{
		ModManagerPlugin.I.PauseMenu = __instance;
		try
		{
			PauseButton.Add(__instance);
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogError((object)("Couldn't add the Mods button to the pause menu: " + ex));
		}
	}
}
