using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using Mono.Cecil;
using Mono.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class HotLoader
{
	private static readonly string[] Trusted = new string[2] { "nomaddrive.", "akorit." };

	private static readonly HashSet<string> StartupMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Awake", "Start", "OnEnable", "Configure", "Install", "InstallBindings", "Initialize", "Init", "Construct", "Bootstrap" };

	private static bool _resolverHooked;

	private static int _generation;

	public static HotVerdict Check(string dll)
	{
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0402: Unknown result type (might be due to invalid IL or missing references)
		//IL_0407: Unknown result type (might be due to invalid IL or missing references)
		HotVerdict hotVerdict = new HotVerdict
		{
			Dll = dll
		};
		AssemblyDefinition val;
		try
		{
			val = AssemblyDefinition.ReadAssembly(dll, TypeLoader.ReaderParameters);
		}
		catch (Exception ex)
		{
			hotVerdict.Reason = "Couldn't read the DLL (" + ex.GetType().Name + ")";
			return hotVerdict;
		}
		AssemblyDefinition val2 = val;
		try
		{
			List<string> list = ((IEnumerable<AssemblyNameReference>)val.MainModule.AssemblyReferences).Select((AssemblyNameReference r) => r.Name).ToList();
			if (!list.Contains("BepInEx"))
			{
				hotVerdict.NotAPlugin = true;
				hotVerdict.Reason = "Support library";
				return hotVerdict;
			}
			if (list.Contains("BepInEx.Preloader") || list.Contains("BepInEx.Preloader.Core") || HasPatcherEntry(val))
			{
				hotVerdict.Reason = "Preloader patcher";
				return hotVerdict;
			}
			var enumerator = val.MainModule.Types.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					TypeDefinition current = enumerator.Current;
					PluginInfo val3 = null;
					try
					{
						val3 = Bep.ToPluginInfo(current, dll);
					}
					catch
					{
					}
					if (val3 != null)
					{
						SetProp(val3, "Location", dll);
						hotVerdict.Plugins.Add(val3);
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
			}
			if (hotVerdict.Plugins.Count == 0)
			{
				hotVerdict.NotAPlugin = true;
				hotVerdict.Reason = "Support library";
				return hotVerdict;
			}
			string name = ((AssemblyNameReference)val.Name).Name;
			hotVerdict.Fresh = AppDomain.CurrentDomain.GetAssemblies().Any((Assembly a2) => SafeName(a2) == name);
			HashSet<string> hashSet = new HashSet<string>(hotVerdict.Plugins.Select((PluginInfo p) => p.Metadata.GUID));
			foreach (PluginInfo plugin in hotVerdict.Plugins)
			{
				List<BepInProcess> list2 = plugin.Processes.ToList();
				if (list2.Count > 0 && list2.All((BepInProcess x) => !string.Equals(x.ProcessName.Replace(".exe", ""), Paths.ProcessName, StringComparison.OrdinalIgnoreCase)))
				{
					hotVerdict.WrongGame = true;
					hotVerdict.Reason = "Made for a different game";
					return hotVerdict;
				}
				if (Bep.Plugins.ContainsKey(plugin.Metadata.GUID))
				{
					hotVerdict.Reason = "Replaces a mod that's already running";
					return hotVerdict;
				}
				foreach (BepInDependency item in plugin.Dependencies.Where((BepInDependency d) => ((int)d.Flags & 1) > 0))
				{
					if (!hashSet.Contains(item.DependencyGUID))
					{
						if (!Bep.Plugins.TryGetValue(item.DependencyGUID, out var value) || (Object)(object)value.Instance == (Object)null)
						{
							hotVerdict.Reason = "Needs " + item.DependencyGUID + ", which isn't loaded";
							return hotVerdict;
						}
						if (!Bep.VersionOk(item, value))
						{
							hotVerdict.Reason = "Needs a newer " + value.Metadata.Name;
							return hotVerdict;
						}
					}
				}
				foreach (BepInIncompatibility incompatibility in plugin.Incompatibilities)
				{
					if (Bep.Plugins.ContainsKey(incompatibility.IncompatibilityGUID))
					{
						hotVerdict.Reason = "Conflicts with " + incompatibility.IncompatibilityGUID;
						return hotVerdict;
					}
				}
			}
			CustomAttribute? obj2 = ((IEnumerable<CustomAttribute>)val.CustomAttributes).FirstOrDefault((Func<CustomAttribute, bool>)delegate(CustomAttribute val5)
			{
				//IL_002c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0031: Unknown result type (might be due to invalid IL or missing references)
				if (((MemberReference)val5.AttributeType).FullName == "System.Reflection.AssemblyMetadataAttribute" && val5.ConstructorArguments.Count == 2)
				{
					CustomAttributeArgument val6 = val5.ConstructorArguments[0];
					return val6.Value as string == "NomadHotLoad";
				}
				return false;
			});
			object obj3;
			if (obj2 == null)
			{
				obj3 = null;
			}
			else
			{
				CustomAttributeArgument val4 = obj2.ConstructorArguments[1];
				obj3 = val4.Value;
			}
			string a = obj3 as string;
			if (string.Equals(a, "false", StringComparison.OrdinalIgnoreCase))
			{
				hotVerdict.Reason = "The mod asks for a restart";
				return hotVerdict;
			}
			if (!string.Equals(a, "true", StringComparison.OrdinalIgnoreCase) && !hotVerdict.Plugins.All((PluginInfo p) => Trusted.Any((string t) => p.Metadata.GUID.StartsWith(t, StringComparison.OrdinalIgnoreCase))))
			{
				string text = FindStartupPatch(val);
				if (text != null)
				{
					hotVerdict.Reason = "Changes game startup code (" + text + ")";
					return hotVerdict;
				}
			}
			hotVerdict.CanLoad = true;
			return hotVerdict;
		}
		finally
		{
			((IDisposable)val2)?.Dispose();
		}
	}

	public static List<string> Load(HotVerdict v)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected O, but got Unknown
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Expected O, but got Unknown
		HookResolver();
		List<string> list = new List<string>();
		Assembly assembly = Assembly.LoadFrom(v.Dll);
		GameObject val = Bep.Manager;
		if ((Object)(object)val == (Object)null)
		{
			val = new GameObject("NomadModManager_HotLoaded");
			Object.DontDestroyOnLoad((Object)(object)val);
		}
		foreach (PluginInfo item in Order(v.Plugins))
		{
			Type type = assembly.GetType(GetProp<string>(item, "TypeName"), throwOnError: true);
			Bep.Plugins[item.Metadata.GUID] = item;
			try
			{
				BaseUnityPlugin value = (BaseUnityPlugin)val.AddComponent(type);
				SetProp(item, "Instance", value);
				list.Add(item.Metadata.Name + " " + item.Metadata.Version);
			}
			catch
			{
				Bep.Plugins.Remove(item.Metadata.GUID);
				throw;
			}
		}
		return list;
	}

	public static (bool Plugin, bool Live) Inspect(string dll)
	{
		try
		{
			using MemoryStream memoryStream = new MemoryStream(File.ReadAllBytes(dll));
			AssemblyDefinition val = AssemblyDefinition.ReadAssembly((Stream)memoryStream, TypeLoader.ReaderParameters);
			try
			{
				return (Plugin: AllTypes((IEnumerable<TypeDefinition>)val.MainModule.Types).Any((TypeDefinition t) => !t.IsAbstract && ((IEnumerable<CustomAttribute>)t.CustomAttributes).Any((CustomAttribute a) => ((MemberReference)a.AttributeType).Name == "BepInPlugin")), Live: string.Equals(OptIn(val), "true", StringComparison.OrdinalIgnoreCase));
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch
		{
			return (Plugin: false, Live: false);
		}
	}

	private static string OptIn(AssemblyDefinition asm)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		CustomAttribute? obj = ((IEnumerable<CustomAttribute>)asm.CustomAttributes).FirstOrDefault((Func<CustomAttribute, bool>)delegate(CustomAttribute a)
		{
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			if (((MemberReference)a.AttributeType).FullName == "System.Reflection.AssemblyMetadataAttribute" && a.ConstructorArguments.Count == 2)
			{
				CustomAttributeArgument val2 = a.ConstructorArguments[0];
				return val2.Value as string == "NomadHotLoad";
			}
			return false;
		});
		object obj2;
		if (obj == null)
		{
			obj2 = null;
		}
		else
		{
			CustomAttributeArgument val = obj.ConstructorArguments[1];
			obj2 = val.Value;
		}
		return obj2 as string;
	}

	public static string RefreshBlocker(string dll)
	{
		try
		{
			using MemoryStream memoryStream = new MemoryStream(File.ReadAllBytes(dll));
			AssemblyDefinition val = AssemblyDefinition.ReadAssembly((Stream)memoryStream, TypeLoader.ReaderParameters);
			try
			{
				List<string> list = ((IEnumerable<AssemblyNameReference>)val.MainModule.AssemblyReferences).Select((AssemblyNameReference r) => r.Name).ToList();
				string a = OptIn(val);
				if (string.Equals(a, "false", StringComparison.OrdinalIgnoreCase))
				{
					return "The mod asks for a restart";
				}
				if (list.Contains("BepInEx.Preloader") || list.Contains("BepInEx.Preloader.Core") || HasPatcherEntry(val))
				{
					return "Preloader patcher";
				}
				if (!string.Equals(a, "true", StringComparison.OrdinalIgnoreCase))
				{
					string text = FindStartupPatch(val);
					if (text != null)
					{
						return "Changes game startup code (" + text + ")";
					}
				}
				return null;
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			return "Couldn't read the DLL (" + ex.GetType().Name + ")";
		}
	}

	public static List<string> Stop(IEnumerable<string> guids)
	{
		List<string> list = new List<string>();
		HashSet<Assembly> hashSet = new HashSet<Assembly>();
		foreach (string item in guids.ToList())
		{
			if (!Bep.Plugins.TryGetValue(item, out var value) || value == null)
			{
				continue;
			}
			Component instance = (Component)(object)value.Instance;
			if (instance != null && (Object)(object)instance != (Object)null)
			{
				hashSet.Add(((object)instance).GetType().Assembly);
				try
				{
					Object.DestroyImmediate((Object)(object)instance);
				}
				catch (Exception ex)
				{
					ModManagerPlugin.Log.LogWarning((object)("Stopping " + value.Metadata.Name + ": " + ex.Message));
				}
			}
			SetProp(value, "Instance", null);
			Bep.Plugins.Remove(item);
			list.Add(value.Metadata.Name);
		}
		GameObject manager;
		IDictionary dictionary = Bep.OtherDict(out manager);
		if (dictionary != null)
		{
			foreach (string item2 in guids.ToList())
			{
				if (!dictionary.Contains(item2))
				{
					continue;
				}
				object obj = dictionary[item2];
				object? obj2 = obj?.GetType().GetProperty("Instance")?.GetValue(obj, null);
				Component val = (Component)((obj2 is Component) ? obj2 : null);
				string text = item2;
				try
				{
					text = ((obj.GetType().GetProperty("Metadata")?.GetValue(obj, null))?.GetType().GetProperty("Name")?.GetValue(obj.GetType().GetProperty("Metadata").GetValue(obj, null), null) as string) ?? item2;
				}
				catch
				{
				}
				if ((Object)(object)val != (Object)null)
				{
					hashSet.Add(((object)val).GetType().Assembly);
					try
					{
						Object.DestroyImmediate((Object)(object)val);
					}
					catch (Exception ex2)
					{
						ModManagerPlugin.Log.LogWarning((object)("Stopping " + text + ": " + ex2.Message));
					}
				}
				try
				{
					SetProp(obj, "Instance", null);
				}
				catch
				{
				}
				dictionary.Remove(item2);
				list.Add(text);
			}
		}
		Bep.ForgetOthers();
		foreach (Assembly item3 in hashSet)
		{
			CleanUp(item3);
		}
		return list;
	}

	private static void CleanUp(Assembly asm)
	{
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		try
		{
			foreach (MethodBase item in Harmony.GetAllPatchedMethods().ToList())
			{
				Patches patchInfo = Harmony.GetPatchInfo(item);
				if (patchInfo == null)
				{
					continue;
				}
				foreach (Patch item2 in patchInfo.Prefixes.Concat(patchInfo.Postfixes).Concat(patchInfo.Transpilers).Concat(patchInfo.Finalizers)
					.ToList())
				{
					if (Mine(item2.PatchMethod))
					{
						try
						{
							new Harmony(item2.owner).Unpatch(item, item2.PatchMethod);
							num++;
						}
						catch
						{
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("Unpatching: " + ex.Message));
		}
		int num2 = 0;
		try
		{
			MonoBehaviour[] array = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
			foreach (MonoBehaviour val in array)
			{
				if ((Object)(object)val == (Object)null || ((object)val).GetType().Assembly != asm)
				{
					continue;
				}
				GameObject gameObject = ((Component)val).gameObject;
				if ((Object)(object)gameObject == (Object)null)
				{
					continue;
				}
				Scene scene = gameObject.scene;
				if (!scene.IsValid())
				{
					continue;
				}
				try
				{
					Object.DestroyImmediate((Object)(object)val);
					num2++;
				}
				catch
				{
					continue;
				}
				try
				{
					if ((Object)(object)gameObject != (Object)null && (Object)(object)gameObject.transform.parent == (Object)null && gameObject.transform.childCount == 0 && gameObject.GetComponents<Component>().Length == 1 && (Object)(object)gameObject != (Object)(object)Bep.Manager)
					{
						Object.DestroyImmediate((Object)(object)gameObject);
					}
				}
				catch
				{
				}
			}
		}
		catch (Exception ex2)
		{
			ModManagerPlugin.Log.LogWarning((object)("Removing leftovers: " + ex2.Message));
		}
		int num3 = 0;
		Type[] array2 = new Type[4]
		{
			typeof(SceneManager),
			typeof(Application),
			typeof(Camera),
			typeof(Canvas)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			FieldInfo[] fields = array2[i].GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo in fields)
			{
				if (!typeof(Delegate).IsAssignableFrom(fieldInfo.FieldType))
				{
					continue;
				}
				try
				{
					if (fieldInfo.GetValue(null) is Delegate obj4)
					{
						Delegate[] array3 = (from x in obj4.GetInvocationList()
							where !Mine(x.Method)
							select x).ToArray();
						if (array3.Length != obj4.GetInvocationList().Length)
						{
							num3 += obj4.GetInvocationList().Length - array3.Length;
							fieldInfo.SetValue(null, (array3.Length == 0) ? null : Delegate.Combine(array3));
						}
					}
				}
				catch
				{
				}
			}
		}
		if (num + num2 + num3 > 0)
		{
			ModManagerPlugin.Log.LogMessage((object)$"Cleaned up {asm.GetName().Name}: {num} patch(es), {num2} component(s), {num3} event handler(s).");
		}
		bool Mine(MethodBase m)
		{
			if (m != null && m.DeclaringType != null)
			{
				return m.DeclaringType.Assembly == asm;
			}
			return false;
		}
	}

	public static List<string> LoadFresh(IEnumerable<(string Dll, string From)> items)
	{
		HookResolver();
		List<(string, string)> list = items.ToList();
		if (list.Count != 0)
		{
			return LoadFreshPlugins(list);
		}
		return new List<string>();
	}

	private static List<(string Dll, Type[] Types)> Rewrite(List<(string Dll, string From)> items)
	{
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		List<(string, AssemblyDefinition, MemoryStream)> list = new List<(string, AssemblyDefinition, MemoryStream)>();
		try
		{
			foreach (var item2 in items)
			{
				string text = item2.From;
				if (text == null)
				{
					(text, _) = item2;
				}
				MemoryStream memoryStream = new MemoryStream(File.ReadAllBytes(text));
				list.Add((item2.Dll, AssemblyDefinition.ReadAssembly((Stream)memoryStream, TypeLoader.ReaderParameters), memoryStream));
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			foreach (var item3 in list)
			{
				dictionary[((AssemblyNameReference)item3.Item2.Name).Name] = StripLive(((AssemblyNameReference)item3.Item2.Name).Name) + "_live" + ++_generation;
			}
			List<(string, Type[])> list2 = new List<(string, Type[])>();
			foreach (var item4 in list)
			{
				((AssemblyNameReference)item4.Item2.Name).Name = dictionary[((AssemblyNameReference)item4.Item2.Name).Name];
				((ModuleReference)item4.Item2.MainModule).Name = ((AssemblyNameReference)item4.Item2.Name).Name + ".dll";
				var enumerator3 = item4.Item2.MainModule.AssemblyReferences.GetEnumerator();
				try
				{
					while (enumerator3.MoveNext())
					{
						AssemblyNameReference r = enumerator3.Current;
						KeyValuePair<string, string> keyValuePair = dictionary.FirstOrDefault((KeyValuePair<string, string> kv) => StripLive(kv.Key) == StripLive(r.Name));
						if (keyValuePair.Value != null)
						{
							r.Name = keyValuePair.Value;
						}
					}
				}
				finally
				{
					((IDisposable)enumerator3/*cast due to .constrained prefix*/).Dispose();
				}
				byte[] rawAssembly;
				using (MemoryStream memoryStream2 = new MemoryStream())
				{
					item4.Item2.Write((Stream)memoryStream2);
					rawAssembly = memoryStream2.ToArray();
				}
				Assembly assembly = Assembly.Load(rawAssembly);
				Type[] item;
				try
				{
					item = assembly.GetTypes();
				}
				catch (ReflectionTypeLoadException ex)
				{
					item = ex.Types.Where((Type t) => t != null).ToArray();
				}
				list2.Add((item4.Item1, item));
			}
			return list2;
		}
		finally
		{
			foreach (var item5 in list)
			{
				try
				{
					item5.Item2.Dispose();
					item5.Item3.Dispose();
				}
				catch
				{
				}
			}
		}
	}

	private static List<string> LoadFreshPlugins(List<(string Dll, string From)> list)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_037d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0382: Unknown result type (might be due to invalid IL or missing references)
		//IL_0471: Unknown result type (might be due to invalid IL or missing references)
		//IL_0478: Expected O, but got Unknown
		//IL_0541: Unknown result type (might be due to invalid IL or missing references)
		//IL_0548: Expected O, but got Unknown
		List<(string, AssemblyDefinition, MemoryStream, List<PluginInfo>)> list2 = new List<(string, AssemblyDefinition, MemoryStream, List<PluginInfo>)>();
		try
		{
			foreach (var item in list)
			{
				string text = item.From;
				if (text == null)
				{
					(text, _) = item;
				}
				MemoryStream memoryStream = new MemoryStream(File.ReadAllBytes(text));
				AssemblyDefinition val = AssemblyDefinition.ReadAssembly((Stream)memoryStream, TypeLoader.ReaderParameters);
				List<PluginInfo> list3 = new List<PluginInfo>();
				var enumerator2 = val.MainModule.Types.GetEnumerator();
				try
				{
					while (enumerator2.MoveNext())
					{
						TypeDefinition current2 = enumerator2.Current;
						PluginInfo val2 = null;
						try
						{
							val2 = Bep.ToPluginInfo(current2, item.Dll);
						}
						catch
						{
						}
						if (val2 != null)
						{
							SetProp(val2, "Location", item.Dll);
							list3.Add(val2);
						}
					}
				}
				finally
				{
					((IDisposable)enumerator2/*cast due to .constrained prefix*/).Dispose();
				}
				list2.Add((item.Dll, val, memoryStream, list3));
			}
			List<PluginInfo> list4 = list2.SelectMany<(string, AssemblyDefinition, MemoryStream, List<PluginInfo>), PluginInfo>(((string Dll, AssemblyDefinition Asm, MemoryStream Src, List<PluginInfo> Infos) d) => d.Infos).ToList();
			if (list4.Count == 0)
			{
				throw new InvalidOperationException("There's no plugin in it");
			}
			HashSet<string> hashSet = new HashSet<string>(list4.Select((PluginInfo p) => p.Metadata.GUID));
			foreach (PluginInfo item2 in list4)
			{
				if (Bep.Plugins.TryGetValue(item2.Metadata.GUID, out var value) && (Object)(object)((value != null) ? value.Instance : null) != (Object)null)
				{
					throw new InvalidOperationException(item2.Metadata.Name + " is still running");
				}
				foreach (BepInDependency item3 in item2.Dependencies.Where((BepInDependency d) => ((int)d.Flags & 1) > 0))
				{
					if (!hashSet.Contains(item3.DependencyGUID) && (!Bep.Plugins.TryGetValue(item3.DependencyGUID, out var value2) || (Object)(object)value2.Instance == (Object)null))
					{
						throw new InvalidOperationException("Needs " + item3.DependencyGUID + ", which isn't running");
					}
				}
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			foreach (var item4 in list2)
			{
				dictionary[((AssemblyNameReference)item4.Item2.Name).Name] = StripLive(((AssemblyNameReference)item4.Item2.Name).Name) + "_live" + ++_generation;
			}
			List<byte[]> list5 = new List<byte[]>();
			foreach (var item5 in list2)
			{
				((AssemblyNameReference)item5.Item2.Name).Name = dictionary[((AssemblyNameReference)item5.Item2.Name).Name];
				((ModuleReference)item5.Item2.MainModule).Name = ((AssemblyNameReference)item5.Item2.Name).Name + ".dll";
				var enumerator6 = item5.Item2.MainModule.AssemblyReferences.GetEnumerator();
				try
				{
					while (enumerator6.MoveNext())
					{
						AssemblyNameReference r = enumerator6.Current;
						KeyValuePair<string, string> keyValuePair = dictionary.FirstOrDefault((KeyValuePair<string, string> kv) => StripLive(kv.Key) == StripLive(r.Name));
						if (keyValuePair.Value != null)
						{
							r.Name = keyValuePair.Value;
						}
					}
				}
				finally
				{
					((IDisposable)enumerator6/*cast due to .constrained prefix*/).Dispose();
				}
				using MemoryStream memoryStream2 = new MemoryStream();
				item5.Item2.Write((Stream)memoryStream2);
				list5.Add(memoryStream2.ToArray());
			}
			List<Assembly> list6 = list5.Select(Assembly.Load).ToList();
			GameObject val3 = Bep.Manager;
			if ((Object)(object)val3 == (Object)null)
			{
				val3 = new GameObject("NomadModManager_HotLoaded");
				Object.DontDestroyOnLoad((Object)(object)val3);
			}
			Dictionary<PluginInfo, Type> dictionary2 = new Dictionary<PluginInfo, Type>();
			for (int num = 0; num < list2.Count; num++)
			{
				foreach (PluginInfo item6 in list2[num].Item4)
				{
					dictionary2[item6] = list6[num].GetType(GetProp<string>(item6, "TypeName"), throwOnError: true);
				}
			}
			List<string> list7 = new List<string>();
			foreach (PluginInfo item7 in Order(list4))
			{
				Bep.Plugins[item7.Metadata.GUID] = item7;
				try
				{
					BaseUnityPlugin value3 = (BaseUnityPlugin)val3.AddComponent(dictionary2[item7]);
					SetProp(item7, "Instance", value3);
					list7.Add(item7.Metadata.Name + " " + item7.Metadata.Version);
				}
				catch
				{
					Bep.Plugins.Remove(item7.Metadata.GUID);
					throw;
				}
			}
			return list7;
		}
		finally
		{
			foreach (var item8 in list2)
			{
				try
				{
					item8.Item2.Dispose();
					item8.Item3.Dispose();
				}
				catch
				{
				}
			}
		}
	}

	private static string StripLive(string name)
	{
		int num = name.LastIndexOf("_live", StringComparison.Ordinal);
		if (num <= 0 || !name.Substring(num + 5).All(char.IsDigit) || name.Length <= num + 5)
		{
			return name;
		}
		return name.Substring(0, num);
	}

	private static IEnumerable<PluginInfo> Order(List<PluginInfo> plugins)
	{
		List<PluginInfo> left = plugins.ToList();
		HashSet<string> done = new HashSet<string>();
		while (left.Count > 0)
		{
			PluginInfo val = ((IEnumerable<PluginInfo>)left).FirstOrDefault((Func<PluginInfo, bool>)((PluginInfo p) => p.Dependencies.All((BepInDependency d) => done.Contains(d.DependencyGUID) || !left.Any((PluginInfo o) => o.Metadata.GUID == d.DependencyGUID)))) ?? left[0];
			left.Remove(val);
			done.Add(val.Metadata.GUID);
			yield return val;
		}
	}

	private static bool HasPatcherEntry(AssemblyDefinition asm)
	{
		return ((IEnumerable<TypeDefinition>)asm.MainModule.Types).Any((TypeDefinition t) => ((IEnumerable<PropertyDefinition>)t.Properties).Any((PropertyDefinition p) => ((MemberReference)p).Name == "TargetDLLs" && p.GetMethod != null && p.GetMethod.IsStatic) && ((IEnumerable<MethodDefinition>)t.Methods).Any((MethodDefinition m) => ((MemberReference)m).Name == "Patch" && m.IsStatic));
	}

	private static string FindStartupPatch(AssemblyDefinition asm)
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		foreach (TypeDefinition item in AllTypes((IEnumerable<TypeDefinition>)asm.MainModule.Types))
		{
			foreach (Collection<CustomAttribute> item2 in new Collection<CustomAttribute>[1] { item.CustomAttributes }.Concat(((IEnumerable<MethodDefinition>)item.Methods).Select((MethodDefinition m) => m.CustomAttributes)))
			{
				var enumerator3 = item2.GetEnumerator();
				try
				{
					while (enumerator3.MoveNext())
					{
						CustomAttribute current2 = enumerator3.Current;
						if (!((MemberReference)current2.AttributeType).Name.StartsWith("HarmonyPatch"))
						{
							continue;
						}
						TypeReference val = null;
						string text = null;
						var enumerator4 = current2.ConstructorArguments.GetEnumerator();
						try
						{
							while (enumerator4.MoveNext())
							{
								CustomAttributeArgument current3 = enumerator4.Current;
								object value = current3.Value;
								TypeReference val2 = (TypeReference)((value is TypeReference) ? value : null);
								if (val2 != null)
								{
									val = val2;
								}
								else if (current3.Value is string text2)
								{
									text = text2;
								}
							}
						}
						finally
						{
							((IDisposable)enumerator4/*cast due to .constrained prefix*/).Dispose();
						}
						if (text != null && StartupMethods.Contains(text))
						{
							return ((val != null) ? (((MemberReference)val).Name + ".") : "") + text;
						}
					}
				}
				finally
				{
					((IDisposable)enumerator3/*cast due to .constrained prefix*/).Dispose();
				}
			}
		}
		return null;
	}

	private static IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> types)
	{
		foreach (TypeDefinition t in types)
		{
			yield return t;
			foreach (TypeDefinition item in AllTypes((IEnumerable<TypeDefinition>)t.NestedTypes))
			{
				yield return item;
			}
		}
	}

	private static void HookResolver()
	{
		if (_resolverHooked)
		{
			return;
		}
		_resolverHooked = true;
		AppDomain.CurrentDomain.AssemblyResolve += delegate(object s, ResolveEventArgs e)
		{
			try
			{
				string name = new AssemblyName(e.Name).Name;
				Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => SafeName(a) == name);
				if (assembly != null)
				{
					return assembly;
				}
				string text = Pending.FilesOutsideData(Paths.GameRootPath, Paths.PluginPath, name + ".dll").FirstOrDefault();
				return (text != null) ? Assembly.LoadFrom(text) : null;
			}
			catch
			{
				return (Assembly)null;
			}
		};
	}

	private static string SafeName(Assembly a)
	{
		try
		{
			return a.GetName().Name;
		}
		catch
		{
			return "";
		}
	}

	internal static T GetProp<T>(object target, string name)
	{
		return (T)(target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(nonPublic: true)?.Invoke(target, null));
	}

	internal static void SetProp(object target, string name, object value)
	{
		target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetSetMethod(nonPublic: true)?.Invoke(target, new object[1] { value });
	}
}
