using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

	public static bool Has
	{
		get
		{
			Load();
			return Key.Length == 64;
		}
	}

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
		string body = string.Join("&", form.Select((KeyValuePair<string, string> kv) => Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value ?? "")).ToArray());
		for (int attempt = 0; attempt < 2; attempt++)
		{
			UnityWebRequest req = new UnityWebRequest(Community.Site + "index.php?p=api&do=" + what, "POST", (DownloadHandler)new DownloadHandlerBuffer(), (UploadHandler)new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)));
			try
			{
				req.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
				if (Has)
				{
					req.SetRequestHeader("X-Nomad-Key", Key);
				}
				req.timeout = 20;
				yield return req.SendWebRequest();
				if (req.responseCode != 0L || attempt != 0 || !Community.TryHttpFallback())
				{
					JObject arg = null;
					try
					{
						arg = JObject.Parse(req.downloadHandler.text);
					}
					catch
					{
					}
					done(arg, req.responseCode);
					break;
				}
			}
			finally
			{
				((IDisposable)req)?.Dispose();
			}
		}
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
		if (Busy)
		{
			yield break;
		}
		Busy = true;
		try
		{
			JObject j = null;
			long code = 0L;
			yield return Post("account.pair", new Dictionary<string, string>(), delegate(JObject x, long c)
			{
				j = x;
				code = c;
			});
			JObject obj = j;
			string text = ((string)((obj != null) ? obj["url"] : null)) ?? "";
			JObject obj2 = j;
			string pc = ((string)((obj2 != null) ? obj2["code"] : null)) ?? "";
			JObject obj3 = j;
			string secret = ((string)((obj3 != null) ? obj3["secret"] : null)) ?? "";
			if (code != 200 || !text.StartsWith(Community.Site, StringComparison.OrdinalIgnoreCase) || pc.Length == 0 || secret.Length == 0)
			{
				done(arg1: false, Err(j, code, "Couldn't start signing in."));
				yield break;
			}
			PairCode = pc;
			Application.OpenURL(text);
			float until = Time.realtimeSinceStartup + 600f;
			while (Time.realtimeSinceStartup < until && PairCode != null)
			{
				yield return (object)new WaitForSecondsRealtime(2.5f);
				if (PairCode == null)
				{
					break;
				}
				yield return Post("account.pair.check", new Dictionary<string, string>
				{
					["code"] = pc,
					["secret"] = secret
				}, delegate(JObject x, long c)
				{
					j = x;
					code = c;
				});
				JObject obj4 = j;
				string text2 = ((string)((obj4 != null) ? obj4["status"] : null)) ?? "";
				if (text2 == "expired")
				{
					break;
				}
				if (!(text2 != "done"))
				{
					string text3 = ((string)j["key"]) ?? "";
					if (text3.Length != 64)
					{
						break;
					}
					Key = text3;
					Name = ((string)j["name"]) ?? "";
					Id = ((int?)j["id"]).GetValueOrDefault();
					Declined = false;
					Checked = false;
					Save();
					PairCode = null;
					done(arg1: true, "Signed in as “" + Name + "”. Mods you install here now count as yours, and the site tells you when they update.");
					yield break;
				}
			}
			bool num = PairCode == null;
			PairCode = null;
			if (!num)
			{
				done(arg1: false, "Signing in timed out. Press Sign in to try again.");
			}
		}
		finally
		{
			Busy = false;
		}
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
		if (!Has)
		{
			Application.OpenURL(Community.Site + page.TrimStart(new char[1] { '/' }));
			done(arg1: true, "");
			yield break;
		}
		JObject j = null;
		long code = 0L;
		yield return Post("account.login", new Dictionary<string, string> { ["next"] = page }, delegate(JObject x, long c)
		{
			j = x;
			code = c;
		});
		JObject obj = j;
		string text = ((string)((obj != null) ? obj["url"] : null)) ?? "";
		if (code != 200 || !text.StartsWith("http", StringComparison.OrdinalIgnoreCase) || !SameSite(text))
		{
			done(arg1: false, Err(j, code, "Couldn't sign in to the site."));
			yield break;
		}
		Application.OpenURL(text);
		if (page.StartsWith("/notifications"))
		{
			Notifications = 0;
		}
		done(arg1: true, "Opened " + Community.HostName + " in your browser, signed in as " + Name + ".");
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
