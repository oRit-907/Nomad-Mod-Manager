using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class CommunityButton
{
	private const string ObjectName = "NomadModManager_CommunityButton";

	private const string Label = "Join Modding Community!";

	private static readonly Color Amber = new Color(0.91f, 0.57f, 0.23f, 1f);

	private static float _nextLook;

	private static GameObject _made;

	private static RectTransform _src;

	private static CanvasGroup _srcGroup;

	private static CanvasGroup _group;

	private static Sprite _icon;

	private static bool _logged;

	public static void Keep()
	{
		if ((Object)(object)_made != (Object)null && (Object)(object)_src != (Object)null)
		{
			if (!_made.activeSelf)
			{
				_made.SetActive(true);
			}
			Follow();
		}
		else if (!(Time.unscaledTime < _nextLook))
		{
			_nextLook = Time.unscaledTime + 1f;
			try
			{
				Make();
			}
			catch (Exception ex)
			{
				ModManagerPlugin.Log.LogWarning((object)("Community button: " + ex.Message));
				_nextLook = Time.unscaledTime + 30f;
			}
		}
	}

	private static void Make()
	{
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_030a: Unknown result type (might be due to invalid IL or missing references)
		MonoBehaviour val = null;
		MonoBehaviour[] array = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
		foreach (MonoBehaviour val2 in array)
		{
			if (!((Object)(object)val2 == (Object)null) && !(((object)val2).GetType().Name != "ExternalLinkButton") && ((Component)val2).gameObject.activeInHierarchy && ((((object)val2).GetType().GetField("url", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(val2) as string) ?? "").IndexOf("discord", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				val = val2;
				break;
			}
		}
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		GameObject gameObject = ((Component)val).gameObject;
		Transform parent = gameObject.transform.parent;
		Transform val3 = parent.Find("NomadModManager_CommunityButton");
		if ((Object)(object)val3 != (Object)null)
		{
			_made = ((Component)val3).gameObject;
			Hook(gameObject);
			return;
		}
		if (!_logged)
		{
			_logged = true;
			ModManagerPlugin.Log.LogInfo((object)("Discord button found: " + Describe(gameObject.transform, 0)));
		}
		GameObject val4 = Object.Instantiate<GameObject>(gameObject, parent, false);
		((Object)val4).name = "NomadModManager_CommunityButton";
		MonoBehaviour val5 = ((IEnumerable<MonoBehaviour>)val4.GetComponents<MonoBehaviour>()).FirstOrDefault((Func<MonoBehaviour, bool>)((MonoBehaviour c) => (Object)(object)c != (Object)null && ((object)c).GetType().Name == "ExternalLinkButton"));
		if ((Object)(object)val5 != (Object)null)
		{
			Type type = ((object)val5).GetType();
			type.GetField("url", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(val5, Community.Site);
			type.GetField("steamAppId", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(val5, 0u);
		}
		array = val4.GetComponentsInChildren<MonoBehaviour>(true);
		foreach (MonoBehaviour val6 in array)
		{
			if ((Object)(object)val6 != (Object)null && ((object)val6).GetType().Name.IndexOf("Locali", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				Object.DestroyImmediate((Object)(object)val6);
			}
		}
		TMP_Text[] componentsInChildren = val4.GetComponentsInChildren<TMP_Text>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].text = "Join Modding Community!";
		}
		Image[] componentsInChildren2 = val4.GetComponentsInChildren<Image>(true);
		foreach (Image val7 in componentsInChildren2)
		{
			if ((Object)(object)((Component)val7).gameObject == (Object)(object)val4)
			{
				continue;
			}
			string text = (((Object)(object)val7.sprite != (Object)null) ? ((Object)val7.sprite).name : "");
			if (((Object)((Component)val7).gameObject).name == "Logo" || text.IndexOf("discord", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				Sprite val8 = Icon();
				if ((Object)(object)val8 != (Object)null)
				{
					val7.sprite = val8;
					val7.overrideSprite = null;
					((Graphic)val7).color = Color.white;
					val7.preserveAspect = true;
				}
			}
			else if (((Object)((Component)val7).gameObject).name == "LogoBadge")
			{
				((Graphic)val7).color = new Color(Amber.r, Amber.g, Amber.b, ((Graphic)val7).color.a);
			}
		}
		array = val4.GetComponents<MonoBehaviour>();
		foreach (MonoBehaviour val9 in array)
		{
			if ((Object)(object)val9 != (Object)null && (((object)val9).GetType().Name == "UIPadShortcut" || ((object)val9).GetType().Name == "UIAppear"))
			{
				Object.DestroyImmediate((Object)(object)val9);
			}
		}
		Transform val10 = val4.transform.Find("PadGlyph");
		if ((Object)(object)val10 != (Object)null)
		{
			Object.DestroyImmediate((Object)(object)((Component)val10).gameObject);
		}
		if ((Object)(object)((Component)parent).GetComponent<LayoutGroup>() != (Object)null)
		{
			val4.transform.SetSiblingIndex(gameObject.transform.GetSiblingIndex());
		}
		val4.SetActive(true);
		_made = val4;
		Hook(gameObject);
		Follow();
		ModManagerPlugin.Log.LogInfo((object)"Added \"Join Modding Community!\" above the Discord button on the main menu.");
	}

	private static void Hook(GameObject src)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected O, but got Unknown
		_src = (RectTransform)src.transform;
		_srcGroup = src.GetComponent<CanvasGroup>();
		_group = _made.GetComponent<CanvasGroup>();
	}

	private static void Follow()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected O, but got Unknown
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		RectTransform val = (RectTransform)_made.transform;
		if ((Object)(object)((Component)_made.transform.parent).GetComponent<LayoutGroup>() == (Object)null)
		{
			val.anchorMin = _src.anchorMin;
			val.anchorMax = _src.anchorMax;
			val.pivot = _src.pivot;
			val.sizeDelta = _src.sizeDelta;
			Vector2 anchoredPosition = _src.anchoredPosition;
			Rect rect = _src.rect;
			val.anchoredPosition = anchoredPosition + new Vector2(0f, rect.height + 12f);
		}
		if ((Object)(object)_srcGroup != (Object)null && (Object)(object)_group != (Object)null)
		{
			_group.alpha = _srcGroup.alpha;
			_group.interactable = _srcGroup.interactable;
			_group.blocksRaycasts = _srcGroup.blocksRaycasts;
		}
	}

	private static Sprite Icon()
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Expected O, but got Unknown
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_icon != (Object)null)
		{
			return _icon;
		}
		try
		{
			using Stream stream = typeof(CommunityButton).Assembly.GetManifestResourceStream("community-icon.png");
			if (stream == null)
			{
				return null;
			}
			byte[] array = new byte[stream.Length];
			stream.Read(array, 0, array.Length);
			Texture2D val = new Texture2D(2, 2, (TextureFormat)4, false);
			if (!ImageConversion.LoadImage(val, array))
			{
				return null;
			}
			((Texture)val).wrapMode = (TextureWrapMode)1;
			Object.DontDestroyOnLoad((Object)(object)val);
			_icon = Sprite.Create(val, new Rect(0f, 0f, (float)((Texture)val).width, (float)((Texture)val).height), new Vector2(0.5f, 0.5f), 100f);
			((Object)_icon).name = "NomadModManager_CommunityIcon";
			return _icon;
		}
		catch
		{
			return null;
		}
	}

	private static string Describe(Transform t, int depth)
	{
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Expected O, but got Unknown
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(((Object)t).name).Append(" [").Append(string.Join(", ", (from c in ((Component)t).GetComponents<Component>()
			where (Object)(object)c != (Object)null
			select c).Select(delegate(Component c)
		{
			//IL_0056: Unknown result type (might be due to invalid IL or missing references)
			string text = ((object)c).GetType().Name;
			Image val = (Image)(object)((c is Image) ? c : null);
			if (val != null)
			{
				text = text + "(" + (((Object)(object)val.sprite != (Object)null) ? ((Object)val.sprite).name : "-") + " " + ColorUtility.ToHtmlStringRGBA(((Graphic)val).color) + ")";
			}
			return text;
		}).ToArray()))
			.Append("]");
		if (depth < 3)
		{
			foreach (Transform item in t)
			{
				Transform t2 = item;
				stringBuilder.Append(" { ").Append(Describe(t2, depth + 1)).Append(" }");
			}
		}
		return stringBuilder.ToString();
	}
}
