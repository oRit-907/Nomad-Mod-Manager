namespace NomadModManager;

internal enum ModState
{
	Running,
	StartedNow,
	Disabled,
	Settling,
	NeedsRestart,
	WillDisable,
	WillEnable,
	WillRemove,
	Library,
	NotLoaded,
	Failed
}
