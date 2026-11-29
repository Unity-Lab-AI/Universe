// Universe · core · the world's hash and its replay (S1, the game's docs/COMMANDS-AND-EVENTS.md): a world is its seed and its ordered
// commands, so a replay is just those, with what made it (the program's version, the content it read) so that one made by another
// program, or against other content, is refused instead of drifting. The hash sums everything in the world state (its tick, its time,
// its laws, every open frame's place, speed and clock) in the one order every machine walks it: two machines that agree on it agree
// on the world, and a replay that ends on the same hash is the same world.
using System;
using System.Collections.Generic;
using System.IO;

namespace Universe.Core
{
    internal static class WorldHash
    {
        /// <summary>The world's hash now: its seed, tick, time, laws, every open frame, folded in the tree's own order, and every
        /// simulation's saved state (its chunk's name, version and bytes), in the order they step.</summary>
        public static ulong Of(WorldState w)
        {
            ulong h = DetMath.Hash(w.Seed, (ulong)w.Tick, DetMath.Bits(w.Years));
            var L = w.Laws;
            h = DetMath.Hash(h, L.Gravity ? 1UL : 0UL, DetMath.Bits(L.GravityOffYear), DetMath.Bits(L.GravityOnYear));
            h = DetMath.Hash(h, DetMath.Bits(L.StarSwell), (ulong)L.TimeStep);
            foreach (var f in w.All())
            {
                h = DetMath.Hash(h, f.Id, (ulong)f.ProperTime, (ulong)f.Rate);
                h = DetMath.Hash(h, DetMath.Bits(f.X), DetMath.Bits(f.Y), DetMath.Bits(f.Z));
                h = DetMath.Hash(h, DetMath.Bits(f.Vx), DetMath.Bits(f.Vy), DetMath.Bits(f.Vz));
            }
            foreach (var s in w.Sims)
            {
                var saved = s as ISavedSim; if (saved == null) continue;
                var c = saved.Save(); foreach (char ch in c.Name ?? "") h = DetMath.Hash(h, ch);
                h = DetMath.Hash(h, c.Version); ulong word = 0; int k = 0; var bytes = c.Data ?? new byte[0];
                for (int j = 0; j < bytes.Length; j++) { word = word << 8 | bytes[j]; if (++k == 8) { h = DetMath.Hash(h, word); word = 0; k = 0; } }
                h = DetMath.Hash(h, word, (ulong)bytes.Length);
            }
            return h;
        }

        /// <summary>The content's hash: every file under the folder, by its path from there (ordinal, with / between) and its bytes, so
        /// the same content gives the same hash on every machine and a single changed byte gives another.</summary>
        public static ulong Content(string folder)
        {
            if (!Directory.Exists(folder)) return 0;
            var files = new List<string>(Directory.GetFiles(folder, "*", SearchOption.AllDirectories));
            var names = files.ConvertAll(p => p.Substring(folder.Length).TrimStart('\\', '/').Replace('\\', '/'));
            var order = new int[files.Count]; for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) => string.CompareOrdinal(names[a], names[b]));
            ulong h = 0xC0471E47UL;
            foreach (int i in order)
            {
                foreach (char c in names[i]) h = DetMath.Hash(h, c);
                var bytes = File.ReadAllBytes(files[i]); ulong word = 0; int k = 0;
                for (int j = 0; j < bytes.Length; j++) { word = word << 8 | bytes[j]; if (++k == 8) { h = DetMath.Hash(h, word); word = 0; k = 0; } }
                h = DetMath.Hash(h, word, (ulong)bytes.Length);
            }
            return h;
        }
    }

    /// <summary>A replay: what made the world, its seed, its commands in order, and the tick and hash it reached.</summary>
    internal sealed class Replay
    {
        public const uint Version = 1;
        public string Engine = ""; public ulong ContentHash, Seed; public List<Command> Commands = new List<Command>();
        public long EndTick; public ulong EndHash;

        /// <summary>The replay of a world as it stands.</summary>
        public static Replay Of(WorldState w, string engine, ulong contentHash)
        {
            return new Replay { Engine = engine ?? "", ContentHash = contentHash, Seed = w.Seed, Commands = new List<Command>(w.Commands.History), EndTick = w.Tick, EndHash = WorldHash.Of(w) };
        }
        /// <summary>As a save chunk (RPLY), for SaveFile.</summary>
        public Chunk ToChunk()
        {
            var ms = new MemoryStream(); var o = new BinaryWriter(ms);
            o.Write(Engine); o.Write(ContentHash); o.Write(Seed); o.Write(EndTick); o.Write(EndHash);
            o.Write(Commands.Count); foreach (var c in Commands) c.Write(o);
            o.Flush(); return new Chunk { Name = "RPLY", Version = Version, Data = ms.ToArray() };
        }
        public static Replay FromChunk(Chunk c)
        {
            if (c == null || c.Name != "RPLY") throw new InvalidDataException("not a replay");
            if (c.Version > Version) throw new InvalidDataException("this replay is from a newer program (replay version " + c.Version + ")");
            var r = new BinaryReader(new MemoryStream(c.Data));
            var p = new Replay { Engine = r.ReadString(), ContentHash = r.ReadUInt64(), Seed = r.ReadUInt64(), EndTick = r.ReadInt64(), EndHash = r.ReadUInt64() };
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) p.Commands.Add(Command.Read(r));
            return p;
        }
        /// <summary>Why this replay can't be played here (null: it can): made by another program, or against other content.</summary>
        public string Refuses(string engine, ulong contentHash)
        {
            if (Engine != engine) return "made by " + (Engine.Length > 0 ? Engine : "an unknown program") + ", not " + engine;
            if (ContentHash != contentHash) return "made against other content (its content " + ContentHash.ToString("X16") + ", here " + contentHash.ToString("X16") + ")";
            return null;
        }
        /// <summary>Plays it into a fresh world (made by <paramref name="make"/> from the seed, with its command kinds registered), tick by
        /// tick to its end, and says whether it reached the same hash.</summary>
        public bool PlayInto(Func<ulong, WorldState> make, out WorldState world, out ulong hash)
        {
            world = make(Seed);
            foreach (var c in Commands) world.Commands.Add(new Command { Tick = c.Tick, Player = c.Player, Seq = c.Seq, Kind = c.Kind, Args = c.Args, AppliedAt = c.AppliedAt });   // (each dealt with at the tick it was the first time: a late one is late again)
            while (world.Tick < EndTick) world.Step();
            hash = WorldHash.Of(world);
            return hash == EndHash;
        }
    }
}
