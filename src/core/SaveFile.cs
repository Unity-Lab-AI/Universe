// Universe · core · the save file: our own versioned binary chunks.
// A file starts with "DNAS" and the file version, then holds chunks: a four-letter name, the chunk's own version,
// its length, then its bytes, then (from file version 2) the CRC-32 of those bytes. A reader skips chunks it does not know, so newer saves still open in older games
// as far as they can, and each part of the game (universe, planets, life, civilizations, player) owns its own chunk.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Universe.Core
{
    internal static class SaveFile
    {
        public const uint FileVersion = 2;                                   // (2: a CRC-32 after each chunk; 1 still reads)

        /// <summary>Writes a save file from named chunks (name, version, bytes).</summary>
        public static void Write(string path, IList<Chunk> chunks)
        {
            using (Universe.Platform.Watchdog.Hold()) WriteHeld(path, chunks);   // (a big save can take longer than a stall: the watchdog waits)
        }
        private static void WriteHeld(string path, IList<Chunk> chunks)
        {
            string tmp = path + ".part";                                         // written aside first: a crash never leaves half a save
            using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            {
                var o = new BinaryWriter(f);
                o.Write(new[] { (byte)'D', (byte)'N', (byte)'A', (byte)'S' }); o.Write(FileVersion); o.Write(chunks.Count);
                foreach (var c in chunks)
                {
                    if (c.Name.Length != 4) throw new ArgumentException("chunk names are four letters: " + c.Name);
                    o.Write(System.Text.Encoding.ASCII.GetBytes(c.Name)); o.Write(c.Version); o.Write((long)c.Data.Length); o.Write(c.Data); o.Write(Crc32(c.Data));
                }
                o.Flush(); f.Flush(true);                                          // (on the disk itself before it takes the save's place)
            }
            // put in place in one step: the old save stays whole until the new one is, never a moment with neither
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }

        /// <summary>Reads every chunk of a save file.</summary>
        public static List<Chunk> Read(string path)
        {
            using (Universe.Platform.Watchdog.Hold()) return ReadHeld(path);
        }
        private static List<Chunk> ReadHeld(string path)
        {
            var list = new List<Chunk>();
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read))
            {
                var r = new BinaryReader(f);
                var magic = r.ReadBytes(4);
                if (magic.Length < 4 || magic[0] != 'D' || magic[1] != 'N' || magic[2] != 'A' || magic[3] != 'S') throw new InvalidDataException("not a " + Universe.Shell.PreviewText.AppName + " save");
                uint ver = r.ReadUInt32();
                if (ver > FileVersion) throw new InvalidDataException("this save is from a newer game (file version " + ver + ")");
                int n = r.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    string name = System.Text.Encoding.ASCII.GetString(Exactly(r, 4, "a chunk's name")); uint cv = r.ReadUInt32(); long len = r.ReadInt64();
                    if (len < 0 || len > f.Length - f.Position || len > int.MaxValue) throw new InvalidDataException("a damaged chunk: " + name + " (" + len + " bytes)");
                    var data = Exactly(r, (int)len, "chunk " + name);
                    if (ver >= 2 && r.ReadUInt32() != Crc32(data)) throw new InvalidDataException("a damaged chunk: " + name + " (its check does not match)");
                    list.Add(new Chunk { Name = name, Version = cv, Data = data });
                }
            }
            return list;
        }

        // n bytes, or the save is short: a cut-off file is never taken as whole
        private static byte[] Exactly(BinaryReader r, int n, string what)
        {
            var b = r.ReadBytes(n); if (b.Length != n) throw new InvalidDataException("the save ends partway through " + what); return b;
        }
        // the CRC-32 (IEEE, as zip and PNG use) of a chunk's bytes
        private static uint[] _crc;
        private static uint Crc32(byte[] data)
        {
            var t = _crc; if (t == null) { t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[i] = c; } _crc = t; }
            uint x = 0xFFFFFFFFu; for (int i = 0; i < data.Length; i++) x = t[(x ^ data[i]) & 0xFF] ^ (x >> 8); return ~x;
        }

        /// <summary>Writes every field of a struct by name, so fields can be added later and old saves still read.</summary>
        public static void WriteFields<T>(BinaryWriter o, T value) where T : struct
        {
            var fs = typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance);
            o.Write(fs.Length);
            object boxed = value;
            foreach (var fi in fs)
            {
                o.Write(fi.Name);
                if (fi.FieldType == typeof(float)) { o.Write((byte)1); o.Write((float)fi.GetValue(boxed)); }
                else if (fi.FieldType == typeof(int)) { o.Write((byte)2); o.Write((int)fi.GetValue(boxed)); }
                else if (fi.FieldType == typeof(double)) { o.Write((byte)3); o.Write((double)fi.GetValue(boxed)); }
                else throw new NotSupportedException("save: field type " + fi.FieldType.Name);
            }
        }

        /// <summary>Reads a struct written by <see cref="WriteFields"/>; fields the save does not have keep their defaults.</summary>
        public static T ReadFields<T>(BinaryReader r) where T : struct
        {
            object boxed = default(T);
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                string name = r.ReadString(); byte kind = r.ReadByte();
                object v = kind == 1 ? (object)r.ReadSingle() : kind == 2 ? (object)r.ReadInt32() : kind == 3 ? (object)r.ReadDouble() : null;
                if (v == null) throw new InvalidDataException("save: unknown field kind for " + name);
                var fi = typeof(T).GetField(name, BindingFlags.Public | BindingFlags.Instance);
                if (fi != null && fi.FieldType == v.GetType()) fi.SetValue(boxed, v);
            }
            return (T)boxed;
        }
    }

    internal sealed class Chunk { public string Name; public uint Version; public byte[] Data; }
}
