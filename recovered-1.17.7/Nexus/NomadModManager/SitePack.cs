using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace NomadModManager;

internal sealed class SitePack
{
	public int Id;

	public int Mods;

	public int Subscribers;

	public string Name = "";

	public string Summary = "";

	public string Author = "";

	public string Page = "";

	public string Description = "";

	public bool Live = true;

	public bool Subscribed;

	public long Updated;

	public List<string> Pictures = new List<string>();

	public List<int> ModIds = new List<int>();

	public List<SiteMod> ModList = new List<SiteMod>();

	public List<PackNexus> Nexus = new List<PackNexus>();

	public static SitePack Parse(JToken t)
	{
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		SitePack sitePack = new SitePack
		{
			Id = ((int?)t[(object)"id"]).GetValueOrDefault(),
			Name = (((string)t[(object)"name"]) ?? ""),
			Summary = (((string)t[(object)"summary"]) ?? ""),
			Author = (((string)t[(object)"author"]) ?? ""),
			Page = (((string)t[(object)"page"]) ?? ""),
			Description = (((string)t[(object)"descriptionText"]) ?? ""),
			Mods = ((int?)t[(object)"mods"]).GetValueOrDefault(),
			Subscribers = ((int?)t[(object)"subscribers"]).GetValueOrDefault(),
			Updated = ((long?)t[(object)"updated"]).GetValueOrDefault(),
			Live = (((bool?)t[(object)"live"]) ?? true),
			Subscribed = ((bool?)t[(object)"subscribed"] == true)
		};
		JToken obj = t[(object)"pictures"];
		foreach (JToken item in (JArray)(((object)((obj is JArray) ? obj : null)) ?? ((object)new JArray())))
		{
			sitePack.Pictures.Add(((string)item) ?? "");
		}
		JToken obj2 = t[(object)"modIds"];
		foreach (JToken item2 in (JArray)(((object)((obj2 is JArray) ? obj2 : null)) ?? ((object)new JArray())))
		{
			sitePack.ModIds.Add(((int?)item2).GetValueOrDefault());
		}
		JToken obj3 = t[(object)"modList"];
		foreach (JToken item3 in (JArray)(((object)((obj3 is JArray) ? obj3 : null)) ?? ((object)new JArray())))
		{
			sitePack.ModList.Add(SiteMod.Parse(item3));
		}
		if (sitePack.ModIds.Count > 0 && sitePack.Mods == 0)
		{
			sitePack.Mods = sitePack.ModIds.Count;
		}
		JToken obj4 = t[(object)"nexus"];
		foreach (JToken item4 in (JArray)(((object)((obj4 is JArray) ? obj4 : null)) ?? ((object)new JArray())))
		{
			sitePack.Nexus.Add(new PackNexus
			{
				Id = ((int?)item4[(object)"id"]).GetValueOrDefault(),
				Name = (((string)item4[(object)"name"]) ?? ""),
				Author = (((string)item4[(object)"author"]) ?? ""),
				Thumb = (((string)item4[(object)"thumb"]) ?? "")
			});
		}
		sitePack.Nexus.RemoveAll((PackNexus n) => n.Id <= 0);
		if (sitePack.ModList.Count > 0 || sitePack.Nexus.Count > 0)
		{
			sitePack.Mods = sitePack.ModList.Count + sitePack.Nexus.Count;
		}
		return sitePack;
	}
}
