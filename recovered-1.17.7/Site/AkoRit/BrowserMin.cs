using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NomadModManager;
using UnityEngine;

namespace AkoRit;

internal static class BrowserMin
{
	private static bool tried;

	private static bool ready;

	private static bool Min;

	/// <summary>The minimized browser keeps a status pill on screen, also with the menu closed.</summary>
	internal static bool Minimized => Min;

	private static ModsMenu menu;

	private static FieldInfo fOpen;

	private static FieldInfo fStatus;

	private static FieldInfo fGood;

	private static FieldInfo fInstalling;

	private static FieldInfo fDone;

	private static FieldInfo fTotal;

	private static FieldInfo fPrompt;

	private static FieldInfo fQueue;

	private static FieldInfo fError;

	private static FieldInfo fS;

	private static FieldInfo fSmall;

	private static FieldInfo fSmallBold;

	private static FieldInfo fHost;

	private static MethodInfo mWatch;

	private static MethodInfo mEvent;

	private static MethodInfo mPrompt;

	private static MethodInfo mClose;

	private static MethodInfo mFill;

	private static MethodInfo mLbl;

	private static MethodInfo mTint;

	private static MethodInfo mBtn;

	private static MethodInfo mPadBtn;

	private static MethodInfo mOpen;

	private static Color cText;

	private static Color cMuted;

	private static Color cAccent;

	private static Color cCard;

	private static Color cWarn;

	private static Color cLine;

	private static GUIStyle wrap;

	private static GUIStyle wrapBase;

	private static string dlName;

	private static int dlPct;

	private static long dlBytes;

	private static bool downloading;

	private static float busyUntil;

	private static string lastStatus;

	private static bool lastGood;

	private static int lastDone;

	private static int lastTotal;

	private static float finishedAt;

	private static bool finished;

	public static bool Shown(bool open)
	{
		if (open)
		{
			return !Min;
		}
		return false;
	}

	public static void Tick()
	{
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0246: Unknown result type (might be due to invalid IL or missing references)
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Expected O, but got Unknown
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Expected O, but got Unknown
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Expected O, but got Unknown
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Expected O, but got Unknown
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Expected O, but got Unknown
		//IL_02f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0304: Expected O, but got Unknown
		if (!tried)
		{
			tried = true;
			try
			{
				Type typeFromHandle = typeof(ModsMenu);
				BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
				BindingFlags bindingAttr2 = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
				fOpen = typeFromHandle.GetField("_browserOpen", bindingAttr);
				fStatus = typeFromHandle.GetField("_browserStatus", bindingAttr);
				fGood = typeFromHandle.GetField("_browserStatusGood", bindingAttr);
				fInstalling = typeFromHandle.GetField("_browserInstalling", bindingAttr);
				fDone = typeFromHandle.GetField("_browserDone", bindingAttr);
				fTotal = typeFromHandle.GetField("_browserTotal", bindingAttr);
				fPrompt = typeFromHandle.GetField("_browserPrompt", bindingAttr);
				fQueue = typeFromHandle.GetField("_browserQueue", bindingAttr);
				fError = typeFromHandle.GetField("_browserError", bindingAttr);
				fS = typeFromHandle.GetField("_s", bindingAttr);
				fSmall = typeFromHandle.GetField("_small", bindingAttr);
				fSmallBold = typeFromHandle.GetField("_smallBold", bindingAttr);
				fHost = typeFromHandle.GetField("_host", bindingAttr);
				mEvent = typeFromHandle.GetMethod("BrowserEvent", bindingAttr);
				mWatch = typeFromHandle.GetMethod("WatchDownloads", bindingAttr);
				mPrompt = typeFromHandle.GetMethod("DownloadPrompt", bindingAttr);
				mClose = typeFromHandle.GetMethod("CloseBrowser", bindingAttr);
				mFill = typeFromHandle.GetMethod("Fill", bindingAttr);
				mLbl = typeFromHandle.GetMethod("Lbl", bindingAttr2);
				mTint = typeFromHandle.GetMethod("Tint", bindingAttr2);
				mBtn = typeFromHandle.GetMethod("Btn", bindingAttr);
				mPadBtn = typeFromHandle.GetMethod("PadBtn", bindingAttr);
				mOpen = typeFromHandle.GetMethod("Open", bindingAttr);
				cText = (Color)typeFromHandle.GetField("CText", bindingAttr2).GetValue(null);
				cMuted = (Color)typeFromHandle.GetField("CMuted", bindingAttr2).GetValue(null);
				cAccent = (Color)typeFromHandle.GetField("CAccent", bindingAttr2).GetValue(null);
				cCard = (Color)typeFromHandle.GetField("CCard", bindingAttr2).GetValue(null);
				cWarn = (Color)typeFromHandle.GetField("CWarn", bindingAttr2).GetValue(null);
				cLine = (Color)typeFromHandle.GetField("CField", bindingAttr2).GetValue(null);
				dlName = "";
				lastStatus = "";
				Harmony val = new Harmony("akorit.nomadmodmanager.browsermin");
				val.Patch((MethodBase)typeFromHandle.GetMethod("Draw", bindingAttr), (HarmonyMethod)null, new HarmonyMethod(typeof(BrowserMin).GetMethod("DrawPost")), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				val.Patch((MethodBase)typeFromHandle.GetMethod("DrawBrowser", bindingAttr), (HarmonyMethod)null, new HarmonyMethod(typeof(BrowserMin).GetMethod("BarPost")), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				if (mEvent != null)
				{
					val.Patch((MethodBase)mEvent, new HarmonyMethod(typeof(BrowserMin).GetMethod("EventPre")), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				}
				val.Patch((MethodBase)typeFromHandle.GetMethod("BrowseNexus", bindingAttr), new HarmonyMethod(typeof(BrowserMin).GetMethod("Unmin")), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				val.Patch((MethodBase)typeFromHandle.GetMethod("OpenNexusHere", bindingAttr), new HarmonyMethod(typeof(BrowserMin).GetMethod("Unmin")), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				ready = true;
			}
			catch (Exception ex)
			{
				Debug.LogWarning((object)("[Nomad Mod Manager] minimizing the browser: " + ex.Message));
			}
		}
		if (!ready || !Min || menu == null)
		{
			return;
		}
		try
		{
			if ((bool)fOpen.GetValue(menu))
			{
				if (mEvent != null)
				{
					Pump();
				}
				else if (mWatch != null)
				{
					mWatch.Invoke(menu, null);
				}
			}
		}
		catch (Exception ex2)
		{
			Debug.LogWarning((object)("[Nomad Mod Manager] minimized browser: " + ex2.Message));
			Min = false;
		}
	}

	public static void Pump()
	{
		List<string> list = InGameBrowser.Pump();
		for (int i = 0; i < list.Count; i++)
		{
			mEvent.Invoke(menu, new object[1] { list[i] });
		}
	}

	public static void Unmin()
	{
		Min = false;
		finished = false;
	}

	public static void EventPre(string e)
	{
		try
		{
			if (e == null)
			{
				return;
			}
			if (e.StartsWith("dl-start "))
			{
				dlName = e.Substring(9);
				dlPct = 0;
				dlBytes = 0L;
				downloading = true;
			}
			else if (e.StartsWith("dl-progress "))
			{
				string[] array = e.Split(new char[1] { ' ' });
				if (array.Length > 1 && int.TryParse(array[1], out var result) && result >= 0)
				{
					dlPct = result;
				}
				if (array.Length > 2 && long.TryParse(array[2], out var result2))
				{
					dlBytes = result2;
				}
				downloading = true;
			}
			else if (e.StartsWith("dl-done "))
			{
				dlPct = 100;
				downloading = false;
				busyUntil = Time.unscaledTime + 2f;
			}
			else if (e.StartsWith("dl-error "))
			{
				downloading = false;
				busyUntil = Time.unscaledTime + 8f;
			}
		}
		catch
		{
		}
	}

	public static float Scale()
	{
		return (float)fS.GetValue(menu);
	}

	public static void Fill(Rect r, Color c, float rad)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		mFill.Invoke(menu, new object[3] { r, c, rad });
	}

	public static void Lbl(Rect r, string t, GUIStyle s, Color c)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Expected O, but got Unknown
		mLbl.Invoke(null, new object[3]
		{
			r,
			t,
			(object)(GUIStyle)mTint.Invoke(null, new object[2] { s, c })
		});
	}

	public static bool Btn(Rect r, string t, bool primary)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		return (bool)mBtn.Invoke(menu, new object[4] { r, t, primary, false });
	}

	public static void BarPost(ModsMenu __instance, Rect r)
	{
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			menu = __instance;
			if (ready && (bool)fOpen.GetValue(menu))
			{
				float num = Scale();
				Rect val = default(Rect);
				val = new Rect(r.xMax - 150f * num, r.y, 150f * num, 40f * num);
				if (mEvent != null)
				{
					Fill(new Rect(val.x - 10f * num, val.y, val.width + 10f * num, val.height), cLine, 10f * num);
				}
				if ((mPadBtn != null) ? ((bool)mPadBtn.Invoke(menu, new object[3] { val, "—  Minimize", false })) : Btn(val, "—  Minimize", primary: false))
				{
					Min = true;
					finished = false;
					busyUntil = Time.unscaledTime + 4f;
				}
			}
		}
		catch
		{
		}
	}

	public static void DrawPost(ModsMenu __instance)
	{
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Expected O, but got Unknown
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Expected O, but got Unknown
		//IL_02a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Expected O, but got Unknown
		//IL_0275: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Expected O, but got Unknown
		//IL_033f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0344: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_041e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0456: Unknown result type (might be due to invalid IL or missing references)
		//IL_046e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0477: Unknown result type (might be due to invalid IL or missing references)
		//IL_049c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0545: Unknown result type (might be due to invalid IL or missing references)
		//IL_054a: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_083a: Unknown result type (might be due to invalid IL or missing references)
		//IL_074e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0864: Unknown result type (might be due to invalid IL or missing references)
		//IL_0778: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a8: Unknown result type (might be due to invalid IL or missing references)
		menu = __instance;
		if (!ready || !Min)
		{
			return;
		}
		try
		{
			bool flag = (bool)fOpen.GetValue(menu);
			bool flag2 = false;
			bool flag3 = false;
			string text = lastStatus;
			bool flag4 = lastGood;
			int num = lastDone;
			int num2 = lastTotal;
			int num3 = 0;
			if (flag)
			{
				finished = false;
				flag2 = (bool)fInstalling.GetValue(menu);
				flag3 = fPrompt != null && (bool)fPrompt.GetValue(menu);
				string text2 = ((fError != null) ? ((string)fError.GetValue(menu)) : "");
				text = (string)fStatus.GetValue(menu);
				flag4 = (bool)fGood.GetValue(menu);
				if (flag3 && mPrompt != null)
				{
					text = (string)mPrompt.Invoke(menu, null) + " Restore the browser to press it.";
					flag4 = true;
				}
				if (text2 != null && text2.Length > 0)
				{
					text = text2;
					flag4 = false;
				}
				num = (int)fDone.GetValue(menu);
				num2 = (int)fTotal.GetValue(menu);
				if (fQueue.GetValue(menu) is ICollection collection)
				{
					num3 = collection.Count;
				}
				lastStatus = text;
				lastGood = flag4;
				lastDone = num;
				lastTotal = num2;
				if (flag2 || downloading)
				{
					busyUntil = Time.unscaledTime + 8f;
				}
			}
			else
			{
				if (!finished)
				{
					finished = true;
					finishedAt = Time.unscaledTime;
					downloading = false;
				}
				if (Time.unscaledTime - finishedAt > 8f)
				{
					Min = false;
					finished = false;
					return;
				}
			}
			bool isOpen = __instance.IsOpen;
			bool flag5 = isOpen || Cursor.visible;
			if (!isOpen && flag && !flag3 && Time.unscaledTime > busyUntil)
			{
				return;
			}
			float num4 = Scale();
			GUIStyle val = (GUIStyle)fSmall.GetValue(menu);
			GUIStyle val2 = (GUIStyle)fSmallBold.GetValue(menu);
			if (val == null || val2 == null)
			{
				return;
			}
			if (wrapBase != val)
			{
				wrapBase = val;
				wrap = new GUIStyle(val);
				wrap.wordWrap = true;
				wrap.clipping = (TextClipping)1;
				wrap.alignment = (TextAnchor)0;
			}
			GUIStyle val3 = new GUIStyle(val);
			val3.alignment = (TextAnchor)5;
			float num5 = 480f * num4;
			float num6 = (flag5 ? 158f : 112f) * num4;
			Rect val4 = default(Rect);
			val4 = new Rect((float)Screen.width - num5 - 24f * num4, (float)Screen.height - num6 - 24f * num4, num5, num6);
			Fill(new Rect(val4.x - 1.5f * num4, val4.y - 1.5f * num4, val4.width + 3f * num4, val4.height + 3f * num4), cAccent, 15f * num4);
			Fill(val4, cCard, 14f * num4);
			GUI.Box(val4, GUIContent.none, GUIStyle.none);
			float num7 = val4.x + 18f * num4;
			float num8 = val4.width - 36f * num4;
			float num9 = val4.y + 12f * num4;
			string t = ((num2 > 0) ? (num + " of " + num2 + " installed") : ((num > 0) ? (num + " installed") : ""));
			if (num3 > 0 && num2 == 0)
			{
				t = num3 + " waiting";
			}
			Lbl(new Rect(num7, num9, num8, 24f * num4), ((mEvent != null) ? "Nexus browser" : "Nexus install") + (finished ? " · done" : " · minimized"), val2, cAccent);
			Lbl(new Rect(num7, num9, num8, 24f * num4), t, val3, cMuted);
			num9 += 28f * num4;
			Lbl(new Rect(num7, num9, num8, 42f * num4), text ?? "", wrap, flag4 ? cText : cWarn);
			num9 += 46f * num4;
			Rect r = default(Rect);
			r = new Rect(num7, num9, num8, 8f * num4);
			Fill(r, cLine, 4f * num4);
			if (downloading && dlPct > 0)
			{
				Fill(new Rect(r.x, r.y, Mathf.Max(8f * num4, r.width * Mathf.Clamp01((float)dlPct / 100f)), r.height), cAccent, 4f * num4);
			}
			else if (flag2 || (downloading && dlPct == 0))
			{
				float num10 = r.width * 0.28f;
				float num11 = Mathf.Repeat(Time.unscaledTime * 0.7f, 1f);
				Fill(new Rect(r.x + (r.width - num10) * num11, r.y, num10, r.height), cAccent, 4f * num4);
			}
			else if (finished || (num2 > 0 && num >= num2))
			{
				Fill(r, cAccent, 4f * num4);
			}
			num9 += 16f * num4;
			string text3 = "";
			if (downloading)
			{
				text3 = ((dlPct > 0) ? (dlPct + "%") : "Starting") + ((dlBytes > 0) ? ("  ·  " + ((float)dlBytes / 1048576f).ToString("0.0") + " MB") : "") + ((dlName.Length > 0) ? ("  ·  " + dlName) : "");
			}
			else if (flag2)
			{
				text3 = "Installing" + ((dlName.Length > 0) ? ("  ·  " + dlName) : "");
			}
			else if (!flag5)
			{
				text3 = "Open the Mods menu to bring it back.";
			}
			else if (mEvent == null && flag && num3 + (num2 - num) > 0)
			{
				text3 = "Download it on Nexus: it installs from here.";
			}
			if (flag5)
			{
				float num12 = 130f * num4;
				float num13 = 112f * num4;
				float num14 = val4.yMax - 50f * num4;
				Lbl(new Rect(num7, num14, num8 - num12 - num13 - 20f * num4, 40f * num4), (text3.Length > 56) ? (text3.Substring(0, 55) + "…") : text3, val, cMuted);
				if (!finished && Btn(new Rect(val4.xMax - 18f * num4 - num12, num14, num12, 40f * num4), "Restore", primary: true))
				{
					Restore();
				}
				if (Btn(new Rect(val4.xMax - 18f * num4 - num12 - 10f * num4 - num13, num14, num13, 40f * num4), finished ? "OK" : "Close", primary: false))
				{
					if (flag)
					{
						mClose.Invoke(menu, null);
					}
					Min = false;
					finished = false;
				}
			}
			else
			{
				Lbl(new Rect(num7, num9, num8, 26f * num4), (text3.Length > 70) ? (text3.Substring(0, 69) + "…") : text3, val, cMuted);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[Nomad Mod Manager] minimized browser card: " + ex.Message));
			Min = false;
		}
	}

	public static void Restore()
	{
		Min = false;
		if (menu.IsOpen)
		{
			return;
		}
		try
		{
			Component val = null;
			object value = fHost.GetValue(menu);
			if (value != null)
			{
				Type type = value.GetType();
				PropertyInfo property = type.GetProperty("AtMainMenu", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				FieldInfo field = type.GetField("MainMenu", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (property != null && field != null && (bool)property.GetValue(value, null))
				{
					object? value2 = field.GetValue(value);
					val = (Component)((value2 is Component) ? value2 : null);
				}
			}
			mOpen.Invoke(menu, new object[1] { val });
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[Nomad Mod Manager] restoring the browser: " + ex.Message));
		}
	}
}
