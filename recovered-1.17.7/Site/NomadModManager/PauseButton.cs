using System;
using System.Collections.Generic;
using System.Linq;
using EvilCore.UI.GameMenu.Panels;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class PauseButton
{
	private const string ObjectName = "NomadModManager_PauseModsButton";

	private static readonly List<(RectTransform Rt, Vector3 Original, Vector3 Target)> Moved = new List<(RectTransform, Vector3, Vector3)>();

	private static Vector3 Center(RectTransform rt)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] array = (Vector3[])(object)new Vector3[4];
		rt.GetWorldCorners(array);
		return (array[0] + array[2]) / 2f;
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

	public static void Add(GameMenuRootPanel panel)
	{
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Expected O, but got Unknown
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Expected O, but got Unknown
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Expected O, but got Unknown
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Expected O, but got Unknown
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		Button val = Traverse.Create((object)panel).Field("settingsButton").GetValue<Button>() ?? Traverse.Create((object)panel).Field("resumeButton").GetValue<Button>();
		if ((Object)(object)val == (Object)null)
		{
			ModManagerPlugin.Log.LogWarning((object)"Pause menu has no Settings button to copy.");
			return;
		}
		Transform parent = ((Component)val).transform.parent;
		if ((Object)(object)parent.Find("NomadModManager_PauseModsButton") != (Object)null)
		{
			return;
		}
		GameObject val2 = Object.Instantiate<GameObject>(((Component)val).gameObject, parent, false);
		((Object)val2).name = "NomadModManager_PauseModsButton";
		val2.transform.SetSiblingIndex(((Component)val).transform.GetSiblingIndex() + 1);
		MenuButton.PauseLabel = MenuButton.Relabel(val2, val);
		MenuButton.UpdateBadge(ModManagerPlugin.I.Catalog, force: true);
		Button button = val2.GetComponent<Button>();
		button.onClick = new Button.ButtonClickedEvent();
		((UnityEvent)button.onClick).AddListener((UnityAction)delegate
		{
			ModManagerPlugin.I.Menu.OpenFromPause((Component)(object)panel);
		});
		((Selectable)button).interactable = true;
		MenuButton.LinkNavigation(button, val, below: true);
		if ((Object)(object)((Component)parent).GetComponent<LayoutGroup>() == (Object)null)
		{
			Canvas.ForceUpdateCanvases();
			RectTransform val3 = (RectTransform)((Component)val).transform;
			float cx = Center(val3).x;
			float tol = 60f * Mathf.Max(0.5f, ((Transform)val3).lossyScale.x);
			List<RectTransform> list = (from rt in (from x in ((Component)panel).GetComponentsInChildren<Button>(true)
					where (Object)(object)x != (Object)(object)button && ((Component)x).gameObject.activeInHierarchy && Mathf.Abs(Center((RectTransform)((Component)x).transform).x - cx) < tol
					select x).Select((Func<Button, RectTransform>)((Button x) => (RectTransform)((Component)x).transform))
				orderby Center(rt).y descending
				select rt).ToList();
			int num = list.IndexOf(val3);
			if (num >= 0 && list.Count >= 2)
			{
				float y = Center(list[0]).y;
				float y2 = Center(list[list.Count - 1]).y;
				RectTransform val4 = (RectTransform)val2.transform;
				list.Insert(num + 1, val4);
				((Transform)val4).position = ((Transform)val3).position;
				float num2 = (y - y2) / (float)(list.Count - 1);
				Moved.Clear();
				for (int num3 = 0; num3 < list.Count; num3++)
				{
					RectTransform val5 = list[num3];
					Vector3 localPosition = ((Transform)val5).localPosition;
					((Transform)val5).position = ((Transform)val5).position + new Vector3(0f, y - (float)num3 * num2 - Center(val5).y, 0f);
					if ((Object)(object)val5 != (Object)(object)val4)
					{
						Moved.Add((val5, localPosition, ((Transform)val5).localPosition));
					}
				}
				ModManagerPlugin.Log.LogInfo((object)string.Format("Pause menu: {0} items re-spaced {1:0} px apart ({2}).", list.Count, num2, string.Join(", ", list.Select((RectTransform rt) => ((Object)rt).name).ToArray())));
			}
		}
		ModManagerPlugin.Log.LogInfo((object)("Added the Mods button to the pause menu (under " + ((Object)val).name + ", in " + ((Object)parent).name + (((Object)(object)((Component)parent).GetComponent<LayoutGroup>() != (Object)null) ? ", layout group" : ", placed by position") + ")."));
	}
}
