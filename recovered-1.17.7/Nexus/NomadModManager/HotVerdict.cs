using System.Collections.Generic;
using BepInEx;

namespace NomadModManager;

internal sealed class HotVerdict
{
	public string Dll;

	public bool CanLoad;

	public bool NotAPlugin;

	public bool WrongGame;

	public string Reason = "";

	public bool Fresh;

	public readonly List<PluginInfo> Plugins = new List<PluginInfo>();
}
