using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace NomadModManager;

internal sealed class MiniZip : IDisposable
{
	internal sealed class Entry
	{
		public string Name = "";

		public int Method;

		public int Flags;

		public long Compressed;

		public long Size;

		public long HeaderOffset;
	}

	private sealed class SubStream : Stream
	{
		private readonly Stream _s;

		private long _left;

		public override bool CanRead => true;

		public override bool CanSeek => false;

		public override bool CanWrite => false;

		public override long Length
		{
			get
			{
				throw new NotSupportedException();
			}
		}

		public override long Position
		{
			get
			{
				throw new NotSupportedException();
			}
			set
			{
				throw new NotSupportedException();
			}
		}

		public SubStream(Stream s, long length)
		{
			_s = s;
			_left = length;
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			if (_left <= 0)
			{
				return 0;
			}
			int num = _s.Read(buffer, offset, (int)Math.Min(count, _left));
			_left -= num;
			return num;
		}

		public override void Flush()
		{
		}

		public override long Seek(long o, SeekOrigin so)
		{
			throw new NotSupportedException();
		}

		public override void SetLength(long v)
		{
			throw new NotSupportedException();
		}

		public override void Write(byte[] b, int o, int c)
		{
			throw new NotSupportedException();
		}
	}

	private readonly FileStream _fs;

	private readonly BinaryReader _r;

	public readonly List<Entry> Entries = new List<Entry>();

	private const long MaxTotal = 4294967296L;

	public MiniZip(string path)
	{
		_fs = File.OpenRead(path);
		_r = new BinaryReader(_fs);
		long length = _fs.Length;
		int num = (int)Math.Min(length, 65557L);
		_fs.Position = length - num;
		byte[] array = _r.ReadBytes(num);
		int num2 = -1;
		for (int num3 = array.Length - 22; num3 >= 0; num3--)
		{
			if (array[num3] == 80 && array[num3 + 1] == 75 && array[num3 + 2] == 5 && array[num3 + 3] == 6)
			{
				num2 = num3;
				break;
			}
		}
		if (num2 < 0)
		{
			throw new InvalidDataException("This isn't a valid .zip file.");
		}
		ushort num4 = BitConverter.ToUInt16(array, num2 + 10);
		uint num5 = BitConverter.ToUInt32(array, num2 + 16);
		if (num4 == ushort.MaxValue || num5 == uint.MaxValue)
		{
			throw new InvalidDataException("This .zip uses the zip64 format, which isn't supported here.");
		}
		_fs.Position = num5;
		long num6 = 0L;
		for (int i = 0; i < num4; i++)
		{
			if (_r.ReadUInt32() != 33639248)
			{
				throw new InvalidDataException("The .zip file is damaged.");
			}
			_r.ReadUInt16();
			_r.ReadUInt16();
			ushort flags = _r.ReadUInt16();
			ushort method = _r.ReadUInt16();
			_r.ReadUInt32();
			_r.ReadUInt32();
			uint num7 = _r.ReadUInt32();
			uint num8 = _r.ReadUInt32();
			ushort count = _r.ReadUInt16();
			ushort num9 = _r.ReadUInt16();
			ushort num10 = _r.ReadUInt16();
			_r.ReadUInt16();
			_r.ReadUInt16();
			_r.ReadUInt32();
			uint num11 = _r.ReadUInt32();
			string name = Encoding.UTF8.GetString(_r.ReadBytes(count)).Replace('\\', '/');
			_fs.Position += num9 + num10;
			num6 += num8;
			if (num6 > 4294967296L)
			{
				throw new InvalidDataException("The .zip unpacks to more than 4 GB.");
			}
			Entries.Add(new Entry
			{
				Name = name,
				Method = method,
				Flags = flags,
				Compressed = num7,
				Size = num8,
				HeaderOffset = num11
			});
		}
	}

	public void Extract(Entry e, Stream to)
	{
		if ((e.Flags & 1) != 0)
		{
			throw new InvalidDataException(e.Name + " is password-protected.");
		}
		if (e.Method != 0 && e.Method != 8)
		{
			throw new InvalidDataException(e.Name + " uses a compression the game can't unpack (only standard .zip is supported).");
		}
		_fs.Position = e.HeaderOffset;
		if (_r.ReadUInt32() != 67324752)
		{
			throw new InvalidDataException("The .zip file is damaged.");
		}
		_fs.Position = e.HeaderOffset + 26;
		ushort num = _r.ReadUInt16();
		ushort num2 = _r.ReadUInt16();
		_fs.Position = e.HeaderOffset + 30 + num + num2;
		SubStream subStream = new SubStream(_fs, e.Compressed);
		Stream stream = ((e.Method == 8) ? ((Stream)new DeflateStream(subStream, CompressionMode.Decompress)) : ((Stream)subStream));
		byte[] array = new byte[81920];
		long num3 = 0L;
		int num4;
		while ((num4 = stream.Read(array, 0, array.Length)) > 0)
		{
			num3 += num4;
			if (num3 > e.Size + 1024)
			{
				throw new InvalidDataException(e.Name + " is bigger than the .zip says.");
			}
			to.Write(array, 0, num4);
		}
		if (num3 != e.Size)
		{
			throw new InvalidDataException(e.Name + " couldn't be unpacked completely.");
		}
		if (stream != subStream)
		{
			stream.Dispose();
		}
	}

	public void Dispose()
	{
		_r.Close();
		_fs.Dispose();
	}
}
