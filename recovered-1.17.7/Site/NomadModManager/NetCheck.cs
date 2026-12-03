using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Bootstrap;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class NetCheck
{
	private static readonly Dictionary<string, (DateTime When, int Why)> Cache = new Dictionary<string, (DateTime, int)>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> NetCalls = new HashSet<string>(StringComparer.Ordinal) { "Spawn", "RegisterHandler", "ReplaceHandler", "Send", "SendToAll", "SendToReady", "SendToObservers", "RegisterPrefab", "RegisterSpawnHandler" };

	private static readonly string[] SyncNames = new string[6] { "OnSerialize", "OnDeserialize", "SerializeSyncVars", "DeserializeSyncVars", "UserCode_", "InvokeUserCode_" };

	private static readonly Dictionary<string, (float At, bool Net)> ByMod = new Dictionary<string, (float, bool)>(StringComparer.OrdinalIgnoreCase);

	public const int None = 0;

	public const int Objects = 1;

	public const int Messages = 2;

	public const int SyncPatch = 3;

	public static bool AffectsCached(ModEntry m)
	{
		if (m == null)
		{
			return false;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (ByMod.TryGetValue(m.Full, out (float, bool) value) && realtimeSinceStartup - value.Item1 < 5f)
		{
			return value.Item2;
		}
		bool flag = Affects(m);
		ByMod[m.Full] = (realtimeSinceStartup, flag);
		return flag;
	}

	public static bool Affects(ModEntry m)
	{
		return Why(m) != 0;
	}

	public static bool Affects(string dll)
	{
		return Why(dll) != 0;
	}

	public static int Why(ModEntry m)
	{
		if (m == null || m.IsSelf || m.IsLoader)
		{
			return 0;
		}
		int result = 0;
		foreach (string dll in m.Dlls)
		{
			int num = Why(dll);
			switch (num)
			{
			case 3:
				return num;
			case 0:
				continue;
			}
			result = num;
		}
		return result;
	}

	public static string Explain(int why)
	{
		return why switch
		{
			1 => "adds its own networked objects", 
			2 => "sends its own messages between players", 
			3 => "changes how the game syncs the world and objects between players", 
			_ => "", 
		};
	}

	public static int Why(string dll)
	{
		try
		{
			if (string.IsNullOrEmpty(dll) || !File.Exists(dll))
			{
				return 0;
			}
			DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(dll);
			if (Cache.TryGetValue(dll, out (DateTime, int) value) && value.Item1 == lastWriteTimeUtc)
			{
				return value.Item2;
			}
			int num = Scan(dll);
			Cache[dll] = (lastWriteTimeUtc, num);
			return num;
		}
		catch
		{
			return 0;
		}
	}

	private static int Scan(string dll)
	{
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		using MemoryStream memoryStream = new MemoryStream(File.ReadAllBytes(dll));
		AssemblyDefinition val = AssemblyDefinition.ReadAssembly((Stream)memoryStream, TypeLoader.ReaderParameters);
		try
		{
			ModuleDefinition mainModule = val.MainModule;
			if (((IEnumerable<CustomAttribute>)val.CustomAttributes).Any(delegate(CustomAttribute a)
			{
				//IL_002c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0031: Unknown result type (might be due to invalid IL or missing references)
				//IL_0051: Unknown result type (might be due to invalid IL or missing references)
				//IL_0056: Unknown result type (might be due to invalid IL or missing references)
				if (((MemberReference)a.AttributeType).FullName == "System.Reflection.AssemblyMetadataAttribute" && a.ConstructorArguments.Count == 2)
				{
					CustomAttributeArgument val3 = a.ConstructorArguments[0];
					if (val3.Value as string == "NomadNetOptional")
					{
						val3 = a.ConstructorArguments[1];
						return string.Equals(val3.Value as string, "true", StringComparison.OrdinalIgnoreCase);
					}
				}
				return false;
			}))
			{
				return 0;
			}
			if (!((IEnumerable<AssemblyNameReference>)mainModule.AssemblyReferences).Any((AssemblyNameReference r) => r.Name == "Mirror" || r.Name.StartsWith("Mirror.", StringComparison.Ordinal) || r.Name == "0Harmony"))
			{
				return 0;
			}
			int num = 0;
			foreach (TypeDefinition item in All((IEnumerable<TypeDefinition>)mainModule.Types))
			{
				if (item.BaseType != null && ((MemberReference)item.BaseType).FullName == "Mirror.NetworkBehaviour")
				{
					num = Math.Max(num, 1);
				}
				TypeReference baseType = item.BaseType;
				if (((baseType != null) ? ((MemberReference)baseType).FullName : null) == "Mirror.NetworkMessage" || ((IEnumerable<InterfaceImplementation>)item.Interfaces).Any((InterfaceImplementation i) => ((MemberReference)i.InterfaceType).FullName == "Mirror.NetworkMessage"))
				{
					num = Math.Max(num, 2);
				}
				if (((IEnumerable<CustomAttribute>)item.CustomAttributes).Any(IsSyncPatch))
				{
					return 3;
				}
				var enumerator2 = item.Methods.GetEnumerator();
				try
				{
					while (enumerator2.MoveNext())
					{
						MethodDefinition current2 = enumerator2.Current;
						if (((IEnumerable<CustomAttribute>)current2.CustomAttributes).Any(IsSyncPatch))
						{
							return 3;
						}
						if (!current2.HasBody)
						{
							continue;
						}
						var enumerator3 = current2.Body.Instructions.GetEnumerator();
						try
						{
							while (enumerator3.MoveNext())
							{
								Instruction current3 = enumerator3.Current;
								object operand = current3.Operand;
								MethodReference val2 = (MethodReference)((operand is MethodReference) ? operand : null);
								if (val2 != null)
								{
									TypeReference declaringType = ((MemberReference)val2).DeclaringType;
									if (((declaringType != null) ? declaringType.Namespace : null) == "Mirror" && (((MemberReference)((MemberReference)val2).DeclaringType).Name == "NetworkServer" || ((MemberReference)((MemberReference)val2).DeclaringType).Name == "NetworkClient" || ((MemberReference)((MemberReference)val2).DeclaringType).Name.StartsWith("NetworkConnection", StringComparison.Ordinal)) && NetCalls.Contains(((MemberReference)val2).Name))
									{
										num = Math.Max(num, (((MemberReference)val2).Name == "Spawn" || ((MemberReference)val2).Name == "RegisterPrefab" || ((MemberReference)val2).Name == "RegisterSpawnHandler") ? 1 : 2);
									}
								}
								if (current3.OpCode == OpCodes.Ldstr && current3.Operand is string s && IsSyncName(s))
								{
									return 3;
								}
							}
						}
						finally
						{
							((IDisposable)enumerator3/*cast due to .constrained prefix*/).Dispose();
						}
					}
				}
				finally
				{
					((IDisposable)enumerator2/*cast due to .constrained prefix*/).Dispose();
				}
			}
			return num;
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private static bool IsSyncPatch(CustomAttribute a)
	{
		if (!((MemberReference)a.AttributeType).Name.StartsWith("HarmonyPatch", StringComparison.Ordinal))
		{
			return false;
		}
		try
		{
			return ((IEnumerable<CustomAttributeArgument>)a.ConstructorArguments).Any((CustomAttributeArgument x) => x.Value is string s && IsSyncName(s));
		}
		catch
		{
			return false;
		}
	}

	private static bool IsSyncName(string s)
	{
		return SyncNames.Any((string n) => s == n || (n.EndsWith("_", StringComparison.Ordinal) && s.StartsWith(n, StringComparison.Ordinal)));
	}

	private static IEnumerable<TypeDefinition> All(IEnumerable<TypeDefinition> types)
	{
		foreach (TypeDefinition t in types)
		{
			yield return t;
			foreach (TypeDefinition item in All((IEnumerable<TypeDefinition>)t.NestedTypes))
			{
				yield return item;
			}
		}
	}
}
