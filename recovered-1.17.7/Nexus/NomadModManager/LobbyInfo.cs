using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Epic.OnlineServices;
using Epic.OnlineServices.Lobby;
using Attribute = Epic.OnlineServices.Lobby.Attribute;

namespace NomadModManager;

internal sealed class LobbyInfo
{
	public const string ModsKey = "nmm_host";

	public const string ReqKey = "nmm_req";

	public const string CfgKey = "nmm_cfg";

	private const int Max = 990;

	private const int CfgParts = 3;

	private const char Sep = '\u0001';

	public string LobbyId = "";

	public List<SharedMod> Mods = new List<SharedMod>();

	public List<SharedMod> Required = new List<SharedMod>();

	public string Settings = "";

	public static readonly Dictionary<string, LobbyInfo> Seen = new Dictionary<string, LobbyInfo>();

	public static string Build(List<SharedMod> mine, ModCatalog cat)
	{
		List<SharedMod> list = mine.Where((SharedMod m) => m.Net).ToList();
		List<SharedMod> mods = list.Where(HostPrefs.IsRequired).ToList();
		return ModList.Encode(list, 990) + "\u0001" + ModList.Encode(mods, 990) + "\u0001" + HostSettings.Build(cat);
	}

	public static Dictionary<string, string> Split(string built)
	{
		string[] array = built.Split(new char[1] { '\u0001' });
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			["nmm_host"] = ((array.Length != 0) ? array[0] : ""),
			["nmm_req"] = ((array.Length > 1) ? array[1] : "")
		};
		string text = ((array.Length > 2) ? array[2] : "");
		for (int i = 0; i < 3; i++)
		{
			dictionary["nmm_cfg" + i] = ((text.Length > i * 990) ? text.Substring(i * 990, Math.Min(990, text.Length - i * 990)) : "");
		}
		return dictionary;
	}

	public static LobbyInfo FromDetails(LobbyDetails details, string lobbyId)
	{
		string text = Attr(details, "nmm_host");
		if (string.IsNullOrEmpty(text) || text.Trim().Length == 0)
		{
			return null;
		}
		LobbyInfo lobbyInfo = new LobbyInfo
		{
			LobbyId = (lobbyId ?? "")
		};
		lobbyInfo.Mods = ModList.Decode(text.Trim()) ?? new List<SharedMod>();
		lobbyInfo.Required = ModList.Decode((Attr(details, "nmm_req") ?? "").Trim()) ?? new List<SharedMod>();
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < 3; i++)
		{
			stringBuilder.Append(Attr(details, "nmm_cfg" + i) ?? "");
		}
		lobbyInfo.Settings = stringBuilder.ToString().Trim();
		return lobbyInfo;
	}

	private static string Attr(LobbyDetails details, string key)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			LobbyDetailsCopyAttributeByKeyOptions val = default(LobbyDetailsCopyAttributeByKeyOptions);
			val.AttrKey = (Utf8String)(key);
			LobbyDetailsCopyAttributeByKeyOptions val2 = val;
			Attribute? val3 = default(Attribute?);
			if ((int)details.CopyAttributeByKey(ref val2, out val3) == 0 && val3.HasValue)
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
		}
		catch
		{
		}
		return null;
	}

	public ModDiff DiffWith(List<SharedMod> mine)
	{
		return ModDiff.Of(mine.Where((SharedMod m) => m.Net).ToList(), Mods);
	}

	public bool CanJoin(List<SharedMod> mine)
	{
		return MissingRequired(mine).Count == 0;
	}

	public List<SharedMod> MissingOptional(List<SharedMod> mine)
	{
		HashSet<string> req = new HashSet<string>(Required.Select((SharedMod r) => r.Key));
		return DiffWith(mine).TheyHaveNet.Where((SharedMod m) => !req.Contains(m.Key)).ToList();
	}

	public List<SharedMod> MissingRequired(List<SharedMod> mine)
	{
		ModDiff modDiff = ModDiff.Of(mine, Required);
		return modDiff.TheyHave.Concat(modDiff.Versions.Select(((SharedMod Mine, SharedMod Theirs) v) => v.Theirs)).ToList();
	}
}
