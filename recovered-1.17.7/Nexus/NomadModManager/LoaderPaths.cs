using System;
using System.IO;
using System.Reflection;
using BepInEx;

namespace NomadModManager;

internal static class LoaderPaths
{
	public const string BepInExDir = "BepInEx";

	public const string IgniteDir = "IgniteLoader";

	private static string _dir;

	private static int _ignite = -1;

	public static string Dir
	{
		get
		{
			if (_dir != null)
			{
				return _dir;
			}
			string text = null;
			try
			{
				string bepInExRootPath = Paths.BepInExRootPath;
				if (!string.IsNullOrEmpty(bepInExRootPath))
				{
					text = Path.GetFileName(bepInExRootPath.TrimEnd('\\', '/'));
				}
			}
			catch
			{
			}
			return _dir = (string.IsNullOrEmpty(text) ? "BepInEx" : text);
		}
	}

	public static bool IsIgnite
	{
		get
		{
			if (_ignite >= 0)
			{
				return _ignite == 1;
			}
			bool flag = false;
			try
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly in assemblies)
				{
					try
					{
						if (assembly.GetName().Name == "IgniteLoader")
						{
							flag = true;
							break;
						}
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
			if (!flag && Dir.Equals("IgniteLoader", StringComparison.OrdinalIgnoreCase))
			{
				flag = true;
			}
			_ignite = (flag ? 1 : 0);
			return flag;
		}
	}

	public static string Name
	{
		get
		{
			if (!IsIgnite)
			{
				return "BepInEx";
			}
			return "Ignite Loader";
		}
	}

	public static string Version
	{
		get
		{
			try
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				for (int i = 0; i < assemblies.Length; i++)
				{
					AssemblyName name = assemblies[i].GetName();
					if (name.Name == "IgniteLoader")
					{
						return "v" + name.Version.ToString(3);
					}
				}
				return "v" + typeof(Paths).Assembly.GetName().Version;
			}
			catch
			{
				return "Installed";
			}
		}
	}

	public static string Plugins => Dir + "/plugins";

	public static string PluginsShown => Dir + "\\plugins";

	public static string LogShown => Dir + "\\LogOutput.log";

	public static bool IsLoaderDirName(string s)
	{
		if (!s.Equals("BepInEx", StringComparison.OrdinalIgnoreCase) && !s.Equals("IgniteLoader", StringComparison.OrdinalIgnoreCase))
		{
			return s.Equals("NomadLoader", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static string ToBepInExLayout(string rel)
	{
		int num = rel.IndexOf('/');
		if (!IsLoaderDirName((num < 0) ? rel : rel.Substring(0, num)))
		{
			return rel;
		}
		return "BepInEx" + ((num < 0) ? "" : rel.Substring(num));
	}

	public static string Map(string rel)
	{
		rel = Pending.Norm(rel);
		if (Dir.Equals("BepInEx", StringComparison.OrdinalIgnoreCase))
		{
			return rel;
		}
		if (rel.Equals("BepInEx", StringComparison.OrdinalIgnoreCase))
		{
			return Dir;
		}
		if (rel.StartsWith("BepInEx/", StringComparison.OrdinalIgnoreCase))
		{
			return Dir + rel.Substring("BepInEx".Length);
		}
		return rel;
	}

	public static string Here(string rel)
	{
		return Map(ToBepInExLayout(Pending.Norm(rel ?? "")));
	}

	public static bool InLoader(string rel)
	{
		return Pending.Norm(rel).StartsWith(Dir + "/", StringComparison.OrdinalIgnoreCase);
	}

	public static string[] OtherLoaderData(string gameRoot)
	{
		if (Dir.Equals("BepInEx", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return new string[1] { Path.Combine(Path.Combine(Path.Combine(Path.Combine(gameRoot, "BepInEx"), "plugins"), "NomadModManager"), "data") };
	}
}
