namespace NomadModManager;

internal enum ProblemKind
{
	MissingDependency,
	DependencyNotLoaded,
	Incompatible,
	NewerCopy,
	WrongProcess,
	StrippedUnity,
	Error,
	Conflict
}
