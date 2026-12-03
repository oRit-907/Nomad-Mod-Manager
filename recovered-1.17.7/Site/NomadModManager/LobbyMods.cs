using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Logging;
using Epic.OnlineServices;
using Epic.OnlineServices.Lobby;
using EpicTransport;
using EvilCore.Networking;
using UnityEngine;
using Object = UnityEngine.Object;
using Attribute = Epic.OnlineServices.Lobby.Attribute;

namespace NomadModManager;

internal static class LobbyMods
{
	internal sealed class Player
	{
		public string Id = "";

		public string Name = "";

		public bool IsHost;

		public bool IsMe;

		public List<SharedMod> Mods;

		public ModDiff Diff;
	}

	private const string Key = "nmm_mods";

	private const int Chunk = 900;

	private const int MaxChunks = 3;

	public static readonly List<Player> Players = new List<Player>();

	private static EOSLobbyManager _mgr;

	private static float _nextFind;

	private static float _nextRead;

	private static float _nextShare;

	private static float _nextMine;

	private static float _joinedAt;

	private static string _lobby;

	private static string _sharedFor;

	private static string _sharedText;

	private static string _shareBusy;

	private static int _sharedChunks;

	private static int _shareTries;

	private static List<SharedMod> _mine = new List<SharedMod>();

	private static string _shareText;

	private static List<SharedMod> _shareTextOf;

	private static bool _shareTextHost;

	private static readonly HashSet<string> Told = new HashSet<string>();

	private static bool _disabled;

	private static int _hostChunks;

	public static bool InLobby { get; private set; }

	public static string LobbyId => _lobby;

	public static LobbyInfo Host { get; private set; }

	public static bool IsHost { get; private set; }

	public static string Error { get; private set; }

	public static bool HostMismatch => Players.Any((Player p) => p.IsHost && !p.IsMe && p.Diff != null && !p.Diff.CanPlay);

	public static string JoinCode
	{
		get
		{
			try
			{
				if ((Object)(object)_mgr == (Object)null)
				{
					_mgr = Object.FindObjectOfType<EOSLobbyManager>();
				}
				return ((Object)(object)_mgr != (Object)null && InLobby) ? (((IEOSLobbyManager)_mgr).JoinCode ?? "") : "";
			}
			catch
			{
				return "";
			}
		}
	}

	public static event Action Left;

	public static List<SharedMod> Mine(ModCatalog cat)
	{
		if (Time.realtimeSinceStartup >= _nextMine)
		{
			_mine = ModList.Mine(cat);
			_nextMine = Time.realtimeSinceStartup + 5f;
		}
		return _mine;
	}

	public static void Tick(ModCatalog cat)
	{
		if (_disabled)
		{
			return;
		}
		try
		{
			if ((Object)(object)_mgr == (Object)null)
			{
				if (Time.realtimeSinceStartup < _nextFind)
				{
					return;
				}
				_nextFind = Time.realtimeSinceStartup + 3f;
				_mgr = Object.FindObjectOfType<EOSLobbyManager>();
				if ((Object)(object)_mgr == (Object)null)
				{
					return;
				}
			}
			string currentLobbyId = ((IEOSLobbyManager)_mgr).CurrentLobbyId;
			InLobby = _mgr.IsInLobby && !string.IsNullOrEmpty(currentLobbyId);
			if (!InLobby)
			{
				if (_lobby != null)
				{
					LobbyMods.Left?.Invoke();
				}
				if (Players.Count > 0)
				{
					Players.Clear();
				}
				_lobby = null;
				_sharedFor = null;
				_sharedChunks = 0;
				_hostChunks = 0;
				Host = null;
				Told.Clear();
				return;
			}
			IsHost = _mgr.IsOwner;
			if (_lobby != currentLobbyId)
			{
				_lobby = currentLobbyId;
				_joinedAt = Time.realtimeSinceStartup;
				_shareTries = 0;
				_sharedChunks = 0;
				_nextShare = 0f;
			}
			if (Time.realtimeSinceStartup >= _nextRead)
			{
				_nextRead = Time.realtimeSinceStartup + 4f;
				Read(currentLobbyId, Mine(cat));
			}
			List<SharedMod> list = Mine(cat);
			if (_shareText == null || list != _shareTextOf || _shareTextHost != IsHost)
			{
				string text = ModList.Encode(list, 2700);
				if (IsHost)
				{
					text = text + "\n" + LobbyInfo.Build(list, cat);
				}
				_shareText = text;
				_shareTextOf = list;
				_shareTextHost = IsHost;
			}
			string shareText = _shareText;
			if (_shareBusy == null && (!(_sharedFor == currentLobbyId) || !(_sharedText == shareText)) && !(Time.realtimeSinceStartup < _nextShare) && GameSetupDone(currentLobbyId) && _shareTries < 3)
			{
				_shareTries++;
				_nextShare = Time.realtimeSinceStartup + 30f;
				Share(currentLobbyId, shareText);
			}
		}
		catch (Exception ex)
		{
			Error = ex.Message;
			_disabled = true;
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("Multiplayer mod check is off: " + ex.Message));
			}
		}
	}

	private static bool GameSetupDone(string lobbyId)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		float num = Time.realtimeSinceStartup - _joinedAt;
		if (num < 8f)
		{
			return false;
		}
		if (num > 45f)
		{
			return true;
		}
		LobbyInterface lobbyInterface = EOSSDKComponent.GetLobbyInterface();
		ProductUserId localUserProductId = EOSSDKComponent.LocalUserProductId;
		if ((Handle)(object)lobbyInterface == (Handle)null || (Handle)(object)localUserProductId == (Handle)null)
		{
			return false;
		}
		CopyLobbyDetailsHandleOptions val = default(CopyLobbyDetailsHandleOptions);
		val.LobbyId = (Utf8String)(lobbyId);
		val.LocalUserId = localUserProductId;
		CopyLobbyDetailsHandleOptions val2 = val;
		LobbyDetails val3 = default(LobbyDetails);
		if ((int)lobbyInterface.CopyLobbyDetailsHandle(ref val2, out val3) != 0 || (Handle)(object)val3 == (Handle)null)
		{
			return false;
		}
		try
		{
			if (MemberText(val3, localUserProductId, "display_name") == null)
			{
				return false;
			}
			if (IsHost)
			{
				LobbyDetailsCopyAttributeByKeyOptions val4 = default(LobbyDetailsCopyAttributeByKeyOptions);
				val4.AttrKey = (Utf8String)("ping_loc");
				LobbyDetailsCopyAttributeByKeyOptions val5 = val4;
				Attribute? val6 = default(Attribute?);
				if ((int)val3.CopyAttributeByKey(ref val5, out val6) != 0 || !val6.HasValue)
				{
					return false;
				}
			}
			return true;
		}
		finally
		{
			val3.Release();
		}
	}

	public static List<SharedMod> HostModsNow()
	{
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)_mgr == (Object)null)
			{
				_mgr = Object.FindObjectOfType<EOSLobbyManager>();
			}
			string text = (((Object)(object)_mgr != (Object)null) ? ((IEOSLobbyManager)_mgr).CurrentLobbyId : null);
			LobbyInterface lobbyInterface = EOSSDKComponent.GetLobbyInterface();
			ProductUserId localUserProductId = EOSSDKComponent.LocalUserProductId;
			if (string.IsNullOrEmpty(text) || (Handle)(object)lobbyInterface == (Handle)null || (Handle)(object)localUserProductId == (Handle)null)
			{
				return Host?.Mods;
			}
			CopyLobbyDetailsHandleOptions val = default(CopyLobbyDetailsHandleOptions);
			val.LobbyId = (Utf8String)(text);
			val.LocalUserId = localUserProductId;
			CopyLobbyDetailsHandleOptions val2 = val;
			LobbyDetails val3 = default(LobbyDetails);
			if ((int)lobbyInterface.CopyLobbyDetailsHandle(ref val2, out val3) != 0 || (Handle)(object)val3 == (Handle)null)
			{
				return Host?.Mods;
			}
			try
			{
				return LobbyInfo.FromDetails(val3, text)?.Mods;
			}
			finally
			{
				val3.Release();
			}
		}
		catch
		{
			return Host?.Mods;
		}
	}

	public static void Changed()
	{
		_nextMine = 0f;
		_nextShare = Math.Min(_nextShare, Time.realtimeSinceStartup + 3f);
	}

	private static void AddLobbyAttr(LobbyModification handle, string key, string value)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		AttributeData val = default(AttributeData);
		val.Key = (Utf8String)(key);
		AttributeDataValue value2 = default(AttributeDataValue);
		value2.AsUtf8 = (Utf8String)(string.IsNullOrEmpty(value) ? " " : value);
		val.Value = value2;
		AttributeData value3 = val;
		LobbyModificationAddAttributeOptions val2 = default(LobbyModificationAddAttributeOptions);
		val2.Attribute = value3;
		val2.Visibility = (LobbyAttributeVisibility)0;
		LobbyModificationAddAttributeOptions val3 = val2;
		handle.AddAttribute(ref val3);
	}

	private static void Share(string lobbyId, string signature)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Expected O, but got Unknown
		int num = signature.IndexOf('\n');
		string text = ((num >= 0) ? signature.Substring(0, num) : signature);
		string text2 = ((num >= 0) ? signature.Substring(num + 1) : null);
		LobbyInterface lobbyInterface = EOSSDKComponent.GetLobbyInterface();
		ProductUserId localUserProductId = EOSSDKComponent.LocalUserProductId;
		if ((Handle)(object)lobbyInterface == (Handle)null || (Handle)(object)localUserProductId == (Handle)null)
		{
			return;
		}
		UpdateLobbyModificationOptions val = default(UpdateLobbyModificationOptions);
		val.LobbyId = (Utf8String)(lobbyId);
		val.LocalUserId = localUserProductId;
		UpdateLobbyModificationOptions val2 = val;
		LobbyModification val3 = default(LobbyModification);
		if ((int)lobbyInterface.UpdateLobbyModification(ref val2, out val3) != 0 || (Handle)(object)val3 == (Handle)null)
		{
			return;
		}
		int chunks = Math.Min(3, Math.Max(1, (text.Length + 900 - 1) / 900));
		AttributeData val4;
		AttributeDataValue value;
		LobbyModificationAddMemberAttributeOptions val5;
		for (int i = 0; i < chunks; i++)
		{
			string text3 = text.Substring(i * 900, Math.Min(900, text.Length - i * 900));
			val4 = default(AttributeData);
			val4.Key = (Utf8String)("nmm_mods" + i);
			value = default(AttributeDataValue);
			value.AsUtf8 = (Utf8String)(text3);
			val4.Value = value;
			AttributeData value2 = val4;
			val5 = default(LobbyModificationAddMemberAttributeOptions);
			val5.Attribute = value2;
			val5.Visibility = (LobbyAttributeVisibility)0;
			LobbyModificationAddMemberAttributeOptions val6 = val5;
			val3.AddMemberAttribute(ref val6);
		}
		for (int j = chunks; j < _sharedChunks; j++)
		{
			val4 = default(AttributeData);
			val4.Key = (Utf8String)("nmm_mods" + j);
			value = default(AttributeDataValue);
			value.AsUtf8 = (Utf8String)(" ");
			val4.Value = value;
			AttributeData value3 = val4;
			val5 = default(LobbyModificationAddMemberAttributeOptions);
			val5.Attribute = value3;
			val5.Visibility = (LobbyAttributeVisibility)0;
			LobbyModificationAddMemberAttributeOptions val7 = val5;
			val3.AddMemberAttribute(ref val7);
		}
		if (text2 != null && IsHost)
		{
			foreach (KeyValuePair<string, string> item in LobbyInfo.Split(text2))
			{
				AddLobbyAttr(val3, item.Key, item.Value);
			}
		}
		UpdateLobbyOptions val8 = default(UpdateLobbyOptions);
		val8.LobbyModificationHandle = val3;
		UpdateLobbyOptions val9 = val8;
		_shareBusy = signature;
		lobbyInterface.UpdateLobby(ref val9, (object)null, (OnUpdateLobbyCallback)delegate(ref UpdateLobbyCallbackInfo cb)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			//IL_0056: Unknown result type (might be due to invalid IL or missing references)
			string shareBusy = _shareBusy;
			_shareBusy = null;
			if ((int)cb.ResultCode == 0)
			{
				_sharedFor = lobbyId;
				_sharedText = shareBusy;
				_sharedChunks = Math.Max(_sharedChunks, chunks);
				_shareTries = 0;
			}
			else
			{
				ManualLogSource log = ModManagerPlugin.Log;
				if (log != null)
				{
					log.LogInfo((object)("Couldn't share the mod list with the lobby (" + ((object)cb.ResultCode/*cast due to .constrained prefix*/).ToString() + "); trying again in a while."));
				}
			}
		});
		val3.Release();
	}

	private static void Read(string lobbyId, List<SharedMod> mine)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		LobbyInterface lobbyInterface = EOSSDKComponent.GetLobbyInterface();
		ProductUserId localUserProductId = EOSSDKComponent.LocalUserProductId;
		if ((Handle)(object)lobbyInterface == (Handle)null || (Handle)(object)localUserProductId == (Handle)null)
		{
			return;
		}
		CopyLobbyDetailsHandleOptions val = default(CopyLobbyDetailsHandleOptions);
		val.LobbyId = (Utf8String)(lobbyId);
		val.LocalUserId = localUserProductId;
		CopyLobbyDetailsHandleOptions val2 = val;
		LobbyDetails val3 = default(LobbyDetails);
		if ((int)lobbyInterface.CopyLobbyDetailsHandle(ref val2, out val3) != 0 || (Handle)(object)val3 == (Handle)null)
		{
			return;
		}
		try
		{
			string text = null;
			LobbyDetailsCopyAttributeByKeyOptions val4 = default(LobbyDetailsCopyAttributeByKeyOptions);
			val4.AttrKey = (Utf8String)("host_puid");
			LobbyDetailsCopyAttributeByKeyOptions val5 = val4;
			Attribute? val6 = default(Attribute?);
			if ((int)val3.CopyAttributeByKey(ref val5, out val6) == 0 && val6.HasValue)
			{
				Attribute value = val6.Value;
				AttributeData? data = value.Data;
				object obj;
				if (!data.HasValue)
				{
					obj = null;
				}
				else
				{
					AttributeData valueOrDefault = data.GetValueOrDefault();
					AttributeDataValue value2 = valueOrDefault.Value;
					obj = value2.AsUtf8;
				}
				text = (Utf8String)((Utf8String)obj);
			}
			Host = LobbyInfo.FromDetails(val3, lobbyId);
			if (Host != null && !IsHost)
			{
				HostSettings.Apply(Host);
			}
			LobbyDetailsGetMemberCountOptions val7 = default(LobbyDetailsGetMemberCountOptions);
			uint memberCount = val3.GetMemberCount(ref val7);
			List<Player> list = new List<Player>();
			string text2 = ((object)localUserProductId).ToString();
			for (uint num = 0u; num < memberCount; num++)
			{
				LobbyDetailsGetMemberByIndexOptions val8 = default(LobbyDetailsGetMemberByIndexOptions);
				val8.MemberIndex = num;
				LobbyDetailsGetMemberByIndexOptions val9 = val8;
				ProductUserId memberByIndex = val3.GetMemberByIndex(ref val9);
				if (!((Handle)(object)memberByIndex == (Handle)null))
				{
					string text3 = ((object)memberByIndex).ToString();
					Player player = new Player
					{
						Id = text3,
						IsMe = (text3 == text2),
						IsHost = (text != null && text3 == text),
						Name = (MemberText(val3, memberByIndex, "display_name") ?? "Player")
					};
					StringBuilder stringBuilder = new StringBuilder();
					for (int i = 0; i < 3; i++)
					{
						stringBuilder.Append(MemberText(val3, memberByIndex, "nmm_mods" + i) ?? "");
					}
					string text4 = stringBuilder.ToString().Trim();
					player.Mods = ((text4.Length > 0) ? ModList.Decode(text4) : null);
					if (!player.IsMe && player.Mods != null)
					{
						player.Diff = ModDiff.Of(mine, player.Mods);
					}
					list.Add(player);
				}
			}
			Players.Clear();
			Players.AddRange(from p in list
				orderby (!p.IsHost) ? (p.IsMe ? 1 : 2) : 0, p.Name
				select p);
			Announce();
		}
		finally
		{
			val3.Release();
		}
	}

	private static string MemberText(LobbyDetails details, ProductUserId who, string key)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		LobbyDetailsCopyMemberAttributeByKeyOptions val = default(LobbyDetailsCopyMemberAttributeByKeyOptions);
		val.TargetUserId = who;
		val.AttrKey = (Utf8String)(key);
		LobbyDetailsCopyMemberAttributeByKeyOptions val2 = val;
		Attribute? val3 = default(Attribute?);
		if ((int)details.CopyMemberAttributeByKey(ref val2, out val3) == 0 && val3.HasValue)
		{
			Attribute value = val3.Value;
			AttributeData? data = value.Data;
			object obj;
			if (!data.HasValue)
			{
				obj = null;
			}
			else
			{
				AttributeData valueOrDefault = data.GetValueOrDefault();
				AttributeDataValue value2 = valueOrDefault.Value;
				obj = value2.AsUtf8;
			}
			return (Utf8String)((Utf8String)obj);
		}
		return null;
	}

	private static void Announce()
	{
		foreach (Player item2 in Players.Where((Player p) => !p.IsMe && p.Diff != null))
		{
			ModDiff diff = item2.Diff;
			int num = diff.TheyHaveNet.Count();
			int num2 = diff.YouHaveNet.Count();
			int num3 = diff.VersionsNet.Count();
			string item = item2.Id + "|" + num + "|" + num2 + "|" + num3;
			if (Told.Add(item) && !diff.CanPlay)
			{
				string text = (item2.IsHost ? "The host" : item2.Name);
				List<string> list = new List<string>();
				if (num > 0)
				{
					list.Add($"has {num} multiplayer mod(s) you don't");
				}
				if (num2 > 0)
				{
					list.Add($"is missing {num2} of your multiplayer mods");
				}
				if (num3 > 0)
				{
					list.Add($"has {num3} on another version");
				}
				ModManagerPlugin.I?.Menu?.Toast(text + " " + string.Join(", ", list.ToArray()) + ": joining can fail or drop you. See Mods > Multiplayer.", good: false);
			}
		}
	}
}
