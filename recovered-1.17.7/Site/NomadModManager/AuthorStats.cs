using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NomadModManager;

internal static class AuthorStats
{
	public static readonly List<AuthorMod> Mods = new List<AuthorMod>();

	public static string Error = "";

	public static string NexusNote = "";

	public static DateTime LoadedAt;

	public static long TotalDownloads;

	public static long TotalEndorsements;

	public static long NewDownloads;

	public static long NewEndorsements;

	public static long WeekDownloads;

	public static long WeekEndorsements;

	public static DateTime? ComparedWith;

	private static JObject _file;

	private static bool _comparedThisSession;

	private static JObject _sessionBase;

	public static bool Loading { get; private set; }

	public static bool Loaded { get; private set; }

	private static string FilePath => Path.Combine(Pending.Dir(Paths.GameRootPath), "author-stats.json");

	public static bool Visible => Names().Count > 0;

	public static List<string> Names()
	{
		List<string> list = new List<string>();
		string[] array = (ModManagerPlugin.I?.AuthorNames?.Value ?? "").Split(',', ';');
		foreach (string text in array)
		{
			if (text.Trim().Length > 0)
			{
				list.Add(text.Trim());
			}
		}
		if (list.Count == 0 && SiteAccount.Has && SiteAccount.Name.Trim().Length > 0)
		{
			list.Add(SiteAccount.Name.Trim());
		}
		return list.Distinct<string>(StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static bool IsMine(string author, List<string> names)
	{
		if (!string.IsNullOrEmpty(author))
		{
			return names.Any((string n) => string.Equals(n, author.Trim(), StringComparison.OrdinalIgnoreCase));
		}
		return false;
	}

	public static IEnumerator Load(bool force)
	{
		if (Loading || (!force && Loaded && (DateTime.Now - LoadedAt).TotalMinutes < 10.0))
		{
			yield break;
		}
		Loading = true;
		Error = "";
		NexusNote = "";
		try
		{
			List<string> names = Names();
			if (names.Count == 0)
			{
				Error = "Add your author name in Settings › Author › MyNames (or sign in to the website).";
				yield break;
			}
			List<AuthorMod> found = new List<AuthorMod>();
			string siteErr = null;
			for (int page = 1; page <= 25; page++)
			{
				JObject json = null;
				string err = null;
				yield return Community.GetJson("do=mods&per=48&sort=updated&page=" + page, delegate(JObject j)
				{
					json = j;
				}, delegate(string e)
				{
					err = e;
				});
				if (err != null)
				{
					siteErr = err;
					break;
				}
				JToken obj = json["mods"];
				JArray val = (JArray)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray()));
				foreach (JToken item in val)
				{
					SiteMod siteMod = SiteMod.Parse(item);
					if (siteMod.Id > 0 && IsMine(siteMod.Author, names))
					{
						found.Add(new AuthorMod
						{
							Name = siteMod.Name,
							Version = siteMod.Version,
							SiteId = siteMod.Id,
							NexusId = siteMod.NexusId,
							SitePage = siteMod.Page,
							OnSite = true,
							SiteDownloads = siteMod.Downloads,
							SiteEndorsements = siteMod.Endorsements,
							Updated = siteMod.Updated
						});
					}
				}
				int valueOrDefault = ((int?)json["total"]).GetValueOrDefault();
				if (((JContainer)val).Count == 0 || page * 48 >= valueOrDefault)
				{
					break;
				}
			}
			if (siteErr != null)
			{
				Error = "The website: " + siteErr;
			}
			Dictionary<int, JToken> nexus = new Dictionary<int, JToken>();
			string nexusErr = null;
			foreach (string item2 in names)
			{
				bool ok = false;
				yield return NexusByAuthor(item2, delegate(List<JToken> list2)
				{
					ok = true;
					foreach (JToken item3 in list2)
					{
						nexus[((int?)item3[(object)"modId"]).GetValueOrDefault()] = item3;
					}
				}, delegate(string e)
				{
					nexusErr = e;
				});
				if (!ok)
				{
					break;
				}
			}
			if (nexusErr != null || nexus.Count == 0)
			{
				nexusErr = null;
				yield return NexusScan(names, delegate(List<JToken> list2)
				{
					foreach (JToken item4 in list2)
					{
						nexus[((int?)item4[(object)"modId"]).GetValueOrDefault()] = item4;
					}
				}, delegate(string e)
				{
					nexusErr = e;
				});
			}
			List<int> list = (from f in found
				where f.NexusId > 0 && !nexus.ContainsKey(f.NexusId)
				select f.NexusId).Distinct().ToList();
			if (list.Count > 0)
			{
				JToken data = null;
				string query = "query {" + string.Join("", (from id in list.Take(40)
					select $" m{id}: mod(modId: {id}, gameId: {9724}) {{ modId name version author downloads endorsements updatedAt }}").ToArray()) + " }";
				yield return Nexus.Query(query, null, delegate(JToken d)
				{
					data = d;
				}, delegate(string e)
				{
					nexusErr = nexusErr ?? e;
				});
				JToken obj2 = data;
				JObject val2 = (JObject)(object)((obj2 is JObject) ? obj2 : null);
				if (val2 != null)
				{
					foreach (JProperty item5 in val2.Properties())
					{
						JToken value = item5.Value;
						JObject val3 = (JObject)(object)((value is JObject) ? value : null);
						if (val3 != null)
						{
							nexus[((int?)val3["modId"]).GetValueOrDefault()] = (JToken)(object)val3;
						}
					}
				}
			}
			if (nexusErr != null)
			{
				NexusNote = "Nexus Mods: " + nexusErr;
			}
			foreach (KeyValuePair<int, JToken> kv in nexus)
			{
				if (kv.Key <= 0)
				{
					continue;
				}
				JToken value2 = kv.Value;
				string name = Nexus.Html(((string)value2[(object)"name"]) ?? "");
				AuthorMod authorMod = found.FirstOrDefault((AuthorMod f) => f.NexusId == kv.Key) ?? found.FirstOrDefault((AuthorMod f) => f.NexusId == 0 && ModCatalog.NameKey(f.Name) == ModCatalog.NameKey(name));
				if (authorMod == null)
				{
					authorMod = new AuthorMod
					{
						Name = name,
						Version = (((string)value2[(object)"version"]) ?? "")
					};
					found.Add(authorMod);
				}
				authorMod.NexusId = kv.Key;
				authorMod.OnNexus = true;
				authorMod.NexusDownloads = ((long?)value2[(object)"downloads"]).GetValueOrDefault();
				authorMod.NexusEndorsements = ((long?)value2[(object)"endorsements"]).GetValueOrDefault();
				if (DateTime.TryParse((string)value2[(object)"updatedAt"], out var result))
				{
					long num = (long)(result.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
					if (num > authorMod.Updated)
					{
						authorMod.Updated = num;
					}
				}
				if (!authorMod.OnSite && authorMod.Version.Length == 0)
				{
					authorMod.Version = ((string)value2[(object)"version"]) ?? "";
				}
			}
			foreach (AuthorMod item6 in found)
			{
				item6.Key = ((item6.SiteId > 0) ? ("s" + item6.SiteId) : ("n" + item6.NexusId));
			}
			Compare(found);
			Mods.Clear();
			Mods.AddRange(found.OrderByDescending((AuthorMod m) => m.Downloads));
			TotalDownloads = Mods.Sum((AuthorMod m) => m.Downloads);
			TotalEndorsements = Mods.Sum((AuthorMod m) => m.Endorsements);
			Loaded = true;
			LoadedAt = DateTime.Now;
			if (found.Count == 0 && Error.Length == 0)
			{
				Error = "No mods found under " + string.Join(", ", names.ToArray()) + ". Check the names in Settings › Author › MyNames.";
			}
		}
		finally
		{
			Loading = false;
		}
		if (SiteAccount.Has)
		{
			yield return SiteAccount.Refresh();
		}
	}

	private static IEnumerator NexusByAuthor(string name, Action<List<JToken>> ok, Action<string> fail)
	{
		List<JToken> result = new List<JToken>();
		for (int offset = 0; offset < 500; offset += 50)
		{
			JObject val = new JObject
			{
				["gameDomainName"] = (JToken)new JArray((object)new JObject
				{
					["value"] = (JToken)("nomaddrive"),
					["op"] = (JToken)("EQUALS")
				}),
				["author"] = (JToken)new JArray((object)new JObject
				{
					["value"] = (JToken)(name),
					["op"] = (JToken)("WILDCARD")
				})
			};
			JObject vars = new JObject
			{
				["f"] = (JToken)(object)val,
				["o"] = (JToken)(offset),
				["c"] = (JToken)(50)
			};
			JToken data = null;
			string err = null;
			yield return Nexus.Query("query($f: ModsFilter, $o: Int, $c: Int) { mods(filter: $f, offset: $o, count: $c) { totalCount nodes { modId name version author downloads endorsements updatedAt } } }", vars, delegate(JToken d)
			{
				data = d;
			}, delegate(string e)
			{
				err = e;
			});
			if (err != null)
			{
				fail(err);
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
			JArray val2 = (JArray)(((obj2 is JArray) ? obj2 : null) ?? ((object)new JArray()));
			result.AddRange(((IEnumerable<JToken>)val2).Where((JToken n) => string.Equals((((string)n[(object)"author"]) ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase)));
			JToken obj4 = data;
			object obj5;
			if (obj4 == null)
			{
				obj5 = null;
			}
			else
			{
				JToken obj6 = obj4[(object)"mods"];
				obj5 = ((obj6 != null) ? obj6[(object)"totalCount"] : null);
			}
			int valueOrDefault = ((int?)(JToken)obj5).GetValueOrDefault();
			if (((JContainer)val2).Count < 50 || offset + 50 >= valueOrDefault)
			{
				break;
			}
		}
		ok(result);
	}

	private static IEnumerator NexusScan(List<string> names, Action<List<JToken>> ok, Action<string> fail)
	{
		List<JToken> result = new List<JToken>();
		for (int offset = 0; offset < 400; offset += 50)
		{
			JObject val = new JObject { ["gameDomainName"] = (JToken)new JArray((object)new JObject
			{
				["value"] = (JToken)("nomaddrive"),
				["op"] = (JToken)("EQUALS")
			}) };
			JObject vars = new JObject
			{
				["f"] = (JToken)(object)val,
				["s"] = (JToken)new JArray((object)new JObject { ["updatedAt"] = (JToken)new JObject { ["direction"] = (JToken)("DESC") } }),
				["o"] = (JToken)(offset),
				["c"] = (JToken)(50)
			};
			JToken data = null;
			string err = null;
			yield return Nexus.Query("query($f: ModsFilter, $s: [ModsSort!], $o: Int, $c: Int) { mods(filter: $f, sort: $s, offset: $o, count: $c) { totalCount nodes { modId name version author downloads endorsements updatedAt } } }", vars, delegate(JToken d)
			{
				data = d;
			}, delegate(string e)
			{
				err = e;
			});
			if (err != null)
			{
				fail(err);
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
			JArray val2 = (JArray)(((obj2 is JArray) ? obj2 : null) ?? ((object)new JArray()));
			result.AddRange(((IEnumerable<JToken>)val2).Where((JToken n) => IsMine((string)n[(object)"author"], names)));
			JToken obj4 = data;
			object obj5;
			if (obj4 == null)
			{
				obj5 = null;
			}
			else
			{
				JToken obj6 = obj4[(object)"mods"];
				obj5 = ((obj6 != null) ? obj6[(object)"totalCount"] : null);
			}
			int valueOrDefault = ((int?)(JToken)obj5).GetValueOrDefault();
			if (((JContainer)val2).Count < 50 || offset + 50 >= valueOrDefault)
			{
				break;
			}
		}
		ok(result);
	}

	private static JObject ReadFile()
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Expected O, but got Unknown
		if (_file != null)
		{
			return _file;
		}
		try
		{
			if (File.Exists(FilePath))
			{
				_file = JObject.Parse(File.ReadAllText(FilePath));
			}
		}
		catch
		{
		}
		object obj2 = _file;
		if (obj2 == null)
		{
			JObject val = new JObject();
			_file = val;
			obj2 = (object)val;
		}
		return (JObject)obj2;
	}

	private static void Compare(List<AuthorMod> mods)
	{
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Expected O, but got Unknown
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Expected O, but got Unknown
		JObject val = ReadFile();
		if (!_comparedThisSession)
		{
			_comparedThisSession = true;
			JToken obj = val["last"];
			_sessionBase = (JObject)(object)((obj is JObject) ? obj : null);
			if (DateTime.TryParse((string)val["lastAt"], out var result))
			{
				ComparedWith = result;
			}
			else
			{
				ComparedWith = null;
			}
		}
		string today = DateTime.Now.ToString("yyyy-MM-dd");
		JToken obj2 = val["days"];
		JObject val2 = (JObject)(((object)((obj2 is JObject) ? obj2 : null)) ?? ((object)new JObject()));
		JObject val3 = null;
		foreach (JProperty item in from p in val2.Properties()
			orderby p.Name descending
			select p)
		{
			if (string.CompareOrdinal(item.Name, DateTime.Now.AddDays(-7.0).ToString("yyyy-MM-dd")) <= 0)
			{
				JToken value = item.Value;
				val3 = (JObject)(object)((value is JObject) ? value : null);
				break;
			}
		}
		if (val3 == null)
		{
			JProperty? obj3 = ((IEnumerable<JProperty>)(from p in val2.Properties()
				orderby p.Name
				select p)).FirstOrDefault((Func<JProperty, bool>)((JProperty p) => p.Name != today));
			JToken obj4 = ((obj3 != null) ? obj3.Value : null);
			val3 = (JObject)(object)((obj4 is JObject) ? obj4 : null);
		}
		NewDownloads = (NewEndorsements = (WeekDownloads = (WeekEndorsements = 0L)));
		JObject val4 = new JObject();
		foreach (AuthorMod mod in mods)
		{
			val4[mod.Key] = (JToken)new JArray(new object[2] { mod.Downloads, mod.Endorsements });
			JObject sessionBase = _sessionBase;
			JToken obj5 = ((sessionBase != null) ? sessionBase[mod.Key] : null);
			JArray val5 = (JArray)(object)((obj5 is JArray) ? obj5 : null);
			if (val5 != null && ((JContainer)val5).Count >= 2)
			{
				mod.NewDownloads = Math.Max(0L, mod.Downloads - (long)val5[0]);
				mod.NewEndorsements = Math.Max(0L, mod.Endorsements - (long)val5[1]);
				NewDownloads += mod.NewDownloads;
				NewEndorsements += mod.NewEndorsements;
			}
			JToken obj6 = ((val3 != null) ? val3[mod.Key] : null);
			JArray val6 = (JArray)(object)((obj6 is JArray) ? obj6 : null);
			if (val6 != null && ((JContainer)val6).Count >= 2)
			{
				mod.WeekDownloads = Math.Max(0L, mod.Downloads - (long)val6[0]);
				mod.WeekEndorsements = Math.Max(0L, mod.Endorsements - (long)val6[1]);
				WeekDownloads += mod.WeekDownloads;
				WeekEndorsements += mod.WeekEndorsements;
			}
		}
		val2[today] = (JToken)(object)val4;
		foreach (JProperty item2 in (from p in val2.Properties()
			orderby p.Name descending
			select p).Skip(40).ToList())
		{
			((JToken)item2).Remove();
		}
		val["days"] = (JToken)(object)val2;
		val["last"] = (JToken)(object)val4;
		val["lastAt"] = (JToken)(DateTime.Now.ToString("o"));
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			File.WriteAllText(FilePath, ((JToken)val).ToString((Formatting)0, Array.Empty<JsonConverter>()));
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("My mods: couldn't save author-stats.json: " + ex.Message));
		}
	}
}
