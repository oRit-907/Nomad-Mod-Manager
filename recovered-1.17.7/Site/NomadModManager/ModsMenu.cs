using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AkoRit;
using BepInEx;
using BepInEx.Logging;
using EvilCore.UI.MainMenu.Panels;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Pointer = UnityEngine.InputSystem.Pointer;

namespace NomadModManager;

internal sealed class ModsMenu
{
	private bool _browserOpen;

	private readonly List<(int ModId, int FileId)> _browserQueue = new List<(int, int)>();

	private (int ModId, int FileId) _browserNow;

	private string _browserStatus = "";

	private bool _browserStatusGood = true;

	private bool _browserInstalling;

	private int _browserDone;

	private int _browserTotal;

	private Rect _browserRect;

	private Vector2 _lastMouse = new Vector2(-1f, -1f);

	private int _sentW;

	private int _sentH;

	private float _sizeAt;

	private float _lastClickAt;

	private Vector2 _lastClickPos;

	private int _clickCount;

	private string _browserError = "";

	private bool _browserPrompt;

	private bool _browserAutoUpdate;

	private float _browserOpenedAt;

	private int _browserCloseTicket;

	private bool _ctxOpen;

	private bool _ctxEditable;

	private bool _ctxSelection;

	private Vector2 _ctxAt;

	private string _ctxLink = "";

	private Rect _ctxRect;

	private string _blockedUrl = "";

	private Rect _blockedRect;

	private bool _padCursorOn;

	private bool _padClick;

	private bool _padADown;

	private Vector2 _padCursor = new Vector2(-1f, -1f);

	private Vector2 _padWheel;

	private Rect _browserPanel;

	private int _padArrow = -1;

	private float _padArrowNext;

	private readonly Dictionary<int, float> _keyRepeat = new Dictionary<int, float>();

	private const string EditionNote = "That's the Nexus edition of the Mods menu. You have the website edition, which has everything the Nexus one has and updates itself from the website, so it isn't installed over it.";

	private bool _steamTyping;

	private static readonly (Key Key, int Vk)[] BrowserKeys = new(Key, int)[13]
	{
		((Key)65, 8),
		((Key)3, 9),
		((Key)2, 13),
		((Key)77, 13),
		((Key)67, 33),
		((Key)66, 34),
		((Key)69, 35),
		((Key)68, 36),
		((Key)61, 37),
		((Key)63, 38),
		((Key)62, 39),
		((Key)64, 40),
		((Key)71, 46)
	};

	private static readonly (Key Key, string Cmd)[] CtrlKeys = new(Key, string)[6]
	{
		((Key)15, "selectall"),
		((Key)17, "copy"),
		((Key)36, "paste"),
		((Key)38, "cut"),
		((Key)40, "undo"),
		((Key)39, "redo")
	};

	private static readonly Color CText = Hex(16775647);

	private static readonly Color CAccent = Hex(16433518);

	private static readonly Color CAccentHover = Hex(16765066);

	private static readonly Color CMuted = Hex(12170403);

	private static readonly Color CShade = Hex(1184798);

	private static readonly Color CPanel = Hex(1974832);

	private static readonly Color CField = Hex(2303796);

	private static readonly Color CRow = Hex(2501434);

	private static readonly Color CCard = Hex(2896449);

	private static readonly Color CLine = Hex(3948884);

	private static readonly Color CEdge = Hex(5528691);

	private static readonly Color CGood = Hex(3454244);

	private static readonly Color CWarn = Hex(15905344);

	private static readonly Color CBad = Hex(15755866);

	private static readonly Color CInk = Hex(1974832);

	private const int TabInstalled = 0;

	private const int TabBrowse = 1;

	private const int TabChanges = 2;

	private const int TabProfiles = 3;

	private const int TabMultiplayer = 4;

	private const int TabActivity = 5;

	private const int TabSite = 6;

	private const int TabPacks = 7;

	private const int TabSettings = 8;

	private const int TabAuthor = 9;

	private const int TabPerformance = 10;

	private static readonly int[] TabOrder = new int[11]
	{
		6, 7, 1, 0, 9, 3, 4, 2, 5, 10,
		8
	};

	private readonly ModManagerPlugin _host;

	private readonly ModCatalog _cat;

	private int _tab = 6;

	private CanvasGroup _blocked;

	private CanvasGroup _hidden;

	private bool _blockedWas;

	private float _hiddenAlpha = 1f;

	private string _siteSearch = "";

	private int _siteSort;

	private string _siteCategory;

	private bool _siteSearched;

	private bool _siteLoading;

	private bool _siteEnter;

	private string _siteError;

	private readonly List<SiteMod> _siteResults = new List<SiteMod>();

	private Dictionary<string, int> _siteCounts = new Dictionary<string, int>();

	private int _siteTotal;

	private int _sitePage;

	private SiteDetails _siteDetails;

	private int _siteDetailsLoading;

	private float _siteScroll;

	private string _search = "";

	private int _sort;

	private string _category;

	private bool _searchedOnce;

	private readonly List<NexusMod> _results = new List<NexusMod>();

	private int _total;

	private int _fetched;

	private int _skipped;

	private bool _moreOnNexus;

	private bool _loading;

	private string _error;

	private bool _checkedUpdates;

	private bool _enterPressed;

	private bool _textHooked;

	private float _scrollY;

	private bool _dragBar;

	private ModEntry _confirm;

	private float _confirmUntil;

	private readonly List<(string Text, bool Good, float Until)> _toasts = new List<(string, bool, float)>();

	private Sprite _logo;

	private Rect _logoRect;

	private bool _logoFromGame;

	private float _s = 1f;

	private float _styleScale = -1f;

	private Font _font;

	private GUIStyle _body;

	private GUIStyle _bold;

	private GUIStyle _small;

	private GUIStyle _smallBold;

	private GUIStyle _nav;

	private GUIStyle _h2;

	private GUIStyle _wrap;

	private GUIStyle _wrapSmall;

	private GUIStyle _invisible;

	private Texture2D _px;

	private Texture2D _shade;

	private CursorLockMode _cursorLock;

	private EventSystem _events;

	private bool _eventsWas;

	private EventSystem _restoreEvents;

	private float _openedAt;

	private bool _cursorVisible;

	private bool _cursorSaved;

	private NexusDetails _details;

	private int _detailsLoading;

	private string _detailsError;

	private float _browseScroll;

	private string _filter = "";

	private readonly HashSet<string> _expanded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, (float Until, bool Has)> _hasSettings = new Dictionary<string, (float, bool)>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, (float Until, List<StartupProblem> List)> _problems = new Dictionary<string, (float, List<StartupProblem>)>(StringComparer.OrdinalIgnoreCase);

	private ModEntry _settingsFor;

	private List<ModSettings> _settings;

	private float _installedScroll;

	private Setting _editing;

	private Setting _capturing;

	private Setting _dragging;

	private ModSettings _editingOwner;

	private ModSettings _capturingOwner;

	private ModSettings _draggingOwner;

	private string _editText = "";

	private double _dragValue;

	private string _settingsFilter = "";

	private bool _confirmReset;

	private int _activityView;

	private string _confirmRestore;

	private List<SharedMod> _pasted;

	private int _mpView;

	private LobbyInfo _matchPreview;

	private string _matchName;

	private string _pastedError;

	private bool _naming;

	private string _profileName = "";

	private string _confirmProfile;

	private bool _padMode;

	private Rect _focus;

	private bool _hasFocus;

	private int _navDir = -1;

	private bool _navActivate;

	private float _navRepeat;

	private float _holdOpen;

	private readonly List<(Rect R, Rect View, bool InScroll)> _navNow = new List<(Rect, Rect, bool)>();

	private List<(Rect R, Rect View, bool InScroll)> _navLast = new List<(Rect, Rect, bool)>();

	private Rect _curView;

	private bool _inScroll;

	private int _checksLeft;

	private int _checkRound;

	private int _slowDraws;

	private long _leftTicks;

	private int _rehearsePart;

	private int _nexusDetailTab;

	private int _nexusViewer = -1;

	private bool _nexusListsAsked;

	private int _nexusBusy;

	private string _confirmDelete;

	private float _limitsDueAt;

	private static readonly int[] SpaceSteps = new int[9] { 0, 100, 250, 500, 1000, 2000, 5000, 10000, 20000 };

	private int _warmStep;

	/// <summary>Whether the menu has anything to draw while closed: messages on screen, or styles still to prepare.</summary>
	internal bool DrawsWhileClosed => _toasts.Count > 0 || _warmStep >= 0;

	private float _warmScale = -1f;

	private GUIContent _warmContent;

	private static string _warmChars;

	private static readonly Dictionary<(GUIStyle, string, int), float> HeightMemo = new Dictionary<(GUIStyle, string, int), float>();

	private static readonly Dictionary<(GUIStyle, string), Vector2> SizeMemo = new Dictionary<(GUIStyle, string), Vector2>();

	private static float _memoScale = -1f;

	private readonly List<SitePack> _packs = new List<SitePack>();

	private bool _packsLoading;

	private bool _packsLoaded;

	private bool _packsMineView;

	private string _packsError;

	private SitePack _pack;

	private int _packLoading;

	private int _packBusy;

	private bool _packEditing;

	private bool _packNaming;

	private int _packRenaming;

	private string _packName = "";

	private bool _packFromInstalled = true;

	private string _packSearch = "";

	private bool _packSearchEnter;

	private bool _packSearching;

	private readonly List<SiteMod> _packFound = new List<SiteMod>();

	private readonly List<NexusMod> _packNexusFound = new List<NexusMod>();

	private float _packDeleteArmed;

	private float _packListScroll;

	private const int NexusLoaderId = 7;

	private GUIStyle _perfRight;

	private GUIStyle _perfRightBold;

	private float _perfStyleScale = -1f;

	private int _siteHidden;

	private int _siteDetailTab;

	private List<int> _siteMissingNexus = new List<int>();

	private int _siteViewer = -1;

	private int _siteInstalling;

	private List<int> _siteMissing = new List<int>();

	private int _siteSubscribing;

	private bool _siteAskAccount;

	private int _siteEndorsing;

	private Dictionary<int, Action> _afterSiteInstall = new Dictionary<int, Action>();

	public bool IsOpen { get; private set; }

	public bool OpenedFromMainMenu { get; private set; }

	public bool OpenedFromPause { get; private set; }

	public bool CheckedUpdates => _checkedUpdates && Time.realtimeSinceStartup - _checkedAt < 900f;

	/// <summary>When updates were last looked up: they're looked up again after 15 minutes, so a version released
	/// while the game runs shows up instead of the one known at start.</summary>
	private float _checkedAt;

	private void OpenAuthor(bool force)
	{
		if (!AuthorStats.Loading)
		{
			((MonoBehaviour)_host).StartCoroutine(AuthorStats.Load(force));
		}
	}

	private static string Plus(long n)
	{
		if (n <= 0)
		{
			if (n != 0L)
			{
				return "–";
			}
			return "0";
		}
		return "+" + Short(n);
	}

	private void DrawAuthor(Rect r)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_0349: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0448: Unknown result type (might be due to invalid IL or missing references)
		//IL_056c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0582: Unknown result type (might be due to invalid IL or missing references)
		//IL_0587: Unknown result type (might be due to invalid IL or missing references)
		//IL_0521: Unknown result type (might be due to invalid IL or missing references)
		//IL_052e: Unknown result type (might be due to invalid IL or missing references)
		//IL_061e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0620: Unknown result type (might be due to invalid IL or missing references)
		//IL_0667: Unknown result type (might be due to invalid IL or missing references)
		//IL_0679: Unknown result type (might be due to invalid IL or missing references)
		//IL_075e: Unknown result type (might be due to invalid IL or missing references)
		//IL_079e: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_083e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0882: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_08cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_08fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_094b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0944: Unknown result type (might be due to invalid IL or missing references)
		//IL_09dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a8a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a34: Unknown result type (might be due to invalid IL or missing references)
		PerfStyles();
		List<string> list = AuthorStats.Names();
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "My mods", _h2);
		if (list.Count > 0)
		{
			Lbl(new Rect(r.x, r.y + 38f * _s, r.width * 0.6f, 24f * _s), "by " + string.Join(", ", list.ToArray()), Tint(_small, CMuted));
		}
		float xMax = r.xMax;
		xMax -= 150f * _s;
		if (Btn(new Rect(xMax, r.y, 150f * _s, 40f * _s), AuthorStats.Loading ? "Loading…" : "Refresh", primary: false) && !AuthorStats.Loading)
		{
			OpenAuthor(force: true);
		}
		if (SiteAccount.Has)
		{
			string text = ((SiteAccount.Notifications > 0) ? $"Notifications ({SiteAccount.Notifications})" : "Notifications");
			float num = CS(_bold, Lang.C(text)).x + 44f * _s;
			xMax -= num + 10f * _s;
			if (Btn(new Rect(xMax, r.y, num, 40f * _s), text, SiteAccount.Notifications > 0))
			{
				((MonoBehaviour)_host).StartCoroutine(SiteAccount.OpenSignedIn("/notifications", delegate(bool ok, string msg)
				{
					if (msg.Length > 0)
					{
						Toast(msg, ok);
					}
				}));
			}
		}
		float num2 = r.y + 76f * _s;
		if (!AuthorStats.Loaded)
		{
			string text2 = (AuthorStats.Loading ? ("Looking up your mods on " + Community.HostName + " and Nexus Mods…") : ((AuthorStats.Error.Length > 0) ? AuthorStats.Error : "Press Refresh to look up your mods."));
			Lbl(new Rect(r.x, num2, r.width, 60f * _s), text2, Tint(_wrap, (AuthorStats.Error.Length > 0 && !AuthorStats.Loading) ? CWarn : CMuted));
			return;
		}
		List<AuthorMod> mods = AuthorStats.Mods;
		float num3 = (r.width - 42f * _s) / 4f;
		float num4 = 104f * _s;
		string text3 = (AuthorStats.ComparedWith.HasValue ? ("since " + AuthorStats.ComparedWith.Value.ToString("d MMM HH:mm")) : "from the next time you look");
		Card(new Rect(r.x, num2, num3, num4), "Downloads", Short(AuthorStats.TotalDownloads), (AuthorStats.WeekDownloads > 0) ? (Plus(AuthorStats.WeekDownloads) + " this week") : "this week: –");
		Card(new Rect(r.x + (num3 + 14f * _s), num2, num3, num4), "Endorsements", Short(AuthorStats.TotalEndorsements), (AuthorStats.WeekEndorsements > 0) ? (Plus(AuthorStats.WeekEndorsements) + " this week") : "this week: –");
		Card(new Rect(r.x + 2f * (num3 + 14f * _s), num2, num3, num4), "Mods", mods.Count.ToString(), $"{mods.Count((AuthorMod m) => m.OnSite)} on the site · {mods.Count((AuthorMod m) => m.OnNexus)} on Nexus");
		Card(new Rect(r.x + 3f * (num3 + 14f * _s), num2, num3, num4), "New since last time", AuthorStats.ComparedWith.HasValue ? Plus(AuthorStats.NewDownloads) : "–", AuthorStats.ComparedWith.HasValue ? ("downloads · " + Plus(AuthorStats.NewEndorsements) + " endorsements, " + text3) : text3);
		num2 += num4 + 16f * _s;
		string text4 = string.Join("  ", new string[2]
		{
			AuthorStats.Error,
			AuthorStats.NexusNote
		}.Where((string n) => n.Length > 0).ToArray());
		if (text4.Length > 0)
		{
			Lbl(new Rect(r.x, num2, r.width, 24f * _s), text4, Tint(_small, CWarn));
			num2 += 28f * _s;
		}
		Rect view = default(Rect);
		view = new Rect(r.x, num2, r.width, r.yMax - num2);
		Rect val = BeginScroll(view, (float)mods.Count * 82f * _s);
		float width = val.width;
		float num5 = width * 0.36f;
		float num6 = 110f * _s;
		float num7 = 18f * _s;
		float num8 = val.y;
		Rect r2 = default(Rect);
		foreach (AuthorMod item in mods)
		{
			r2 = new Rect(0f, num8, width, 74f * _s);
			if (r2.yMax > -20f && r2.y < view.height + 20f)
			{
				Fill(r2, CRow, 12f * _s);
				Lbl(new Rect(num7, r2.y + 8f * _s, num5 - 20f * _s, 28f * _s), item.Name, Tint(_bold, CText));
				string text5 = (item.OnSite ? "Website" : "") + ((item.OnSite && item.OnNexus) ? " + " : "") + (item.OnNexus ? "Nexus" : "");
				string text6 = ((item.Updated > 0) ? ("   ·   updated " + new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(item.Updated).ToLocalTime().ToString("d MMM yyyy")) : "");
				Lbl(new Rect(num7, r2.y + 38f * _s, num5 - 20f * _s, 26f * _s), ((item.Version.Length > 0) ? ("v" + item.Version + "   ·   ") : "") + text5 + text6, Tint(_small, CMuted));
				float num9 = num5;
				Stat(new Rect(num9, r2.y, num6, r2.height), "Downloads", Short(item.Downloads), (item.OnSite && item.OnNexus) ? (Short(item.SiteDownloads) + " + " + Short(item.NexusDownloads)) : "");
				num9 += num6;
				Stat(new Rect(num9, r2.y, num6, r2.height), "Endorsed", Short(item.Endorsements), "");
				num9 += num6;
				Stat(new Rect(num9, r2.y, num6, r2.height), "This week", Plus(item.WeekDownloads), (item.WeekEndorsements > 0) ? (Plus(item.WeekEndorsements) + " endorsed") : "", (item.WeekDownloads > 0) ? CGood : CMuted);
				num9 += num6;
				Stat(new Rect(num9, r2.y, num6, r2.height), "New", Plus(item.NewDownloads), (item.NewEndorsements > 0) ? (Plus(item.NewEndorsements) + " endorsed") : "", (item.NewDownloads > 0) ? CAccent : CMuted);
				num9 += num6 + 10f * _s;
				float num10 = width - 14f * _s;
				float num11 = r2.y + (r2.height - 38f * _s) / 2f;
				if (item.OnNexus)
				{
					num10 -= 86f * _s;
					if (Btn(new Rect(num10, num11, 86f * _s, 38f * _s), "Bugs", primary: false))
					{
						Application.OpenURL(item.NexusPage + "?tab=bugs");
					}
					num10 -= 96f * _s;
					if (Btn(new Rect(num10, num11, 90f * _s, 38f * _s), "Nexus", primary: false))
					{
						Application.OpenURL(item.NexusPage);
					}
				}
				if (item.OnSite)
				{
					num10 -= 96f * _s;
					if (Btn(new Rect(num10, num11, 90f * _s, 38f * _s), "Site", primary: false))
					{
						Application.OpenURL(item.SitePage.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? item.SitePage : (Community.Site + "mod/" + item.SiteId));
					}
				}
			}
			num8 += 82f * _s;
		}
		EndScroll();
	}

	private void Card(Rect r, string title, string big, string small)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		Fill(r, CCard, 14f * _s);
		Lbl(new Rect(r.x + 16f * _s, r.y + 10f * _s, r.width - 32f * _s, 22f * _s), title, Tint(_small, CMuted));
		Lbl(new Rect(r.x + 16f * _s, r.y + 32f * _s, r.width - 32f * _s, 40f * _s), big, Tint(Size(_bold, 30), CAccent));
		Lbl(new Rect(r.x + 16f * _s, r.y + 74f * _s, r.width - 32f * _s, 22f * _s), small, Tint(_small, CText));
	}

	private void Stat(Rect r, string label, string value, string under, Color? color = null)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y + 6f * _s, r.width - 12f * _s, 20f * _s), label, _perfRightBold);
		Lbl(new Rect(r.x, r.y + 26f * _s, r.width - 12f * _s, 26f * _s), value, Tint(_perfRight, (Color)(((Color?)color) ?? CText)));
		if (under.Length > 0)
		{
			Lbl(new Rect(r.x, r.y + 50f * _s, r.width - 12f * _s, 20f * _s), under, Tint(_perfRight, CMuted));
		}
	}

	private void BrowseNexus(List<(int ModId, int FileId)> items, string what)
	{
		if (items.Any(((int ModId, int FileId) i) => i.ModId == 51))
		{
			Toast("That's the Nexus edition of the Mods menu. You have the website edition, which has everything the Nexus one has and updates itself from the website, so it isn't installed over it.", good: true);
		}
		items = (from i in items
			where i.ModId > 0 && i.ModId != 51
			group i by i.ModId into g
			select g.First()).ToList();
		if (items.Count != 0)
		{
			SaveBackups.Create("before installing " + what, automatic: true);
			Activity.Add("Installing " + what + " from Nexus in the Mods menu's browser");
			_browserCloseTicket++;
			_browserQueue.Clear();
			_browserQueue.AddRange(items);
			_browserDone = 0;
			_browserTotal = items.Count;
			_browserOpen = true;
			_browserError = "";
			_browserOpenedAt = Time.unscaledTime;
			ResetBrowserOverlays();
			_browserStatus = "Opening Nexus…";
			_browserStatusGood = true;
			if (InGameBrowser.Installed)
			{
				NextInBrowser();
			}
		}
	}

	private void OpenNexusHere()
	{
		_browserCloseTicket++;
		_browserQueue.Clear();
		_browserNow = (ModId: 0, FileId: 0);
		_browserDone = 0;
		_browserTotal = 0;
		_browserOpen = true;
		_browserError = "";
		_browserOpenedAt = Time.unscaledTime;
		ResetBrowserOverlays();
		_browserStatus = "Open a mod, go to its Files tab and press the download button: the Mods menu installs it.";
		_browserStatusGood = true;
		if (InGameBrowser.Installed)
		{
			int num = Mathf.Max(800, Screen.width - (int)(460f * _s));
			int num2 = Mathf.Max(500, Screen.height - (int)(260f * _s));
			if (!InGameBrowser.Open("https://www.nexusmods.com/games/nomaddrive/mods", num, num2, out var error))
			{
				_browserError = "The browser didn't start: " + error;
				return;
			}
			_sentW = num;
			_sentH = num2;
		}
	}

	private static string NexusFilesUrl(int modId, int fileId)
	{
		return string.Format("https://www.nexusmods.com/{0}/mods/{1}?tab=files", "nomaddrive", modId) + ((fileId > 0) ? ("&file_id=" + fileId) : "");
	}

	private void NextInBrowser()
	{
		if (_browserQueue.Count != 0)
		{
			_browserCloseTicket++;
			_browserNow = _browserQueue[0];
			_browserQueue.RemoveAt(0);
			if (_browserNow.FileId > 0)
			{
				OpenInBrowser();
				return;
			}
			_browserStatus = "Finding the newest file…";
			_browserStatusGood = true;
			((MonoBehaviour)_host).StartCoroutine(FindNewestFile(_browserNow.ModId));
		}
	}

	private IEnumerator FindNewestFile(int modId)
	{
		List<NexusFileInfo> files = new List<NexusFileInfo>();
		yield return Nexus.Files(modId, delegate(List<NexusFileInfo> l)
		{
			files = l;
		});
		if (_browserNow.ModId == modId && _browserOpen)
		{
			NexusFileInfo nexusFileInfo = files.FirstOrDefault((NexusFileInfo x) => x.Category == "MAIN") ?? files.FirstOrDefault((NexusFileInfo x) => x.Category != "ARCHIVED" && x.Category != "OLD_VERSION") ?? files.FirstOrDefault();
			if (nexusFileInfo != null)
			{
				_browserNow = (ModId: modId, FileId: nexusFileInfo.Id);
			}
			OpenInBrowser();
		}
	}

	private void OpenInBrowser()
	{
		string url = NexusFilesUrl(_browserNow.ModId, _browserNow.FileId);
		int num = Mathf.Max(640, (int)_browserRect.width);
		int num2 = Mathf.Max(400, (int)_browserRect.height);
		if (_browserRect.width < 10f)
		{
			num = Mathf.Max(800, Screen.width - (int)(460f * _s));
			num2 = Mathf.Max(500, Screen.height - (int)(260f * _s));
		}
		if (!InGameBrowser.Open(url, num, num2, out var error))
		{
			_browserError = "The browser didn't start: " + error;
			ModManagerPlugin.Log.LogWarning((object)("In-game browser: " + error));
			return;
		}
		_sentW = num;
		_sentH = num2;
		string t = ((_browserNow.FileId > 0) ? "press the download button on this page." : "pick a file and press its download button.");
		_browserStatus = ((_browserTotal > 1) ? $"{_browserDone + 1} of {_browserTotal}: " : "") + Cap1(t);
		_browserStatusGood = true;
		_browserPrompt = _browserNow.FileId > 0;
		InGameBrowser.Account = "";
	}

	private string DownloadPrompt()
	{
		string text = ((_browserTotal > 1) ? $"{_browserDone + 1} of {_browserTotal}: " : "");
		return InGameBrowser.Account switch
		{
			"free" => text + "Press Slow download on this page. Nexus makes free accounts wait a few seconds.", 
			"premium" => text + "Press Start download on this page.", 
			"signedout" => text + "Log in to Nexus first (top right of the page), then press the download button.", 
			_ => text + "Press the download button on this page.", 
		};
	}

	private static string Cap1(string t)
	{
		if (t.Length <= 0)
		{
			return t;
		}
		return char.ToUpperInvariant(t[0]) + t.Substring(1);
	}

	private void ResetBrowserOverlays()
	{
		_ctxOpen = false;
		_blockedUrl = "";
		_padClick = false;
		_padADown = false;
		_padCursorOn = false;
		_keyRepeat.Clear();
	}

	private bool BrowserDismiss()
	{
		if (_ctxOpen)
		{
			_ctxOpen = false;
			return true;
		}
		if (_blockedUrl.Length > 0)
		{
			_blockedUrl = "";
			return true;
		}
		return false;
	}

	private bool PadBtn(Rect r, string text, bool primary)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		bool flag = _padCursorOn && r.Contains(_padCursor);
		bool result = Btn(r, text, primary, flag);
		if (flag && _padClick)
		{
			_padClick = false;
			return true;
		}
		return result;
	}

	private void CloseBrowser()
	{
		_browserCloseTicket++;
		_browserOpen = false;
		ResetBrowserOverlays();
		_browserQueue.Clear();
		_browserInstalling = false;
		_browserPrompt = false;
		InGameBrowser.Close();
		_cat.RefreshNow();
	}

	private void NexusFallback()
	{
		List<int> list = (from i in new List<int> { _browserNow.ModId }.Concat(_browserQueue.Select(((int ModId, int FileId) q) => q.ModId))
			where i > 0
			select i).Distinct().ToList();
		CloseBrowser();
		if (list.Count != 0)
		{
			Application.OpenURL(NexusFilesUrl(list[0], 0));
			Toast("Opened the mod on Nexus in your web browser. Download it there and install it by hand, or try the Mods menu's browser again later.", good: false);
		}
	}

	private void DrawBrowser(Rect r)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		//IL_0390: Unknown result type (might be due to invalid IL or missing references)
		//IL_03be: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0462: Unknown result type (might be due to invalid IL or missing references)
		//IL_0464: Unknown result type (might be due to invalid IL or missing references)
		//IL_046a: Unknown result type (might be due to invalid IL or missing references)
		//IL_046c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0401: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Unknown result type (might be due to invalid IL or missing references)
		//IL_040d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0417: Expected O, but got Unknown
		//IL_0525: Unknown result type (might be due to invalid IL or missing references)
		//IL_0536: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_068d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0680: Unknown result type (might be due to invalid IL or missing references)
		//IL_06bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c2: Invalid comparison between Unknown and I4
		//IL_059d: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_073e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0746: Unknown result type (might be due to invalid IL or missing references)
		//IL_0650: Unknown result type (might be due to invalid IL or missing references)
		foreach (string item in InGameBrowser.Pump())
		{
			BrowserEvent(item);
		}
		_browserPanel = r;
		Rect val = default(Rect);
		val = new Rect(r.x, r.y, r.width, 44f * _s);
		float x = val.x;
		if (PadBtn(new Rect(x, val.y, 120f * _s, 40f * _s), "‹  Close", primary: false))
		{
			CloseBrowser();
			return;
		}
		x += 128f * _s;
		bool connected = InGameBrowser.Connected;
		if (connected)
		{
			if (PadBtn(new Rect(x, val.y, 48f * _s, 40f * _s), "←", primary: false) && InGameBrowser.CanBack)
			{
				InGameBrowser.Send("back");
			}
			x += 54f * _s;
			if (PadBtn(new Rect(x, val.y, 48f * _s, 40f * _s), "→", primary: false) && InGameBrowser.CanForward)
			{
				InGameBrowser.Send("fwd");
			}
			x += 54f * _s;
			if (PadBtn(new Rect(x, val.y, 96f * _s, 40f * _s), InGameBrowser.Loading ? "Stop" : "Reload", primary: false))
			{
				InGameBrowser.Send(InGameBrowser.Loading ? "stop" : "reload");
			}
			x += 102f * _s;
			if (PadBtn(new Rect(x, val.y, 90f * _s, 40f * _s), "Files", primary: false) && _browserNow.ModId > 0)
			{
				InGameBrowser.Send("nav " + NexusFilesUrl(_browserNow.ModId, _browserNow.FileId));
			}
			x += 98f * _s;
		}
		Rect r2 = default(Rect);
		r2 = new Rect(x, val.y, val.xMax - x, 40f * _s);
		Fill(r2, CField, 10f * _s);
		string s = InGameBrowser.Url.Replace("https://", "").Replace("www.", "");
		Lbl(new Rect(r2.x + 14f * _s, r2.y, r2.width - 28f * _s, r2.height), (InGameBrowser.Loading ? "Loading…  " : "") + Clip(s, 120), Tint(_small, CMuted));
		if (_browserPrompt)
		{
			_browserStatus = DownloadPrompt();
			_browserStatusGood = InGameBrowser.Account != "signedout";
		}
		Rect r3 = default(Rect);
		r3 = new Rect(r.x, val.yMax + 8f * _s, r.width, 30f * _s);
		if (InGameBrowser.Restarting)
		{
			Lbl(r3, "The browser stopped by itself. Starting it again on the same page…", Tint(_smallBold, CWarn));
		}
		else
		{
			Lbl(r3, _browserStatus, Tint(_smallBold, _browserStatusGood ? CText : CWarn));
		}
		if (_padCursorOn)
		{
			Lbl(new Rect(r3.x, r3.y, r3.width, r3.height), "A click   B back   X type   Y copy / paste   Start Enter   R stick scroll   ", Tint(new GUIStyle(_small)
			{
				alignment = (TextAnchor)5
			}, CMuted));
		}
		Rect val2 = default(Rect);
		val2 = new Rect(r.x, r3.yMax + 8f * _s, r.width, r.yMax - r3.yMax - 8f * _s);
		_browserRect = val2;
		Fill(val2, Color.white, 8f * _s);
		if (!InGameBrowser.Installed)
		{
			if (InGameBrowser.HasBase && !InGameBrowser.Fetching && !_browserAutoUpdate)
			{
				_browserAutoUpdate = true;
				((MonoBehaviour)_host).StartCoroutine(InGameBrowser.Fetch(delegate(bool ok, string msg)
				{
					_browserAutoUpdate = false;
					if (!ok)
					{
						Toast(msg, good: false);
					}
					else if (_browserOpen)
					{
						if (_browserQueue.Count > 0)
						{
							NextInBrowser();
						}
						else if (_browserNow.ModId > 0)
						{
							_browserQueue.Insert(0, _browserNow);
							NextInBrowser();
						}
						else
						{
							OpenNexusHere();
						}
					}
				}));
			}
			DrawBrowserSetup(val2);
			return;
		}
		if (_browserError.Length > 0)
		{
			Lbl(new Rect(val2.x + 30f * _s, val2.y + 30f * _s, val2.width - 60f * _s, 110f * _s), _browserError, Tint(_wrap, CInk));
			bool startNeedsDownload = InGameBrowser.StartNeedsDownload;
			float num = (float)(startNeedsDownload ? 230 : 160) * _s;
			if (PadBtn(new Rect(val2.x + 30f * _s, val2.y + 150f * _s, num, 42f * _s), startNeedsDownload ? "Download it again" : "Try again", primary: true))
			{
				_browserError = "";
				if (_browserNow.ModId > 0)
				{
					_browserQueue.Insert(0, _browserNow);
				}
				if (startNeedsDownload)
				{
					InGameBrowser.DownloadAgain();
				}
				else if (_browserQueue.Count > 0)
				{
					NextInBrowser();
				}
				else
				{
					OpenNexusHere();
				}
			}
			if (PadBtn(new Rect(val2.x + 40f * _s + num, val2.y + 150f * _s, 300f * _s, 42f * _s), "Open in my web browser", primary: false))
			{
				NexusFallback();
			}
			DrawPadCursor();
			return;
		}
		Texture2D texture = InGameBrowser.Texture;
		if ((Object)(object)texture != (Object)null)
		{
			GUI.DrawTexture(val2, (Texture)(object)texture, (ScaleMode)0, false);
		}
		else
		{
			Lbl(val2, InGameBrowser.Running ? "Opening Nexus Mods…" : "Starting the browser…", Center(_body, CInk));
		}
		if ((int)Event.current.type == 7 && connected && Time.unscaledTime - _sizeAt > 0.25f)
		{
			int num2 = Mathf.RoundToInt(val2.width);
			int num3 = Mathf.RoundToInt(val2.height);
			if (Mathf.Abs(num2 - _sentW) > 2 || Mathf.Abs(num3 - _sentH) > 2)
			{
				InGameBrowser.Resize(num2, num3);
				_sentW = num2;
				_sentH = num3;
				_sizeAt = Time.unscaledTime;
			}
		}
		DrawLinkNotice(val2);
		DrawContextMenu(val2);
		DrawPadCursor();
	}

	private void DrawLinkNotice(Rect page)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		if (_blockedUrl.Length == 0)
		{
			_blockedRect = default(Rect);
			return;
		}
		string s = _blockedUrl;
		try
		{
			s = new Uri(_blockedUrl).Host;
		}
		catch
		{
		}
		Rect val = default(Rect);
		val = new Rect(page.x + 16f * _s, page.y + 16f * _s, page.width - 32f * _s, 64f * _s);
		_blockedRect = val;
		Fill(val, CCard, 10f * _s);
		float num = 290f * _s;
		float num2 = 130f * _s;
		Lbl(new Rect(val.x + 16f * _s, val.y, val.width - num - num2 - 48f * _s, val.height), Lang.F("That link goes to {0}, outside Nexus Mods. It opens in your own web browser, not in here.", Clip(s, 60)), Tint(_wrap, CText));
		if (PadBtn(new Rect(val.xMax - num - num2 - 24f * _s, val.y + 11f * _s, num, 42f * _s), "Open in my web browser", primary: true))
		{
			if (_blockedUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || _blockedUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
			{
				Application.OpenURL(_blockedUrl);
			}
			_blockedUrl = "";
		}
		else if (PadBtn(new Rect(val.xMax - num2 - 12f * _s, val.y + 11f * _s, num2, 42f * _s), "Stay here", primary: false))
		{
			_blockedUrl = "";
		}
	}

	private void DrawContextMenu(Rect page)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_032a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0393: Unknown result type (might be due to invalid IL or missing references)
		Texture2D texture = InGameBrowser.Texture;
		if (!_ctxOpen || (Object)(object)texture == (Object)null)
		{
			_ctxRect = default(Rect);
			return;
		}
		List<(string, Action)> list = new List<(string, Action)>();
		if (_ctxSelection)
		{
			list.Add(("Copy", delegate
			{
				InGameBrowser.Send("copy");
			}));
		}
		if (_ctxEditable && _ctxSelection)
		{
			list.Add(("Cut", delegate
			{
				InGameBrowser.Send("cut");
			}));
		}
		if (_ctxEditable)
		{
			list.Add(("Paste", delegate
			{
				InGameBrowser.Send("paste");
			}));
		}
		list.Add(("Select all", delegate
		{
			InGameBrowser.Send("selectall");
		}));
		if (_ctxLink.Length > 0)
		{
			list.Add(("Copy link", delegate
			{
				InGameBrowser.Send("copylink");
			}));
			string link = _ctxLink;
			list.Add(("Open link in my web browser", delegate
			{
				Application.OpenURL(link);
			}));
		}
		if (!_ctxSelection && !_ctxEditable && _ctxLink.Length == 0 && InGameBrowser.CanBack)
		{
			list.Insert(0, ("Back", delegate
			{
				InGameBrowser.Send("back");
			}));
		}
		float num = 300f * _s;
		float num2 = 40f * _s;
		Vector2 val = default(Vector2);
		val = new Vector2(page.x + _ctxAt.x * page.width / (float)((Texture)texture).width, page.y + _ctxAt.y * page.height / (float)((Texture)texture).height);
		Rect val2 = default(Rect);
		val2 = new Rect(Mathf.Min(val.x, page.xMax - num - 6f * _s), Mathf.Min(val.y, page.yMax - (float)list.Count * (num2 + 4f * _s) - 14f * _s), num, (float)list.Count * (num2 + 4f * _s) + 8f * _s);
		_ctxRect = val2;
		Fill(new Rect(val2.x - 2f * _s, val2.y - 2f * _s, val2.width + 4f * _s, val2.height + 4f * _s), CEdge, 12f * _s);
		Fill(val2, CCard, 10f * _s);
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			if (PadBtn(new Rect(val2.x + 4f * _s, val2.y + 4f * _s + (float)num3 * (num2 + 4f * _s), num - 8f * _s, num2), list[num3].Item1, primary: false))
			{
				_ctxOpen = false;
				InGameBrowser.Send("focus 1");
				list[num3].Item2();
				break;
			}
		}
	}

	private void DrawPadCursor()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Invalid comparison between Unknown and I4
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		_padClick = false;
		if (_padCursorOn && (int)Event.current.type == 7)
		{
			Vector2 padCursor = _padCursor;
			float num = 11f * _s;
			Fill(new Rect(padCursor.x - num - 2f * _s, padCursor.y - num - 2f * _s, (num + 2f * _s) * 2f, (num + 2f * _s) * 2f), CInk, num + 2f * _s);
			Fill(new Rect(padCursor.x - num, padCursor.y - num, num * 2f, num * 2f), CAccent, num);
			Fill(new Rect(padCursor.x - 3f * _s, padCursor.y - 3f * _s, 6f * _s, 6f * _s), CInk, 3f * _s);
		}
	}

	private void DrawBrowserSetup(Rect page)
	{
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0284: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		Rect val = default(Rect);
		val = new Rect(page.x + 40f * _s, page.y + 40f * _s, page.width - 80f * _s, page.height - 80f * _s);
		Lbl(new Rect(val.x, val.y, val.width, 40f * _s), "Install Nexus mods without leaving the game", Tint(_h2, CInk));
		Lbl(new Rect(val.x, val.y + 50f * _s, val.width, 90f * _s), "The Mods menu shows Nexus Mods in its own browser. You sign in to Nexus there and press the download button, and the menu installs the mod. The browser is a one-time download from this project's GitHub (about 170 MB, checked against GitHub's checksum).", Tint(_wrap, CInk));
		if (InGameBrowser.Fetching)
		{
			Rect r = default(Rect);
			r = new Rect(val.x, val.y + 160f * _s, Mathf.Min(560f * _s, val.width), 36f * _s);
			Fill(r, new Color(0.85f, 0.85f, 0.85f), 10f * _s);
			Fill(new Rect(r.x, r.y, r.width * InGameBrowser.FetchProgress, r.height), CAccent, 10f * _s);
			Lbl(new Rect(val.x, r.yMax + 10f * _s, val.width, 30f * _s), InGameBrowser.FetchStatus, Tint(_small, CInk));
			return;
		}
		if (InGameBrowser.FetchStatus.Length > 0)
		{
			Lbl(new Rect(val.x, val.y + 140f * _s, val.width, 30f * _s), InGameBrowser.FetchStatus, Tint(_smallBold, new Color(0.75f, 0.2f, 0.15f)));
		}
		if (PadBtn(new Rect(val.x, val.y + 180f * _s, 260f * _s, 46f * _s), "Get the browser", primary: true))
		{
			((MonoBehaviour)_host).StartCoroutine(InGameBrowser.Fetch(delegate(bool ok, string msg)
			{
				if (ok)
				{
					if (_browserOpen)
					{
						if (_browserQueue.Count > 0)
						{
							NextInBrowser();
						}
						else
						{
							OpenNexusHere();
						}
					}
				}
				else
				{
					Toast(msg, good: false);
				}
			}));
		}
		if (PadBtn(new Rect(val.x + 272f * _s, val.y + 180f * _s, 300f * _s, 46f * _s), "Open in my web browser", primary: false))
		{
			NexusFallback();
		}
		DrawPadCursor();
	}

	private void BrowserEvent(string e)
	{
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		if (e.StartsWith("dl-start "))
		{
			_browserCloseTicket++;
			_browserPrompt = false;
			_browserStatus = "Downloading " + e.Substring(9) + "…";
			_browserStatusGood = true;
		}
		else if (e.StartsWith("dl-progress "))
		{
			string[] array = e.Split(new char[1] { ' ' });
			if (array.Length > 1 && int.TryParse(array[1], out var result) && result >= 0)
			{
				_browserStatus = $"Downloading… {result}%" + ((array.Length > 2 && long.TryParse(array[2], out var result2)) ? $"  ({(float)result2 / 1048576f:0.0} MB)" : "");
			}
		}
		else if (e.StartsWith("dl-error "))
		{
			_browserPrompt = false;
			_browserStatus = e.Substring(9);
			_browserStatusGood = false;
		}
		else if (e.StartsWith("dl-done "))
		{
			string[] array2 = e.Substring(8).Split(new char[1] { '\t' });
			if (array2.Length >= 3)
			{
				((MonoBehaviour)_host).StartCoroutine(InstallDownloaded(array2[0], array2[1], array2[2]));
			}
		}
		else if (e.StartsWith("blocked "))
		{
			_blockedUrl = e.Substring(8).Trim();
		}
		else if (e.StartsWith("ctx "))
		{
			int num = e.IndexOf('\t');
			string[] array3 = ((num >= 0) ? e.Substring(4, num - 4) : e.Substring(4)).Split(new char[1] { ' ' });
			_ctxLink = ((num >= 0) ? e.Substring(num + 1).Trim() : "");
			if (!_ctxLink.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !_ctxLink.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
			{
				_ctxLink = "";
			}
			int.TryParse((array3.Length != 0) ? array3[0] : "", out var result3);
			int.TryParse((array3.Length > 1) ? array3[1] : "", out var result4);
			_ctxAt = new Vector2((float)result3, (float)result4);
			_ctxEditable = array3.Length > 2 && array3[2] == "1";
			_ctxSelection = array3.Length > 3 && array3[3] == "1";
			_ctxOpen = true;
		}
		else if (e.StartsWith("closed ") && _browserOpen && _browserError.Length == 0)
		{
			_browserError = "The browser closed (" + e.Substring(7) + ").";
		}
	}

	private IEnumerator InstallDownloaded(string path, string original, string pageUrl)
	{
		if (_browserInstalling)
		{
			yield break;
		}
		_browserInstalling = true;
		try
		{
			int modId = InGameBrowser.ModIdOf(pageUrl);
			if (modId == 0)
			{
				modId = _browserNow.ModId;
			}
			switch (modId)
			{
			case 51:
				_browserStatus = "That's the Nexus edition of the Mods menu. You have the website edition, which has everything the Nexus one has and updates itself from the website, so it isn't installed over it.";
				_browserStatusGood = false;
				yield break;
			case 0:
				_browserStatus = "Download mods from their own page on Nexus (the Files tab), so the menu knows which mod it is.";
				_browserStatusGood = false;
				yield break;
			}
			int fileId = InGameBrowser.FileIdOf(pageUrl);
			if (fileId == 0 && modId == _browserNow.ModId)
			{
				fileId = _browserNow.FileId;
			}
			_browserStatus = "Installing…";
			_browserStatusGood = true;
			string name = "";
			string author = "";
			string modVersion = "";
			yield return Nexus.Info(modId, delegate(string n, string a, string v)
			{
				name = n;
				author = a;
				modVersion = v;
			});
			List<NexusFileInfo> files = new List<NexusFileInfo>();
			yield return Nexus.Files(modId, delegate(List<NexusFileInfo> l)
			{
				files = l;
			});
			string stem = Path.GetFileNameWithoutExtension(original).ToLowerInvariant();
			NexusFileInfo nexusFileInfo = files.FirstOrDefault((NexusFileInfo f) => f.Id == fileId && fileId > 0) ?? files.FirstOrDefault((NexusFileInfo f) => f.FileName.Length > 0 && stem.StartsWith(Path.GetFileNameWithoutExtension(f.FileName).ToLowerInvariant())) ?? files.FirstOrDefault((NexusFileInfo f) => f.Category == "MAIN");
			if (name.Length == 0)
			{
				name = Path.GetFileNameWithoutExtension(original);
			}
			string text = ((nexusFileInfo != null && nexusFileInfo.Version.Length > 0) ? nexusFileInfo.Version : modVersion);
			string text2 = null;
			bool flag;
			try
			{
				flag = Community.InstallNexusFile(path, modId, nexusFileInfo?.Id ?? fileId, name, author, text, original);
			}
			catch (Exception ex)
			{
				flag = false;
				text2 = ex.Message;
				ModManagerPlugin.Log.LogWarning((object)("Installing " + name + " from the browser: " + ex));
			}
			try
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			catch
			{
			}
			_cat.RefreshNow();
			if (text2 != null)
			{
				_browserStatus = "Couldn't install " + name + ": " + text2;
				_browserStatusGood = false;
				yield break;
			}
			_browserDone++;
			string text3 = name + " v" + text.TrimStart('v', 'V') + " is installed" + (flag ? " — it replaces files in use, so it switches over when you restart." : ".");
			Toast(text3, good: true);
			if (_browserQueue.Count > 0)
			{
				_browserStatus = text3 + " Next one…";
				NextInBrowser();
			}
			else if (_browserTotal > 0 && (_host.BrowserCloseWhenDone?.Value ?? true))
			{
				_browserStatus = text3 + ((_browserTotal > 1) ? $" All {_browserDone} done." : "") + " Closing the browser…";
				((MonoBehaviour)_host).StartCoroutine(CloseBrowserSoon(++_browserCloseTicket));
			}
			else
			{
				_browserStatus = text3 + ((_browserTotal > 1) ? $" All {_browserDone} done. Close the browser when you're ready." : " Close the browser when you're ready.");
			}
		}
		finally
		{
			_browserInstalling = false;
		}
	}

	private IEnumerator CloseBrowserSoon(int ticket)
	{
		float until = Time.unscaledTime + 1.5f;
		while (Time.unscaledTime < until)
		{
			yield return null;
		}
		if (ticket == _browserCloseTicket && _browserOpen && !_browserInstalling && _browserQueue.Count <= 0)
		{
			CloseBrowser();
		}
	}

	private bool BrowserInput(Keyboard kb, Gamepad pad)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0374: Unknown result type (might be due to invalid IL or missing references)
		//IL_0495: Unknown result type (might be due to invalid IL or missing references)
		//IL_049a: Unknown result type (might be due to invalid IL or missing references)
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b8: Expected I4, but got Unknown
		//IL_03c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d2: Expected I4, but got Unknown
		//IL_045c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0463: Expected I4, but got Unknown
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_041f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0431: Expected I4, but got Unknown
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
		BrowserPad(pad);
		if (!InGameBrowser.Connected || _browserRect.width < 10f || (Object)(object)InGameBrowser.Texture == (Object)null)
		{
			return true;
		}
		Mouse val = null;
		try
		{
			val = Mouse.current;
		}
		catch
		{
		}
		int num = KeyMods(kb);
		Vector2 gui;
		bool flag;
		bool flag2;
		int px;
		int py;
		int held;
		if (val != null)
		{
			Vector2 val2 = ((InputControl<Vector2>)(object)((Pointer)val).position).ReadValue();
			gui = new Vector2(val2.x, (float)Screen.height - val2.y);
			Vector2 val3 = gui - _lastMouse;
			if (val3.sqrMagnitude > 16f && _lastMouse.x >= 0f)
			{
				_padCursorOn = false;
			}
			flag = OverOverlay(gui);
			flag2 = _browserRect.Contains(gui) && !flag;
			(int, int) tuple = PagePoint(gui);
			px = tuple.Item1;
			py = tuple.Item2;
			held = num | (val.leftButton.isPressed ? 16 : 0) | (val.rightButton.isPressed ? 64 : 0);
			if (!_padCursorOn)
			{
				if (flag2)
				{
					val3 = gui - _lastMouse;
					if (val3.sqrMagnitude > 0.5f)
					{
						InGameBrowser.Send($"move {px} {py} {held}");
						goto IL_01e8;
					}
				}
				if (!flag2 && _browserRect.Contains(_lastMouse) && !OverOverlay(_lastMouse))
				{
					InGameBrowser.Send($"leave {px} {py} {held}");
				}
			}
			goto IL_01e8;
		}
		goto IL_0351;
		IL_01e8:
		_lastMouse = gui;
		if (_ctxOpen && !flag && (val.leftButton.wasPressedThisFrame || val.rightButton.wasPressedThisFrame))
		{
			_ctxOpen = false;
		}
		if (flag2)
		{
			if (val.leftButton.wasPressedThisFrame)
			{
				Click(0, up: false);
			}
			if (val.leftButton.wasReleasedThisFrame)
			{
				Click(0, up: true);
			}
			if (val.rightButton.wasPressedThisFrame)
			{
				Click(1, up: false);
			}
			if (val.rightButton.wasReleasedThisFrame)
			{
				Click(1, up: true);
			}
			if (val.middleButton.wasPressedThisFrame)
			{
				Click(2, up: false);
			}
			if (val.middleButton.wasReleasedThisFrame)
			{
				Click(2, up: true);
			}
			Vector2 val4 = ((InputControl<Vector2>)(object)val.scroll).ReadValue();
			if (Mathf.Abs(val4.y) > 0.01f || Mathf.Abs(val4.x) > 0.01f)
			{
				InGameBrowser.Send($"wheel {px} {py} {Mathf.RoundToInt(Notches(val4.x))} {Mathf.RoundToInt(Notches(val4.y))} {num}");
			}
		}
		goto IL_0351;
		IL_0351:
		if (kb == null)
		{
			return true;
		}
		(Key, int)[] browserKeys = BrowserKeys;
		for (int i = 0; i < browserKeys.Length; i++)
		{
			var (val5, num2) = browserKeys[i];
			KeyControl val6;
			try
			{
				val6 = kb[val5];
			}
			catch
			{
				continue;
			}
			float value;
			if (((ButtonControl)val6).wasPressedThisFrame)
			{
				PressKey(num2, num);
				_keyRepeat[(int)val5] = Time.unscaledTime + 0.45f;
			}
			else if (((ButtonControl)val6).isPressed && _keyRepeat.TryGetValue((int)val5, out value) && Time.unscaledTime >= value && num2 != 13)
			{
				InGameBrowser.Send($"key down {num2} {num}");
				if (num2 == 8)
				{
					InGameBrowser.Send($"char 8 {num}");
				}
				_keyRepeat[(int)val5] = Time.unscaledTime + 0.04f;
			}
			if (((ButtonControl)val6).wasReleasedThisFrame)
			{
				InGameBrowser.Send($"key up {num2} {num}");
				_keyRepeat.Remove((int)val5);
			}
		}
		if ((num & 4) != 0 && (num & 8) == 0)
		{
			(Key, string)[] ctrlKeys = CtrlKeys;
			for (int i = 0; i < ctrlKeys.Length; i++)
			{
				var (val7, text) = ctrlKeys[i];
				KeyControl val8;
				try
				{
					val8 = kb[val7];
				}
				catch
				{
					continue;
				}
				if (((ButtonControl)val8).wasPressedThisFrame)
				{
					InGameBrowser.Send((text == "undo" && (num & 2) != 0) ? "redo" : text);
				}
			}
		}
		return true;
		void Click(int button, bool up)
		{
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0023: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			int clickCount;
			if (!up)
			{
				if (Time.unscaledTime - _lastClickAt < 0.4f)
				{
					Vector2 val9 = gui - _lastClickPos;
					if (val9.sqrMagnitude < 36f)
					{
						clickCount = _clickCount + 1;
						goto IL_0042;
					}
				}
				clickCount = 1;
				goto IL_0042;
			}
			goto IL_0068;
			IL_0068:
			InGameBrowser.Send(string.Format("{0} {1} {2} {3} {4} {5}", up ? "up" : "down", px, py, button, Mathf.Clamp(_clickCount, 1, 3), held));
			return;
			IL_0042:
			_clickCount = clickCount;
			_lastClickAt = Time.unscaledTime;
			_lastClickPos = gui;
			InGameBrowser.Send("focus 1");
			goto IL_0068;
		}
		static float Notches(float v)
		{
			if (!(Mathf.Abs(v) < 10f))
			{
				return v;
			}
			return v * 120f;
		}
	}

	private static int KeyMods(Keyboard kb)
	{
		int num = 0;
		if (kb == null)
		{
			return 0;
		}
		try
		{
			if (kb.shiftKey.isPressed)
			{
				num |= 2;
			}
			if (kb.ctrlKey.isPressed)
			{
				num |= 4;
			}
			if (kb.altKey.isPressed)
			{
				num |= 8;
			}
		}
		catch
		{
		}
		return num;
	}

	private static void PressKey(int vk, int mods)
	{
		InGameBrowser.Send($"key down {vk} {mods}");
		if (vk == 13 || vk == 8 || vk == 9)
		{
			InGameBrowser.Send($"char {vk} {mods}");
		}
	}

	private (int X, int Y) PagePoint(Vector2 gui)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		Texture2D texture = InGameBrowser.Texture;
		if ((Object)(object)texture == (Object)null || _browserRect.width < 1f)
		{
			return (X: 0, Y: 0);
		}
		return (X: Mathf.RoundToInt((gui.x - _browserRect.x) * (float)((Texture)texture).width / _browserRect.width), Y: Mathf.RoundToInt((gui.y - _browserRect.y) * (float)((Texture)texture).height / _browserRect.height));
	}

	private bool OverOverlay(Vector2 gui)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		if (!_ctxOpen || !_ctxRect.Contains(gui))
		{
			if (_blockedUrl.Length > 0)
			{
				return _blockedRect.Contains(gui);
			}
			return false;
		}
		return true;
	}

	private void BrowserPad(Gamepad pad)
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_04db: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0410: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_041a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0451: Unknown result type (might be due to invalid IL or missing references)
		//IL_04be: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d3: Unknown result type (might be due to invalid IL or missing references)
		if (pad == null)
		{
			return;
		}
		float num = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
		bool flag = Time.unscaledTime - _browserOpenedAt > 0.3f;
		Rect panel = (Rect)((_browserPanel.width > 10f) ? _browserPanel : new Rect(0f, 0f, (float)Screen.width, (float)Screen.height));
		Vector2 val = ((InputControl<Vector2>)(object)pad.leftStick).ReadValue();
		float magnitude = val.magnitude;
		if (magnitude > 0.15f)
		{
			Wake();
			float num2 = Mathf.Lerp(160f, 1500f, (magnitude - 0.15f) / 0.85f * ((magnitude - 0.15f) / 0.85f)) * _s;
			Vector2 padCursor = _padCursor;
			Vector2 val2 = new Vector2(val.x, 0f - val.y);
			_padCursor = padCursor + val2.normalized * num2 * Mathf.Min(1f, magnitude) * num;
			_padCursor.x = Mathf.Clamp(_padCursor.x, panel.x, panel.xMax - 1f);
			_padCursor.y = Mathf.Clamp(_padCursor.y, panel.y, panel.yMax - 1f);
		}
		bool flag2 = InGameBrowser.Connected && (Object)(object)InGameBrowser.Texture != (Object)null && _browserRect.width > 10f;
		bool flag3 = flag2 && _browserRect.Contains(_padCursor) && !OverOverlay(_padCursor);
		var (num3, num4) = PagePoint(_padCursor);
		if (magnitude > 0.15f && flag3)
		{
			InGameBrowser.Send($"move {num3} {num4} {(_padADown ? 16 : 0)}");
		}
		if (pad.buttonSouth.wasPressedThisFrame && flag)
		{
			Wake();
			if (flag3)
			{
				if (_ctxOpen)
				{
					_ctxOpen = false;
				}
				InGameBrowser.Send("focus 1");
				InGameBrowser.Send($"down {num3} {num4} 0 1 16");
				_padADown = true;
			}
			else
			{
				_padClick = true;
			}
		}
		if (pad.buttonSouth.wasReleasedThisFrame && _padADown)
		{
			_padADown = false;
			InGameBrowser.Send($"up {num3} {num4} 0 1 0");
		}
		if (pad.buttonNorth.wasPressedThisFrame && flag3)
		{
			Wake();
			InGameBrowser.Send($"down {num3} {num4} 1 1 64");
			InGameBrowser.Send($"up {num3} {num4} 1 1 0");
		}
		if (pad.buttonEast.wasPressedThisFrame && flag && !BrowserDismiss())
		{
			if (!flag2 || !InGameBrowser.CanBack)
			{
				CloseBrowser();
				return;
			}
			InGameBrowser.Send("back");
		}
		if (pad.leftShoulder.wasPressedThisFrame && flag2)
		{
			InGameBrowser.Send("back");
		}
		if (pad.rightShoulder.wasPressedThisFrame && flag2)
		{
			InGameBrowser.Send("fwd");
		}
		if (pad.startButton.wasPressedThisFrame && flag2)
		{
			PressKey(13, 0);
			InGameBrowser.Send("key up 13 0");
		}
		if (pad.buttonWest.wasPressedThisFrame && flag2)
		{
			SteamKeyboard();
		}
		Vector2 val3 = ((InputControl<Vector2>)(object)pad.rightStick).ReadValue();
		if (flag2 && val3.magnitude > 0.2f)
		{
			_padWheel += val3 * 1600f * num * Mathf.Min(1f, val3.magnitude);
			int num5 = (int)_padWheel.x;
			int num6 = (int)_padWheel.y;
			if (num5 != 0 || num6 != 0)
			{
				int num7;
				int num8;
				if (!flag3)
				{
					(num7, num8) = PagePoint(_browserRect.center);
				}
				else
				{
					int num9 = num4;
					num8 = num9;
					num7 = num3;
				}
				InGameBrowser.Send($"wheel {num7} {num8} {num5} {num6} 0");
				_padWheel -= new Vector2((float)num5, (float)num6);
			}
		}
		else
		{
			_padWheel = Vector2.zero;
		}
		int num10 = (pad.dpad.left.isPressed ? 37 : (pad.dpad.up.isPressed ? 38 : (pad.dpad.right.isPressed ? 39 : (pad.dpad.down.isPressed ? 40 : (-1)))));
		if (!flag2)
		{
			num10 = -1;
		}
		if (num10 != _padArrow)
		{
			if (_padArrow > 0)
			{
				InGameBrowser.Send($"key up {_padArrow} 0");
			}
			_padArrow = num10;
			if (num10 > 0)
			{
				InGameBrowser.Send($"key down {num10} 0");
				_padArrowNext = Time.unscaledTime + 0.4f;
			}
		}
		else if (num10 > 0 && Time.unscaledTime >= _padArrowNext)
		{
			InGameBrowser.Send($"key down {num10} 0");
			_padArrowNext = Time.unscaledTime + 0.07f;
		}
		void Wake()
		{
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Unknown result type (might be due to invalid IL or missing references)
			if (!_padCursorOn)
			{
				_padCursorOn = true;
				if (!panel.Contains(_padCursor))
				{
					_padCursor = ((_browserRect.width > 10f) ? _browserRect.center : panel.center);
				}
			}
		}
	}

	private void SteamKeyboard()
	{
		if (_steamTyping)
		{
			return;
		}
		try
		{
			Type type = (from a in AppDomain.CurrentDomain.GetAssemblies()
				select a.GetType("Steamworks.SteamUtils", throwOnError: false)).FirstOrDefault((Type t) => t != null);
			MethodInfo? obj = type?.GetMethod("ShowGamepadTextInput");
			EventInfo ev = type?.GetEvent("OnGamepadTextInputDismissed");
			MethodInfo get = type?.GetMethod("GetEnteredGamepadText");
			if (obj == null || ev == null || get == null)
			{
				throw new MissingMethodException("Steamworks");
			}
			ParameterInfo[] parameters = obj.GetParameters();
			Action<bool> done = null;
			done = delegate(bool submitted)
			{
				_steamTyping = false;
				try
				{
					ev.RemoveEventHandler(null, done);
				}
				catch
				{
				}
				if (submitted && _browserOpen)
				{
					string text;
					try
					{
						text = (get.Invoke(null, null) as string) ?? "";
					}
					catch
					{
						return;
					}
					InGameBrowser.Send("focus 1");
					string text2 = text;
					foreach (char c in text2)
					{
						if (c >= ' ' && c != '\u007f')
						{
							InGameBrowser.Send($"char {(int)c} 0");
						}
					}
				}
			};
			ev.AddEventHandler(null, done);
			if (obj.Invoke(null, new object[5]
			{
				Enum.ToObject(parameters[0].ParameterType, 0),
				Enum.ToObject(parameters[1].ParameterType, 0),
				"Type for the page",
				256,
				""
			}) as bool? == true)
			{
				_steamTyping = true;
				return;
			}
			try
			{
				ev.RemoveEventHandler(null, done);
			}
			catch
			{
			}
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogInfo((object)("Steam's on-screen keyboard: " + ex.Message));
		}
		Toast("Steam's on-screen keyboard opens in Big Picture mode or on Steam Deck. Otherwise, type with a keyboard.", good: false);
	}

	private void BrowserType(char ch)
	{
		if (ch < ' ' || ch == '\u007f')
		{
			return;
		}
		int num = 0;
		try
		{
			Keyboard current = Keyboard.current;
			if (current != null && current.shiftKey.isPressed)
			{
				num |= 2;
			}
		}
		catch
		{
		}
		InGameBrowser.Send($"char {(int)ch} {num}");
	}

	private static bool TabShown(int tab)
	{
		if (tab == 10)
		{
			return false;
		}
		if (Array.IndexOf(TabOrder, tab) >= 0)
		{
			if (tab == 9)
			{
				return AuthorStats.Visible;
			}
			return true;
		}
		return false;
	}

	public ModsMenu(ModManagerPlugin host, ModCatalog catalog)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		_host = host;
		_cat = catalog;
	}

	public void OpenFromPause(Component pause)
	{
		Open(pause);
		OpenedFromMainMenu = false;
		OpenedFromPause = true;
	}

	public void Open(Component panel)
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		if (IsOpen)
		{
			return;
		}
		IsOpen = true;
		string text = EditionSwitch.Take();
		if (text.Length > 0)
		{
			Toast(text, good: true);
		}
		OpenedFromMainMenu = panel is MainMenuPanel;
		OpenedFromPause = false;
		_scrollY = 0f;
		HookText();
		_cat.RefreshNow();
		StartupLog.Refresh();
		_problems.Clear();
		FindGameArt(panel);
		try
		{
			_cursorLock = Cursor.lockState;
			_cursorVisible = Cursor.visible;
			_cursorSaved = true;
		}
		catch
		{
		}
		if ((Object)(object)_restoreEvents != (Object)null)
		{
			_events = _restoreEvents;
			_restoreEvents = null;
		}
		else
		{
			try
			{
				_events = EventSystem.current;
				if ((Object)(object)_events != (Object)null)
				{
					_eventsWas = ((Behaviour)_events).enabled;
					((Behaviour)_events).enabled = false;
				}
			}
			catch
			{
				_events = null;
			}
		}
		_openedAt = Time.unscaledTime;
		Canvas val = (((Object)(object)panel != (Object)null) ? panel.GetComponentInParent<Canvas>() : null);
		if ((Object)(object)val != (Object)null)
		{
			GameObject gameObject = ((Component)val.rootCanvas).gameObject;
			_blocked = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
			_blockedWas = _blocked.blocksRaycasts;
			_blocked.blocksRaycasts = false;
			_hidden = panel.GetComponent<CanvasGroup>() ?? panel.gameObject.AddComponent<CanvasGroup>();
			_hiddenAlpha = _hidden.alpha;
			_hidden.alpha = 0f;
		}
		if (!CheckedUpdates)
		{
			CheckUpdates();
		}
		if (!_siteSearched)
		{
			RunSiteSearch(more: false);
		}
		if (!_searchedOnce)
		{
			RunSearch(more: false);
		}
	}

	public void Close()
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		if (BrowserMin.Shown(_browserOpen))
		{
			CloseBrowser();
		}
		IsOpen = false;
		_confirm = null;
		_editing = (_capturing = (_dragging = null));
		_naming = false;
		if (_cursorSaved && !OpenedFromMainMenu)
		{
			try
			{
				Cursor.lockState = _cursorLock;
				Cursor.visible = _cursorVisible;
			}
			catch
			{
			}
		}
		OpenedFromPause = false;
		_cursorSaved = false;
		if ((Object)(object)_events != (Object)null)
		{
			_restoreEvents = (_eventsWas ? _events : null);
			_events = null;
		}
		if ((Object)(object)_blocked != (Object)null)
		{
			_blocked.blocksRaycasts = _blockedWas;
			_blocked = null;
		}
		if ((Object)(object)_hidden != (Object)null)
		{
			_hidden.alpha = _hiddenAlpha;
			_hidden = null;
		}
	}

	public void Toast(string text, bool good)
	{
		_toasts.Add((text, good, Time.unscaledTime + 5f));
		if (_toasts.Count > 4)
		{
			_toasts.RemoveAt(0);
		}
	}

	public void Tick(Key openKey, bool padOpen)
	{
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_042c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		Keyboard val = null;
		Gamepad val2 = null;
		try
		{
			val = Keyboard.current;
			val2 = Gamepad.current;
		}
		catch
		{
		}
		bool flag = false;
		try
		{
			if (val != null && _capturing == null && _editing == null && !_naming && !_packNaming && (_tab != 7 || !_packEditing) && (int)openKey != 0 && ((ButtonControl)val[openKey]).wasPressedThisFrame)
			{
				flag = true;
			}
		}
		catch
		{
		}
		if (val2 != null && padOpen)
		{
			if (val2.selectButton.isPressed)
			{
				_holdOpen += Time.unscaledDeltaTime;
				if (_holdOpen >= 1f)
				{
					flag = true;
					_holdOpen = -10f;
				}
			}
			else
			{
				_holdOpen = 0f;
			}
		}
		if ((Object)(object)_restoreEvents != (Object)null && !IsOpen)
		{
			try
			{
				((Behaviour)_restoreEvents).enabled = true;
			}
			catch
			{
			}
			_restoreEvents = null;
		}
		if (flag)
		{
			if (IsOpen)
			{
				Close();
				return;
			}
			Open((Component)(object)(_host.AtMainMenu ? _host.MainMenu : null));
			if (val2 != null && val2.selectButton.isPressed)
			{
				_padMode = true;
			}
		}
		else
		{
			if (!IsOpen)
			{
				return;
			}
			if (!OpenedFromMainMenu)
			{
				try
				{
					Cursor.lockState = (CursorLockMode)0;
					Cursor.visible = true;
				}
				catch
				{
				}
			}
			if (_capturing != null && val != null)
			{
				CaptureKey(val);
			}
			else if (val != null && ((ButtonControl)val.escapeKey).wasPressedThisFrame)
			{
				if (!BrowserMin.Shown(_browserOpen) || !BrowserDismiss())
				{
					if (_editing != null)
					{
						_editing = null;
					}
					else if (_naming)
					{
						_naming = false;
					}
					else if (_packNaming)
					{
						_packNaming = false;
					}
					else
					{
						Back();
					}
				}
			}
			else
			{
				if (BrowserMin.Shown(_browserOpen) && BrowserInput(val, val2))
				{
					return;
				}
				try
				{
					Mouse current = Mouse.current;
					if (current != null)
					{
						Vector2 val3 = ((InputControl<Vector2>)(object)((Pointer)current).delta).ReadValue();
						if (val3.sqrMagnitude > 9f || current.leftButton.wasPressedThisFrame)
						{
							_padMode = false;
						}
					}
				}
				catch
				{
				}
				if (val2 == null)
				{
					return;
				}
				Vector2 val4 = ((InputControl<Vector2>)(object)val2.leftStick).ReadValue();
				int num = -1;
				if (val2.dpad.up.wasPressedThisFrame)
				{
					num = 0;
				}
				else if (val2.dpad.down.wasPressedThisFrame)
				{
					num = 1;
				}
				else if (val2.dpad.left.wasPressedThisFrame)
				{
					num = 2;
				}
				else if (val2.dpad.right.wasPressedThisFrame)
				{
					num = 3;
				}
				else
				{
					int num2 = ((!val2.dpad.up.isPressed && !(val4.y > 0.6f)) ? ((val2.dpad.down.isPressed || val4.y < -0.6f) ? 1 : ((val2.dpad.left.isPressed || val4.x < -0.6f) ? 2 : ((val2.dpad.right.isPressed || val4.x > 0.6f) ? 3 : (-1)))) : 0);
					if (num2 < 0)
					{
						_navRepeat = 0f;
					}
					else if (_navRepeat == 0f)
					{
						num = num2;
						_navRepeat = Time.unscaledTime + 0.35f;
					}
					else if (Time.unscaledTime >= _navRepeat)
					{
						num = num2;
						_navRepeat = Time.unscaledTime + 0.12f;
					}
				}
				if (num >= 0)
				{
					_padMode = true;
					_navDir = num;
				}
				bool flag2 = Time.unscaledTime - _openedAt > 0.25f;
				if (val2.buttonSouth.wasPressedThisFrame && flag2)
				{
					_padMode = true;
					_navActivate = true;
				}
				if (val2.buttonEast.wasPressedThisFrame && flag2)
				{
					_padMode = true;
					Back();
				}
				if (!flag2 && val2.buttonSouth.isPressed)
				{
					_padMode = true;
				}
				if (val2.leftShoulder.wasPressedThisFrame)
				{
					_padMode = true;
					NextTab(-1);
				}
				if (val2.rightShoulder.wasPressedThisFrame)
				{
					_padMode = true;
					NextTab(1);
				}
				float y = ((InputControl<Vector2>)(object)val2.rightStick).ReadValue().y;
				if (Mathf.Abs(y) > 0.2f)
				{
					_scrollY -= y * 1400f * _s * Time.unscaledDeltaTime;
					_padMode = true;
				}
			}
		}
	}

	private void Back()
	{
		if (BrowserMin.Shown(_browserOpen))
		{
			CloseBrowser();
		}
		else if (_tab == 6 && (_siteDetails != null || _siteDetailsLoading != 0))
		{
			CloseSiteDetails();
		}
		else if (_tab == 7 && _packNaming)
		{
			_packNaming = false;
		}
		else if (_tab == 7 && (_pack != null || _packLoading != 0))
		{
			ClosePack();
		}
		else if (_tab == 1 && (_details != null || _detailsLoading != 0))
		{
			CloseDetails();
		}
		else if (_tab == 0 && _settingsFor != null)
		{
			CloseSettings();
		}
		else
		{
			Close();
		}
	}

	private void NextTab(int d)
	{
		int num = Array.IndexOf(TabOrder, _tab);
		for (int i = 0; i < TabOrder.Length; i++)
		{
			num = (num + d + TabOrder.Length) % TabOrder.Length;
			if (TabShown(TabOrder[num]))
			{
				break;
			}
		}
		ShowTab(TabOrder[num]);
	}

	private void ShowTab(int tab)
	{
		if (_tab != tab)
		{
			if (_settingsFor != null)
			{
				CloseSettings();
			}
			_tab = tab;
			_scrollY = 0f;
			_hasFocus = false;
			_editing = null;
			_naming = false;
			_packNaming = false;
			if (tab == 1 && !_searchedOnce)
			{
				RunSearch(more: false);
			}
			if (tab == 7 && !_packsLoaded)
			{
				LoadPacks();
			}
			if (tab == 6 && !_siteSearched)
			{
				RunSiteSearch(more: false);
			}
			if (tab == 0)
			{
				_cat.RefreshNow();
				StartupLog.Refresh();
				_problems.Clear();
			}
			if (tab == 8)
			{
				OpenOwnSettings();
			}
			if (tab == 9)
			{
				OpenAuthor(force: false);
			}
		}
	}

	private void HookText()
	{
		if (_textHooked)
		{
			return;
		}
		try
		{
			Keyboard current = Keyboard.current;
			if (current != null)
			{
				current.onTextInput += OnText;
				_textHooked = true;
			}
		}
		catch
		{
		}
	}

	private void OnText(char ch)
	{
		if (!IsOpen || _capturing != null)
		{
			return;
		}
		if (BrowserMin.Shown(_browserOpen))
		{
			BrowserType(ch);
			return;
		}
		if (_editing != null)
		{
			Type(ref _editText, ch, 200, delegate
			{
				CommitEdit();
			});
			return;
		}
		if ((_tab == 0 || _tab == 8) && _settingsFor != null)
		{
			Type(ref _settingsFilter, ch, 40, null);
			_scrollY = 0f;
			return;
		}
		if (_tab == 3 && _naming)
		{
			Type(ref _profileName, ch, 40, SaveProfile);
			return;
		}
		if (_tab == 7 && _packNaming)
		{
			Type(ref _packName, ch, 60, FinishNaming);
			return;
		}
		if (_tab == 7 && _pack != null && _packEditing)
		{
			Type(ref _packSearch, ch, 60, delegate
			{
				_packSearchEnter = true;
			});
			return;
		}
		if (_tab == 0 && _settingsFor == null)
		{
			Type(ref _filter, ch, 40, null);
			_installedScroll = 0f;
			_scrollY = 0f;
			return;
		}
		if (_tab == 1 && _details == null && _detailsLoading == 0)
		{
			Type(ref _search, ch, 60, delegate
			{
				_enterPressed = true;
			});
		}
		if (_tab == 6 && _siteDetails == null && _siteDetailsLoading == 0)
		{
			Type(ref _siteSearch, ch, 60, delegate
			{
				_siteEnter = true;
			});
		}
	}

	private static void Type(ref string text, char ch, int max, Action enter)
	{
		switch (ch)
		{
		case '\b':
			if (text.Length > 0)
			{
				text = text.Substring(0, text.Length - 1);
			}
			break;
		case '\n':
		case '\r':
			enter?.Invoke();
			break;
		default:
			if (!char.IsControl(ch) && text.Length < max)
			{
				text += ch;
			}
			break;
		}
	}

	public void CheckUpdates()
	{
		_checkedUpdates = true;
		_checkedAt = Time.realtimeSinceStartup;
		_cat.RefreshNow();
		if (SiteAccount.Has)
		{
			((MonoBehaviour)_host).StartCoroutine(Community.SyncSubscriptions(delegate(string msg, bool good)
			{
				Toast(msg, good);
			}, delegate
			{
				_cat.RefreshNow();
			}));
		}
		int round = ++_checkRound;
		_checksLeft = 2;
		((MonoBehaviour)_host).StartCoroutine(Community.Check(_cat.SiteIds.ToList(), delegate(List<SiteMod> mods)
		{
			foreach (SiteMod mod in mods)
			{
				_cat.SetSiteInfo(mod);
			}
			_cat.RefreshNow();
			List<int> list2 = _cat.NexusIds.Where((int id) => !_cat.KnowsNexus(id)).ToList();
			if (list2.Count > 0)
			{
				if (round == _checkRound)
				{
					_checksLeft++;
				}
				((MonoBehaviour)_host).StartCoroutine(Nexus.Lookup(list2, delegate(List<NexusMod> list3)
				{
					foreach (NexusMod item in list3)
					{
						_cat.SetNexusInfo(item.Id, item.Version, item.Author, item.Name, item.Summary);
					}
					_cat.RefreshNow();
					Done();
				}));
			}
			Done();
		}, _cat.NexusOnlyIds.ToList(), _cat.NexusOnlyNames.ToList()));
		List<int> list = _cat.NexusIds.ToList();
		if (list.Count == 0)
		{
			Done();
		}
		else
		{
			((MonoBehaviour)_host).StartCoroutine(Nexus.Lookup(list, delegate(List<NexusMod> mods)
			{
				foreach (NexusMod mod2 in mods)
				{
					_cat.SetNexusInfo(mod2.Id, mod2.Version, mod2.Author, mod2.Name, mod2.Summary);
				}
				_cat.RefreshNow();
				Done();
			}));
		}
		((MonoBehaviour)_host).StartCoroutine(SettleLater(round));
		void Done()
		{
			if (round == _checkRound && --_checksLeft <= 0)
			{
				SettleUpdates();
			}
		}
	}

	private IEnumerator SettleLater(int round)
	{
		float until = Time.realtimeSinceStartup + 30f;
		while (Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		if (round == _checkRound && _checksLeft > 0)
		{
			_checksLeft = 0;
			SettleUpdates();
		}
	}

	private void SettleUpdates()
	{
		_cat.UpdatesChecked = true;
		_cat.RefreshNow();
		List<ModEntry> list = _cat.Mods.Where((ModEntry m) => m.UpdateAvailable && !m.UpdateStaged).ToList();
		if (list.Count != 0)
		{
			int num = list.Count((ModEntry m) => m.UpdateFrom == Community.HostName);
			int num2 = list.Count - num;
			string hostName = Community.HostName;
			string text = ((num > 0 && num2 > 0) ? Lang.F("{0} mod updates ({1} on {2}, {3} on Nexus).", list.Count, num, hostName, num2) : ((list.Count != 1) ? ((num > 0) ? Lang.F("{0} mod updates on {1}.", list.Count, hostName) : Lang.F("{0} mod updates on Nexus.", list.Count)) : ((num > 0) ? Lang.F("1 mod update on {0}.", hostName) : Lang.T("1 mod update on Nexus."))));
			Toast(text, good: true);
		}
	}

	private void RunSearch(bool more)
	{
		if (_loading)
		{
			return;
		}
		_loading = true;
		_searchedOnce = true;
		_error = null;
		if (!more)
		{
			_results.Clear();
			_scrollY = 0f;
		}
		if (!more)
		{
			_fetched = 0;
			_skipped = 0;
		}
		((MonoBehaviour)_host).StartCoroutine(Nexus.Search(_search, _sort, _fetched, 100, delegate(List<NexusMod> list, int total, string err)
		{
			_loading = false;
			if (err != null)
			{
				_error = err;
			}
			else
			{
				_fetched += list.Count;
				_skipped += list.Count((NexusMod m) => m.Hidden);
				_results.AddRange(list.Where((NexusMod m) => !m.Hidden && _results.All((NexusMod r) => r.Id != m.Id)));
				_total = Math.Max(0, total - _skipped);
				_moreOnNexus = _fetched < total;
				foreach (NexusMod item in list)
				{
					_cat.SetNexusInfo(item.Id, item.Version, item.Author, item.Name, item.Summary);
				}
				_cat.LearnNames(list);
				_cat.RefreshNow();
			}
		}));
	}

	private void FindGameArt(Component panel)
	{
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)panel == (Object)null)
		{
			return;
		}
		try
		{
			Canvas componentInParent = panel.GetComponentInParent<Canvas>();
			Canvas val = ((componentInParent != null) ? componentInParent.rootCanvas : null);
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			Image val2 = null;
			Image[] componentsInChildren = ((Component)val).GetComponentsInChildren<Image>(true);
			foreach (Image val3 in componentsInChildren)
			{
				if (!((Object)(object)val3.sprite == (Object)null) && (((Object)val3).name + " " + ((Object)val3.sprite).name).ToLowerInvariant().Contains("logo"))
				{
					val2 = val3;
					break;
				}
			}
			if (!((Object)(object)val2 == (Object)null))
			{
				_logo = val2.sprite;
				Camera obj = (((int)val.renderMode == 0) ? null : val.worldCamera);
				Vector3[] array = (Vector3[])(object)new Vector3[4];
				((Graphic)val2).rectTransform.GetWorldCorners(array);
				Vector2 val4 = RectTransformUtility.WorldToScreenPoint(obj, array[0]);
				Vector2 val5 = RectTransformUtility.WorldToScreenPoint(obj, array[2]);
				_logoRect = Rect.MinMaxRect(val4.x, (float)Screen.height - val5.y, val5.x, (float)Screen.height - val4.y);
				_logoFromGame = _logoRect.width > 10f && _logoRect.height > 10f;
			}
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogInfo((object)("No logo found: " + ex.Message));
		}
	}

	public void Draw()
	{
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Invalid comparison between Unknown and I4
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		_s = Mathf.Max(0.6f, (float)Screen.height / 1080f * _host.Scale.Value);
		if (_s != _memoScale)
		{
			_memoScale = _s;
			HeightMemo.Clear();
			SizeMemo.Clear();
		}
		long timestamp = Stopwatch.GetTimestamp();
		long num = timestamp;
		if (IsOpen)
		{
			Styles();
			num = Stopwatch.GetTimestamp();
			DrawScreen();
			if ((int)Event.current.type == 7)
			{
				FinishNav();
			}
		}
		else
		{
			DrawLobbyFilter();
			WarmStep();
		}
		long timestamp2 = Stopwatch.GetTimestamp();
		DrawToasts();
		long timestamp3 = Stopwatch.GetTimestamp();
		double num2 = 1000.0 / (double)Stopwatch.Frequency;
		if ((double)(timestamp3 - timestamp) * num2 >= 60.0 && _slowDraws < 3)
		{
			_slowDraws++;
			ManualLogSource log = ModManagerPlugin.Log;
			object[] array = new object[8];
			Event current = Event.current;
			array[0] = ((current != null) ? new EventType?(current.type) : ((EventType?)null));
			array[1] = (double)(timestamp3 - timestamp) * num2;
			array[2] = (double)(num - timestamp) * num2;
			array[3] = (IsOpen ? "menu" : "lobby filter");
			array[4] = (double)(timestamp2 - num) * num2;
			array[5] = (IsOpen ? $" (its left side {(double)_leftTicks * num2:0})" : "");
			array[6] = (double)(timestamp3 - timestamp2) * num2;
			Font font = _font;
			array[7] = ((font != null) ? ((Object)font).name : null) ?? "not chosen yet";
			log.LogInfo((object)string.Format("Slow Mods menu draw ({0}): {1:0} ms (styles {2:0}, {3} {4:0}{5}, messages {6:0}; font {7}).", array));
		}
	}

	private void DrawScreen()
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		GUI.DrawTexture(new Rect(0f, 0f, (float)Screen.width, (float)Screen.height), (Texture)(object)ShadeTex());
		GUI.Box(new Rect(0f, 0f, (float)Screen.width, (float)Screen.height), GUIContent.none, _invisible);
		float num = (_logoFromGame ? Mathf.Max(24f * _s, _logoRect.center.x - 180f * _s) : (60f * _s));
		Rect r = default(Rect);
		r = new Rect(num, 0f, 360f * _s, (float)Screen.height);
		long timestamp = Stopwatch.GetTimestamp();
		if (_rehearsePart != 2)
		{
			DrawLeft(r);
		}
		_leftTicks = Stopwatch.GetTimestamp() - timestamp;
		if (_rehearsePart == 1)
		{
			return;
		}
		float num2 = r.xMax + 40f * _s;
		Rect r2 = default(Rect);
		r2 = new Rect(num2, 44f * _s, (float)Screen.width - num2 - 44f * _s, (float)Screen.height - 88f * _s);
		Glass(r2, 16f);
		Rect r3 = default(Rect);
		r3 = new Rect(r2.x + 28f * _s, r2.y + 24f * _s, r2.width - 56f * _s, r2.height - 48f * _s);
		if (BrowserMin.Shown(_browserOpen))
		{
			DrawBrowser(r3);
			return;
		}
		switch (_tab)
		{
		case 0:
			if (_settingsFor != null)
			{
				DrawSettings(r3);
			}
			else
			{
				DrawInstalled(r3);
			}
			break;
		case 1:
			if (_details != null || _detailsLoading != 0)
			{
				DrawDetails(r3);
			}
			else
			{
				DrawBrowse(r3);
			}
			break;
		case 6:
			if (_siteDetails != null || _siteDetailsLoading != 0)
			{
				DrawSiteDetails(r3);
			}
			else
			{
				DrawSite(r3);
			}
			break;
		case 7:
			if (_pack != null || _packLoading != 0)
			{
				DrawPack(r3);
			}
			else
			{
				DrawPacks(r3);
			}
			break;
		case 3:
			DrawProfiles(r3);
			break;
		case 8:
			if (_settingsFor == null)
			{
				OpenOwnSettings();
			}
			if (_settingsFor != null)
			{
				DrawSettings(r3);
			}
			else
			{
				Lbl(new Rect(r3.x, r3.y, r3.width, 40f * _s), "The Mods menu's settings aren't readable right now.", Tint(_body, CMuted));
			}
			break;
		case 4:
			DrawMultiplayer(r3);
			break;
		case 5:
			DrawActivity(r3);
			break;
		case 9:
			DrawAuthor(r3);
			break;
		case 10:
			DrawPerformance(r3);
			break;
		default:
			DrawChanges(r3);
			break;
		}
	}

	private void DrawLeft(Rect r)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0360: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_036b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0436: Unknown result type (might be due to invalid IL or missing references)
		//IL_0446: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0480: Unknown result type (might be due to invalid IL or missing references)
		//IL_0485: Unknown result type (might be due to invalid IL or missing references)
		//IL_048b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0495: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04da: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_056e: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0598: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0640: Unknown result type (might be due to invalid IL or missing references)
		//IL_0639: Unknown result type (might be due to invalid IL or missing references)
		//IL_0632: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0775: Unknown result type (might be due to invalid IL or missing references)
		//IL_0726: Unknown result type (might be due to invalid IL or missing references)
		//IL_07cc: Unknown result type (might be due to invalid IL or missing references)
		Rect logoRect = default(Rect);
		if (_logoFromGame)
		{
			logoRect = _logoRect;
		}
		else
		{
			logoRect = new Rect(r.x + 40f * _s, 50f * _s, r.width - 80f * _s, 200f * _s);
		}
		if ((Object)(object)_logo != (Object)null)
		{
			DrawSprite(logoRect, _logo);
		}
		else
		{
			Lbl(logoRect, "NOMAD DRIVE", Center(Size(_nav, 46), CAccent));
		}
		float num = logoRect.yMax + 6f * _s;
		Lbl(new Rect(r.x, num, r.width, 26f * _s), "MOD MANAGER", Center(_smallBold, CMuted));
		num += 64f * _s;
		int restartItems = _cat.RestartItems;
		int reloadItems = _cat.ReloadItems;
		int heldOnline = _cat.HeldOnline;
		(int, string)[] obj = new(int, string)[11]
		{
			(6, "Browse mods"),
			(7, "Mod packs"),
			(1, "Nexus mods"),
			(0, "Installed (" + _cat.Mods.Count((ModEntry m) => !m.IsSelf) + ")"),
			(9, "My mods"),
			(3, "Profiles"),
			(4, LobbyMods.Players.Any((LobbyMods.Player p) => p.Diff != null && !p.Diff.CanPlay) ? "Multiplayer (!)" : "Multiplayer"),
			(2, (restartItems + reloadItems + heldOnline > 0) ? $"Changes ({restartItems + reloadItems + heldOnline})" : "Changes"),
			(5, "Activity"),
			(10, PerfMonitor.Running ? "Performance (on)" : "Performance"),
			(8, "Settings")
		};
		int num2 = obj.Count(((int, string) i) => TabShown(i.Item1));
		float num3 = Mathf.Clamp(((float)Screen.height - 44f * _s - (float)((restartItems + reloadItems > 0) ? 184 : 124) * _s - 16f * _s - num - 50f * _s) / ((float)num2 + 0.1f), 36f * _s, 54f * _s);
		(int, string)[] array = obj;
		Rect r2 = default(Rect);
		for (int num4 = 0; num4 < array.Length; num4++)
		{
			var (num5, text) = array[num4];
			if (TabShown(num5))
			{
				Vector2 val = CS(_nav, Lang.C(text));
				r2 = new Rect(r.center.x - val.x / 2f, num, val.x, 50f * _s);
				bool flag = r2.Contains(Event.current.mousePosition);
				Lbl(r2, text, Tint(_nav, (_tab == num5 || flag) ? CAccent : CText));
				if (Hit(r2))
				{
					ShowTab(num5);
				}
				num += num3;
			}
		}
		if (_padMode)
		{
			Lbl(new Rect(r.x, num - 6f * _s, r.width, 22f * _s), "LB / RB switch pages   ·   B back", Center(_small, CMuted));
		}
		string text2 = ((OpenedFromMainMenu || OpenedFromPause) ? "Back" : "Close");
		Vector2 val2 = CS(_nav, Lang.C(text2));
		Rect r3 = default(Rect);
		r3 = new Rect(r.center.x - val2.x / 2f, num + 2f * _s, val2.x, 50f * _s);
		Lbl(r3, text2, Tint(_nav, r3.Contains(Event.current.mousePosition) ? CAccent : CMuted));
		if (Hit(r3))
		{
			Close();
			return;
		}
		float num6 = (float)((restartItems + reloadItems > 0) ? 184 : 124) * _s;
		Rect val3 = default(Rect);
		val3 = new Rect(r.x + 10f * _s, (float)Screen.height - 44f * _s - num6, r.width - 20f * _s, num6);
		Glass(val3, 16f);
		float y = val3.y + 18f * _s;
		if (LoaderPaths.IsIgnite)
		{
			Row(val3, ref y, LoaderPaths.Name, LoaderPaths.Version, CGood);
		}
		else
		{
			Row(val3, ref y, "BepInEx app", DownloaderStatus(out var color), color);
		}
		Row(val3, ref y, "Changes", (reloadItems > 0) ? $"{reloadItems} waiting — press Reload" : ((restartItems > 0) ? $"{restartItems} need a restart" : ((heldOnline > 0) ? $"{heldOnline} after this online game" : "None waiting")), (reloadItems + restartItems > 0) ? CWarn : ((heldOnline > 0) ? CMuted : CGood));
		float num7 = (val3.width - 44f * _s) / 2f;
		if (reloadItems > 0)
		{
			if (Btn(new Rect(val3.x + 16f * _s, val3.yMax - 106f * _s, val3.width - 32f * _s, 42f * _s), "Reload", primary: true))
			{
				_cat.ReloadNow();
			}
		}
		else if (restartItems > 0 && Btn(new Rect(val3.x + 16f * _s, val3.yMax - 106f * _s, val3.width - 32f * _s, 42f * _s), "Restart game", primary: false))
		{
			Restarter.Restart();
		}
		if (Btn(new Rect(val3.x + 16f * _s, val3.yMax - 56f * _s, num7, 40f * _s), "Mods folder", primary: false))
		{
			OpenFolder(Paths.PluginPath);
		}
		if (Btn(new Rect(val3.x + 28f * _s + num7, val3.yMax - 56f * _s, num7, 40f * _s), "Check BepInEx", primary: false))
		{
			if (Downloader.IsStoreCopy)
			{
				Application.OpenURL("https://nomaddrivemods.online/index.php?p=downloader");
				Toast("Your app is the old Microsoft Store copy, which doesn't get updates any more. Download Nomad Mod Downloader (it has Check BepInEx built in) from the page that just opened, then uninstall the Store copy.", good: false);
			}
			else if (!Downloader.ShowCheck())
			{
				GetDownloader();
			}
		}
	}

	private void Row(Rect card, ref float y, string key, string value, Color? color = null)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(card.x + 18f * _s, y, 110f * _s, 24f * _s), key, Tint(_small, CMuted));
		Lbl(new Rect(card.x + 128f * _s, y, card.width - 146f * _s, 24f * _s), value, Tint(_small, (Color)(((Color?)color) ?? CText)));
		y += 26f * _s;
	}

	private void ExportLogsNow()
	{
		try
		{
			string path = (GUIUtility.systemCopyBuffer = LogExport.Run(_cat));
			OpenFolder(path);
			Toast("Saved " + Path.GetFileName(path) + " to your Desktop (its location is copied). Send it to the mod's author — your Windows user name is hidden in it.", good: true);
		}
		catch (Exception ex)
		{
			Toast("Couldn't export the logs: " + ex.Message, good: false);
		}
	}

	private static string BepInExVersion()
	{
		try
		{
			return "v" + typeof(Paths).Assembly.GetName().Version;
		}
		catch
		{
			return "Installed";
		}
	}

	private static string DownloaderStatus(out Color color)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		string exePath = Downloader.ExePath;
		if (exePath == null)
		{
			color = CWarn;
			return "Not found";
		}
		if (Downloader.IsStoreCopy)
		{
			color = CWarn;
			return "Store copy: no updates, get the EXE";
		}
		Version version = Downloader.VersionOf(exePath);
		if (version != null && version < Downloader.MinVersion)
		{
			color = CWarn;
			return $"v{version} — update to {Downloader.MinVersion}";
		}
		color = CGood;
		if (!(version != null))
		{
			return "Ready";
		}
		return "v" + version;
	}

	private void DrawBrowse(Rect r)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_030a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_050c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0670: Unknown result type (might be due to invalid IL or missing references)
		//IL_0672: Unknown result type (might be due to invalid IL or missing references)
		//IL_067c: Unknown result type (might be due to invalid IL or missing references)
		//IL_056b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0578: Unknown result type (might be due to invalid IL or missing references)
		//IL_0590: Unknown result type (might be due to invalid IL or missing references)
		//IL_0717: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0589: Unknown result type (might be due to invalid IL or missing references)
		//IL_0582: Unknown result type (might be due to invalid IL or missing references)
		//IL_0778: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_078b: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0839: Unknown result type (might be due to invalid IL or missing references)
		//IL_084a: Unknown result type (might be due to invalid IL or missing references)
		//IL_088d: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0995: Unknown result type (might be due to invalid IL or missing references)
		//IL_09bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0abc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a39: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Nexus mods", _h2);
		if (Btn(new Rect(r.xMax - 130f * _s, r.y + 4f * _s, 130f * _s, 40f * _s), _loading ? "Refreshing…" : "Refresh", primary: false) && !_loading)
		{
			Nexus.ClearThumbs((string u) => u.IndexOf(Community.HostName, StringComparison.OrdinalIgnoreCase) < 0);
			RunSearch(more: false);
			CheckUpdates();
			Toast("Refreshing Nexus mods…", good: true);
		}
		Lbl(new Rect(r.x, r.y + 34f * _s, r.width - 142f * _s, 22f * _s), (_total > 0) ? $"{_total} Nomad Drive mods on Nexus Mods · installed right here, in the game" : "Nomad Drive mods on Nexus Mods · installed right here, in the game", Tint(_small, CMuted));
		float num = r.y + 70f * _s;
		float num2 = 118f * _s;
		Rect r2 = default(Rect);
		r2 = new Rect(r.x, num, r.width - 4f * (num2 + 8f * _s) - 118f * _s, 42f * _s);
		Fill(r2, CField, 11f * _s);
		string text = ((Time.unscaledTime % 1f < 0.5f) ? "|" : " ");
		Lbl(new Rect(r2.x + 16f * _s, r2.y, r2.width - 56f * _s, r2.height), (_search.Length > 0) ? (_search + text) : "Search mods — just start typing", Tint(_body, (_search.Length > 0) ? CText : CMuted));
		if (_search.Length > 0)
		{
			Rect r3 = default(Rect);
			r3 = new Rect(r2.xMax - 38f * _s, r2.y + 7f * _s, 28f * _s, 28f * _s);
			Lbl(r3, "×", Center(_bold, r3.Contains(Event.current.mousePosition) ? CAccent : CMuted));
			if (Hit(r3))
			{
				_search = "";
				RunSearch(more: false);
			}
		}
		if (Btn(new Rect(r2.xMax + 8f * _s, num, 102f * _s, 42f * _s), "Search", primary: true) || _enterPressed)
		{
			_enterPressed = false;
			RunSearch(more: false);
		}
		float num3 = r2.xMax + 118f * _s;
		for (int num4 = 0; num4 < Nexus.SortNames.Length; num4++)
		{
			if (Btn(new Rect(num3, num, num2, 42f * _s), Nexus.SortNames[num4], primary: false, _sort == num4) && _sort != num4)
			{
				_sort = num4;
				RunSearch(more: false);
			}
			num3 += num2 + 8f * _s;
		}
		num += 54f * _s;
		HashSet<string> hashSet = new HashSet<string>(_results.Select((NexusMod m) => m.Category));
		List<string> list = new List<string>();
		list.Add(null);
		list.AddRange(Categories.Order.Where(hashSet.Contains));
		float num5 = r.x;
		Rect r4 = default(Rect);
		foreach (string c in list)
		{
			string text2 = ((c == null) ? ("All (" + _results.Count + ")") : (c + " (" + _results.Count((NexusMod m) => m.Category == c) + ")"));
			float num6 = CS(_smallBold, Lang.C(text2)).x + 30f * _s;
			if (num5 + num6 > r.xMax)
			{
				break;
			}
			r4 = new Rect(num5, num, num6, 32f * _s);
			bool flag = _category == c;
			bool flag2 = r4.Contains(Event.current.mousePosition);
			Fill(r4, flag ? CAccent : (flag2 ? CEdge : CLine), 16f * _s);
			Lbl(r4, text2, Center(_smallBold, flag ? CInk : CText));
			if (Hit(r4) && !flag)
			{
				_category = c;
				_scrollY = 0f;
			}
			num5 += num6 + 8f * _s;
		}
		if (_category != null && !hashSet.Contains(_category))
		{
			_category = null;
		}
		num += 46f * _s;
		Rect r5 = default(Rect);
		r5 = new Rect(r.x, num, r.width, 70f * _s);
		Fill(r5, Alpha(CAccent, 0.14f), 12f * _s);
		bool installed = InGameBrowser.Installed;
		string text3 = (InGameBrowser.Fetching ? InGameBrowser.FetchStatus : (installed ? "Install opens the mod's Nexus page right here. Sign in to Nexus once, press its download button, and the Mods menu installs the mod. No other app needed." : (InGameBrowser.HasBase ? "There's a small update for the Mods menu's browser. It installs by itself the next time you press Install, or press Update the browser now." : "Install opens the mod's Nexus page right here, in the game: press Nexus's download button and the Mods menu installs it. The first time, the menu gets its browser (a one-time download, about 170 MB).")));
		Lbl(new Rect(r5.x + 18f * _s, r5.y + 10f * _s, r5.width - 290f * _s, r5.height - 20f * _s), text3, _wrapSmall);
		Rect r6 = default(Rect);
		r6 = new Rect(r5.xMax - 240f * _s, r5.y + 14f * _s, 222f * _s, 42f * _s);
		if (InGameBrowser.Fetching)
		{
			ProgressBar(r6, InGameBrowser.FetchProgress);
		}
		else if (installed)
		{
			if (Btn(r6, "Open Nexus here", primary: false))
			{
				OpenNexusHere();
			}
		}
		else if (Btn(r6, InGameBrowser.HasBase ? "Update the browser" : "Get the browser", primary: true))
		{
			((MonoBehaviour)_host).StartCoroutine(InGameBrowser.Fetch(delegate(bool ok, string msg)
			{
				Toast(ok ? "The browser is ready: Install opens Nexus right here." : msg, ok);
			}));
		}
		num += 84f * _s;
		Rect view = default(Rect);
		view = new Rect(r.x, num, r.width, r.yMax - num);
		if (_error != null)
		{
			Lbl(new Rect(view.x, view.y, view.width, 60f * _s), _error, Tint(_wrap, CBad));
			if (Btn(new Rect(view.x, view.y + 64f * _s, 140f * _s, 40f * _s), "Try again", primary: true))
			{
				RunSearch(more: false);
			}
			return;
		}
		if (_results.Count == 0)
		{
			Lbl(new Rect(view.x, view.y, view.width, 40f * _s), _loading ? "Loading mods…" : "No mods found.", Tint(_body, CMuted));
			return;
		}
		List<NexusMod> list2 = ((_category == null) ? _results : _results.Where((NexusMod m) => m.Category == _category).ToList());
		int num7 = ((view.width > 1300f * _s) ? 3 : 2);
		float num8 = (view.width - 18f * _s - (float)(num7 - 1) * 14f * _s) / (float)num7;
		int num9 = (list2.Count + num7 - 1) / num7;
		bool moreOnNexus = _moreOnNexus;
		Rect val = BeginScroll(view, (float)num9 * 192f * _s + (moreOnNexus ? (64f * _s) : 0f));
		Rect r7 = default(Rect);
		for (int num10 = 0; num10 < list2.Count; num10++)
		{
			r7 = new Rect((float)(num10 % num7) * (num8 + 14f * _s), val.y + (float)(num10 / num7) * 192f * _s, num8, 178f * _s);
			if (!(r7.yMax < -50f) && !(r7.y > view.height + 50f))
			{
				NexusCard(r7, list2[num10]);
			}
		}
		if (moreOnNexus && Btn(new Rect((val.width - 220f * _s) / 2f, val.y + (float)num9 * 192f * _s + 10f * _s, 220f * _s, 42f * _s), _loading ? "Loading…" : "Load more", primary: false))
		{
			RunSearch(more: true);
		}
		EndScroll();
	}

	private void NexusCard(Rect r, NexusMod m)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0370: Unknown result type (might be due to invalid IL or missing references)
		//IL_037a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0436: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Unknown result type (might be due to invalid IL or missing references)
		//IL_0456: Unknown result type (might be due to invalid IL or missing references)
		bool flag = r.Contains(Event.current.mousePosition);
		Fill(r, flag ? Lighten(CCard, 0.03f) : CCard, 14f * _s);
		float num = r.height - 24f * _s;
		Rect val = default(Rect);
		val = new Rect(r.x + 12f * _s, r.y + 12f * _s, Mathf.Min(num * 16f / 9f, r.width * 0.42f), num);
		Fill(val, CRow, 10f * _s);
		Texture2D val2 = Nexus.Thumb((MonoBehaviour)(object)_host, m.Thumb);
		if ((Object)(object)val2 != (Object)null)
		{
			GUI.DrawTexture(val, (Texture)(object)val2, (ScaleMode)1, true, 0f, Color.white, 0f, 10f * _s);
		}
		else
		{
			Lbl(val, string.IsNullOrEmpty(m.Thumb) ? "No picture" : "…", Center(_small, CMuted));
		}
		float num2 = val.xMax + 16f * _s;
		float num3 = r.xMax - num2 - 14f * _s;
		Lbl(new Rect(num2, r.y + 10f * _s, num3, 28f * _s), m.Name, _bold);
		Lbl(new Rect(num2, r.y + 38f * _s, num3, 22f * _s), m.Category + "  ·  by " + m.Author + "  ·  v" + m.Version.TrimStart(new char[1] { 'v' }) + "  ·  " + Short(m.Downloads) + " downloads", Tint(_small, CMuted));
		Lbl(new Rect(num2, r.y + 64f * _s, num3, 54f * _s), Clip(m.Summary, 140), _wrapSmall);
		float num4 = r.yMax - 52f * _s;
		ModEntry modEntry = _cat.Mods.FirstOrDefault((ModEntry e) => e.NexusId == m.Id);
		if (modEntry != null && modEntry.UpdateAvailable && !modEntry.UpdateStaged)
		{
			if (Btn(new Rect(num2, num4, 112f * _s, 40f * _s), "Update", primary: true))
			{
				UpdateMod(modEntry);
			}
		}
		else if (_cat.IsInstalled(m.Id))
		{
			StatusText(new Rect(num2, num4, 112f * _s, 40f * _s), "Installed", CGood);
		}
		else if (m.Id == 51)
		{
			StatusText(new Rect(num2, num4, 112f * _s, 40f * _s), "Installed", CGood);
		}
		else if (Btn(new Rect(num2, num4, 112f * _s, 40f * _s), "Install", primary: true))
		{
			InstallFromNexus(m.Id);
		}
		if (Btn(new Rect(num2 + 120f * _s, num4, 108f * _s, 40f * _s), "Details", primary: false))
		{
			OpenDetails(m);
		}
		if (Hit(r))
		{
			OpenDetails(m);
		}
	}

	private void OpenDetails(NexusMod m)
	{
		if (ModEntry.IsBepInExPackName(m.Name))
		{
			Toast(m.Name + " isn't offered in the Mods menu: your mod loader is set up by Nomad Mod Downloader.", good: false);
			return;
		}
		_nexusDetailTab = 0;
		_nexusViewer = -1;
		_browseScroll = _scrollY;
		_scrollY = 0f;
		_details = null;
		_detailsError = null;
		_detailsLoading = m.Id;
		_hasFocus = false;
		int id = m.Id;
		((MonoBehaviour)_host).StartCoroutine(Nexus.Details(id, delegate(NexusDetails d, string err)
		{
			if (_detailsLoading == id)
			{
				_detailsLoading = 0;
				_details = d;
				_detailsError = err;
				if (d == null)
				{
					Toast(err ?? "Couldn't load the mod's page.", good: false);
					CloseDetails();
				}
				else
				{
					_cat.SetNexusInfo(d.Mod.Id, d.Mod.Version, d.Mod.Author, d.Mod.Name, d.Mod.Summary);
					List<int> list = (from q in d.Requirements
						where q.ModId > 0
						select q.ModId).ToList();
					if (list.Count > 0)
					{
						((MonoBehaviour)_host).StartCoroutine(Nexus.Lookup(list, delegate(List<NexusMod> list2)
						{
							foreach (NexusMod item in list2)
							{
								_cat.SetNexusInfo(item.Id, item.Version, item.Author, item.Name, item.Summary);
							}
						}));
					}
					((MonoBehaviour)_host).StartCoroutine(Community.Check(new int[0], delegate(List<SiteMod> source)
					{
						SiteMod siteMod = source.FirstOrDefault((SiteMod x) => x.NexusId == id);
						if (siteMod != null && _details == d)
						{
							((MonoBehaviour)_host).StartCoroutine(Community.Details(siteMod.Id, delegate(SiteDetails sd, string e2)
							{
								if (sd == null || _details != d)
								{
									return;
								}
								foreach (KeyValuePair<string, string> image in sd.Images)
								{
									Nexus.AddImage(d, image.Key, image.Value);
								}
							}));
						}
					}, new int[1] { id }));
				}
			}
		}));
	}

	private void CloseDetails()
	{
		_details = null;
		_detailsLoading = 0;
		_scrollY = _browseScroll;
		_hasFocus = false;
	}

	private void DrawDetails(Rect r)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0681: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_036b: Unknown result type (might be due to invalid IL or missing references)
		//IL_074f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0759: Unknown result type (might be due to invalid IL or missing references)
		//IL_0391: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Unknown result type (might be due to invalid IL or missing references)
		//IL_0444: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_051e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b93: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bbf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c55: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cb7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e8f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e93: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e98: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ee9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ef9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f70: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f72: Unknown result type (might be due to invalid IL or missing references)
		//IL_103f: Unknown result type (might be due to invalid IL or missing references)
		//IL_10da: Unknown result type (might be due to invalid IL or missing references)
		//IL_1141: Unknown result type (might be due to invalid IL or missing references)
		//IL_113a: Unknown result type (might be due to invalid IL or missing references)
		//IL_11b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_1214: Unknown result type (might be due to invalid IL or missing references)
		//IL_124e: Unknown result type (might be due to invalid IL or missing references)
		if (Btn(new Rect(r.x, r.y, 190f * _s, 40f * _s), "‹  Back to mods", primary: false))
		{
			CloseDetails();
			return;
		}
		if (_details == null)
		{
			Lbl(new Rect(r.x, r.y + 60f * _s, r.width, 40f * _s), "Loading the mod's page…", Tint(_body, CMuted));
			return;
		}
		NexusDetails details = _details;
		NexusMod m = details.Mod;
		float num = r.y + 56f * _s;
		float num2 = Mathf.Min(r.width * 0.4f, 640f * _s);
		Rect val = default(Rect);
		val = new Rect(r.x, num, num2, num2 * 9f / 16f);
		Fill(val, CRow, 12f * _s);
		Texture2D val2 = Nexus.Thumb((MonoBehaviour)(object)_host, (details.Picture.Length > 0) ? details.Picture : m.Thumb);
		if ((Object)(object)val2 != (Object)null)
		{
			GUI.DrawTexture(val, (Texture)(object)val2, (ScaleMode)1, true, 0f, Color.white, 0f, 12f * _s);
		}
		else
		{
			Lbl(val, string.IsNullOrEmpty(details.Picture) ? "No picture" : "Loading picture…", Center(_small, CMuted));
		}
		if (details.Images.Count > 0 && Hit(val))
		{
			_nexusDetailTab = 1;
			_nexusViewer = 0;
			_scrollY = 0f;
		}
		float num3 = val.yMax + 20f * _s;
		Lbl(new Rect(r.x, num3, num2, 28f * _s), "Requirements", Tint(_bold, CAccent));
		num3 += 34f * _s;
		if (details.Requirements.Count == 0)
		{
			Lbl(new Rect(r.x, num3, num2, 24f * _s), "Just BepInEx (Check BepInEx sets it up).", Tint(_small, CMuted));
			num3 += 30f * _s;
		}
		List<int> list = new List<int>();
		Rect r2 = default(Rect);
		foreach (NexusRequirement item in details.Requirements.Take(8))
		{
			bool flag = item.ModId > 0 && (_cat.IsInstalled(item.ModId) || item.ModId == 51);
			if (item.ModId > 0 && !flag)
			{
				list.Add(item.ModId);
			}
			r2 = new Rect(r.x, num3, num2, 44f * _s);
			Fill(r2, CRow, 10f * _s);
			StatusText(new Rect(r2.x + 14f * _s, r2.y, 30f * _s, r2.height), "", flag ? CGood : ((item.ModId > 0) ? CWarn : CMuted));
			Lbl(new Rect(r2.x + 34f * _s, r2.y, r2.width - 180f * _s, r2.height), item.Name + (item.External ? "  (outside Nexus)" : ""), _body);
			if (flag)
			{
				Lbl(new Rect(r2.xMax - 130f * _s, r2.y, 120f * _s, r2.height), "Installed", Tint(_smallBold, CGood));
			}
			else if (item.ModId > 0 && Btn(new Rect(r2.xMax - 118f * _s, r2.y + 4f * _s, 110f * _s, 36f * _s), "Install", primary: true))
			{
				InstallFromNexus(item.ModId);
			}
			else if (item.ModId == 0 && item.Url.Length > 0 && Btn(new Rect(r2.xMax - 118f * _s, r2.y + 4f * _s, 110f * _s, 36f * _s), "Open", primary: false))
			{
				Application.OpenURL(item.Url);
			}
			num3 += 50f * _s;
		}
		float num4 = val.xMax + 28f * _s;
		float num5 = r.xMax - num4;
		Lbl(new Rect(num4, num - 4f * _s, num5, 36f * _s), m.Name, _h2);
		Lbl(new Rect(num4, num + 34f * _s, num5, 22f * _s), m.Category + "  ·  by " + m.Author + "  ·  v" + m.Version.TrimStart(new char[1] { 'v' }) + "  ·  " + Short(m.Downloads) + " downloads  ·  " + Short(m.Endorsements) + " endorsements", Tint(_small, CMuted));
		float by = num + 70f * _s;
		float bx = num4;
		ModEntry modEntry = _cat.Mods.FirstOrDefault((ModEntry e) => e.NexusId == m.Id);
		if (modEntry != null && modEntry.UpdateAvailable && !modEntry.UpdateStaged)
		{
			if (B("Update", primary: true, 120f))
			{
				UpdateMod(modEntry);
			}
		}
		else if (_cat.IsInstalled(m.Id) || m.Id == 51)
		{
			StatusText(new Rect(bx, by, 130f * _s, 42f * _s), "Installed", CGood);
		}
		else if (B((list.Count > 0) ? "Install with requirements" : "Install", primary: true, (list.Count > 0) ? 270 : 120))
		{
			if (list.Count > 0)
			{
				InstallMany(list.Concat(new int[1] { m.Id }).ToList(), "the mod and what it needs");
			}
			else
			{
				InstallFromNexus(m.Id);
			}
		}
		if (bx < num4 + 140f * _s)
		{
			bx = num4 + 140f * _s;
		}
		if (B("Page", primary: false, 92f))
		{
			Application.OpenURL(m.PageUrl);
		}
		if (NexusAccount.SignedIn)
		{
			if (!_nexusListsAsked)
			{
				_nexusListsAsked = true;
				((MonoBehaviour)_host).StartCoroutine(NexusAccount.LoadLists());
			}
			bool endorsed = NexusAccount.Endorsed.Contains(m.Id);
			if (B((_nexusBusy == m.Id * 2) ? "Endorsing…" : (endorsed ? "Endorsed" : "Endorse"), endorsed, 130f) && _nexusBusy == 0)
			{
				_nexusBusy = m.Id * 2;
				NexusMod mod = m;
				string version = modEntry?.Version ?? m.Version;
				((MonoBehaviour)_host).StartCoroutine(NexusAccount.Endorse(m.Id, version, !endorsed, delegate(bool ok, string err)
				{
					_nexusBusy = 0;
					if (!ok)
					{
						Toast(Lang.F("Couldn't endorse {0}: {1}", mod.Name, Lang.T(err)), good: false);
					}
					else
					{
						if (!endorsed)
						{
							mod.Endorsements++;
						}
						else if (mod.Endorsements > 0)
						{
							mod.Endorsements--;
						}
						Toast(Lang.F((!endorsed) ? "Endorsed {0} on Nexus. Thanks, it helps the author!" : "Took back your endorsement of {0}.", mod.Name), good: true);
					}
				}));
			}
			bool tracked = NexusAccount.Tracked.Contains(m.Id);
			if (B((_nexusBusy == m.Id * 2 + 1) ? "Tracking…" : (tracked ? "Tracking" : "Track"), tracked, 120f) && _nexusBusy == 0)
			{
				_nexusBusy = m.Id * 2 + 1;
				NexusMod mod2 = m;
				((MonoBehaviour)_host).StartCoroutine(NexusAccount.Track(m.Id, !tracked, delegate(bool ok, string err)
				{
					_nexusBusy = 0;
					if (!ok)
					{
						Toast(Lang.F("Couldn't change tracking of {0}: {1}", mod2.Name, Lang.T(err)), good: false);
					}
					else
					{
						Toast(Lang.F((!tracked) ? "Tracking {0} on Nexus: its updates show in your Nexus notifications." : "Stopped tracking {0}.", mod2.Name), good: true);
					}
				}));
			}
		}
		else if (B("Endorse", primary: false, 120f))
		{
			Application.OpenURL(m.PageUrl);
			Toast("Opened the page: press Endorse there. Or sign in with Nexus in Settings to endorse right here.", good: true);
		}
		if (B("Report a bug", primary: false, 160f))
		{
			Application.OpenURL(string.Format("https://www.nexusmods.com/{0}/mods/{1}?tab=bugs", "nomaddrive", m.Id));
			Toast("Opened the mod's Bugs page on Nexus Mods: press Report a bug there (you need to be logged in to Nexus).", good: true);
		}
		float num6 = by + 56f * _s;
		string[] array = new string[2]
		{
			"Description & files",
			(details.Images.Count > 0) ? $"Images ({details.Images.Count})" : "Images"
		};
		float num7 = num4;
		for (int num8 = 0; num8 < array.Length; num8++)
		{
			float num9 = CS(_bold, Lang.C(array[num8])).x + 30f * _s;
			if (Btn(new Rect(num7, num6, num9, 36f * _s), array[num8], primary: false, _nexusDetailTab == num8))
			{
				_nexusDetailTab = num8;
				_nexusViewer = -1;
				_scrollY = 0f;
			}
			num7 += num9 + 8f * _s;
		}
		if (_nexusDetailTab == 1)
		{
			if (Btn(new Rect(r.xMax - 190f * _s, num6, 190f * _s, 36f * _s), "More on Nexus", primary: false))
			{
				Application.OpenURL(string.Format("https://www.nexusmods.com/{0}/mods/{1}?tab=images", "nomaddrive", m.Id));
			}
			DrawImages(new Rect(num4, num6 + 48f * _s, num5, r.yMax - num6 - 48f * _s), details.Images, ref _nexusViewer);
			return;
		}
		Rect view = default(Rect);
		view = new Rect(num4, num6 + 48f * _s, num5, r.yMax - num6 - 48f * _s);
		float num10 = num5 - 30f * _s;
		string text = ((details.Description.Length > 0) ? details.Description : ((m.Summary.Length > 0) ? m.Summary : "No description."));
		float num11 = CH(_wrap, Lang.C(text), num10);
		List<NexusFile> list2 = details.Files.Where((NexusFile f) => f.IsCurrent).Concat(details.Files.Where((NexusFile f) => !f.IsCurrent).Take(0)).ToList();
		List<float> list3 = new List<float>();
		foreach (NexusFile item2 in list2)
		{
			string text2 = FileText(item2);
			list3.Add(64f * _s + ((text2.Length > 0) ? (CH(_wrapSmall, Lang.C(text2), num10 - 200f * _s) + 8f * _s) : 0f));
		}
		float contentH = num11 + 60f * _s + list3.Sum() + (float)(list2.Count * 10) * _s + 20f * _s;
		Rect val3 = BeginScroll(view, contentH);
		float y = val3.y;
		Lbl(new Rect(0f, y, num10, num11), text, _wrap);
		y += num11 + 20f * _s;
		Lbl(new Rect(0f, y, num10, 28f * _s), "Files", Tint(_bold, CAccent));
		y += 40f * _s;
		Rect r3 = default(Rect);
		Rect r4 = default(Rect);
		for (int num12 = 0; num12 < list2.Count; num12++)
		{
			NexusFile nexusFile = list2[num12];
			r3 = new Rect(0f, y, num10, list3[num12]);
			if (r3.yMax > -20f && r3.y < view.height + 20f)
			{
				Fill(r3, CRow, 12f * _s);
				string arg = ((nexusFile.Category == "MAIN") ? "Main" : ((nexusFile.Category == "OPTIONAL") ? "Optional" : ((nexusFile.Category == "UPDATE") ? "Update" : ((nexusFile.Category == "MISCELLANEOUS") ? "Extra" : "Old version"))));
				Lbl(new Rect(r3.x + 16f * _s, r3.y + 8f * _s, r3.width - 220f * _s, 26f * _s), nexusFile.Name + ((nexusFile.Version.Length > 0) ? ("  v" + nexusFile.Version.TrimStart(new char[1] { 'v' })) : ""), _bold);
				Lbl(new Rect(r3.x + 16f * _s, r3.y + 34f * _s, r3.width - 220f * _s, 22f * _s), $"{arg}  ·  {nexusFile.Date:d MMM yyyy}" + ((nexusFile.Size > 0) ? $"  ·  {(float)nexusFile.Size / 1048576f:0.#} MB" : ""), Tint(_small, nexusFile.IsCurrent ? CMuted : CWarn));
				string text3 = FileText(nexusFile);
				if (text3.Length > 0)
				{
					Lbl(new Rect(r3.x + 16f * _s, r3.y + 60f * _s, r3.width - 220f * _s, r3.height - 64f * _s), text3, _wrapSmall);
				}
				r4 = new Rect(r3.xMax - 196f * _s, r3.y + 12f * _s, 182f * _s, 40f * _s);
				if (Downloader.CanQueue)
				{
					if (Btn(r4, "Install this one", nexusFile.IsCurrent))
					{
						InstallFile(m.Id, nexusFile.Id);
					}
				}
				else if (nexusFile.IsCurrent && Btn(r4, "Install", primary: true))
				{
					InstallFromNexus(m.Id);
				}
			}
			y += list3[num12] + 10f * _s;
		}
		EndScroll();
		bool B(string text4, bool primary, float w)
		{
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			bool result = Btn(new Rect(bx, by, w * _s, 42f * _s), text4, primary);
			bx += (w + 8f) * _s;
			return result;
		}
	}

	private static string FileText(NexusFile f)
	{
		List<string> list = new List<string>();
		if (f.Description.Length > 0)
		{
			list.Add(Clip(f.Description.Replace("\n", "  "), 260));
		}
		if (f.Changelog.Count > 0)
		{
			list.Add("Changes:  " + string.Join("   •  ", (from c in f.Changelog.Take(6)
				select Clip(c.Replace("\n", " "), 120)).ToArray()));
		}
		return string.Join("\n", list.ToArray());
	}

	private void GetDownloader()
	{
		if (!AppFetcher.Busy)
		{
			Toast("Getting Nomad Mod Downloader (with Check BepInEx) from nomaddrivemods.online…", good: true);
			AppFetcher.Start((MonoBehaviour)(object)_host, delegate(bool ok, string msg)
			{
				Toast(ok ? msg : (msg + " You can also get it from nomaddrivemods.online (How to install › Mod Downloader): https://www.nomaddrivemods.online/downloader"), ok);
			});
		}
	}

	private void ProgressBar(Rect r, float p)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		Fill(r, CField, 11f * _s);
		Fill(new Rect(r.x, r.y, Mathf.Max(22f * _s, r.width * Mathf.Clamp01(p)), r.height), CAccent, 11f * _s);
		string arg = ((AppFetcher.Size > 0) ? $"  {(float)AppFetcher.Size * Mathf.Clamp01(p) / 1048576f:0} / {(float)AppFetcher.Size / 1048576f:0} MB" : "");
		Lbl(r, $"{p * 100f:0}%{arg}", Center(_smallBold, (p > 0.5f) ? CInk : CText));
	}

	private void UpdateMod(ModEntry m)
	{
		if (m.UpdateFrom == Community.HostName)
		{
			int num = ((m.SiteId > 0) ? m.SiteId : m.AltSiteId);
			if (num > 0)
			{
				InstallFromSite(num, 0, m.Name, (m.SiteId == 0) ? ((Action)delegate
				{
					Activity.Add("Switched " + m.Name + " to " + Community.HostName);
					RemoveOldCopy(m);
				}) : null);
			}
		}
		else if (m.NexusId > 0)
		{
			InstallFromNexus(m.NexusId);
		}
	}

	private void RemoveOldCopy(ModEntry m)
	{
		string text = LoaderPaths.Plugins + "/" + Community.SafeName(m.Name);
		if (!m.Rel.Equals(text, StringComparison.OrdinalIgnoreCase) && !m.Rel.StartsWith(text + "/", StringComparison.OrdinalIgnoreCase))
		{
			_cat.Remove(m);
			_cat.ForgetVerdicts();
		}
	}

	private void InstallFromNexus(int modId)
	{
		BrowseNexus(new List<(int, int)> { (modId, 0) }, $"mod #{modId}");
	}

	private void DrawInstalled(Rect r)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02db: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_053f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0541: Unknown result type (might be due to invalid IL or missing references)
		//IL_054b: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05be: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0612: Unknown result type (might be due to invalid IL or missing references)
		//IL_072c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0731: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0822: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d8: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Installed", _h2);
		Lbl(new Rect(r.x, r.y + 34f * _s, r.width, 22f * _s), "Mods in " + LoaderPaths.PluginsShown, Tint(_small, CMuted));
		bool value = _host.AutoStart.Value;
		if (Toggle(new Rect(r.xMax - 380f * _s, r.y + 8f * _s, 380f * _s, 30f * _s), value, "Start new mods without a restart"))
		{
			_host.AutoStart.Value = !value;
			((BaseUnityPlugin)_host).Config.Save();
		}
		float num = r.y + 70f * _s;
		List<ModEntry> list = _cat.Mods.Where((ModEntry m) => m.UpdateAvailable && !m.UpdateStaged && (m.NexusId > 0 || m.SiteId > 0) && m.State != ModState.WillRemove).ToList();
		float num2 = r.width - ((list.Count > 0) ? (250f * _s) : 0f);
		Rect r2 = default(Rect);
		r2 = new Rect(r.x, num, num2, 42f * _s);
		Fill(r2, CField, 11f * _s);
		string text = ((Time.unscaledTime % 1f < 0.5f) ? "|" : " ");
		Lbl(new Rect(r2.x + 16f * _s, r2.y, r2.width - 56f * _s, r2.height), (_filter.Length > 0) ? (_filter + text) : "Find an installed mod — just start typing", Tint(_body, (_filter.Length > 0) ? CText : CMuted));
		if (_filter.Length > 0)
		{
			Rect r3 = default(Rect);
			r3 = new Rect(r2.xMax - 38f * _s, r2.y + 7f * _s, 28f * _s, 28f * _s);
			Lbl(r3, "×", Center(_bold, r3.Contains(Event.current.mousePosition) ? CAccent : CMuted));
			if (Hit(r3))
			{
				_filter = "";
			}
		}
		if (list.Count > 0 && Btn(new Rect(r2.xMax + 10f * _s, num, 240f * _s, 42f * _s), $"Update all ({list.Count})", primary: true))
		{
			foreach (ModEntry item in list.Where((ModEntry m) => m.UpdateFrom == Community.HostName && m.SiteId == 0 && m.AltSiteId > 0))
			{
				ModEntry old = item;
				_afterSiteInstall[item.AltSiteId] = delegate
				{
					RemoveOldCopy(old);
				};
			}
			List<int> list2 = (from m in list
				where m.UpdateFrom == Community.HostName
				select (m.SiteId <= 0) ? m.AltSiteId : m.SiteId into id
				where id > 0
				select id).ToList();
			List<int> list3 = (from m in list
				where m.UpdateFrom != Community.HostName && m.NexusId > 0
				select m.NexusId).ToList();
			if (list2.Count > 0)
			{
				InstallSiteMany(list2);
			}
			if (list3.Count > 0)
			{
				InstallMany(list3, $"{list3.Count} update(s)");
			}
		}
		num += 54f * _s;
		string fix;
		Action action;
		string text2 = HealthBanner(out fix, out action);
		if (text2 != null)
		{
			Rect r4 = default(Rect);
			r4 = new Rect(r.x, num, r.width, 62f * _s);
			Fill(r4, Alpha(CWarn, 0.16f), 12f * _s);
			Lbl(new Rect(r4.x + 18f * _s, r4.y + 8f * _s, r4.width - 290f * _s, r4.height - 16f * _s), text2, Tint(_wrapSmall, CText));
			if (fix != null && Btn(new Rect(r4.xMax - 262f * _s, r4.y + 10f * _s, 248f * _s, 42f * _s), fix, primary: true))
			{
				action();
			}
			num += 74f * _s;
		}
		List<ModEntry> list4 = _cat.Mods.Where((ModEntry m) => _filter.Length == 0 || m.Name.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0 || m.Author.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
		List<(string, List<ModEntry>)> list5 = (from m in list4
			group m by ((m.Author.Length > 0) ? m.Author : "Unknown author").ToLowerInvariant() into g
			select (Key: AuthorName(g.Select((ModEntry m) => m.Author).ToList()), Mods: g.ToList()) into g
			orderby (g.Key == "Unknown author") ? 1 : 0
			select g).ThenBy<(string, List<ModEntry>), string>(((string Key, List<ModEntry> Mods) g) => g.Key, StringComparer.OrdinalIgnoreCase).ToList();
		Rect view = new Rect(r.x, num + 4f * _s, r.width, r.yMax - num - 4f * _s);
		Dictionary<ModEntry, float> dictionary = list4.ToDictionary((ModEntry m) => m, (ModEntry m) => RowHeight(m, view.width - 18f * _s));
		float contentH = dictionary.Values.Sum() + (float)list4.Count * 8f * _s + (float)(list5.Count * 44) * _s + 10f * _s;
		Rect val = BeginScroll(view, contentH);
		float y = val.y;
		if (list4.Count == 0)
		{
			Lbl(new Rect(0f, 0f, val.width, 40f * _s), (_filter.Length > 0) ? ("No installed mod matches \"" + _filter + "\".") : "No mods yet. Find some under Browse mods.", Tint(_body, CMuted));
		}
		foreach (var item2 in list5)
		{
			Section(ref y, val.width, item2.Item1 + "  (" + item2.Item2.Count + ")");
			foreach (ModEntry item3 in item2.Item2)
			{
				float num3 = dictionary[item3];
				if (y + num3 > -40f && y < view.height + 40f)
				{
					ModRow(new Rect(0f, y, val.width, num3), item3);
				}
				y += num3 + 8f * _s;
			}
		}
		EndScroll();
	}

	private string HealthBanner(out string fix, out Action action)
	{
		fix = null;
		action = null;
		if (StartupLog.AnyStrippedUnity && !StartupLog.UnityCompatInstalled && LoaderPaths.IsIgnite)
		{
			return "Some mods use Unity code that Nomad Drive's build left out, so parts of them won't work. Ignite Loader can't put that code back yet.";
		}
		if (StartupLog.AnyStrippedUnity && !StartupLog.UnityCompatInstalled)
		{
			fix = "Open Check BepInEx";
			action = OpenCheck;
			return "Some mods use Unity code that Nomad Drive's build left out. Unity Compatibility (set up by Nomad Mod Downloader's Check BepInEx page) puts it back.";
		}
		if (!LoaderPaths.IsIgnite && File.Exists(Path.Combine(Path.Combine(Paths.GameRootPath, "BepInEx"), "core\\BepInEx.Core.dll")))
		{
			fix = "Open Check BepInEx";
			action = OpenCheck;
			return "Your game has BepInEx 6, which Nomad Mods doesn't support any more. On Nomad Mod Downloader's Check BepInEx page, Fix all replaces it with BepInEx 5: your mods and settings are kept.";
		}
		return null;
	}

	private void OpenCheck()
	{
		if (Downloader.ShowCheck())
		{
			Toast("Opened Check BepInEx in Nomad Mod Downloader.", good: true);
		}
		else
		{
			GetDownloader();
		}
	}

	private List<StartupProblem> ProblemsOf(ModEntry m)
	{
		if (_problems.TryGetValue(m.Rel, out (float, List<StartupProblem>) value) && Time.unscaledTime < value.Item1)
		{
			return value.Item2;
		}
		List<StartupProblem> list;
		try
		{
			list = (m.IsSelf ? new List<StartupProblem>() : StartupLog.For(m));
		}
		catch
		{
			list = new List<StartupProblem>();
		}
		if (m.State == ModState.Running || m.State == ModState.StartedNow)
		{
			list = list.Where((StartupProblem p) => !p.Blocking || p.Kind == ProblemKind.Error).ToList();
		}
		if (!m.IsSelf && (m.State == ModState.Running || m.State == ModState.StartedNow))
		{
			try
			{
				foreach (var (text, list2) in Conflicts.For(m, _cat.Mods))
				{
					list.Add(new StartupProblem
					{
						Kind = ProblemKind.Conflict,
						Plugin = m.Name,
						Other = text,
						Blocking = false,
						Title = "Changes the same game code as " + text,
						Detail = "Both change " + string.Join(", ", list2.Take(4).ToArray()) + ((list2.Count > 4) ? $" and {list2.Count - 4} more" : "") + ". That's often fine; if something acts strangely, try with one of them switched off."
					});
				}
			}
			catch
			{
			}
		}
		_problems[m.Rel] = (Time.unscaledTime + 3f, list);
		return list;
	}

	private bool HasSettings(ModEntry m)
	{
		if (_hasSettings.TryGetValue(m.Rel, out (float, bool) value) && Time.unscaledTime < value.Item1)
		{
			return value.Item2;
		}
		bool flag;
		try
		{
			flag = ModSettings.Has(m);
		}
		catch
		{
			flag = false;
		}
		_hasSettings[m.Rel] = (Time.unscaledTime + 5f, flag);
		return flag;
	}

	private float RowHeight(ModEntry m, float width)
	{
		float num = 76f * _s;
		if (_expanded.Contains(m.Rel))
		{
			List<StartupProblem> list = ProblemsOf(m);
			if (list.Count > 0)
			{
				num += CH(_wrapSmall, Lang.C(ProblemText(list)), width - 40f * _s) + 18f * _s;
			}
		}
		return num;
	}

	private static string ProblemText(List<StartupProblem> probs)
	{
		return string.Join("\n", (from p in probs.Take(3)
			select p.Title + ": " + p.Detail).ToArray());
	}

	private void OpenSettings(ModEntry m)
	{
		_installedScroll = _scrollY;
		_scrollY = 0f;
		_hasFocus = false;
		_settingsFor = m;
		try
		{
			_settings = ModSettings.For(m);
		}
		catch (Exception ex)
		{
			_settings = new List<ModSettings>();
			ModManagerPlugin.Log.LogWarning((object)("Settings: " + ex.Message));
		}
	}

	private void CloseSettings()
	{
		_settingsFor = null;
		_settingsFilter = "";
		_settings = null;
		_editing = (_capturing = (_dragging = null));
		_scrollY = _installedScroll;
		_hasFocus = false;
		_hasSettings.Clear();
	}

	private void DrawNexusAccount(Rect box)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		Fill(box, CCard, 12f * _s);
		float num = box.x + 18f * _s;
		float num2 = 230f * _s;
		float num3 = box.xMax - 14f * _s;
		Lbl(new Rect(num, box.y + 10f * _s, box.width - 520f * _s, 26f * _s), "Nexus Mods account", _bold);
		string text = (NexusAccount.SignedIn ? Lang.F(NexusAccount.UsingTestKey ? "Signed in as {0} with your personal API key (for testing). Endorse and Track work on mod pages." : (NexusAccount.Premium ? "Signed in as {0} (Premium). Endorse and Track work on mod pages." : "Signed in as {0}. Endorse and Track work on mod pages."), NexusAccount.UserName) : (NexusAccount.SigningIn ? NexusAccount.Status : ((!NexusAccount.CanSignIn) ? "Test build: copy your personal API key from Nexus (Site preferences › API keys), then press Use key from clipboard." : "Sign in to endorse and track mods from the game. You sign in on Nexus's own page; the Mods menu never sees your password.")));
		if (!NexusAccount.SignedIn && !NexusAccount.SigningIn && NexusAccount.Status.Length > 0)
		{
			text = NexusAccount.Status;
		}
		Lbl(new Rect(num, box.y + 38f * _s, box.width - num2 * 2f - 60f * _s, box.height - 44f * _s), text, Tint(_wrapSmall, CMuted));
		Rect r = default(Rect);
		r = new Rect(num3 - num2, box.y + (box.height - 42f * _s) / 2f, num2, 42f * _s);
		if (NexusAccount.SignedIn)
		{
			if (Btn(r, "Sign out", primary: false))
			{
				NexusAccount.SignOut();
				Toast("Signed out of Nexus Mods. (To take the Mods menu's access back completely, do it on Nexus too.)", good: true);
			}
		}
		else if (NexusAccount.SigningIn)
		{
			StatusText(r, "Waiting…", CAccent);
		}
		else if (NexusAccount.CanSignIn && Btn(r, "Sign in with Nexus", primary: true))
		{
			((MonoBehaviour)_host).StartCoroutine(NexusAccount.SignIn(delegate(bool ok, string msg)
			{
				Toast(msg, ok);
				_nexusListsAsked = false;
			}));
		}
	}

	private void OpenOwnSettings()
	{
		ModEntry modEntry = _cat.Mods.FirstOrDefault((ModEntry x) => x.IsSelf);
		if (modEntry != null)
		{
			OpenSettings(modEntry);
			_scrollY = 0f;
		}
	}

	private void DrawSettings(Rect r)
	{
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0400: Unknown result type (might be due to invalid IL or missing references)
		//IL_0402: Unknown result type (might be due to invalid IL or missing references)
		//IL_03af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_046e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Unknown result type (might be due to invalid IL or missing references)
		//IL_052b: Unknown result type (might be due to invalid IL or missing references)
		//IL_053e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0537: Unknown result type (might be due to invalid IL or missing references)
		//IL_054e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0679: Unknown result type (might be due to invalid IL or missing references)
		//IL_0689: Unknown result type (might be due to invalid IL or missing references)
		//IL_061f: Unknown result type (might be due to invalid IL or missing references)
		//IL_063f: Unknown result type (might be due to invalid IL or missing references)
		//IL_06dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_070e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0713: Unknown result type (might be due to invalid IL or missing references)
		//IL_07eb: Unknown result type (might be due to invalid IL or missing references)
		bool flag = _tab == 8;
		if (!flag && Btn(new Rect(r.x, r.y, 220f * _s, 40f * _s), "‹  Back to Installed", primary: false))
		{
			CloseSettings();
			return;
		}
		ModEntry settingsFor = _settingsFor;
		Lbl(new Rect(r.x, r.y + 52f * _s, r.width, 36f * _s), flag ? "Mods menu settings" : (settingsFor.Name + " settings"), _h2);
		bool flag2 = _settings.Count > 0 && _settings.All((ModSettings x) => x.Live);
		Lbl(new Rect(r.x, r.y + 88f * _s, r.width - 240f * _s, 22f * _s), flag2 ? "Changes are saved and used right away (some mods only read them when a game loads)." : "Changes are saved to the mod's config file and used the next time the mod starts.", Tint(_small, CMuted));
		ModSettings modSettings = _settings.FirstOrDefault();
		if (modSettings != null && Btn(new Rect(r.xMax - 220f * _s, r.y + 52f * _s, 220f * _s, 40f * _s), "Config file", primary: false))
		{
			OpenFolder(modSettings.File);
		}
		List<(ModSettings, Setting)> list = _settings.SelectMany((ModSettings ms) => from it in ms.Items
			where !it.IsDefault
			select (Owner: ms, It: it)).ToList();
		if (list.Count > 0)
		{
			bool flag3 = _confirmReset && Time.unscaledTime < _confirmUntil;
			if (Btn(new Rect(r.xMax - 450f * _s, r.y + 52f * _s, 220f * _s, 40f * _s), flag3 ? "Sure? Reset all" : $"Reset all ({list.Count})", flag3))
			{
				if (!flag3)
				{
					_confirmReset = true;
					_confirmUntil = Time.unscaledTime + 3f;
				}
				else
				{
					_confirmReset = false;
					int num = 0;
					foreach (var (modSettings2, s) in list)
					{
						if (modSettings2.Reset(s) != null)
						{
							num++;
						}
					}
					Activity.Add($"Reset {list.Count - num} setting(s) of {settingsFor.Name}");
					Toast((num == 0) ? $"Reset {list.Count} setting(s) to their defaults." : $"Reset {list.Count - num}; {num} couldn't be changed.", num == 0);
				}
			}
		}
		float num2 = 0f;
		if (flag && (NexusAccount.CanSignIn || NexusAccount.SignedIn))
		{
			DrawNexusAccount(new Rect(r.x, r.y + 120f * _s, r.width, 92f * _s));
			num2 = 104f * _s;
		}
		Rect r2 = default(Rect);
		r2 = new Rect(r.x, r.y + 120f * _s + num2, r.width, 42f * _s);
		Fill(r2, CField, 11f * _s);
		string text = ((Time.unscaledTime % 1f < 0.5f) ? "|" : " ");
		Lbl(new Rect(r2.x + 16f * _s, r2.y, r2.width - 56f * _s, r2.height), (_settingsFilter.Length > 0) ? (_settingsFilter + text) : "Find a setting — just start typing", Tint(_body, (_settingsFilter.Length > 0) ? CText : CMuted));
		if (_settingsFilter.Length > 0)
		{
			Rect r3 = default(Rect);
			r3 = new Rect(r2.xMax - 38f * _s, r2.y + 7f * _s, 28f * _s, 28f * _s);
			Lbl(r3, "×", Center(_bold, r3.Contains(Event.current.mousePosition) ? CAccent : CMuted));
			if (Hit(r3))
			{
				_settingsFilter = "";
			}
		}
		List<(ModSettings, Setting)> list2 = (from x in _settings.SelectMany((ModSettings ms) => ms.Items.Select((Setting it) => (Owner: ms, It: it)))
			where _settingsFilter.Length == 0 || (x.It.Key + " " + x.It.Description + " " + x.It.Section + " " + Pretty(x.It.Key)).IndexOf(_settingsFilter, StringComparison.OrdinalIgnoreCase) >= 0
			select x).ToList();
		Rect view = default(Rect);
		view = new Rect(r.x, r.y + 174f * _s + num2, r.width, r.height - 174f * _s - num2);
		if (list2.Count == 0 && _settingsFilter.Length > 0)
		{
			Lbl(new Rect(view.x, view.y, view.width, 40f * _s), "No setting matches \"" + _settingsFilter + "\".", Tint(_body, CMuted));
			return;
		}
		if (list2.Count == 0)
		{
			Lbl(new Rect(view.x, view.y, view.width, 60f * _s), "This mod has no settings that BepInEx knows about. Some mods only create their config file after their first start.", Tint(_wrap, CMuted));
			return;
		}
		int num3 = list2.Select<(ModSettings, Setting), (string, string)>(((ModSettings Owner, Setting It) x) => (Guid: x.Owner.Guid, Section: x.It.Section)).Distinct().Count();
		bool flag4 = _settings.Count > 1;
		Rect val = BeginScroll(view, (float)list2.Count * 100f * _s + (float)(num3 * 44) * _s + 10f * _s);
		float y = val.y;
		string text2 = null;
		Rect r4 = default(Rect);
		foreach (var item3 in list2)
		{
			ModSettings item = item3.Item1;
			Setting item2 = item3.Item2;
			string text3 = item.Guid + "|" + item2.Section;
			if (text3 != text2)
			{
				Section(ref y, val.width, (flag4 ? (item.Title + "  ·  ") : "") + item2.Section);
				text2 = text3;
			}
			r4 = new Rect(0f, y, val.width, 92f * _s);
			if (r4.yMax > -20f && r4.y < view.height + 20f)
			{
				SettingRow(r4, item, item2);
			}
			y += 100f * _s;
		}
		EndScroll();
	}

	private void SettingRow(Rect r, ModSettings owner, Setting it)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0325: Unknown result type (might be due to invalid IL or missing references)
		//IL_045a: Unknown result type (might be due to invalid IL or missing references)
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c24: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ac2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ac7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b13: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0531: Unknown result type (might be due to invalid IL or missing references)
		//IL_054c: Unknown result type (might be due to invalid IL or missing references)
		//IL_058a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0637: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a27: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a65: Unknown result type (might be due to invalid IL or missing references)
		//IL_06aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b5d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b56: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_08fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_093c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b9b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0799: Unknown result type (might be due to invalid IL or missing references)
		//IL_079e: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0810: Unknown result type (might be due to invalid IL or missing references)
		//IL_0816: Invalid comparison between Unknown and I4
		//IL_08b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_08be: Invalid comparison between Unknown and I4
		//IL_0826: Unknown result type (might be due to invalid IL or missing references)
		//IL_081a: Unknown result type (might be due to invalid IL or missing references)
		Fill(r, r.Contains(Event.current.mousePosition) ? CCard : CRow, 12f * _s);
		float num = r.width * 0.52f;
		Lbl(new Rect(r.x + 18f * _s, r.y + 8f * _s, num, 28f * _s), Pretty(it.Key), _bold);
		string s = ((it.Description.Length > 0) ? it.Description : "(no description)");
		Lbl(new Rect(r.x + 18f * _s, r.y + 38f * _s, num, r.height - 44f * _s), Clip(s, 170), _wrapSmall);
		float num2 = r.x + num + 30f * _s;
		float num3 = r.xMax - num2 - 16f * _s;
		float num4 = r.y + (r.height - 42f * _s) / 2f;
		float num5 = (it.IsDefault ? 0f : (92f * _s));
		Rect r2 = default(Rect);
		r2 = new Rect(num2, num4, num3 - num5 - ((num5 > 0f) ? (8f * _s) : 0f), 42f * _s);
		if (_capturing == it)
		{
			Fill(r2, Alpha(CAccent, 0.25f), 11f * _s);
			Lbl(r2, "Press a key…  (Esc to cancel)", Center(_bold, CText));
		}
		else if (_editing == it)
		{
			Fill(new Rect(r2.x, r2.y, r2.width - 190f * _s, r2.height), CField, 11f * _s);
			string text = ((Time.unscaledTime % 1f < 0.5f) ? "|" : " ");
			Lbl(new Rect(r2.x + 14f * _s, r2.y, r2.width - 214f * _s, r2.height), _editText + text, _body);
			if (Btn(new Rect(r2.xMax - 182f * _s, r2.y, 88f * _s, r2.height), "Save", primary: true))
			{
				CommitEdit();
			}
			if (Btn(new Rect(r2.xMax - 86f * _s, r2.y, 86f * _s, r2.height), "Cancel", primary: false))
			{
				_editing = null;
			}
		}
		else if (it.IsBool)
		{
			bool flag = string.Equals(it.Value, "true", StringComparison.OrdinalIgnoreCase);
			if (Toggle(r2, flag, flag ? "On" : "Off"))
			{
				Apply(flag ? "false" : "true");
			}
		}
		else if (it.Options != null && it.Options.Count > 0)
		{
			int num6 = Math.Max(0, it.Options.FindIndex((string o) => string.Equals(o, it.Value, StringComparison.OrdinalIgnoreCase)));
			if (Btn(new Rect(r2.x, r2.y, 48f * _s, r2.height), "‹", primary: false))
			{
				Apply(it.Options[(num6 - 1 + it.Options.Count) % it.Options.Count]);
			}
			Fill(new Rect(r2.x + 54f * _s, r2.y, r2.width - 108f * _s, r2.height), CField, 11f * _s);
			Lbl(new Rect(r2.x + 54f * _s, r2.y, r2.width - 108f * _s, r2.height), Pretty(it.Value), Center(_body, CText));
			if (Btn(new Rect(r2.xMax - 48f * _s, r2.y, 48f * _s, r2.height), "›", primary: false))
			{
				Apply(it.Options[(num6 + 1) % it.Options.Count]);
			}
		}
		else if (it.IsNumber)
		{
			double valueOrDefault = Setting.Num(it.Value).GetValueOrDefault();
			double num7 = ((_dragging == it) ? _dragValue : valueOrDefault);
			if (Btn(new Rect(r2.x, r2.y, 48f * _s, r2.height), "−", primary: false))
			{
				Apply((valueOrDefault - it.Step).ToString(CultureInfo.InvariantCulture));
			}
			Rect r3 = default(Rect);
			r3 = new Rect(r2.x + 54f * _s, r2.y, r2.width - 108f * _s, r2.height);
			Fill(r3, CField, 11f * _s);
			if (it.Min.HasValue && it.Max.HasValue && it.Max > it.Min)
			{
				float num8 = (float)((num7 - it.Min.Value) / (it.Max.Value - it.Min.Value));
				Fill(new Rect(r3.x, r3.y, Mathf.Max(16f * _s, r3.width * Mathf.Clamp01(num8)), r3.height), Alpha(CAccent, 0.45f), 11f * _s);
				Event current = Event.current;
				if ((int)current.type == 0 && r3.Contains(current.mousePosition))
				{
					_dragging = it;
					_draggingOwner = owner;
					current.Use();
				}
				if (_dragging == it && ((int)current.type == 3 || (int)current.type == 0))
				{
					float num9 = Mathf.Clamp01((current.mousePosition.x - r3.x) / r3.width);
					_dragValue = it.Min.Value + (double)num9 * (it.Max.Value - it.Min.Value);
					if (it.IsInteger)
					{
						_dragValue = Math.Round(_dragValue);
					}
					current.Use();
				}
				if (_dragging == it && (int)current.type == 1)
				{
					_dragging = null;
					Apply(_dragValue.ToString(CultureInfo.InvariantCulture));
					current.Use();
				}
			}
			Lbl(r3, Num(num7, it.IsInteger), Center(_bold, CText));
			if (Btn(new Rect(r2.xMax - 48f * _s, r2.y, 48f * _s, r2.height), "+", primary: false))
			{
				Apply((valueOrDefault + it.Step).ToString(CultureInfo.InvariantCulture));
			}
		}
		else if (it.IsKey)
		{
			Fill(new Rect(r2.x, r2.y, r2.width - 128f * _s, r2.height), CField, 11f * _s);
			Lbl(new Rect(r2.x, r2.y, r2.width - 128f * _s, r2.height), (it.Value.Length > 0) ? it.Value : "None", Center(_body, CText));
			if (Btn(new Rect(r2.xMax - 120f * _s, r2.y, 120f * _s, r2.height), "Change", primary: false))
			{
				_capturing = it;
				_capturingOwner = owner;
			}
		}
		else
		{
			Fill(new Rect(r2.x, r2.y, r2.width - 108f * _s, r2.height), CField, 11f * _s);
			Lbl(new Rect(r2.x + 14f * _s, r2.y, r2.width - 130f * _s, r2.height), (it.Value.Length > 0) ? it.Value : "(empty)", Tint(_body, (it.Value.Length > 0) ? CText : CMuted));
			if (Btn(new Rect(r2.xMax - 100f * _s, r2.y, 100f * _s, r2.height), "Edit", primary: false))
			{
				_editing = it;
				_editingOwner = owner;
				_editText = it.Value;
			}
		}
		if (num5 > 0f && _editing != it && _capturing != it && Btn(new Rect(r.xMax - 16f * _s - num5, num4, num5, 42f * _s), "Reset", primary: false))
		{
			string text2 = owner.Reset(it);
			if (text2 != null)
			{
				Toast(text2, good: false);
			}
		}
		void Apply(string v)
		{
			string text3 = owner.Set(it, v);
			if (text3 != null)
			{
				Toast(Pretty(it.Key) + ": " + text3, good: false);
			}
			else
			{
				Activity.Add("Set " + owner.Title + " › " + Pretty(it.Key) + " to " + v);
			}
		}
	}

	private void CommitEdit()
	{
		if (_editing != null)
		{
			string text = _editingOwner.Set(_editing, _editText);
			if (text != null)
			{
				Toast(Pretty(_editing.Key) + ": " + text, good: false);
			}
			_editing = null;
		}
	}

	private void CaptureKey(Keyboard kb)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		if (((ButtonControl)kb.escapeKey).wasPressedThisFrame)
		{
			_capturing = null;
			return;
		}
		var enumerator = kb.allKeys.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				KeyControl current = enumerator.Current;
				if (current == null || !((ButtonControl)current).wasPressedThisFrame)
				{
					continue;
				}
				Key keyCode = current.keyCode;
				if (IsModifier(keyCode))
				{
					continue;
				}
				string text = KeyCodeName(keyCode);
				if (text != null)
				{
					List<string> list = new List<string>();
					if (((ButtonControl)kb.leftCtrlKey).isPressed)
					{
						list.Add("LeftControl");
					}
					if (((ButtonControl)kb.rightCtrlKey).isPressed)
					{
						list.Add("RightControl");
					}
					if (((ButtonControl)kb.leftShiftKey).isPressed)
					{
						list.Add("LeftShift");
					}
					if (((ButtonControl)kb.rightShiftKey).isPressed)
					{
						list.Add("RightShift");
					}
					if (((ButtonControl)kb.leftAltKey).isPressed)
					{
						list.Add("LeftAlt");
					}
					if (((ButtonControl)kb.rightAltKey).isPressed)
					{
						list.Add("RightAlt");
					}
					Setting capturing = _capturing;
					string value = ((capturing.TypeName == "KeyCode") ? text : string.Join(" + ", new string[1] { text }.Concat(list).ToArray()));
					string text2 = _capturingOwner.Set(capturing, value);
					if (text2 != null)
					{
						Toast(text2, good: false);
					}
					_capturing = null;
					break;
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
		}
	}

	private static bool IsModifier(Key k)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Invalid comparison between Unknown and I4
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Invalid comparison between Unknown and I4
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Invalid comparison between Unknown and I4
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Invalid comparison between Unknown and I4
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Invalid comparison between Unknown and I4
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Invalid comparison between Unknown and I4
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Invalid comparison between Unknown and I4
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Invalid comparison between Unknown and I4
		if ((int)k != 55 && (int)k != 56 && (int)k != 51 && (int)k != 52 && (int)k != 53 && (int)k != 54 && (int)k != 57)
		{
			return (int)k == 58;
		}
		return true;
	}

	private static string AuthorName(List<string> names)
	{
		List<string> list = names.Where((string n) => n.Length > 0).ToList();
		if (list.Count == 0)
		{
			return "Unknown author";
		}
		return (from n in list
			group n by n into g
			orderby g.Count() descending, g.Key.Count(char.IsUpper)
			select g).First().Key;
	}

	internal unsafe static string KeyCodeName(Key k)
	{
		string text = ((object)(*(Key*)(&k))/*cast due to .constrained prefix*/).ToString();
		if (text.StartsWith("Digit"))
		{
			return "Alpha" + text.Substring(5);
		}
		if (text.StartsWith("Numpad"))
		{
			string text2 = text.Substring(6);
			return text2 switch
			{
				"Enter" => "KeypadEnter", 
				"Divide" => "KeypadDivide", 
				"Multiply" => "KeypadMultiply", 
				"Plus" => "KeypadPlus", 
				"Minus" => "KeypadMinus", 
				"Period" => "KeypadPeriod", 
				"Equals" => "KeypadEquals", 
				_ => "Keypad" + text2, 
			};
		}
		if (text != null)
		{
			int length = text.Length;
			if (length <= 5)
			{
				if (length != 4)
				{
					if (length == 5)
					{
						switch (text[0])
						{
						case 'E':
							if (!(text == "Enter"))
							{
								break;
							}
							return "Return";
						case 'Q':
							if (!(text == "Quote"))
							{
								break;
							}
							return "Quote";
						}
					}
				}
				else
				{
					switch (text[3])
					{
					case 'e':
						break;
					case '1':
						goto IL_026a;
					case '2':
						goto IL_0279;
					case '3':
						goto IL_0288;
					case '4':
						goto IL_0297;
					case '5':
						goto IL_02a6;
					default:
						goto IL_02d5;
					}
					if (text == "None")
					{
						goto IL_02d3;
					}
				}
			}
			else if (length != 9)
			{
				if (length == 11)
				{
					char c = text[0];
					if (c != 'C')
					{
						if (c != 'I')
						{
							if (c == 'P' && text == "PrintScreen")
							{
								return "Print";
							}
						}
						else if (text == "IMESelected")
						{
							goto IL_02d3;
						}
					}
					else if (text == "ContextMenu")
					{
						return "Menu";
					}
				}
			}
			else if (text == "Backquote")
			{
				return "BackQuote";
			}
		}
		goto IL_02d5;
		IL_02a6:
		if (text == "OEM5")
		{
			goto IL_02d3;
		}
		goto IL_02d5;
		IL_0297:
		if (text == "OEM4")
		{
			goto IL_02d3;
		}
		goto IL_02d5;
		IL_02d5:
		return text;
		IL_02d3:
		return null;
		IL_0279:
		if (text == "OEM2")
		{
			goto IL_02d3;
		}
		goto IL_02d5;
		IL_0288:
		if (text == "OEM3")
		{
			goto IL_02d3;
		}
		goto IL_02d5;
		IL_026a:
		if (text == "OEM1")
		{
			goto IL_02d3;
		}
		goto IL_02d5;
	}

	private static string Pretty(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < s.Length; i++)
		{
			char c = s[i];
			if (c == '_')
			{
				stringBuilder.Append(' ');
				continue;
			}
			if (i > 0 && char.IsUpper(c) && char.IsLower(s[i - 1]))
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(c);
		}
		return stringBuilder.ToString();
	}

	private static string Num(double v, bool integer)
	{
		if (!integer)
		{
			return v.ToString((Math.Abs(v) >= 100.0) ? "0.#" : "0.###", CultureInfo.InvariantCulture);
		}
		return Math.Round(v).ToString("0", CultureInfo.InvariantCulture);
	}

	private void DrawProfiles(Rect r)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0344: Unknown result type (might be due to invalid IL or missing references)
		//IL_0349: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0422: Unknown result type (might be due to invalid IL or missing references)
		//IL_047a: Unknown result type (might be due to invalid IL or missing references)
		//IL_050b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0504: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Profiles", _h2);
		Lbl(new Rect(r.x, r.y + 40f * _s, r.width * 0.8f, 50f * _s), "Save which mods are on, then switch between sets in one go. Mods that aren't in a profile are switched off when you use it.", Tint(_wrapSmall, CMuted));
		float num = r.y + 100f * _s;
		if (_naming)
		{
			Rect r2 = default(Rect);
			r2 = new Rect(r.x, num, r.width - 380f * _s, 44f * _s);
			Fill(r2, CField, 11f * _s);
			string text = ((Time.unscaledTime % 1f < 0.5f) ? "|" : " ");
			Lbl(new Rect(r2.x + 16f * _s, r2.y, r2.width - 30f * _s, r2.height), (_profileName.Length > 0) ? (_profileName + text) : "Type a name, e.g. \"Vanilla+\" or \"Everything\"", Tint(_body, (_profileName.Length > 0) ? CText : CMuted));
			if (Btn(new Rect(r2.xMax + 10f * _s, num, 180f * _s, 44f * _s), "Save", primary: true))
			{
				SaveProfile();
			}
			if (Btn(new Rect(r2.xMax + 198f * _s, num, 170f * _s, 44f * _s), "Cancel", primary: false))
			{
				_naming = false;
			}
		}
		else if (Btn(new Rect(r.x, num, 300f * _s, 44f * _s), "Save what's on now…", primary: true))
		{
			_naming = true;
			_profileName = "Profile " + (Profiles.Load().Count + 1);
		}
		num += 64f * _s;
		List<Profile> list = Profiles.Load().OrderBy<Profile, string>((Profile p) => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
		if (list.Count == 0)
		{
			Lbl(new Rect(r.x, num, r.width, 40f * _s), "No profiles yet.", Tint(_body, CMuted));
			return;
		}
		Rect view = default(Rect);
		view = new Rect(r.x, num, r.width, r.yMax - num);
		Rect val = BeginScroll(view, (float)list.Count * 84f * _s);
		float num2 = val.y;
		Rect r3 = default(Rect);
		foreach (Profile item in list)
		{
			r3 = new Rect(0f, num2, val.width, 76f * _s);
			Fill(r3, r3.Contains(Event.current.mousePosition) ? CCard : CRow, 12f * _s);
			int num3 = item.On.Count((ProfileMod x) => _cat.Mods.Any((ModEntry mm) => mm.Rel.Equals(x.Rel, StringComparison.OrdinalIgnoreCase)));
			bool flag = MatchesNow(item);
			Lbl(new Rect(r3.x + 20f * _s, r3.y + 10f * _s, r3.width * 0.5f, 28f * _s), item.Name, _bold);
			Lbl(new Rect(r3.x + 20f * _s, r3.y + 42f * _s, r3.width * 0.6f, 24f * _s), $"{item.On.Count} mod(s) on" + ((num3 < item.On.Count) ? $"  ·  {item.On.Count - num3} not installed" : "") + $"  ·  saved {item.Saved:d MMM}" + (flag ? "  ·  in use" : ""), Tint(_small, flag ? CGood : CMuted));
			float bx = r3.xMax - 14f * _s;
			float by = r3.y + (r3.height - 40f * _s) / 2f;
			bool flag2 = _confirmProfile == item.Name && Time.unscaledTime < _confirmUntil;
			if (B(flag2 ? "Sure?" : "Delete", flag2, 100f))
			{
				if (flag2)
				{
					Profiles.Delete(item.Name);
					_confirmProfile = null;
				}
				else
				{
					_confirmProfile = item.Name;
					_confirmUntil = Time.unscaledTime + 3f;
				}
			}
			if (B("Update", primary: false, 100f))
			{
				Profiles.Capture(item.Name, _cat);
				Toast("Saved what's on now as \"" + item.Name + "\".", good: true);
			}
			if (!flag && B("Use", primary: true, 90f))
			{
				UseProfile(item);
			}
			num2 += 84f * _s;
			bool B(string text2, bool primary, float w)
			{
				//IL_003a: Unknown result type (might be due to invalid IL or missing references)
				bx -= w * _s;
				bool result = Btn(new Rect(bx, by, w * _s, 40f * _s), text2, primary);
				bx -= 8f * _s;
				return result;
			}
		}
		EndScroll();
	}

	private bool MatchesNow(Profile p)
	{
		HashSet<string> want = new HashSet<string>(p.On.Select((ProfileMod x) => x.Rel), StringComparer.OrdinalIgnoreCase);
		return _cat.Mods.Where((ModEntry m) => !m.IsSelf && m.State != ModState.Library).All((ModEntry m) => Profiles.IsOn(m) == want.Contains(m.Rel));
	}

	private void SaveProfile()
	{
		string text = _profileName.Trim();
		if (text.Length != 0)
		{
			Profile profile = Profiles.Capture(text, _cat);
			_naming = false;
			Toast($"Saved \"{profile.Name}\" ({profile.On.Count} mod(s) on).", good: true);
		}
	}

	private void UseProfile(Profile p)
	{
		SaveBackups.Create("before using the profile \"" + p.Name + "\"", automatic: true);
		Activity.Add("Used the profile \"" + p.Name + "\"");
		var (num, source) = Profiles.Apply(p, _cat);
		_cat.RefreshNow();
		int restartItems = _cat.RestartItems;
		Toast((num == 0) ? ("\"" + p.Name + "\" was already in use.") : ("Switched to \"" + p.Name + "\"" + ((_cat.ReloadItems > 0) ? " — press Reload to apply." : ((restartItems > 0) ? " — some changes apply when you restart." : "."))), good: true);
		List<int> list = (from x in source
			where x.NexusId > 0
			select x.NexusId).ToList();
		if (list.Count > 0)
		{
			InstallMany(list, $"{list.Count} mod(s) from \"{p.Name}\" that aren't installed");
		}
	}

	private void InstallMany(List<int> ids, string what)
	{
		BrowseNexus(ids.Select((int i) => (i: i, 0)).ToList(), what);
	}

	private void InstallFile(int modId, int fileId)
	{
		BrowseNexus(new List<(int, int)> { (modId, fileId) }, "another version of a mod");
	}

	private void Section(ref float y, float w, string text)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(4f * _s, y + 8f * _s, w, 28f * _s), text, Tint(_bold, CAccent));
		y += 44f * _s;
	}

	private void ModRow(Rect r, ModEntry m)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0515: Unknown result type (might be due to invalid IL or missing references)
		//IL_0522: Unknown result type (might be due to invalid IL or missing references)
		//IL_059e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0660: Unknown result type (might be due to invalid IL or missing references)
		//IL_066d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0716: Unknown result type (might be due to invalid IL or missing references)
		//IL_0720: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a04: Unknown result type (might be due to invalid IL or missing references)
		bool flag = r.Contains(Event.current.mousePosition);
		Fill(r, flag ? CCard : CRow, 12f * _s);
		bool flag2 = m.State == ModState.Disabled || m.State == ModState.WillRemove;
		GUIStyle val = Tint(_bold, flag2 ? CMuted : CText);
		Lbl(new Rect(r.x + 20f * _s, r.y + 10f * _s, r.width * 0.5f, 28f * _s), m.Name, val);
		float x = CS(val, Lang.C(m.Name)).x;
		if (m.Version.Length > 0)
		{
			Lbl(new Rect(r.x + 30f * _s + x, r.y + 13f * _s, 140f * _s, 24f * _s), "v" + m.Version.TrimStart(new char[1] { 'v' }), Tint(_small, CMuted));
		}
		bool num = !m.IsSelf && NetCheck.AffectsCached(m);
		bool flag3 = false;
		if (num)
		{
			float num2 = ((m.Version.Length > 0) ? (CS(_small, Lang.C("v" + m.Version.TrimStart(new char[1] { 'v' }))).x + 12f * _s) : 0f);
			Rect r2 = default(Rect);
			r2 = new Rect(r.x + 30f * _s + x + num2, r.y + 13f * _s, 24f * _s, 24f * _s);
			Fill(r2, CBad, 6f * _s);
			Lbl(r2, "X", Center(_smallBold, Color.white));
			flag3 = r2.Contains(Event.current.mousePosition);
		}
		(string, Color) tuple = StatusChip(m);
		string text = tuple.Item1;
		Color c = tuple.Item2;
		List<StartupProblem> list = ProblemsOf(m);
		StartupProblem startupProblem = list.FirstOrDefault();
		if (startupProblem != null && startupProblem.Blocking && m.State == ModState.NotLoaded)
		{
			text = "Didn't start: " + startupProblem.Title;
			c = CBad;
		}
		List<string> list2 = new List<string>();
		list2.Add(m.Category);
		if (m.UpdateAvailable && !m.UpdateStaged)
		{
			list2.Add("v" + ModVersion.Clean(m.NexusVersion) + " on " + m.UpdateFrom);
		}
		string text2 = ((m.UpdateFrom == Community.HostName) ? m.NexusLatest : m.SiteLatest);
		if (m.SiteLatest.Length > 0 && m.NexusLatest.Length > 0 && (!m.UpdateAvailable || !ModVersion.Same(text2, m.NexusVersion)))
		{
			list2.Add(m.UpdateAvailable ? ("v" + ModVersion.Clean(text2) + " on " + ((m.UpdateFrom == Community.HostName) ? "Nexus" : Community.HostName)) : (ModVersion.Same(m.SiteLatest, m.NexusLatest) ? "same version on both sites" : ("site v" + ModVersion.Clean(m.SiteLatest) + " · Nexus v" + ModVersion.Clean(m.NexusLatest))));
		}
		if (flag3)
		{
			list2.Clear();
			list2.Add("X: changes multiplayer, so every player needs it. In an online game it changes only back at the main menu");
		}
		else if (m.UpdateStaged)
		{
			list2.Add((!m.LiveLater || _cat.OnlineHold(m)) ? (m.LiveLater ? "updates back at the main menu (multiplayer mod)" : "update applies on restart") : (_host.AtMainMenu ? "updating…" : "press Reload to update"));
		}
		if (startupProblem != null && (!startupProblem.Blocking || m.State != ModState.NotLoaded))
		{
			list2.Add(startupProblem.Title);
		}
		else if (startupProblem == null && m.Note.Length > 0 && m.State != ModState.Running && m.State != ModState.Settling)
		{
			list2.Add(m.Note);
		}
		float x2 = CS(_smallBold, Lang.C(text ?? "")).x;
		if (text != null)
		{
			Lbl(new Rect(r.x + 20f * _s, r.y + 42f * _s, x2 + 4f, 24f * _s), text, Tint(_smallBold, c));
		}
		Rect r3 = default(Rect);
		r3 = new Rect(r.x + 20f * _s + ((text != null) ? (x2 + 12f * _s) : 0f), r.y + 42f * _s, r.width * 0.5f - x2, 24f * _s);
		if (list2.Count > 0)
		{
			Lbl(r3, ((text != null) ? "·  " : "") + string.Join("  ·  ", list2.ToArray()), Tint(_small, (startupProblem != null) ? CWarn : CMuted));
		}
		bool flag4 = _expanded.Contains(m.Rel);
		if (flag4 && list.Count > 0)
		{
			string text3 = ProblemText(list);
			Lbl(new Rect(r.x + 20f * _s, r.y + 72f * _s, r.width - 40f * _s, r.height - 80f * _s), text3, Tint(_wrapSmall, CText));
		}
		float bx = r.xMax - 14f * _s;
		float by = r.y + (76f * _s - 40f * _s) / 2f;
		if (m.IsSelf)
		{
			return;
		}
		if (m.IsLoader)
		{
			StatusText(new Rect(r.xMax - 250f * _s, by + 8f * _s, 240f * _s, 24f * _s), "Part of BepInEx · protected", CMuted);
			return;
		}
		bool flag5 = _confirm == m && Time.unscaledTime < _confirmUntil;
		switch (m.State)
		{
		case ModState.Running:
		case ModState.StartedNow:
		case ModState.Library:
		case ModState.NotLoaded:
			if (B(flag5 ? "Sure?" : "Remove", flag5, 100f))
			{
				RemoveClicked(m, flag5);
			}
			if (B("Disable", primary: false))
			{
				_cat.Disable(m);
			}
			break;
		case ModState.Disabled:
			if (B(flag5 ? "Sure?" : "Remove", flag5, 100f))
			{
				RemoveClicked(m, flag5);
			}
			if (B("Enable", primary: true))
			{
				_cat.Enable(m);
			}
			break;
		case ModState.NeedsRestart:
		case ModState.Failed:
			if (B(flag5 ? "Sure?" : "Remove", flag5, 100f))
			{
				RemoveClicked(m, flag5);
			}
			if (ModCatalog.IsHotReady(m) && !_cat.OnlineHold(m) && B("Start now", primary: true, 120f))
			{
				_cat.TryStart(m);
			}
			break;
		case ModState.WillDisable:
			if (B("Undo", primary: false, 90f))
			{
				_cat.Enable(m);
			}
			if (m.LiveLater && !_cat.OnlineHold(m) && B("Reload", primary: true, 100f))
			{
				_cat.ReloadNow();
			}
			break;
		case ModState.WillEnable:
			if (B("Undo", primary: false, 90f))
			{
				_cat.Disable(m);
			}
			if (m.LiveLater && !_cat.OnlineHold(m) && B("Reload", primary: true, 100f))
			{
				_cat.ReloadNow();
			}
			break;
		case ModState.WillRemove:
			if (B("Undo", primary: false, 90f))
			{
				_cat.UndoRemove(m);
			}
			break;
		}
		if (m.UpdateAvailable && !m.UpdateStaged && m.State != ModState.WillRemove && B((Community.Busy == m.SiteId && m.SiteId > 0) ? "Updating…" : "Update", primary: true, 110f))
		{
			UpdateMod(m);
		}
		if (startupProblem != null)
		{
			var (text4, action) = FixFor(m, startupProblem);
			if (text4 != null && B(text4, primary: true, Mathf.Max(100f, CS(_bold, Lang.C(text4)).x / _s + 30f)))
			{
				action();
			}
			if (B(flag4 ? "Hide" : "Why?", primary: false, 80f))
			{
				if (flag4)
				{
					_expanded.Remove(m.Rel);
				}
				else
				{
					_expanded.Add(m.Rel);
				}
			}
		}
		if (HasSettings(m) && m.State != ModState.WillRemove && B("Settings", primary: false, 110f))
		{
			OpenSettings(m);
		}
		if (m.SiteId > 0 && startupProblem == null && B("Page", primary: false, 84f))
		{
			Application.OpenURL(Community.Site + "index.php?p=mod&id=" + m.SiteId);
		}
		else if (m.NexusId > 0 && startupProblem == null && B("Page", primary: false, 84f))
		{
			Application.OpenURL(string.Format("https://www.nexusmods.com/{0}/mods/{1}", "nomaddrive", m.NexusId));
		}
		bool B(string text5, bool primary, float width = 108f)
		{
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			bx -= width * _s;
			bool result = Btn(new Rect(bx, by, width * _s, 40f * _s), text5, primary);
			bx -= 8f * _s;
			return result;
		}
	}

	private (string, Action) FixFor(ModEntry m, StartupProblem p)
	{
		switch (p.Kind)
		{
		case ProblemKind.MissingDependency:
		{
			string key = ModCatalog.NameKey(StartupLog.Friendly(p.Other));
			ModEntry off = _cat.Mods.FirstOrDefault((ModEntry x) => x != m && (x.State == ModState.Disabled || x.State == ModState.WillDisable) && (ModSettings.PluginsOf(x).Any(((string Guid, string Name) pl) => pl.Guid == p.Other) || ModCatalog.NameKey(x.Name) == key));
			if (off != null)
			{
				return ("Turn on " + Clip(off.Name, 18), delegate
				{
					_cat.Enable(off);
				});
			}
			return ("Find it", delegate
			{
				_tab = 1;
				CloseDetails();
				_search = StartupLog.Friendly(p.Other);
				RunSearch(more: false);
			});
		}
		case ProblemKind.Incompatible:
		case ProblemKind.WrongProcess:
			if (m.State != ModState.Disabled)
			{
				return ("Turn off", delegate
				{
					_cat.Disable(m);
				});
			}
			return (null, null);
		case ProblemKind.NewerCopy:
			return ("Remove copy", delegate
			{
				_cat.Remove(m);
			});
		case ProblemKind.StrippedUnity:
			if (!StartupLog.UnityCompatInstalled)
			{
				return ("Fix it", OpenCheck);
			}
			return ("Restart", Restarter.Restart);
		case ProblemKind.Error:
			if (m.UpdateAvailable)
			{
				return (null, null);
			}
			if (m.NexusId <= 0)
			{
				return ("Open log", delegate
				{
					OpenFolder(StartupLog.LogPath);
				});
			}
			return ("Check page", delegate
			{
				Application.OpenURL(string.Format("https://www.nexusmods.com/{0}/mods/{1}?tab=posts", "nomaddrive", m.NexusId));
			});
		default:
			return (null, null);
		}
	}

	private (string, Color) StatusChip(ModEntry m)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		if (m.IsSelf)
		{
			return ("This menu", CAccent);
		}
		switch (m.State)
		{
		case ModState.Running:
			return ("Enabled", CGood);
		case ModState.StartedNow:
			return ("Started — no restart needed", CGood);
		case ModState.Disabled:
			return ("Disabled", CMuted);
		case ModState.Settling:
			return ("Installing…", CAccent);
		case ModState.NeedsRestart:
			if (!ModCatalog.IsHotReady(m))
			{
				return ("Restart to start", CWarn);
			}
			return (_host.AtMainMenu ? "Ready to start" : "Starts on Reload", CAccent);
		case ModState.WillDisable:
			if (!m.LiveLater)
			{
				return ("Disables on restart", CWarn);
			}
			return ("Turns off on Reload", CAccent);
		case ModState.WillEnable:
			if (!m.LiveLater)
			{
				return ("Enables on restart", CWarn);
			}
			return ("Turns on on Reload", CAccent);
		case ModState.WillRemove:
			if (!m.LiveLater)
			{
				return ("Removed on restart", CWarn);
			}
			return ("Removed on Reload", CAccent);
		case ModState.Library:
			return ("Support files", CMuted);
		case ModState.NotLoaded:
			return ("Not loaded", CBad);
		case ModState.Failed:
			return ("Restart to start", CWarn);
		default:
			return (null, CMuted);
		}
	}

	private void RemoveClicked(ModEntry m, bool confirming)
	{
		if (!confirming)
		{
			_confirm = m;
			_confirmUntil = Time.unscaledTime + 3f;
		}
		else
		{
			_confirm = null;
			_cat.Remove(m);
		}
	}

	private void DrawChanges(Rect r)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0317: Unknown result type (might be due to invalid IL or missing references)
		//IL_0507: Unknown result type (might be due to invalid IL or missing references)
		//IL_0522: Unknown result type (might be due to invalid IL or missing references)
		//IL_0341: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Changes", _h2);
		Lbl(new Rect(r.x, r.y + 40f * _s, r.width * 0.8f, 50f * _s), "Press Reload to apply these now — no restart. Mods are stopped, cleaned up and started fresh in the running game (changes made at the main menu happen straight away). Only the Mods menu itself, preloader patchers and mods that change the game's startup still need a restart.", Tint(_wrapSmall, CMuted));
		List<ModEntry> list = _cat.Mods.Where((ModEntry m) => (m.CanRestartFix && !ModCatalog.IsHotReady(m)) || m.LiveLater || ModCatalog.IsHotReady(m)).ToList();
		float num = r.y + 108f * _s;
		if (list.Count == 0)
		{
			Lbl(new Rect(r.x, num, r.width, 40f * _s), "Nothing waiting — every change so far happened right away.", Tint(_body, CMuted));
			return;
		}
		Rect r2 = default(Rect);
		Rect r3 = default(Rect);
		foreach (ModEntry item in list)
		{
			r2 = new Rect(r.x, num, r.width, 62f * _s);
			Fill(r2, CRow, 12f * _s);
			string text = ((item.State == ModState.WillRemove) ? "Remove" : ((item.State == ModState.WillDisable) ? "Disable" : ((item.State == ModState.WillEnable) ? "Enable" : (item.UpdateStaged ? "Update" : "Start"))));
			Lbl(new Rect(r2.x + 20f * _s, r2.y, 120f * _s, r2.height), text, Tint(_bold, (item.LiveLater || ModCatalog.IsHotReady(item)) ? CAccent : CWarn));
			Lbl(new Rect(r2.x + 140f * _s, r2.y, r2.width - 280f * _s, r2.height), item.Name + ((text == "Start" && item.Note.Length > 0) ? ("  —  " + item.Note) : ""), _body);
			r3 = new Rect(r2.xMax - 104f * _s, r2.y + 11f * _s, 90f * _s, 40f * _s);
			if (item.State == ModState.WillRemove)
			{
				if (Btn(r3, "Undo", primary: false))
				{
					_cat.UndoRemove(item);
				}
			}
			else if (item.State == ModState.WillDisable)
			{
				if (Btn(r3, "Undo", primary: false))
				{
					_cat.Enable(item);
				}
			}
			else if (item.State == ModState.WillEnable && Btn(r3, "Undo", primary: false))
			{
				_cat.Disable(item);
			}
			num += 70f * _s;
			if (num > r.yMax - 80f * _s)
			{
				break;
			}
		}
		float num2 = Mathf.Min(num + 12f * _s, r.yMax - 48f * _s);
		if (_cat.ReloadItems > 0 && Btn(new Rect(r.x, num2, 220f * _s, 46f * _s), "Reload", primary: true))
		{
			_cat.ReloadNow();
		}
		if (_cat.RestartItems > 0 && Btn(new Rect(r.x + ((_cat.ReloadItems > 0) ? (236f * _s) : 0f), num2, 220f * _s, 46f * _s), "Restart game", _cat.ReloadItems == 0))
		{
			Restarter.Restart();
		}
		int heldOnline = _cat.HeldOnline;
		if (heldOnline > 0)
		{
			float num3 = r.x + ((_cat.ReloadItems > 0) ? (236f * _s) : 0f) + ((_cat.RestartItems > 0) ? (236f * _s) : 0f);
			Lbl(new Rect(num3, num2, r.xMax - num3, 46f * _s), $"{heldOnline} mod(s) that change multiplayer wait until you're back at the main menu. Everything else reloads now.", Tint(_wrapSmall, CMuted));
		}
	}

	public void OpenMatch(LobbyInfo info, string lobbyName)
	{
		_matchPreview = info;
		_matchName = lobbyName;
		if (!IsOpen)
		{
			Open((Component)(object)ModManagerPlugin.I?.MainMenu);
		}
		ShowTab(4);
		_mpView = 0;
		_scrollY = 0f;
	}

	private void DrawMultiplayer(Rect r)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_035c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0354: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Multiplayer", _h2);
		Lbl(new Rect(r.x, r.y + 40f * _s, r.width * 0.85f, 66f * _s), "Mods that change what's sent between players (marked with a red X) have to match on every PC, or joining fails and players get dropped. Mods that only change your own screen or controls (a HUD, a cheat menu) can differ.", Tint(_wrapSmall, CMuted));
		string[] array = new string[3]
		{
			"Players",
			"When you host",
			(JoinDoctor.Last != null) ? "Why I was dropped (!)" : "Why I was dropped"
		};
		float num = r.x;
		for (int i = 0; i < array.Length; i++)
		{
			float num2 = CS(_bold, Lang.C(array[i])).x + 40f * _s;
			if (Btn(new Rect(num, r.y + 108f * _s, num2, 40f * _s), array[i], _mpView == i))
			{
				_mpView = i;
				_scrollY = 0f;
			}
			num += num2 + 8f * _s;
		}
		if (Toggle(new Rect(r.xMax - 330f * _s, r.y + 112f * _s, 330f * _s, 32f * _s), SafeJoin.On, "Safe join (no drops)"))
		{
			SafeJoin.On = !SafeJoin.On;
		}
		float num3 = 162f * _s;
		if (SafeJoin.Engaged && SafeJoin.PausedMods.Count > 0)
		{
			string text = (SafeJoin.HostUnknown ? "Playing with a host without mods. " : "") + "Paused while you're in this game, so you don't get dropped: " + string.Join(", ", SafeJoin.PausedMods.ToArray()) + ". They come back when you leave.";
			float num4 = CH(_wrapSmall, Lang.C(text), r.width - 24f * _s) + 16f * _s;
			Fill(new Rect(r.x, r.y + num3 - 6f * _s, r.width, num4), CCard, 10f * _s);
			Lbl(new Rect(r.x + 12f * _s, r.y + num3 + 2f * _s, r.width - 24f * _s, num4), text, Tint(_wrapSmall, CGood));
			num3 += num4 + 10f * _s;
		}
		Rect r2 = default(Rect);
		r2 = new Rect(r.x, r.y + num3, r.width, r.yMax - r.y - num3);
		if (_mpView == 1)
		{
			DrawHosting(r2);
		}
		else if (_mpView == 2)
		{
			DrawDropped(r2);
		}
		else
		{
			DrawPlayers(r2);
		}
	}

	private void DrawMatchPanel(Rect r, LobbyInfo info, string hostName)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_028f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		Fill(r, CCard, 12f * _s);
		List<SharedMod> mine = LobbyMods.Mine(_cat);
		List<SharedMod> list = info.MissingRequired(mine);
		ModDiff modDiff = info.DiffWith(mine);
		Lbl(new Rect(r.x + 20f * _s, r.y + 12f * _s, r.width - 40f * _s, 28f * _s), "Host: " + hostName, _bold);
		string item = LobbyListPatches.Badge(info).Text;
		bool flag = list.Count == 0 && modDiff.CanPlay;
		StatusText(new Rect(r.x + 20f * _s, r.y + 44f * _s, r.width * 0.6f, 24f * _s), flag ? "Your multiplayer mods match" : ((list.Count == 0) ? ("You can join — " + item) : item), (flag || list.Count == 0) ? CGood : CBad);
		List<string> list2 = new List<string>();
		if (list.Count > 0)
		{
			list2.Add("Required by the host: " + Names(list));
		}
		List<SharedMod> list3 = info.MissingOptional(mine);
		if (list3.Count > 0)
		{
			list2.Add("Optional (the host says you can join without them): " + Names(list3));
		}
		if (modDiff.VersionsNet.Any())
		{
			list2.Add("Other version: " + string.Join(", ", modDiff.VersionsNet.Select(((SharedMod Mine, SharedMod Theirs) v) => v.Theirs.Name + " (host v" + v.Theirs.Version + ", you v" + v.Mine.Version + ")").ToArray()));
		}
		if (modDiff.YouHaveNet.Any())
		{
			list2.Add("Host doesn't have (paused while you're in their game): " + Names(modDiff.YouHaveNet));
		}
		if (HostSettings.UsingFor.Count > 0)
		{
			list2.Add("Using the host's settings for: " + string.Join(", ", HostSettings.UsingFor.ToArray()));
		}
		Lbl(new Rect(r.x + 20f * _s, r.y + 74f * _s, r.width - 280f * _s, r.height - 80f * _s), string.Join("\n", list2.ToArray()), Tint(_wrapSmall, CMuted));
		Rect r2 = default(Rect);
		r2 = new Rect(r.xMax - 244f * _s, r.y + 14f * _s, 230f * _s, 42f * _s);
		if (!flag && Btn(r2, "Match host (exact versions)", primary: true))
		{
			MatchHostNow(info.Mods);
		}
		if (MatchHost.HasSaved && Btn(new Rect(r2.x, r2.y + 50f * _s, r2.width, 42f * _s), "Back to my mods", primary: false))
		{
			BackToMyMods();
		}
	}

	private void DrawHosting(Rect r)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_0317: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0350: Unknown result type (might be due to invalid IL or missing references)
		//IL_0359: Unknown result type (might be due to invalid IL or missing references)
		//IL_036c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0424: Unknown result type (might be due to invalid IL or missing references)
		//IL_045b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0454: Unknown result type (might be due to invalid IL or missing references)
		//IL_04af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0532: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y, r.width, 60f * _s), "When you host, players see your multiplayer mods in the lobby list before they join. Pick which ones guests must have, and which mods' settings guests use while they're in your game (their own settings come back when they leave).", Tint(_wrapSmall, CMuted));
		List<ModEntry> list = (from m in _cat.Mods
			where !m.IsSelf && Profiles.IsOn(m) && m.State != ModState.Library
			orderby !NetCheck.AffectsCached(m), m.Name
			select m).ToList();
		List<ModEntry> list2 = list.Where(NetCheck.AffectsCached).ToList();
		int num = list2.Count(HostPrefs.IsRequired);
		Lbl(new Rect(r.x, r.y + 64f * _s, r.width * 0.5f, 30f * _s), (list2.Count == 0) ? "None of your mods change multiplayer: anyone can join." : $"Guests must have {num} of your {list2.Count} multiplayer mod(s); {list2.Count - num} optional.", Tint(_smallBold, (list2.Count == 0) ? CGood : CText));
		if (list2.Count > 0)
		{
			if (Btn(new Rect(r.xMax - 460f * _s, r.y + 58f * _s, 220f * _s, 38f * _s), "All required", primary: false))
			{
				foreach (ModEntry item in list2)
				{
					HostPrefs.SetRequired(item, on: true);
				}
			}
			if (Btn(new Rect(r.xMax - 230f * _s, r.y + 58f * _s, 220f * _s, 38f * _s), "All optional", primary: false))
			{
				foreach (ModEntry item2 in list2)
				{
					HostPrefs.SetRequired(item2, on: false);
				}
			}
		}
		Rect view = default(Rect);
		view = new Rect(r.x, r.y + 108f * _s, r.width, r.height - 108f * _s);
		float num2 = 64f * _s;
		Rect val = BeginScroll(view, (float)list.Count * (num2 + 8f * _s));
		float num3 = val.y;
		Rect r2 = default(Rect);
		foreach (ModEntry item3 in list)
		{
			r2 = new Rect(0f, num3, val.width, num2);
			Fill(r2, r2.Contains(Event.current.mousePosition) ? CCard : CRow, 12f * _s);
			bool flag = NetCheck.AffectsCached(item3);
			Lbl(new Rect(r2.x + 20f * _s, r2.y + 8f * _s, r2.width * 0.45f, 26f * _s), item3.Name, _bold);
			Lbl(new Rect(r2.x + 20f * _s, r2.y + 34f * _s, r2.width * 0.45f, 24f * _s), flag ? ("X  " + NetCheck.Explain(NetCheck.Why(item3))) : "Only changes each player's own game", Tint(_small, flag ? CWarn : CMuted));
			if (flag && Toggle(new Rect(r2.xMax - 560f * _s, r2.y + 16f * _s, 260f * _s, 32f * _s), HostPrefs.IsRequired(item3), HostPrefs.IsRequired(item3) ? "Required" : "Optional"))
			{
				HostPrefs.SetRequired(item3, !HostPrefs.IsRequired(item3));
			}
			if (ModSettings.Has(item3) && Toggle(new Rect(r2.xMax - 290f * _s, r2.y + 16f * _s, 270f * _s, 32f * _s), HostPrefs.SharesSettings(item3), "Guests use my settings"))
			{
				HostPrefs.SetShareSettings(item3, !HostPrefs.SharesSettings(item3));
			}
			num3 += num2 + 8f * _s;
		}
		EndScroll();
	}

	private void DrawDropped(Rect r)
	{
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0298: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		DropReport last = JoinDoctor.Last;
		if (last == null)
		{
			Lbl(new Rect(r.x, r.y, r.width, 80f * _s), "You haven't been dropped from a game this session. If you are, this says why in plain words, and what to do about it.", Tint(_wrap, CMuted));
			return;
		}
		float y = r.y;
		Lbl(new Rect(r.x, y, r.width, 30f * _s), last.Title, Tint(_bold, CWarn));
		y += 34f * _s;
		Lbl(new Rect(r.x, y, r.width, 24f * _s), $"{last.When:HH:mm} · joining {last.Host} · connected for {Mathf.RoundToInt(last.Seconds)} s", Tint(_small, CMuted));
		y += 30f * _s;
		float num = CH(_wrap, Lang.C(last.Why), r.width);
		Lbl(new Rect(r.x, y, r.width, num + 4f), last.Why, _wrap);
		y += num + 14f * _s;
		foreach (string fix in last.Fixes)
		{
			float num2 = CH(_wrapSmall, Lang.C(fix), r.width - 24f * _s);
			Fill(new Rect(r.x, y + 8f * _s, 8f * _s, 8f * _s), CAccent, 4f * _s);
			Lbl(new Rect(r.x + 20f * _s, y, r.width - 24f * _s, num2 + 4f), fix, _wrapSmall);
			y += num2 + 10f * _s;
		}
		if (last.HostInfo != null && Btn(new Rect(r.x, y + 6f * _s, 230f * _s, 42f * _s), "Match host", primary: true))
		{
			MatchHostNow(last.HostInfo.Mods);
		}
		if (MatchHost.HasSaved && Btn(new Rect(r.x + 240f * _s, y + 6f * _s, 230f * _s, 42f * _s), "Back to my mods", primary: false))
		{
			BackToMyMods();
		}
		y += 64f * _s;
		if (last.Log.Count > 0 && y < r.yMax - 60f * _s)
		{
			Lbl(new Rect(r.x, y, r.width, r.yMax - y), "From the game's log:\n" + string.Join("\n", last.Log.ToArray()), Tint(_wrapSmall, CMuted));
		}
	}

	private void DrawPlayers(Rect r)
	{
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0232: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_038c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Unknown result type (might be due to invalid IL or missing references)
		//IL_0484: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0647: Unknown result type (might be due to invalid IL or missing references)
		//IL_064c: Unknown result type (might be due to invalid IL or missing references)
		//IL_066d: Unknown result type (might be due to invalid IL or missing references)
		//IL_068c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0691: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0611: Unknown result type (might be due to invalid IL or missing references)
		//IL_061e: Unknown result type (might be due to invalid IL or missing references)
		float num = r.y;
		LobbyInfo lobbyInfo = _matchPreview ?? ((LobbyMods.InLobby && !LobbyMods.IsHost) ? LobbyMods.Host : null);
		if (lobbyInfo == null && LobbyMods.InLobby && !LobbyMods.IsHost)
		{
			LobbyMods.Player player = LobbyMods.Players.FirstOrDefault((LobbyMods.Player p) => p.IsHost && !p.IsMe && p.Mods != null);
			if (player != null)
			{
				lobbyInfo = new LobbyInfo
				{
					Mods = player.Mods.Where((SharedMod m) => m.Net).ToList()
				};
			}
		}
		if (lobbyInfo != null)
		{
			string hostName = ((_matchPreview != null) ? (_matchName ?? "the game you picked") : (LobbyMods.Players.FirstOrDefault((LobbyMods.Player p) => p.IsHost)?.Name ?? "the host"));
			DrawMatchPanel(new Rect(r.x, num, r.width, 150f * _s), lobbyInfo, hostName);
			if (_matchPreview != null && Btn(new Rect(r.x, num + 158f * _s, 200f * _s, 36f * _s), "Done", primary: false))
			{
				_matchPreview = null;
			}
			num += (float)((_matchPreview != null) ? 204 : 162) * _s;
		}
		else if (MatchHost.HasSaved && Btn(new Rect(r.x, num, 260f * _s, 42f * _s), "Back to my mods", primary: false))
		{
			BackToMyMods();
		}
		if (lobbyInfo == null && MatchHost.HasSaved)
		{
			num += 54f * _s;
		}
		List<SharedMod> list = LobbyMods.Mine(_cat);
		if (Btn(new Rect(r.x, num, 300f * _s, 44f * _s), "Copy my mods as a code", primary: true))
		{
			GUIUtility.systemCopyBuffer = ModList.ToCode(list);
			Toast($"Copied a code for your {list.Count} mod(s). Paste it to your friends.", good: true);
		}
		if (Btn(new Rect(r.x + 310f * _s, num, 280f * _s, 44f * _s), "Copy invite link", primary: true))
		{
			string hostName2 = LobbyMods.Players.FirstOrDefault((LobbyMods.Player p) => p.IsMe)?.Name ?? "";
			string text = ((LobbyMods.InLobby && LobbyMods.IsHost) ? LobbyMods.JoinCode : "");
			GUIUtility.systemCopyBuffer = ModList.ToInviteLink(list, text, hostName2);
			Toast($"Copied an invite link for your {list.Count} mod(s)" + ((text.Length > 0) ? (" and join code " + text) : "") + ". Paste it in Discord: your friends copy it, then in their Mods menu use Multiplayer › Compare with a copied code to get the same mods on the same versions.", good: true);
		}
		if (Btn(new Rect(r.x + 600f * _s, num, 330f * _s, 44f * _s), "Compare with a copied code", primary: false))
		{
			_pasted = ModList.FromCode(GUIUtility.systemCopyBuffer);
			_pastedError = ((_pasted == null) ? "There's no mod code or invite link on the clipboard. Copy the whole code (it starts with NMM:) or link your friend sent, then try again." : null);
			_scrollY = 0f;
		}
		if (_pasted != null && Btn(new Rect(r.x + 940f * _s, num, 220f * _s, 44f * _s), "Match this list", primary: true))
		{
			MatchHostNow(_pasted.Where((SharedMod m) => m.Net).ToList());
		}
		if (_pasted != null && Btn(new Rect(r.x + 1170f * _s, num, 110f * _s, 44f * _s), "Clear", primary: false))
		{
			_pasted = null;
			_pastedError = null;
		}
		num += 60f * _s;
		if (_pastedError != null)
		{
			Lbl(new Rect(r.x, num, r.width, 40f * _s), _pastedError, Tint(_wrapSmall, CWarn));
			num += 44f * _s;
		}
		List<(string, ModDiff, string)> list2 = new List<(string, ModDiff, string)>();
		if (_pasted != null)
		{
			list2.Add(("From the code you copied", ModDiff.Of(list, _pasted), null));
		}
		foreach (LobbyMods.Player item in LobbyMods.Players.Where((LobbyMods.Player p) => !p.IsMe))
		{
			list2.Add((item.Name + (item.IsHost ? "  (host)" : ""), item.Diff, (item.Mods == null) ? "Doesn't have the Mods menu, so their mods can't be compared. Share a code instead." : null));
		}
		if (list2.Count == 0)
		{
			string text2 = ((LobbyMods.Error != null) ? "The lobby check isn't working with this version of the game. Share codes still work." : (LobbyMods.InLobby ? "You're in a lobby, but nobody else is here yet (or they haven't shared their mods)." : "Host or join a game, and everyone's mods are compared here."));
			Lbl(new Rect(r.x, num, r.width, 60f * _s), text2, Tint(_wrap, CMuted));
			return;
		}
		Rect view = new Rect(r.x, num, r.width, r.yMax - num);
		List<float> list3 = list2.Select<(string, ModDiff, string), float>(((string Title, ModDiff Diff, string Note) c) => DiffHeight(c.Diff, c.Note, view.width - 18f * _s)).ToList();
		Rect val = BeginScroll(view, list3.Sum() + (float)(list2.Count * 10) * _s);
		float num2 = val.y;
		for (int num3 = 0; num3 < list2.Count; num3++)
		{
			DiffCard(new Rect(0f, num2, val.width, list3[num3]), list2[num3].Item1, list2[num3].Item2, list2[num3].Item3);
			num2 += list3[num3] + 10f * _s;
		}
		EndScroll();
	}

	private static string Names(IEnumerable<SharedMod> mods)
	{
		return string.Join(", ", mods.Select((SharedMod m) => (m.Name.Length <= 0) ? ("mod #" + m.Id) : m.Name).ToArray());
	}

	private float DiffHeight(ModDiff d, string note, float w)
	{
		float num = 64f * _s;
		if (note != null || d == null || d.Same)
		{
			return num + 30f * _s;
		}
		foreach (var item in DiffLines(d))
		{
			num += CH(_wrapSmall, Lang.C(item.Text), w - 240f * _s) + 18f * _s;
		}
		return num + 10f * _s;
	}

	private static List<(string Text, int Kind)> DiffLines(ModDiff d)
	{
		List<(string, int)> list = new List<(string, int)>();
		List<SharedMod> list2 = d.TheyHaveNet.ToList();
		List<(SharedMod, SharedMod)> list3 = d.VersionsNet.ToList();
		List<SharedMod> list4 = d.YouHaveNet.ToList();
		if (list2.Count > 0)
		{
			list.Add(("Needed, you don't have: " + Names(list2), 0));
		}
		if (list3.Count > 0)
		{
			list.Add(("Needed on the same version: " + string.Join(", ", list3.Select<(SharedMod, SharedMod), string>(((SharedMod Mine, SharedMod Theirs) v) => v.Mine.Name + " (you v" + v.Mine.Version + ", them v" + v.Theirs.Version + ")").ToArray()), 1));
		}
		if (list4.Count > 0)
		{
			list.Add(("Needed, they don't have: " + Names(list4) + " (they install it, or you switch it off)", 2));
		}
		List<SharedMod> list5 = d.TheyHave.Where((SharedMod m) => !m.Net).Concat(d.YouHave.Where((SharedMod m) => !m.Net)).Concat(from v in d.Versions
			where !v.Mine.Net && !v.Theirs.Net
			select v.Mine)
			.ToList();
		if (list5.Count > 0)
		{
			list.Add(("Probably fine to differ (they don't seem to change multiplayer): " + Names(list5), 3));
		}
		return list;
	}

	private void DiffCard(Rect r, string title, ModDiff d, string note)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_044b: Unknown result type (might be due to invalid IL or missing references)
		Fill(r, r.Contains(Event.current.mousePosition) ? CCard : CRow, 12f * _s);
		Lbl(new Rect(r.x + 20f * _s, r.y + 12f * _s, r.width * 0.6f, 28f * _s), title, _bold);
		if (note != null)
		{
			Lbl(new Rect(r.x + 20f * _s, r.y + 44f * _s, r.width - 40f * _s, 40f * _s), note, Tint(_wrapSmall, CMuted));
			return;
		}
		if (d == null)
		{
			Lbl(new Rect(r.x + 20f * _s, r.y + 44f * _s, r.width - 40f * _s, 30f * _s), "Waiting for their mod list…", Tint(_small, CMuted));
			return;
		}
		if (d.Same)
		{
			StatusText(new Rect(r.x + 20f * _s, r.y + 46f * _s, 400f * _s, 24f * _s), "Same mods as you", CGood);
			return;
		}
		StatusText(new Rect(r.xMax - 360f * _s, r.y + 14f * _s, 340f * _s, 24f * _s), d.CanPlay ? "Ready to play together" : "Won't work together yet", d.CanPlay ? CGood : CWarn);
		float num = r.y + 54f * _s;
		Rect r2 = default(Rect);
		foreach (var item3 in DiffLines(d))
		{
			string item = item3.Text;
			int item2 = item3.Kind;
			float num2 = CH(_wrapSmall, Lang.C(item), r.width - 280f * _s);
			Lbl(new Rect(r.x + 20f * _s, num, r.width - 280f * _s, num2 + 4f), item, Tint(_wrapSmall, (item2 == 3) ? CMuted : CWarn));
			r2 = new Rect(r.xMax - 244f * _s, num - 4f * _s, 230f * _s, 38f * _s);
			switch (item2)
			{
			case 0:
			{
				List<int> list2 = (from m in d.TheyHaveNet
					where m.Id > 0
					select m.Id).ToList();
				if (list2.Count > 0 && Btn(r2, (list2.Count == 1) ? "Install it" : $"Install these ({list2.Count})", primary: true))
				{
					InstallMany(list2, $"{list2.Count} mod(s) to match {title}");
				}
				break;
			}
			case 1:
			{
				List<int> list = (from v in d.VersionsNet
					where v.Mine.Id > 0
					select v.Mine.Id).ToList();
				if (list.Count > 0 && Btn(r2, "Get the latest", primary: false))
				{
					InstallMany(list, $"{list.Count} mod(s) on another version");
				}
				break;
			}
			}
			num += num2 + 18f * _s;
		}
	}

	private void DrawActivity(Rect r)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Activity", _h2);
		List<SessionErrors.Entry> list = SessionErrors.Read();
		List<SaveBackups.Backup> list2 = SaveBackups.List();
		int num = list.Count((SessionErrors.Entry e) => e.Level != "Warning");
		string[] array = new string[3]
		{
			"What happened",
			(num > 0) ? $"Errors this session ({num})" : "Errors this session",
			$"Save backups ({list2.Count})"
		};
		float num2 = r.x;
		for (int num3 = 0; num3 < array.Length; num3++)
		{
			float num4 = CS(_bold, Lang.C(array[num3])).x + 40f * _s;
			if (Btn(new Rect(num2, r.y + 48f * _s, num4, 40f * _s), array[num3], _activityView == num3))
			{
				_activityView = num3;
				_scrollY = 0f;
			}
			num2 += num4 + 8f * _s;
		}
		Rect r2 = default(Rect);
		r2 = new Rect(r.xMax - 300f * _s, r.y, 300f * _s, 40f * _s);
		if (Btn(r2, "Export logs for mod devs", primary: true))
		{
			ExportLogsNow();
		}
		Rect view = default(Rect);
		view = new Rect(r.x, r.y + 104f * _s, r.width, r.height - 104f * _s);
		if (_activityView == 0)
		{
			DrawHappened(view);
		}
		else if (_activityView == 1)
		{
			DrawErrors(view, list);
		}
		else
		{
			DrawBackups(view, list2);
		}
	}

	private void DrawHappened(Rect view)
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		List<(DateTime, string)> list = Activity.Recent();
		if (list.Count == 0)
		{
			Lbl(new Rect(view.x, view.y, view.width, 40f * _s), "Nothing yet. Installs, updates, switching mods on and off, profiles and setting changes made here show up in this list.", Tint(_wrap, CMuted));
			return;
		}
		Rect val = BeginScroll(view, (float)list.Count * 40f * _s);
		float num = val.y;
		DateTime? dateTime = null;
		foreach (var (dateTime2, text) in list)
		{
			if (num > -40f * _s && num < view.height + 40f * _s)
			{
				Lbl(new Rect(0f, num, 150f * _s, 40f * _s), ((dateTime == dateTime2.Date) ? "" : (dateTime2.ToString("d MMM") + "  ")) + dateTime2.ToString("HH:mm"), Tint(_small, CMuted));
				Lbl(new Rect(160f * _s, num, val.width - 170f * _s, 40f * _s), text, Tint(_small, CText));
			}
			dateTime = dateTime2.Date;
			num += 40f * _s;
		}
		EndScroll();
	}

	private void DrawErrors(Rect view, List<SessionErrors.Entry> errors)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		if (errors.Count == 0)
		{
			StatusText(new Rect(view.x, view.y + 8f * _s, view.width, 26f * _s), "No errors or warnings since the game started.", CGood);
			return;
		}
		List<float> list = errors.Select((SessionErrors.Entry e) => CH(_wrapSmall, Lang.C(e.Text), view.width - 60f * _s) + 52f * _s).ToList();
		Rect val = BeginScroll(new Rect(view.x, view.y, view.width, view.height - 54f * _s), list.Sum() + (float)(errors.Count * 8) * _s);
		float num = val.y;
		Rect r = default(Rect);
		for (int num2 = 0; num2 < errors.Count; num2++)
		{
			SessionErrors.Entry entry = errors[num2];
			r = new Rect(0f, num, val.width, list[num2]);
			if (r.yMax > -20f && r.y < view.height + 20f)
			{
				Fill(r, CRow, 12f * _s);
				Color c = ((entry.Level == "Warning") ? CWarn : CBad);
				StatusText(new Rect(r.x + 18f * _s, r.y + 10f * _s, r.width - 40f * _s, 24f * _s), entry.Source + ((entry.Count > 1) ? $"  ·  {entry.Count} times" : ""), c);
				Lbl(new Rect(r.x + 18f * _s, r.y + 38f * _s, r.width - 40f * _s, r.height - 44f * _s), entry.Text, Tint(_wrapSmall, CText));
			}
			num += list[num2] + 8f * _s;
		}
		EndScroll();
		if (Btn(new Rect(view.x, view.yMax - 44f * _s, 260f * _s, 42f * _s), "Open the full log", primary: false))
		{
			OpenFolder(StartupLog.LogPath);
		}
	}

	private int Stepper(ref float x, float y, string label, string value)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Expected O, but got Unknown
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		float num = CS(_small, Lang.C(label)).x + 12f * _s;
		Lbl(new Rect(x, y, num, 40f * _s), label, new GUIStyle(Tint(_small, CText))
		{
			alignment = (TextAnchor)3
		});
		x += num;
		int result = 0;
		if (Btn(new Rect(x, y + 2f * _s, 36f * _s, 36f * _s), "-", primary: false))
		{
			result = -1;
		}
		x += 38f * _s;
		Lbl(new Rect(x, y, 92f * _s, 40f * _s), value, Center(_smallBold, CText));
		x += 94f * _s;
		if (Btn(new Rect(x, y + 2f * _s, 36f * _s, 36f * _s), "+", primary: false))
		{
			result = 1;
		}
		x += 36f * _s + 30f * _s;
		return result;
	}

	private void DrawBackups(Rect view, List<SaveBackups.Backup> backups)
	{
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_0289: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0547: Unknown result type (might be due to invalid IL or missing references)
		//IL_0560: Unknown result type (might be due to invalid IL or missing references)
		//IL_0565: Unknown result type (might be due to invalid IL or missing references)
		//IL_050c: Unknown result type (might be due to invalid IL or missing references)
		//IL_051c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c5: Invalid comparison between Unknown and I4
		//IL_05ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_061e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0680: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0763: Unknown result type (might be due to invalid IL or missing references)
		//IL_082b: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a4: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		foreach (SaveBackups.Backup backup3 in backups)
		{
			if (backup3.Auto)
			{
				num++;
			}
		}
		bool flag = _confirmDelete == "*" && Time.unscaledTime < _confirmUntil;
		string text = (flag ? "Sure?" : "Delete automatic backups");
		float num2 = ((num > 0) ? Mathf.Max(CS(_bold, Lang.C("Delete automatic backups")).x + 40f * _s, 160f * _s) : 0f);
		float num3 = 270f * _s + ((num > 0) ? (num2 + 10f * _s) : 0f);
		Lbl(new Rect(view.x, view.y, view.width - num3 - 20f * _s, 64f * _s), Lang.T("Your saves are backed up before this menu changes mods, when a save has changed since the last backup. A backup holds only the saves that changed.") + " " + Lang.F("All backups together take {0}.", SaveBackups.SizeText(SaveBackups.TotalSize)), Tint(_wrapSmall, CMuted));
		if (Btn(new Rect(view.xMax - 270f * _s, view.y, 270f * _s, 42f * _s), "Back up my saves now", primary: true))
		{
			SaveBackups.Backup backup = SaveBackups.Create("by hand", automatic: false);
			Toast((backup != null) ? $"Backed up {backup.Files} save file(s)." : "There were no saves to back up.", backup != null);
		}
		if (num > 0 && Btn(new Rect(view.xMax - num3, view.y, num2, 42f * _s), text, flag))
		{
			if (flag)
			{
				_confirmDelete = null;
				int num4 = SaveBackups.DeleteAutomatic();
				Toast($"Deleted {num4} automatic backup(s).", good: true);
				return;
			}
			_confirmDelete = "*";
			_confirmRestore = null;
			_confirmUntil = Time.unscaledTime + 3f;
		}
		float num5 = view.y + 72f * _s;
		float x = view.x;
		bool automatic = SaveBackups.Automatic;
		float num6 = CS(_small, Lang.C("Back up automatically")).x + 70f * _s;
		if (Toggle(new Rect(x, num5 + 5f * _s, num6, 30f * _s), automatic, "Back up automatically"))
		{
			_host.BackupsOn.Value = !automatic;
			((BaseUnityPlugin)_host).Config.Save();
		}
		x += num6 + 36f * _s;
		bool flag2 = false;
		int keep = SaveBackups.Keep;
		int num7 = Stepper(ref x, num5, "Automatic backups kept", keep.ToString());
		if (num7 != 0 && keep + num7 >= 1 && keep + num7 <= 50)
		{
			_host.BackupsKept.Value = keep + num7;
			flag2 = true;
		}
		int maxMb = SaveBackups.MaxMb;
		num7 = Stepper(ref x, num5, "Most space", (maxMb == 0) ? Lang.T("No limit") : ((maxMb >= 1000 && maxMb % 1000 == 0) ? (maxMb / 1000 + " GB") : (maxMb + " MB")));
		if (num7 != 0)
		{
			int num8 = maxMb;
			if (maxMb == 0)
			{
				num8 = ((num7 < 0) ? SpaceSteps[SpaceSteps.Length - 1] : 0);
			}
			else if (num7 > 0)
			{
				num8 = 0;
				int[] spaceSteps = SpaceSteps;
				foreach (int num9 in spaceSteps)
				{
					if (num9 > maxMb)
					{
						num8 = num9;
						break;
					}
				}
			}
			else
			{
				num8 = SpaceSteps[1];
				for (int num10 = SpaceSteps.Length - 1; num10 >= 1; num10--)
				{
					if (SpaceSteps[num10] < maxMb)
					{
						num8 = SpaceSteps[num10];
						break;
					}
				}
			}
			if (num8 != maxMb)
			{
				_host.BackupsMaxMb.Value = num8;
				flag2 = true;
			}
		}
		if (flag2)
		{
			((BaseUnityPlugin)_host).Config.Save();
			_limitsDueAt = Time.unscaledTime + 3f;
		}
		if (_limitsDueAt > 0f && Time.unscaledTime > _limitsDueAt && (int)Event.current.type == 7)
		{
			_limitsDueAt = 0f;
			SaveBackups.ApplyLimits();
		}
		float num11 = num5 + 54f * _s;
		if (backups.Count == 0)
		{
			Lbl(new Rect(view.x, num11, view.width, 40f * _s), "No backups yet.", Tint(_body, CMuted));
			return;
		}
		Rect val = BeginScroll(new Rect(view.x, num11, view.width, view.yMax - num11), (float)backups.Count * 78f * _s);
		float num12 = val.y;
		SaveBackups.Backup backup2 = null;
		Rect r = default(Rect);
		Rect r2 = default(Rect);
		foreach (SaveBackups.Backup backup4 in backups)
		{
			r = new Rect(0f, num12, val.width, 70f * _s);
			Fill(r, r.Contains(Event.current.mousePosition) ? CCard : CRow, 12f * _s);
			Lbl(new Rect(r.x + 20f * _s, r.y + 8f * _s, r.width * 0.6f, 28f * _s), backup4.Time.ToString("d MMM yyyy  HH:mm"), _bold);
			Lbl(new Rect(r.x + 20f * _s, r.y + 38f * _s, r.width * 0.6f, 24f * _s), ((backup4.Reason.Length > 0) ? (backup4.Reason + "  ·  ") : "") + $"{backup4.Files} file(s), {SaveBackups.SizeText(backup4.Size)}", Tint(_small, CMuted));
			bool flag3 = _confirmRestore == backup4.Dir && Time.unscaledTime < _confirmUntil;
			r2 = new Rect(r.xMax - 14f * _s - 150f * _s, r.y + 15f * _s, 150f * _s, 40f * _s);
			if (Btn(r2, flag3 ? "Sure?" : "Restore", flag3))
			{
				if (!_host.AtMainMenu)
				{
					Toast("Go back to the main menu first: the game has a save open.", good: false);
				}
				else if (!flag3)
				{
					_confirmRestore = backup4.Dir;
					_confirmDelete = null;
					_confirmUntil = Time.unscaledTime + 3f;
				}
				else
				{
					_confirmRestore = null;
					string text2 = SaveBackups.Restore(backup4);
					Toast((text2 == null) ? "Restored. Your saves from before were backed up too." : ("Couldn't restore: " + text2), text2 == null);
				}
			}
			if (Btn(new Rect(r2.x - 108f * _s, r2.y, 100f * _s, 40f * _s), "Folder", primary: false))
			{
				OpenFolder(backup4.Dir);
			}
			bool flag4 = _confirmDelete == backup4.Dir && Time.unscaledTime < _confirmUntil;
			if (Btn(new Rect(r2.x - 216f * _s, r2.y, 100f * _s, 40f * _s), flag4 ? "Sure?" : "Delete", flag4))
			{
				if (!flag4)
				{
					_confirmDelete = backup4.Dir;
					_confirmRestore = null;
					_confirmUntil = Time.unscaledTime + 3f;
				}
				else
				{
					_confirmDelete = null;
					backup2 = backup4;
				}
			}
			num12 += 78f * _s;
		}
		EndScroll();
		if (backup2 != null)
		{
			SaveBackups.Delete(backup2);
			Toast("Deleted the backup.", good: true);
		}
	}

	private void DrawToasts()
	{
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		if (_toasts.Count == 0)
		{
			return;
		}
		_toasts.RemoveAll(((string Text, bool Good, float Until) x) => Time.unscaledTime > x.Until);
		if (_toasts.Count != 0)
		{
			Styles();
			float num = (float)Screen.height - 36f * _s;
			Rect r = default(Rect);
			for (int num2 = _toasts.Count - 1; num2 >= 0; num2--)
			{
				(string Text, bool Good, float Until) tuple = _toasts[num2];
				string item = tuple.Text;
				bool item2 = tuple.Good;
				float item3 = tuple.Until;
				float num3 = Mathf.Min(CS(_body, Lang.C(item)).x + 56f * _s, (float)(Screen.width - 40));
				r = new Rect(((float)Screen.width - num3) / 2f, num - 52f * _s, num3, 48f * _s);
				float num4 = Mathf.Clamp01((item3 - Time.unscaledTime) / 0.4f);
				Fill(r, Alpha(CPanel, 0.96f * num4), 14f * _s);
				Fill(new Rect(r.x + 14f * _s, r.y + 17f * _s, 14f * _s, 14f * _s), Alpha(item2 ? CGood : CWarn, num4), 7f * _s);
				Lbl(new Rect(r.x + 40f * _s, r.y, r.width - 50f * _s, r.height), item, Tint(_body, Alpha(CText, num4)));
				num -= 58f * _s;
			}
		}
	}

	private Rect BeginScroll(Rect view, float contentH)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Invalid comparison between Unknown and I4
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0232: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Invalid comparison between Unknown and I4
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Invalid comparison between Unknown and I4
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		float num = Mathf.Max(0f, contentH - view.height);
		Event current = Event.current;
		if ((int)current.type == 6 && view.Contains(current.mousePosition))
		{
			_scrollY += current.delta.y * 24f * _s;
			current.Use();
		}
		Rect r = default(Rect);
		r = new Rect(view.xMax - 8f * _s, view.y, 8f * _s, view.height);
		if (num > 0f)
		{
			float num2 = Mathf.Max(44f * _s, view.height * view.height / contentH);
			if ((int)current.type == 0)
			{
				Rect val = Grow(r, 6f * _s);
				if (val.Contains(current.mousePosition))
				{
					_dragBar = true;
					current.Use();
				}
			}
			if ((int)current.type == 1)
			{
				_dragBar = false;
			}
			if (_dragBar && ((int)current.type == 3 || (int)current.type == 0))
			{
				_scrollY = (current.mousePosition.y - view.y - num2 / 2f) / (view.height - num2) * num;
				current.Use();
			}
			_scrollY = Mathf.Clamp(_scrollY, 0f, num);
			Fill(r, CField, 4f * _s);
			Fill(new Rect(r.x, view.y + (view.height - num2) * (_scrollY / num), r.width, num2), _dragBar ? CAccent : CEdge, 4f * _s);
		}
		else
		{
			_scrollY = 0f;
		}
		Rect val2 = default(Rect);
		val2 = new Rect(view.x, view.y, view.width - 18f * _s, view.height);
		_curView = new Rect(GUIUtility.GUIToScreenPoint(val2.position), val2.size);
		_inScroll = true;
		GUI.BeginGroup(val2, GUIContent.none, GUIStyle.none);
		return new Rect(0f, 0f - _scrollY, view.width - 18f * _s, contentH);
	}

	private void EndScroll()
	{
		GUI.EndGroup();
		_inScroll = false;
	}

	private bool Hit(Rect r)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Invalid comparison between Unknown and I4
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		if ((int)Event.current.type == 7)
		{
			Rect val = default(Rect);
			val = new Rect(GUIUtility.GUIToScreenPoint(r.position), r.size);
			_navNow.Add((val, (Rect)(_inScroll ? _curView : new Rect(0f, 0f, (float)Screen.width, (float)Screen.height)), _inScroll));
			if (_padMode && _hasFocus && Near(val, _focus))
			{
				Ring(r);
				if (_navActivate)
				{
					_navActivate = false;
					return true;
				}
			}
		}
		return GUI.Button(r, GUIContent.none, _invisible);
	}

	private static bool Near(Rect a, Rect b)
	{
		if (Mathf.Abs(a.x - b.x) < 3f && Mathf.Abs(a.y - b.y) < 3f)
		{
			return Mathf.Abs(a.width - b.width) < 3f;
		}
		return false;
	}

	private void Ring(Rect r)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		float num = 3f * _s;
		Fill(new Rect(r.x - num, r.y - num, r.width + 2f * num, num), CAccent, 0f);
		Fill(new Rect(r.x - num, r.yMax, r.width + 2f * num, num), CAccent, 0f);
		Fill(new Rect(r.x - num, r.y, num, r.height), CAccent, 0f);
		Fill(new Rect(r.xMax, r.y, num, r.height), CAccent, 0f);
	}

	private void FinishNav()
	{
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		_navLast = new List<(Rect, Rect, bool)>(_navNow);
		_navNow.Clear();
		if (!_padMode || _navLast.Count == 0)
		{
			_navActivate = false;
			_navDir = -1;
			return;
		}
		List<(Rect R, Rect View, bool InScroll)> list = _navLast.Where(((Rect R, Rect View, bool InScroll) n) => !n.InScroll || n.View.Overlaps(n.R)).ToList();
		if (!_hasFocus || !_navLast.Any(((Rect R, Rect View, bool InScroll) n) => Near(n.R, _focus)))
		{
			List<(Rect R, Rect View, bool InScroll)> source = (List<(Rect R, Rect View, bool InScroll)>)((list.Count > 0) ? ((IList)list) : ((IList)_navLast));
			Vector2 c = (Vector2)(_hasFocus ? _focus.center : new Vector2(0f, 0f));
			(Rect, Rect, bool) tuple = source.OrderBy<(Rect, Rect, bool), float>(delegate((Rect R, Rect View, bool InScroll) n)
			{
				//IL_0007: Unknown result type (might be due to invalid IL or missing references)
				//IL_000d: Unknown result type (might be due to invalid IL or missing references)
				//IL_0012: Unknown result type (might be due to invalid IL or missing references)
				//IL_0017: Unknown result type (might be due to invalid IL or missing references)
				Vector2 val2 = n.R.center - c;
				return val2.sqrMagnitude;
			}).First();
			if (!_hasFocus)
			{
				tuple = (from n in source
					orderby (n.R.x < (float)Screen.width * 0.3f) ? 1 : 0, n.R.y, n.R.x
					select n).First();
			}
			_focus = tuple.Item1;
			_hasFocus = true;
		}
		if (_navDir >= 0)
		{
			Vector2 center = _focus.center;
			(Rect, Rect, bool)? tuple2 = null;
			float num = float.MaxValue;
			foreach (var item2 in _navLast)
			{
				if (Near(item2.R, _focus))
				{
					continue;
				}
				Rect item = item2.R;
				Vector2 val = item.center - center;
				float num2;
				float num3;
				switch (_navDir)
				{
				case 0:
					num2 = 0f - val.y;
					num3 = Mathf.Abs(val.x);
					break;
				case 1:
					num2 = val.y;
					num3 = Mathf.Abs(val.x);
					break;
				case 2:
					num2 = 0f - val.x;
					num3 = Mathf.Abs(val.y);
					break;
				default:
					num2 = val.x;
					num3 = Mathf.Abs(val.y);
					break;
				}
				if (!(num2 < 4f))
				{
					float num4 = num2 + num3 * 2.5f;
					if (num4 < num)
					{
						num = num4;
						tuple2 = item2;
					}
				}
			}
			if (tuple2.HasValue)
			{
				_focus = tuple2.Value.Item1;
			}
			else if (_navDir == 1)
			{
				_scrollY += 220f * _s;
			}
			else if (_navDir == 0)
			{
				_scrollY -= 220f * _s;
			}
			_navDir = -1;
		}
		(Rect, Rect, bool) tuple3 = _navLast.FirstOrDefault(((Rect R, Rect View, bool InScroll) n) => Near(n.R, _focus));
		if (tuple3.Item3)
		{
			float num5 = 0f;
			if (tuple3.Item1.y < tuple3.Item2.y + 8f * _s)
			{
				num5 = tuple3.Item1.y - tuple3.Item2.y - 16f * _s;
			}
			else if (tuple3.Item1.yMax > tuple3.Item2.yMax - 8f * _s)
			{
				num5 = tuple3.Item1.yMax - tuple3.Item2.yMax + 16f * _s;
			}
			if (Mathf.Abs(num5) > 0.5f)
			{
				_scrollY += num5;
				ref Rect focus = ref _focus;
				focus.y = focus.y - num5;
			}
		}
		_navActivate = false;
	}

	private static void Lbl(Rect r, string text, GUIStyle style)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		GUI.Label(r, Lang.T(text), style);
	}

	private bool Btn(Rect r, string text, bool primary, bool selected = false)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		bool flag = r.Contains(Event.current.mousePosition);
		bool flag2 = flag && Input_MouseHeld();
		Color c;
		Color c2;
		if (primary || selected)
		{
			c = (flag2 ? CWarn : (flag ? CAccentHover : CAccent));
			c2 = CInk;
		}
		else
		{
			c = (flag2 ? CCard : (flag ? CEdge : CLine));
			c2 = CText;
		}
		Fill(r, c, 11f * _s);
		Lbl(r, text, Center(_bold, c2));
		return Hit(r);
	}

	private static bool Input_MouseHeld()
	{
		try
		{
			Mouse current = Mouse.current;
			return current != null && current.leftButton.isPressed;
		}
		catch
		{
			return false;
		}
	}

	private bool Toggle(Rect r, bool on, string text)
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Expected O, but got Unknown
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		Rect r2 = default(Rect);
		r2 = new Rect(r.xMax - 50f * _s, r.y + 3f * _s, 50f * _s, 26f * _s);
		Fill(r2, on ? CAccent : CLine, 13f * _s);
		Fill(new Rect(on ? (r2.xMax - 23f * _s) : (r2.x + 3f * _s), r2.y + 3f * _s, 20f * _s, 20f * _s), on ? CInk : CText, 10f * _s);
		GUIStyle style = new GUIStyle(Tint(_small, CText))
		{
			alignment = (TextAnchor)5
		};
		Lbl(new Rect(r.x, r.y, r.width - 62f * _s, r.height), text, style);
		return Hit(r);
	}

	private void StatusText(Rect r, string text, Color c)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		Fill(new Rect(r.x, r.y + r.height / 2f - 5f * _s, 10f * _s, 10f * _s), c, 5f * _s);
		Lbl(new Rect(r.x + 18f * _s, r.y, r.width, r.height), text, Tint(_smallBold, c));
	}

	private void Glass(Rect r, float radius)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		Fill(r, Alpha(CPanel, 0.9254902f), radius * _s);
	}

	private void DrawSprite(Rect r, Sprite sp)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		Texture2D texture = sp.texture;
		if (!((Object)(object)texture == (Object)null))
		{
			Rect textureRect = sp.textureRect;
			float num = textureRect.width / textureRect.height;
			float num2 = r.width;
			float num3 = num2 / num;
			if (num3 > r.height)
			{
				num3 = r.height;
				num2 = num3 * num;
			}
			Rect val = default(Rect);
			val = new Rect(r.center.x - num2 / 2f, r.center.y - num3 / 2f, num2, num3);
			if (Mathf.Approximately(textureRect.width, (float)((Texture)texture).width) && Mathf.Approximately(textureRect.height, (float)((Texture)texture).height))
			{
				GUI.DrawTexture(val, (Texture)(object)texture, (ScaleMode)0, true);
				return;
			}
			float num4 = val.width / textureRect.width;
			GUI.BeginGroup(val, GUIContent.none, GUIStyle.none);
			GUI.DrawTexture(new Rect((0f - textureRect.x) * num4, (0f - ((float)((Texture)texture).height - textureRect.yMax)) * num4, (float)((Texture)texture).width * num4, (float)((Texture)texture).height * num4), (Texture)(object)texture, (ScaleMode)0, true);
			GUI.EndGroup();
		}
	}

	private void WarmStep()
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Invalid comparison between Unknown and I4
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Expected O, but got Unknown
		try
		{
			if ((_warmStep < 0 && Mathf.Approximately(_warmScale, _s)) || Event.current == null || (int)Event.current.type != 7 || (Object)(object)ModManagerPlugin.I == (Object)null || ((Object)(object)ModManagerPlugin.I.MainMenu == (Object)null && (Object)(object)ModManagerPlugin.I.PauseMenu == (Object)null))
			{
				return;
			}
			if (!Mathf.Approximately(_warmScale, _s))
			{
				_warmScale = _s;
				_warmStep = 0;
			}
			if (_warmStep == 0)
			{
				Styles();
				_warmStep = 1;
				return;
			}
			GUIStyle[] array = (GUIStyle[])(object)new GUIStyle[8] { _body, _bold, _small, _smallBold, _nav, _h2, _wrap, _wrapSmall };
			int num = _warmStep - 1;
			if (num >= array.Length + 2)
			{
				_warmStep = -1;
				return;
			}
			if (num >= array.Length)
			{
				_warmStep++;
				Rehearse(num - array.Length + 1);
				return;
			}
			_warmStep++;
			if (array[num] == null)
			{
				return;
			}
			if (_warmChars == null)
			{
				StringBuilder stringBuilder = new StringBuilder();
				for (char c = ' '; c <= '~'; c = (char)(c + 1))
				{
					stringBuilder.Append(c);
				}
				stringBuilder.Append("‹›…–—·×✓");
				_warmChars = stringBuilder.ToString();
			}
			if (_warmContent == null)
			{
				_warmContent = new GUIContent();
			}
			_warmContent.text = _warmChars;
			long timestamp = Stopwatch.GetTimestamp();
			array[num].CalcSize(_warmContent);
			double num2 = (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
			if (num2 >= 40.0)
			{
				ModManagerPlugin.Log.LogInfo((object)$"Mods menu warm-up: text style {num + 1} of {array.Length} took {num2:0} ms.");
			}
		}
		catch
		{
			_warmStep = -1;
			_warmScale = _s;
		}
	}

	private void Rehearse(int part)
	{
		if (IsOpen)
		{
			return;
		}
		RenderTexture active = RenderTexture.active;
		RenderTexture val = null;
		int count = _navNow.Count;
		long timestamp = Stopwatch.GetTimestamp();
		try
		{
			val = (RenderTexture.active = RenderTexture.GetTemporary(Mathf.Max(16, Screen.width), Mathf.Max(16, Screen.height), 0));
			_rehearsePart = part;
			DrawScreen();
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogInfo((object)("Mods menu warm-up: the practice draw stopped: " + ex.Message));
		}
		finally
		{
			_rehearsePart = 0;
			RenderTexture.active = active;
			if ((Object)(object)val != (Object)null)
			{
				RenderTexture.ReleaseTemporary(val);
			}
			if (_navNow.Count > count)
			{
				_navNow.RemoveRange(count, _navNow.Count - count);
			}
		}
		double num = (double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
		ModManagerPlugin.Log.LogInfo((object)string.Format("Mods menu warm-up: drew {0} once out of sight in {1:0} ms.", (part == 1) ? "its left side" : "its page", num));
	}

	private void Styles()
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Expected O, but got Unknown
		if (!Mathf.Approximately(_styleScale, _s) || _body == null)
		{
			_styleScale = _s;
			if ((Object)(object)_font == (Object)null)
			{
				_font = GameFont();
			}
			_body = S(18, (FontStyle)0, CText);
			_bold = S(18, (FontStyle)1, CText);
			_small = S(15, (FontStyle)0, CMuted);
			_smallBold = S(15, (FontStyle)1, CMuted);
			_nav = S(36, (FontStyle)1, CText);
			_h2 = S(28, (FontStyle)1, CText);
			_wrap = S(17, (FontStyle)0, CText);
			_wrap.wordWrap = true;
			_wrap.alignment = (TextAnchor)0;
			_wrapSmall = S(15, (FontStyle)0, CMuted);
			_wrapSmall.wordWrap = true;
			_wrapSmall.alignment = (TextAnchor)0;
			_invisible = new GUIStyle();
		}
		GUIStyle S(int size, FontStyle fs, Color c)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Expected O, but got Unknown
			GUIStyle val = new GUIStyle
			{
				font = _font,
				fontSize = Mathf.RoundToInt((float)size * _s),
				fontStyle = fs,
				alignment = (TextAnchor)3,
				clipping = (TextClipping)1,
				richText = false
			};
			val.normal.textColor = c;
			return val;
		}
	}

	private static Font GameFont()
	{
		try
		{
			string text = (Lang.Code ?? "en").ToLowerInvariant();
			string text2 = ((!text.StartsWith("zh")) ? (text.StartsWith("ja") ? "notosansjp" : (text.StartsWith("ko") ? "notosanskr" : "notosans")) : ((text.Contains("hant") || text.Contains("tw") || text.Contains("hk")) ? "notosanstc" : "notosanssc"));
			Font val = null;
			int num = -1;
			Font[] array = Resources.FindObjectsOfTypeAll<Font>();
			foreach (Font val2 in array)
			{
				if ((Object)(object)val2 == (Object)null || !val2.dynamic)
				{
					continue;
				}
				string text3 = ((Object)val2).name.ToLowerInvariant();
				if (text3.Contains("noto") && !text3.Contains("italic"))
				{
					string text4 = text3.Split(new char[1] { '-' })[0];
					int num2 = ((text4 == text2) ? 10 : ((text4 == "notosans") ? 4 : 0)) + (text3.Contains("regular") ? 2 : 0) - (text3.Contains("bold") ? 1 : 0);
					if (num2 > num)
					{
						val = val2;
						num = num2;
					}
				}
			}
			if ((Object)(object)val != (Object)null)
			{
				ModManagerPlugin.Log.LogInfo((object)("Mods menu font: " + ((Object)val).name));
				return val;
			}
		}
		catch
		{
		}
		try
		{
			return Font.CreateDynamicFontFromOSFont(new string[3] { "Noto Sans", "Segoe UI", "Arial" }, 18);
		}
		catch
		{
			return null;
		}
	}

	private Texture2D ShadeTex()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected O, but got Unknown
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_shade != (Object)null)
		{
			return _shade;
		}
		_shade = new Texture2D(256, 1, (TextureFormat)4, false)
		{
			wrapMode = (TextureWrapMode)1,
			filterMode = (FilterMode)1
		};
		float[] array = new float[4] { 0f, 0.3f, 0.65f, 1f };
		float[] array2 = new float[4] { 240f, 160f, 95f, 150f };
		for (int i = 0; i < 256; i++)
		{
			float num = (float)i / 255f;
			int j;
			for (j = 0; j < array.Length - 2 && num > array[j + 1]; j++)
			{
			}
			float num2 = (num - array[j]) / (array[j + 1] - array[j]);
			float num3 = Mathf.Lerp(array2[j], array2[j + 1], num2) / 255f;
			_shade.SetPixel(i, 0, new Color(CShade.r, CShade.g, CShade.b, num3));
		}
		_shade.Apply();
		Object.DontDestroyOnLoad((Object)(object)_shade);
		return _shade;
	}

	private static float CH(GUIStyle st, GUIContent c, float w)
	{
		(GUIStyle, string, int) key = (st, c.text ?? "", Mathf.RoundToInt(w));
		if (HeightMemo.TryGetValue(key, out var value))
		{
			return value;
		}
		if (HeightMemo.Count > 4000)
		{
			HeightMemo.Clear();
		}
		return HeightMemo[key] = st.CalcHeight(c, w);
	}

	private static Vector2 CS(GUIStyle st, GUIContent c)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		(GUIStyle, string) key = (st, c.text ?? "");
		if (SizeMemo.TryGetValue(key, out var value))
		{
			return value;
		}
		if (SizeMemo.Count > 4000)
		{
			SizeMemo.Clear();
		}
		return SizeMemo[key] = st.CalcSize(c);
	}

	private static Color Hex(int rgb)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		return new Color((float)((rgb >> 16) & 0xFF) / 255f, (float)((rgb >> 8) & 0xFF) / 255f, (float)(rgb & 0xFF) / 255f, 1f);
	}

	private static GUIStyle Tint(GUIStyle s, Color c)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected O, but got Unknown
		GUIStyle val = new GUIStyle(s);
		val.normal.textColor = c;
		return val;
	}

	private static GUIStyle Center(GUIStyle s, Color c)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		GUIStyle obj = Tint(s, c);
		obj.alignment = (TextAnchor)4;
		return obj;
	}

	private GUIStyle Size(GUIStyle s, int size)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected O, but got Unknown
		return new GUIStyle(s)
		{
			fontSize = Mathf.RoundToInt((float)size * _s)
		};
	}

	private static Color Alpha(Color c, float a)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		c.a = a;
		return c;
	}

	private static Color Lighten(Color c, float d)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		return new Color(Mathf.Min(1f, c.r + d), Mathf.Min(1f, c.g + d), Mathf.Min(1f, c.b + d), c.a);
	}

	private static Rect Grow(Rect r, float d)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		return new Rect(r.x - d, r.y - d, r.width + 2f * d, r.height + 2f * d);
	}

	private static string Short(long n)
	{
		if (n < 1000000)
		{
			if (n < 1000)
			{
				return n.ToString();
			}
			return ((float)n / 1000f).ToString("0.#") + "k";
		}
		return ((float)n / 1000000f).ToString("0.#") + "M";
	}

	private static string Clip(string s, int max)
	{
		if (s.Length > max)
		{
			return s.Substring(0, max - 1).TrimEnd(Array.Empty<char>()) + "…";
		}
		return s;
	}

	private void Fill(Rect r, Color c, float radius)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected O, but got Unknown
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_px == (Object)null)
		{
			_px = new Texture2D(1, 1);
			_px.SetPixel(0, 0, Color.white);
			_px.Apply();
			Object.DontDestroyOnLoad((Object)(object)_px);
		}
		if (radius > 0.01f)
		{
			GUI.DrawTexture(r, (Texture)(object)_px, (ScaleMode)0, true, 0f, c, 0f, radius);
			return;
		}
		Color color = GUI.color;
		GUI.color = c;
		GUI.DrawTexture(r, (Texture)(object)_px);
		GUI.color = color;
	}

	private static void OpenFolder(string path)
	{
		try
		{
			Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"")
			{
				UseShellExecute = true
			});
		}
		catch
		{
			Application.OpenURL("file:///" + path.Replace('\\', '/'));
		}
	}

	private void DrawLobbyFilter()
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Expected O, but got Unknown
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		Rect? val = LobbyFilter.BarRect(44f * _s);
		if (!val.HasValue)
		{
			return;
		}
		Styles();
		Rect r = val.Value;
		Fill(r, Alpha(CPanel, 0.92f), 10f * _s);
		float x = r.x + 12f * _s;
		Lbl(new Rect(x, r.y, 70f * _s, r.height), "Mods:", Tint(_smallBold, CAccent));
		x += 70f * _s;
		if (Pill("Only games I can join", LobbyFilter.Joinable, 210f * _s))
		{
			LobbyFilter.Joinable = !LobbyFilter.Joinable;
		}
		if (Pill("Best match first", LobbyFilter.Best, 170f * _s))
		{
			LobbyFilter.Best = !LobbyFilter.Best;
		}
		string mod = LobbyFilter.Mod;
		string text = ((mod.Length == 0) ? "Using: any mod ▸" : ("Using: " + ((mod.Length > 22) ? (mod.Substring(0, 21) + "…") : mod) + " ▸"));
		float num = Mathf.Min(CS(_smallBold, new GUIContent(text)).x + 30f * _s, r.xMax - x - 60f * _s);
		if (num > 80f * _s && Pill(text, mod.Length > 0, num))
		{
			List<string> list = LobbyFilter.ModsInList();
			int num2 = list.FindIndex((string m) => ModCatalog.NameKey(m) == ModCatalog.NameKey(mod));
			LobbyFilter.Mod = ((list.Count == 0 || num2 == list.Count - 1) ? "" : list[num2 + 1]);
			if (list.Count == 0)
			{
				Toast("None of the games in the list use mods that the Mods menu can see.", good: false);
			}
		}
		if (mod.Length > 0 && Pill("✕", on: false, 40f * _s))
		{
			LobbyFilter.Mod = "";
		}
		bool Pill(string text2, bool on, float w)
		{
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			//IL_007f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0078: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0067: Unknown result type (might be due to invalid IL or missing references)
			//IL_009a: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
			Rect val2 = default(Rect);
			val2 = new Rect(x, r.y + 6f * _s, w, r.height - 12f * _s);
			bool flag = val2.Contains(Event.current.mousePosition);
			Fill(val2, (!on) ? (flag ? CEdge : CLine) : (flag ? CAccentHover : CAccent), 9f * _s);
			Lbl(val2, text2, Center(_smallBold, on ? CInk : CText));
			x += w + 8f * _s;
			return GUI.Button(val2, GUIContent.none, _invisible);
		}
	}

	private void GetSiteVersions(List<MatchHost.Want> wants)
	{
		if (wants.Count != 0)
		{
			SaveBackups.Create("before getting mods on a host's versions", automatic: true);
			((MonoBehaviour)_host).StartCoroutine(GetSiteVersionsRun(wants));
		}
	}

	private IEnumerator GetSiteVersionsRun(List<MatchHost.Want> wants)
	{
		int ok = 0;
		int failed = 0;
		bool restart = false;
		foreach (MatchHost.Want w in wants)
		{
			while (Community.Busy != 0)
			{
				yield return null;
			}
			bool done = false;
			bool good = false;
			string msg = null;
			yield return Community.Install(w.SiteId, w.SiteVersionId, delegate(bool o, string m)
			{
				good = o;
				msg = m;
				done = true;
			});
			if (!done)
			{
				continue;
			}
			if (good)
			{
				ok++;
				if (msg != null && msg.Contains("restart"))
				{
					restart = true;
				}
				continue;
			}
			failed++;
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("Couldn't get " + w.Name + " v" + w.Version + ": " + msg));
			}
		}
		_cat.RefreshNow();
		string text = $"Got {ok} mod(s) from {Community.HostName} on the exact version" + ((failed > 0) ? $"; {failed} failed (see Activity)" : "") + ".";
		if (restart)
		{
			text += " Some replace files in use: restart the game to switch over.";
		}
		else if (_cat.ReloadItems > 0 && !_host.AtMainMenu)
		{
			text += " Press Reload to apply.";
		}
		Toast(text, failed == 0);
	}

	private void GetNexusVersions(List<MatchHost.Want> wants, string what)
	{
		if (wants.Count != 0)
		{
			((MonoBehaviour)_host).StartCoroutine(GetNexusVersionsRun(wants, what));
		}
	}

	private IEnumerator GetNexusVersionsRun(List<MatchHost.Want> wants, string what)
	{
		List<(int, int)> items = new List<(int, int)>();
		foreach (MatchHost.Want w in wants)
		{
			List<NexusFileInfo> files = new List<NexusFileInfo>();
			yield return Nexus.Files(w.NexusId, delegate(List<NexusFileInfo> l)
			{
				files = l;
			});
			string want = (w.Version ?? "").TrimStart('v', 'V');
			items.Add(new ValueTuple<int, int>(item2: (files.FirstOrDefault((NexusFileInfo x) => x.Version.TrimStart('v', 'V') == want && x.Category == "MAIN") ?? files.FirstOrDefault((NexusFileInfo x) => x.Version.TrimStart('v', 'V') == want))?.Id ?? 0, item1: w.NexusId));
		}
		BrowseNexus(items, what);
	}

	private void MatchHostNow(List<SharedMod> hostMods)
	{
		List<string> notFound;
		string text = MatchHost.Run(_cat, hostMods, GetSiteVersions, GetNexusVersions, out notFound);
		if (notFound.Count > 0)
		{
			text = text + " Not on Nexus or the website (ask the host where they got them): " + string.Join(", ", notFound.ToArray()) + ".";
		}
		if (_cat.ReloadItems > 0 && !_host.AtMainMenu)
		{
			text += " Press Reload to apply.";
		}
		Toast(text, good: true);
	}

	private void BackToMyMods()
	{
		Toast(MatchHost.Back(_cat, GetSiteVersions, GetNexusVersions), good: true);
	}

	private void LoadPacks()
	{
		if (_packsLoading)
		{
			return;
		}
		_packsLoading = true;
		_packsError = null;
		((MonoBehaviour)_host).StartCoroutine(SitePacks.List(delegate(List<SitePack> list, string err)
		{
			_packsLoading = false;
			_packsLoaded = true;
			if (err != null)
			{
				_packsError = err;
			}
			else
			{
				_packs.Clear();
				_packs.AddRange(list);
			}
		}));
		if (SiteAccount.Has)
		{
			((MonoBehaviour)_host).StartCoroutine(SitePacks.LoadMine(delegate
			{
			}));
		}
	}

	private void OpenPack(int id, bool edit = false)
	{
		_packListScroll = _scrollY;
		_scrollY = 0f;
		_pack = null;
		_packLoading = id;
		_packEditing = edit;
		_packDeleteArmed = 0f;
		_packSearch = "";
		_packFound.Clear();
		_packNexusFound.Clear();
		((MonoBehaviour)_host).StartCoroutine(SitePacks.Details(id, delegate(SitePack p, string err)
		{
			if (_packLoading == id)
			{
				_packLoading = 0;
				if (p != null)
				{
					_pack = p;
					{
						foreach (SiteMod mod in p.ModList)
						{
							_cat.SetSiteInfo(mod);
						}
						return;
					}
				}
				Toast(err ?? "Couldn't load the pack.", good: false);
				ClosePack();
			}
		}));
	}

	private void ClosePack()
	{
		_pack = null;
		_packLoading = 0;
		_packEditing = false;
		_packNaming = false;
		_scrollY = _packListScroll;
	}

	private bool IsMyPack(int id)
	{
		return SitePacks.Mine.Any((SitePack p) => p.Id == id);
	}

	private void SubscribePack(SitePack p)
	{
		if (!SiteAccount.Has)
		{
			NeedAccount("subscribe to packs");
		}
		else
		{
			if (_packBusy != 0)
			{
				return;
			}
			_packBusy = p.Id;
			bool flag = !p.Subscribed;
			((MonoBehaviour)_host).StartCoroutine(SitePacks.Subscribe(p.Id, flag, delegate(bool ok, bool on, string err)
			{
				_packBusy = 0;
				if (!ok)
				{
					Toast(err, good: false);
				}
				else
				{
					p.Subscribed = on;
					foreach (SitePack item in _packs.Where((SitePack x) => x.Id == p.Id))
					{
						item.Subscribed = on;
					}
					if (on)
					{
						p.Subscribers++;
					}
					else
					{
						p.Subscribers = Math.Max(0, p.Subscribers - 1);
					}
					Toast(on ? $"Subscribed to {p.Name}: its {p.Mods} mods install now and keep themselves updated." : ("Unsubscribed from " + p.Name + ". Its mods are removed, except ones you subscribed to some other way."), good: true);
					if (on)
					{
						InstallNexusRequirements((from n in p.Nexus
							where !_cat.IsInstalled(n.Id)
							select n.Id).ToList(), p.Name);
					}
					((MonoBehaviour)_host).StartCoroutine(Community.SyncSubscriptions(delegate(string msg, bool good)
					{
						Toast(msg, good);
					}, delegate
					{
						_cat.RefreshNow();
					}, force: true));
				}
			}));
		}
	}

	private void NeedAccount(string what)
	{
		_siteAskAccount = true;
		Toast("Sign in to your website account first (top of Browse mods), then you can " + what + ".", good: true);
		ShowTab(6);
	}

	private List<SiteInstall> InstalledSiteMods()
	{
		return (from i in Community.Installed()
			where i.Id > 0 && !ModEntry.IsLoaderName(i.Name)
			group i by i.Id into g
			select g.First()).OrderBy<SiteInstall, string>((SiteInstall i) => i.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private void StartNewPack()
	{
		if (!SiteAccount.Has)
		{
			NeedAccount("make packs");
			return;
		}
		_packNaming = true;
		_packRenaming = 0;
		_packName = ((SiteAccount.Name.Length > 0) ? (SiteAccount.Name + "'s") : "My") + " mods";
	}

	private void FinishNaming()
	{
		string text = _packName.Trim();
		if (text.Length < 3)
		{
			Toast("Give the pack a name (at least 3 letters).", good: false);
			return;
		}
		_packNaming = false;
		if (_packRenaming != 0)
		{
			int id = _packRenaming;
			((MonoBehaviour)_host).StartCoroutine(SitePacks.Rename(id, text, delegate(SitePack p, string err)
			{
				if (p == null)
				{
					Toast(err, good: false);
				}
				else
				{
					if (_pack != null && _pack.Id == id)
					{
						_pack.Name = p.Name;
					}
					foreach (SitePack item in _packs.Where((SitePack x) => x.Id == id))
					{
						item.Name = p.Name;
					}
					Toast("Pack renamed.", good: true);
				}
			}));
			return;
		}
		List<int> mods = (_packFromInstalled ? (from i in InstalledSiteMods()
			select i.Id).ToList() : new List<int>());
		_packBusy = -1;
		((MonoBehaviour)_host).StartCoroutine(SitePacks.Create(text, mods, delegate(SitePack p, string err)
		{
			_packBusy = 0;
			if (p == null)
			{
				Toast(err, good: false);
			}
			else
			{
				Toast((mods.Count > 0) ? $"Made {p.Name} with {p.Mods} of your mods. Others can subscribe to it on the website and in the game." : ("Made " + p.Name + ". Now add its mods."), good: true);
				_packsMineView = true;
				LoadPacks();
				OpenPack(p.Id, edit: true);
			}
		}));
	}

	private void PackAdd(SitePack p, int modId, string name)
	{
		if (_packBusy != 0)
		{
			return;
		}
		_packBusy = p.Id;
		((MonoBehaviour)_host).StartCoroutine(SitePacks.Add(p.Id, modId, delegate(SitePack np, string err)
		{
			_packBusy = 0;
			if (np == null)
			{
				Toast(err, good: false);
			}
			else
			{
				Toast("Added " + name + " to " + p.Name + ". Subscribers get it at their next sync.", good: true);
				if (_pack != null && _pack.Id == p.Id)
				{
					OpenPackKeepEditing();
				}
			}
		}));
	}

	private void PackAddNexus(SitePack p, int nexusId, string name)
	{
		if (_packBusy != 0)
		{
			return;
		}
		_packBusy = p.Id;
		((MonoBehaviour)_host).StartCoroutine(SitePacks.AddNexus(p.Id, nexusId, delegate(SitePack np, string err)
		{
			_packBusy = 0;
			if (np == null)
			{
				Toast(err, good: false);
			}
			else
			{
				Toast("Added " + name + " (Nexus Mods) to " + p.Name + ".", good: true);
				if (_pack != null && _pack.Id == p.Id)
				{
					OpenPackKeepEditing();
				}
			}
		}));
	}

	private void PackRemoveNexus(SitePack p, PackNexus n)
	{
		if (_packBusy != 0)
		{
			return;
		}
		_packBusy = p.Id;
		((MonoBehaviour)_host).StartCoroutine(SitePacks.RemoveNexus(p.Id, n.Id, delegate(SitePack np, string err)
		{
			_packBusy = 0;
			if (np == null)
			{
				Toast(err, good: false);
			}
			else
			{
				p.Nexus.RemoveAll((PackNexus x) => x.Id == n.Id);
				Toast("Removed " + n.Name + " from " + p.Name + ".", good: true);
			}
		}));
	}

	private void PackRemove(SitePack p, SiteMod m)
	{
		if (_packBusy != 0)
		{
			return;
		}
		_packBusy = p.Id;
		((MonoBehaviour)_host).StartCoroutine(SitePacks.Remove(p.Id, m.Id, delegate(SitePack np, string err)
		{
			_packBusy = 0;
			if (np == null)
			{
				Toast(err, good: false);
			}
			else
			{
				p.ModList.RemoveAll((SiteMod x) => x.Id == m.Id);
				p.Mods = p.ModList.Count;
				Toast("Removed " + m.Name + " from " + p.Name + ".", good: true);
			}
		}));
	}

	private void OpenPackKeepEditing()
	{
		int id = _pack.Id;
		float scroll = _scrollY;
		string search = _packSearch;
		List<SiteMod> found = _packFound.ToList();
		List<NexusMod> nfound = _packNexusFound.ToList();
		((MonoBehaviour)_host).StartCoroutine(SitePacks.Details(id, delegate(SitePack p, string err)
		{
			if (p != null && _pack != null && _pack.Id == id)
			{
				_pack = p;
				_scrollY = scroll;
				_packSearch = search;
				_packFound.Clear();
				_packFound.AddRange(found);
				_packNexusFound.Clear();
				_packNexusFound.AddRange(nfound);
			}
		}));
	}

	private void RunPackSearch()
	{
		if (_packSearching || _packSearch.Trim().Length == 0)
		{
			return;
		}
		_packSearching = true;
		string text = _packSearch.Trim();
		int waiting = 2;
		string firstErr = null;
		_packFound.Clear();
		_packNexusFound.Clear();
		((MonoBehaviour)_host).StartCoroutine(Community.Search(text, 0, null, 1, delegate(List<SiteMod> list, int total, Dictionary<string, int> counts, string err)
		{
			if (err == null)
			{
				_packFound.AddRange(list.Where((SiteMod m) => !ModEntry.IsLoaderName(m.Name)).Take(12));
			}
			Finished(err);
		}));
		((MonoBehaviour)_host).StartCoroutine(Nexus.Search(text, 0, 0, 12, delegate(List<NexusMod> list, int total, string err)
		{
			if (err == null && list != null)
			{
				_packNexusFound.AddRange(list.Where((NexusMod n) => !n.Hidden && n.Id != 7 && n.Id != 51 && !ModEntry.IsLoaderName(n.Name)).Take(8));
			}
			Finished(err);
		}));
		void Finished(string err)
		{
			if (err != null && firstErr == null)
			{
				firstErr = err;
			}
			if (--waiting <= 0)
			{
				_packSearching = false;
				if (_packFound.Count == 0 && _packNexusFound.Count == 0)
				{
					Toast(firstErr ?? ("No mods on the website or Nexus Mods match \"" + text + "\"."), good: false);
				}
			}
		}
	}

	private void DrawPacks(Rect r)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Unknown result type (might be due to invalid IL or missing references)
		//IL_0329: Unknown result type (might be due to invalid IL or missing references)
		//IL_036c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0475: Unknown result type (might be due to invalid IL or missing references)
		//IL_0487: Unknown result type (might be due to invalid IL or missing references)
		//IL_048c: Unknown result type (might be due to invalid IL or missing references)
		//IL_040b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0501: Unknown result type (might be due to invalid IL or missing references)
		if (!_packsLoaded && !_packsLoading)
		{
			LoadPacks();
		}
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Mod packs", _h2);
		float num = r.xMax - 190f * _s;
		if (Btn(new Rect(num, r.y + 4f * _s, 190f * _s, 40f * _s), "+  Make a pack", primary: true) && _packBusy == 0)
		{
			StartNewPack();
		}
		num -= 138f * _s;
		if (Btn(new Rect(num, r.y + 4f * _s, 130f * _s, 40f * _s), _packsLoading ? "Refreshing…" : "Refresh", primary: false) && !_packsLoading)
		{
			LoadPacks();
		}
		Lbl(new Rect(r.x, r.y + 34f * _s, num - r.x - 12f * _s, 44f * _s), "Sets of mods put together by players. Subscribe to a pack and every mod in it installs now and keeps itself updated, including mods added to the pack later.", Tint(_wrapSmall, CMuted));
		float y = r.y + 86f * _s;
		if (_packNaming && _packRenaming == 0)
		{
			DrawPackNaming(new Rect(r.x, y, r.width, 0f), ref y);
		}
		string[] array = new string[2]
		{
			"All packs",
			SiteAccount.Has ? $"My packs ({SitePacks.Mine.Count})" : "My packs"
		};
		float num2 = r.x;
		for (int i = 0; i < 2; i++)
		{
			float num3 = CS(_bold, Lang.C(array[i])).x + 30f * _s;
			if (Btn(new Rect(num2, y, num3, 38f * _s), array[i], primary: false, _packsMineView == (i == 1)))
			{
				if (i == 1 && !SiteAccount.Has)
				{
					NeedAccount("make packs");
				}
				else
				{
					_packsMineView = i == 1;
					_scrollY = 0f;
				}
			}
			num2 += num3 + 8f * _s;
		}
		y += 52f * _s;
		Rect view = default(Rect);
		view = new Rect(r.x, y, r.width, r.yMax - y);
		if (_packsError != null && _packs.Count == 0)
		{
			Lbl(new Rect(view.x, view.y, view.width, 50f * _s), _packsError, Tint(_wrap, CBad));
			if (Btn(new Rect(view.x, view.y + 56f * _s, 140f * _s, 40f * _s), "Try again", primary: true))
			{
				LoadPacks();
			}
			return;
		}
		List<SitePack> list = (_packsMineView ? SitePacks.Mine.Select(delegate(SitePack m)
		{
			SitePack sitePack = _packs.FirstOrDefault((SitePack p) => p.Id == m.Id);
			return (sitePack == null) ? m : Merge(sitePack, m);
		}).ToList() : _packs);
		if (list.Count == 0)
		{
			Lbl(new Rect(view.x, view.y, view.width, 60f * _s), _packsLoading ? "Loading packs…" : (_packsMineView ? "You haven't made a pack yet. Press Make a pack: it can start with the website mods you have installed." : "No mod packs yet. Make the first one!"), Tint(_wrap, CMuted));
			return;
		}
		int num4 = ((view.width > 1300f * _s) ? 3 : 2);
		float num5 = (view.width - 18f * _s - (float)(num4 - 1) * 14f * _s) / (float)num4;
		int num6 = (list.Count + num4 - 1) / num4;
		Rect val = BeginScroll(view, (float)num6 * 170f * _s);
		Rect r2 = default(Rect);
		for (int num7 = 0; num7 < list.Count; num7++)
		{
			r2 = new Rect((float)(num7 % num4) * (num5 + 14f * _s), val.y + (float)(num7 / num4) * 170f * _s, num5, 156f * _s);
			if (!(r2.yMax < -50f) && !(r2.y > view.height + 50f))
			{
				PackCard(r2, list[num7]);
			}
		}
		EndScroll();
	}

	private static SitePack Merge(SitePack pub, SitePack mine)
	{
		pub.ModIds = mine.ModIds;
		pub.Live = mine.Live;
		return pub;
	}

	private void DrawPackNaming(Rect r, ref float y)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		bool flag = _packRenaming != 0;
		Rect r2 = default(Rect);
		r2 = new Rect(r.x, y, r.width, (float)(flag ? 74 : 112) * _s);
		Fill(r2, Alpha(CAccent, 0.12f), 12f * _s);
		Rect r3 = default(Rect);
		r3 = new Rect(r2.x + 16f * _s, r2.y + 14f * _s, r2.width - 420f * _s, 44f * _s);
		Fill(r3, CField, 11f * _s);
		string text = ((Time.unscaledTime % 1f < 0.5f) ? "|" : " ");
		Lbl(new Rect(r3.x + 16f * _s, r3.y, r3.width - 30f * _s, r3.height), (_packName.Length > 0) ? (_packName + text) : "Type the pack's name", Tint(_body, (_packName.Length > 0) ? CText : CMuted));
		if (Btn(new Rect(r3.xMax + 10f * _s, r3.y, 200f * _s, 44f * _s), (_packBusy == -1) ? "Making…" : (flag ? "Rename" : "Make the pack"), primary: true) && _packBusy == 0)
		{
			FinishNaming();
		}
		if (Btn(new Rect(r3.xMax + 218f * _s, r3.y, 170f * _s, 44f * _s), "Cancel", primary: false))
		{
			_packNaming = false;
		}
		if (!flag)
		{
			int count = InstalledSiteMods().Count;
			Rect r4 = default(Rect);
			r4 = new Rect(r2.x + 16f * _s, r2.y + 68f * _s, r2.width - 32f * _s, 32f * _s);
			Lbl(r4, (_packFromInstalled ? "☑  " : "☐  ") + ((count > 0) ? $"Start with the {count} website mods I have installed" : "Start empty (you have no website mods installed yet)"), Tint(_body, r4.Contains(Event.current.mousePosition) ? CAccent : CText));
			if (Hit(r4) && count > 0)
			{
				_packFromInstalled = !_packFromInstalled;
			}
		}
		y += r2.height + 12f * _s;
	}

	private void PackCard(Rect r, SitePack p)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0229: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_027b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0285: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Unknown result type (might be due to invalid IL or missing references)
		bool flag = r.Contains(Event.current.mousePosition);
		Fill(r, flag ? Lighten(CCard, 0.03f) : CCard, 14f * _s);
		float num = r.height - 24f * _s;
		Rect r2 = default(Rect);
		r2 = new Rect(r.x + 12f * _s, r.y + 12f * _s, num, num);
		DrawPackCover(r2, p.Pictures);
		float num2 = r2.xMax + 16f * _s;
		float num3 = r.xMax - num2 - 14f * _s;
		Lbl(new Rect(num2, r.y + 10f * _s, num3, 28f * _s), p.Name, _bold);
		bool flag2 = IsMyPack(p.Id);
		Lbl(new Rect(num2, r.y + 38f * _s, num3, 22f * _s), string.Format("by {0}{1}  ·  {2} mods  ·  {3} subscribers", p.Author, flag2 ? " (you)" : "", p.Mods, Short(p.Subscribers)) + (p.Live ? "" : "  ·  hidden"), Tint(_small, p.Live ? CMuted : CWarn));
		Lbl(new Rect(num2, r.y + 62f * _s, num3, 40f * _s), Clip(p.Summary, 110), _wrapSmall);
		float num4 = r.yMax - 52f * _s;
		if (flag2)
		{
			if (Btn(new Rect(num2, num4, 120f * _s, 40f * _s), "Edit", primary: true))
			{
				OpenPack(p.Id, edit: true);
			}
		}
		else if (_packBusy == p.Id)
		{
			StatusText(new Rect(num2, num4, 170f * _s, 40f * _s), "…", CAccent);
		}
		else if (Btn(new Rect(num2, num4, 170f * _s, 40f * _s), p.Subscribed ? "Subscribed" : "Subscribe", !p.Subscribed))
		{
			SubscribePack(p);
		}
		if (Btn(new Rect(num2 + (float)(flag2 ? 128 : 178) * _s, num4, 108f * _s, 40f * _s), "Details", primary: false))
		{
			OpenPack(p.Id);
		}
		if (Hit(r))
		{
			OpenPack(p.Id);
		}
	}

	private void DrawPackCover(Rect r, List<string> pics)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		Fill(r, CRow, 10f * _s);
		int num = Mathf.Min(4, pics.Count);
		if (num == 0)
		{
			Lbl(r, "\ud83d\udce6", Center(Size(_h2, 40), CMuted));
			return;
		}
		float num2 = (r.width - 2f * _s) / 2f;
		Rect val = default(Rect);
		for (int i = 0; i < num; i++)
		{
			if (num == 1)
			{
				val = r;
			}
			else if (num == 2)
			{
				val = new Rect(r.x + (float)i * (num2 + 2f * _s), r.y, num2, r.height);
			}
			else if (num == 3 && i == 0)
			{
				val = new Rect(r.x, r.y, num2, r.height);
			}
			else
			{
				int num3 = ((num == 3) ? (i + 1) : i);
				val = new Rect(r.x + (float)(num3 % 2) * (num2 + 2f * _s), r.y + (float)(num3 / 2) * (num2 + 2f * _s), num2, num2);
			}
			Texture2D val2 = Nexus.Thumb((MonoBehaviour)(object)_host, pics[i]);
			if ((Object)(object)val2 != (Object)null)
			{
				GUI.DrawTexture(val, (Texture)(object)val2, (ScaleMode)1, true, 0f, Color.white, 0f, 8f * _s);
			}
		}
	}

	private void DrawPack(Rect r)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0288: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0337: Unknown result type (might be due to invalid IL or missing references)
		//IL_0341: Unknown result type (might be due to invalid IL or missing references)
		//IL_058a: Unknown result type (might be due to invalid IL or missing references)
		//IL_05df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0600: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_08bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_08bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_08c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0935: Unknown result type (might be due to invalid IL or missing references)
		//IL_0902: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_09bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a43: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c00: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c55: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c57: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cc3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b7b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d05: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cfe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d43: Unknown result type (might be due to invalid IL or missing references)
		//IL_0df8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e9c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0eac: Unknown result type (might be due to invalid IL or missing references)
		//IL_1025: Unknown result type (might be due to invalid IL or missing references)
		//IL_1035: Unknown result type (might be due to invalid IL or missing references)
		//IL_12da: Unknown result type (might be due to invalid IL or missing references)
		//IL_12ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f3f: Unknown result type (might be due to invalid IL or missing references)
		//IL_10b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_10c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_1367: Unknown result type (might be due to invalid IL or missing references)
		//IL_10d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_10cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_1132: Unknown result type (might be due to invalid IL or missing references)
		//IL_1191: Unknown result type (might be due to invalid IL or missing references)
		//IL_11ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_124c: Unknown result type (might be due to invalid IL or missing references)
		if (Btn(new Rect(r.x, r.y, 190f * _s, 40f * _s), "‹  Back to packs", primary: false))
		{
			ClosePack();
			return;
		}
		SitePack p = _pack;
		if (p == null)
		{
			Lbl(new Rect(r.x, r.y + 60f * _s, r.width, 40f * _s), "Loading the pack…", Tint(_body, CMuted));
			return;
		}
		bool flag = IsMyPack(p.Id);
		float num = r.y + 56f * _s;
		Rect r2 = default(Rect);
		r2 = new Rect(r.x, num, 170f * _s, 170f * _s);
		DrawPackCover(r2, (from u in p.ModList.Select((SiteMod siteMod) => (siteMod.Card.Length <= 0) ? siteMod.Thumb : siteMod.Card).Concat(p.Nexus.Select((PackNexus packNexus) => packNexus.Thumb))
			where u.Length > 0
			select u).Take(4).ToList());
		float num2 = r2.xMax + 22f * _s;
		float num3 = r.xMax - num2;
		Lbl(new Rect(num2, num - 4f * _s, num3, 36f * _s), p.Name, _h2);
		Lbl(new Rect(num2, num + 34f * _s, num3, 22f * _s), string.Format("Mod pack by {0}{1}  ·  {2} mods  ·  {3} subscribers", p.Author, flag ? " (you)" : "", p.ModList.Count + p.Nexus.Count, Short(p.Subscribers)), Tint(_small, CMuted));
		if (p.Summary.Length > 0)
		{
			Lbl(new Rect(num2, num + 60f * _s, num3, 44f * _s), p.Summary, _wrapSmall);
		}
		float bx = num2;
		float by = num + 118f * _s;
		if (_packBusy == p.Id)
		{
			StatusText(new Rect(bx, by, 220f * _s, 42f * _s), "…", CAccent);
			bx += 228f * _s;
		}
		else if (p.ModList.Count + p.Nexus.Count > 0 && B(p.Subscribed ? "Subscribed to the pack" : "Subscribe to the pack", !p.Subscribed, 250f))
		{
			SubscribePack(p);
		}
		if (flag)
		{
			if (B(_packEditing ? "Done editing" : "Edit", _packEditing, 150f))
			{
				_packEditing = !_packEditing;
				_packNaming = false;
			}
			if (_packEditing)
			{
				if (B("Rename", primary: false, 120f))
				{
					_packNaming = true;
					_packRenaming = p.Id;
					_packName = p.Name;
				}
				bool flag2 = Time.unscaledTime - _packDeleteArmed < 4f;
				if (B(flag2 ? "Press again to delete" : "Delete pack", primary: false, flag2 ? 230 : 150))
				{
					if (!flag2)
					{
						_packDeleteArmed = Time.unscaledTime;
					}
					else
					{
						_packDeleteArmed = 0f;
						int id = p.Id;
						string name = p.Name;
						((MonoBehaviour)_host).StartCoroutine(SitePacks.Delete(id, delegate(bool ok, string err)
						{
							if (!ok)
							{
								Toast(err, good: false);
							}
							else
							{
								_packs.RemoveAll((SitePack x) => x.Id == id);
								Toast("Deleted " + name + ". Its subscribers' mods are removed at their next sync, unless they have them some other way.", good: true);
								ClosePack();
							}
						}));
					}
				}
			}
		}
		if (B("On the website", primary: false, 180f))
		{
			OpenSiteSignedIn("/pack/" + p.Id);
		}
		float y = num + 186f * _s;
		if (_packNaming && _packRenaming == p.Id)
		{
			DrawPackNaming(new Rect(r.x, y, r.width, 0f), ref y);
		}
		string text = (p.Subscribed ? "Subscribed: every mod in this pack is installed and kept updated, and mods added to the pack later are installed too." : ((flag && _packEditing) ? "Changes reach subscribers at their next sync." : "Subscribe once and all of these install now, keep themselves updated, and come off again if you unsubscribe."));
		Lbl(new Rect(r.x, y, r.width, 24f * _s), text, Tint(_small, p.Subscribed ? CGood : CMuted));
		y += 32f * _s;
		List<SiteInstall> list = (_packEditing ? (from i in InstalledSiteMods()
			where p.ModList.All((SiteMod siteMod) => siteMod.Id != i.Id)
			select i).ToList() : new List<SiteInstall>());
		string text2 = p.Description.Trim();
		float num4 = ((text2.Length > 0 && !_packEditing) ? (Mathf.Min(CH(_wrapSmall, Lang.C(text2), r.width - 30f * _s), 400f * _s) + 20f * _s) : 0f);
		List<ModEntry> list2 = (_packEditing ? (from modEntry in _cat.Mods
			where modEntry.NexusId > 0 && modEntry.SiteId == 0 && !modEntry.IsSelf && !modEntry.IsLoader && modEntry.NexusId != 51 && p.Nexus.All((PackNexus packNexus) => packNexus.Id != modEntry.NexusId)
			group modEntry by modEntry.NexusId into g
			select g.First()).ToList() : new List<ModEntry>());
		float num5 = (_packEditing ? (110f * _s + (float)_packFound.Count * 74f * _s + ((_packNexusFound.Count > 0) ? (44f * _s + (float)_packNexusFound.Count * 74f * _s) : 0f) + ((list.Count > 0) ? (44f * _s + (float)list.Count * 74f * _s) : 0f) + ((list2.Count > 0) ? (44f * _s + (float)list2.Count * 74f * _s) : 0f)) : 0f);
		float num6 = ((p.Nexus.Count > 0) ? (50f * _s + (float)p.Nexus.Count * 74f * _s) : 0f);
		float contentH = num4 + 40f * _s + (float)Mathf.Max(1, p.ModList.Count) * 74f * _s + num6 + num5;
		Rect view = default(Rect);
		view = new Rect(r.x, y, r.width, r.yMax - y);
		Rect val = BeginScroll(view, contentH);
		float num7 = val.y;
		if (num4 > 0f)
		{
			Lbl(new Rect(0f, num7, val.width - 12f * _s, num4 - 20f * _s), text2, _wrapSmall);
			num7 += num4;
		}
		Lbl(new Rect(0f, num7, val.width, 30f * _s), $"Mods in this pack ({p.ModList.Count})", _bold);
		num7 += 40f * _s;
		if (p.ModList.Count == 0)
		{
			Lbl(new Rect(0f, num7, val.width, 30f * _s), flag ? "None yet. Add some below." : "No mods yet.", Tint(_body, CMuted));
			num7 += 74f * _s;
		}
		Rect row = default(Rect);
		foreach (SiteMod item in p.ModList.ToList())
		{
			row = new Rect(0f, num7, val.width, 66f * _s);
			if (row.yMax > -40f && row.y < view.height + 40f)
			{
				PackModRow(row, item, p, _packEditing ? "Remove" : null);
			}
			num7 += 74f * _s;
		}
		if (p.Nexus.Count > 0)
		{
			num7 += 10f * _s;
			Lbl(new Rect(0f, num7, val.width, 30f * _s), $"From Nexus Mods ({p.Nexus.Count})", _bold);
			num7 += 40f * _s;
			Rect row2 = default(Rect);
			foreach (PackNexus item2 in p.Nexus.ToList())
			{
				row2 = new Rect(0f, num7, val.width, 66f * _s);
				if (row2.yMax > -40f && row2.y < view.height + 40f)
				{
					PackNexusRow(row2, item2, p, (flag && _packEditing) ? "Remove" : null);
				}
				num7 += 74f * _s;
			}
		}
		if (_packEditing)
		{
			num7 += 10f * _s;
			Lbl(new Rect(0f, num7, val.width, 30f * _s), "Add mods", _bold);
			num7 += 38f * _s;
			Rect r3 = default(Rect);
			r3 = new Rect(0f, num7, val.width - 140f * _s, 42f * _s);
			Fill(r3, CField, 11f * _s);
			string text3 = ((Time.unscaledTime % 1f < 0.5f) ? "|" : " ");
			Lbl(new Rect(r3.x + 16f * _s, r3.y, r3.width - 30f * _s, r3.height), (_packSearch.Length > 0) ? (_packSearch + text3) : "Search the website and Nexus Mods — just start typing", Tint(_body, (_packSearch.Length > 0) ? CText : CMuted));
			if (Btn(new Rect(r3.xMax + 10f * _s, num7, 120f * _s, 42f * _s), _packSearching ? "…" : "Search", primary: true) || _packSearchEnter)
			{
				_packSearchEnter = false;
				RunPackSearch();
			}
			num7 += 54f * _s;
			Rect row3 = default(Rect);
			foreach (SiteMod m in _packFound)
			{
				row3 = new Rect(0f, num7, val.width, 66f * _s);
				if (row3.yMax > -40f && row3.y < view.height + 40f)
				{
					PackModRow(row3, m, p, p.ModList.Any((SiteMod x) => x.Id == m.Id) ? "" : "Add");
				}
				num7 += 74f * _s;
			}
			if (_packNexusFound.Count > 0)
			{
				Lbl(new Rect(0f, num7 + 6f * _s, val.width, 30f * _s), "From Nexus Mods", Tint(_smallBold, CMuted));
				num7 += 44f * _s;
				Rect row4 = default(Rect);
				foreach (NexusMod n in _packNexusFound)
				{
					row4 = new Rect(0f, num7, val.width, 66f * _s);
					if (row4.yMax > -40f && row4.y < view.height + 40f)
					{
						PackNexusRow(row4, new PackNexus
						{
							Id = n.Id,
							Name = n.Name,
							Author = n.Author,
							Thumb = n.Thumb
						}, p, p.Nexus.Any((PackNexus x) => x.Id == n.Id) ? "" : "Add");
					}
					num7 += 74f * _s;
				}
			}
			if (list.Count > 0)
			{
				Lbl(new Rect(0f, num7 + 6f * _s, val.width, 30f * _s), "Website mods you have installed", Tint(_smallBold, CMuted));
				num7 += 44f * _s;
				Rect r4 = default(Rect);
				foreach (SiteInstall item3 in list)
				{
					r4 = new Rect(0f, num7, val.width, 66f * _s);
					if (r4.yMax > -40f && r4.y < view.height + 40f)
					{
						Fill(r4, r4.Contains(Event.current.mousePosition) ? CCard : CRow, 12f * _s);
						Lbl(new Rect(r4.x + 18f * _s, r4.y + 8f * _s, r4.width - 200f * _s, 28f * _s), item3.Name, _bold);
						Lbl(new Rect(r4.x + 18f * _s, r4.y + 36f * _s, r4.width - 200f * _s, 22f * _s), ((item3.Author.Length > 0) ? ("by " + item3.Author + "  ·  ") : "") + "v" + item3.Version.TrimStart('v', 'V'), Tint(_small, CMuted));
						if (Btn(new Rect(r4.xMax - 140f * _s, r4.y + (r4.height - 40f * _s) / 2f, 126f * _s, 40f * _s), "Add", primary: true))
						{
							PackAdd(p, item3.Id, item3.Name);
						}
					}
					num7 += 74f * _s;
				}
			}
			if (list2.Count > 0)
			{
				Lbl(new Rect(0f, num7 + 6f * _s, val.width, 30f * _s), "Nexus Mods mods you have installed", Tint(_smallBold, CMuted));
				num7 += 44f * _s;
				Rect row5 = default(Rect);
				foreach (ModEntry item4 in list2)
				{
					row5 = new Rect(0f, num7, val.width, 66f * _s);
					if (row5.yMax > -40f && row5.y < view.height + 40f)
					{
						PackNexusRow(row5, new PackNexus
						{
							Id = item4.NexusId,
							Name = item4.Name,
							Author = item4.Author,
							Thumb = ""
						}, p, "Add");
					}
					num7 += 74f * _s;
				}
			}
		}
		EndScroll();
		bool B(string text4, bool primary, float bw)
		{
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			bool result = Btn(new Rect(bx, by, bw * _s, 42f * _s), text4, primary);
			bx += (bw + 8f) * _s;
			return result;
		}
	}

	private void PackNexusRow(Rect row, PackNexus n, SitePack p, string action)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a4: Unknown result type (might be due to invalid IL or missing references)
		Fill(row, row.Contains(Event.current.mousePosition) ? CCard : CRow, 12f * _s);
		Rect val = default(Rect);
		val = new Rect(row.x + 8f * _s, row.y + 6f * _s, row.height - 12f * _s, row.height - 12f * _s);
		Fill(val, CField, 8f * _s);
		Texture2D val2 = ((n.Thumb.Length > 0) ? Nexus.Thumb((MonoBehaviour)(object)_host, n.Thumb) : null);
		if ((Object)(object)val2 != (Object)null)
		{
			GUI.DrawTexture(val, (Texture)(object)val2, (ScaleMode)1, true, 0f, Color.white, 0f, 8f * _s);
		}
		float num = val.xMax + 14f * _s;
		float num2 = row.xMax - 12f * _s;
		float num3 = row.y + (row.height - 40f * _s) / 2f;
		switch (action)
		{
		case "Remove":
			num2 -= 120f * _s;
			if (Btn(new Rect(num2, num3, 120f * _s, 40f * _s), "Remove", primary: false))
			{
				PackRemoveNexus(p, n);
			}
			num2 -= 8f * _s;
			break;
		case "Add":
			num2 -= 120f * _s;
			if (Btn(new Rect(num2, num3, 120f * _s, 40f * _s), "Add", primary: true))
			{
				PackAddNexus(p, n.Id, n.Name);
			}
			num2 -= 8f * _s;
			break;
		case "":
			num2 -= 130f * _s;
			StatusText(new Rect(num2, num3, 130f * _s, 40f * _s), "In the pack", CGood);
			num2 -= 8f * _s;
			break;
		}
		Rect r = default(Rect);
		r = new Rect(num2 - 150f * _s, num3, 150f * _s, 40f * _s);
		if (_cat.IsInstalled(n.Id))
		{
			StatusText(r, "Installed", CGood);
		}
		else if (Btn(r, "Install", primary: true))
		{
			InstallFromNexus(n.Id);
		}
		Lbl(new Rect(num, row.y + 8f * _s, r.x - num - 10f * _s, 28f * _s), n.Name, _bold);
		Lbl(new Rect(num, row.y + 36f * _s, r.x - num - 10f * _s, 22f * _s), "Nexus Mods" + ((n.Author.Length > 0) ? ("  ·  by " + n.Author) : ""), Tint(_small, CMuted));
	}

	private void PackModRow(Rect row, SiteMod m, SitePack p, string action)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_037d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		Fill(row, row.Contains(Event.current.mousePosition) ? CCard : CRow, 12f * _s);
		Rect val = default(Rect);
		val = new Rect(row.x + 8f * _s, row.y + 6f * _s, row.height - 12f * _s, row.height - 12f * _s);
		Fill(val, CField, 8f * _s);
		Texture2D val2 = Nexus.Thumb((MonoBehaviour)(object)_host, (m.Card.Length > 0) ? m.Card : m.Thumb);
		if ((Object)(object)val2 != (Object)null)
		{
			GUI.DrawTexture(val, (Texture)(object)val2, (ScaleMode)1, true, 0f, Color.white, 0f, 8f * _s);
		}
		float num = val.xMax + 14f * _s;
		float num2 = row.xMax - 12f * _s;
		float num3 = row.y + (row.height - 40f * _s) / 2f;
		switch (action)
		{
		case "Remove":
			num2 -= 120f * _s;
			if (Btn(new Rect(num2, num3, 120f * _s, 40f * _s), "Remove", primary: false))
			{
				PackRemove(p, m);
			}
			num2 -= 8f * _s;
			break;
		case "Add":
			num2 -= 120f * _s;
			if (Btn(new Rect(num2, num3, 120f * _s, 40f * _s), "Add", primary: true))
			{
				PackAdd(p, m.Id, m.Name);
			}
			num2 -= 8f * _s;
			break;
		case "":
			num2 -= 130f * _s;
			StatusText(new Rect(num2, num3, 130f * _s, 40f * _s), "In the pack", CGood);
			num2 -= 8f * _s;
			break;
		}
		num2 -= 150f * _s;
		SiteStatus(new Rect(num2, num3, 150f * _s, 40f * _s), m);
		Lbl(new Rect(num, row.y + 8f * _s, num2 - num - 10f * _s, 28f * _s), m.Name, _bold);
		Lbl(new Rect(num, row.y + 36f * _s, num2 - num - 10f * _s, 22f * _s), m.Category + "  ·  by " + m.Author + "  ·  v" + m.Version.TrimStart('v', 'V'), Tint(_small, CMuted));
		if (Hit(new Rect(row.x, row.y, num2 - row.x, row.height)))
		{
			ShowTab(6);
			OpenSiteDetails(m);
		}
	}

	private void PerfStyles()
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Expected O, but got Unknown
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Expected O, but got Unknown
		if (_perfRight == null || !Mathf.Approximately(_perfStyleScale, _s))
		{
			_perfStyleScale = _s;
			_perfRight = new GUIStyle(Tint(_small, CText))
			{
				alignment = (TextAnchor)5
			};
			_perfRightBold = new GUIStyle(Tint(_smallBold, CMuted))
			{
				alignment = (TextAnchor)5
			};
		}
	}

	private static Color MsColor(double ms)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		if (!(ms < 0.3))
		{
			if (!(ms < 1.5))
			{
				return CBad;
			}
			return CWarn;
		}
		return CGood;
	}

	private void DrawPerformance(Rect r)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_031e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0412: Unknown result type (might be due to invalid IL or missing references)
		//IL_0416: Unknown result type (might be due to invalid IL or missing references)
		//IL_041b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0466: Unknown result type (might be due to invalid IL or missing references)
		//IL_0476: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_08cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_05be: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0607: Unknown result type (might be due to invalid IL or missing references)
		//IL_0619: Unknown result type (might be due to invalid IL or missing references)
		//IL_0661: Unknown result type (might be due to invalid IL or missing references)
		//IL_0663: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_06bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_090a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0718: Unknown result type (might be due to invalid IL or missing references)
		//IL_073a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0924: Unknown result type (might be due to invalid IL or missing references)
		//IL_0798: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0791: Unknown result type (might be due to invalid IL or missing references)
		//IL_078a: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0986: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_09da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a19: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a12: Unknown result type (might be due to invalid IL or missing references)
		//IL_0824: Unknown result type (might be due to invalid IL or missing references)
		//IL_0846: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b1a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b27: Unknown result type (might be due to invalid IL or missing references)
		PerfStyles();
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Performance", _h2);
		float num = r.xMax;
		bool running = PerfMonitor.Running;
		if (PerfMonitor.Buckets.Count > 0 && !PerfMonitor.Preparing)
		{
			num -= 190f * _s;
			if (Btn(new Rect(num, r.y, 190f * _s, 40f * _s), "Copy report", primary: false))
			{
				GUIUtility.systemCopyBuffer = PerfMonitor.Report();
				Toast("The performance report is copied. Paste it in a bug report or on Discord.", good: true);
			}
			if (running)
			{
				num -= 130f * _s;
				if (Btn(new Rect(num, r.y, 120f * _s, 40f * _s), "Reset", primary: false))
				{
					PerfMonitor.Reset();
				}
			}
			num -= 10f * _s;
		}
		string text = (PerfMonitor.Preparing ? "Cancel" : (PerfMonitor.Stopping ? "Stopping…" : (running ? "Stop" : "Start measuring")));
		float num2 = CS(_bold, Lang.C(text)).x + 44f * _s;
		if (Btn(new Rect(num - num2, r.y, num2, 40f * _s), text, !running && !PerfMonitor.Preparing) && !PerfMonitor.Stopping)
		{
			if (running || PerfMonitor.Preparing)
			{
				PerfMonitor.Stop((MonoBehaviour)(object)_host);
			}
			else
			{
				PerfMonitor.MaxMinutes = _host.PerfMaxMinutes?.Value ?? 15;
				PerfMonitor.Start((MonoBehaviour)(object)_host);
			}
		}
		float num3 = r.y + 50f * _s;
		Color c = CMuted;
		string text2;
		if (PerfMonitor.Preparing)
		{
			text2 = $"Getting ready: {PerfMonitor.Done} of {PerfMonitor.Total} pieces of mod code…";
		}
		else if (PerfMonitor.Stopping)
		{
			text2 = "Taking the timing off…";
		}
		else if (!running)
		{
			text2 = ((PerfMonitor.Buckets.Count <= 0) ? ((PerfMonitor.Note.Length > 0) ? PerfMonitor.Note : "See how long each mod takes every frame. Press Start measuring, close the menu and play or drive for a few minutes, then come back here. It's off until you start it, and stops by itself after a while.") : ("Stopped. These are the last results. " + PerfMonitor.Note));
		}
		else
		{
			text2 = $"Measuring for {PerfMonitor.Elapsed:m\\:ss}   ·   {PerfMonitor.Fps:0} fps ({PerfMonitor.FrameMs:0.0} ms a frame)   ·   mods {PerfMonitor.ModsMs:0.00} ms ({PerfMonitor.ModsShare:P0} of each frame)   ·   memory cleanups {PerfMonitor.CleanupsPerMin:0.#}/min";
			c = CText;
		}
		float num4 = CH(_wrapSmall, Lang.C(text2), r.width);
		Lbl(new Rect(r.x, num3, r.width, num4), text2, Tint(_wrapSmall, c));
		num3 += num4 + 14f * _s;
		if (PerfMonitor.Buckets.Count == 0 || PerfMonitor.Preparing)
		{
			return;
		}
		List<PerfMonitor.Bucket> list = (from b in PerfMonitor.Buckets
			orderby b.AvgMs descending, b.PeakMs descending
			select b).ToList();
		List<PerfMonitor.Stutter> stutters = PerfMonitor.Stutters;
		int num5 = ((stutters.Count == 0) ? 60 : (stutters.Count * 34 + 50));
		float contentH = (30f + (float)list.Count * 58f + 30f + (float)num5) * _s;
		Rect view = default(Rect);
		view = new Rect(r.x, num3, r.width, r.yMax - num3);
		Rect val = BeginScroll(view, contentH);
		float width = val.width;
		float num6 = width * 0.4f;
		float num7 = (width - num6) / 5f;
		float num8 = 18f * _s;
		float y = val.y;
		Lbl(new Rect(num8, y, num6, 30f * _s), "Mod", Tint(_smallBold, CMuted));
		string[] array = new string[5] { "Per frame", "Share", "Worst frame", "Calls a frame", "In stutters" };
		for (int num9 = 0; num9 < array.Length; num9++)
		{
			Lbl(new Rect(num6 + num7 * (float)num9, y, num7 - 14f * _s, 30f * _s), array[num9], _perfRightBold);
		}
		y += 30f * _s;
		double num10 = 0.05;
		foreach (PerfMonitor.Bucket item in list)
		{
			if (item.AvgMs > num10)
			{
				num10 = item.AvgMs;
			}
		}
		Rect r2 = default(Rect);
		Rect r3 = default(Rect);
		foreach (PerfMonitor.Bucket item2 in list)
		{
			r2 = new Rect(0f, y, width, 52f * _s);
			if (r2.yMax > -20f && r2.y < view.height + 20f)
			{
				Fill(r2, CRow, 12f * _s);
				Lbl(new Rect(num8, r2.y + 4f * _s, num6 - 30f * _s, 26f * _s), item2.Name, Tint(_bold, CText));
				r3 = new Rect(num8, r2.y + 34f * _s, num6 - 40f * _s, 6f * _s);
				Fill(r3, CField, 3f * _s);
				Fill(new Rect(r3.x, r3.y, Mathf.Max(3f * _s, r3.width * (float)(item2.AvgMs / num10)), r3.height), MsColor(item2.AvgMs), 3f * _s);
				(string, Color)[] array2 = new(string, Color)[5]
				{
					((item2.AvgMs < 0.005) ? "<0.01 ms" : (item2.AvgMs.ToString("0.00") + " ms"), MsColor(item2.AvgMs)),
					(item2.Share.ToString("P1"), CText),
					(item2.PeakMs.ToString("0.0") + " ms", (item2.PeakMs >= 50.0) ? CBad : ((item2.PeakMs >= 10.0) ? CWarn : CText)),
					(item2.CallsPerFrame.ToString("0.#"), CMuted),
					(item2.Stutters.ToString(), (item2.Stutters > 0) ? CWarn : CMuted)
				};
				for (int num11 = 0; num11 < array2.Length; num11++)
				{
					Lbl(new Rect(num6 + num7 * (float)num11, r2.y, num7 - 14f * _s, r2.height), array2[num11].Item1, Tint(_perfRight, array2[num11].Item2));
				}
			}
			y += 58f * _s;
		}
		y += 14f * _s;
		Lbl(new Rect(num8, y, width, 30f * _s), $"Stutters (frames over {50} ms), newest first", Tint(_bold, CText));
		y += 36f * _s;
		if (stutters.Count == 0)
		{
			Lbl(new Rect(num8, y, width, 24f * _s), running ? "None yet." : "None while it was measuring.", Tint(_small, CGood));
		}
		foreach (PerfMonitor.Stutter item3 in stutters)
		{
			if (y > -40f && y < view.height + 40f)
			{
				Lbl(new Rect(num8, y, 90f * _s, 30f * _s), item3.When.ToString("HH:mm:ss"), Tint(_small, CMuted));
				Lbl(new Rect(num8 + 90f * _s, y, 90f * _s, 30f * _s), item3.FrameMs.ToString("0") + " ms", Tint(_smallBold, (item3.FrameMs >= 150.0) ? CBad : CWarn));
				double num12 = 0.0;
				foreach (var mod in item3.Mods)
				{
					num12 += mod.Ms;
				}
				string text3 = ((item3.Mods.Count == 0) ? "No mod took over 1 ms: the game itself (loading, saving or memory cleanup)." : (string.Join("   ·   ", (from m in item3.Mods.Take(3)
					select $"{m.Name} {m.Ms:0.0} ms").ToArray()) + ((num12 < item3.FrameMs * 0.3) ? "   (most of it was the game itself)" : "")));
				Lbl(new Rect(num8 + 190f * _s, y, width - 210f * _s, 30f * _s), text3, Tint(_small, CText));
			}
			y += 34f * _s;
		}
		EndScroll();
	}

	private void RunSiteSearch(bool more)
	{
		if (_siteLoading)
		{
			return;
		}
		_siteLoading = true;
		_siteSearched = true;
		_siteError = null;
		if (!more)
		{
			_siteResults.Clear();
			_sitePage = 0;
			_scrollY = 0f;
			_siteHidden = 0;
		}
		int page = _sitePage + 1;
		((MonoBehaviour)_host).StartCoroutine(Community.Search(_siteSearch, _siteSort, _siteCategory, page, delegate(List<SiteMod> list, int total, Dictionary<string, int> counts, string err)
		{
			_siteLoading = false;
			if (err != null)
			{
				_siteError = err;
			}
			else
			{
				_sitePage = page;
				_siteHidden += list.RemoveAll((SiteMod m) => ModEntry.IsBepInExPackName(m.Name));
				_siteTotal = Math.Max(0, total - _siteHidden);
				if (counts != null)
				{
					_siteCounts = counts;
				}
				_siteResults.AddRange(list.Where((SiteMod m) => _siteResults.All((SiteMod r) => r.Id != m.Id)));
				foreach (SiteMod item in list)
				{
					_cat.SetSiteInfo(item);
				}
				_cat.RefreshNow();
			}
		}));
	}

	private void DrawSite(Rect r)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0381: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0408: Unknown result type (might be due to invalid IL or missing references)
		//IL_040a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0476: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_059f: Unknown result type (might be due to invalid IL or missing references)
		//IL_051f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0533: Unknown result type (might be due to invalid IL or missing references)
		//IL_0546: Unknown result type (might be due to invalid IL or missing references)
		//IL_053f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0556: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0702: Unknown result type (might be due to invalid IL or missing references)
		//IL_075c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0769: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ad6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b25: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b2a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b34: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b80: Unknown result type (might be due to invalid IL or missing references)
		//IL_0baf: Unknown result type (might be due to invalid IL or missing references)
		//IL_085d: Unknown result type (might be due to invalid IL or missing references)
		//IL_085f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0869: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0781: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c18: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c29: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c6c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0797: Unknown result type (might be due to invalid IL or missing references)
		//IL_077a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0773: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d13: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cc7: Unknown result type (might be due to invalid IL or missing references)
		//IL_08fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0952: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0de1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d5e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a18: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e0b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e10: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a79: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f10: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e85: Unknown result type (might be due to invalid IL or missing references)
		Lbl(new Rect(r.x, r.y, r.width, 36f * _s), "Browse mods", _h2);
		int num = _siteCounts.Values.Sum((int v) => v);
		string text = ((num > 0) ? (num + " mods") : "Mods") + " from " + Community.HostName + "  ·  virus-scanned  ·  install right here";
		if (SiteAccount.Has && !SiteAccount.Checked)
		{
			((MonoBehaviour)_host).StartCoroutine(SiteAccount.Refresh());
		}
		float xMax = r.xMax;
		xMax -= 170f * _s;
		if (Btn(new Rect(xMax, r.y + 4f * _s, 170f * _s, 40f * _s), "Upload a mod", primary: false))
		{
			OpenSiteSignedIn("/upload");
		}
		if (SiteAccount.Has)
		{
			xMax -= 218f * _s;
			if (Btn(new Rect(xMax, r.y + 4f * _s, 210f * _s, 40f * _s), Clip(SiteAccount.Name, 16) + "  ›", primary: false))
			{
				OpenSiteSignedIn("/account");
			}
			string text2 = ((SiteAccount.Notifications > 0) ? $"Alerts ({SiteAccount.Notifications})" : "Alerts");
			xMax -= 138f * _s;
			if (Btn(new Rect(xMax, r.y + 4f * _s, 130f * _s, 40f * _s), text2, SiteAccount.Notifications > 0))
			{
				OpenSiteSignedIn("/notifications");
			}
		}
		else
		{
			xMax -= 248f * _s;
			if (Btn(new Rect(xMax, r.y + 4f * _s, 240f * _s, 40f * _s), (SiteAccount.PairCode != null) ? "Cancel sign-in" : "Sign in to the website", primary: false))
			{
				if (SiteAccount.PairCode != null)
				{
					SiteAccount.CancelSignIn();
				}
				else if (!SiteAccount.Busy)
				{
					SignInSite();
				}
			}
		}
		xMax -= 138f * _s;
		if (Btn(new Rect(xMax, r.y + 4f * _s, 130f * _s, 40f * _s), _siteLoading ? "Refreshing…" : "Refresh", primary: false) && !_siteLoading)
		{
			Nexus.ClearThumbs((string u) => u.IndexOf(Community.HostName, StringComparison.OrdinalIgnoreCase) >= 0);
			RunSiteSearch(more: false);
			CheckUpdates();
			Toast("Refreshing " + Community.HostName + "…", good: true);
		}
		Lbl(new Rect(r.x, r.y + 34f * _s, xMax - r.x - 12f * _s, 22f * _s), text, Tint(_small, CMuted));
		float num2 = r.y + 70f * _s;
		float num3 = 118f * _s;
		Rect r2 = default(Rect);
		r2 = new Rect(r.x, num2, r.width - (float)Community.SortNames.Length * (num3 + 8f * _s) - 118f * _s, 42f * _s);
		Fill(r2, CField, 11f * _s);
		string text3 = ((Time.unscaledTime % 1f < 0.5f) ? "|" : " ");
		Lbl(new Rect(r2.x + 16f * _s, r2.y, r2.width - 56f * _s, r2.height), (_siteSearch.Length > 0) ? (_siteSearch + text3) : "Search mods — just start typing", Tint(_body, (_siteSearch.Length > 0) ? CText : CMuted));
		if (_siteSearch.Length > 0)
		{
			Rect r3 = default(Rect);
			r3 = new Rect(r2.xMax - 38f * _s, r2.y + 7f * _s, 28f * _s, 28f * _s);
			Lbl(r3, "×", Center(_bold, r3.Contains(Event.current.mousePosition) ? CAccent : CMuted));
			if (Hit(r3))
			{
				_siteSearch = "";
				RunSiteSearch(more: false);
			}
		}
		if (Btn(new Rect(r2.xMax + 8f * _s, num2, 102f * _s, 42f * _s), "Search", primary: true) || _siteEnter)
		{
			_siteEnter = false;
			RunSiteSearch(more: false);
		}
		float num4 = r2.xMax + 118f * _s;
		for (int num5 = 0; num5 < Community.SortNames.Length; num5++)
		{
			if (Btn(new Rect(num4, num2, num3, 42f * _s), Community.SortNames[num5], primary: false, _siteSort == num5) && _siteSort != num5)
			{
				_siteSort = num5;
				RunSiteSearch(more: false);
			}
			num4 += num3 + 8f * _s;
		}
		num2 += 54f * _s;
		List<string> list = new List<string>();
		list.Add(null);
		list.AddRange(Categories.Order.Where((string c) => (_siteCounts.TryGetValue(c, out var value2) && value2 > 0) || c == _siteCategory));
		float num6 = r.x;
		Rect r4 = default(Rect);
		foreach (string item in list)
		{
			int value;
			string text4 = ((item == null) ? ("All (" + num + ")") : (item + " (" + (_siteCounts.TryGetValue(item, out value) ? value : 0) + ")"));
			float num7 = CS(_smallBold, Lang.C(text4)).x + 30f * _s;
			if (num6 + num7 > r.xMax)
			{
				break;
			}
			r4 = new Rect(num6, num2, num7, 32f * _s);
			bool flag = _siteCategory == item;
			bool flag2 = r4.Contains(Event.current.mousePosition);
			Fill(r4, flag ? CAccent : (flag2 ? CEdge : CLine), 16f * _s);
			Lbl(r4, text4, Center(_smallBold, flag ? CInk : CText));
			if (Hit(r4) && !flag)
			{
				_siteCategory = item;
				RunSiteSearch(more: false);
			}
			num6 += num7 + 8f * _s;
		}
		num2 += 46f * _s;
		if (!SiteAccount.Has && (!SiteAccount.Declined || _siteAskAccount || SiteAccount.PairCode != null))
		{
			Rect r5 = default(Rect);
			r5 = new Rect(r.x, num2, r.width, 92f * _s);
			Fill(r5, Alpha(CAccent, 0.12f), 12f * _s);
			bool flag3 = SiteAccount.PairCode != null;
			Lbl(new Rect(r5.x + 18f * _s, r5.y + 10f * _s, r5.width - 420f * _s, 28f * _s), flag3 ? "Finish signing in in your browser" : ("Sign in to your " + Community.HostName + " account?"), Tint(_bold, CAccent));
			Lbl(new Rect(r5.x + 18f * _s, r5.y + 38f * _s, r5.width - 420f * _s, 48f * _s), flag3 ? "Log in, or make a free account, then press Connect on the page. The menu picks it up by itself." : "The website opens in your browser: log in, or make a free account there. Then mods you install here count as yours, the site tells you when they update, and you can endorse mods from the game.", _wrapSmall);
			if (flag3)
			{
				if (Btn(new Rect(r5.xMax - 392f * _s, r5.y + 24f * _s, 236f * _s, 44f * _s), "Cancel", primary: false))
				{
					SiteAccount.CancelSignIn();
				}
			}
			else
			{
				if (Btn(new Rect(r5.xMax - 392f * _s, r5.y + 24f * _s, 236f * _s, 44f * _s), "Sign in", primary: true) && !SiteAccount.Busy)
				{
					SignInSite();
				}
				if (Btn(new Rect(r5.xMax - 146f * _s, r5.y + 24f * _s, 128f * _s, 44f * _s), "Not now", primary: false))
				{
					SiteAccount.Decline();
					_siteAskAccount = false;
				}
			}
			num2 += 104f * _s;
		}
		if (Community.Busy != 0)
		{
			Rect r6 = default(Rect);
			r6 = new Rect(r.x, num2, r.width, 44f * _s);
			Fill(r6, CField, 11f * _s);
			Fill(new Rect(r6.x, r6.y, Mathf.Max(22f * _s, r6.width * Mathf.Clamp01(Community.Progress)), r6.height), Alpha(CAccent, 0.35f), 11f * _s);
			Lbl(new Rect(r6.x + 16f * _s, r6.y, r6.width - 32f * _s, r6.height), Community.Status + $"  {Community.Progress * 100f:0}%", Tint(_smallBold, CText));
			num2 += 56f * _s;
		}
		Rect view = default(Rect);
		view = new Rect(r.x, num2, r.width, r.yMax - num2);
		if (_siteError != null)
		{
			Lbl(new Rect(view.x, view.y, view.width, 60f * _s), _siteError, Tint(_wrap, CBad));
			if (Btn(new Rect(view.x, view.y + 64f * _s, 140f * _s, 40f * _s), "Try again", primary: true))
			{
				RunSiteSearch(more: false);
			}
			if (Btn(new Rect(view.x + 150f * _s, view.y + 64f * _s, 220f * _s, 40f * _s), "Open the website", primary: false))
			{
				Application.OpenURL(Community.Site);
			}
			return;
		}
		if (_siteResults.Count == 0)
		{
			Lbl(new Rect(view.x, view.y, view.width, 40f * _s), _siteLoading ? "Loading mods…" : ((_siteSearch.Length > 0 || _siteCategory != null) ? "No mods found." : ("No mods on " + Community.HostName + " yet. Be the first to upload one!")), Tint(_body, CMuted));
			return;
		}
		int num8 = ((view.width > 1300f * _s) ? 3 : 2);
		float num9 = (view.width - 18f * _s - (float)(num8 - 1) * 14f * _s) / (float)num8;
		int num10 = (_siteResults.Count + num8 - 1) / num8;
		bool flag4 = _siteResults.Count < _siteTotal;
		Rect val = BeginScroll(view, (float)num10 * 192f * _s + (flag4 ? (64f * _s) : 0f));
		Rect r7 = default(Rect);
		for (int num11 = 0; num11 < _siteResults.Count; num11++)
		{
			r7 = new Rect((float)(num11 % num8) * (num9 + 14f * _s), val.y + (float)(num11 / num8) * 192f * _s, num9, 178f * _s);
			if (!(r7.yMax < -50f) && !(r7.y > view.height + 50f))
			{
				SiteCard(r7, _siteResults[num11]);
			}
		}
		if (flag4 && Btn(new Rect((val.width - 220f * _s) / 2f, val.y + (float)num10 * 192f * _s + 10f * _s, 220f * _s, 42f * _s), _siteLoading ? "Loading…" : "Load more", primary: false))
		{
			RunSiteSearch(more: true);
		}
		EndScroll();
	}

	private static string InstallLabel(SiteMod m)
	{
		if (!ModEntry.IsLoaderName(m.Name))
		{
			return "Install";
		}
		return "Check BepInEx";
	}

	private void SiteStatus(Rect r, SiteMod m, string loaderLabel = null)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		ModEntry modEntry = SiteInstalledEntry(m);
		if (ModEntry.IsLoaderName(m.Name))
		{
			if (Btn(r, loaderLabel ?? ((CS(_bold, Lang.C(InstallLabel(m))).x + 24f * _s <= r.width) ? InstallLabel(m) : "Check"), primary: false) && !Downloader.ShowCheck())
			{
				Toast("Install or repair BepInEx with Check BepInEx (get it on nomaddrivemods.online), with the game closed.", good: true);
			}
		}
		else if (Community.Busy == m.Id)
		{
			StatusText(r, $"Installing… {Community.Progress * 100f:0}%", CAccent);
		}
		else if (modEntry != null && modEntry.UpdateStaged)
		{
			StatusText(r, modEntry.LiveLater ? "Press Reload to finish" : "Restart to finish", CWarn);
		}
		else if (modEntry != null && modEntry.UpdateAvailable)
		{
			StatusText(r, "Update ready", CWarn);
		}
		else if (modEntry != null)
		{
			StatusText(r, "Installed", CGood);
		}
	}

	private void SiteCard(Rect r, SiteMod m)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Unknown result type (might be due to invalid IL or missing references)
		//IL_050a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0460: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		bool flag = r.Contains(Event.current.mousePosition);
		Fill(r, flag ? Lighten(CCard, 0.03f) : CCard, 14f * _s);
		float num = r.height - 24f * _s;
		bool flag2 = m.Card.Length > 0;
		Rect val = default(Rect);
		val = new Rect(r.x + 12f * _s, r.y + 12f * _s, flag2 ? num : Mathf.Min(num * 16f / 9f, r.width * 0.42f), num);
		Fill(val, CRow, 10f * _s);
		string text = (flag2 ? m.Card : m.Thumb);
		Texture2D val2 = Nexus.Thumb((MonoBehaviour)(object)_host, text);
		if ((Object)(object)val2 != (Object)null)
		{
			GUI.DrawTexture(val, (Texture)(object)val2, (ScaleMode)1, true, 0f, Color.white, 0f, 10f * _s);
		}
		else
		{
			Lbl(val, string.IsNullOrEmpty(text) ? "No picture" : "…", Center(_small, CMuted));
		}
		float num2 = val.xMax + 16f * _s;
		float num3 = r.xMax - num2 - 14f * _s;
		Lbl(new Rect(num2, r.y + 10f * _s, num3, 28f * _s), m.Name, _bold);
		Lbl(new Rect(num2, r.y + 38f * _s, num3, 22f * _s), m.Category + "  ·  by " + m.Author + "  ·  v" + m.Version.TrimStart('v', 'V') + "  ·  " + Short(m.Downloads) + " downloads", Tint(_small, CMuted));
		Lbl(new Rect(num2, r.y + 64f * _s, num3, 54f * _s), Clip(m.Summary, 140), _wrapSmall);
		float num4 = r.yMax - 52f * _s;
		if (ModEntry.IsLoaderName(m.Name))
		{
			string text2 = InstallLabel(m);
			if (Need(text2) > num3)
			{
				text2 = "Check";
			}
			SiteStatus(new Rect(num2, num4, Mathf.Min(Need(text2), num3), 40f * _s), m, text2);
		}
		else
		{
			ModEntry modEntry = SiteInstalledEntry(m);
			float num5 = num2;
			if (modEntry == null || (modEntry.UpdateAvailable && !modEntry.UpdateStaged))
			{
				bool flag3 = Community.Busy == m.Id || _siteInstalling == m.Id;
				string text3 = ((modEntry == null) ? "Install" : "Update");
				float num6 = Mathf.Min(Need(flag3 ? "Installing…" : text3), num3);
				if (flag3)
				{
					StatusText(new Rect(num5, num4, num6, 40f * _s), (Community.Busy == m.Id) ? $"Installing… {Community.Progress * 100f:0}%" : "Installing…", CAccent);
				}
				else if (Btn(new Rect(num5, num4, num6, 40f * _s), text3, primary: true))
				{
					if (modEntry == null)
					{
						InstallSiteMod(m);
					}
					else
					{
						UpdateMod(modEntry);
					}
				}
				num5 += num6 + 8f * _s;
				if (Need("Details") <= num2 + num3 - num5 && Btn(new Rect(num5, num4, Need("Details"), 40f * _s), "Details", primary: false))
				{
					OpenSiteDetails(m);
				}
			}
			else
			{
				float num7 = Mathf.Min(Need("Details"), num3);
				if (Btn(new Rect(num5, num4, num7, 40f * _s), "Details", primary: false))
				{
					OpenSiteDetails(m);
				}
				float num8 = num3 - num7 - 8f * _s;
				if (num8 > 90f * _s)
				{
					SiteStatus(new Rect(num5 + num7 + 8f * _s, num4, num8, 40f * _s), m);
				}
			}
		}
		if (Hit(r))
		{
			OpenSiteDetails(m);
		}
		float Need(string t)
		{
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			return Mathf.Max(120f * _s, CS(_bold, Lang.C(t)).x + 36f * _s);
		}
	}

	private static int NexusIdOf(string url)
	{
		string text = (url ?? "").ToLowerInvariant();
		string text2 = "nexusmods.com/nomaddrive/mods/";
		int num = text.IndexOf(text2, StringComparison.Ordinal);
		if (num < 0)
		{
			return 0;
		}
		num += text2.Length;
		int num2 = 0;
		while (num < text.Length && text[num] >= '0' && text[num] <= '9' && num2 < 100000000)
		{
			num2 = num2 * 10 + (text[num++] - 48);
		}
		return num2;
	}

	private static bool IsLoaderReq(string name, int nexusId)
	{
		if (nexusId != 7)
		{
			return ModEntry.IsLoaderName(name);
		}
		return true;
	}

	private void InstallNexusRequirements(List<int> ids, string forName)
	{
		ids = ids.Distinct().ToList();
		if (ids.Count != 0)
		{
			InstallMany(ids, "the Nexus mods " + forName + " needs");
			Toast($"{forName} needs {ids.Count} mod(s) from Nexus: they open here one after another. Press the download button for each.", good: true);
		}
	}

	private void OpenSiteDetails(SiteMod m)
	{
		_siteDetailTab = 0;
		_siteViewer = -1;
		_siteScroll = _scrollY;
		_scrollY = 0f;
		_siteDetails = null;
		_siteDetailsLoading = m.Id;
		_hasFocus = false;
		int id = m.Id;
		((MonoBehaviour)_host).StartCoroutine(Community.Details(id, delegate(SiteDetails d, string err)
		{
			if (_siteDetailsLoading == id)
			{
				_siteDetailsLoading = 0;
				_siteDetails = d;
				if (d == null)
				{
					Toast(err ?? "Couldn't load the mod's page.", good: false);
					CloseSiteDetails();
				}
				else
				{
					_cat.SetSiteInfo(d.Mod);
					_cat.RefreshNow();
				}
			}
		}));
	}

	private void CloseSiteDetails()
	{
		_siteDetails = null;
		_siteDetailsLoading = 0;
		_scrollY = _siteScroll;
		_hasFocus = false;
	}

	private static string PlainText(string s)
	{
		IEnumerable<string> source = (s ?? "").Replace("\r\n", "\n").Split(new char[1] { '\n' }).Select(delegate(string l)
		{
			string text = l.TrimStart(Array.Empty<char>());
			if (text.StartsWith("#"))
			{
				text = text.TrimStart(new char[1] { '#' }).Trim().ToUpperInvariant();
			}
			else if (text.StartsWith("- ") || text.StartsWith("* "))
			{
				text = "•  " + text.Substring(2);
			}
			return text.Replace("**", "").Replace("`", "");
		});
		return string.Join("\n", source.ToArray()).Trim();
	}

	private void DrawSiteDetails(Rect r)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_030d: Unknown result type (might be due to invalid IL or missing references)
		//IL_034e: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0422: Unknown result type (might be due to invalid IL or missing references)
		//IL_0424: Unknown result type (might be due to invalid IL or missing references)
		//IL_082f: Unknown result type (might be due to invalid IL or missing references)
		//IL_084e: Unknown result type (might be due to invalid IL or missing references)
		//IL_089d: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_097d: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5d: Unknown result type (might be due to invalid IL or missing references)
		//IL_051f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ae0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a34: Unknown result type (might be due to invalid IL or missing references)
		//IL_0518: Unknown result type (might be due to invalid IL or missing references)
		//IL_0511: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a8d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ba0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0619: Unknown result type (might be due to invalid IL or missing references)
		//IL_0626: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c47: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c30: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c37: Unknown result type (might be due to invalid IL or missing references)
		//IL_066a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0653: Unknown result type (might be due to invalid IL or missing references)
		//IL_065a: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d4d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d36: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d3d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e61: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e8d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f17: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fc0: Unknown result type (might be due to invalid IL or missing references)
		//IL_10b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_10ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_10ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_1109: Unknown result type (might be due to invalid IL or missing references)
		//IL_1148: Unknown result type (might be due to invalid IL or missing references)
		//IL_1158: Unknown result type (might be due to invalid IL or missing references)
		//IL_11eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_11ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_1264: Unknown result type (might be due to invalid IL or missing references)
		//IL_12c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_12b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_1343: Unknown result type (might be due to invalid IL or missing references)
		//IL_1379: Unknown result type (might be due to invalid IL or missing references)
		//IL_13e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_145d: Unknown result type (might be due to invalid IL or missing references)
		//IL_1464: Unknown result type (might be due to invalid IL or missing references)
		if (Btn(new Rect(r.x, r.y, 190f * _s, 40f * _s), "‹  Back to mods", primary: false))
		{
			CloseSiteDetails();
			return;
		}
		if (_siteDetails == null)
		{
			Lbl(new Rect(r.x, r.y + 60f * _s, r.width, 40f * _s), "Loading the mod's page…", Tint(_body, CMuted));
			return;
		}
		SiteDetails d = _siteDetails;
		SiteMod m = d.Mod;
		float num = r.y + 56f * _s;
		float num2 = Mathf.Min(r.width * 0.4f, 640f * _s);
		Rect val = default(Rect);
		val = new Rect(r.x, num, num2, num2 * 9f / 16f);
		Fill(val, CRow, 12f * _s);
		if (m.Header.Length > 0 && !d.Images.Any((KeyValuePair<string, string> x) => x.Key == m.Header))
		{
			d.Images.Insert(0, new KeyValuePair<string, string>(m.Header, "Header"));
		}
		string text = ((d.Images.Count > 0 && d.Images[0].Key != m.Header) ? d.Images[0].Key : ((d.Images.Count > 1) ? d.Images[1].Key : m.Thumb));
		Texture2D val2 = Nexus.Thumb((MonoBehaviour)(object)_host, text);
		if ((Object)(object)val2 != (Object)null)
		{
			GUI.DrawTexture(val, (Texture)(object)val2, (ScaleMode)1, true, 0f, Color.white, 0f, 12f * _s);
		}
		else
		{
			Lbl(val, string.IsNullOrEmpty(text) ? "No picture" : "Loading picture…", Center(_small, CMuted));
		}
		if (d.Images.Count > 0)
		{
			Rect r2 = default(Rect);
			r2 = new Rect(val.xMax - 150f * _s, val.yMax - 40f * _s, 140f * _s, 30f * _s);
			Fill(r2, new Color(0f, 0f, 0f, 0.55f), 8f * _s);
			Lbl(r2, (d.Images.Count == 1) ? "View picture" : $"All {d.Images.Count} pictures", Center(_smallBold, CText));
			if (Hit(val))
			{
				_siteDetailTab = 1;
				_siteViewer = 0;
			}
		}
		float num3 = val.yMax + 20f * _s;
		Lbl(new Rect(r.x, num3, num2, 28f * _s), "Requirements", Tint(_bold, CAccent));
		num3 += 34f * _s;
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		Rect r3 = default(Rect);
		Rect r4 = default(Rect);
		foreach (SiteRequirement item in d.Requires.Take(8))
		{
			r3 = new Rect(r.x, num3, num2, 44f * _s);
			Fill(r3, CRow, 10f * _s);
			int num4 = ((item.Id == 0) ? NexusIdOf(item.Url) : 0);
			bool flag = IsLoaderReq(item.Name, num4) || ((item.Id > 0) ? _cat.IsSiteInstalled(item.Id) : (num4 > 0 && _cat.IsInstalled(num4)));
			if (item.Id > 0 && !flag)
			{
				list.Add(item.Id);
			}
			if (num4 > 0 && !flag)
			{
				list2.Add(num4);
			}
			StatusText(new Rect(r3.x + 14f * _s, r3.y, 30f * _s, r3.height), "", flag ? CGood : ((item.Id > 0) ? CWarn : CMuted));
			string s = item.Name + ((num4 > 0) ? "  (Nexus Mods)" : ((item.Id == 0) ? "  (outside the site)" : "")) + ((item.Note.Length > 0) ? ("  —  " + item.Note) : "");
			Lbl(new Rect(r3.x + 34f * _s, r3.y, r3.width - 170f * _s, r3.height), Clip(s, 70), _body);
			r4 = new Rect(r3.xMax - 128f * _s, r3.y + 4f * _s, 120f * _s, 36f * _s);
			if (flag)
			{
				Lbl(r4, "Installed", Center(_smallBold, CGood));
			}
			else if (item.Id > 0)
			{
				if (Community.Busy == item.Id)
				{
					StatusText(r4, "Installing…", CAccent);
				}
				else if (Btn(r4, "View", primary: false))
				{
					OpenSiteDetails(new SiteMod
					{
						Id = item.Id,
						Name = item.Name
					});
				}
			}
			else if (num4 > 0 && !IsLoaderReq(item.Name, num4))
			{
				if (Btn(r4, "Install", primary: true))
				{
					InstallFromNexus(num4);
				}
			}
			else if (item.Url.Length > 0 && Btn(r4, "Open", primary: false))
			{
				Application.OpenURL(item.Url);
			}
			num3 += 50f * _s;
		}
		_siteMissing = list;
		_siteMissingNexus = list2;
		string text2 = PlainText(d.Requirements);
		string text3 = ((text2.Length > 0) ? text2 : ((d.Requires.Count > 0) ? "" : "Just BepInEx (Check BepInEx sets it up)."));
		if (text3.Length > 0)
		{
			float num5 = Mathf.Max(24f * _s, Mathf.Min(CH(_wrapSmall, Lang.C(text3), num2), r.yMax - num3 - 70f * _s));
			Lbl(new Rect(r.x, num3, num2, num5), text3, (text2.Length > 0) ? _wrapSmall : Tint(_small, CMuted));
			num3 += num5 + 16f * _s;
		}
		Lbl(new Rect(r.x, num3, num2, 44f * _s), "Every file on " + Community.HostName + " passed a VirusTotal virus scan before it was listed.", Tint(_wrapSmall, CMuted));
		float num6 = val.xMax + 28f * _s;
		float num7 = r.xMax - num6;
		Lbl(new Rect(num6, num - 4f * _s, num7, 36f * _s), m.Name, _h2);
		Lbl(new Rect(num6, num + 34f * _s, num7, 22f * _s), m.Category + "  ·  by " + m.Author + "  ·  v" + m.Version.TrimStart('v', 'V') + "  ·  " + Short(m.Downloads) + " downloads  ·  " + Short(m.Endorsements) + " endorsements", Tint(_small, CMuted));
		float num8 = num + 70f * _s;
		float num9 = num6;
		if (ModEntry.IsLoaderName(m.Name) || SiteInstalledEntry(m) != null || Community.Busy == m.Id || _siteInstalling == m.Id)
		{
			if (_siteInstalling == m.Id && Community.Busy != m.Id)
			{
				StatusText(new Rect(num9, num8, 160f * _s, 42f * _s), "Installing…", CAccent);
			}
			else
			{
				SiteStatus(new Rect(num9, num8, 160f * _s, 42f * _s), m);
			}
		}
		else if (Btn(new Rect(num9, num8, 160f * _s, 42f * _s), "Install", primary: true))
		{
			InstallSiteMod(m, d);
		}
		num9 += 168f * _s;
		if (Btn(new Rect(num9, num8, 92f * _s, 42f * _s), "Page", primary: false))
		{
			Application.OpenURL(m.Page);
		}
		Rect r5 = default(Rect);
		r5 = new Rect(num9 + 100f * _s + (d.Mine ? 0f : (148f * _s)), num8, 170f * _s, 42f * _s);
		if ((d.BugReports || d.Mine) && Btn(new Rect(r5.xMax + 8f * _s, num8, 160f * _s, 42f * _s), "Report a bug", primary: false))
		{
			OpenSiteSignedIn("/mod/" + m.Id + "?tab=bugs");
			Toast(SiteAccount.Has ? ("Opening " + m.Name + "'s Bugs page: press Report a bug there.") : ("Opening " + m.Name + "'s Bugs page. Log in on the website to report a bug."), good: true);
		}
		if (_siteSubscribing == m.Id)
		{
			StatusText(r5, "…", CAccent);
		}
		else if (Btn(r5, d.Subscribed ? "Subscribed" : "Subscribe", d.Subscribed))
		{
			if (!SiteAccount.Has)
			{
				_siteAskAccount = true;
				CloseSiteDetails();
				Toast("Sign in to your website account first (top of Browse mods), then you can subscribe from here.", good: true);
			}
			else
			{
				_siteSubscribing = m.Id;
				bool flag2 = !d.Subscribed;
				((MonoBehaviour)_host).StartCoroutine(SiteAccount.Subscribe(m.Id, flag2, delegate(bool ok, bool on, string err)
				{
					_siteSubscribing = 0;
					if (!ok)
					{
						Toast(err, good: false);
					}
					else
					{
						d.Subscribed = on;
						Toast(on ? ("Subscribed to " + m.Name + ": it installs now and keeps itself up to date.") : ("Unsubscribed from " + m.Name + ". It's removed if it was installed for the subscription."), good: true);
						if (on && _siteMissingNexus.Count > 0)
						{
							InstallNexusRequirements(_siteMissingNexus, m.Name);
						}
						((MonoBehaviour)_host).StartCoroutine(Community.SyncSubscriptions(delegate(string msg, bool good)
						{
							Toast(msg, good);
						}, delegate
						{
							_cat.RefreshNow();
						}, force: true));
					}
				}));
			}
		}
		if (!d.Mine)
		{
			Rect r6 = default(Rect);
			r6 = new Rect(num9 + 100f * _s, num8, 140f * _s, 42f * _s);
			if (_siteEndorsing == m.Id)
			{
				StatusText(r6, "…", CAccent);
			}
			else if (Btn(r6, d.Endorsed ? "Endorsed" : "Endorse", d.Endorsed))
			{
				if (!SiteAccount.Has)
				{
					_siteAskAccount = true;
					CloseSiteDetails();
					Toast("Sign in to your website account first (top of Browse mods), then you can endorse from here.", good: true);
				}
				else
				{
					_siteEndorsing = m.Id;
					bool flag3 = !d.Endorsed;
					((MonoBehaviour)_host).StartCoroutine(SiteAccount.Endorse(m.Id, flag3, delegate(bool ok, bool on, int count, string err)
					{
						_siteEndorsing = 0;
						if (!ok)
						{
							Toast(err, good: false);
						}
						else
						{
							d.Endorsed = on;
							m.Endorsements = count;
							Toast(on ? ("Endorsed " + m.Name + ". Thanks — it helps the author!") : ("Took back your endorsement of " + m.Name + "."), good: true);
						}
					}));
				}
			}
		}
		float num10 = num8 + 56f * _s;
		string[] array = new string[2]
		{
			"Description & files",
			(d.Images.Count > 0) ? $"Images ({d.Images.Count})" : "Images"
		};
		float num11 = num6;
		for (int num12 = 0; num12 < array.Length; num12++)
		{
			float num13 = CS(_bold, Lang.C(array[num12])).x + 30f * _s;
			if (Btn(new Rect(num11, num10, num13, 36f * _s), array[num12], primary: false, _siteDetailTab == num12))
			{
				_siteDetailTab = num12;
				_siteViewer = -1;
				_scrollY = 0f;
			}
			num11 += num13 + 8f * _s;
		}
		if (Btn(new Rect(r.xMax - 130f * _s, num10, 130f * _s, 36f * _s), "Refresh", primary: false))
		{
			Nexus.ClearThumbs((string u) => u.IndexOf(Community.HostName, StringComparison.OrdinalIgnoreCase) >= 0);
			int siteDetailTab = _siteDetailTab;
			OpenSiteDetails(m);
			_siteDetailTab = siteDetailTab;
			Toast("Refreshing " + m.Name + "…", good: true);
			return;
		}
		if (_siteDetailTab == 1)
		{
			DrawImages(new Rect(num6, num10 + 48f * _s, num7, r.yMax - num10 - 48f * _s), d.Images, ref _siteViewer);
			return;
		}
		Rect view = default(Rect);
		view = new Rect(num6, num10 + 48f * _s, num7, r.yMax - num10 - 48f * _s);
		float wrapW = num7 - 30f * _s;
		string text4 = PlainText(d.Description);
		if (text4.Length == 0)
		{
			text4 = ((m.Summary.Length > 0) ? m.Summary : "No description.");
		}
		float num14 = CH(_wrap, Lang.C(text4), wrapW);
		List<SiteVersion> list3 = d.Versions.Take(8).ToList();
		List<float> list4 = list3.Select((SiteVersion v) => 64f * _s + ((v.Changelog.Length > 0) ? (CH(_wrapSmall, Lang.C(PlainText(v.Changelog)), wrapW - 220f * _s) + 8f * _s) : 0f)).ToList();
		Rect val3 = BeginScroll(view, num14 + 60f * _s + list4.Sum() + (float)(list3.Count * 10) * _s + 20f * _s);
		float y = val3.y;
		Lbl(new Rect(0f, y, wrapW, num14), text4, _wrap);
		y += num14 + 20f * _s;
		Lbl(new Rect(0f, y, wrapW, 28f * _s), "Files", Tint(_bold, CAccent));
		y += 40f * _s;
		ModEntry modEntry = _cat.SiteEntry(m.Id);
		Rect r7 = default(Rect);
		Rect r8 = default(Rect);
		for (int num15 = 0; num15 < list3.Count; num15++)
		{
			SiteVersion siteVersion = list3[num15];
			r7 = new Rect(0f, y, wrapW, list4[num15]);
			if (r7.yMax > -20f && r7.y < view.height + 20f)
			{
				Fill(r7, CRow, 12f * _s);
				bool flag4 = modEntry != null && modEntry.SiteVersionId == siteVersion.Id;
				Lbl(new Rect(r7.x + 16f * _s, r7.y + 8f * _s, r7.width - 220f * _s, 26f * _s), "v" + siteVersion.Version.TrimStart('v', 'V') + ((num15 == 0) ? "   (latest)" : "") + (flag4 ? "   · installed" : ""), Tint(_bold, flag4 ? CGood : CText));
				DateTime dateTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(siteVersion.Created).ToLocalTime();
				Lbl(new Rect(r7.x + 16f * _s, r7.y + 34f * _s, r7.width - 220f * _s, 22f * _s), $"{siteVersion.File}  ·  {dateTime:d MMM yyyy}  ·  {(float)siteVersion.Size / 1048576f:0.##} MB", Tint(_small, CMuted));
				if (siteVersion.Changelog.Length > 0)
				{
					Lbl(new Rect(r7.x + 16f * _s, r7.y + 60f * _s, r7.width - 220f * _s, r7.height - 64f * _s), PlainText(siteVersion.Changelog), _wrapSmall);
				}
				r8 = new Rect(r7.xMax - 196f * _s, r7.y + 12f * _s, 182f * _s, 40f * _s);
				if (Community.Busy == m.Id)
				{
					StatusText(r8, "Installing…", CAccent);
				}
			}
			y += list4[num15] + 10f * _s;
		}
		EndScroll();
	}

	private void DrawImages(Rect r, List<KeyValuePair<string, string>> images, ref int viewer)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03de: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_045e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0460: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_049e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_050a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0288: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_055f: Unknown result type (might be due to invalid IL or missing references)
		//IL_056f: Unknown result type (might be due to invalid IL or missing references)
		//IL_034f: Unknown result type (might be due to invalid IL or missing references)
		if (images.Count == 0)
		{
			Lbl(new Rect(r.x, r.y + 10f * _s, r.width, 30f * _s), "This mod has no pictures.", Tint(_body, CMuted));
			return;
		}
		if (viewer >= 0 && viewer < images.Count)
		{
			KeyValuePair<string, string> keyValuePair = images[viewer];
			float num = ((keyValuePair.Value.Length > 0) ? (30f * _s) : 0f);
			Rect r2 = default(Rect);
			r2 = new Rect(r.x, r.y, r.width, r.height - 56f * _s - num);
			Fill(r2, new Color(0.06f, 0.07f, 0.1f, 1f), 12f * _s);
			Texture2D val = Nexus.Thumb((MonoBehaviour)(object)_host, keyValuePair.Key);
			if ((Object)(object)val != (Object)null)
			{
				GUI.DrawTexture(new Rect(r2.x + 8f * _s, r2.y + 8f * _s, r2.width - 16f * _s, r2.height - 16f * _s), (Texture)(object)val, (ScaleMode)2, true);
			}
			else
			{
				Lbl(r2, "Loading picture…", Center(_small, CMuted));
			}
			if (num > 0f)
			{
				Lbl(new Rect(r.x, r2.yMax + 6f * _s, r.width, 24f * _s), keyValuePair.Value, Center(_body, CText));
			}
			float num2 = r.yMax - 46f * _s;
			if ((Btn(new Rect(r.x, num2, 120f * _s, 42f * _s), "‹  Back", primary: false) || (viewer > 0 && KeyNow((KeyCode)276))) && viewer > 0)
			{
				viewer--;
			}
			Lbl(new Rect(r.x + 130f * _s, num2, r.width - 400f * _s, 42f * _s), $"{viewer + 1} of {images.Count}", Center(_small, CMuted));
			if ((Btn(new Rect(r.xMax - 260f * _s, num2, 120f * _s, 42f * _s), "Next  ›", primary: false) || KeyNow((KeyCode)275)) && viewer < images.Count - 1)
			{
				viewer++;
			}
			if (Btn(new Rect(r.xMax - 130f * _s, num2, 130f * _s, 42f * _s), "All pictures", primary: false))
			{
				viewer = -1;
			}
			return;
		}
		int num3 = ((r.width > 900f * _s) ? 3 : 2);
		float num4 = 12f * _s;
		float num5 = (r.width - 30f * _s - num4 * (float)(num3 - 1)) / (float)num3;
		float num6 = num5 * 9f / 16f + 30f * _s;
		int num7 = (images.Count + num3 - 1) / num3;
		Rect val2 = BeginScroll(r, (float)num7 * (num6 + num4));
		Rect val3 = default(Rect);
		Rect val4 = default(Rect);
		for (int i = 0; i < images.Count; i++)
		{
			val3 = new Rect((float)(i % num3) * (num5 + num4), val2.y + (float)(i / num3) * (num6 + num4), num5, num6);
			if (!(val3.yMax < -20f) && !(val3.y > r.height + 20f))
			{
				val4 = new Rect(val3.x, val3.y, num5, num5 * 9f / 16f);
				Fill(val4, CRow, 10f * _s);
				Texture2D val5 = Nexus.Thumb((MonoBehaviour)(object)_host, images[i].Key);
				if ((Object)(object)val5 != (Object)null)
				{
					GUI.DrawTexture(val4, (Texture)(object)val5, (ScaleMode)1, true, 0f, Color.white, 0f, 10f * _s);
				}
				else
				{
					Lbl(val4, "…", Center(_small, CMuted));
				}
				Lbl(new Rect(val3.x, val4.yMax + 4f * _s, num5, 24f * _s), Clip((images[i].Value.Length > 0) ? images[i].Value : ("Picture " + (i + 1)), 48), Tint(_small, CMuted));
				if (Hit(val4))
				{
					viewer = i;
				}
			}
		}
		EndScroll();
	}

	private static bool KeyNow(KeyCode k)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Invalid comparison between Unknown and I4
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current == null || (int)current.type != 4 || current.keyCode != k)
		{
			return false;
		}
		current.Use();
		return true;
	}

	private ModEntry SiteInstalledEntry(SiteMod m)
	{
		return _cat.SiteEntry(m.Id) ?? _cat.Mods.FirstOrDefault((ModEntry e) => e.AltSiteId == m.Id && e.State != ModState.WillRemove);
	}

	private void InstallSiteMod(SiteMod m, SiteDetails known = null)
	{
		if (Community.Busy != 0 || _siteInstalling != 0)
		{
			Toast("Another mod is still installing — one moment.", good: false);
			return;
		}
		if (known != null)
		{
			InstallSiteModWith(m, known);
			return;
		}
		_siteInstalling = m.Id;
		((MonoBehaviour)_host).StartCoroutine(Community.Details(m.Id, delegate(SiteDetails d, string err)
		{
			_siteInstalling = 0;
			if (d == null)
			{
				Toast(err ?? ("Couldn't read " + m.Name + "'s page. Try again."), good: false);
			}
			else
			{
				_cat.SetSiteInfo(d.Mod);
				InstallSiteModWith(m, d);
			}
		}));
	}

	private void InstallSiteModWith(SiteMod m, SiteDetails d)
	{
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		foreach (SiteRequirement require in d.Requires)
		{
			int num = ((require.Id == 0) ? NexusIdOf(require.Url) : 0);
			if (!IsLoaderReq(require.Name, num))
			{
				if (require.Id > 0 && require.Id != m.Id && !_cat.IsSiteInstalled(require.Id))
				{
					list.Add(require.Id);
				}
				else if (num > 0 && !_cat.IsInstalled(num))
				{
					list2.Add(num);
				}
			}
		}
		list.Add(m.Id);
		if (list.Count == 1)
		{
			InstallFromSite(m.Id, 0, m.Name);
		}
		else
		{
			Toast(Lang.F("Installing {0} and {1} mod(s) it needs…", m.Name, list.Count - 1), good: true);
			InstallSiteMany(list.Distinct().ToList(), "Installed");
		}
		if (list2.Count > 0)
		{
			InstallNexusRequirements(list2, m.Name);
		}
	}

	private void InstallFromSite(int modId, int versionId, string name, Action afterOk = null)
	{
		if (Community.Busy != 0)
		{
			Toast("Another mod is still installing — one moment.", good: false);
			return;
		}
		SaveBackups.Create("before installing a mod", automatic: true);
		Toast("Installing " + name + "…", good: true);
		((MonoBehaviour)_host).StartCoroutine(Community.Install(modId, versionId, delegate(bool ok, string msg)
		{
			Toast(msg, ok);
			if (ok)
			{
				afterOk?.Invoke();
			}
			_cat.RefreshNow();
		}));
	}

	private void SignInSite()
	{
		((MonoBehaviour)_host).StartCoroutine(SiteAccount.SignIn(delegate(bool ok, string msg)
		{
			Toast(msg, ok);
			if (ok)
			{
				_siteAskAccount = false;
				((MonoBehaviour)_host).StartCoroutine(SiteAccount.Refresh());
				if (_siteDetails != null)
				{
					OpenSiteDetails(_siteDetails.Mod);
				}
			}
		}));
	}

	private void OpenSiteSignedIn(string page)
	{
		((MonoBehaviour)_host).StartCoroutine(SiteAccount.OpenSignedIn(page, delegate(bool ok, string msg)
		{
			if (msg.Length > 0)
			{
				Toast(msg, ok);
			}
		}));
	}

	private void InstallSiteMany(List<int> ids, string verb = "Updated")
	{
		if (Community.Busy != 0)
		{
			Toast("Another mod is still installing — one moment.", good: false);
			return;
		}
		SaveBackups.Create((verb == "Updated") ? "before updating mods" : "before installing mods", automatic: true);
		((MonoBehaviour)_host).StartCoroutine(InstallSiteManyRun(ids, verb));
	}

	private IEnumerator InstallSiteManyRun(List<int> ids, string verb)
	{
		int done = 0;
		foreach (int id in ids)
		{
			bool ok = false;
			yield return Community.Install(id, 0, delegate(bool o, string msg)
			{
				ok = o;
				if (!o)
				{
					Toast(msg, good: false);
				}
			});
			if (ok)
			{
				done++;
			}
			if (_afterSiteInstall.TryGetValue(id, out var value))
			{
				_afterSiteInstall.Remove(id);
				if (ok)
				{
					value();
				}
			}
		}
		_cat.RefreshNow();
		if (done > 0)
		{
			Toast($"{verb} {done} mod(s) from {Community.HostName}." + (_cat.Mods.Any((ModEntry m) => m.UpdateStaged && m.LiveLater) ? " Press Reload to finish." : (_cat.Mods.Any((ModEntry m) => m.UpdateStaged) ? " Restart to finish." : "")), good: true);
		}
	}
}
