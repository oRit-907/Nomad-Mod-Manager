using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using EvilCore.UI.MainMenu.Panels;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class LobbyFilter
{
	private static ConfigEntry<bool> _joinable;

	private static ConfigEntry<bool> _best;

	private static ConfigEntry<string> _mod;

	internal static JoinGamePanel Panel;

	internal static RectTransform Space;

	internal static RectTransform Viewport;

	internal static int Shown;

	internal static int Total;

	public static bool Joinable
	{
		get
		{
			Bind();
			return _joinable.Value;
		}
		set
		{
			Bind();
			_joinable.Value = value;
			Apply();
		}
	}

	public static bool Best
	{
		get
		{
			Bind();
			return _best.Value;
		}
		set
		{
			Bind();
			_best.Value = value;
			Apply();
		}
	}

	public static string Mod
	{
		get
		{
			Bind();
			return _mod.Value ?? "";
		}
		set
		{
			Bind();
			_mod.Value = value ?? "";
			Apply();
		}
	}

	private static void Bind()
	{
		if (_joinable == null)
		{
			ConfigFile config = ((BaseUnityPlugin)ModManagerPlugin.I).Config;
			_joinable = config.Bind<bool>("Lobby list", "OnlyJoinable", false, "Join game: only show games you can join with your mods.");
			_best = config.Bind<bool>("Lobby list", "BestMatchFirst", true, "Join game: games whose mods match yours best come first.");
			_mod = config.Bind<string>("Lobby list", "UsingMod", "", "Join game: only show games using this mod (its name; empty = any).");
		}
	}

	public static List<string> ModsInList()
	{
		Dictionary<string, (string Name, int N)> dictionary = new Dictionary<string, (string Name, int N)>(StringComparer.OrdinalIgnoreCase);
		foreach (LobbyEntryUI item in Entries())
		{
			if (!LobbyInfo.Seen.TryGetValue(item.LobbyId ?? "", out var value))
			{
				continue;
			}
			foreach (SharedMod item2 in value.Mods.Where((SharedMod m) => m.Name.Length > 0))
			{
				string key = ModCatalog.NameKey(item2.Name);
				dictionary[key] = (dictionary.TryGetValue(key, out var value2) ? (value2.Item1, value2.Item2 + 1) : (item2.Name, 1));
			}
		}
		return (from c in dictionary.Values
			orderby c.N descending, c.Name
			select c.Name).ToList();
	}

	private static List<LobbyEntryUI> Entries()
	{
		if ((Object)(object)Panel == (Object)null)
		{
			return new List<LobbyEntryUI>();
		}
		return Traverse.Create((object)Panel).Field("_lobbyEntries").GetValue<List<LobbyEntryUI>>()?.Where((LobbyEntryUI e) => (Object)(object)e != (Object)null).ToList() ?? new List<LobbyEntryUI>();
	}

	[HarmonyPatch(typeof(JoinGamePanel), "RenderLobbies")]
	[HarmonyPostfix]
	private static void Rendered(JoinGamePanel __instance)
	{
		Panel = __instance;
		try
		{
			MakeSpace();
			Apply();
		}
		catch (Exception ex)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogInfo((object)("Lobby filter skipped: " + ex.Message));
			}
		}
	}

	private static void MakeSpace()
	{
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Expected O, but got Unknown
		RectTransform value = Traverse.Create((object)Panel).Field("lobbyListContent").GetValue<RectTransform>();
		if (!((Object)(object)value == (Object)null))
		{
			ScrollRect componentInParent = ((Component)value).GetComponentInParent<ScrollRect>();
			Viewport = (RectTransform)(((object)((componentInParent != null) ? componentInParent.viewport : null)) ?? ((object)(((Transform)value).parent as RectTransform)));
			if ((Object)(object)Space != (Object)null && (Object)(object)((Transform)Space).parent == (Object)(object)value)
			{
				((Transform)Space).SetSiblingIndex(0);
				return;
			}
			if ((Object)(object)((Component)value).GetComponent<VerticalLayoutGroup>() == (Object)null)
			{
				Space = null;
				return;
			}
			GameObject val = new GameObject("NMM_LobbyFilterSpace", new Type[2]
			{
				typeof(RectTransform),
				typeof(LayoutElement)
			});
			val.transform.SetParent((Transform)(object)value, false);
			LayoutElement component = val.GetComponent<LayoutElement>();
			float minHeight = (component.preferredHeight = 56f);
			component.minHeight = minHeight;
			component.flexibleHeight = 0f;
			Space = (RectTransform)val.transform;
			((Transform)Space).SetSiblingIndex(0);
		}
	}

	public static void Apply()
	{
		if ((Object)(object)Panel == (Object)null || !(bool)((Object)(object)Panel))
		{
			return;
		}
		ModCatalog modCatalog = ModManagerPlugin.I?.Catalog;
		if (modCatalog == null)
		{
			return;
		}
		List<SharedMod> mine = LobbyMods.Mine(modCatalog);
		string mod = Mod;
		List<(LobbyEntryUI Row, float Score, int Order)> list = new List<(LobbyEntryUI Row, float Score, int Order)>();
		List<LobbyEntryUI> list2 = Entries();
		for (int i = 0; i < list2.Count; i++)
		{
			LobbyEntryUI val = list2[i];
			LobbyInfo.Seen.TryGetValue(val.LobbyId ?? "", out var value);
			bool flag = value?.CanJoin(mine) ?? true;
			bool active = (mod.Length == 0 || (value != null && value.Mods.Any((SharedMod m) => ModCatalog.NameKey(m.Name) == ModCatalog.NameKey(mod)))) && (!Joinable || flag);
			((Component)val).gameObject.SetActive(active);
			float item = ((value == null) ? 1f : ((!flag) ? (2f + (float)value.MissingRequired(mine).Count) : (value.DiffWith(mine).CanPlay ? 0f : 1f)));
			list.Add((val, item, i));
		}
		Total = list.Count;
		Shown = list.Count<(LobbyEntryUI, float, int)>(((LobbyEntryUI Row, float Score, int Order) r) => ((Component)r.Row).gameObject.activeSelf);
		List<(LobbyEntryUI, float, int)> list3 = (Best ? (from r in list
			orderby r.Score, r.Order
			select r).ToList() : list.OrderBy<(LobbyEntryUI, float, int), int>(((LobbyEntryUI Row, float Score, int Order) r) => r.Order).ToList());
		int num;
		if ((Object)(object)Space != (Object)null)
		{
			Transform parent = ((Transform)Space).parent;
			LobbyEntryUI item2 = list3.FirstOrDefault().Item1;
			if ((Object)(object)parent == (Object)(object)((item2 != null) ? ((Component)item2).transform.parent : null))
			{
				num = 1;
				goto IL_0258;
			}
		}
		num = 0;
		goto IL_0258;
		IL_0258:
		int num2 = num;
		for (int num3 = 0; num3 < list3.Count; num3++)
		{
			((Component)list3[num3].Item1).transform.SetSiblingIndex(num2 + num3);
		}
		TextMeshProUGUI value2 = Traverse.Create((object)Panel).Field("statusText").GetValue<TextMeshProUGUI>();
		if ((Object)(object)value2 != (Object)null && Total > 0 && (Joinable || mod.Length > 0))
		{
			((TMP_Text)value2).text = ((Shown == 0) ? "No games match your mods filter." : $"{Shown} of {Total} games shown (mods filter)");
		}
	}

	public static Rect? BarRect(float height)
	{
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)Panel == (Object)null || !(bool)((Object)(object)Panel) || !((Behaviour)Panel).isActiveAndEnabled)
		{
			return null;
		}
		if ((Object)(object)Space != (Object)null && ((Component)Space).gameObject.activeInHierarchy)
		{
			Rect val = ScreenRect(Space);
			Rect val2 = (((Object)(object)Viewport != (Object)null) ? ScreenRect(Viewport) : val);
			if (val.y < val2.y - 2f || val.yMax > val2.yMax + 2f)
			{
				return null;
			}
			return new Rect(val.x + 8f, val.center.y - height / 2f, val.width - 16f, height);
		}
		if ((Object)(object)Viewport == (Object)null)
		{
			return null;
		}
		Rect val3 = ScreenRect(Viewport);
		return new Rect(val3.x, val3.y - height - 6f, val3.width, height);
	}

	private static Rect ScreenRect(RectTransform rt)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] array = (Vector3[])(object)new Vector3[4];
		rt.GetWorldCorners(array);
		Canvas componentInParent = ((Component)rt).GetComponentInParent<Canvas>();
		Canvas val = ((componentInParent != null) ? componentInParent.rootCanvas : null);
		Camera obj = (((Object)(object)val == (Object)null || (int)val.renderMode == 0) ? null : val.worldCamera);
		Vector2 val2 = RectTransformUtility.WorldToScreenPoint(obj, array[0]);
		Vector2 val3 = RectTransformUtility.WorldToScreenPoint(obj, array[2]);
		return new Rect(Mathf.Min(val2.x, val3.x), (float)Screen.height - Mathf.Max(val2.y, val3.y), Mathf.Abs(val3.x - val2.x), Mathf.Abs(val3.y - val2.y));
	}
}
