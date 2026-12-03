using System;
using System.Collections.Generic;

namespace NomadModManager;

internal sealed class Profile
{
	public string Name = "";

	public DateTime Saved;

	public List<ProfileMod> On = new List<ProfileMod>();
}
