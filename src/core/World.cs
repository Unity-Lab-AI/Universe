// Universe · core · the one world state (ENGINE-REVAMP S1): the seed, the laws as they stand, the world tick, and a tree of frames
// from the universe down to a patch of ground, each with an id that never changes (worked out from its parent's id, its kind and
// its place among its siblings, never from the order things were looked at), so every machine, every save and every replay names
// the same thing the same way. Each frame keeps its place in its parent's frame in double, and its own time (its proper time, run
// at the rate its gravity and its speed give it). Everything the simulation changes lives here, never in statics.
using System;
using System.Collections.Generic;
using System.IO;

namespace Universe.Core
{
    /// <summary>The kinds of frame, from the largest down.</summary>
    internal enum FrameKind : byte { Universe = 0, Galaxy = 1, Region = 2, System = 3, Body = 4, Patch = 5 }

    /// <summary>One frame: a place with its own origin, inside its parent's.</summary>
    internal sealed class Frame
    {
        public ulong Id; public FrameKind Kind; public long Index; public Frame Parent;
        /// <summary>Where its origin is in its parent's frame, in the parent's units, and its velocity there (units a year).</summary>
        public double X, Y, Z, Vx, Vy, Vz;
        /// <summary>Its own time: proper time, in whole fixed-point steps (2^-32 of a world tick each), so it adds up the same everywhere.</summary>
        public long ProperTime;
        /// <summary>Its rate: proper time per world tick, as a fixed-point number (2^32 is one: time here runs as the far watcher's).</summary>
        public long Rate = 1L << 32;
        private readonly SortedDictionary<ulong, Frame> _children = new SortedDictionary<ulong, Frame>();
        /// <summary>Its open children, in id order (the same order on every machine).</summary>
        public IEnumerable<Frame> Children { get { return _children.Values; } }
        public int ChildCount { get { return _children.Count; } }
        internal void Add(Frame f) { _children[f.Id] = f; }
        internal bool Remove(ulong id) { return _children.Remove(id); }
        public override string ToString() { return Kind + " " + Index + " #" + Id.ToString("X16"); }
    }

    /// <summary>The laws as they stand now (content/physics.unt @law): changed only by the law.set command, saved with the world.</summary>
    internal sealed class Laws
    {
        /// <summary>Gravity on (true) or switched off.</summary>
        public bool Gravity = true;
        /// <summary>The year gravity last went off, and the year it last came back (NaN: never).</summary>
        public double GravityOffYear = double.NaN, GravityOnYear = double.NaN;
        /// <summary>How much a star has swollen with gravity gone (1: as it was).</summary>
        public double StarSwell = 1;
        /// <summary>The time control's step (an index into the time rates the content gives).</summary>
        public int TimeStep;
        public void Write(BinaryWriter o) { o.Write(Gravity); o.Write(GravityOffYear); o.Write(GravityOnYear); o.Write(StarSwell); o.Write(TimeStep); }
        public void Read(BinaryReader r) { Gravity = r.ReadBoolean(); GravityOffYear = r.ReadDouble(); GravityOnYear = r.ReadDouble(); StarSwell = r.ReadDouble(); TimeStep = r.ReadInt32(); }
    }

    /// <summary>A simulation that runs on the world's tick (the stars, and each sim as it comes onto the world): stepped once a tick, in
    /// the order it was added, after the tick's commands, by the tick's years.</summary>
    internal interface ITickSim { void Tick(WorldState w, long tick, double years); }
    /// <summary>A tick simulation with state of its own: saved with the world, and folded into the world's hash, so a replay is exact
    /// in it too.</summary>
    internal interface ISavedSim : ITickSim { Chunk Save(); }

    /// <summary>The world: its seed, its laws, its tick, its frames, its commands and its events.</summary>
    internal sealed class WorldState
    {
        public readonly ulong Seed;
        public readonly Laws Laws = new Laws();
        public readonly Commands Commands = new Commands();
        public readonly WorldEvents Events = new WorldEvents();
        public readonly Frame Root;
        /// <summary>The world tick it is at (the fixed clock: never frame time).</summary>
        public long Tick { get; private set; }
        /// <summary>World ticks a second of the player's watching: what a tick is, fixed for every machine.</summary>
        public const int TicksPerSecond = 30;
        /// <summary>The most ticks one drawn frame runs: a machine that falls further behind lets real time go, never the world's order.</summary>
        public const int MostTicksAFrame = 8;
        /// <summary>The world's own time, in years as the far watcher counts them (coordinate time): the sum of every tick's share.</summary>
        public double Years { get; private set; }
        /// <summary>The time control's rates, years a second for each step of it (Laws.TimeStep picks one): the content's, set by the view.</summary>
        public double[] TimeSpeeds = { 0 };
        /// <summary>Years each tick covers at the time control's step now.</summary>
        public double YearsPerTick { get { int k = Math.Max(0, Math.Min(TimeSpeeds.Length - 1, Laws.TimeStep)); return TimeSpeeds[k] / TicksPerSecond; } }
        // real seconds watched not yet a whole tick (the view's, not the world's: only how many ticks run depends on it, never what they do)
        private double _realLeft;
        /// <summary>How far toward the next tick the watched time has come (0 to 1), for drawing between two ticks.</summary>
        public double Between { get; private set; }
        /// <summary>The world's time to draw: its years, plus the share of the next tick the watched time has reached.</summary>
        public double YearsToDraw { get { return Years + Between * YearsPerTick; } }

        /// <summary>Runs the world's ticks that <paramref name="realSeconds"/> of watching buys (whole ticks only, at most
        /// MostTicksAFrame); what is left carries to the next frame. How many ticks a frame gets depends on the machine; what each
        /// tick does never does.</summary>
        public int Run(double realSeconds)
        {
            _realLeft += Math.Max(0, realSeconds); int n = 0; const double tick = 1.0 / TicksPerSecond;
            while (_realLeft >= tick && n < MostTicksAFrame) { Step(); _realLeft -= tick; n++; }
            if (_realLeft >= tick) _realLeft = tick * 0.999;                              // (far behind: real time let go, the world's ticks kept whole)
            Between = _realLeft / tick;
            return n;
        }
        /// <summary>Sets the world's time outright: only for opening a save or a bookmark of a moment (never during play).</summary>
        public void LoadYears(double years) { Years = years; _realLeft = 0; Between = 0; }
        private readonly Dictionary<ulong, Frame> _byId = new Dictionary<ulong, Frame>();
        private readonly List<ITickSim> _sims = new List<ITickSim>();
        /// <summary>Adds a simulation to the tick (each world makes the same ones in the same order, so a replay steps them alike).</summary>
        public void AddSim(ITickSim s) { if (s != null && !_sims.Contains(s)) _sims.Add(s); }
        /// <summary>The simulations on the tick, in the order they step.</summary>
        public IEnumerable<ITickSim> Sims { get { return _sims; } }

        public WorldState(ulong seed)
        {
            Seed = seed;
            Root = new Frame { Id = DetMath.Hash(seed, 0x0BE6155UL), Kind = FrameKind.Universe };
            _byId[Root.Id] = Root;
        }

        /// <summary>A frame's rate (proper time per world tick, 2^32 = one) from where it sits and how fast it moves: the weak-field
        /// clock rate root(1 - 2 phi - v^2), phi = G M / (r c^2) the depth of the wells it is in summed, v its speed over c (special and
        /// general relativity together; a frame at a hole's horizon stops, one at 0.999 c runs at a twenty-second). Deterministic.</summary>
        public static long RateFor(double wellDepth, double speedOverC)
        {
            double x = 1 - 2 * Math.Max(0, wellDepth) - speedOverC * speedOverC;
            if (x <= 0) return 0;                                                          // (at or past a horizon, or at light's speed: its clock stands)
            return (long)Math.Round(Math.Sqrt(x) * 4294967296.0, MidpointRounding.ToEven);
        }

        /// <summary>The stable id of a parent's child of a kind at a place among its siblings (the same on every machine, whether it is open or not).</summary>
        public static ulong ChildId(ulong parent, FrameKind kind, long index) { return DetMath.Hash(parent, (ulong)kind + 1, (ulong)index, 0xF7A3E5UL); }

        /// <summary>A frame by its id (null: not open).</summary>
        public Frame Get(ulong id) { Frame f; return _byId.TryGetValue(id, out f) ? f : null; }

        /// <summary>Opens (or finds) a parent's child: the camera or the simulation coming near enough to need it.</summary>
        public Frame Open(Frame parent, FrameKind kind, long index)
        {
            if (parent == null) throw new ArgumentNullException("parent");
            if (kind <= parent.Kind) throw new ArgumentException("a " + kind + " can't sit inside a " + parent.Kind);
            ulong id = ChildId(parent.Id, kind, index); Frame f;
            if (_byId.TryGetValue(id, out f)) return f;
            f = new Frame { Id = id, Kind = kind, Index = index, Parent = parent, ProperTime = parent.ProperTime, X = 0, Y = 0, Z = 0, Vx = 0, Vy = 0, Vz = 0 };   // (placed by whoever opens it)
            parent.Add(f); _byId[id] = f;
            return f;
        }

        /// <summary>Closes a frame and everything inside it (what it held folds back into its parent's sums: that is the simulation's).</summary>
        public void Close(Frame f)
        {
            if (f == null || f == Root) return;
            var stack = new Stack<Frame>(); stack.Push(f);
            while (stack.Count > 0) { var g = stack.Pop(); foreach (var c in g.Children) stack.Push(c); _byId.Remove(g.Id); }
            if (f.Parent != null) f.Parent.Remove(f.Id);
        }

        /// <summary>Every open frame, parents before children, siblings in id order.</summary>
        public IEnumerable<Frame> All()
        {
            var stack = new Stack<Frame>(); stack.Push(Root);
            while (stack.Count > 0)
            {
                var f = stack.Pop(); yield return f;
                var kids = new List<Frame>(f.Children); for (int i = kids.Count - 1; i >= 0; i--) stack.Push(kids[i]);
            }
        }

        // ── the world saved: its seed, tick, time, laws and every open frame (WRLD), with its commands still to come; its history goes in
        // the replay chunk (RPLY) beside it. Typed and versioned: a newer chunk is refused, an older one read as far as it goes ──
        public const uint SaveVersion = 1;
        public Chunk ToChunk()
        {
            var ms = new MemoryStream(); var o = new BinaryWriter(ms);
            o.Write(Seed); o.Write(Tick); o.Write(Years); o.Write(_realLeft); Laws.Write(o);
            var all = new List<Frame>(All()); o.Write(all.Count);
            foreach (var f in all)
            {
                o.Write(f.Id); o.Write((byte)f.Kind); o.Write(f.Index); o.Write(f.Parent != null ? f.Parent.Id : 0UL);
                o.Write(f.X); o.Write(f.Y); o.Write(f.Z); o.Write(f.Vx); o.Write(f.Vy); o.Write(f.Vz); o.Write(f.ProperTime); o.Write(f.Rate);
            }
            var wait = Commands.Waiting(); o.Write(wait.Count); foreach (var c in wait) c.Write(o);
            var seqs = new List<KeyValuePair<int, long>>(Commands.LastSeqs()); seqs.Sort((a, b) => a.Key.CompareTo(b.Key)); o.Write(seqs.Count); foreach (var kv in seqs) { o.Write(kv.Key); o.Write(kv.Value); }
            o.Flush(); return new Chunk { Name = "WRLD", Version = SaveVersion, Data = ms.ToArray() };
        }
        /// <summary>A world as a save had it (WRLD), with its history (from the replay chunk, may be empty). Its command kinds are
        /// registered by whoever opens it, as for a new world.</summary>
        public static WorldState FromChunk(Chunk c, IList<Command> history)
        {
            if (c == null || c.Name != "WRLD") throw new InvalidDataException("not a world");
            if (c.Version > SaveVersion) throw new InvalidDataException("this world is from a newer program (world version " + c.Version + ")");
            var r = new BinaryReader(new MemoryStream(c.Data));
            var w = new WorldState(r.ReadUInt64()); long tick = r.ReadInt64(); w.Years = r.ReadDouble(); w._realLeft = r.ReadDouble(); w.Laws.Read(r);
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                ulong id = r.ReadUInt64(); var kind = (FrameKind)r.ReadByte(); long index = r.ReadInt64(); ulong parent = r.ReadUInt64();
                Frame f;
                if (kind == FrameKind.Universe) f = w.Root;
                else { var p = w.Get(parent); if (p == null) throw new InvalidDataException("a damaged world: frame " + id.ToString("X16") + " without its parent"); f = w.Open(p, kind, index); }
                if (f.Id != id) throw new InvalidDataException("a damaged world: frame " + id.ToString("X16") + " does not match its place");
                f.X = r.ReadDouble(); f.Y = r.ReadDouble(); f.Z = r.ReadDouble(); f.Vx = r.ReadDouble(); f.Vy = r.ReadDouble(); f.Vz = r.ReadDouble(); f.ProperTime = r.ReadInt64(); f.Rate = r.ReadInt64();
            }
            var wait = new List<Command>(); int m = r.ReadInt32(); for (int i = 0; i < m; i++) wait.Add(Command.Read(r));
            var seqs = new Dictionary<int, long>(); int ns = r.ReadInt32(); for (int i = 0; i < ns; i++) { int p = r.ReadInt32(); seqs[p] = r.ReadInt64(); }
            w.Tick = tick; w.Commands.Restore(tick, history ?? new List<Command>(), wait, seqs);
            return w;
        }

        /// <summary>One world tick: its commands applied in order, each open frame's own time carried on at its rate, then its events
        /// handed out. (The simulations step inside it: the tick of S1 piece 4.)</summary>
        public List<WorldEvent> Step()
        {
            Commands.Apply(Tick, Events);
            double ypt = YearsPerTick; Years += ypt;                                        // (the time control as it stands after this tick's commands)
            foreach (var sim in _sims)
            {
                long t0 = Universe.Platform.Stats.Now();
                sim.Tick(this, Tick, ypt);                                                  // (the world's simulations, by the tick: never by frame time)
                Universe.Platform.Stats.Part("tick: " + sim.GetType().Name, t0);           // (each one's own time in the frame's parts, so a slow one is named)
            }
            foreach (var f in All()) f.ProperTime += f.Rate;
            var done = Events.EndTick();
            Tick++;
            return done;
        }
    }
}
