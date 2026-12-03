using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using AkoRit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using EvilCore.UI.GameMenu.Panels;
using EvilCore.UI.MainMenu.Panels;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;
using Logger = BepInEx.Logging.Logger;

namespace NomadModManager;

[BepInPlugin("akorit.nomadmodmanager", "Nomad Mod Manager", "1.17.7")]
public class ModManagerPlugin : BaseUnityPlugin
{
	public const string Guid = "akorit.nomadmodmanager";

	public const string Version = "1.17.7";

	internal static ModManagerPlugin I;

	internal static ManualLogSource Log;

	internal ModCatalog Catalog;

	internal ModsMenu Menu;

	internal ConfigEntry<bool> AutoStart;

	internal ConfigEntry<float> Scale;

	internal ConfigEntry<string> OpenKey;

	internal ConfigEntry<bool> OpenWithController;

	private Key _openKey = (Key)101;

	internal MainMenuPanel MainMenu;

	internal GameMenuRootPanel PauseMenu;

	internal ConfigEntry<bool> EndOnQuit;

	internal ConfigEntry<string> AuthorNames;

	internal ConfigEntry<string> DiscordAppId;

	internal ConfigEntry<string> DiscordImage;

	internal ConfigEntry<int> PerfMaxMinutes;

	internal ConfigEntry<bool> DiscordOn;

	internal ConfigEntry<bool> DiscordShowMods;

	internal ConfigEntry<bool> DiscordShowGame;

	internal ConfigEntry<bool> DiscordButtons;

	internal ConfigEntry<bool> BackupsOn;

	internal ConfigEntry<int> BackupsKept;

	internal ConfigEntry<int> BackupsMaxMb;

	internal static ConfigEntry<string> NexusClientId;

	internal ConfigEntry<string> DownloadsFolder;

	internal ConfigEntry<bool> BrowserAutoGet;

	internal ConfigEntry<bool> BrowserCloseWhenDone;

	internal ConfigEntry<string> CommunitySite;

	internal ConfigEntry<string> Language;

	private static bool _quitWatch;

	private float _scanOftenUntil;

	private bool _discordWarned;

	private GUIStyle _measuring;

	private MmGui _gui;

	/// <summary>Whether anything of the Mod Manager is on screen or about to be: the menu, its messages, the
	/// lobby list's mod filter bar, the main or pause menu (where its button is), or the menu warming up.</summary>
	private bool GuiNeeded()
	{
		if (Menu == null)
		{
			return true;
		}
		if (Menu.IsOpen || Menu.DrawsWhileClosed || PerfMonitor.Running || AtMainMenu || BrowserMin.Minimized)
		{
			return true;
		}
		if ((Object)(object)PauseMenu != (Object)null && ((Behaviour)PauseMenu).isActiveAndEnabled)
		{
			return true;
		}
		return (Object)(object)LobbyFilter.Panel != (Object)null && ((Behaviour)LobbyFilter.Panel).isActiveAndEnabled;
	}

	internal void DrawGui()
	{
		GuiBody();
	}

	internal bool AtMainMenu
	{
		get
		{
			if ((Object)(object)MainMenu != (Object)null)
			{
				return ((Behaviour)MainMenu).isActiveAndEnabled;
			}
			return false;
		}
	}

	private void UseSettingsFile(string name, params string[] earlier)
	{
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Expected O, but got Unknown
		try
		{
			FieldInfo field = typeof(BaseUnityPlugin).GetField("<Config>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				Log.LogInfo((object)"Settings file: this BepInEx keeps it under the mod's id, so it stays akorit.nomadmodmanager.cfg.");
				return;
			}
			string text = Path.Combine(Paths.ConfigPath, "AkoRit");
			Directory.CreateDirectory(text);
			string text2 = Path.Combine(text, name + ".cfg");
			string text3 = null;
			if (!File.Exists(text2))
			{
				foreach (string text4 in earlier)
				{
					string text5 = Path.Combine(Paths.ConfigPath, text4 + ".cfg");
					if (File.Exists(text5))
					{
						try
						{
							File.Move(text5, text2);
						}
						catch
						{
							File.Copy(text5, text2, overwrite: false);
						}
						text3 = text4;
						break;
					}
				}
			}
			field.SetValue(this, (object?)new ConfigFile(text2, true, ((BaseUnityPlugin)this).Info.Metadata));
			if (text3 != null)
			{
				Log.LogInfo((object)("Settings file: " + text3 + ".cfg is now AkoRit\\" + name + ".cfg (moved, your settings are in it)."));
			}
		}
		catch (Exception ex)
		{
			Log.LogInfo((object)("Settings file: stays where BepInEx keeps it (" + ex.Message + ")."));
		}
	}

	private void Awake()
	{
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Expected O, but got Unknown
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Expected O, but got Unknown
		//IL_0381: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Expected O, but got Unknown
		//IL_03e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ec: Expected O, but got Unknown
		I = this;
		Log = this.Logger;
		((MonoBehaviour)this).useGUILayout = false;
		// The menu is drawn by a small helper that's switched off when there's nothing to draw (playing, with the menu
		// closed and no messages): Unity then doesn't call any GUI code for the Mod Manager at all.
		_gui = new GameObject("NomadModManager GUI").AddComponent<MmGui>();
		_gui.useGUILayout = false;
		Object.DontDestroyOnLoad((Object)(object)((Component)_gui).gameObject);
		((Object)((Component)_gui).gameObject).hideFlags = (HideFlags)61;
		OldCopies.SweepInBackground();
		UseSettingsFile("ModManager", "ModManager", "akorit.nomadmodmanager");
		AutoStart = ((BaseUnityPlugin)this).Config.Bind<bool>("General", "StartNewModsAutomatically", true, "Start newly installed mods right away when they can run without a restart (only at the main menu).");
		Scale = ((BaseUnityPlugin)this).Config.Bind<float>("General", "MenuScale", 1f, "Size of the Mods menu (1 = 1080p size).");
		OpenKey = ((BaseUnityPlugin)this).Config.Bind<string>("Controls", "Hotkey", "None", "Optional key that opens the Mods menu anywhere, also during play (a key name like F8, Home or M). Off by default: the Mods button is on the main menu and in the pause (Esc) menu.");
		OpenWithController = ((BaseUnityPlugin)this).Config.Bind<bool>("Controls", "HoldViewToOpen", false, "Hold the controller's View (Back) button for a second to open the Mods menu.");
		ReadOpenKey();
		OpenKey.SettingChanged += delegate
		{
			ReadOpenKey();
		};
		Catalog = new ModCatalog();
		Catalog.SnapshotStartup();
		Catalog.AutoStart = AutoStart.Value;
		Menu = new ModsMenu(this, Catalog);
		Catalog.Toast += Menu.Toast;
		Harmony val = new Harmony("akorit.nomadmodmanager");
		try
		{
			val.PatchAll(typeof(MainMenuStartPatch));
		}
		catch (Exception ex)
		{
			this.Logger.LogError((object)("Couldn't hook the main menu: " + ex));
		}
		try
		{
			val.PatchAll(typeof(PauseMenuStartPatch));
		}
		catch (Exception ex2)
		{
			this.Logger.LogError((object)("Couldn't hook the pause menu: " + ex2));
		}
		try
		{
			val.PatchAll(typeof(LobbyListPatches));
		}
		catch (Exception ex3)
		{
			this.Logger.LogWarning((object)("Couldn't hook the lobby list (mod badges and the join check are off): " + ex3.Message));
		}
		try
		{
			val.PatchAll(typeof(LobbyFilter));
		}
		catch (Exception ex4)
		{
			this.Logger.LogWarning((object)("Couldn't hook the lobby list's rows (mods filters are off): " + ex4.Message));
		}
		LobbyMods.Left += delegate
		{
			try
			{
				HostSettings.Restore();
			}
			catch
			{
			}
		};
		try
		{
			string text = Pending.Migrate(Paths.GameRootPath);
			if (text != null)
			{
				Log.LogMessage((object)text);
			}
		}
		catch (Exception ex5)
		{
			Log.LogWarning((object)("The data folder stays where it was for now: " + ex5.Message));
		}
		try
		{
			Directory.CreateDirectory(Pending.Dir(Paths.GameRootPath));
		}
		catch
		{
		}
		PatcherNames.Tidy();
		if (!PatcherNames.ModFilesInstalled)
		{
			this.Logger.LogWarning((object)("NomadModManager.ModFiles.dll is missing from " + LoaderPaths.Dir + "\\patchers — queued changes won't be applied at launch."));
		}
		Language = ((BaseUnityPlugin)this).Config.Bind<string>("General", "Language", "Game", "The Mods menu's language: Game (follow the game's language), or en, de, es, fr, it, ja, ko, pl, pt, ru, tr, zh.");
		EndOnQuit = ((BaseUnityPlugin)this).Config.Bind<bool>("General", "EndGameAfterQuit", true, "Make sure the game really ends after you quit. Some mods leave work running that keeps the game open in the background (Steam still shows it as running).");
		BackupsOn = ((BaseUnityPlugin)this).Config.Bind<bool>("Backups", "BackUpSavesAutomatically", true, "Back up your saves before the Mods menu installs, updates, removes or switches mods. Only saves that changed are copied. Off: only the backups you make yourself (Activity, Save backups).");
		BackupsKept = ((BaseUnityPlugin)this).Config.Bind<int>("Backups", "AutomaticBackupsKept", 5, new ConfigDescription("How many automatic save backups are kept. The oldest go first; backups you made yourself are never removed.", (AcceptableValueBase)(object)new AcceptableValueRange<int>(1, 50), Array.Empty<object>()));
		BackupsMaxMb = ((BaseUnityPlugin)this).Config.Bind<int>("Backups", "MostSpaceMB", 500, new ConfigDescription("The most room the automatic save backups may take together, in MB (0 = no limit). When they take more, the oldest are removed; the newest one always stays. Backups you made yourself don't count and are never removed.", (AcceptableValueBase)(object)new AcceptableValueRange<int>(0, 100000), Array.Empty<object>()));
		SaveBackups.TidyAtStart();
		AuthorNames = ((BaseUnityPlugin)this).Config.Bind<string>("Author", "MyNames", "", "Your author names on the website and on Nexus Mods, for the My mods page (a comma between names, any capitals). Empty: your website account's name.");
		PerfMaxMinutes = ((BaseUnityPlugin)this).Config.Bind<int>("Performance", "MostMinutes", 15, new ConfigDescription("Measuring mod performance stops by itself after this many minutes (0 = only when you press Stop).", (AcceptableValueBase)(object)new AcceptableValueRange<int>(0, 240), Array.Empty<object>()));
		DiscordOn = ((BaseUnityPlugin)this).Config.Bind<bool>("Discord", "ShowOnDiscord", true, "Show that you're playing Nomad Drive on your Discord profile (Rich Presence), while the Discord app is running on this PC.");
		DiscordShowMods = ((BaseUnityPlugin)this).Config.Bind<bool>("Discord", "ShowModCount", true, "Show how many mods you play with (\"Playing with 11 mods\").");
		DiscordShowGame = ((BaseUnityPlugin)this).Config.Bind<bool>("Discord", "ShowWhatImDoing", true, "Show whether you're on the road, hosting or in a multiplayer game, and how many players. Join codes are never shown.");
		DiscordButtons = ((BaseUnityPlugin)this).Config.Bind<bool>("Discord", "GetTheModsButton", true, "Show a \"Get the mods\" button on your Discord profile.");
		DiscordAppId = ((BaseUnityPlugin)this).Config.Bind<string>("Discord", "ApplicationId", "", "Advanced: the id of a Discord application to show as instead of the built-in one (its name is what shows after \"Playing\").");
		DiscordImage = ((BaseUnityPlugin)this).Config.Bind<string>("Discord", "PictureKey", "logo", "Advanced: the name of the picture (uploaded to the Discord application's Rich Presence art) shown next to the game. Empty: none.");
		Application.quitting += OnQuitting;
		NexusAccount.Load();
		EditionSwitch.Check();
		CommunitySite = ((BaseUnityPlugin)this).Config.Bind<string>("Community", "Website", "https://nomaddrivemods.online/", "The Nomad Drive Mods community website the Browse mods page reads from. Its mods install straight from the game.");
		SetSite();
		CommunitySite.SettingChanged += delegate
		{
			SetSite();
		};
		BrowserAutoGet = ((BaseUnityPlugin)this).Config.Bind<bool>("Nexus", "DownloadBrowserByItself", true, "Get the Mods menu's browser for Nexus Mods by itself in the background (a one-time download, about 170 MB, then small updates), so Install is ready right away. Off: it's downloaded the first time you press Install.");
		BrowserCloseWhenDone = ((BaseUnityPlugin)this).Config.Bind<bool>("Nexus", "CloseBrowserWhenInstalled", true, "Close the Mods menu's browser by itself once the mods you pressed Install on are installed. Off: it stays open until you press Close. When you open Nexus just to look around, it always stays open.");
		((MonoBehaviour)this).StartCoroutine(Poll());
		((MonoBehaviour)this).StartCoroutine(PrepareBrowser());
		this.Logger.LogInfo((object)"Nomad Mod Manager loaded. Open it with the Mods button on the main menu or in the pause menu.");
	}

	private IEnumerator PrepareBrowser()
	{
		yield return (object)new WaitForSecondsRealtime(25f);
		if (BrowserAutoGet == null || !BrowserAutoGet.Value || (int)Application.platform != 2 || InGameBrowser.Installed || InGameBrowser.Fetching)
		{
			yield break;
		}
		this.Logger.LogInfo((object)(InGameBrowser.HasBase ? "Updating the in-game browser in the background." : "Getting the in-game browser for Nexus Mods in the background (one time, about 170 MB)."));
		yield return InGameBrowser.Fetch(delegate(bool ok, string msg)
		{
			if (ok)
			{
				this.Logger.LogInfo((object)"The in-game browser is ready.");
			}
		});
	}

	private void SetSite()
	{
		string text = (CommunitySite.Value ?? "").Trim();
		if (text.Length == 0)
		{
			text = "https://nomaddrivemods.online/";
		}
		if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			text = "https://" + text;
		}
		int num = text.IndexOf("index.php", StringComparison.OrdinalIgnoreCase);
		if (num > 0)
		{
			text = text.Substring(0, num);
		}
		Community.Site = text.TrimEnd(new char[1] { '/' }) + "/";
	}

	private void OnQuitting()
	{
		try
		{
			InGameBrowser.Close();
		}
		catch
		{
		}
		try
		{
			DiscordPresence.Shutdown();
		}
		catch
		{
		}
		if (_quitWatch || EndOnQuit == null || !EndOnQuit.Value)
		{
			return;
		}
		_quitWatch = true;
		this.Logger.LogInfo((object)"Game is quitting; will make sure it ends.");
		Thread thread = new Thread((ThreadStart)delegate
		{
			Thread.Sleep(6000);
			try
			{
				File.AppendAllText(Path.Combine(Pending.Dir(Paths.GameRootPath), "quit.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  The game was still running 6 seconds after quitting, so Nomad Mod Manager ended it.\r\n");
			}
			catch
			{
			}
			try
			{
				Process.GetCurrentProcess().Kill();
			}
			catch
			{
				try
				{
					Environment.Exit(0);
				}
				catch
				{
				}
			}
		});
		thread.IsBackground = true;
		thread.Name = "NomadModManager quit watch";
		thread.Start();
	}

	private IEnumerator Poll()
	{
		yield return (object)new WaitForSecondsRealtime(1f);
		while (true)
		{
			try
			{
				Catalog.AutoStart = AutoStart.Value;
				Catalog.AtMainMenu = () => AtMainMenu;
				MmQuiet.PollRefresh(Catalog);
				if (AtMainMenu)
				{
					MmQuiet.PollStart(Catalog, force: false, liveOnly: false);
				}
				else
				{
					MmQuiet.PollStart(Catalog, force: false, liveOnly: true);
				}
				MmQuiet.PollApply(Catalog);
				if (AtMainMenu && !Menu.CheckedUpdates && Time.realtimeSinceStartup > 8f)
				{
					Menu.CheckUpdates();
				}
				MenuButton.UpdateBadge(Catalog);
			}
			catch (Exception ex)
			{
				this.Logger.LogWarning((object)("Mod scan: " + ex.Message));
			}
			bool wasOpen = Menu.IsOpen;
			float quiet = Time.realtimeSinceStartup + (wasOpen ? 1f : 2f);
			if (!wasOpen && !AtMainMenu && Time.realtimeSinceStartup >= _scanOftenUntil)
			{
				quiet = Time.realtimeSinceStartup + 30f;
			}
			while (Time.realtimeSinceStartup < quiet)
			{
				yield return null;
				bool isOpen = Menu.IsOpen;
				bool atMainMenu = AtMainMenu;
				if (wasOpen && !isOpen)
				{
					_scanOftenUntil = Time.realtimeSinceStartup + 20f;
				}
				if ((isOpen != wasOpen || atMainMenu || isOpen) && quiet - Time.realtimeSinceStartup > 2f)
				{
					quiet = Time.realtimeSinceStartup + (isOpen ? 1f : 2f);
				}
				wasOpen = isOpen;
			}
		}
	}

	private void ReadOpenKey()
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		string text = (OpenKey.Value ?? "").Trim();
		try
		{
			_openKey = (Key)((text.Length != 0 && !text.Equals("None", StringComparison.OrdinalIgnoreCase)) ? ((int)(Key)Enum.Parse(typeof(Key), text, ignoreCase: true)) : 0);
		}
		catch
		{
			_openKey = (Key)101;
			foreach (Key value in Enum.GetValues(typeof(Key)))
			{
				if (string.Equals(ModsMenu.KeyCodeName(value), text, StringComparison.OrdinalIgnoreCase))
				{
					_openKey = value;
					break;
				}
			}
		}
	}

	private void Update()
	{
		if ((Object)(object)_gui != (Object)null)
		{
			bool guiOn = GuiNeeded();
			if (((Behaviour)_gui).enabled != guiOn)
			{
				((Behaviour)_gui).enabled = guiOn;
			}
		}
		BrowserMin.Tick();
		MmMatch.Tick();
		if (AtMainMenu)
		{
			MenuButton.KeepLayout();
			CommunityButton.Keep();
		}
		if ((Object)(object)PauseMenu != (Object)null && ((Behaviour)PauseMenu).isActiveAndEnabled)
		{
			PauseButton.KeepLayout();
		}
		if (Menu.IsOpen && Menu.OpenedFromMainMenu && !AtMainMenu)
		{
			Menu.Close();
		}
		if (Menu.IsOpen && Menu.OpenedFromPause && ((Object)(object)PauseMenu == (Object)null || !((Behaviour)PauseMenu).isActiveAndEnabled))
		{
			Menu.Close();
		}
		try
		{
			LobbyMods.Tick(Catalog);
		}
		catch
		{
		}
		try
		{
			NetGuard.Tick();
		}
		catch
		{
		}
		try
		{
			JoinDoctor.Tick();
		}
		catch
		{
		}
		try
		{
			SafeJoin.Tick();
		}
		catch
		{
		}
		try
		{
			Lang.Update(Language.Value);
		}
		catch
		{
		}
		try
		{
			DiscordPresence.Tick(Catalog);
		}
		catch (Exception ex)
		{
			if (!_discordWarned)
			{
				_discordWarned = true;
				this.Logger.LogWarning((object)("Discord: " + ex.Message));
			}
		}
		try
		{
			Menu.Tick(_openKey, OpenWithController.Value);
		}
		catch (Exception ex2)
		{
			this.Logger.LogWarning((object)("Mods menu input: " + ex2.Message));
		}
	}

	/// <summary>The Mod Manager's drawing. Not an OnGUI of the plugin itself: Unity would call that every frame even
	/// with nothing to draw; MmGui calls it only while something is on screen.</summary>
	private void GuiBody()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Invalid comparison between Unknown and I4
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		if (PerfMonitor.Running && !Menu.IsOpen && (int)Event.current.type == 7)
		{
			if (_measuring == null)
			{
				_measuring = new GUIStyle(GUI.skin.label)
				{
					alignment = (TextAnchor)2,
					fontSize = Mathf.RoundToInt(14f * Mathf.Max(0.7f, (float)Screen.height / 1080f))
				};
			}
			_measuring.normal.textColor = new Color(1f, 0.76f, 0.43f, 0.85f);
			GUI.Label(new Rect((float)(Screen.width - 420), 8f, 410f, 30f), "● Measuring mod performance (Mods › Performance)", _measuring);
		}
		try
		{
			Menu.Draw();
		}
		catch (Exception ex)
		{
			this.Logger.LogWarning((object)("Mods menu draw: " + ex.Message));
		}
	}
}

/// <summary>Draws the Mod Manager's menu, messages and filter bar; switched on only while there's something to draw.</summary>
internal class MmGui : MonoBehaviour
{
	private void OnGUI()
	{
		ModManagerPlugin i = ModManagerPlugin.I;
		if ((Object)(object)i == (Object)null)
		{
			return;
		}
		i.DrawGui();
	}
}
