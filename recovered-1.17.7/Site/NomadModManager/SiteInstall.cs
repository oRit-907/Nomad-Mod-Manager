using System.Collections.Generic;

namespace NomadModManager;

internal sealed class SiteInstall
{
	public int Id;

	public int VersionId;

	public string Name = "";

	public string Author = "";

	public string Version = "";

	public List<string> Files = new List<string>();

	public bool Sub;
}
