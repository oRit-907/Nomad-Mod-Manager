using System;
using System.Collections.Generic;

namespace NomadModManager;

internal sealed class NexusDetails
{
	public NexusMod Mod;

	public string Description = "";

	public string Picture = "";

	public DateTime Updated;

	public readonly List<KeyValuePair<string, string>> Images = new List<KeyValuePair<string, string>>();

	public readonly List<NexusFile> Files = new List<NexusFile>();

	public readonly List<NexusRequirement> Requirements = new List<NexusRequirement>();
}
