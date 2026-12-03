using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace NomadModManager;

internal static class SitePacks
{
	public static List<SitePack> Mine = new List<SitePack>();

	public static IEnumerator List(Action<List<SitePack>, string> done)
	{
		JObject json = null;
		string err = null;
		yield return Community.GetJson("do=packs", delegate(JObject j)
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
		JToken obj = json["packs"];
		done((from p in ((IEnumerable<JToken>)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray()))).Select(SitePack.Parse)
			where p.Id > 0
			select p).ToList(), null);
	}

	public static IEnumerator Details(int id, Action<SitePack, string> done)
	{
		JObject json = null;
		string err = null;
		yield return Community.GetJson("do=pack&id=" + id, delegate(JObject j)
		{
			json = j;
		}, delegate(string e)
		{
			err = e;
		});
		if (err != null)
		{
			done(null, (err == "Mod not found") ? "That pack isn't there any more." : err);
		}
		else
		{
			done(SitePack.Parse((JToken)(object)json), null);
		}
	}

	public static IEnumerator LoadMine(Action<string> done)
	{
		JObject j = null;
		long code = 0L;
		yield return SiteAccount.Post("account.packs", new Dictionary<string, string>(), delegate(JObject x, long c)
		{
			j = x;
			code = c;
		});
		if (code == 200)
		{
			JObject obj = j;
			JToken obj2 = ((obj != null) ? obj["packs"] : null);
			JArray val = (JArray)(object)((obj2 is JArray) ? obj2 : null);
			if (val != null)
			{
				Mine = ((IEnumerable<JToken>)val).Select(SitePack.Parse).ToList();
				foreach (SitePack item in Mine)
				{
					item.Author = SiteAccount.Name;
				}
				done(null);
				yield break;
			}
		}
		done(Err(j, code, "Couldn't load your packs."));
	}

	public static IEnumerator Create(string name, IEnumerable<int> mods, Action<SitePack, string> done)
	{
		return Change("account.pack.create", new Dictionary<string, string>
		{
			["name"] = name,
			["mods"] = string.Join(",", (mods ?? new int[0]).Select((int i) => i.ToString()).ToArray())
		}, done);
	}

	public static IEnumerator Rename(int id, string name, Action<SitePack, string> done)
	{
		return Change("account.pack.update", new Dictionary<string, string>
		{
			["id"] = id.ToString(),
			["name"] = name
		}, done);
	}

	public static IEnumerator Add(int id, int mod, Action<SitePack, string> done)
	{
		return Change("account.pack.add", new Dictionary<string, string>
		{
			["id"] = id.ToString(),
			["mod"] = mod.ToString()
		}, done);
	}

	public static IEnumerator Remove(int id, int mod, Action<SitePack, string> done)
	{
		return Change("account.pack.remove", new Dictionary<string, string>
		{
			["id"] = id.ToString(),
			["mod"] = mod.ToString()
		}, done);
	}

	public static IEnumerator AddNexus(int id, int nexusId, Action<SitePack, string> done)
	{
		return Change("account.pack.add-nexus", new Dictionary<string, string>
		{
			["id"] = id.ToString(),
			["nexus"] = nexusId.ToString()
		}, done);
	}

	public static IEnumerator RemoveNexus(int id, int nexusId, Action<SitePack, string> done)
	{
		return Change("account.pack.remove-nexus", new Dictionary<string, string>
		{
			["id"] = id.ToString(),
			["nexus"] = nexusId.ToString()
		}, done);
	}

	public static IEnumerator Delete(int id, Action<bool, string> done)
	{
		JObject j = null;
		long code = 0L;
		yield return SiteAccount.Post("account.pack.delete", new Dictionary<string, string> { ["id"] = id.ToString() }, delegate(JObject x, long c)
		{
			j = x;
			code = c;
		});
		if (code != 200)
		{
			done(arg1: false, Err(j, code, "Couldn't delete the pack."));
			yield break;
		}
		Mine.RemoveAll((SitePack p) => p.Id == id);
		done(arg1: true, null);
	}

	public static IEnumerator Subscribe(int id, bool on, Action<bool, bool, string> done)
	{
		JObject j = null;
		long code = 0L;
		yield return SiteAccount.Post("account.pack.subscribe", new Dictionary<string, string>
		{
			["id"] = id.ToString(),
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
			done(arg1: true, ((bool?)j["subscribed"]) ?? on, null);
		}
	}

	private static IEnumerator Change(string what, Dictionary<string, string> form, Action<SitePack, string> done)
	{
		JObject j = null;
		long code = 0L;
		yield return SiteAccount.Post(what, form, delegate(JObject x, long c)
		{
			j = x;
			code = c;
		});
		if (code != 200 || j == null || j["id"] == null)
		{
			done(null, Err(j, code, "Couldn't change the pack."));
			yield break;
		}
		SitePack p = SitePack.Parse((JToken)(object)j);
		p.Author = SiteAccount.Name;
		Mine.RemoveAll((SitePack x) => x.Id == p.Id);
		Mine.Insert(0, p);
		done(p, null);
	}

	private static string Err(JObject j, long code, string fallback)
	{
		string text = (string)((j != null) ? j["error"] : null);
		if (text == null)
		{
			switch (code)
			{
			default:
				return fallback;
			case 401L:
				return "Sign in to your website account first.";
			case 0L:
				break;
			}
			text = "Couldn't reach " + Community.HostName + ".";
		}
		return text;
	}
}
