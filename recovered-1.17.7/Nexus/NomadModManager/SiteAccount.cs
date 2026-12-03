using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class SiteAccount
{
	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass25_0
	{
		public JObject j;

		public long code;

		internal void _003COpenSignedIn_003Eb__0(JObject x, long c)
		{
			j = x;
			code = c;
		}
	}

	public static string Key = "";

	public static string Name = "";

	public static int Id;

	public static int Notifications;

	public static bool SteamLinked;

	public static bool Declined;

	public static bool Busy;

	public static bool Checked;

	private static bool _loaded;

	public static string PairCode;

	private static string FilePath => Path.Combine(Pending.Dir(Paths.GameRootPath), "account.json");

	public static bool Has => false;

	public static void Load()
	{
		if (_loaded)
		{
			return;
		}
		_loaded = true;
		try
		{
			if (File.Exists(FilePath))
			{
				JObject obj = JObject.Parse(File.ReadAllText(FilePath));
				Key = ((string)obj["Key"]) ?? "";
				Name = ((string)obj["Name"]) ?? "";
				Id = ((int?)obj["Id"]).GetValueOrDefault();
				Declined = (bool?)obj["Declined"] == true;
				if (Key.Length != 64)
				{
					Key = "";
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("Couldn't read account.json: " + ex.Message));
			}
		}
	}

	private static void Save()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected O, but got Unknown
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			File.WriteAllText(FilePath, ((object)new JObject
			{
				["Key"] = (JToken)(Key),
				["Name"] = (JToken)(Name),
				["Id"] = (JToken)(Id),
				["Declined"] = (JToken)(Declined),
				["Note"] = (JToken)("Your Nomad Drive Mods website account for the Mods menu. Keep this file private: it signs in as you.")
			}).ToString());
		}
		catch (Exception ex)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("Couldn't save account.json: " + ex.Message));
			}
		}
	}

	public static void Decline()
	{
		Load();
		Declined = true;
		Save();
	}

	public static string SteamName()
	{
		try
		{
			Type type = Type.GetType("Steamworks.SteamClient, Facepunch.Steamworks.Win64");
			if (type == null)
			{
				return "";
			}
			object obj = type.GetProperty("IsValid")?.GetValue(null, null);
			if (!(obj is bool) || !(bool)obj)
			{
				return "";
			}
			return (type.GetProperty("Name")?.GetValue(null, null) as string) ?? "";
		}
		catch
		{
			return "";
		}
	}

	public static void Sign(UnityWebRequest req)
	{
		if (Has && SameSite(req.url))
		{
			req.SetRequestHeader("X-Nomad-Key", Key);
		}
	}

	private static bool SameSite(string url)
	{
		try
		{
			return new Uri(url).Host.Equals(Community.HostName, StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	internal static IEnumerator Post(string what, Dictionary<string, string> form, Action<JObject, long> done)
	{
		done(null, 0L);
		yield break;
	}

	private static string Err(JObject j, long code, string fallback)
	{
		string text = (string)((j != null) ? j["error"] : null);
		if (text == null)
		{
			if (code != 0L)
			{
				return fallback;
			}
			text = "Couldn't reach " + Community.HostName + ".";
		}
		return text;
	}

	public static IEnumerator SignIn(Action<bool, string> done)
	{
		done(arg1: false, "No website account in the Nexus edition of the Mods menu.");
		yield break;
	}

	public static void CancelSignIn()
	{
		PairCode = null;
	}

	public static IEnumerator Refresh()
	{
		if (!Has || Busy)
		{
			yield break;
		}
		Checked = true;
		JObject j = null;
		long code = 0L;
		yield return Post("account.me", new Dictionary<string, string>(), delegate(JObject x, long c)
		{
			j = x;
			code = c;
		});
		if (code == 401)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)"The website account was removed on the site; the Mods menu forgot it.");
			}
			Key = "";
			Name = "";
			Id = 0;
			Save();
		}
		else if (code == 200 && j != null)
		{
			Name = ((string)j["name"]) ?? Name;
			Notifications = ((int?)j["notifications"]).GetValueOrDefault();
			SteamLinked = (bool?)j["steamLinked"] == true;
		}
	}

	public static IEnumerator OpenSignedIn(string page, Action<bool, string> done)
	{
		new _003C_003Ec__DisplayClass25_0();
		done(arg1: false, "");
		yield break;
	}

	public static IEnumerator Subscribe(int modId, bool on, Action<bool, bool, string> done)
	{
		JObject j = null;
		long code = 0L;
		yield return Post("account.subscribe", new Dictionary<string, string>
		{
			["id"] = modId.ToString(),
			["on"] = (on ? "1" : "0")
		}, delegate(JObject x, long c)
		{
			j = x;
			code = c;
		});
		if (code != 200 || j == null)
		{
			done(arg1: false, arg2: false, Err(j, code, "Couldn't change the subscription."));
		}
		else
		{
			done(arg1: true, ((bool?)j["subscribed"]) ?? on, "");
		}
	}

	public static IEnumerator Endorse(int modId, bool on, Action<bool, bool, int, string> done)
	{
		JObject j = null;
		long code = 0L;
		yield return Post("endorse", new Dictionary<string, string>
		{
			["id"] = modId.ToString(),
			["on"] = (on ? "1" : "0")
		}, delegate(JObject x, long c)
		{
			j = x;
			code = c;
		});
		if (code != 200 || j == null)
		{
			done(arg1: false, arg2: false, 0, Err(j, code, "Couldn't endorse the mod."));
		}
		else
		{
			done(arg1: true, ((bool?)j["endorsed"]) ?? on, ((int?)j["endorsements"]).GetValueOrDefault(), "");
		}
	}
}
