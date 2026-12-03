using Newtonsoft.Json.Linq;

namespace NomadModManager;

internal sealed class SiteMod
{
	public int Id;

	public string Name = "";

	public string Summary = "";

	public string Category = "Miscellaneous";

	public string Author = "";

	public string Version = "";

	public int VersionId;

	public int Downloads;

	public int Endorsements;

	public int NexusId;

	public long Updated;

	public string Thumb = "";

	public string Page = "";

	public string Card = "";

	public string Header = "";

	public static SiteMod Parse(JToken t)
	{
		return new SiteMod
		{
			Id = ((int?)t[(object)"id"]).GetValueOrDefault(),
			Name = (((string)t[(object)"name"]) ?? ""),
			Summary = (((string)t[(object)"summary"]) ?? ""),
			Category = (((string)t[(object)"category"]) ?? "Miscellaneous"),
			Author = (((string)t[(object)"author"]) ?? ""),
			Version = (((string)t[(object)"version"]) ?? ""),
			NexusId = ((int?)t[(object)"nexusId"]).GetValueOrDefault(),
			VersionId = ((int?)t[(object)"versionId"]).GetValueOrDefault(),
			Downloads = ((int?)t[(object)"downloads"]).GetValueOrDefault(),
			Endorsements = ((int?)t[(object)"endorsements"]).GetValueOrDefault(),
			Updated = ((long?)t[(object)"updated"]).GetValueOrDefault(),
			Thumb = (((string)t[(object)"thumb"]) ?? ""),
			Card = (((string)t[(object)"card"]) ?? ""),
			Header = (((string)t[(object)"header"]) ?? ""),
			Page = (((string)t[(object)"page"]) ?? "")
		};
	}
}
