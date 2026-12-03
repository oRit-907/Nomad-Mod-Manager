using System;
using System.Collections.Generic;

namespace NomadModManager;

internal sealed class DropReport
{
	public DateTime When;

	public string Host = "";

	public string Title = "";

	public string Why = "";

	public float Seconds;

	public List<string> Fixes = new List<string>();

	public LobbyInfo HostInfo;

	public List<string> Log = new List<string>();
}
