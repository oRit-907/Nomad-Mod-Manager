using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading.Tasks;
using BepInEx;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class Community
{
	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass12_0
	{
		public JObject json;

		internal void _003CCheck_003Eb__2(JObject j)
		{
			json = j;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass24_0
	{
		public int versionId;

		public bool sub;

		internal bool _003CInstall_003Eb__1(SiteVersion x)
		{
			return x.Id == versionId;
		}
	}

	[CompilerGenerated]
	private sealed class _003C_003Ec__DisplayClass24_1
	{
		public SiteDetails d;

		public string err;

		public SiteVersion v;

		public string tmp;

		public string ext;

		public _003C_003Ec__DisplayClass24_0 CS_0024_003C_003E8__locals1;

		internal void _003CInstall_003Eb__0(SiteDetails x, string e)
		{
			d = x;
			err = e;
		}

		internal bool _003CInstall_003Eb__2()
		{
			if (v.Sha256.Length == 64 && Sha256(tmp) != v.Sha256)
			{
				throw new InvalidOperationException("The download doesn't match the file on the site (it may have been cut off). Try again.");
			}
			return InstallFile(tmp, ext, d, v, CS_0024_003C_003E8__locals1.sub);
		}
	}

	[CompilerGenerated]
	private sealed class _003CGetJson_003Ed__9 : IEnumerator<object>, IDisposable, IEnumerator
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public Action<string> fail;

		public string query;

		public Action<JObject> ok;

		private int _003Cattempt_003E5__2;

		private UnityWebRequest _003Creq_003E5__3;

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
		public _003CGetJson_003Ed__9(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			int num = _003C_003E1__state;
			if (num == -3 || num == 1)
			{
				try
				{
				}
				finally
				{
					_003C_003Em__Finally1();
				}
			}
		}

		private bool MoveNext()
		{
			//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a9: Invalid comparison between Unknown and I4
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
					fail("The website isn't part of the Nexus edition of the Mods menu.");
					result = false;
					goto end_IL_0000;
				case 1:
					{
						_003C_003E1__state = -3;
						if ((int)_003Creq_003E5__3.result == 1)
						{
							JObject val = null;
							try
							{
								val = JObject.Parse(_003Creq_003E5__3.downloadHandler.text);
							}
							catch
							{
							}
							if (val == null)
							{
								fail(HostName + " sent something that isn't a mod list. Is the address in the config right?");
								result = false;
							}
							else
							{
								ok(val);
								result = false;
							}
							goto IL_01b1;
						}
						if (_003Cattempt_003E5__2 != 0 || _triedHttp || !Site.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || _003Creq_003E5__3.responseCode != 0L)
						{
							string obj2 = ((_003Creq_003E5__3.responseCode == 404) ? "Mod not found" : ("Couldn't reach " + HostName + " (" + _003Creq_003E5__3.error + ")"));
							fail(obj2);
							result = false;
							goto IL_01b1;
						}
						_triedHttp = true;
						Site = "http://" + Site.Substring(8);
						_003C_003Em__Finally1();
						_003Cattempt_003E5__2++;
						if (_003Cattempt_003E5__2 >= 2)
						{
							break;
						}
						_003Creq_003E5__3 = UnityWebRequest.Get(Site + "index.php?p=api&" + query);
						_003C_003E1__state = -3;
						_003Creq_003E5__3.timeout = 20;
						SiteAccount.Sign(_003Creq_003E5__3);
						_003C_003E2__current = _003Creq_003E5__3.SendWebRequest();
						_003C_003E1__state = 1;
						result = true;
						goto end_IL_0000;
					}
					IL_01b1:
					_003C_003Em__Finally1();
					goto end_IL_0000;
				}
				goto IL_01e6;
				end_IL_0000:;
			}
			catch
			{
				//try-fault
				((IDisposable)this).Dispose();
				throw;
			}
			goto IL_01ee;
			IL_01e6:
			((IDisposable)this).Dispose();
			result = true;
			goto IL_01ee;
			IL_01ee:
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

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	[CompilerGenerated]
	private sealed class _003CInstall_003Ed__24 : IEnumerator<object>, IDisposable, IEnumerator
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public int versionId;

		public bool sub;

		public Action<bool, string> done;

		public int modId;

		private _003C_003Ec__DisplayClass24_1 _003C_003E8__1;

		private bool _003Cok_003E5__2;

		private Task<bool> _003Cjob_003E5__3;

		private UnityWebRequest _003Creq_003E5__4;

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
		public _003CInstall_003Ed__24(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			int num = _003C_003E1__state;
			if ((uint)(num - -4) > 1u && (uint)(num - 1) > 3u)
			{
				return;
			}
			try
			{
				if (num != -4 && num != 2)
				{
					return;
				}
				try
				{
				}
				finally
				{
					_003C_003Em__Finally2();
				}
			}
			finally
			{
				_003C_003Em__Finally1();
			}
		}

		private bool MoveNext()
		{
			//IL_039d: Unknown result type (might be due to invalid IL or missing references)
			//IL_03a3: Invalid comparison between Unknown and I4
			//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e0: Expected O, but got Unknown
			//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_0304: Expected O, but got Unknown
			bool result2;
			try
			{
				UnityWebRequestAsyncOperation val = default(UnityWebRequestAsyncOperation);
				string text;
				switch (_003C_003E1__state)
				{
				default:
					result2 = false;
					goto end_IL_0000;
				case 0:
				{
					_003C_003E1__state = -1;
					_003C_003Ec__DisplayClass24_0 _003C_003Ec__DisplayClass24_ = new _003C_003Ec__DisplayClass24_0
					{
						versionId = versionId,
						sub = sub
					};
					done(arg1: false, "Website mods aren't part of the Nexus edition of the Mods menu.");
					result2 = false;
					goto end_IL_0000;
				}
				case 1:
				{
					_003C_003E1__state = -3;
					if (_003C_003E8__1.d == null)
					{
						done(arg1: false, _003C_003E8__1.err ?? "Couldn't load the mod.");
						result2 = false;
						break;
					}
					_003C_003E8__1.v = ((_003C_003E8__1.CS_0024_003C_003E8__locals1.versionId > 0) ? _003C_003E8__1.d.Versions.FirstOrDefault((SiteVersion x) => x.Id == _003C_003E8__1.CS_0024_003C_003E8__locals1.versionId) : _003C_003E8__1.d.Versions.FirstOrDefault());
					if (_003C_003E8__1.v == null || _003C_003E8__1.v.Download.Length == 0)
					{
						done(arg1: false, "That file isn't available.");
						result2 = false;
						break;
					}
					_003C_003E8__1.ext = Path.GetExtension(_003C_003E8__1.v.File).ToLowerInvariant();
					if (_003C_003E8__1.ext == ".exe")
					{
						done(arg1: false, _003C_003E8__1.d.Mod.Name + ": that file is a program (.exe). The Mods menu only installs mods, never programs.");
						result2 = false;
						break;
					}
					if (_003C_003E8__1.ext != ".zip" && _003C_003E8__1.ext != ".dll")
					{
						done(arg1: false, _003C_003E8__1.d.Mod.Name + " comes as a " + _003C_003E8__1.ext + " file, which the game can't unpack. Opened its page: download it there and install it by hand.");
						Application.OpenURL(_003C_003E8__1.d.Mod.Page);
						result2 = false;
						break;
					}
					string text2 = Path.Combine(Pending.Dir(Paths.GameRootPath), "downloads");
					Directory.CreateDirectory(text2);
					_003C_003E8__1.tmp = Path.Combine(text2, $"site-{modId}-{_003C_003E8__1.v.Id}{_003C_003E8__1.ext}");
					Status = "Downloading " + _003C_003E8__1.d.Mod.Name + "…";
					_003Creq_003E5__4 = new UnityWebRequest(_003C_003E8__1.v.Download, "GET");
					_003C_003E1__state = -4;
					_003Creq_003E5__4.downloadHandler = (DownloadHandler)new DownloadHandlerFile(_003C_003E8__1.tmp, false);
					SiteAccount.Sign(_003Creq_003E5__4);
					_003Creq_003E5__4.timeout = 600;
					val = _003Creq_003E5__4.SendWebRequest();
					goto IL_038e;
				}
				case 2:
					_003C_003E1__state = -4;
					goto IL_038e;
				case 3:
					_003C_003E1__state = -3;
					text = null;
					_003Cok_003E5__2 = false;
					Status = "Installing…";
					_003Cjob_003E5__3 = Task.Run(delegate
					{
						if (_003C_003E8__1.v.Sha256.Length == 64 && Sha256(_003C_003E8__1.tmp) != _003C_003E8__1.v.Sha256)
						{
							throw new InvalidOperationException("The download doesn't match the file on the site (it may have been cut off). Try again.");
						}
						return InstallFile(_003C_003E8__1.tmp, _003C_003E8__1.ext, _003C_003E8__1.d, _003C_003E8__1.v, _003C_003E8__1.CS_0024_003C_003E8__locals1.sub);
					});
					goto IL_0479;
				case 4:
					{
						_003C_003E1__state = -3;
						goto IL_0479;
					}
					IL_0479:
					if (_003Cjob_003E5__3.IsCompleted)
					{
						try
						{
							bool result = _003Cjob_003E5__3.GetAwaiter().GetResult();
							_003Cok_003E5__2 = true;
							text = (result ? (_003C_003E8__1.d.Mod.Name + " v" + _003C_003E8__1.v.Version.TrimStart('v', 'V') + " is installed — it replaces files in use, so it switches over when you restart.") : (_003C_003E8__1.d.Mod.Name + " v" + _003C_003E8__1.v.Version.TrimStart('v', 'V') + " is installed."));
							Activity.Add("Installed " + _003C_003E8__1.d.Mod.Name + " v" + _003C_003E8__1.v.Version + " from " + HostName);
						}
						catch (Exception ex)
						{
							text = "Couldn't install " + _003C_003E8__1.d.Mod.Name + ": " + ex.Message;
							ModManagerPlugin.Log.LogWarning((object)(text + "\n" + ex));
						}
						finally
						{
							TryDelete(_003C_003E8__1.tmp);
							ModCatalog.ForgetFiles();
						}
						Progress = 1f;
						done(_003Cok_003E5__2, text);
						_003C_003E8__1 = null;
						_003Cjob_003E5__3 = null;
						_003C_003Em__Finally1();
						goto IL_0648;
					}
					_003C_003E2__current = null;
					_003C_003E1__state = 4;
					result2 = true;
					goto end_IL_0000;
					IL_038e:
					if (!((AsyncOperation)val).isDone)
					{
						if (_003C_003E8__1.v.Size > 0)
						{
							Progress = Mathf.Clamp01((float)_003Creq_003E5__4.downloadedBytes / (float)_003C_003E8__1.v.Size) * 0.9f;
						}
						_003C_003E2__current = null;
						_003C_003E1__state = 2;
						result2 = true;
					}
					else
					{
						if ((int)_003Creq_003E5__4.result != 1)
						{
							TryDelete(_003C_003E8__1.tmp);
							done(arg1: false, "The download failed (" + _003Creq_003E5__4.error + ").");
							result2 = false;
							_003C_003Em__Finally2();
							break;
						}
						_003C_003Em__Finally2();
						_003Creq_003E5__4 = null;
						Progress = 0.92f;
						Status = "Checking the file…";
						_003C_003E2__current = null;
						_003C_003E1__state = 3;
						result2 = true;
					}
					goto end_IL_0000;
				}
				_003C_003Em__Finally1();
				end_IL_0000:;
			}
			catch
			{
				//try-fault
				((IDisposable)this).Dispose();
				throw;
			}
			goto IL_0650;
			IL_0648:
			((IDisposable)this).Dispose();
			result2 = true;
			goto IL_0650;
			IL_0650:
			return result2;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void _003C_003Em__Finally1()
		{
			_003C_003E1__state = -1;
			Busy = 0;
			Status = "";
		}

		private void _003C_003Em__Finally2()
		{
			_003C_003E1__state = -3;
			if (_003Creq_003E5__4 != null)
			{
				((IDisposable)_003Creq_003E5__4).Dispose();
			}
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	public const string DefaultSite = "https://nomaddrivemods.online/";

	public static readonly string[] SortNames = new string[4] { "Updated", "Newest", "Popular", "Endorsed" };

	private static readonly string[] SortKeys = new string[4] { "updated", "new", "downloads", "endorsed" };

	public static string Site = "https://nomaddrivemods.online/";

	private static bool _triedHttp;

	private static List<SiteInstall> _installedCache;

	private static DateTime _installedStamp;

	private static string _installedPath;

	public static int Busy;

	public static float Progress;

	public static string Status = "";

	public static bool Syncing;

	private static float _lastSync = -999f;

	private static readonly HashSet<string> _keptNewer = new HashSet<string>();

	private static readonly HashSet<string> Junk = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".DS_Store", "Thumbs.db", "desktop.ini" };

	private static readonly HashSet<string> DocExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		".txt", ".md", ".url", ".png", ".jpg", ".jpeg", ".gif", ".pdf", ".html", ".htm",
		".rtf", ".webp"
	};

	private static readonly HashSet<string> BepSubdirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "plugins", "patchers", "config", "monomod" };

	private static readonly HashSet<string> LoaderRootFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "winhttp.dll", "version.dll", "doorstop_config.ini", ".doorstop_version", "changelog.txt", "run_bepinex.sh", "libdoorstop.so", "libdoorstop.dylib" };

	private static readonly string[] LoaderFolders = new string[10] { "BepInEx/core/", "BepInEx/cache/", "BepInEx/unity-libs/", "BepInEx/interop/", "dotnet/", "doorstop_libs/", "IgniteLoader/loader/", "IgniteLoader/runtime/", "IgniteLoader/cache/", "IgniteLoader/licenses/" };

	public static string HostName
	{
		get
		{
			try
			{
				return new Uri(Site).Host;
			}
			catch
			{
				return Site;
			}
		}
	}

	private static string ManifestPath => Path.Combine(Pending.Dir(Paths.GameRootPath), "community.json");

	private static string NexusManifestPath => Path.Combine(Pending.Dir(Paths.GameRootPath), "nexus.json");

	public static bool SiteNewer(int latestId, string latestVersion, int installedId, string installedVersion)
	{
		if (latestId <= installedId)
		{
			return false;
		}
		if ((latestVersion ?? "").Trim().Length == 0 || (installedVersion ?? "").Trim().Length == 0)
		{
			return true;
		}
		return ModVersion.IsNewer(latestVersion, installedVersion);
	}

	public static bool TryHttpFallback()
	{
		if (_triedHttp || !Site.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		_triedHttp = true;
		Site = "http://" + Site.Substring(8);
		return true;
	}

	internal static IEnumerator GetJson(string query, Action<JObject> ok, Action<string> fail)
	{
		fail("The website isn't part of the Nexus edition of the Mods menu.");
		yield break;
	}

	public static IEnumerator Search(string text, int sort, string category, int page, Action<List<SiteMod>, int, Dictionary<string, int>, string> done)
	{
		string text2 = "do=mods&per=48&page=" + page + "&sort=" + SortKeys[Mathf.Clamp(sort, 0, SortKeys.Length - 1)];
		if (!string.IsNullOrEmpty(text?.Trim()))
		{
			text2 = text2 + "&q=" + Uri.EscapeDataString(text.Trim());
		}
		if (!string.IsNullOrEmpty(category))
		{
			text2 = text2 + "&cat=" + Uri.EscapeDataString(category);
		}
		JObject json = null;
		string err = null;
		yield return GetJson(text2, delegate(JObject j)
		{
			json = j;
		}, delegate(string e)
		{
			err = e;
		});
		if (err != null)
		{
			done(null, 0, null, err);
			yield break;
		}
		JToken obj = json["mods"];
		List<SiteMod> list = (from m in ((IEnumerable<JToken>)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray()))).Select(SiteMod.Parse)
			where m.Id > 0 && m.VersionId > 0
			select m).ToList();
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		JToken obj2 = json["categories"];
		foreach (JToken item in (JArray)(((object)((obj2 is JArray) ? obj2 : null)) ?? ((object)new JArray())))
		{
			dictionary[((string)item[(object)"name"]) ?? ""] = ((int?)item[(object)"count"]).GetValueOrDefault();
		}
		done(list, ((int?)json["total"]) ?? list.Count, dictionary, null);
	}

	public static IEnumerator Details(int id, Action<SiteDetails, string> done)
	{
		JObject json = null;
		string err = null;
		yield return GetJson("do=mod&id=" + id, delegate(JObject j)
		{
			json = j;
		}, delegate(string e)
		{
			err = e;
		});
		if (err != null)
		{
			done(null, err);
			yield break;
		}
		SiteDetails siteDetails = new SiteDetails
		{
			Mod = SiteMod.Parse((JToken)(object)json),
			Description = (((string)json["descriptionText"]) ?? ((string)json["description"]) ?? ""),
			Requirements = (((string)json["requirementsText"]) ?? ((string)json["requirements"]) ?? ""),
			Endorsed = ((bool?)json["endorsed"] == true),
			Subscribed = ((bool?)json["subscribed"] == true),
			Mine = ((bool?)json["mine"] == true),
			BugReports = (((bool?)json["bugReports"]) ?? true)
		};
		JToken obj = json["imageLabels"];
		List<string> list = ((IEnumerable<JToken>)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray()))).Select((JToken x) => ((string)x) ?? "").ToList();
		JToken obj2 = json["images"];
		List<string> list2 = ((IEnumerable<JToken>)(((object)((obj2 is JArray) ? obj2 : null)) ?? ((object)new JArray()))).Select((JToken x) => ((string)x) ?? "").ToList();
		for (int num = 0; num < list2.Count; num++)
		{
			if (list2[num].Length > 0)
			{
				siteDetails.Images.Add(new KeyValuePair<string, string>(list2[num], (num < list.Count) ? list[num] : ""));
			}
		}
		JToken obj3 = json["requires"];
		foreach (JToken item in (JArray)(((object)((obj3 is JArray) ? obj3 : null)) ?? ((object)new JArray())))
		{
			siteDetails.Requires.Add(new SiteRequirement
			{
				Id = ((int?)item[(object)"id"]).GetValueOrDefault(),
				Name = (((string)item[(object)"name"]) ?? ""),
				Note = (((string)item[(object)"note"]) ?? ""),
				Url = (((string)item[(object)"page"]) ?? "")
			});
		}
		JToken obj4 = json["requiresOffsite"];
		foreach (JToken item2 in (JArray)(((object)((obj4 is JArray) ? obj4 : null)) ?? ((object)new JArray())))
		{
			siteDetails.Requires.Add(new SiteRequirement
			{
				Name = (((string)item2[(object)"name"]) ?? ""),
				Note = (((string)item2[(object)"note"]) ?? ""),
				Url = (((string)item2[(object)"url"]) ?? "")
			});
		}
		JToken obj5 = json["versions"];
		foreach (JToken item3 in (JArray)(((object)((obj5 is JArray) ? obj5 : null)) ?? ((object)new JArray())))
		{
			siteDetails.Versions.Add(new SiteVersion
			{
				Id = ((int?)item3[(object)"id"]).GetValueOrDefault(),
				Version = (((string)item3[(object)"version"]) ?? ""),
				Changelog = (((string)item3[(object)"changelog"]) ?? ""),
				File = (((string)item3[(object)"file"]) ?? ""),
				Sha256 = (((string)item3[(object)"sha256"]) ?? "").ToLowerInvariant(),
				Download = (((string)item3[(object)"download"]) ?? ""),
				Size = ((long?)item3[(object)"size"]).GetValueOrDefault(),
				Created = ((long?)item3[(object)"created"]).GetValueOrDefault()
			});
		}
		done(siteDetails, null);
	}

	public static IEnumerator Check(IEnumerable<int> ids, Action<List<SiteMod>> done, IEnumerable<int> nexusIds = null, IEnumerable<string> names = null)
	{
		new _003C_003Ec__DisplayClass12_0();
		done(new List<SiteMod>());
		yield break;
	}

	public static List<SiteInstall> Installed()
	{
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!File.Exists(ManifestPath))
			{
				return new List<SiteInstall>();
			}
			DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(ManifestPath);
			if (_installedCache == null || lastWriteTimeUtc != _installedStamp || ManifestPath != _installedPath)
			{
				JToken obj = JObject.Parse(File.ReadAllText(ManifestPath))["Mods"];
				_installedCache = (from t in (IEnumerable<JToken>)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray()))
					select new SiteInstall
					{
						Id = ((int?)t[(object)"Id"]).GetValueOrDefault(),
						VersionId = ((int?)t[(object)"VersionId"]).GetValueOrDefault(),
						Name = (((string)t[(object)"Name"]) ?? ""),
						Author = (((string)t[(object)"Author"]) ?? ""),
						Version = (((string)t[(object)"Version"]) ?? ""),
						Files = (from f in (IEnumerable<JToken>)((t["Files"] as JArray) ?? new JArray())
							select (string)f into f
							where !string.IsNullOrEmpty(f)
							select f).Select(LoaderPaths.Here).ToList(),
						Sub = ((bool?)t[(object)"Sub"] == true)
					} into m
					where m.Id > 0
					select m).ToList();
				_installedStamp = lastWriteTimeUtc;
				_installedPath = ManifestPath;
			}
			return _installedCache.Select((SiteInstall m) => new SiteInstall
			{
				Id = m.Id,
				VersionId = m.VersionId,
				Name = m.Name,
				Author = m.Author,
				Version = m.Version,
				Files = new List<string>(m.Files),
				Sub = m.Sub
			}).ToList();
		}
		catch
		{
			return new List<SiteInstall>();
		}
	}

	private static void SaveInstalled(List<SiteInstall> mods)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected O, but got Unknown
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Expected O, but got Unknown
		Directory.CreateDirectory(Path.GetDirectoryName(ManifestPath));
		JArray val = new JArray((object)((IEnumerable<SiteInstall>)mods).Select((Func<SiteInstall, JObject>)delegate(SiteInstall m)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Expected O, but got Unknown
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a7: Expected O, but got Unknown
			JObject val2 = new JObject
			{
				["Id"] = (JToken)(m.Id),
				["VersionId"] = (JToken)(m.VersionId),
				["Name"] = (JToken)(m.Name),
				["Author"] = (JToken)(m.Author),
				["Version"] = (JToken)(m.Version)
			};
			object[] array = m.Files.ToArray();
			val2["Files"] = (JToken)new JArray(array);
			val2["Sub"] = (JToken)(m.Sub);
			return val2;
		}));
		string text = ManifestPath + ".tmp";
		File.WriteAllText(text, ((object)new JObject { ["Mods"] = (JToken)(object)val }).ToString());
		if (File.Exists(ManifestPath))
		{
			File.Delete(ManifestPath);
		}
		File.Move(text, ManifestPath);
	}

	public static SiteInstall OwnerOf(List<SiteInstall> installed, string rel)
	{
		rel = Pending.Norm(rel);
		return installed.FirstOrDefault((SiteInstall m) => m.Files.Any((string f) => f.Equals(rel, StringComparison.OrdinalIgnoreCase) || f.StartsWith(rel + "/", StringComparison.OrdinalIgnoreCase) || f.Equals(rel + ".disabled", StringComparison.OrdinalIgnoreCase)));
	}

	public static IEnumerator Install(int modId, int versionId, Action<bool, string> done, bool sub = false)
	{
		done(arg1: false, "Website mods aren't part of the Nexus edition of the Mods menu.");
		yield break;
	}

	public static IEnumerator SyncSubscriptions(Action<string, bool> report, Action changed, bool force = false)
	{
		yield break;
	}

	private static string InstalledDllVersion(SiteInstall mod)
	{
		try
		{
			string gameRootPath = Paths.GameRootPath;
			string text = "";
			foreach (string item in mod.Files.Where((string f) => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
			{
				string fullPath = Path.GetFullPath(SafeJoin(gameRootPath, item));
				foreach (PluginInfo value in Bep.Plugins.Values)
				{
					if (value != null && value.Location != null && Path.GetFullPath(value.Location).Equals(fullPath, StringComparison.OrdinalIgnoreCase))
					{
						string text2 = value.Metadata.Version.ToString();
						if (text.Length == 0 || ModVersion.IsNewer(text2, text))
						{
							text = text2;
						}
					}
				}
			}
			return text;
		}
		catch
		{
			return "";
		}
	}

	public static void RemoveSiteInstall(SiteInstall mod)
	{
		string gameRootPath = Paths.GameRootPath;
		foreach (string file in mod.Files)
		{
			try
			{
				string text = SafeJoin(gameRootPath, file);
				string[] array = new string[3]
				{
					text,
					text + ".disabled",
					text + ".nmm-new"
				};
				foreach (string path in array)
				{
					if (File.Exists(path))
					{
						try
						{
							File.Delete(path);
						}
						catch
						{
							Pending.Add(gameRootPath, "remove", Pending.Norm(file));
						}
					}
				}
			}
			catch
			{
			}
		}
		foreach (string item in (from f in mod.Files
			select LoaderPaths.Map(f) into f
			where f.StartsWith(LoaderPaths.Plugins + "/", StringComparison.OrdinalIgnoreCase) && f.Count((char c) => c == '/') >= 3
			select string.Join("/", f.Split(new char[1] { '/' }).Take(3).ToArray())).Distinct())
		{
			try
			{
				string path2 = SafeJoin(gameRootPath, item);
				if (Directory.Exists(path2) && !Directory.GetFileSystemEntries(path2, "*", SearchOption.AllDirectories).Any((string e) => File.Exists(e)))
				{
					Directory.Delete(path2, recursive: true);
				}
			}
			catch
			{
			}
		}
		List<SiteInstall> list = Installed();
		list.RemoveAll((SiteInstall m) => m.Id == mod.Id);
		SaveInstalled(list);
	}

	private static bool InstallFile(string path, string ext, SiteDetails d, SiteVersion v, bool sub = false)
	{
		List<SiteInstall> list = Installed();
		SiteInstall siteInstall = list.FirstOrDefault((SiteInstall m) => m.Id == d.Mod.Id);
		List<string> files;
		bool result = Place(path, ext, d.Mod.Name, Path.GetFileName(v.File), siteInstall?.Files, out files);
		list.RemoveAll((SiteInstall m) => m.Id == d.Mod.Id);
		list.Add(new SiteInstall
		{
			Id = d.Mod.Id,
			VersionId = v.Id,
			Name = d.Mod.Name,
			Author = d.Mod.Author,
			Version = v.Version,
			Files = files,
			Sub = (sub || (siteInstall?.Sub ?? false))
		});
		SaveInstalled(list);
		return result;
	}

	public static JArray NexusInstalled()
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Expected O, but got Unknown
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			return File.Exists(NexusManifestPath) ? ((JObject.Parse(File.ReadAllText(NexusManifestPath))["Mods"] as JArray) ?? new JArray()) : new JArray();
		}
		catch
		{
			return new JArray();
		}
	}

	public static bool InstallNexusFile(string path, int modId, int fileId, string modName, string author, string version, string fileName)
	{
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Expected O, but got Unknown
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Expected O, but got Unknown
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Expected O, but got Unknown
		string text = Path.GetExtension(path).ToLowerInvariant();
		if (text != ".zip" && text != ".dll" && !Unpack.Handles(text))
		{
			throw new InvalidOperationException("That file can't be installed here (only .zip, .7z, .rar and .dll).");
		}
		JArray val = NexusInstalled();
		JObject val2 = ((IEnumerable)val).OfType<JObject>().FirstOrDefault((Func<JObject, bool>)((JObject m) => ((int?)m["ModId"]).GetValueOrDefault() == modId));
		JToken obj = ((val2 != null) ? val2["Files"] : null);
		List<string> previousFiles = (from f in ((IEnumerable<JToken>)((obj is JArray) ? obj : null))?.Select((JToken f) => (string)f) ?? Enumerable.Empty<string>()   // a mod not installed from Nexus before has no list
			where !string.IsNullOrEmpty(f)
			select f).Select(LoaderPaths.Here).ToList();
		List<string> files;
		bool result = Place(path, text, modName, fileName, previousFiles, out files);
		if (val2 != null)
		{
			((JToken)val2).Remove();
		}
		val.Add((JToken)new JObject
		{
			["Id"] = (JToken)(modId + ":" + fileId),
			["ModId"] = (JToken)(modId),
			["FileId"] = (JToken)(fileId),
			["Name"] = (JToken)(modName),
			["Author"] = (JToken)(author),
			["FileName"] = (JToken)(fileName),
			["Version"] = (JToken)(version),
			["InstalledAt"] = (JToken)(DateTime.UtcNow.ToString("o")),
			["Files"] = (JToken)new JArray(files.Cast<object>().ToArray()),
			["From"] = (JToken)("NomadModManager")
		});
		Directory.CreateDirectory(Path.GetDirectoryName(NexusManifestPath));
		string text2 = NexusManifestPath + ".tmp";
		File.WriteAllText(text2, ((object)new JObject { ["Mods"] = (JToken)(object)val }).ToString());
		if (File.Exists(NexusManifestPath))
		{
			File.Delete(NexusManifestPath);
		}
		File.Move(text2, NexusManifestPath);
		Activity.Add("Installed " + modName + " v" + version + " from Nexus Mods");
		return result;
	}

	private static bool Place(string path, string ext, string modName, string dllName, List<string> previousFiles, out List<string> files)
	{
		string root = Paths.GameRootPath;
		string text = LoaderPaths.Plugins + "/" + SafeName(modName);
		List<string> written = new List<string>();
		bool staged = false;
		if (ext == ".dll")
		{
			string rel = text + "/" + SafeName((string.IsNullOrEmpty(dllName) || !dllName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) ? Path.GetFileName(path) : dllName);
			Put(rel, delegate(Stream s)
			{
				using FileStream fileStream = File.OpenRead(path);
				fileStream.CopyTo(s);
			});
		}
		else if (Unpack.Handles(ext))
		{
			Dictionary<string, byte[]> dictionary = Unpack.ReadAll(path);
			Dictionary<string, string> dictionary2 = Plan(dictionary.Keys.ToList(), text);
			if (dictionary2.Count == 0)
			{
				throw new InvalidOperationException("There's nothing in this file that can be installed.");
			}
			foreach (string value3 in dictionary2.Values)
			{
				SafeJoin(root, value3);
			}
			foreach (KeyValuePair<string, byte[]> item in dictionary)
			{
				if (dictionary2.TryGetValue(item.Key, out var value))
				{
					byte[] bytes = item.Value;
					Put(value, delegate(Stream s)
					{
						s.Write(bytes, 0, bytes.Length);
					});
				}
			}
		}
		else
		{
			MiniZip zip = new MiniZip(path);
			try
			{
				Dictionary<string, string> dictionary3 = Plan(zip.Entries.Select((MiniZip.Entry entry) => entry.Name).ToList(), text);
				if (dictionary3.Count == 0)
				{
					throw new InvalidOperationException("There's nothing in this file that can be installed.");
				}
				foreach (string value4 in dictionary3.Values)
				{
					SafeJoin(root, value4);
				}
				foreach (MiniZip.Entry e in zip.Entries)
				{
					if (dictionary3.TryGetValue(e.Name, out var value2))
					{
						Put(value2, delegate(Stream s)
						{
							zip.Extract(e, s);
						});
					}
				}
			}
			finally
			{
				if (zip != null)
				{
					((IDisposable)zip).Dispose();
				}
			}
		}
		HashSet<string> now = new HashSet<string>(written, StringComparer.OrdinalIgnoreCase);
		if (previousFiles != null)
		{
			foreach (string item2 in previousFiles.Where((string f) => !now.Contains(f)))
			{
				try
				{
					string path2 = SafeJoin(root, item2);
					if (File.Exists(path2))
					{
						try
						{
							File.Delete(path2);
						}
						catch
						{
							Pending.Add(root, "remove", item2);
						}
					}
				}
				catch
				{
				}
			}
		}
		files = now.ToList();
		OldCopies.AfterInstall(files, modName);   // the old version mustn't start too, wherever it sits
		return staged;
		void Put(string text2, Action<Stream> write)
		{
			text2 = LoaderPaths.Map(text2);
			string text3 = SafeJoin(root, text2);
			Directory.CreateDirectory(Path.GetDirectoryName(text3));
			bool num = File.Exists(text3) || File.Exists(text3 + ".disabled");
			bool flag = LoaderPaths.InLoader(text2);
			string text4 = ((num && flag && text2.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) ? (text3 + ".nmm-new") : text3);
			try
			{
				using FileStream obj3 = File.Create(text4);
				write(obj3);
			}
			catch (IOException) when (text4 == text3 && flag)
			{
				text4 = text3 + ".nmm-new";
				using FileStream obj4 = File.Create(text4);
				write(obj4);
			}
			if (text4 != text3)
			{
				staged = true;
			}
			written.Add(text2);
		}
	}

	private static bool IsLoaderFile(string rel)
	{
		if (!LoaderRootFiles.Contains(rel) && !LoaderFolders.Any((string f) => rel.StartsWith(f, StringComparison.OrdinalIgnoreCase)) && !rel.Equals("BepInEx/config/BepInEx.cfg", StringComparison.OrdinalIgnoreCase) && !rel.Equals("BepInEx/LogOutput.log", StringComparison.OrdinalIgnoreCase) && !rel.Equals("IgniteLoader/config/AkoRit/IgniteLoader.cfg", StringComparison.OrdinalIgnoreCase))
		{
			return rel.Equals("IgniteLoader/LogOutput.log", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool IsRootDoc(string rel)
	{
		if (rel.IndexOf('/') < 0)
		{
			return DocExt.Contains(Path.GetExtension(rel));
		}
		return false;
	}

	public static Dictionary<string, string> Plan(List<string> names, string folder)
	{
		List<(string, string)> list = (from n in names
			select (Key: n, Path: Pending.Norm(n)) into e
			where e.Path.Length > 0 && !e.Key.EndsWith("/") && !e.Path.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase) && !Junk.Contains(Path.GetFileName(e.Path))
			where !e.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
			select e).ToList();
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		if (list.Count == 0)
		{
			return dictionary;
		}
		List<string> paths = list.Select<(string, string), string>(((string Key, string Path) e) => e.Path).ToList();
		while (true)
		{
			List<string[]> list2 = paths.Select((string p) => p.Split(new char[1] { '/' })).ToList();
			if (list2.Any((string[] s) => s.Length < 2))
			{
				break;
			}
			string first = list2[0][0];
			if (!list2.All((string[] s) => s[0].Equals(first, StringComparison.OrdinalIgnoreCase)) || LoaderPaths.IsLoaderDirName(first) || BepSubdirs.Contains(first) || first.EndsWith("_Data", StringComparison.OrdinalIgnoreCase))
			{
				break;
			}
			paths = paths.Select((string p) => p.Substring(p.IndexOf('/') + 1)).ToList();
		}
		List<(string Key, string Rel)> list3 = (from i in list.Select<(string, string), (string Key, string Rel)>(((string Key, string Path) e, int i) => (Key: e.Key, Rel: paths[i]))
			where !IsLoaderFile(i.Rel)
			select i).ToList();
		List<(string Key, string Rel, int Idx)> list4 = (from i in list3
			select (Key: i.Key, Rel: i.Rel, Idx: Array.FindIndex(i.Rel.Split(new char[1] { '/' }), (string s) => LoaderPaths.IsLoaderDirName(s))) into x
			where x.Idx >= 0
			select x).ToList();
		if (list4.Count > 0)
		{
			int depth = list4.Select<(string, string, int), int>(((string Key, string Rel, int Idx) x) => x.Idx).Min();
			string[] array = list4.First<(string, string, int)>(((string Key, string Rel, int Idx) x) => x.Idx == depth).Item2.Split(new char[1] { '/' }).Take(depth).ToArray();
			string text = ((array.Length == 0) ? "" : (string.Join("/", array) + "/"));
			{
				foreach (var item2 in list3)
				{
					if (item2.Item2.StartsWith(text, StringComparison.OrdinalIgnoreCase))
					{
						string rel = LoaderPaths.ToBepInExLayout(item2.Item2.Substring(text.Length));
						if (!IsRootDoc(rel) && !IsLoaderFile(rel))
						{
							dictionary[item2.Item1] = LoaderPaths.Map(rel);
						}
					}
				}
				return dictionary;
			}
		}
		if (list3.Any<(string, string)>(((string Key, string Rel) i) => i.Rel.Contains("/") && BepSubdirs.Contains(i.Rel.Split(new char[1] { '/' })[0])))
		{
			foreach (var item3 in list3)
			{
				string item = item3.Item2.Split(new char[1] { '/' })[0];
				if (item3.Item2.Contains("/") && BepSubdirs.Contains(item))
				{
					dictionary[item3.Item1] = LoaderPaths.Dir + "/" + item3.Item2;
				}
				else if (!IsRootDoc(item3.Item2))
				{
					dictionary[item3.Item1] = folder + "/" + item3.Item2;
				}
			}
			return dictionary;
		}
		if (!list3.Any<(string, string)>(((string Key, string Rel) i) => i.Rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
		{
			throw new InvalidOperationException("The file has no plugin (.dll) in it, so it can't be installed automatically. Check the mod's page for how to install it.");
		}
		foreach (var item4 in list3)
		{
			dictionary[item4.Item1] = folder + "/" + item4.Item2;
		}
		return dictionary;
	}

	public static string SafeName(string name)
	{
		foreach (char item in Path.GetInvalidFileNameChars().Concat(new char[9] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' }))
		{
			name = name.Replace(item, '_');
		}
		name = name.Trim().TrimEnd(new char[1] { '.' });
		if (!string.IsNullOrEmpty(name))
		{
			return name;
		}
		return "mod";
	}

	public static string SafeJoin(string root, string rel)
	{
		rel = Pending.Norm(rel);
		if (rel.Length == 0 || Path.IsPathRooted(rel) || rel.Split(new char[1] { '/' }).Any((string s) => s == ".." || s.Contains(":")))
		{
			throw new InvalidOperationException("Refusing an unsafe path in the file: " + rel);
		}
		string fullPath = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
		string text = Path.GetFullPath(root).TrimEnd(new char[1] { Path.DirectorySeparatorChar });
		char directorySeparatorChar = Path.DirectorySeparatorChar;
		string value = text + directorySeparatorChar;
		if (!fullPath.StartsWith(value, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("Refusing an unsafe path in the file: " + rel);
		}
		return fullPath;
	}

	public static string Sha256(string path)
	{
		using SHA256 sHA = SHA256.Create();
		using FileStream inputStream = File.OpenRead(path);
		return BitConverter.ToString(sHA.ComputeHash(inputStream)).Replace("-", "").ToLowerInvariant();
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
}
