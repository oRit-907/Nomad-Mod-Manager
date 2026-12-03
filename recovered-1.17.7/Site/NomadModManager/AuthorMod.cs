namespace NomadModManager;

internal sealed class AuthorMod
{
	public string Name = "";

	public string Version = "";

	public string Key = "";

	public int SiteId;

	public int NexusId;

	public string SitePage = "";

	public long SiteDownloads;

	public long SiteEndorsements;

	public long NexusDownloads;

	public long NexusEndorsements;

	public bool OnSite;

	public bool OnNexus;

	public long Updated;

	public long NewDownloads = -1L;

	public long NewEndorsements = -1L;

	public long WeekDownloads = -1L;

	public long WeekEndorsements = -1L;

	public long Downloads => SiteDownloads + NexusDownloads;

	public long Endorsements => SiteEndorsements + NexusEndorsements;

	public string NexusPage => string.Format("https://www.nexusmods.com/{0}/mods/{1}", "nomaddrive", NexusId);
}
