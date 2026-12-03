using System;
using System.Collections.Generic;

namespace NomadModManager;

internal sealed class NexusFile
{
	public int Id;

	public string Name = "";

	public string Version = "";

	public string Category = "";

	public string Description = "";

	public DateTime Date;

	public long Size;

	public bool Primary;

	public List<string> Changelog = new List<string>();

	public bool IsCurrent
	{
		get
		{
			if (!(Category == "MAIN") && !(Category == "OPTIONAL") && !(Category == "UPDATE"))
			{
				return Category == "MISCELLANEOUS";
			}
			return true;
		}
	}
}
