using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using BepInEx;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class NexusAccount
{
	public const string ClientIdBuiltIn = "";

	public const int CallbackPort = 47380;

	private const string Authorize = "https://users.nexusmods.com/oauth/authorize";

	private const string TokenUrl = "https://users.nexusmods.com/oauth/token";

	private const string Api = "https://api.nexusmods.com/v1";

	public const bool TestBuild = false;

	private static string _access = "";

	private static string _refresh = "";

	private static string _apiKey = "";

	private static long _expiresAt;

	private static bool _loaded;

	public static readonly HashSet<int> Endorsed = new HashSet<int>();

	public static readonly HashSet<int> Tracked = new HashSet<int>();

	private static bool _listsLoaded;

	private static bool _listsLoading;

	public static string RedirectUri => $"http://127.0.0.1:{47380}/nexus-callback";

	public static string ClientId
	{
		get
		{
			string text = ModManagerPlugin.NexusClientId?.Value?.Trim() ?? "";
			if (text.Length <= 0)
			{
				return "";
			}
			return text;
		}
	}

	public static bool CanSignIn => ClientId.Length > 0;

	public static bool SignedIn
	{
		get
		{
			if (_access.Length <= 0)
			{
				return _apiKey.Length > 0;
			}
			return true;
		}
	}

	public static bool UsingTestKey => _apiKey.Length > 0;

	public static string UserName { get; private set; } = "";

	public static bool Premium { get; private set; }

	public static bool SigningIn { get; private set; }

	public static string Status { get; private set; } = "";

	private static string FilePath => Path.Combine(Pending.Dir(Paths.GameRootPath), "nexus-account.json");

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
				_access = ((string)obj["access"]) ?? "";
				_refresh = ((string)obj["refresh"]) ?? "";
				_apiKey = "";
				_expiresAt = ((long?)obj["expires"]).GetValueOrDefault();
				UserName = ((string)obj["name"]) ?? "";
				Premium = (bool?)obj["premium"] == true;
			}
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("Nexus account: couldn't read the saved sign-in (" + ex.Message + ")."));
		}
	}

	private static void Save()
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Expected O, but got Unknown
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			JObject val = new JObject
			{
				["access"] = (JToken)(_access),
				["refresh"] = (JToken)(_refresh),
				["apikey"] = (JToken)(_apiKey),
				["expires"] = (JToken)(_expiresAt),
				["name"] = (JToken)(UserName),
				["premium"] = (JToken)(Premium)
			};
			File.WriteAllText(FilePath, ((object)val).ToString());
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("Nexus account: couldn't save the sign-in (" + ex.Message + ")."));
		}
	}

	public static void SignOut()
	{
		_access = (_refresh = (_apiKey = ""));
		_expiresAt = 0L;
		UserName = "";
		Premium = false;
		Endorsed.Clear();
		Tracked.Clear();
		_listsLoaded = false;
		try
		{
			if (File.Exists(FilePath))
			{
				File.Delete(FilePath);
			}
		}
		catch
		{
		}
		Activity.Add("Signed out of Nexus Mods");
	}

	public static IEnumerator SignIn(Action<bool, string> done)
	{
		if (SigningIn)
		{
			yield break;
		}
		if (!CanSignIn)
		{
			done(arg1: false, "Sign in with Nexus isn't switched on yet: Nexus hasn't registered the Mods menu.");
			yield break;
		}
		SigningIn = true;
		Status = "Waiting for you to sign in on Nexus in your web browser…";
		string code = null;
		string error = null;
		TcpListener listener = null;
		try
		{
			string verifier = RandomHex(48);
			string text;
			using (SHA256 sHA = SHA256.Create())
			{
				text = Convert.ToBase64String(sHA.ComputeHash(Encoding.ASCII.GetBytes(verifier))).TrimEnd(new char[1] { '=' }).Replace('+', '-')
					.Replace('/', '_');
			}
			string state = RandomHex(16);
			try
			{
				listener = new TcpListener(IPAddress.Loopback, 47380);
				listener.Start();
			}
			catch (Exception ex)
			{
				Finish(done, ok: false, $"Couldn't wait for Nexus's answer on this PC (port {47380} is in use: {ex.Message}).");
				yield break;
			}
			Application.OpenURL("https://users.nexusmods.com/oauth/authorize?client_id=" + Uri.EscapeDataString(ClientId) + "&response_type=code&scope=&redirect_uri=" + Uri.EscapeDataString(RedirectUri) + "&state=" + state + "&code_challenge_method=S256&code_challenge=" + text);
			bool finished = false;
			TcpListener l = listener;
			Thread thread = new Thread((ThreadStart)delegate
			{
				try
				{
					DateTime dateTime = DateTime.UtcNow.AddMinutes(5.0);
					while (DateTime.UtcNow < dateTime)
					{
						if (l.Server.Poll(500000, SelectMode.SelectRead))
						{
							using TcpClient tcpClient = l.AcceptTcpClient();
							tcpClient.ReceiveTimeout = 5000;
							NetworkStream stream = tcpClient.GetStream();
							string[] array = ReadLine(stream).Split(new char[1] { ' ' });
							string text2 = ((array.Length > 1) ? array[1] : "");
							if (!text2.StartsWith("/nexus-callback", StringComparison.Ordinal))
							{
								Reply(stream, 404, "Not here.");
							}
							else
							{
								Dictionary<string, string> dictionary = Query(text2);
								if (dictionary.TryGetValue("state", out var value) && !(value != state))
								{
									if (dictionary.TryGetValue("code", out var value2) && value2.Length > 0)
									{
										code = value2;
										Reply(stream, 200, "You're signed in to Nexus Mods in the Mods menu. You can close this tab and go back to Nomad Drive.");
									}
									else
									{
										error = (dictionary.TryGetValue("error_description", out var value3) ? value3 : (dictionary.TryGetValue("error", out var value4) ? value4 : "Nexus didn't sign you in."));
										Reply(stream, 200, "Not signed in: " + Html(error) + ". You can close this tab.");
									}
									return;
								}
								Reply(stream, 400, "This sign-in wasn't started by the Mods menu. Try again from the game.");
							}
						}
					}
					error = "The sign-in took longer than 5 minutes. Try again.";
				}
				catch (Exception ex2)
				{
					error = ex2.Message;
				}
				finally
				{
					finished = true;
				}
			});
			thread.IsBackground = true;
			thread.Name = "NexusSignIn";
			thread.Start();
			while (!finished)
			{
				yield return null;
			}
			if (code == null)
			{
				Finish(done, ok: false, error ?? "Not signed in.");
				yield break;
			}
			Status = "Signing in…";
			JObject tokens = null;
			string terr = null;
			yield return PostForm("https://users.nexusmods.com/oauth/token", new Dictionary<string, string>
			{
				["grant_type"] = "authorization_code",
				["redirect_uri"] = RedirectUri,
				["scope"] = "",
				["client_id"] = ClientId,
				["code"] = code,
				["code_verifier"] = verifier
			}, null, delegate(JToken j, string e)
			{
				tokens = (JObject)(object)((j is JObject) ? j : null);
				terr = e;
			});
			if (tokens == null || !Take(tokens))
			{
				Finish(done, ok: false, "Nexus didn't finish the sign-in" + ((terr != null) ? (" (" + terr + ")") : "") + ".");
				yield break;
			}
			_apiKey = "";
			Save();
			Activity.Add("Signed in to Nexus Mods as " + UserName);
			Finish(done, ok: true, Lang.F("Signed in to Nexus Mods as {0}.", UserName));
		}
		finally
		{
			try
			{
				listener?.Stop();
			}
			catch
			{
			}
			SigningIn = false;
		}
	}

	private static void Finish(Action<bool, string> done, bool ok, string msg)
	{
		Status = (ok ? "" : msg);
		if (!ok)
		{
			ModManagerPlugin.Log.LogWarning((object)("Nexus sign-in: " + msg));
		}
		try
		{
			done?.Invoke(ok, msg);
		}
		catch
		{
		}
	}

	private static bool Take(JObject t)
	{
		string text = ((string)t["access_token"]) ?? "";
		if (text.Length == 0)
		{
			return false;
		}
		_access = text;
		_refresh = ((string)t["refresh_token"]) ?? _refresh;
		_expiresAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + (((long?)t["expires_in"]) ?? 3600) - 60;
		try
		{
			string text2 = text.Split(new char[1] { '.' })[1].Replace('-', '+').Replace('_', '/');
			text2 += new string('=', (4 - text2.Length % 4) % 4);
			JToken obj = JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(text2)))["user"];
			UserName = ((string)((obj != null) ? obj[(object)"username"] : null)) ?? UserName;
			JToken obj2 = ((obj != null) ? obj[(object)"membership_roles"] : null);
			Premium = ((IEnumerable<JToken>)((obj2 is JArray) ? obj2 : null))?.Any((JToken r) => (string)r == "premium") ?? false;
		}
		catch
		{
		}
		return true;
	}

	private static IEnumerator Auth(Action<(string, string)?> got)
	{
		Load();
		if (_apiKey.Length > 0)
		{
			got(("apikey", _apiKey));
			yield break;
		}
		if (_access.Length == 0)
		{
			got(null);
			yield break;
		}
		if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= _expiresAt && _refresh.Length > 0)
		{
			JToken t = null;
			long code = 0L;
			yield return PostForm("https://users.nexusmods.com/oauth/token", new Dictionary<string, string>
			{
				["grant_type"] = "refresh_token",
				["refresh_token"] = _refresh,
				["client_id"] = ClientId
			}, null, delegate(JToken j, string e)
			{
				t = j;
			}, delegate(long c)
			{
				code = c;
			});
			JToken obj = t;
			JObject val = (JObject)(object)((obj is JObject) ? obj : null);
			if (val != null && Take(val))
			{
				Save();
			}
			else if (code >= 400 && code < 500)
			{
				ModManagerPlugin.Log.LogMessage((object)"Nexus sign-in ended (Nexus didn't renew it). Sign in again from Settings.");
				SignOut();
				got(null);
				yield break;
			}
		}
		got(("Authorization", "Bearer " + _access));
	}

	public static IEnumerator LoadLists()
	{
		if (!SignedIn || _listsLoaded || _listsLoading)
		{
			yield break;
		}
		_listsLoading = true;
		try
		{
			(string, string)? auth = null;
			yield return Auth(delegate((string, string)? a)
			{
				auth = a;
			});
			if (!auth.HasValue)
			{
				yield break;
			}
			JToken e = null;
			JToken t = null;
			yield return Get("https://api.nexusmods.com/v1/user/endorsements.json", auth.Value, delegate(JToken j, string err)
			{
				e = j;
			});
			yield return Get("https://api.nexusmods.com/v1/user/tracked_mods.json", auth.Value, delegate(JToken j, string err)
			{
				t = j;
			});
			Endorsed.Clear();
			Tracked.Clear();
			JToken obj = e;
			foreach (JObject item in ((IEnumerable)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray()))).OfType<JObject>())
			{
				if ((string)item["domain_name"] == "nomaddrive" && (((string)item["status"]) ?? "") == "Endorsed")
				{
					Endorsed.Add(((int?)item["mod_id"]).GetValueOrDefault());
				}
			}
			JToken obj2 = t;
			foreach (JObject item2 in ((IEnumerable)(((object)((obj2 is JArray) ? obj2 : null)) ?? ((object)new JArray()))).OfType<JObject>())
			{
				if ((string)item2["domain_name"] == "nomaddrive")
				{
					Tracked.Add(((int?)item2["mod_id"]).GetValueOrDefault());
				}
			}
			_listsLoaded = e != null || t != null;
		}
		finally
		{
			_listsLoading = false;
		}
	}

	public static IEnumerator Endorse(int modId, string version, bool on, Action<bool, string> done)
	{
		(string, string)? auth = null;
		yield return Auth(delegate((string, string)? a)
		{
			auth = a;
		});
		if (!auth.HasValue)
		{
			done(arg1: false, "Sign in with Nexus first (Settings).");
			yield break;
		}
		JToken r = null;
		string err = null;
		yield return PostForm(string.Format("{0}/games/{1}/mods/{2}/{3}.json", "https://api.nexusmods.com/v1", "nomaddrive", modId, on ? "endorse" : "abstain"), new Dictionary<string, string> { ["version"] = version ?? "" }, auth.Value, delegate(JToken j, string e)
		{
			r = j;
			err = e;
		});
		if (r == null)
		{
			string text = err ?? "";
			if (text.IndexOf("NOT_DOWNLOADED", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				text = "Nexus only lets you endorse mods you've downloaded from it";
			}
			else if (text.IndexOf("TOO_SOON", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				text = "Nexus asks you to wait a bit after downloading before endorsing";
			}
			else if (text.IndexOf("IS_OWN_MOD", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				text = "You can't endorse your own mod";
			}
			done(arg1: false, (text.Length > 0) ? (text + ".") : "Nexus didn't take the endorsement.");
		}
		else
		{
			if (on)
			{
				Endorsed.Add(modId);
			}
			else
			{
				Endorsed.Remove(modId);
			}
			done(arg1: true, null);
		}
	}

	public static IEnumerator Track(int modId, bool on, Action<bool, string> done)
	{
		(string, string)? auth = null;
		yield return Auth(delegate((string, string)? a)
		{
			auth = a;
		});
		if (!auth.HasValue)
		{
			done(arg1: false, "Sign in with Nexus first (Settings).");
			yield break;
		}
		JToken r = null;
		string err = null;
		string url = "https://api.nexusmods.com/v1/user/tracked_mods.json?domain_name=nomaddrive";
		yield return Send(on ? "POST" : "DELETE", url, Form(new Dictionary<string, string> { ["mod_id"] = modId.ToString() }), auth.Value, delegate(JToken j, string e)
		{
			r = j;
			err = e;
		}, null);
		if (r == null)
		{
			done(arg1: false, err ?? "Nexus didn't change tracking.");
			yield break;
		}
		if (on)
		{
			Tracked.Add(modId);
		}
		else
		{
			Tracked.Remove(modId);
		}
		done(arg1: true, null);
	}

	private static string Form(Dictionary<string, string> f)
	{
		return string.Join("&", f.Select((KeyValuePair<string, string> kv) => Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value ?? "")).ToArray());
	}

	private static IEnumerator PostForm(string url, Dictionary<string, string> form, (string, string)? auth, Action<JToken, string> done, Action<long> code = null)
	{
		return Send("POST", url, Form(form), auth, done, code);
	}

	private static IEnumerator Get(string url, (string, string)? auth, Action<JToken, string> done)
	{
		return Send("GET", url, null, auth, done, null);
	}

	private static IEnumerator Send(string method, string url, string form, (string, string)? auth, Action<JToken, string> done, Action<long> code)
	{
		UnityWebRequest req = new UnityWebRequest(url, method);
		try
		{
			if (form != null)
			{
				req.uploadHandler = (UploadHandler)new UploadHandlerRaw(Encoding.UTF8.GetBytes(form));
				req.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
			}
			req.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
			req.SetRequestHeader("Accept", "application/json");
			req.SetRequestHeader("Application-Name", "NomadModManager");
			req.SetRequestHeader("Application-Version", "1.17.7");
			if (auth.HasValue)
			{
				req.SetRequestHeader(auth.Value.Item1, auth.Value.Item2);
			}
			req.timeout = 20;
			yield return req.SendWebRequest();
			code?.Invoke(req.responseCode);
			DownloadHandler downloadHandler = req.downloadHandler;
			string text = ((downloadHandler != null) ? downloadHandler.text : null) ?? "";
			if ((int)req.result != 1)
			{
				string text2 = null;
				try
				{
					JToken val = JToken.Parse(text);
					text2 = ((string)val[(object)"message"]) ?? ((string)val[(object)"error_description"]) ?? ((string)val[(object)"error"]);
				}
				catch
				{
				}
				done(null, text2 ?? req.error);
				yield break;
			}
			try
			{
				done((JToken)((text.Trim().Length != 0) ? ((object)JToken.Parse(text)) : ((object)new JObject())), null);
			}
			catch
			{
				done((JToken)new JObject(), null);
			}
		}
		finally
		{
			((IDisposable)req)?.Dispose();
		}
	}

	private static string Html(string t)
	{
		return (t ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
			.Replace("\"", "&quot;");
	}

	private static string RandomHex(int bytes)
	{
		byte[] array = new byte[bytes];
		using (RNGCryptoServiceProvider rNGCryptoServiceProvider = new RNGCryptoServiceProvider())
		{
			rNGCryptoServiceProvider.GetBytes(array);
		}
		return string.Concat(array.Select((byte x) => x.ToString("x2")).ToArray());
	}

	private static string ReadLine(NetworkStream s)
	{
		StringBuilder stringBuilder = new StringBuilder();
		byte[] array = new byte[1];
		while (stringBuilder.Length < 8192 && s.Read(array, 0, 1) > 0 && array[0] != 10)
		{
			if (array[0] != 13)
			{
				stringBuilder.Append((char)array[0]);
			}
		}
		return stringBuilder.ToString();
	}

	private static Dictionary<string, string> Query(string target)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		int num = target.IndexOf('?');
		if (num < 0)
		{
			return dictionary;
		}
		string[] array = target.Substring(num + 1).Split(new char[1] { '&' });
		foreach (string text in array)
		{
			int num2 = text.IndexOf('=');
			if (num2 > 0)
			{
				dictionary[Uri.UnescapeDataString(text.Substring(0, num2))] = Uri.UnescapeDataString(text.Substring(num2 + 1).Replace('+', ' '));
			}
		}
		return dictionary;
	}

	private static void Reply(NetworkStream s, int status, string text)
	{
		string s2 = "<!doctype html><meta charset=utf-8><title>Nomad Mod Manager</title><body style=\"font-family:sans-serif;background:#1d2024;color:#f3f4f5;padding:40px\"><h2>Nomad Mod Manager</h2><p>" + text + "</p>";
		byte[] bytes = Encoding.UTF8.GetBytes(s2);
		byte[] bytes2 = Encoding.ASCII.GetBytes(string.Format("HTTP/1.1 {0} {1}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {2}\r\nConnection: close\r\n\r\n", status, (status == 200) ? "OK" : "Error", bytes.Length));
		try
		{
			s.Write(bytes2, 0, bytes2.Length);
			s.Write(bytes, 0, bytes.Length);
			s.Flush();
		}
		catch
		{
		}
	}
}
