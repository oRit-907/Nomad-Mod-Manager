using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class Nexus
{
	public const string GameDomain = "nomaddrive";

	public const int GameId = 9724;

	public const int DownloaderModId = 51;

	private const string Url = "https://api.nexusmods.com/v2/graphql";

	private const string Fields = "modId name summary version author downloads endorsements thumbnailUrl modCategory { name }";

	public static readonly string[] SortNames = new string[4] { "Updated", "Downloads", "Endorsed", "Newest" };

	private static readonly string[] SortKeys = new string[4] { "updatedAt", "downloads", "endorsements", "createdAt" };

	private static readonly HashSet<string> ProgramExt = new HashSet<string> { "exe", "msi" };

	private static readonly HashSet<string> OldCategories = new HashSet<string> { "ARCHIVED", "OLD_VERSION", "REMOVED", "DELETED" };

	private static readonly Dictionary<string, Texture2D> Thumbs = new Dictionary<string, Texture2D>();

	private static readonly HashSet<string> ThumbLoading = new HashSet<string>();

	private static readonly Dictionary<string, float> ThumbUsed = new Dictionary<string, float>();

	private const int ThumbLimit = 160;

	private static int _thumbGen;

	private static int _thumbFrame = -1;

	public static IEnumerator Search(string text, int sort, int offset, int count, Action<List<NexusMod>, int, string> done)
	{
		JObject val = new JObject { ["gameDomainName"] = (JToken)new JArray((object)new JObject
		{
			["value"] = (JToken)("nomaddrive"),
			["op"] = (JToken)("EQUALS")
		}) };
		if (!string.IsNullOrEmpty(text?.Trim()))
		{
			val["name"] = (JToken)new JArray((object)new JObject
			{
				["value"] = (JToken)(text.Trim()),
				["op"] = (JToken)("WILDCARD")
			});
		}
		JArray val2 = new JArray((object)new JObject { [SortKeys[Mathf.Clamp(sort, 0, 3)]] = (JToken)new JObject { ["direction"] = (JToken)("DESC") } });
		JObject vars = new JObject
		{
			["f"] = (JToken)(object)val,
			["s"] = (JToken)(object)val2,
			["o"] = (JToken)(offset),
			["c"] = (JToken)(count)
		};
		JToken data = null;
		string err = null;
		yield return Query("query($f: ModsFilter, $s: [ModsSort!], $o: Int, $c: Int) { mods(filter: $f, sort: $s, offset: $o, count: $c) { totalCount nodes { modId name summary version author downloads endorsements thumbnailUrl modCategory { name } } } }", vars, delegate(JToken d)
		{
			data = d;
		}, delegate(string e)
		{
			err = e;
		});
		if (err != null)
		{
			done(null, 0, err);
			yield break;
		}
		JToken obj = data;
		object obj2;
		if (obj == null)
		{
			obj2 = null;
		}
		else
		{
			JToken obj3 = obj[(object)"mods"];
			obj2 = ((obj3 != null) ? obj3[(object)"nodes"] : null);
		}
		List<NexusMod> list = ((IEnumerable<JToken>)(((obj2 is JArray) ? obj2 : null) ?? ((object)new JArray()))).Select(Parse).ToList();
		foreach (NexusMod item in list)
		{
			if (item.Downloads == 0L || ModEntry.HiddenFromBrowse(item.Name, item.Author))
			{
				item.Hidden = true;
			}
		}
		List<int> list2 = (from m in list
			where !m.Hidden
			select m.Id).ToList();
		if (list2.Count > 0)
		{
			StringBuilder stringBuilder = new StringBuilder("query {");
			foreach (int item2 in list2)
			{
				stringBuilder.Append($" m{item2}: modFiles(modId: {item2}, gameId: {9724}) {{ category detectedFileExtension sizeInBytes }}");
			}
			stringBuilder.Append(" }");
			JToken files = null;
			yield return Query(stringBuilder.ToString(), null, delegate(JToken d)
			{
				files = d;
			}, delegate
			{
			});
			JToken obj4 = files;
			JObject val3 = (JObject)(object)((obj4 is JObject) ? obj4 : null);
			if (val3 != null)
			{
				foreach (NexusMod item3 in list)
				{
					JToken obj5 = val3["m" + item3.Id];
					JArray val4 = (JArray)(object)((obj5 is JArray) ? obj5 : null);
					if (val4 != null)
					{
						long result;
						List<JToken> list3 = ((IEnumerable<JToken>)val4).Where((JToken f) => !OldCategories.Contains((((string)f[(object)"category"]) ?? "").ToUpperInvariant()) && long.TryParse((string)f[(object)"sizeInBytes"], out result) && result > 0).ToList();
						if (list3.Count == 0)
						{
							item3.Hidden = true;
						}
						else if (list3.All((JToken f) => ProgramExt.Contains((((string)f[(object)"detectedFileExtension"]) ?? "").ToLowerInvariant())))
						{
							item3.Hidden = true;
						}
					}
				}
			}
		}
		JToken obj6 = data;
		object obj7;
		if (obj6 == null)
		{
			obj7 = null;
		}
		else
		{
			JToken obj8 = obj6[(object)"mods"];
			obj7 = ((obj8 != null) ? obj8[(object)"totalCount"] : null);
		}
		done(list, ((int?)(JToken)obj7) ?? list.Count, null);
	}

	public static IEnumerator Lookup(IEnumerable<int> ids, Action<List<NexusMod>> done)
	{
		List<int> all = ids.Distinct().ToList();
		if (all.Count > 40)
		{
			List<NexusMod> got = new List<NexusMod>();
			for (int at = 0; at < all.Count; at += 40)
			{
				yield return Lookup(all.Skip(at).Take(40), delegate(List<NexusMod> part)
				{
					got.AddRange(part);
				});
			}
			done(got);
			yield break;
		}
		List<int> list = all;
		if (list.Count == 0)
		{
			done(new List<NexusMod>());
			yield break;
		}
		StringBuilder stringBuilder = new StringBuilder("query {");
		foreach (int item in list)
		{
			stringBuilder.Append(string.Format(" m{0}: mod(modId: {1}, gameId: {2}) {{ {3} }}", item, item, 9724, "modId name summary version author downloads endorsements thumbnailUrl modCategory { name }"));
		}
		stringBuilder.Append(" }");
		JToken data = null;
		yield return Query(stringBuilder.ToString(), null, delegate(JToken d)
		{
			data = d;
		}, delegate(string e)
		{
			ModManagerPlugin.Log.LogWarning((object)("Update check failed: " + e));
		});
		List<NexusMod> list2 = new List<NexusMod>();
		JToken obj = data;
		JObject val = (JObject)(object)((obj is JObject) ? obj : null);
		if (val != null)
		{
			foreach (JProperty item2 in val.Properties())
			{
				if (item2.Value is JObject)
				{
					list2.Add(Parse(item2.Value));
				}
			}
		}
		done(list2);
	}

	public static IEnumerator Details(int id, Action<NexusDetails, string> done)
	{
		string query = string.Format("query {{ mod(modId: {0}, gameId: {1}) {{ {2} description pictureUrl updatedAt modRequirements {{ nexusRequirements {{ nodes {{ modId modName gameId externalRequirement url notes }} }} }} }} ", id, 9724, "modId name summary version author downloads endorsements thumbnailUrl modCategory { name }") + $"modFiles(modId: {id}, gameId: {9724}) {{ fileId name version category date description changelogText primary sizeInBytes }} }}";
		JToken data = null;
		string err = null;
		yield return Query(query, null, delegate(JToken d)
		{
			data = d;
		}, delegate(string e)
		{
			err = e;
		});
		if (err == null)
		{
			JToken obj = data;
			if (((obj != null) ? obj[(object)"mod"] : null) != null)
			{
				NexusDetails nexusDetails = new NexusDetails
				{
					Mod = Parse(data[(object)"mod"])
				};
				nexusDetails.Description = BbText(Html(((string)data[(object)"mod"][(object)"description"]) ?? ""));
				nexusDetails.Picture = ((string)data[(object)"mod"][(object)"pictureUrl"]) ?? "";
				if (nexusDetails.Picture.Length > 0)
				{
					nexusDetails.Images.Add(new KeyValuePair<string, string>(nexusDetails.Picture, "Main picture"));
				}
				foreach (Match item in new Regex("\\[img[^\\]]*\\]\\s*(https?://[^\\[\\s]+?)\\s*\\[/img\\]", RegexOptions.IgnoreCase).Matches(Html(((string)data[(object)"mod"][(object)"description"]) ?? "")))
				{
					AddImage(nexusDetails, item.Groups[1].Value, "");
				}
				if (DateTime.TryParse((string)data[(object)"mod"][(object)"updatedAt"], out var result))
				{
					nexusDetails.Updated = result;
				}
				JToken obj2 = data[(object)"mod"][(object)"modRequirements"];
				object obj3;
				if (obj2 == null)
				{
					obj3 = null;
				}
				else
				{
					JToken obj4 = obj2[(object)"nexusRequirements"];
					obj3 = ((obj4 != null) ? obj4[(object)"nodes"] : null);
				}
				foreach (JToken item2 in (JArray)(((obj3 is JArray) ? obj3 : null) ?? ((object)new JArray())))
				{
					bool valueOrDefault = (bool?)item2[(object)"externalRequirement"] == true;
					string text = (string)item2[(object)"gameId"];
					nexusDetails.Requirements.Add(new NexusRequirement
					{
						ModId = ((!valueOrDefault && (text == null || text == 9724.ToString())) ? (int.TryParse((string)item2[(object)"modId"], out var result2) ? result2 : 0) : 0),
						Name = Html(((string)item2[(object)"modName"]) ?? ""),
						Url = (((string)item2[(object)"url"]) ?? ""),
						Notes = Html(((string)item2[(object)"notes"]) ?? ""),
						External = valueOrDefault
					});
				}
				JToken obj5 = data[(object)"modFiles"];
				foreach (JToken item3 in (JArray)(((object)((obj5 is JArray) ? obj5 : null)) ?? ((object)new JArray())))
				{
					NexusFile nexusFile = new NexusFile
					{
						Id = ((int?)item3[(object)"fileId"]).GetValueOrDefault(),
						Name = Html(((string)item3[(object)"name"]) ?? ""),
						Version = (((string)item3[(object)"version"]) ?? ""),
						Category = (((string)item3[(object)"category"]) ?? "").ToUpperInvariant(),
						Description = BbText(Html(((string)item3[(object)"description"]) ?? "")),
						Size = ((long?)item3[(object)"sizeInBytes"]).GetValueOrDefault(),
						Primary = ((bool?)item3[(object)"primary"] == true)
					};
					long valueOrDefault2 = ((long?)item3[(object)"date"]).GetValueOrDefault();
					nexusFile.Date = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(valueOrDefault2).ToLocalTime();
					JToken obj6 = item3[(object)"changelogText"];
					JArray val = (JArray)(object)((obj6 is JArray) ? obj6 : null);
					if (val != null)
					{
						nexusFile.Changelog.AddRange(from x in (IEnumerable<JToken>)val
							select BbText(Html(((string)x) ?? "")) into x
							where x.Length > 0
							select x);
					}
					nexusDetails.Files.Add(nexusFile);
				}
				nexusDetails.Files.Sort(delegate(NexusFile a, NexusFile b)
				{
					if (b.IsCurrent == a.IsCurrent)
					{
						return b.Date.CompareTo(a.Date);
					}
					return b.IsCurrent ? 1 : (-1);
				});
				done(nexusDetails, null);
				yield break;
			}
		}
		done(null, err ?? "Nexus didn't send the mod's page");
	}

	public static void AddImage(NexusDetails d, string url, string label)
	{
		if (!string.IsNullOrEmpty(url) && !d.Images.Any((KeyValuePair<string, string> i) => string.Equals(i.Key, url, StringComparison.OrdinalIgnoreCase)))
		{
			d.Images.Add(new KeyValuePair<string, string>(url, label ?? ""));
		}
	}

	public static string BbText(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		s = s.Replace("\r", "");
		if (s.IndexOf("<br", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			s = s.Replace("\n", "");
		}
		s = s.Replace("<br />", "\n").Replace("<br/>", "\n").Replace("<br>", "\n");
		s = Regex.Replace(s, "\\[img[^\\]]*\\].*?\\[/img\\]", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
		s = Regex.Replace(s, "\\[youtube\\].*?\\[/youtube\\]", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
		s = Regex.Replace(s, "\\[\\*\\]", "\n•  ");
		s = Regex.Replace(s, "\\[/\\*\\]", "");
		s = Regex.Replace(s, "\\[/?list[^\\]]*\\]", "\n");
		s = Regex.Replace(s, "\\[line\\]", "\n――――――\n", RegexOptions.IgnoreCase);
		s = Regex.Replace(s, "\\[/?(heading|center|quote|spoiler|code)[^\\]]*\\]", "\n", RegexOptions.IgnoreCase);
		s = Regex.Replace(s, "\\[/?[a-zA-Z]+(=[^\\]]*)?\\]", "");
		s = Regex.Replace(s, "<[^>]+>", "");
		List<string> list = (from l in s.Split(new char[1] { '\n' })
			select l.Trim()).ToList();
		StringBuilder stringBuilder = new StringBuilder();
		int num = 0;
		foreach (string item in list)
		{
			if (item.Length == 0 || item == "•")
			{
				if (++num == 1 && stringBuilder.Length > 0)
				{
					stringBuilder.Append('\n');
				}
			}
			else
			{
				num = 0;
				stringBuilder.Append(item).Append('\n');
			}
		}
		return stringBuilder.ToString().Trim();
	}

	public static IEnumerator Files(int modId, Action<List<NexusFileInfo>> done)
	{
		List<NexusFileInfo> list = new List<NexusFileInfo>();
		yield return Query($"query {{ modFiles(modId: {modId}, gameId: {9724}) {{ fileId name version uri date category }} }}", null, delegate(JToken d)
		{
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			JToken obj = ((d != null) ? d[(object)"modFiles"] : null);
			foreach (JToken item in (JArray)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray())))
			{
				list.Add(new NexusFileInfo
				{
					Id = ((int?)item[(object)"fileId"]).GetValueOrDefault(),
					Name = (((string)item[(object)"name"]) ?? ""),
					Version = (((string)item[(object)"version"]) ?? ""),
					FileName = (((string)item[(object)"uri"]) ?? ""),
					Date = ((long?)item[(object)"date"]).GetValueOrDefault(),
					Category = (((string)item[(object)"category"]) ?? "")
				});
			}
		}, delegate
		{
		});
		done(list.OrderByDescending((NexusFileInfo f) => f.Date).ToList());
	}

	public static IEnumerator Info(int modId, Action<string, string, string> done)
	{
		string name = "";
		string author = "";
		string version = "";
		yield return Query($"query {{ mod(modId: {modId}, gameId: {9724}) {{ name author version }} }}", null, delegate(JToken d)
		{
			object obj;
			if (d == null)
			{
				obj = null;
			}
			else
			{
				JToken obj2 = d[(object)"mod"];
				obj = ((obj2 != null) ? obj2[(object)"name"] : null);
			}
			name = ((string)(JToken)obj) ?? "";
			object obj3;
			if (d == null)
			{
				obj3 = null;
			}
			else
			{
				JToken obj4 = d[(object)"mod"];
				obj3 = ((obj4 != null) ? obj4[(object)"author"] : null);
			}
			author = ((string)(JToken)obj3) ?? "";
			object obj5;
			if (d == null)
			{
				obj5 = null;
			}
			else
			{
				JToken obj6 = d[(object)"mod"];
				obj5 = ((obj6 != null) ? obj6[(object)"version"] : null);
			}
			version = ((string)(JToken)obj5) ?? "";
		}, delegate
		{
		});
		done(name, author, version);
	}

	internal static IEnumerator Query(string query, JObject vars, Action<JToken> ok, Action<string> fail)
	{
		JObject val = new JObject { ["query"] = (JToken)(query) };
		if (vars != null)
		{
			val["variables"] = (JToken)(object)vars;
		}
		UnityWebRequest req = new UnityWebRequest("https://api.nexusmods.com/v2/graphql", "POST");
		try
		{
			req.uploadHandler = (UploadHandler)new UploadHandlerRaw(Encoding.UTF8.GetBytes(((JToken)val).ToString((Formatting)0, Array.Empty<JsonConverter>())));
			req.downloadHandler = (DownloadHandler)new DownloadHandlerBuffer();
			req.SetRequestHeader("Content-Type", "application/json");
			req.SetRequestHeader("Application-Name", "NomadModManager");
			req.SetRequestHeader("Application-Version", "1.17.7");
			req.timeout = 20;
			yield return req.SendWebRequest();
			if ((int)req.result != 1)
			{
				fail("Couldn't reach Nexus Mods (" + req.error + ")");
				yield break;
			}
			JObject val2;
			try
			{
				val2 = JObject.Parse(req.downloadHandler.text);
			}
			catch
			{
				fail("Nexus sent something unexpected");
				yield break;
			}
			JToken obj2 = val2["errors"];
			JArray val3 = (JArray)(object)((obj2 is JArray) ? obj2 : null);
			if (val3 != null && ((JContainer)val3).Count > 0)
			{
				fail("Nexus: " + (string)val3[0][(object)"message"]);
				yield break;
			}
			ok(val2["data"]);
		}
		finally
		{
			((IDisposable)req)?.Dispose();
		}
	}

	private static NexusMod Parse(JToken n)
	{
		return Classified(ParseRaw(n));
	}

	private static NexusMod ParseRaw(JToken n)
	{
		return new NexusMod
		{
			Id = ((int?)n[(object)"modId"]).GetValueOrDefault(),
			Name = Html(((string)n[(object)"name"]) ?? ""),
			Summary = Html(((string)n[(object)"summary"]) ?? "").Replace("<br />", " ").Replace("\n", " ").Trim(),
			Version = (((string)n[(object)"version"]) ?? ""),
			Author = (((string)n[(object)"author"]) ?? ""),
			Downloads = ((long?)n[(object)"downloads"]).GetValueOrDefault(),
			Endorsements = ((long?)n[(object)"endorsements"]).GetValueOrDefault(),
			Thumb = (((string)n[(object)"thumbnailUrl"]) ?? "")
		};
	}

	private static NexusMod Classified(NexusMod m)
	{
		m.Category = Categories.Classify(m.Name, m.Summary);
		return m;
	}

	internal static string Html(string s)
	{
		if (string.IsNullOrEmpty(s) || s.IndexOf('&') < 0)
		{
			return s;
		}
		StringBuilder stringBuilder = new StringBuilder(s.Length);
		for (int i = 0; i < s.Length; i++)
		{
			int num = ((s[i] == '&') ? s.IndexOf(';', i) : (-1));
			if (num > i && num - i <= 10)
			{
				string text = s.Substring(i + 1, num - i - 1);
				string text2 = null;
				switch (text)
				{
				case "amp":
					text2 = "&";
					break;
				case "lt":
					text2 = "<";
					break;
				case "gt":
					text2 = ">";
					break;
				case "quot":
					text2 = "\"";
					break;
				case "apos":
					text2 = "'";
					break;
				case "nbsp":
					text2 = " ";
					break;
				default:
				{
					int result2;
					if (text.StartsWith("#x") && int.TryParse(text.Substring(2), NumberStyles.HexNumber, null, out var result))
					{
						text2 = char.ConvertFromUtf32(result);
					}
					else if (text.StartsWith("#") && int.TryParse(text.Substring(1), out result2))
					{
						text2 = char.ConvertFromUtf32(result2);
					}
					break;
				}
				}
				if (text2 != null)
				{
					stringBuilder.Append(text2);
					i = num;
					continue;
				}
			}
			stringBuilder.Append(s[i]);
		}
		return stringBuilder.ToString();
	}

	public static Texture2D Thumb(MonoBehaviour host, string url)
	{
		if (string.IsNullOrEmpty(url))
		{
			return null;
		}
		if (Thumbs.TryGetValue(url, out var value))
		{
			ThumbUsed[url] = Time.unscaledTime;
			return value;
		}
		if (ThumbLoading.Add(url))
		{
			host.StartCoroutine(LoadThumb(url));
		}
		return null;
	}

	private static void TrimThumbs()
	{
		if (Thumbs.Count <= 160)
		{
			return;
		}
		float now = Time.unscaledTime;
		foreach (string item in (from kv in (from kv in ThumbUsed
				where now - kv.Value > 10f
				orderby kv.Value
				select kv).Take(Thumbs.Count - 160)
			select kv.Key).ToList())
		{
			if (Thumbs.TryGetValue(item, out var value) && (Object)(object)value != (Object)null)
			{
				Object.Destroy((Object)(object)value);
			}
			Thumbs.Remove(item);
			ThumbUsed.Remove(item);
			ThumbLoading.Remove(item);
		}
	}

	public static void ClearThumbs(Func<string, bool> which)
	{
		foreach (string item in Thumbs.Keys.Where(which).ToList())
		{
			if ((Object)(object)Thumbs[item] != (Object)null)
			{
				Object.Destroy((Object)(object)Thumbs[item]);
			}
			Thumbs.Remove(item);
			ThumbUsed.Remove(item);
			ThumbLoading.Remove(item);
		}
		_thumbGen++;
	}

	private static IEnumerator LoadThumb(string url)
	{
		string text = ((_thumbGen > 0) ? (url + (url.Contains("?") ? "&" : "?") + "r=" + _thumbGen) : url);
		UnityWebRequest req = UnityWebRequest.Get(text);
		try
		{
			req.timeout = 20;
			yield return req.SendWebRequest();
			Texture2D tex = null;
			if ((int)req.result == 1)
			{
				byte[] data = req.downloadHandler.data;
				if (WebP.IsWebP(data))
				{
					int w = 0;
					int h = 0;
					Task<byte[]> job = Task.Run(() => WebP.DecodeRaw(data, 640, out w, out h));
					while (!job.IsCompleted)
					{
						yield return null;
					}
					byte[] raw = ((job.Status == TaskStatus.RanToCompletion) ? job.Result : null);
					while (Time.frameCount == _thumbFrame)
					{
						yield return null;
					}
					_thumbFrame = Time.frameCount;
					if (raw != null && w > 0 && h > 0)
					{
						try
						{
							tex = new Texture2D(w, h, (TextureFormat)4, false);
							tex.LoadRawTextureData(raw);
							tex.Apply(false, true);
						}
						catch
						{
							if ((Object)(object)tex != (Object)null)
							{
								Object.Destroy((Object)(object)tex);
							}
							tex = null;
						}
					}
				}
				else
				{
					while (Time.frameCount == _thumbFrame)
					{
						yield return null;
					}
					_thumbFrame = Time.frameCount;
					tex = new Texture2D(2, 2, (TextureFormat)4, false);
					if (!ImageConversion.LoadImage(tex, data))
					{
						Object.Destroy((Object)(object)tex);
						tex = null;
					}
				}
				if ((Object)(object)tex != (Object)null)
				{
					((Texture)tex).wrapMode = (TextureWrapMode)1;
					((Texture)tex).filterMode = (FilterMode)1;
					Object.DontDestroyOnLoad((Object)(object)tex);
					if (((Texture)tex).isReadable)
					{
						try
						{
							tex.Apply(false, true);
						}
						catch
						{
						}
					}
				}
			}
			Thumbs[url] = tex;
			ThumbUsed[url] = Time.unscaledTime;
			TrimThumbs();
		}
		finally
		{
			((IDisposable)req)?.Dispose();
		}
	}
}
