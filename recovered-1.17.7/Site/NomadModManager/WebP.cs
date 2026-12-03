using System;
using System.IO;
using System.Runtime.InteropServices;
using BepInEx;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NomadModManager;

internal static class WebP
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate IntPtr DecodeRgba(IntPtr data, UIntPtr size, out int width, out int height);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void FreeFn(IntPtr ptr);

	private const uint LoadWithAlteredSearchPath = 8u;

	private static bool _tried;

	private static DecodeRgba _decode;

	private static FreeFn _free;

	[DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);

	[DllImport("kernel32", CharSet = CharSet.Ansi, SetLastError = true)]
	private static extern IntPtr GetProcAddress(IntPtr module, string name);

	public static bool IsWebP(byte[] d)
	{
		if (d != null && d.Length > 12 && d[0] == 82 && d[1] == 73 && d[2] == 70 && d[3] == 70 && d[8] == 87 && d[9] == 69 && d[10] == 66)
		{
			return d[11] == 80;
		}
		return false;
	}

	private static bool Load()
	{
		if (_tried)
		{
			return _decode != null;
		}
		_tried = true;
		try
		{
			string text = Path.Combine(Pending.Dir(Paths.GameRootPath), "native");
			try
			{
				string text2 = Path.Combine(Path.Combine(Path.GetDirectoryName(typeof(WebP).Assembly.Location) ?? "", "data"), "native");
				if (!File.Exists(Path.Combine(text, "libwebp.dll")) && File.Exists(Path.Combine(text2, "libwebp.dll")))
				{
					text = text2;
				}
			}
			catch
			{
			}
			string path = Path.Combine(text, "libwebp.dll");
			try
			{
				if (Directory.Exists(text))
				{
					string[] files = Directory.GetFiles(text, "*.nmm-new");
					foreach (string text3 in files)
					{
						string text4 = text3.Substring(0, text3.Length - ".nmm-new".Length);
						if (File.Exists(text4))
						{
							File.Delete(text4);
						}
						File.Move(text3, text4);
					}
				}
			}
			catch (Exception ex)
			{
				ModManagerPlugin.Log.LogWarning((object)("Thumbnails: couldn't finish the libwebp update: " + ex.Message));
			}
			if (!File.Exists(path))
			{
				ModManagerPlugin.Log.LogWarning((object)("Thumbnails: libwebp.dll is missing from " + text));
				return false;
			}
			IntPtr intPtr = LoadLibraryExW(path, IntPtr.Zero, 8u);
			if (intPtr == IntPtr.Zero)
			{
				ModManagerPlugin.Log.LogWarning((object)("Thumbnails: couldn't load libwebp (error " + Marshal.GetLastWin32Error() + ")"));
				return false;
			}
			IntPtr procAddress = GetProcAddress(intPtr, "WebPDecodeRGBA");
			IntPtr procAddress2 = GetProcAddress(intPtr, "WebPFree");
			if (procAddress == IntPtr.Zero || procAddress2 == IntPtr.Zero)
			{
				return false;
			}
			_decode = (DecodeRgba)Marshal.GetDelegateForFunctionPointer(procAddress, typeof(DecodeRgba));
			_free = (FreeFn)Marshal.GetDelegateForFunctionPointer(procAddress2, typeof(FreeFn));
			return true;
		}
		catch (Exception ex2)
		{
			ModManagerPlugin.Log.LogWarning((object)("Thumbnails: " + ex2.Message));
			_decode = null;
			return false;
		}
	}

	public static Texture2D Decode(byte[] data)
	{
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected O, but got Unknown
		if (!Load())
		{
			return null;
		}
		GCHandle gCHandle = GCHandle.Alloc(data, GCHandleType.Pinned);
		IntPtr intPtr = IntPtr.Zero;
		try
		{
			intPtr = _decode(gCHandle.AddrOfPinnedObject(), (UIntPtr)(ulong)data.Length, out var width, out var height);
			if (intPtr == IntPtr.Zero || width <= 0 || height <= 0 || width > 8192 || height > 8192)
			{
				return null;
			}
			int num = width * 4;
			byte[] array = new byte[num * height];
			for (int i = 0; i < height; i++)
			{
				Marshal.Copy(new IntPtr(intPtr.ToInt64() + (long)i * (long)num), array, (height - 1 - i) * num, num);
			}
			Texture2D val = new Texture2D(width, height, (TextureFormat)4, false);
			val.LoadRawTextureData(array);
			val.Apply(false, true);
			return val;
		}
		catch (Exception ex)
		{
			ModManagerPlugin.Log.LogWarning((object)("Thumbnail decode failed: " + ex.Message));
			return null;
		}
		finally
		{
			if (intPtr != IntPtr.Zero)
			{
				try
				{
					_free(intPtr);
				}
				catch
				{
				}
			}
			gCHandle.Free();
		}
	}

	public static byte[] DecodeRaw(byte[] data, int maxW, out int w, out int h)
	{
		w = (h = 0);
		if (!Load())
		{
			return null;
		}
		GCHandle gCHandle = GCHandle.Alloc(data, GCHandleType.Pinned);
		IntPtr intPtr = IntPtr.Zero;
		try
		{
			intPtr = _decode(gCHandle.AddrOfPinnedObject(), (UIntPtr)(ulong)data.Length, out w, out h);
			if (intPtr == IntPtr.Zero || w <= 0 || h <= 0 || w > 8192 || h > 8192)
			{
				return null;
			}
			int num = w * 4;
			byte[] array = new byte[num * h];
			for (int i = 0; i < h; i++)
			{
				Marshal.Copy(new IntPtr(intPtr.ToInt64() + (long)i * (long)num), array, (h - 1 - i) * num, num);
			}
			while (w > maxW && w >= 2 && h >= 2)
			{
				array = Half(array, ref w, ref h);
			}
			return array;
		}
		catch
		{
			return null;
		}
		finally
		{
			if (intPtr != IntPtr.Zero)
			{
				try
				{
					_free(intPtr);
				}
				catch
				{
				}
			}
			gCHandle.Free();
		}
	}

	private static byte[] Half(byte[] src, ref int w, ref int h)
	{
		int num = w / 2;
		int num2 = h / 2;
		byte[] array = new byte[num * num2 * 4];
		for (int i = 0; i < num2; i++)
		{
			for (int j = 0; j < num; j++)
			{
				int num3 = (2 * i * w + 2 * j) * 4;
				int num4 = num3 + 4;
				int num5 = num3 + w * 4;
				int num6 = num5 + 4;
				int num7 = (i * num + j) * 4;
				for (int k = 0; k < 4; k++)
				{
					array[num7 + k] = (byte)(src[num3 + k] + src[num4 + k] + src[num5 + k] + src[num6 + k] + 2 >> 2);
				}
			}
		}
		w = num;
		h = num2;
		return array;
	}
}
