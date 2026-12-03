namespace NomadModManager;

internal sealed class NexusMod
{
	public int Id;

	public string Name = "";

	public string Summary = "";

	public string Version = "";

	public string Author = "";

	public long Downloads;

	public long Endorsements;

	public string Thumb = "";

	public bool Hidden;

	public string Category = "";

	public string PageUrl => string.Format("https://www.nexusmods.com/{0}/mods/{1}", "nomaddrive", Id);
}
