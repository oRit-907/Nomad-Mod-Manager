using System;
using System.Collections.Generic;
using System.IO;
using SharpCompress.Archives;
using SharpCompress.Archives.Rar;
using SharpCompress.Archives.SevenZip;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace NomadModManager;

internal static class Unpack
{
	private const long MaxTotal = 1073741824L;

	public static bool Handles(string ext)
	{
		if (!(ext == ".7z"))
		{
			return ext == ".rar";
		}
		return true;
	}

	public static Dictionary<string, byte[]> ReadAll(string path)
	{
		Dictionary<string, byte[]> dictionary = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
		string text = Path.GetExtension(path).ToLowerInvariant();
		using FileStream fileStream = File.OpenRead(path);
		IArchive obj;
		if (!(text == ".7z"))
		{
			IArchive val = (IArchive)(object)RarArchive.Open((Stream)fileStream, (ReaderOptions)null);
			obj = val;
		}
		else
		{
			IArchive val = (IArchive)(object)SevenZipArchive.Open((Stream)fileStream, (ReaderOptions)null);
			obj = val;
		}
		IArchive val2 = obj;
		try
		{
			IReader val3 = val2.ExtractAllEntries();
			try
			{
				long num = 0L;
				while (val3.MoveToNextEntry())
				{
					IEntry entry = val3.Entry;
					if (entry.IsDirectory)
					{
						continue;
					}
					if (entry.IsEncrypted)
					{
						throw new InvalidOperationException("This archive has a password, so it can't be unpacked here.");
					}
					string text2 = (entry.Key ?? "").Replace('\\', '/').TrimStart(new char[1] { '/' });
					if (text2.Length == 0)
					{
						continue;
					}
					using MemoryStream memoryStream = new MemoryStream();
					val3.WriteEntryTo((Stream)memoryStream);
					num += memoryStream.Length;
					if (num > 1073741824)
					{
						throw new InvalidOperationException("This archive unpacks to more than 1 GB, which is too big for a mod.");
					}
					dictionary[text2] = memoryStream.ToArray();
				}
				return dictionary;
			}
			finally
			{
				((IDisposable)val3)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)val2)?.Dispose();
		}
	}
}
