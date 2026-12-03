namespace NomadModManager;

internal sealed class SharedMod
{
	public int Id;

	public string Version = "";

	public string Name = "";

	public int SiteId;

	public int SiteVersionId;

	public bool Net;

	public string Key
	{
		get
		{
			if (Id <= 0)
			{
				if (SiteId <= 0 || Name.Length != 0)
				{
					return "~" + ModCatalog.NameKey(Name);
				}
				return "s" + SiteId;
			}
			return "#" + Id;
		}
	}
}
