using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NomadModManager;

internal static class Zip
{
	private static uint[] _crc;

	private static uint Crc32(byte[] data)
	{
		if (_crc == null)
		{
			_crc = new uint[256];
			for (uint num = 0u; num < 256; num++)
			{
				uint num2 = num;
				for (int i = 0; i < 8; i++)
				{
					num2 = (((num2 & 1) != 0) ? (0xEDB88320u ^ (num2 >> 1)) : (num2 >> 1));
				}
				_crc[num] = num2;
			}
		}
		uint num3 = uint.MaxValue;
		foreach (byte b in data)
		{
			num3 = _crc[(num3 ^ b) & 0xFF] ^ (num3 >> 8);
		}
		return num3 ^ 0xFFFFFFFFu;
	}

	public static void Write(string path, List<(string Name, byte[] Data)> files)
	{
		using FileStream fileStream = new FileStream(path, FileMode.Create, FileAccess.Write);
		using BinaryWriter binaryWriter = new BinaryWriter(fileStream);
		List<(byte[], uint, int, int)> list = new List<(byte[], uint, int, int)>();
		DateTime now = DateTime.Now;
		ushort value = (ushort)((now.Hour << 11) | (now.Minute << 5) | (now.Second / 2));
		ushort value2 = (ushort)((now.Year - 1980 << 9) | (now.Month << 5) | now.Day);
		foreach (var file in files)
		{
			string item = file.Name;
			byte[] item2 = file.Data;
			byte[] bytes = Encoding.UTF8.GetBytes(item.Replace('\\', '/'));
			uint num = Crc32(item2);
			int item3 = (int)fileStream.Position;
			binaryWriter.Write(67324752u);
			binaryWriter.Write((ushort)20);
			binaryWriter.Write((ushort)2048);
			binaryWriter.Write((ushort)0);
			binaryWriter.Write(value);
			binaryWriter.Write(value2);
			binaryWriter.Write(num);
			binaryWriter.Write(item2.Length);
			binaryWriter.Write(item2.Length);
			binaryWriter.Write((ushort)bytes.Length);
			binaryWriter.Write((ushort)0);
			binaryWriter.Write(bytes);
			binaryWriter.Write(item2);
			list.Add((bytes, num, item2.Length, item3));
		}
		int num2 = (int)fileStream.Position;
		foreach (var (array, value3, value4, value5) in list)
		{
			binaryWriter.Write(33639248u);
			binaryWriter.Write((ushort)20);
			binaryWriter.Write((ushort)20);
			binaryWriter.Write((ushort)2048);
			binaryWriter.Write((ushort)0);
			binaryWriter.Write(value);
			binaryWriter.Write(value2);
			binaryWriter.Write(value3);
			binaryWriter.Write(value4);
			binaryWriter.Write(value4);
			binaryWriter.Write((ushort)array.Length);
			binaryWriter.Write((ushort)0);
			binaryWriter.Write((ushort)0);
			binaryWriter.Write((ushort)0);
			binaryWriter.Write((ushort)0);
			binaryWriter.Write(0u);
			binaryWriter.Write(value5);
			binaryWriter.Write(array);
		}
		int value6 = (int)fileStream.Position - num2;
		binaryWriter.Write(101010256u);
		binaryWriter.Write((ushort)0);
		binaryWriter.Write((ushort)0);
		binaryWriter.Write((ushort)list.Count);
		binaryWriter.Write((ushort)list.Count);
		binaryWriter.Write(value6);
		binaryWriter.Write(num2);
		binaryWriter.Write((ushort)0);
	}
}
