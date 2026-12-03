using System.Collections.Generic;

namespace NomadModManager;

internal sealed class SiteDetails
{
	public SiteMod Mod;

	public string Description = "";

	public string Requirements = "";

	public List<SiteVersion> Versions = new List<SiteVersion>();

	public List<SiteRequirement> Requires = new List<SiteRequirement>();

	public List<KeyValuePair<string, string>> Images = new List<KeyValuePair<string, string>>();

	public bool Endorsed;

	public bool Mine;

	public bool Subscribed;

	public bool BugReports = true;
}
