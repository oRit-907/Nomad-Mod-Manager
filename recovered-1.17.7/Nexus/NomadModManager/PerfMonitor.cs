using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class PerfMonitor
{
	internal sealed class Bucket
	{
		public string Guid = "";

		public string Name = "";

		public int Methods;

		public long FrameTicks;

		public int FrameCalls;

		public int Depth;

		public long WinTicks;

		public long WinCalls;

		public long TotalTicks;

		public long TotalCalls;

		public long PeakTicks;

		public int Stutters;

		public double AvgMs;

		public double CallsPerFrame;

		public double Share;

		public double PeakMs;
	}

	internal sealed class Stutter
	{
		public DateTime When;

		public double FrameMs;

		public List<(string Name, double Ms)> Mods = new List<(string, double)>();
	}

	public const string HarmonyId = "akorit.nomadmodmanager.performance";

	private const float WindowSeconds = 2f;

	public const int StutterMs = 50;

	private const int MaxStutters = 40;

	private const int PatchPerFrame = 6;

	public static int Done;

	public static int Total;

	public static int Skipped;

	public static DateTime StartedAt;

	public static double Fps;

	public static double FrameMs;

	public static double ModsMs;

	public static double ModsShare;

	public static double CleanupsPerMin;

	public static long Frames;

	public static readonly List<Bucket> Buckets = new List<Bucket>();

	public static readonly List<Stutter> Stutters = new List<Stutter>();

	public static string Note = "";

	private static readonly Dictionary<MethodBase, Bucket> Map = new Dictionary<MethodBase, Bucket>();

	private static readonly List<MethodBase> Patched = new List<MethodBase>();

	private static Harmony _h;

	private static int _mainThread;

	private static volatile bool _live;

	private static long _lastEnd;

	private static long _winFrameTicks;

	private static long _winFrames;

	private static float _winStart;

	private static int _gcAtWindow;

	private static float _gcClock;

	private static readonly double TickMs = 1000.0 / (double)Stopwatch.Frequency;

	public static int MaxMinutes = 15;

	public static bool Running { get; private set; }

	public static bool Preparing { get; private set; }

	public static bool Stopping { get; private set; }

	public static bool Busy
	{
		get
		{
			if (!Running && !Preparing)
			{
				return Stopping;
			}
			return true;
		}
	}

	public static TimeSpan Elapsed
	{
		get
		{
			if (!Running)
			{
				return TimeSpan.Zero;
			}
			return DateTime.Now - StartedAt;
		}
	}

	public static void Start(MonoBehaviour host)
	{
		if (!Busy)
		{
			host.StartCoroutine(StartRoutine(host));
		}
	}

	public static void Stop(MonoBehaviour host)
	{
		if (Running || Preparing)
		{
			host.StartCoroutine(StopRoutine());
		}
	}

	public static void Reset()
	{
		foreach (Bucket bucket in Buckets)
		{
			bucket.WinTicks = (bucket.WinCalls = (bucket.TotalTicks = (bucket.TotalCalls = (bucket.PeakTicks = 0L))));
			bucket.Stutters = 0;
			bucket.AvgMs = (bucket.CallsPerFrame = (bucket.Share = (bucket.PeakMs = 0.0)));
		}
		Stutters.Clear();
		Frames = 0L;
		_winFrames = 0L;
		_winFrameTicks = 0L;
		_winStart = Time.realtimeSinceStartup;
		StartedAt = DateTime.Now;
	}

	private static IEnumerator StartRoutine(MonoBehaviour host)
	{
		Preparing = true;
		Note = "";
		yield return null;
		_mainThread = Thread.CurrentThread.ManagedThreadId;
		Map.Clear();
		Patched.Clear();
		Buckets.Clear();
		Stutters.Clear();
		Skipped = 0;
		Done = 0;
		List<(MethodBase, Bucket)> list = new List<(MethodBase, Bucket)>();
		try
		{
			list = FindWork();
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("Performance: couldn't list the mods' code: " + ex.Message));
		}
		Total = list.Count;
		if (Total == 0)
		{
			Preparing = false;
			Note = "No mod code to time was found.";
			yield break;
		}
		_h = new Harmony("akorit.nomadmodmanager.performance");
		HarmonyMethod pre = new HarmonyMethod(typeof(PerfMonitor).GetMethod("Pre", BindingFlags.Static | BindingFlags.NonPublic))
		{
			priority = 800
		};
		HarmonyMethod fin = new HarmonyMethod(typeof(PerfMonitor).GetMethod("Fin", BindingFlags.Static | BindingFlags.NonPublic))
		{
			priority = 0
		};
		int n = 0;
		foreach (var (methodBase, bucket) in list)
		{
			if (!Preparing)
			{
				break;
			}
			try
			{
				Map[methodBase] = bucket;
				_h.Patch(methodBase, pre, (HarmonyMethod)null, (HarmonyMethod)null, fin, (HarmonyMethod)null);
				Patched.Add(methodBase);
				bucket.Methods++;
			}
			catch (Exception ex2)
			{
				Map.Remove(methodBase);
				Skipped++;
				ModManagerPlugin.Log.LogDebug((object)("Performance: can't time " + methodBase.DeclaringType?.Name + "." + methodBase.Name + ": " + ex2.Message));
			}
			Done++;
			int num = n + 1;
			n = num;
			if (num % 6 == 0)
			{
				yield return null;
			}
		}
		if (Preparing)
		{
			Buckets.RemoveAll((Bucket b) => b.Methods == 0);
			Preparing = false;
			Running = true;
			Reset();
			_gcAtWindow = SafeGcCount();
			_gcClock = Time.realtimeSinceStartup;
			_lastEnd = Stopwatch.GetTimestamp();
			_live = true;
			ModManagerPlugin.Log.LogInfo((object)($"Performance: timing {Patched.Count} methods in {Buckets.Count} mods" + ((Skipped > 0) ? $" ({Skipped} couldn't be timed)." : ".")));
			Activity.Add($"Started measuring mod performance ({Buckets.Count} mods)");
			host.StartCoroutine(FrameLoop());
		}
	}

	private static IEnumerator StopRoutine()
	{
		bool wasRunning = Running;
		_live = false;
		Running = false;
		Preparing = false;
		Stopping = true;
		int n = 0;
		foreach (MethodBase item in Patched.ToList())
		{
			try
			{
				Harmony h = _h;
				if (h != null)
				{
					h.Unpatch(item, (HarmonyPatchType)0, "akorit.nomadmodmanager.performance");
				}
			}
			catch
			{
			}
			int num = n + 1;
			n = num;
			if (num % 12 == 0)
			{
				yield return null;
			}
		}
		Patched.Clear();
		Map.Clear();
		Stopping = false;
		if (wasRunning)
		{
			Activity.Add("Stopped measuring mod performance");
		}
	}

	private static List<(MethodBase, Bucket)> FindWork()
	{
		Dictionary<Assembly, Bucket> dictionary = new Dictionary<Assembly, Bucket>();
		foreach (PluginInfo value2 in Bep.Plugins.Values)
		{
			if (!((Object)(object)((value2 != null) ? value2.Instance : null) == (Object)null))
			{
				Assembly assembly = ((object)value2.Instance).GetType().Assembly;
				if ((!(assembly == typeof(PerfMonitor).Assembly) || !(value2.Metadata.GUID != "akorit.nomadmodmanager")) && !dictionary.ContainsKey(assembly))
				{
					Bucket item = (dictionary[assembly] = new Bucket
					{
						Guid = value2.Metadata.GUID,
						Name = value2.Metadata.Name
					});
					Buckets.Add(item);
				}
			}
		}
		List<(MethodBase, Bucket)> list = new List<(MethodBase, Bucket)>();
		HashSet<MethodBase> hashSet = new HashSet<MethodBase>();
		string[] array = new string[4] { "Update", "LateUpdate", "FixedUpdate", "OnGUI" };
		foreach (KeyValuePair<Assembly, Bucket> item2 in dictionary)
		{
			Type[] array2;
			try
			{
				array2 = item2.Key.GetTypes();
			}
			catch (ReflectionTypeLoadException ex)
			{
				array2 = ex.Types.Where((Type t) => t != null).ToArray();
			}
			catch
			{
				continue;
			}
			Type[] array3 = array2;
			foreach (Type type in array3)
			{
				try
				{
					if (type.IsGenericTypeDefinition || (type.IsAbstract && type.IsSealed) || !typeof(MonoBehaviour).IsAssignableFrom(type))
					{
						continue;
					}
					string[] array4 = array;
					foreach (string name in array4)
					{
						MethodInfo method = type.GetMethod(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
						if (!(method == null) && !method.IsAbstract && !method.IsGenericMethodDefinition && method.GetMethodBody() != null && hashSet.Add(method))
						{
							list.Add((method, item2.Value));
						}
					}
				}
				catch
				{
				}
			}
		}
		foreach (MethodBase item3 in Harmony.GetAllPatchedMethods().ToList())
		{
			Patches patchInfo;
			try
			{
				patchInfo = Harmony.GetPatchInfo(item3);
			}
			catch
			{
				continue;
			}
			if (patchInfo == null)
			{
				continue;
			}
			foreach (Patch item4 in patchInfo.Prefixes.Concat(patchInfo.Postfixes).Concat(patchInfo.Finalizers))
			{
				if (item4.owner == "akorit.nomadmodmanager.performance")
				{
					continue;
				}
				MethodInfo patchMethod = item4.PatchMethod;
				if (patchMethod == null || patchMethod.IsGenericMethodDefinition || patchMethod.DeclaringType == null || !dictionary.TryGetValue(patchMethod.DeclaringType.Assembly, out var value))
				{
					continue;
				}
				try
				{
					if (patchMethod.GetMethodBody() == null)
					{
						continue;
					}
				}
				catch
				{
					continue;
				}
				if (hashSet.Add(patchMethod))
				{
					list.Add((patchMethod, value));
				}
			}
		}
		return list;
	}

	private static void Pre(MethodBase __originalMethod, out long __state)
	{
		__state = 0L;
		if (_live && Thread.CurrentThread.ManagedThreadId == _mainThread && Map.TryGetValue(__originalMethod, out var value))
		{
			if (value.Depth++ > 0)
			{
				__state = -1L;
			}
			else
			{
				__state = Stopwatch.GetTimestamp();
			}
		}
	}

	private static void Fin(MethodBase __originalMethod, long __state)
	{
		if (__state != 0L && Map.TryGetValue(__originalMethod, out var value))
		{
			if (value.Depth > 0)
			{
				value.Depth--;
			}
			if (__state >= 0)
			{
				value.FrameTicks += Stopwatch.GetTimestamp() - __state;
				value.FrameCalls++;
			}
		}
	}

	private static IEnumerator FrameLoop()
	{
		WaitForEndOfFrame eof = new WaitForEndOfFrame();
		while (Running)
		{
			yield return eof;
			if (!Running)
			{
				break;
			}
			try
			{
				EndFrame();
			}
			catch (Exception ex)
			{
				ModManagerPlugin.Log.LogWarning((object)("Performance: " + ex.Message));
			}
			if (MaxMinutes > 0 && Elapsed.TotalMinutes >= (double)MaxMinutes)
			{
				Note = $"Stopped by itself after {MaxMinutes} minutes (Settings › Performance › MostMinutes).";
				ModManagerPlugin.I.Menu?.Toast("Mod performance: measuring stopped by itself after " + MaxMinutes + " minutes. The results stay on the Performance page.", good: true);
				Stop((MonoBehaviour)(object)ModManagerPlugin.I);
			}
		}
	}

	private static void EndFrame()
	{
		long timestamp = Stopwatch.GetTimestamp();
		long num = timestamp - _lastEnd;
		_lastEnd = timestamp;
		Frames++;
		_winFrames++;
		_winFrameTicks += num;
		double num2 = (double)num * TickMs;
		Stutter stutter = ((num2 >= 50.0 && Frames > 3) ? new Stutter
		{
			When = DateTime.Now,
			FrameMs = num2
		} : null);
		foreach (Bucket bucket in Buckets)
		{
			long frameTicks = bucket.FrameTicks;
			if (frameTicks > 0)
			{
				bucket.WinTicks += frameTicks;
				bucket.TotalTicks += frameTicks;
				if (frameTicks > bucket.PeakTicks)
				{
					bucket.PeakTicks = frameTicks;
					bucket.PeakMs = (double)frameTicks * TickMs;
				}
				if (stutter != null && (double)frameTicks * TickMs >= 1.0)
				{
					stutter.Mods.Add((bucket.Name, (double)frameTicks * TickMs));
					bucket.Stutters++;
				}
			}
			bucket.WinCalls += bucket.FrameCalls;
			bucket.TotalCalls += bucket.FrameCalls;
			bucket.FrameTicks = 0L;
			bucket.FrameCalls = 0;
			bucket.Depth = 0;
		}
		if (stutter != null)
		{
			stutter.Mods.Sort(((string Name, double Ms) a, (string Name, double Ms) c) => c.Ms.CompareTo(a.Ms));
			Stutters.Insert(0, stutter);
			if (Stutters.Count > 40)
			{
				Stutters.RemoveAt(Stutters.Count - 1);
			}
		}
		if (Time.realtimeSinceStartup - _winStart < 2f)
		{
			return;
		}
		double num3 = Math.Max(1L, _winFrames);
		double num4 = 0.0;
		foreach (Bucket bucket2 in Buckets)
		{
			bucket2.AvgMs = (double)bucket2.WinTicks * TickMs / num3;
			bucket2.CallsPerFrame = (double)bucket2.WinCalls / num3;
			bucket2.Share = ((_winFrameTicks > 0) ? ((double)bucket2.WinTicks / (double)_winFrameTicks) : 0.0);
			num4 += (double)bucket2.WinTicks;
			bucket2.WinTicks = (bucket2.WinCalls = 0L);
		}
		FrameMs = (double)_winFrameTicks * TickMs / num3;
		Fps = ((FrameMs > 0.0) ? (1000.0 / FrameMs) : 0.0);
		ModsMs = num4 * TickMs / num3;
		ModsShare = ((_winFrameTicks > 0) ? (num4 / (double)_winFrameTicks) : 0.0);
		_winFrames = 0L;
		_winFrameTicks = 0L;
		_winStart = Time.realtimeSinceStartup;
		int num5 = SafeGcCount();
		float num6 = (Time.realtimeSinceStartup - _gcClock) / 60f;
		if (num6 >= 0.25f)
		{
			CleanupsPerMin = (float)(num5 - _gcAtWindow) / num6;
			_gcAtWindow = num5;
			_gcClock = Time.realtimeSinceStartup;
		}
	}

	private static int SafeGcCount()
	{
		try
		{
			return GC.CollectionCount(0);
		}
		catch
		{
			return 0;
		}
	}

	public static string Report()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(string.Format("Nomad Mod Manager {0} - mod performance, measured for {1:mm\\:ss} ({2} frames)", "1.17.7", Elapsed, Frames));
		stringBuilder.AppendLine($"{Fps:0} fps, {FrameMs:0.0} ms a frame, mods {ModsMs:0.00} ms ({ModsShare:P0}), memory cleanups {CleanupsPerMin:0.#} a minute");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("Mod                               ms/frame   share   worst ms   calls/frame   in stutters");
		foreach (Bucket item in Buckets.OrderByDescending((Bucket x) => x.AvgMs))
		{
			stringBuilder.AppendLine($"{Clip(item.Name, 32),-32}  {item.AvgMs,8:0.000}  {item.Share,6:P1}  {item.PeakMs,9:0.0}  {item.CallsPerFrame,12:0.#}  {item.Stutters,12}");
		}
		if (Stutters.Count > 0)
		{
			stringBuilder.AppendLine();
			stringBuilder.AppendLine($"Stutters (frames over {50} ms), newest first:");
			foreach (Stutter stutter in Stutters)
			{
				stringBuilder.AppendLine($"  {stutter.When:HH:mm:ss}  {stutter.FrameMs,6:0} ms  " + ((stutter.Mods.Count == 0) ? "no mod took over 1 ms (the game itself)" : string.Join(", ", (from m in stutter.Mods.Take(3)
					select $"{m.Name} {m.Ms:0.0} ms").ToArray())));
			}
		}
		return stringBuilder.ToString();
	}

	private static string Clip(string s, int max)
	{
		if (s.Length > max)
		{
			return s.Substring(0, max - 1) + "…";
		}
		return s;
	}
}
