using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace NomadModManager
{
    /// <summary>
    /// Reads .zip files. The game's .NET has the decompressor (DeflateStream) but not the zip format around it
    /// (System.IO.Compression.ZipArchive isn't shipped), so this reads the zip's directory itself.
    /// Stored and deflated entries; no encryption, no zip64.
    /// </summary>
    internal sealed class MiniZip : IDisposable
    {
        internal sealed class Entry
        {
            public string Name = "";
            public int Method, Flags;
            public long Compressed, Size, HeaderOffset;
        }

        private readonly FileStream _fs;
        private readonly BinaryReader _r;
        public readonly List<Entry> Entries = new List<Entry>();
        private const long MaxTotal = 4L * 1024 * 1024 * 1024; // refuses zip bombs

        public MiniZip(string path)
        {
            _fs = File.OpenRead(path);
            _r = new BinaryReader(_fs);
            // End of central directory: the last 22 bytes, plus a comment of up to 64 KB.
            var len = _fs.Length;
            var tail = (int)Math.Min(len, 22 + 65535);
            _fs.Position = len - tail;
            var buf = _r.ReadBytes(tail);
            var eocd = -1;
            for (var i = buf.Length - 22; i >= 0; i--)
                if (buf[i] == 0x50 && buf[i + 1] == 0x4B && buf[i + 2] == 0x05 && buf[i + 3] == 0x06) { eocd = i; break; }
            if (eocd < 0) throw new InvalidDataException("This isn't a valid .zip file.");
            var count = BitConverter.ToUInt16(buf, eocd + 10);
            var cdOffset = BitConverter.ToUInt32(buf, eocd + 16);
            if (count == 0xFFFF || cdOffset == 0xFFFFFFFF) throw new InvalidDataException("This .zip uses the zip64 format, which isn't supported here.");

            _fs.Position = cdOffset;
            long total = 0;
            for (var i = 0; i < count; i++)
            {
                if (_r.ReadUInt32() != 0x02014B50) throw new InvalidDataException("The .zip file is damaged.");
                _r.ReadUInt16(); _r.ReadUInt16();                 // made by, needed
                var flags = _r.ReadUInt16();
                var method = _r.ReadUInt16();
                _r.ReadUInt32(); _r.ReadUInt32();                 // time/date, crc
                var comp = _r.ReadUInt32();
                var size = _r.ReadUInt32();
                var nameLen = _r.ReadUInt16();
                var extraLen = _r.ReadUInt16();
                var commentLen = _r.ReadUInt16();
                _r.ReadUInt16(); _r.ReadUInt16(); _r.ReadUInt32(); // disk, attributes
                var offset = _r.ReadUInt32();
                var name = Encoding.UTF8.GetString(_r.ReadBytes(nameLen)).Replace('\\', '/');
                _fs.Position += extraLen + commentLen;
                total += size;
                if (total > MaxTotal) throw new InvalidDataException("The .zip unpacks to more than 4 GB.");
                Entries.Add(new Entry { Name = name, Method = method, Flags = flags, Compressed = comp, Size = size, HeaderOffset = offset });
            }
        }

        public void Extract(Entry e, Stream to)
        {
            if ((e.Flags & 1) != 0) throw new InvalidDataException(e.Name + " is password-protected.");
            if (e.Method != 0 && e.Method != 8) throw new InvalidDataException(e.Name + " uses a compression the game can't unpack (only standard .zip is supported).");
            _fs.Position = e.HeaderOffset;
            if (_r.ReadUInt32() != 0x04034B50) throw new InvalidDataException("The .zip file is damaged.");
            _fs.Position = e.HeaderOffset + 26;
            var nameLen = _r.ReadUInt16();
            var extraLen = _r.ReadUInt16();
            _fs.Position = e.HeaderOffset + 30 + nameLen + extraLen;
            var raw = new SubStream(_fs, e.Compressed);
            var src = e.Method == 8 ? (Stream)new DeflateStream(raw, CompressionMode.Decompress) : raw;
            var buf = new byte[81920];
            long written = 0;
            int n;
            while ((n = src.Read(buf, 0, buf.Length)) > 0)
            {
                written += n;
                if (written > e.Size + 1024) throw new InvalidDataException(e.Name + " is bigger than the .zip says.");
                to.Write(buf, 0, n);
            }
            if (written != e.Size) throw new InvalidDataException(e.Name + " couldn't be unpacked completely.");
            if (src != raw) src.Dispose();
        }

        public void Dispose() { _r.Close(); _fs.Dispose(); }

        /// <summary>A window onto part of the zip, so the decompressor can't read past the entry.</summary>
        private sealed class SubStream : Stream
        {
            private readonly Stream _s;
            private long _left;
            public SubStream(Stream s, long length) { _s = s; _left = length; }
            public override int Read(byte[] buffer, int offset, int count)
            {
                if (_left <= 0) return 0;
                var n = _s.Read(buffer, offset, (int)Math.Min(count, _left));
                _left -= n;
                return n;
            }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long o, SeekOrigin so) => throw new NotSupportedException();
            public override void SetLength(long v) => throw new NotSupportedException();
            public override void Write(byte[] b, int o, int c) => throw new NotSupportedException();
        }
    }
}
