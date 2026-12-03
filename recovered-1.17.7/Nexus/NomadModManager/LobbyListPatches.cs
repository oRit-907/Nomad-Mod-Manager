using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Logging;
using Epic.OnlineServices.Lobby;
using EvilCore.Networking;
using EvilCore.Popups;
using EvilCore.UI.MainMenu.Panels;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using Attribute = Epic.OnlineServices.Lobby.Attribute;

namespace NomadModManager;

internal static class LobbyListPatches
{
	private static readonly HashSet<string> JoinAnyway = new HashSet<string>();

	[HarmonyPatch(typeof(EOSLobbyManager), "ParseLobbyDetails")]
	[HarmonyPostfix]
	private static void Parsed(LobbyDetails details, LobbySearchResult __result)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!string.IsNullOrEmpty(__result.LobbyId))
			{
				LobbyInfo lobbyInfo = LobbyInfo.FromDetails(details, __result.LobbyId);
				if (lobbyInfo != null)
				{
					LobbyInfo.Seen[__result.LobbyId] = lobbyInfo;
				}
				else
				{
					LobbyInfo.Seen.Remove(__result.LobbyId);
				}
			}
		}
		catch
		{
		}
	}

	[HarmonyPatch(typeof(LobbyEntryUI), "Setup")]
	[HarmonyPostfix]
	private static void Row(LobbyEntryUI __instance, LobbySearchResult lobby)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (LobbyInfo.Seen.TryGetValue(lobby.LobbyId ?? "", out var value))
			{
				TextMeshProUGUI value2 = Traverse.Create((object)__instance).Field("lobbyNameText").GetValue<TextMeshProUGUI>();
				if (!((Object)(object)value2 == (Object)null))
				{
					var (text, text2) = Badge(value);
					((TMP_Text)value2).text = lobby.LobbyName + "  <size=75%><color=" + text2 + ">" + text + "</color></size>";
				}
			}
		}
		catch
		{
		}
	}

	public static (string Text, string Color) Badge(LobbyInfo info)
	{
		ModCatalog modCatalog = ModManagerPlugin.I?.Catalog;
		if (modCatalog == null)
		{
			return (Text: "Modded", Color: "#C9B79C");
		}
		List<SharedMod> mine = LobbyMods.Mine(modCatalog);
		int count = info.MissingRequired(mine).Count;
		if (count > 0)
		{
			return (Text: string.Format("Needs {0} mod{1}", count, (count == 1) ? "" : "s"), Color: "#E5735B");
		}
		int count2 = info.MissingOptional(mine).Count;
		int num = info.DiffWith(mine).YouHaveNet.Count();
		string text = ((info.Mods.Count == 0) ? "Mods menu, no game-changing mods" : "Mods OK");
		if (count2 > 0)
		{
			text += $" · {count2} optional";
		}
		if (num > 0)
		{
			text += $" · {num} of yours paused";
		}
		return (Text: text, Color: "#7CC87C");
	}

	[HarmonyPatch(typeof(JoinGamePanel), "ProceedToJoin")]
	[HarmonyPrefix]
	private static bool BeforeJoin(JoinGamePanel __instance, LobbySearchResult lobby)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			string id = lobby.LobbyId ?? "";
			if (JoinAnyway.Remove(id))
			{
				return true;
			}
			if (!LobbyInfo.Seen.TryGetValue(id, out var info))
			{
				return true;
			}
			ModCatalog modCatalog = ModManagerPlugin.I?.Catalog;
			if (modCatalog == null)
			{
				return true;
			}
			List<SharedMod> mine = LobbyMods.Mine(modCatalog);
			List<SharedMod> list = info.MissingRequired(mine);
			ModDiff modDiff = info.DiffWith(mine);
			if (list.Count == 0)
			{
				return true;
			}
			IPopupService value = Traverse.Create((object)__instance).Field("_popupService").GetValue<IPopupService>();
			if (value == null)
			{
				return true;
			}
			StringBuilder stringBuilder = new StringBuilder();
			if (list.Count > 0)
			{
				stringBuilder.Append("The host needs every player to have: " + Names(list) + ".\n");
			}
			List<SharedMod> list2 = info.MissingOptional(mine);
			if (list2.Count > 0)
			{
				stringBuilder.Append("Optional (you can join without them): " + Names(list2) + ".\n");
			}
			if (modDiff.VersionsNet.Any())
			{
				stringBuilder.Append("On another version: " + string.Join(", ", modDiff.VersionsNet.Select(((SharedMod Mine, SharedMod Theirs) v) => v.Theirs.Name + " (host v" + v.Theirs.Version + ", you v" + v.Mine.Version + ")").ToArray()) + ".\n");
			}
			if (modDiff.YouHaveNet.Any())
			{
				stringBuilder.Append("The host doesn't have: " + Names(modDiff.YouHaveNet) + " (their multiplayer parts are paused while you're in this game).\n");
			}
			stringBuilder.Append("\nJoining like this can fail or drop you. Match host gets you the same multiplayer mods (your own setup is saved, so you can go back after).");
			value.Show(PopupRequest.Create().TitleLiteral((list.Count > 0) ? "This game needs other mods" : "Your mods don't match the host's").BodyLiteral(stringBuilder.ToString())
				.ButtonLiteral("Match host", (PopupButtonRole)0, (Action)delegate
				{
					ModManagerPlugin.I?.Menu?.OpenMatch(info, lobby.LobbyName);
				})
				.ButtonLiteral("Join anyway", (PopupButtonRole)1, (Action)delegate
				{
					//IL_003b: Unknown result type (might be due to invalid IL or missing references)
					JoinAnyway.Add(id);
					AccessTools.Method(typeof(JoinGamePanel), "ProceedToJoin", (Type[])null, (Type[])null)?.Invoke(__instance, new object[1] { lobby });
				})
				.Button((PopupButtonRole)3, (Action)null)
				.WithTone((PopupTone)1));
			return false;
		}
		catch (Exception ex)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("Lobby mod check skipped: " + ex.Message));
			}
			return true;
		}
	}

	private static string Names(IEnumerable<SharedMod> mods)
	{
		return string.Join(", ", mods.Select((SharedMod m) => (m.Name.Length <= 0) ? ("mod #" + m.Id) : m.Name).ToArray());
	}
}
