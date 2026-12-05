using System;
using System.Collections.Generic;
using System.Reflection;

/// <summary>
/// Reflection helpers using only what Nomad Drive's own trimmed mscorlib has, so the mod doesn't need the
/// extra files from BepInEx for Nomad Drive.
/// </summary>
internal static class GameReflect
{
	private static FieldInfo _types;

	/// <summary>
	/// The types that did load when Assembly.GetTypes threw (ReflectionTypeLoadException.Types is missing from
	/// the game's copy, but the field behind it is still there). Never null and never holds nulls.
	/// </summary>
	public static Type[] LoadedTypes(ReflectionTypeLoadException e)
	{
		try
		{
			if (_types == null)
			{
				_types = typeof(ReflectionTypeLoadException).GetField("<Types>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
					?? typeof(ReflectionTypeLoadException).GetField("_classes", BindingFlags.Instance | BindingFlags.NonPublic);
			}
			Type[] all = (_types != null) ? (_types.GetValue(e) as Type[]) : null;
			if (all == null)
			{
				return new Type[0];
			}
			List<Type> list = new List<Type>(all.Length);
			foreach (Type t in all)
			{
				if (t != null)
				{
					list.Add(t);
				}
			}
			return list.ToArray();
		}
		catch
		{
			return new Type[0];
		}
	}

	private static readonly Dictionary<Assembly, Dictionary<Type, List<Type>>> _nested = new Dictionary<Assembly, Dictionary<Type, List<Type>>>();

	/// <summary>The types declared inside a type, public or not (Type.GetNestedTypes(BindingFlags) is missing from the game's copy).</summary>
	public static Type[] NestedTypes(Type type)
	{
		if (type == null)
		{
			return new Type[0];
		}
		Assembly asm = type.Assembly;
		Dictionary<Type, List<Type>> byOwner;
		lock (_nested)
		{
			if (!_nested.TryGetValue(asm, out byOwner))
			{
				Type[] all;
				try
				{
					all = asm.GetTypes();
				}
				catch (ReflectionTypeLoadException e)
				{
					all = LoadedTypes(e);
				}
				byOwner = new Dictionary<Type, List<Type>>();
				foreach (Type t in all)
				{
					Type owner = (t != null) ? t.DeclaringType : null;
					if (owner == null)
					{
						continue;
					}
					if (!byOwner.TryGetValue(owner, out List<Type> list))
					{
						list = new List<Type>();
						byOwner[owner] = list;
					}
					list.Add(t);
				}
				_nested[asm] = byOwner;
			}
		}
		return byOwner.TryGetValue(type, out List<Type> found) ? found.ToArray() : new Type[0];
	}

	/// <summary>True when the method has IL code of its own (MethodBase.GetMethodBody is missing from the game's copy).</summary>
	public static bool HasBody(MethodBase method)
	{
		if (method == null || (method.Attributes & MethodAttributes.Abstract) != 0 || (method.Attributes & MethodAttributes.PinvokeImpl) != 0)
		{
			return false;
		}
		MethodImplAttributes flags = method.GetMethodImplementationFlags();
		return (flags & MethodImplAttributes.CodeTypeMask) == MethodImplAttributes.IL && (flags & MethodImplAttributes.InternalCall) == 0;
	}

	/// <summary>
	/// The method a class declares to carry out one of an interface's methods, or null (Type.GetInterfaceMap is
	/// missing from the game's copy). Looks for an explicit implementation first, then a method of the same name.
	/// </summary>
	public static MethodInfo InterfaceTarget(Type type, Type iface, string name)
	{
		if (type == null || iface == null || !iface.IsAssignableFrom(type))
		{
			return null;
		}
		MethodInfo wanted = iface.GetMethod(name);
		int count = (wanted != null) ? wanted.GetParameters().Length : -1;
		string explicitName = (iface.FullName ?? iface.Name).Replace('+', '.') + "." + name;
		MethodInfo plain = null;
		foreach (MethodInfo m in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
		{
			if (count >= 0 && m.GetParameters().Length != count)
			{
				continue;
			}
			if (m.Name == explicitName)
			{
				return m;
			}
			if (m.Name == name && (m.Attributes & MethodAttributes.Virtual) != 0)
			{
				plain = m;
			}
		}
		return plain;
	}
}
