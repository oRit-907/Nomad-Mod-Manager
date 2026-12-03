using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class DiscordPresence
{
	public const string BuiltInAppId = "1574333064459583528";

	private static Thread _thread;

	private static volatile bool _stop;

	private static volatile string _want;

	private static string _appId = "";

	private static readonly long StartedAt = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

	private static float _nextBuild;

	private const int OpHandshake = 0;

	private const int OpFrame = 1;

	private const int OpClose = 2;

	private const int OpPing = 3;

	private const int OpPong = 4;

	public static string Status { get; private set; } = "Off";

	public static bool Connected { get; private set; }

	private static ModManagerPlugin P => ModManagerPlugin.I;

	public static string AppId
	{
		get
		{
			string text = P?.DiscordAppId?.Value?.Trim() ?? "";
			if (text.Length <= 0)
			{
				return "1574333064459583528";
			}
			return text;
		}
	}

	public static void Tick(ModCatalog cat)
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Invalid comparison between Unknown and I4
		if (Time.realtimeSinceStartup < _nextBuild)
		{
			return;
		}
		_nextBuild = Time.realtimeSinceStartup + 5f;
		bool flag = P?.DiscordOn != null && P.DiscordOn.Value && (int)Application.platform == 2;
		string appId = AppId;
		if (!flag || appId.Length == 0 || !appId.All(char.IsDigit))
		{
			Status = ((!flag) ? "Off" : "Needs the Discord application id (Settings › Discord › ApplicationId)");
			if (_thread != null)
			{
				Shutdown();
			}
			return;
		}
		if (_thread != null && appId != _appId)
		{
			Shutdown();
		}
		_want = Build(cat);
		if (_thread == null)
		{
			_appId = appId;
			_stop = false;
			_thread = new Thread(Run)
			{
				IsBackground = true,
				Name = "NomadModManager Discord"
			};
			_thread.Start();
		}
	}

	private static string Build(ModCatalog cat)
	{
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Expected O, but got Unknown
		//IL_0117: Expected O, but got Unknown
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Expected O, but got Unknown
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0209: Expected O, but got Unknown
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Expected O, but got Unknown
		int num = 0;
		try
		{
			num = cat.Mods.Count((ModEntry m) => !m.IsSelf && !m.IsLoader && (m.State == ModState.Running || m.State == ModState.StartedNow));
		}
		catch
		{
		}
		bool flag = (Object)(object)P != (Object)null && P.AtMainMenu;
		string text;
		if (P.DiscordShowGame.Value && LobbyMods.InLobby)
		{
			int num2 = Math.Max(0, LobbyMods.Players.Count - 1);
			text = (LobbyMods.IsHost ? "Hosting a game" : "In a multiplayer game") + ((num2 > 0) ? $" · {num2 + 1} players" : "");
		}
		else
		{
			text = (flag ? "At the main menu" : (P.DiscordShowGame.Value ? "On the road" : "Playing"));
		}
		JObject val = new JObject
		{
			["state"] = (JToken)(text),
			["timestamps"] = (JToken)new JObject { ["start"] = (JToken)(StartedAt) }
		};
		if (P.DiscordShowMods.Value)
		{
			val["details"] = (JToken)((num == 1) ? "Playing with 1 mod" : $"Playing with {num} mods");
		}
		string text2 = (P.DiscordImage?.Value ?? "").Trim();
		if (text2.Length > 0)
		{
			val["assets"] = (JToken)new JObject
			{
				["large_image"] = (JToken)(text2),
				["large_text"] = (JToken)("Nomad Drive, modded with Nomad Mod Manager")
			};
		}
		if (P.DiscordButtons.Value)
		{
			string text3 = "https://www.nexusmods.com/nomaddrive";
			val["buttons"] = (JToken)new JArray((object)new JObject
			{
				["label"] = (JToken)("Get the mods"),
				["url"] = (JToken)(text3)
			});
		}
		return ((JToken)val).ToString((Formatting)0, Array.Empty<JsonConverter>());
	}

	public static void Shutdown()
	{
		_stop = true;
		Thread thread = _thread;
		_thread = null;
		try
		{
			thread?.Join(1500);
		}
		catch
		{
		}
		Connected = false;
	}

	private static void Run()
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		FileStream pipe = null;
		string text = null;
		bool flag = false;
		DateTime dateTime = DateTime.MinValue;
		while (!_stop)
		{
			try
			{
				if (pipe != null)
				{
					goto IL_0106;
				}
				pipe = Open();
				if (pipe == null)
				{
					Status = "Waiting for the Discord app";
					Connected = false;
					Sleep(20000);
					continue;
				}
				Write(pipe, 0, ((JToken)new JObject
				{
					["v"] = (JToken)(1),
					["client_id"] = (JToken)(_appId)
				}).ToString((Formatting)0, Array.Empty<JsonConverter>()));
				var (num, text2) = Read(pipe);
				if (num != 1 || !text2.Contains("\"READY\""))
				{
					Status = "Discord didn't accept the application id";
					if (!flag)
					{
						flag = true;
						ModManagerPlugin.Log.LogWarning((object)("Discord: " + Clip(text2)));
					}
					Close(ref pipe);
					Sleep(60000);
					continue;
				}
				Connected = true;
				Status = "Showing on Discord";
				text = null;
				ModManagerPlugin.Log.LogInfo((object)"Discord: connected, showing the game on your profile.");
				goto IL_0106;
				IL_0106:
				string text3 = _want ?? "";
				if (text3 != text || DateTime.UtcNow > dateTime)
				{
					Send(pipe, (text3.Length > 0) ? JObject.Parse(text3) : null);
					text = text3;
					dateTime = DateTime.UtcNow.AddMinutes(5.0);
				}
				Sleep(1000);
			}
			catch (Exception ex)
			{
				if (Connected)
				{
					ModManagerPlugin.Log.LogInfo((object)("Discord: the connection ended (" + ex.Message + "); trying again soon."));
				}
				Connected = false;
				Status = "Waiting for the Discord app";
				Close(ref pipe);
				Sleep(20000);
			}
		}
		if (pipe != null)
		{
			try
			{
				Send(pipe, null);
				Write(pipe, 2, "{}");
			}
			catch
			{
			}
			Close(ref pipe);
		}
		Status = "Off";
	}

	private static void Send(FileStream pipe, JObject activity)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected O, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Expected O, but got Unknown
		JObject val = new JObject
		{
			["cmd"] = (JToken)("SET_ACTIVITY"),
			["args"] = (JToken)new JObject
			{
				["pid"] = (JToken)(Pid()),
				["activity"] = (JToken)(((object)activity) ?? ((object)JValue.CreateNull()))
			},
			["nonce"] = (JToken)(Guid.NewGuid().ToString())
		};
		Write(pipe, 1, ((JToken)val).ToString((Formatting)0, Array.Empty<JsonConverter>()));
		for (int i = 0; i < 3; i++)
		{
			var (num, text) = Read(pipe);
			switch (num)
			{
			case 3:
				break;
			case 2:
				throw new IOException("Discord closed the connection: " + Clip(text));
			default:
				if (text.Contains("\"evt\":\"ERROR\""))
				{
					ModManagerPlugin.Log.LogWarning((object)("Discord: " + Clip(text)));
				}
				return;
			}
			Write(pipe, 4, text);
		}
	}

	private static int Pid()
	{
		try
		{
			return Process.GetCurrentProcess().Id;
		}
		catch
		{
			return 0;
		}
	}

	private static void Sleep(int ms)
	{
		for (int i = 0; i < ms; i += 250)
		{
			if (_stop)
			{
				break;
			}
			Thread.Sleep(250);
		}
	}

	private static string Clip(string s)
	{
		if (s != null)
		{
			if (s.Length <= 300)
			{
				return s;
			}
			return s.Substring(0, 300) + "…";
		}
		return "";
	}

	private static void Close(ref FileStream pipe)
	{
		try
		{
			pipe?.Dispose();
		}
		catch
		{
		}
		pipe = null;
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);

	private static FileStream Open()
	{
		for (int i = 0; i < 10; i++)
		{
			SafeFileHandle safeFileHandle;
			try
			{
				safeFileHandle = CreateFileW("\\\\.\\pipe\\discord-ipc-" + i, 3221225472u, 0u, IntPtr.Zero, 3u, 0u, IntPtr.Zero);
			}
			catch (Exception ex)
			{
				ModManagerPlugin.Log.LogWarning((object)("Discord: can't open Discord's pipe here (" + ex.Message + ")."));
				_stop = true;
				return null;
			}
			if (safeFileHandle == null || safeFileHandle.IsInvalid)
			{
				safeFileHandle?.Dispose();
				continue;
			}
			return new FileStream(safeFileHandle, FileAccess.ReadWrite, 4096, isAsync: false);
		}
		return null;
	}

	private static void Write(FileStream pipe, int op, string json)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(json ?? "");
		byte[] array = new byte[8 + bytes.Length];
		BitConverter.GetBytes(op).CopyTo(array, 0);
		BitConverter.GetBytes(bytes.Length).CopyTo(array, 4);
		bytes.CopyTo(array, 8);
		pipe.Write(array, 0, array.Length);
		pipe.Flush();
	}

	private static (int Op, string Body) Read(FileStream pipe)
	{
		byte[] value = ReadExactly(pipe, 8);
		int item = BitConverter.ToInt32(value, 0);
		int num = BitConverter.ToInt32(value, 4);
		if (num < 0 || num > 1048576)
		{
			throw new IOException("Discord sent a frame that doesn't make sense.");
		}
		return (Op: item, Body: Encoding.UTF8.GetString(ReadExactly(pipe, num)));
	}

	private static byte[] ReadExactly(FileStream pipe, int n)
	{
		byte[] array = new byte[n];
		int num;
		for (int i = 0; i < n; i += num)
		{
			num = pipe.Read(array, i, n - i);
			if (num <= 0)
			{
				throw new IOException("Discord closed the connection.");
			}
		}
		return array;
	}
}
