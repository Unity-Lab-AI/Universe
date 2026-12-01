// Universe · simulation · the open star systems on the world's tick (S2): each one's gravity (gen/SystemGravity.cs: the star and
// every planet and moon pulling on each other) carried on each tick by the tick's years at its System frame's rate, so the orbits
// are the world's, saved with it and the same in every replay; drawing only reads where the bodies are. Each tick every open Body
// frame inside it is put where its body is and moving as it moves, and its clock set by relativity: the depth of the wells it sits
// in (the star's and every other body's, G M / r c^2, summed) and its speed against the star (WorldState.RateFor). Saved as SSYS.
using System;
using System.Collections.Generic;
using Universe.Core;
using Universe.Gen;

namespace Universe.Sim
{
    internal sealed class SystemSims : ISavedSim
    {
        private const double CAuYr = 63241.077;                // light's speed in AU a year
        private readonly SortedDictionary<ulong, SpaceGen.StarSystem> _open = new SortedDictionary<ulong, SpaceGen.StarSystem>();   // by frame id
        // each system's place in its galaxy's well: the galaxy's flat turning speed (km/s) and its distance from the middle against the
        // disc's edge (the opener gives them, from the galaxy's laws and the star's place)
        private readonly Dictionary<ulong, double[]> _inGalaxy = new Dictionary<ulong, double[]>();
        private readonly SortedDictionary<ulong, Chunk> _waiting = new SortedDictionary<ulong, Chunk>();   // saved, not opened again yet
        // each system's small bodies (sim/SmallBodySims.cs: its asteroids and comets, the ones that truly hit said), open and saved
        private readonly SortedDictionary<ulong, SmallBodies> _rocks = new SortedDictionary<ulong, SmallBodies>(), _rocksWaiting = new SortedDictionary<ulong, SmallBodies>();
        /// <summary>The rocks each system gets.</summary>
        public const int RocksASystem = 512;
        /// <summary>An open system's small bodies (null: not open).</summary>
        /// <summary>The Dyson builds round systems' stars, by the system's frame: how complete (0 a first few mirrors, 1 a closed sphere) and
        /// who built it (the game's words). Kept for every system, open or not, and saved.</summary>
        public readonly SortedDictionary<ulong, KeyValuePair<double, string>> Dyson = new SortedDictionary<ulong, KeyValuePair<double, string>>();
        /// <summary>How complete the Dyson build round a system's star is (0 none).</summary>
        public double DysonOf(ulong sysFrame) { KeyValuePair<double, string> d; return Dyson.TryGetValue(sysFrame, out d) ? d.Key : 0; }
        public SmallBodies Rocks(ulong sysFrame) { SmallBodies r; return _rocks.TryGetValue(sysFrame, out r) ? r : null; }

        /// <summary>Puts an open system's gravity on the world's tick under its System frame (made at the world's time now if it has
        /// none yet; as it was saved, if it was).</summary>
        public void Open(WorldState w, Frame sysFrame, SpaceGen.StarSystem sys, double galaxyKmS = 0, double fromMiddle = 1)
        {
            if (sysFrame == null || sys == null) return;
            _inGalaxy[sysFrame.Id] = new[] { galaxyKmS, Math.Max(0.01, fromMiddle) };
            if (sys.Live == null) sys.Live = new SystemGravity(sys, w.Years);
            Chunk c; if (_waiting.TryGetValue(sysFrame.Id, out c)) { _waiting.Remove(sysFrame.Id); try { sys.Live.Load(c); } catch (System.IO.InvalidDataException) { } }
            sys.Live.OnTick = true; _open[sysFrame.Id] = sys;
            SmallBodies rk; if (_rocksWaiting.TryGetValue(sysFrame.Id, out rk)) _rocksWaiting.Remove(sysFrame.Id); else rk = SmallBodies.Make0(sysFrame.Id, sys.MassSol, sys.Luminosity, RocksASystem);
            rk.Frame = sysFrame.Id; _rocks[sysFrame.Id] = rk;
            Place(w, sysFrame, sys);
        }
        /// <summary>Lets a system go (closed): its gravity is the drawing's again until it is opened again.</summary>
        public void Close(Frame sysFrame)
        {
            if (sysFrame == null) return; SpaceGen.StarSystem s;
            if (_open.TryGetValue(sysFrame.Id, out s)) { if (s.Live != null) s.Live.OnTick = false; _open.Remove(sysFrame.Id); }
            _inGalaxy.Remove(sysFrame.Id);
            _waiting.Remove(sysFrame.Id); _rocks.Remove(sysFrame.Id); _rocksWaiting.Remove(sysFrame.Id);
        }

        /// <summary>One world tick: each open system on by the tick's years at its frame's rate, and its open bodies' frames placed and timed.</summary>
        public void Tick(WorldState w, long tick, double years)
        {
            if (years <= 0) return; var L = w.Laws;
            foreach (var kv in _open)
            {
                var f = w.Get(kv.Key); if (f == null) continue; var sys = kv.Value; var g = sys.Live; if (g == null) continue;
                double rate = f.Rate / 4294967296.0; int nb = sys.Bodies.Count; double au = Units.Au(1);
                SmallBodies rk; _rocks.TryGetValue(kv.Key, out rk);
                var p0 = rk != null ? Places(g, nb, au) : null;
                g.Advance(sys, g.T + years * rate, L.GravityOffYear, L.GravityOnYear);
                Place(w, f, sys);
                if (rk != null)
                {
                    // the rocks through the same stretch, the worlds between where they were and where they are now
                    var p1 = Places(g, nb, au); var gm = new double[nb]; var rad = new double[nb];
                    for (int b = 0; b < nb; b++) { gm[b] = 39.47841760435743 * Math.Max(0, sys.Bodies[b].MassKg) / 1.989e30; rad[b] = sys.Bodies[b].RadiusUnits / au; }
                    rk.Advance(w, tick, years * rate, g.StarGM, p0, p1, gm, rad, L.Gravity);
                }
            }
        }

        // every world's place against the star now (AU), three to a world
        private static double[] Places(SystemGravity g, int nb, double au)
        {
            var p = new double[3 * nb]; for (int b = 0; b < nb; b++) { double x, y, z; g.Place(b + 1, out x, out y, out z); p[3 * b] = x / au; p[3 * b + 1] = y / au; p[3 * b + 2] = z / au; }
            return p;
        }
        // every open Body frame in the system where its body is, moving as it moves, its clock from the wells it is in and its speed
        private void Place(WorldState w, Frame sysFrame, SpaceGen.StarSystem sys)
        {
            // the system's own clock: the galaxy's well where it is (a flat turning speed v holds a well of v^2 (1 + ln(edge / r)) below
            // the far universe) and its speed round the middle, v (the Sun: 230 km/s, about 2e-6 slow)
            double[] gk; if (_inGalaxy.TryGetValue(sysFrame.Id, out gk) && gk[0] > 0) { double b = gk[0] / 299792.458; sysFrame.Rate = WorldState.RateFor(b * b * (1 + DetMath.Log(1 / Math.Min(1, gk[1]))), b); }
            double sysRate = sysFrame.Rate / 4294967296.0;
            var g = sys.Live; if (g == null || sysFrame.ChildCount == 0) return;
            int n = sys.Bodies.Count; double au = Units.Au(1), c2 = CAuYr * CAuYr;
            foreach (var f in sysFrame.Children)
            {
                if (f.Kind != FrameKind.Body || f.Index < 0 || f.Index >= n) continue;
                int i = (int)f.Index + 1; double x, y, z, vx, vy, vz;
                g.Place(i, out x, out y, out z); g.Velocity(i, out vx, out vy, out vz);
                f.X = x; f.Y = y; f.Z = z; f.Vx = vx; f.Vy = vy; f.Vz = vz;
                // the wells it sits in: the star's and every other body's (a moon's planet the most of those)
                double depth = 0, xa = x / au, ya = y / au, za = z / au;
                depth += g.StarGM / Math.Max(1e-9, Math.Sqrt(xa * xa + ya * ya + za * za));
                for (int j = 1; j <= n; j++)
                {
                    if (j == i) continue; double bx, by, bz; g.Place(j, out bx, out by, out bz);
                    double dx = xa - bx / au, dy = ya - by / au, dz = za - bz / au, gm = 39.47841760435743 * Math.Max(0, sys.Bodies[j - 1].MassKg) / 1.989e30;
                    if (gm > 0) depth += gm / Math.Max(1e-9, Math.Sqrt(dx * dx + dy * dy + dz * dz));
                }
                double v = Math.Sqrt(vx * vx + vy * vy + vz * vz) / au / CAuYr;
                f.Rate = (long)Math.Round(WorldState.RateFor(depth / c2, v) * sysRate, MidpointRounding.ToEven);   // (clocks nest: its own rate in its system's, times the system's)
            }
        }

        // ── saved with the world (SSYS): every system's gravity, open or waiting ──
        public Chunk Save()
        {
            var all = new SortedDictionary<ulong, Chunk>(_waiting);
            foreach (var kv in _open) if (kv.Value.Live != null) all[kv.Key] = kv.Value.Live.Save();
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms);
            o.Write(all.Count); foreach (var kv in all) { o.Write(kv.Key); o.Write(kv.Value.Version); o.Write(kv.Value.Data.Length); o.Write(kv.Value.Data); }
            var rocks = new SortedDictionary<ulong, SmallBodies>(_rocksWaiting); foreach (var kv in _rocks) rocks[kv.Key] = kv.Value;   // (version 2: the small bodies)
            o.Write(rocks.Count); foreach (var kv in rocks) { o.Write(kv.Key); kv.Value.Write(o); }
            foreach (var kv in rocks) { o.Write(kv.Value.Captured.Count); foreach (long cid in kv.Value.Captured) o.Write(cid); }   // (version 3: the rocks caught as moons)
            o.Write(Dyson.Count); foreach (var kv in Dyson) { o.Write(kv.Key); o.Write(kv.Value.Key); o.Write(kv.Value.Value ?? ""); }   // (version 4: the Dyson builds)
            o.Flush(); return new Chunk { Name = "SSYS", Version = 4, Data = ms.ToArray() };
        }
        /// <summary>Puts the saved systems back: each waits for whoever opens it to give its system.</summary>
        public void Load(Chunk c)
        {
            _inGalaxy.Clear();
            if (c.Name != "SSYS" || c.Version > 4) throw new System.IO.InvalidDataException("not a systems chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data));
            foreach (var s in _open.Values) if (s.Live != null) s.Live.OnTick = false;
            _open.Clear(); _waiting.Clear();
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) { ulong id = r.ReadUInt64(); var ch = new Chunk { Name = "GRAV", Version = r.ReadUInt32() }; int len = r.ReadInt32(); ch.Data = r.ReadBytes(len); _waiting[id] = ch; }
            _rocks.Clear(); _rocksWaiting.Clear();
            var order = new List<ulong>();
            if (c.Version >= 2) { int m = r.ReadInt32(); for (int i = 0; i < m; i++) { ulong id = r.ReadUInt64(); _rocksWaiting[id] = SmallBodies.Read(r); order.Add(id); } }
            if (c.Version >= 3) foreach (var id in order) { int k = r.ReadInt32(); for (int j = 0; j < k; j++) _rocksWaiting[id].Captured.Add(r.ReadInt64()); }
            Dyson.Clear();
            if (c.Version >= 4) { int d = r.ReadInt32(); for (int i = 0; i < d; i++) { ulong id = r.ReadUInt64(); double done = r.ReadDouble(); string who = r.ReadString(); Dyson[id] = new KeyValuePair<double, string>(done, who); } }
        }
    }
}
