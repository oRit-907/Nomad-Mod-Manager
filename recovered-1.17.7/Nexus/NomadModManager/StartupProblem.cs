namespace NomadModManager;

internal sealed class StartupProblem
{
	public ProblemKind Kind;

	public string Plugin = "";

	public string Title = "";

	public string Detail = "";

	public string Other = "";

	public bool Blocking;
}
