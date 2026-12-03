using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;

namespace NomadModManager;

internal static class PatcherNames
{
	public static bool ModFilesInstalled
	{
		get
		{
			if (!File.Exists(P("NomadModManager.ModFiles.dll")) && !File.Exists(P("NomadModManager.Patcher.dll")))
			{
				return ModFilesLoaded;
			}
			return true;
		}
	}

	private static bool ModFilesLoaded
	{
		get
		{
			try
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly in assemblies)
				{
					string name;
					try
					{
						name = assembly.GetName().Name;
					}
					catch
					{
						continue;
					}
					if (name == "NomadModManager.ModFiles" || name == "NomadModManager.Patcher")
					{
						return true;
					}
				}
			}
			catch
			{
			}
			return false;
		}
	}

	private static string P(string rel)
	{
		return Path.Combine(Paths.PatcherPluginPath, rel);
	}

	public static void Tidy()
	{
		Old("NomadModManager.ModFiles.dll", "NomadModManager.Patcher.dll");
		Old(Path.Combine("NomadModFiles", "NomadModFiles.dll"), Path.Combine("NomadModChanges", "NomadModChanges.Patcher.dll"));
		Old(Path.Combine("NomadUnityEngine", "NomadUnityEngine.dll"), Path.Combine("NomadUnityCompat", "NomadUnityCompat.dll"));
		static void Old(string newRel, string oldRel)
		{
			try
			{
				if (File.Exists(P(newRel)) && File.Exists(P(oldRel)))
				{
					File.Delete(P(oldRel));
					ManualLogSource log = ModManagerPlugin.Log;
					if (log != null)
					{
						log.LogInfo((object)("Removed the old patcher " + oldRel + " (now " + newRel + ")."));
					}
				}
			}
			catch
			{
			}
		}
	}
}
