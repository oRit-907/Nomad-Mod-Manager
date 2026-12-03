using System.Text.RegularExpressions;

namespace NomadModManager;

internal static class Categories
{
	public const string Misc = "Miscellaneous";

	private static readonly (string Name, Regex Match)[] Rules;

	public static readonly string[] Order;

	static Categories()
	{
		Rules = new(string, Regex)[9]
		{
			("Tools & Frameworks", R("bepinex|downloader|mod ?sync|vortex|framework|\\bsdk\\b|mod menu|mod manager|modmenu|loader|\\bfixes\\b")),
			("Cheats", R("cheat|trainer|spawner|spawn menu|god ?mode|\\bfly|noclip|infinite|飞行")),
			("Multiplayer", R("multiplayer|co-?op|more ?players|lobby|playername|player name|together|玩家")),
			("HUD & Interface", R("\\bhud\\b|\\bmap\\b|minimap|compass|overlay|\\bui\\b|interface|highlight|hotbar|dashboard|odometer|menu")),
			("Vehicles & Driving", R("vehicle|\\brv\\b|\\bcar\\b|\\bvan\\b|\\bbus\\b|gearbox|cruise|\\btow\\b|autopilot|steering|\\bwheel|pedal|shifter|engine|turbo|headlight|driving|自动驾驶")),
			("Building & Placement", R("placement|place any|place every|\\bplace\\b|build|restoration|spray|paint|polish|摆放|喷漆|打磨|抛光")),
			("Gameplay", R("wildlife|animal|zombie|weapon|rifle|biome|realism|weather|market|survival|loot|hunger|thirst|sleep|world|economy|coins|chest|宝箱")),
			("Items & Decor", R("\\bitems?\\b|lamp|light\\b|pillow|plush|blahaj|blåhaj|boombox|radio|music|furniture|decor|poster|neon|cigar|e-cig|sink|shower|toilet|water tank|wardrobe|outfit|cloth")),
			("Graphics & Performance", R("graphic|lighting|reflection|performance|fps|texture|shader|visual"))
		};
		Order = new string[Rules.Length + 1];
		for (int i = 0; i < Rules.Length; i++)
		{
			Order[i] = Rules[i].Name;
		}
		Order[Rules.Length] = "Miscellaneous";
	}

	private static Regex R(string pattern)
	{
		return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	public static string Classify(string name, string summary)
	{
		string[] array = new string[2] { name, summary };
		foreach (string text in array)
		{
			if (string.IsNullOrEmpty(text))
			{
				continue;
			}
			(string, Regex)[] rules = Rules;
			for (int j = 0; j < rules.Length; j++)
			{
				(string, Regex) tuple = rules[j];
				var (result, _) = tuple;
				if (tuple.Item2.IsMatch(text))
				{
					return result;
				}
			}
		}
		return "Miscellaneous";
	}

	public static int Rank(string category)
	{
		for (int i = 0; i < Order.Length; i++)
		{
			if (Order[i] == category)
			{
				return i;
			}
		}
		return Order.Length;
	}
}
