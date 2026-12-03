using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using Mono.Cecil;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class Bep
{
	public sealed class Other
	{
		public string Guid = "";

		public string Name = "";

		public string Version = "";

		public string Location = "";

		public bool Running;
	}

	public const int Major = 5;

	private static List<Other> _others = new List<Other>();

	private static float _othersAt = -100f;

	public static Dictionary<string, PluginInfo> Plugins => Chainloader.PluginInfos;

	public static GameObject Manager => Chainloader.ManagerObject;

	public static List<Other> OtherPlugins
	{
		get
		{
			if (Time.realtimeSinceStartup - _othersAt < 2f)
			{
				return _others;
			}
			_othersAt = Time.realtimeSinceStartup;
			List<Other> list = new List<Other>();
			try
			{
				IDictionary dictionary = null;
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
					if (!(name != "BepInEx.Unity.Mono"))
					{
						object obj2 = assembly.GetType("BepInEx.Unity.Mono.Bootstrap.UnityChainloader")?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null, null);
						dictionary = obj2?.GetType().GetProperty("Plugins", BindingFlags.Instance | BindingFlags.Public)?.GetValue(obj2, null) as IDictionary;
						if (dictionary != null)
						{
							break;
						}
					}
				}
				if (dictionary != null)
				{
					foreach (object value in dictionary.Values)
					{
						if (value != null)
						{
							Type type = value.GetType();
							object obj3 = type.GetProperty("Metadata")?.GetValue(value, null);
							if (obj3 != null)
							{
								Type type2 = obj3.GetType();
								list.Add(new Other
								{
									Guid = ((type2.GetProperty("GUID")?.GetValue(obj3, null) as string) ?? ""),
									Name = ((type2.GetProperty("Name")?.GetValue(obj3, null) as string) ?? ""),
									Version = (type2.GetProperty("Version")?.GetValue(obj3, null)?.ToString() ?? ""),
									Location = ((type.GetProperty("Location")?.GetValue(value, null) as string) ?? ""),
									Running = (type.GetProperty("Instance")?.GetValue(value, null) != null)
								});
							}
						}
					}
				}
			}
			catch
			{
			}
			return _others = list;
		}
	}

	public static PluginInfo ToPluginInfo(TypeDefinition type, string dll)
	{
		return Chainloader.ToPluginInfo(type);
	}

	public static bool VersionOk(BepInDependency d, PluginInfo have)
	{
		if (!(d.MinimumVersion == null))
		{
			return have.Metadata.Version >= d.MinimumVersion;
		}
		return true;
	}

	public static IDictionary OtherDict(out GameObject manager)
	{
		manager = null;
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
				if (name != "BepInEx.Unity.Mono")
				{
					continue;
				}
				Type type = assembly.GetType("BepInEx.Unity.Mono.Bootstrap.UnityChainloader");
				if (type == null)
				{
					continue;
				}
				object obj2 = type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null, null);
				if (obj2?.GetType().GetProperty("Plugins", BindingFlags.Instance | BindingFlags.Public)?.GetValue(obj2, null) is IDictionary result)
				{
					PropertyInfo propertyInfo = type.GetProperty("ManagerObject", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) ?? obj2.GetType().GetProperty("ManagerObject", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					object obj3;
					if ((object)propertyInfo == null)
					{
						obj3 = null;
					}
					else
					{
						MethodInfo? getMethod = propertyInfo.GetGetMethod(nonPublic: true);
						obj3 = propertyInfo.GetValue(((object)getMethod != null && getMethod.IsStatic) ? null : obj2, null);
					}
					manager = (GameObject)((obj3 is GameObject) ? obj3 : null);
					return result;
				}
			}
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("Reading BepInEx 6's plugin list: " + ex.Message));
		}
		return null;
	}

	public static Assembly OtherRuntime()
	{
		return null;
	}

	public static void ForgetOthers()
	{
		_othersAt = -100f;
	}

	public static bool IsRunning(string guid)
	{
		if (!Plugins.TryGetValue(guid, out var value) || !((Object)(object)value.Instance != (Object)null))
		{
			return OtherPlugins.Any((Other o) => o.Running && string.Equals(o.Guid, guid, StringComparison.OrdinalIgnoreCase));
		}
		return true;
	}
}
