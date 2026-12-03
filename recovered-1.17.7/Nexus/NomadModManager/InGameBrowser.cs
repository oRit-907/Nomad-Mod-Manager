using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using BepInEx;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;
using AsyncOperation = UnityEngine.AsyncOperation;

namespace NomadModManager;

internal static class InGameBrowser
{
	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass29_0
	{
		public string wanted;

		public string zip;

		public string sha;

		public bool appOnly;

		public string error;

		public bool finished;

		internal bool _003CFetch_003Eb__0(JObject a)
		{
			return (((string)a["name"]) ?? "").Equals(wanted, StringComparison.OrdinalIgnoreCase);
		}

		internal void _003CFetch_003Eb__1()
		{
			try
			{
				if (Community.Sha256(zip) != sha)
				{
					throw new InvalidOperationException("The download doesn't match GitHub's checksum. Try again.");
				}
				if (appOnly)
				{
					using (MiniZip miniZip = new MiniZip(zip))
					{
						foreach (MiniZip.Entry entry in miniZip.Entries)
						{
							string text = entry.Name.Replace('\\', '/').TrimStart(new char[1] { '/' });
							if (text.Length != 0 && !text.EndsWith("/"))
							{
								string text2 = Community.SafeJoin(Dir, text);
								Directory.CreateDirectory(Path.GetDirectoryName(text2));
								string text3 = text2 + ".part";
								using (FileStream to = File.Create(text3))
								{
									miniZip.Extract(entry, to);
								}
								if (File.Exists(text2))
								{
									File.Delete(text2);
								}
								File.Move(text3, text2);
							}
						}
					}
					File.WriteAllText(VersionFile, "1.1.0");
					File.WriteAllText(BaseFile, "cefsharp-152.0.150");
					return;
				}
				string text4 = Dir + ".new";
				if (Directory.Exists(text4))
				{
					Directory.Delete(text4, recursive: true);
				}
				Directory.CreateDirectory(text4);
				using (MiniZip miniZip2 = new MiniZip(zip))
				{
					foreach (MiniZip.Entry entry2 in miniZip2.Entries)
					{
						string text5 = entry2.Name.Replace('\\', '/').TrimStart(new char[1] { '/' });
						if (text5.Length != 0 && !text5.EndsWith("/"))
						{
							string path = Community.SafeJoin(text4, text5);
							Directory.CreateDirectory(Path.GetDirectoryName(path));
							using FileStream to2 = File.Create(path);
							miniZip2.Extract(entry2, to2);
						}
					}
				}
				File.WriteAllText(Path.Combine(text4, "version.txt"), "1.1.0");
				File.WriteAllText(Path.Combine(text4, "base.txt"), "cefsharp-152.0.150");
				if (Directory.Exists(Dir))
				{
					Directory.Delete(Dir, recursive: true);
				}
				Directory.Move(text4, Dir);
			}
			catch (Exception ex)
			{
				error = ex.Message;
			}
			finally
			{
				TryDelete(zip);
				finished = true;
			}
		}
	}

	[CompilerGenerated]
	private sealed class _003CFetch_003Ed__29 : IEnumerator<object>, IDisposable, IEnumerator
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public Action<bool, string> done;

		private _003C_003Ec__DisplayClass29_0 _003C_003E8__1;

		private long _003Csize_003E5__2;

		private UnityWebRequest _003Creq_003E5__3;

		private UnityWebRequestAsyncOperation _003Cop_003E5__4;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CFetch_003Ed__29(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			switch (_003C_003E1__state)
			{
			case -3:
			case 1:
				try
				{
					break;
				}
				finally
				{
					_003C_003Em__Finally1();
				}
			case -4:
			case 2:
				try
				{
					break;
				}
				finally
				{
					_003C_003Em__Finally2();
				}
			case -2:
			case -1:
			case 0:
				break;
			}
		}

		private bool MoveNext()
		{
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Invalid comparison between Unknown and I4
			//IL_0316: Unknown result type (might be due to invalid IL or missing references)
			//IL_031c: Invalid comparison between Unknown and I4
			//IL_025a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0264: Expected O, but got Unknown
			//IL_027e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0288: Expected O, but got Unknown
			//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
			bool result;
			try
			{
				switch (_003C_003E1__state)
				{
				default:
					result = false;
					goto end_IL_0000;
				case 0:
					_003C_003E1__state = -1;
					_003C_003E8__1 = new _003C_003Ec__DisplayClass29_0();
					done(arg1: false, "The Nexus edition of the Mods menu uses your own web browser.");
					result = false;
					goto end_IL_0000;
				case 1:
					_003C_003E1__state = -3;
					if ((int)_003Creq_003E5__3.result != 1)
					{
						Fetched(done, ok: false, "Couldn't reach GitHub (" + _003Creq_003E5__3.error + ").");
						result = false;
						_003C_003Em__Finally1();
					}
					else
					{
						string text = default(string);
						try
						{
							JToken obj = JObject.Parse(_003Creq_003E5__3.downloadHandler.text)["assets"];
							JObject val = ((IEnumerable)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray()))).OfType<JObject>().FirstOrDefault((Func<JObject, bool>)((JObject a) => (((string)a["name"]) ?? "").Equals(_003C_003E8__1.wanted, StringComparison.OrdinalIgnoreCase)));
							if (val != null)
							{
								text = (string)val["browser_download_url"];
								_003Csize_003E5__2 = ((long?)val["size"]).GetValueOrDefault();
								string text2 = ((string)val["digest"]) ?? "";
								if (text2.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
								{
									_003C_003E8__1.sha = text2.Substring(7).ToLowerInvariant();
								}
							}
						}
						catch
						{
						}
						_003C_003Em__Finally1();
						_003Creq_003E5__3 = null;
						if (text != null && text.StartsWith("https://github.com/oRit-907/Nomad-Mod-Manager/releases/download/", StringComparison.OrdinalIgnoreCase) && _003C_003E8__1.sha != null && _003C_003E8__1.sha.Length == 64)
						{
							_003C_003E8__1.zip = Path.Combine(Pending.Dir(Paths.GameRootPath), "browser-download.zip");
							try
							{
								if (File.Exists(_003C_003E8__1.zip))
								{
									File.Delete(_003C_003E8__1.zip);
								}
								Directory.CreateDirectory(Path.GetDirectoryName(_003C_003E8__1.zip));
							}
							catch
							{
							}
							FetchStatus = (_003C_003E8__1.appOnly ? "Updating the browser…" : ("Downloading the browser (one time, about " + _003Csize_003E5__2 / 1048576 + " MB)…"));
							_003Creq_003E5__3 = new UnityWebRequest(text, "GET");
							_003C_003E1__state = -4;
							_003Creq_003E5__3.downloadHandler = (DownloadHandler)new DownloadHandlerFile(_003C_003E8__1.zip, false);
							_003Creq_003E5__3.SetRequestHeader("User-Agent", "NomadModManager/1.17.0");
							_003Cop_003E5__4 = _003Creq_003E5__3.SendWebRequest();
							goto IL_0303;
						}
						Fetched(done, ok: false, "The browser isn't on GitHub yet. Try again later.");
						result = false;
					}
					goto end_IL_0000;
				case 2:
					_003C_003E1__state = -4;
					goto IL_0303;
				case 3:
					{
						_003C_003E1__state = -1;
						break;
					}
					IL_0303:
					if (!((AsyncOperation)_003Cop_003E5__4).isDone)
					{
						FetchProgress = ((_003Csize_003E5__2 > 0) ? (Mathf.Clamp01((float)_003Creq_003E5__3.downloadedBytes / (float)_003Csize_003E5__2) * 0.8f) : 0f);
						_003C_003E2__current = null;
						_003C_003E1__state = 2;
						result = true;
					}
					else
					{
						if ((int)_003Creq_003E5__3.result == 1)
						{
							_003Cop_003E5__4 = null;
							_003C_003Em__Finally2();
							_003Creq_003E5__3 = null;
							FetchStatus = "Checking and unpacking the browser…";
							FetchProgress = 0.85f;
							_003C_003E8__1.error = null;
							_003C_003E8__1.finished = false;
							Thread thread = new Thread((ThreadStart)delegate
							{
								try
								{
									if (Community.Sha256(_003C_003E8__1.zip) != _003C_003E8__1.sha)
									{
										throw new InvalidOperationException("The download doesn't match GitHub's checksum. Try again.");
									}
									if (_003C_003E8__1.appOnly)
									{
										using (MiniZip miniZip = new MiniZip(_003C_003E8__1.zip))
										{
											foreach (MiniZip.Entry entry in miniZip.Entries)
											{
												string text3 = entry.Name.Replace('\\', '/').TrimStart(new char[1] { '/' });
												if (text3.Length != 0 && !text3.EndsWith("/"))
												{
													string text4 = Community.SafeJoin(Dir, text3);
													Directory.CreateDirectory(Path.GetDirectoryName(text4));
													string text5 = text4 + ".part";
													using (FileStream to = File.Create(text5))
													{
														miniZip.Extract(entry, to);
													}
													if (File.Exists(text4))
													{
														File.Delete(text4);
													}
													File.Move(text5, text4);
												}
											}
										}
										File.WriteAllText(VersionFile, "1.1.0");
										File.WriteAllText(BaseFile, "cefsharp-152.0.150");
									}
									else
									{
										string text6 = Dir + ".new";
										if (Directory.Exists(text6))
										{
											Directory.Delete(text6, recursive: true);
										}
										Directory.CreateDirectory(text6);
										using (MiniZip miniZip2 = new MiniZip(_003C_003E8__1.zip))
										{
											foreach (MiniZip.Entry entry2 in miniZip2.Entries)
											{
												string text7 = entry2.Name.Replace('\\', '/').TrimStart(new char[1] { '/' });
												if (text7.Length != 0 && !text7.EndsWith("/"))
												{
													string path = Community.SafeJoin(text6, text7);
													Directory.CreateDirectory(Path.GetDirectoryName(path));
													using FileStream to2 = File.Create(path);
													miniZip2.Extract(entry2, to2);
												}
											}
										}
										File.WriteAllText(Path.Combine(text6, "version.txt"), "1.1.0");
										File.WriteAllText(Path.Combine(text6, "base.txt"), "cefsharp-152.0.150");
										if (Directory.Exists(Dir))
										{
											Directory.Delete(Dir, recursive: true);
										}
										Directory.Move(text6, Dir);
									}
								}
								catch (Exception ex)
								{
									_003C_003E8__1.error = ex.Message;
								}
								finally
								{
									TryDelete(_003C_003E8__1.zip);
									_003C_003E8__1.finished = true;
								}
							});
							thread.IsBackground = true;
							thread.Start();
							break;
						}
						TryDelete(_003C_003E8__1.zip);
						Fetched(done, ok: false, "The download failed (" + _003Creq_003E5__3.error + ").");
						result = false;
						_003C_003Em__Finally2();
					}
					goto end_IL_0000;
				}
				if (!_003C_003E8__1.finished)
				{
					_003C_003E2__current = null;
					_003C_003E1__state = 3;
					result = true;
				}
				else
				{
					if (_003C_003E8__1.error == null)
					{
						FetchProgress = 1f;
						ModManagerPlugin.Log.LogMessage((object)("Downloaded the in-game browser 1.1.0 to " + Dir));
						Fetched(done, ok: true, "The browser is ready.");
						_003C_003E8__1 = null;
						goto IL_0468;
					}
					Fetched(done, ok: false, "Couldn't set up the browser: " + _003C_003E8__1.error);
					result = false;
				}
				end_IL_0000:;
			}
			catch
			{
				//try-fault
				((IDisposable)this).Dispose();
				throw;
			}
			goto IL_0470;
			IL_0468:
			((IDisposable)this).Dispose();
			result = true;
			goto IL_0470;
			IL_0470:
			return result;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void _003C_003Em__Finally1()
		{
			_003C_003E1__state = -1;
			if (_003Creq_003E5__3 != null)
			{
				((IDisposable)_003Creq_003E5__3).Dispose();
			}
		}

		private void _003C_003Em__Finally2()
		{
			_003C_003E1__state = -1;
			if (_003Creq_003E5__3 != null)
			{
				((IDisposable)_003Creq_003E5__3).Dispose();
			}
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	public const string BrowserVersion = "1.1.0";

	public const string BrowserBase = "cefsharp-152.0.150";

	private const string ReleaseApi = "https://api.github.com/repos/oRit-907/Nomad-Mod-Manager/releases/tags/browser-v1.1.0";

	private static Process _proc;

	private static TcpListener _listener;

	private static TcpClient _client;

	private static NetworkStream _net;

	private static Thread _reader;

	private static string _token = "";

	private static readonly object Lock = new object();

	private static byte[] _pixels;

	private static int _pw;

	private static int _ph;

	private static bool _newPicture;

	private static bool _wholePicture;

	private static int _bandLow = int.MaxValue;

	private static int _bandHigh;

	private static readonly Dictionary<int, Texture2D> Strips = new Dictionary<int, Texture2D>();

	private static readonly Dictionary<int, byte[]> StripBytes = new Dictionary<int, byte[]>();

	private static bool _noCopyTexture;

	private static bool _checkedCopy;

	private static int _gen;

	private static bool _wanted;

	private static int _lastW = 1280;

	private static int _lastH = 720;

	private static readonly List<float> Restarts = new List<float>();

	private static readonly List<string> Events = new List<string>();

	public static string Url = "";

	public static string Title = "";

	public static bool Loading;

	public static bool CanBack;

	public static bool CanForward;

	public static string Account = "";

	public static string Dir => Path.Combine(Pending.Dir(Paths.GameRootPath), "browser");

	public static string Exe => Path.Combine(Dir, "NomadBrowser.exe");

	private static string VersionFile => Path.Combine(Dir, "version.txt");

	private static string BaseFile => Path.Combine(Dir, "base.txt");

	public static bool HasBase
	{
		get
		{
			try
			{
				if (!File.Exists(Exe) || !File.Exists(Path.Combine(Dir, "libcef.dll")))
				{
					return false;
				}
				if (File.Exists(BaseFile))
				{
					return File.ReadAllText(BaseFile).Trim() == "cefsharp-152.0.150";
				}
				return File.Exists(VersionFile) && File.ReadAllText(VersionFile).Trim() == "1.0.0";
			}
			catch
			{
				return false;
			}
		}
	}

	private static string DataDir => Path.Combine(Pending.Dir(Paths.GameRootPath), "browser-data");

	public static bool Installed
	{
		get
		{
			try
			{
				return File.Exists(Exe) && File.Exists(VersionFile) && File.ReadAllText(VersionFile).Trim() == "1.1.0";
			}
			catch
			{
				return false;
			}
		}
	}

	public static bool Fetching { get; private set; }

	public static float FetchProgress { get; private set; }

	public static string FetchStatus { get; private set; } = "";

	public static bool Restarting { get; private set; }

	public static bool Running
	{
		get
		{
			if (_proc != null)
			{
				return !_proc.HasExited;
			}
			return false;
		}
	}

	public static bool Connected => _net != null;

	public static Texture2D Texture { get; private set; }

	public static bool StartNeedsDownload { get; private set; }

	public static IEnumerator Fetch(Action<bool, string> done)
	{
		done(arg1: false, "The Nexus edition of the Mods menu uses your own web browser.");
		yield break;
	}

	private static void Fetched(Action<bool, string> done, bool ok, string msg)
	{
		Fetching = false;
		FetchStatus = (ok ? "" : msg);
		if (!ok)
		{
			ModManagerPlugin.Log.LogWarning((object)("In-game browser: " + msg));
		}
		try
		{
			done?.Invoke(ok, msg);
		}
		catch
		{
		}
	}

	private static void TryDelete(string f)
	{
		try
		{
			if (File.Exists(f))
			{
				File.Delete(f);
			}
		}
		catch
		{
		}
	}

	public static bool Open(string url, int width, int height, out string error)
	{
		Restarts.Clear();
		return Start(url, width, height, out error);
	}

	private static bool Start(string url, int width, int height, out string error)
	{
		error = null;
		StartNeedsDownload = false;
		_wanted = true;
		_lastW = width;
		_lastH = height;
		if (Running && Connected)
		{
			Send("nav " + url);
			return true;
		}
		Stop();
		if (!Installed)
		{
			error = "The browser isn't downloaded yet.";
			return false;
		}
		try
		{
			_listener = new TcpListener(IPAddress.Loopback, 0);
			_listener.Start();
			int port = ((IPEndPoint)_listener.Server.LocalEndPoint).Port;
			RNGCryptoServiceProvider rNGCryptoServiceProvider = new RNGCryptoServiceProvider();
			byte[] array = new byte[16];
			rNGCryptoServiceProvider.GetBytes(array);
			_token = string.Concat(array.Select((byte b) => b.ToString("x2")).ToArray());
			Directory.CreateDirectory(DataDir);
			int id;
			using (Process process = Process.GetCurrentProcess())
			{
				id = process.Id;
			}
			string arguments = string.Format("--port {0} --token {1} --data \"{2}\" --url \"{3}\" --size {4} {5} --parent {6}", port, _token, DataDir, url.Replace("\"", "%22"), width, height, id);
			_proc = Process.Start(new ProcessStartInfo(Exe, arguments)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				WorkingDirectory = Dir
			});
			Url = url;
			Title = "";
			Loading = true;
			int gen;
			lock (Lock)
			{
				gen = ++_gen;
			}
			_reader = new Thread((ThreadStart)delegate
			{
				Read(gen);
			})
			{
				IsBackground = true,
				Name = "NomadBrowser"
			};
			_reader.Start();
			return true;
		}
		catch (Exception ex)
		{
			error = StartError(ex, out var downloadAgain);
			StartNeedsDownload = downloadAgain;
			ModManagerPlugin.Log.LogWarning((object)("In-game browser didn't start: " + error + "\n" + ex.Message));
			Stop();
			return false;
		}
	}

	public static void DownloadAgain()
	{
		StartNeedsDownload = false;
		try
		{
			if (File.Exists(VersionFile))
			{
				File.Delete(VersionFile);
			}
		}
		catch
		{
		}
	}

	internal static string StartError(Exception e, out bool downloadAgain)
	{
		downloadAgain = false;
		int code = 0;
		try
		{
			if (e is Win32Exception ex)
			{
				code = ex.NativeErrorCode;
			}
		}
		catch
		{
		}
		string text = e?.Message ?? "";
		int num = text.LastIndexOf("Native error=", StringComparison.OrdinalIgnoreCase);
		text = ((num >= 0) ? text.Substring(num + 13).Trim() : ((text.Length > 160) ? "" : text.Trim()));
		long exeSize = -1L;
		try
		{
			if (File.Exists(Exe))
			{
				exeSize = new FileInfo(Exe).Length;
			}
		}
		catch
		{
		}
		return StartReason(code, text, exeSize, out downloadAgain);
	}

	internal static string StartReason(int code, string said, long exeSize, out bool downloadAgain)
	{
		downloadAgain = false;
		if (exeSize < 0 || code == 2 || code == 3 || code == 226)
		{
			downloadAgain = true;
			return "its file NomadBrowser.exe is gone. An antivirus may have removed it. Press Download it again; if it disappears again, allow NomadBrowser.exe in your antivirus.";
		}
		if (exeSize >= 4096)
		{
			switch (code)
			{
			case 11:
			case 193:
			case 216:
				break;
			case 225:
			case 1260:
			case 4551:
				return "Windows Security or your antivirus blocked NomadBrowser.exe. Allow NomadBrowser.exe in your antivirus (Windows Security › Virus & threat protection › Protection history), then press Try again.";
			case 5:
				return "Windows refused to run NomadBrowser.exe (access denied). That is usually an antivirus or Windows Security blocking it. Allow NomadBrowser.exe in your antivirus (Windows Security › Virus & threat protection › Protection history), then press Try again.";
			case 740:
				return "NomadBrowser.exe is set to need administrator rights. Take \"Run as administrator\" off it (right-click › Properties › Compatibility), then press Try again.";
			case 126:
			case 14001:
				return "a part of Windows that NomadBrowser.exe needs is missing (the Microsoft Visual C++ runtime). Install \"Microsoft Visual C++ Redistributable (x64)\" from Microsoft, then press Try again.";
			default:
				return "Windows wouldn't run NomadBrowser.exe" + ((code != 0) ? (" (error " + code + ")") : "") + ((said.Length > 0) ? (": " + said.TrimEnd(new char[1] { '.' }) + ".") : ".") + " An antivirus blocking it is the usual cause.";
			}
		}
		downloadAgain = true;
		return "its file NomadBrowser.exe is damaged. Press Download it again.";
	}

	public static void Close()
	{
		_wanted = false;
		Restarting = false;
		Stop();
	}

	private static void Stop()
	{
		try
		{
			Send("quit");
		}
		catch
		{
		}
		try
		{
			_net?.Close();
		}
		catch
		{
		}
		try
		{
			_client?.Close();
		}
		catch
		{
		}
		try
		{
			_listener?.Stop();
		}
		catch
		{
		}
		Process p = _proc;
		_net = null;
		_client = null;
		_listener = null;
		_proc = null;
		if (p != null)
		{
			Thread thread = new Thread((ThreadStart)delegate
			{
				try
				{
					if (!p.WaitForExit(3000))
					{
						p.Kill();
					}
				}
				catch
				{
				}
			});
			thread.IsBackground = true;
			thread.Start();
		}
		lock (Lock)
		{
			_gen++;
			_pixels = null;
			_newPicture = false;
			_wholePicture = false;
			_bandLow = int.MaxValue;
			_bandHigh = 0;
			Events.Clear();
		}
	}

	public static void Resize(int width, int height)
	{
		_lastW = width;
		_lastH = height;
		Send($"size {width} {height}");
	}

	public static void Send(string line)
	{
		NetworkStream net = _net;
		if (net == null)
		{
			return;
		}
		byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
		try
		{
			lock (net)
			{
				net.Write(bytes, 0, bytes.Length);
			}
		}
		catch
		{
		}
	}

	private static void Read(int gen)
	{
		try
		{
			TcpListener listener = _listener;
			DateTime utcNow = DateTime.UtcNow;
			while (!listener.Server.Poll(50000, SelectMode.SelectRead))
			{
				if ((DateTime.UtcNow - utcNow).TotalSeconds > 30.0 || _proc == null || _proc.HasExited)
				{
					throw new IOException("The browser didn't start.");
				}
			}
			TcpClient tcpClient = listener.AcceptTcpClient();
			listener.Stop();
			tcpClient.NoDelay = true;
			tcpClient.Client.ReceiveBufferSize = 8388608;
			NetworkStream stream = tcpClient.GetStream();
			if (ReadLine(stream) != "hello " + _token)
			{
				tcpClient.Close();
				throw new IOException("Something else connected to the browser's port.");
			}
			lock (Lock)
			{
				if (gen != _gen)
				{
					tcpClient.Close();
					return;
				}
				_client = tcpClient;
				_net = stream;
			}
			byte[] array = new byte[5];
			while (true)
			{
				ReadAll(stream, array, 5);
				int num = BitConverter.ToInt32(array, 1);
				if (num < 0 || num > 67108864)
				{
					break;
				}
				byte[] array2 = new byte[num];
				ReadAll(stream, array2, num);
				if (array[0] == 1 && num >= 8)
				{
					int num2 = BitConverter.ToInt32(array2, 0);
					int num3 = BitConverter.ToInt32(array2, 4);
					if (num2 <= 0 || num3 <= 0 || (long)num2 * (long)num3 * 4 + 8 != num)
					{
						continue;
					}
					byte[] array3 = new byte[num2 * num3 * 4];
					int num4 = num2 * 4;
					for (int i = 0; i < num3; i++)
					{
						Buffer.BlockCopy(array2, 8 + i * num4, array3, (num3 - 1 - i) * num4, num4);
					}
					lock (Lock)
					{
						if (gen != _gen)
						{
							return;
						}
						_pixels = array3;
						_pw = num2;
						_ph = num3;
						_newPicture = true;
						_wholePicture = true;
					}
				}
				else if (array[0] == 3 && num >= 16)
				{
					int num5 = BitConverter.ToInt32(array2, 0);
					int num6 = BitConverter.ToInt32(array2, 4);
					int num7 = BitConverter.ToInt32(array2, 8);
					int num8 = BitConverter.ToInt32(array2, 12);
					int num9 = num5 * 4;
					if (num5 <= 0 || num6 <= 0 || num7 < 0 || num8 <= 0 || num7 + num8 > num6 || (long)num8 * (long)num9 + 16 != num)
					{
						continue;
					}
					lock (Lock)
					{
						if (gen != _gen)
						{
							return;
						}
						if (_pixels != null && _pw == num5 && _ph == num6)
						{
							for (int j = 0; j < num8; j++)
							{
								Buffer.BlockCopy(array2, 16 + j * num9, _pixels, (num6 - 1 - (num7 + j)) * num9, num9);
							}
							_bandLow = Math.Min(_bandLow, num6 - (num7 + num8));
							_bandHigh = Math.Max(_bandHigh, num6 - num7);
							_newPicture = true;
						}
					}
				}
				else
				{
					if (array[0] != 2)
					{
						continue;
					}
					lock (Lock)
					{
						if (gen != _gen)
						{
							return;
						}
						Events.Add(Encoding.UTF8.GetString(array2));
					}
				}
			}
			throw new IOException("Bad message from the browser.");
		}
		catch (Exception ex)
		{
			lock (Lock)
			{
				if (gen == _gen)
				{
					Events.Add("closed " + ex.Message);
				}
			}
		}
	}

	private static string ReadLine(NetworkStream s)
	{
		StringBuilder stringBuilder = new StringBuilder();
		byte[] array = new byte[1];
		while (stringBuilder.Length < 200 && s.Read(array, 0, 1) > 0 && array[0] != 10)
		{
			stringBuilder.Append((char)array[0]);
		}
		return stringBuilder.ToString();
	}

	private static void ReadAll(NetworkStream s, byte[] buf, int count)
	{
		int num;
		for (int i = 0; i < count; i += num)
		{
			num = s.Read(buf, i, count - i);
			if (num <= 0)
			{
				throw new IOException("The browser closed.");
			}
		}
	}

	public static List<string> Pump()
	{
		List<string> list = new List<string>();
		lock (Lock)
		{
			if (_newPicture)
			{
				Upload();
			}
			list.AddRange(Events);
			Events.Clear();
		}
		for (int i = 0; i < list.Count; i++)
		{
			string text = list[i];
			if (text.StartsWith("closed ") && _wanted)
			{
				float now = Time.unscaledTime;
				Restarts.RemoveAll((float t) => now - t > 120f);
				if (Restarts.Count < 3)
				{
					Restarts.Add(now);
					ModManagerPlugin.Log.LogWarning((object)("In-game browser stopped (" + text.Substring(7) + "); starting it again on " + Url));
					Restarting = true;
					if (Start((Url.Length > 0) ? Url : "https://www.nexusmods.com/games/nomaddrive/mods", _lastW, _lastH, out var error))
					{
						list.RemoveAt(i--);
						continue;
					}
					string text2 = (list[i] = "closed " + error);
					text = text2;
				}
				Restarting = false;
			}
			if (text == "ready")
			{
				Restarting = false;
			}
		}
		foreach (string item in list)
		{
			if (item.StartsWith("url "))
			{
				Url = item.Substring(4);
			}
			else if (item.StartsWith("title "))
			{
				Title = item.Substring(6);
			}
			else if (item.StartsWith("state "))
			{
				string[] array = item.Split(new char[1] { ' ' });
				Loading = array.Length > 1 && array[1] == "1";
				CanBack = array.Length > 2 && array[2] == "1";
				CanForward = array.Length > 3 && array[3] == "1";
			}
			else if (item.StartsWith("log "))
			{
				ModManagerPlugin.Log.LogInfo((object)("Browser: " + item.Substring(4)));
			}
			else if (item.StartsWith("account "))
			{
				Account = item.Substring(8).Trim();
			}
		}
		return list;
	}

	private static void Upload()
	{
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Expected O, but got Unknown
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Expected O, but got Unknown
		//IL_0129: Expected O, but got Unknown
		int pw = _pw;
		int ph = _ph;
		int num = pw * 4;
		if (_pixels == null || pw <= 0 || ph <= 0)
		{
			return;
		}
		if (!_checkedCopy)
		{
			_checkedCopy = true;
			try
			{
				if (((int)SystemInfo.copyTextureSupport & 1) == 0)
				{
					_noCopyTexture = true;
				}
			}
			catch
			{
				_noCopyTexture = true;
			}
		}
		bool flag = _wholePicture || (Object)(object)Texture == (Object)null || ((Texture)Texture).width != pw || ((Texture)Texture).height != ph || _noCopyTexture;
		int num2 = Math.Max(0, _bandLow);
		int num3 = Math.Min(ph, _bandHigh) - num2;
		if (!flag && num3 <= 0)
		{
			_newPicture = false;
			return;
		}
		if (!flag && num3 > ph * 6 / 10)
		{
			flag = true;
		}
		if (!flag)
		{
			int num4;
			for (num4 = 16; num4 < num3; num4 *= 2)
			{
			}
			if (num4 > ph)
			{
				num4 = ph;
			}
			try
			{
				if (!Strips.TryGetValue(num4, out var value) || (Object)(object)value == (Object)null || ((Texture)value).width != pw)
				{
					if ((Object)(object)value != (Object)null)
					{
						Object.Destroy((Object)(object)value);
					}
					Dictionary<int, Texture2D> strips = Strips;
					int key = num4;
					Texture2D val = new Texture2D(pw, num4, (TextureFormat)14, false);
					Texture2D val2 = val;
					strips[key] = val;
					value = val2;
					StripBytes[num4] = new byte[num * num4];
				}
				byte[] array = StripBytes[num4];
				Buffer.BlockCopy(_pixels, num2 * num, array, 0, num3 * num);
				value.LoadRawTextureData(array);
				value.Apply(false);
				Graphics.CopyTexture((Texture)(object)value, 0, 0, 0, 0, pw, num3, (Texture)(object)Texture, 0, 0, 0, num2);
			}
			catch (Exception ex)
			{
				_noCopyTexture = true;
				flag = true;
				ModManagerPlugin.Log.LogInfo((object)("In-game browser: uploading whole pictures (" + ex.Message + ")"));
			}
		}
		if (flag)
		{
			if ((Object)(object)Texture == (Object)null || ((Texture)Texture).width != pw || ((Texture)Texture).height != ph)
			{
				if ((Object)(object)Texture != (Object)null)
				{
					Object.Destroy((Object)(object)Texture);
				}
				Texture = new Texture2D(pw, ph, (TextureFormat)14, false)
				{
					filterMode = (FilterMode)1,
					wrapMode = (TextureWrapMode)1
				};
				foreach (Texture2D value2 in Strips.Values)
				{
					if ((Object)(object)value2 != (Object)null)
					{
						Object.Destroy((Object)(object)value2);
					}
				}
				Strips.Clear();
				StripBytes.Clear();
			}
			Texture.LoadRawTextureData(_pixels);
			Texture.Apply(false);
		}
		_newPicture = false;
		_wholePicture = false;
		_bandLow = int.MaxValue;
		_bandHigh = 0;
	}

	public static int ModIdOf(string url)
	{
		string text = (url ?? "").ToLowerInvariant();
		if (text.IndexOf("nexusmods.com/", StringComparison.Ordinal) < 0)
		{
			return 0;
		}
		string text2 = "/nomaddrive/mods/";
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

	public static int FileIdOf(string url)
	{
		string text = (url ?? "").ToLowerInvariant();
		int num = text.IndexOf("file_id=", StringComparison.Ordinal);
		if (num < 0)
		{
			return 0;
		}
		num += "file_id=".Length;
		int num2 = 0;
		while (num < text.Length && text[num] >= '0' && text[num] <= '9' && num2 < 100000000)
		{
			num2 = num2 * 10 + (text[num++] - 48);
		}
		return num2;
	}
}
