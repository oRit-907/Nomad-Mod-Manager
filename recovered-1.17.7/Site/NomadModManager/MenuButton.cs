using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using EvilCore.UI.MainMenu.Panels;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class MenuButton
{
	private const string ObjectName = "NomadModManager_ModsButton";

	private static TMP_Text _label;

	private static string _base = "Mods";

	private static string _shown;

	private static readonly List<(RectTransform Rt, Vector3 Original, Vector3 Target)> Moved = new List<(RectTransform, Vector3, Vector3)>();

	internal static TMP_Text PauseLabel;

	private static string _pauseShown;

	public static void Add(MainMenuPanel panel)
	{
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Expected O, but got Unknown
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Expected O, but got Unknown
		Button val = Traverse.Create((object)panel).Field("settingsButton").GetValue<Button>() ?? Traverse.Create((object)panel).Field("quitButton").GetValue<Button>();
		if ((Object)(object)val == (Object)null)
		{
			ModManagerPlugin.Log.LogWarning((object)"Main menu has no Settings button to copy.");
			return;
		}
		Transform parent = ((Component)val).transform.parent;
		if (!((Object)(object)parent.Find("NomadModManager_ModsButton") != (Object)null))
		{
			GameObject val2 = Object.Instantiate<GameObject>(((Component)val).gameObject, parent, false);
			((Object)val2).name = "NomadModManager_ModsButton";
			val2.transform.SetSiblingIndex(((Component)val).transform.GetSiblingIndex());
			_label = Relabel(val2, val);
			TMP_Text componentInChildren = ((Component)val).GetComponentInChildren<TMP_Text>(true);
			string text = ((componentInChildren != null) ? componentInChildren.text : null) ?? "";
			_base = ((text.Length > 0 && text == text.ToUpperInvariant()) ? "MODS" : "Mods");
			_shown = null;
			UpdateBadge(ModManagerPlugin.I.Catalog);
			val2.SetActive(false);
			((MonoBehaviour)ModManagerPlugin.I).StartCoroutine(MakeRoomLater(panel, val, val2));
			Button component = val2.GetComponent<Button>();
			component.onClick = new Button.ButtonClickedEvent();
			((UnityEvent)component.onClick).AddListener((UnityAction)delegate
			{
				ModManagerPlugin.I.Menu.Open((Component)(object)panel);
			});
			((Selectable)component).interactable = true;
			LinkNavigation(component, val, below: false);
			ModManagerPlugin.Log.LogInfo((object)"Added the Mods button to the main menu.");
		}
	}

	internal static TMP_Text Relabel(GameObject go, Button source)
	{
		MonoBehaviour[] componentsInChildren = go.GetComponentsInChildren<MonoBehaviour>(true);
		foreach (MonoBehaviour val in componentsInChildren)
		{
			if ((Object)(object)val != (Object)null && ((object)val).GetType().Name.IndexOf("Localiz", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				Object.DestroyImmediate((Object)(object)val);
			}
		}
		TMP_Text componentInChildren = go.GetComponentInChildren<TMP_Text>(true);
		TMP_Text componentInChildren2 = ((Component)source).GetComponentInChildren<TMP_Text>(true);
		string text = ((componentInChildren2 != null) ? componentInChildren2.text : null) ?? "";
		if ((Object)(object)componentInChildren != (Object)null)
		{
			componentInChildren.text = ((text.Length > 0 && text == text.ToUpperInvariant()) ? "MODS" : "Mods");
		}
		return componentInChildren;
	}

	internal static void LinkNavigation(Button mods, Button source, bool below)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Invalid comparison between Unknown and I4
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Invalid comparison between Unknown and I4
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Invalid comparison between Unknown and I4
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		Navigation navigation = ((Selectable)source).navigation;
		if ((int)navigation.mode != 4)
		{
			return;
		}
		Navigation navigation2 = navigation;
		if (below)
		{
			Selectable selectOnDown = navigation.selectOnDown;
			navigation2.selectOnUp = (Selectable)(object)source;
			navigation2.selectOnDown = selectOnDown;
			navigation.selectOnDown = (Selectable)(object)mods;
			((Selectable)source).navigation = navigation;
			if ((Object)(object)selectOnDown != (Object)null)
			{
				Navigation navigation3 = selectOnDown.navigation;
				if ((int)navigation3.mode == 4)
				{
					navigation3.selectOnUp = (Selectable)(object)mods;
					selectOnDown.navigation = navigation3;
				}
			}
		}
		else
		{
			Selectable val = (navigation2.selectOnUp = navigation.selectOnUp);
			navigation2.selectOnDown = (Selectable)(object)source;
			navigation.selectOnUp = (Selectable)(object)mods;
			((Selectable)source).navigation = navigation;
			if ((Object)(object)val != (Object)null)
			{
				Navigation navigation4 = val.navigation;
				if ((int)navigation4.mode == 4)
				{
					navigation4.selectOnDown = (Selectable)(object)mods;
					val.navigation = navigation4;
				}
			}
		}
		((Selectable)mods).navigation = navigation2;
	}

	private static IEnumerator MakeRoomLater(MainMenuPanel panel, Button settings, GameObject mods)
	{
		for (int i = 0; i < 3; i++)
		{
			yield return null;
		}
		yield return (object)new WaitForEndOfFrame();
		if (!((Object)(object)panel == (Object)null) && !((Object)(object)mods == (Object)null))
		{
			try
			{
				Canvas.ForceUpdateCanvases();
				MakeRoom(panel, settings, mods);
			}
			catch (Exception ex)
			{
				ModManagerPlugin.Log.LogError((object)("Couldn't make room for the Mods button: " + ex));
			}
			mods.SetActive(true);
		}
	}

	private static void MakeRoom(MainMenuPanel panel, Button settings, GameObject mods)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected O, but got Unknown
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Expected O, but got Unknown
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Expected O, but got Unknown
		//IL_0362: Unknown result type (might be due to invalid IL or missing references)
		//IL_0367: Unknown result type (might be due to invalid IL or missing references)
		//IL_0371: Unknown result type (might be due to invalid IL or missing references)
		//IL_038f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0395: Unknown result type (might be due to invalid IL or missing references)
		//IL_0462: Unknown result type (might be due to invalid IL or missing references)
		//IL_0467: Unknown result type (might be due to invalid IL or missing references)
		//IL_046d: Unknown result type (might be due to invalid IL or missing references)
		//IL_047e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0483: Unknown result type (might be due to invalid IL or missing references)
		//IL_0494: Unknown result type (might be due to invalid IL or missing references)
		//IL_0498: Unknown result type (might be due to invalid IL or missing references)
		Moved.Clear();
		Transform parent = ((Component)settings).transform.parent;
		if ((Object)(object)((Component)parent).GetComponent<LayoutGroup>() != (Object)null)
		{
			return;
		}
		RectTransform val = (RectTransform)((Component)settings).transform;
		float setY = CenterY(val);
		Traverse tr = Traverse.Create((object)panel);
		List<Button> known = (from f in new string[7] { "singlePlayerButton", "multiplayerButton", "joinButton", "loadGameButton", "settingsButton", "reportProblemButton", "quitButton" }
			select tr.Field(f).GetValue<Button>() into b
			where (Object)(object)b != (Object)null
			select b).ToList();
		float leftEdge = float.MaxValue;
		float rightEdge = float.MinValue;
		foreach (Button item2 in known)
		{
			Vector3[] array = Corners((RectTransform)((Component)item2).transform);
			leftEdge = Mathf.Min(leftEdge, array[0].x);
			rightEdge = Mathf.Max(rightEdge, array[2].x);
		}
		IEnumerable<Button> second = (from b in ((Component)panel).GetComponentsInChildren<Button>(false)
			where !known.Contains(b) && (Object)(object)((Component)b).gameObject != (Object)(object)mods
			select b).Where(delegate(Button b)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Expected O, but got Unknown
			Vector3[] array2 = Corners((RectTransform)((Component)b).transform);
			return array2[2].x > leftEdge && array2[0].x < rightEdge;
		});
		foreach (Button item3 in known.Concat(second))
		{
			RectTransform val2 = (RectTransform)((Component)item3).transform;
			ManualLogSource log = ModManagerPlugin.Log;
			object[] obj = new object[5]
			{
				((Object)item3).name,
				CenterY(val2),
				null,
				null,
				null
			};
			Transform parent2 = ((Transform)val2).parent;
			obj[2] = ((parent2 != null) ? ((Object)parent2).name : null);
			Transform parent3 = ((Transform)val2).parent;
			obj[3] = (((Object)(object)((parent3 != null) ? ((Component)parent3).GetComponent<LayoutGroup>() : null) != (Object)null) ? " (layout)" : "");
			obj[4] = ((Component)item3).gameObject.activeInHierarchy;
			log.LogInfo((object)string.Format("  menu item {0}: y {1:0}, parent {2}{3}, active {4}", obj));
		}
		List<RectTransform> source = (from b in known.Concat(second)
			where (Object)(object)b != (Object)(object)settings && (Object)(object)((Component)b).gameObject != (Object)(object)mods
			select b).Select((Func<Button, RectTransform>)((Button b) => (RectTransform)((Component)b).transform)).ToList();
		RectTransform val3 = source.Where((RectTransform rt) => CenterY(rt) > setY + 1f).OrderBy(CenterY).FirstOrDefault();
		RectTransform val4 = source.Where((RectTransform rt) => CenterY(rt) < setY - 1f).OrderByDescending(CenterY).FirstOrDefault();
		float num;
		if ((Object)(object)val3 != (Object)null)
		{
			num = CenterY(val3) - setY;
		}
		else if ((Object)(object)val4 != (Object)null)
		{
			num = setY - CenterY(val4);
		}
		else
		{
			Rect rect = val.rect;
			num = rect.height * ((Transform)val).lossyScale.y * 1.1f;
		}
		((Transform)(RectTransform)mods.transform).position = ((Transform)val).position;
		List<RectTransform> list = new List<RectTransform>();
		foreach (RectTransform item4 in source.Where((RectTransform rt) => CenterY(rt) < setY - 1f).Concat((IEnumerable<RectTransform>)(object)new RectTransform[1] { val }))
		{
			RectTransform item;
			Transform parent4 = ((Transform)(item = item4)).parent;
			RectTransform val5 = (RectTransform)(object)((parent4 is RectTransform) ? parent4 : null);
			if ((Object)(object)val5 != (Object)null && (Object)(object)val5 != (Object)(object)parent && (Object)(object)((Component)val5).GetComponent<LayoutGroup>() != (Object)null)
			{
				item = val5;
			}
			if (!list.Contains(item))
			{
				list.Add(item);
			}
		}
		foreach (RectTransform item5 in list)
		{
			Vector3 localPosition = ((Transform)item5).localPosition;
			((Transform)item5).position = ((Transform)item5).position - new Vector3(0f, num, 0f);
			Moved.Add((item5, localPosition, ((Transform)item5).localPosition));
		}
		ModManagerPlugin.Log.LogInfo((object)$"Made room for Mods: moved {list.Count} item(s) down {num:0} px.");
	}

	private static Vector3[] Corners(RectTransform rt)
	{
		Vector3[] array = (Vector3[])(object)new Vector3[4];
		rt.GetWorldCorners(array);
		return array;
	}

	private static float CenterY(RectTransform rt)
	{
		Vector3[] array = Corners(rt);
		return (array[0].y + array[1].y) / 2f;
	}

	public static void KeepLayout()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		foreach (var (val, val2, localPosition) in Moved)
		{
			if ((Object)(object)val != (Object)null)
			{
				Vector3 val3 = ((Transform)val).localPosition - val2;
				if (val3.sqrMagnitude < 0.01f)
				{
					((Transform)val).localPosition = localPosition;
				}
			}
		}
	}

	public static void UpdateBadge(ModCatalog catalog, bool force = false)
	{
		int updateCount = catalog.UpdateCount;
		string text = ((updateCount > 0) ? $"{_base} ({updateCount})" : _base);
		if ((Object)(object)PauseLabel != (Object)null && (force || text != _pauseShown))
		{
			string text2 = PauseLabel.text ?? "";
			bool flag = text2.Length > 0 && text2 == text2.ToUpperInvariant();
			PauseLabel.text = (flag ? text.ToUpperInvariant() : text);
			_pauseShown = text;
		}
		if (!((Object)(object)_label == (Object)null) && !(text == _shown))
		{
			_label.text = text;
			_shown = text;
		}
	}
}
