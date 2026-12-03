using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using BepInEx;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class AppFetcher
{
	public const string Repo = "oRit-907/Nomad-Mod-Manager";

	public const string Site = "https://www.nomaddrivemods.online";

	public const string ReleasesPage = "https://www.nomaddrivemods.online/downloader";

	private const string Api = "https://www.nomaddrivemods.online/index.php?p=app&app=downloader";

	public static bool Busy { get; private set; }

	public static float Progress { get; private set; }

	public static string Status { get; private set; } = "";

	public static long Size { get; private set; }

	public static string InstallDir => Path.Combine(Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Paths.GameRootPath, "Programs"), "Nomad Mod Downloader");

	public static void Start(MonoBehaviour host, Action<bool, string> done)
	{
		done(arg1: false, "The Nexus edition of the Mods menu doesn't download programs.");
	}

	private static IEnumerator Run(Action<bool, string> done)
	{
		Busy = true;
		Progress = 0f;
		Status = "Finding the latest version…";
		string url = null;
		string version = null;
		string sha = null;
		long size = 0L;
		UnityWebRequest req = UnityWebRequest.Get("https://www.nomaddrivemods.online/index.php?p=app&app=downloader");
		try
		{
			req.SetRequestHeader("Accept", "application/json");
			req.SetRequestHeader("User-Agent", "NomadModManager/1.17.0");
			req.timeout = 30;
			yield return req.SendWebRequest();
			if ((int)req.result != 1)
			{
				Finish(done, ok: false, "Couldn't reach nomaddrivemods.online (" + req.error + ").");
				yield break;
			}
			try
			{
				JObject val = JObject.Parse(req.downloadHandler.text);
				version = (string)val["version"];
				JToken obj = val["files"];
				JToken obj2 = ((obj != null) ? obj[(object)"exe"] : null);
				JObject val2 = (JObject)(object)((obj2 is JObject) ? obj2 : null);
				if (val2 != null)
				{
					url = (string)val2["url"];
					size = ((long?)val2["size"]).GetValueOrDefault();
					sha = (((string)val2["sha256"]) ?? "").ToLowerInvariant();
				}
			}
			catch
			{
			}
		}
		finally
		{
			((IDisposable)req)?.Dispose();
		}
		if (string.IsNullOrEmpty(url) || !url.StartsWith("https://www.nomaddrivemods.online/", StringComparison.OrdinalIgnoreCase) || sha == null || sha.Length != 64)
		{
			Finish(done, ok: false, "The website has no Nomad Mod Downloader download right now.");
			yield break;
		}
		Size = size;
		string temp = Path.Combine(Path.GetTempPath(), "NomadModDownloader-" + version + ".exe");
		try
		{
			if (File.Exists(temp))
			{
				File.Delete(temp);
			}
		}
		catch
		{
		}
		Status = "Downloading Nomad Mod Downloader " + version + "…";
		req = new UnityWebRequest(url, "GET");
		try
		{
			req.downloadHandler = (DownloadHandler)new DownloadHandlerFile(temp, false);
			req.SetRequestHeader("User-Agent", "NomadModManager/1.17.0");
			UnityWebRequestAsyncOperation op = req.SendWebRequest();
			while (!((AsyncOperation)op).isDone)
			{
				Progress = ((size > 0) ? Mathf.Clamp01((float)req.downloadedBytes / (float)size) : 0f);
				yield return null;
			}
			if ((int)req.result != 1)
			{
				try
				{
					if (File.Exists(temp))
					{
						File.Delete(temp);
					}
				}
				catch
				{
				}
				Finish(done, ok: false, "Download failed (" + req.error + ").");
				yield break;
			}
		}
		finally
		{
			((IDisposable)req)?.Dispose();
		}
		try
		{
			string text;
			using (FileStream inputStream = File.OpenRead(temp))
			{
				using SHA256 sHA = SHA256.Create();
				text = BitConverter.ToString(sHA.ComputeHash(inputStream)).Replace("-", "").ToLowerInvariant();
			}
			if (text != sha)
			{
				File.Delete(temp);
				Finish(done, ok: false, "The download didn't match its checksum, so it wasn't used. Try again.");
				yield break;
			}
		}
		catch (Exception ex)
		{
			Finish(done, ok: false, "Couldn't check the download: " + ex.Message);
			yield break;
		}
		Status = "Setting up Nomad Mod Downloader " + version + "…";
		string text2 = Path.Combine(InstallDir, "NomadModDownloader.exe");
		try
		{
			Directory.CreateDirectory(InstallDir);
			if (File.Exists(text2))
			{
				File.Delete(text2);
			}
			File.Move(temp, text2);
		}
		catch (Exception ex2)
		{
			try
			{
				if (File.Exists(temp))
				{
					File.Delete(temp);
				}
			}
			catch
			{
			}
			Finish(done, ok: false, "Couldn't put the app in " + InstallDir + ": " + ex2.Message);
			yield break;
		}
		try
		{
			Downloader.Register(text2);
		}
		catch
		{
		}
		ModManagerPlugin.Log.LogMessage((object)("Installed Nomad Mod Downloader " + version + " from nomaddrivemods.online to " + text2));
		Progress = 1f;
		Finish(done, Downloader.ShowCheck(), "Nomad Mod Downloader " + version + " is in " + InstallDir + ". Its Check BepInEx page is open.");
	}

	private static void Finish(Action<bool, string> done, bool ok, string message)
	{
		Busy = false;
		Status = message;
		if (!ok)
		{
			ModManagerPlugin.Log.LogWarning((object)("Getting Nomad Mod Downloader: " + message));
		}
		try
		{
			done?.Invoke(ok, message);
		}
		catch
		{
		}
	}
}
