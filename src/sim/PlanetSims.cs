// Universe · simulation · the planets on the world's tick (S7, land and seas): each open rocky world a Body frame holding its own
// inside (PlanetCore), plates, impacts, air, weather and surface over its 100 regions, carried on each tick by the tick's years at its
// frame's rate (its proper time), in that order: the inside sets what the plates, volcanoes and air do, the air the weather, the
// weather the wearing of the land. Whatever lives on it does so through its IWorldLife (none, in the sterile universe; the game's
// life in the game), which these read and harm and never more. What happens is said as world events. Deterministic; saved as PLNT.
// A world's ground is made from its seed, not saved: whoever opens it gives its ground, and a saved world waits for that, its own
// years still adding up, and catches up when it is opened.
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    /// <summary>What a world is made from, worked out from its seed by whoever opens it.</summary>
    internal sealed class PlanetSpec
    {
        public double RadiusKm, DayHours, AgeAtStart, BaseK, TideM = 0.5, TiltDeg = 23.4, YearDays = 365.25; public bool Wet; public ulong Seed;
        /// <summary>Its star's surface temperature (K): the colour and kind of its light, for whatever lives there; the Sun's if none
        /// given. Not kept in a save: given afresh each time the world is opened, from its star.</summary>
        public double StarK = 5772;
        public void Write(System.IO.BinaryWriter o) { o.Write(RadiusKm); o.Write(DayHours); o.Write(AgeAtStart); o.Write(BaseK); o.Write(TideM); o.Write(TiltDeg); o.Write(YearDays); o.Write(Wet); o.Write(Seed); }
        public static PlanetSpec Read(System.IO.BinaryReader r) { return new PlanetSpec { RadiusKm = r.ReadDouble(), DayHours = r.ReadDouble(), AgeAtStart = r.ReadDouble(), BaseK = r.ReadDouble(), TideM = r.ReadDouble(), TiltDeg = r.ReadDouble(), YearDays = r.ReadDouble(), Wet = r.ReadBoolean(), Seed = r.ReadUInt64() }; }
    }

    /// <summary>One world's simulations, together.</summary>
    internal sealed class PlanetWorld
    {
        public ulong Frame; public PlanetSpec Spec; public double Lived;   // (Lived: its own years since the world began, at its frame's rate)
        public PlanetRegions Regions; public PlanetCore Core; public PlanetPlates Plates; public PlanetImpacts Impacts; public PlanetAir Air; public PlanetWeather Weather; public PlanetSurface Surface;
        public IWorldLife Life = NoLife.Instance;
        internal int SaidQuakes, SaidImpacts, SaidFlips; internal string SaidWeather = "";
        public double Age { get { return Spec.AgeAtStart + Lived; } }
    }

    internal sealed class PlanetSims : ISavedSim
    {
        private readonly SortedDictionary<ulong, PlanetWorld> _open = new SortedDictionary<ulong, PlanetWorld>();   // by frame id: the same order everywhere
        // saved worlds not opened again yet: their spec, their years, and their simulations' chunks, waiting for their ground
        private sealed class Waiting { public PlanetSpec Spec; public double Lived; public Chunk[] Chunks; public int[] Said; public string SaidWeather; }
        private readonly SortedDictionary<ulong, Waiting> _waiting = new SortedDictionary<ulong, Waiting>();

        /// <summary>Told when a world is opened (made, caught up, before its first tick) and when one is let go (its frame's id): for
        /// whatever rides on the worlds (the game's life). Null: nobody listens.</summary>
        public Action<WorldState, PlanetWorld> Opened { get; set; } public Action<ulong> Closed { get; set; }
        // the real hits heard (sim/SmallBodySims.cs: a rock of the system's own that truly crossed a world), taken at the next tick's start
        private sealed class HitHeard { public ulong Body; public double Km, Kms; }
        private readonly List<HitHeard> _hits = new List<HitHeard>();
        /// <summary>Hears the system's rocks hitting its worlds (once, when the world is made).</summary>
        public void Hear(WorldState w)
        {
            w.Events.Hear("body.impact", e =>
            {
                if (e.Args.Length < 5) return;
                _hits.Add(new HitHeard { Body = WorldState.ChildId(e.Args[0].Id, FrameKind.Body, e.Args[1].L), Km = e.Args[3].D, Kms = e.Args[4].D });
            });
        }
        public PlanetWorld Get(ulong frame) { PlanetWorld p; return _open.TryGetValue(frame, out p) ? p : null; }
        public IEnumerable<PlanetWorld> Open() { return _open.Values; }

        /// <summary>Opens a world under its Body frame from what it is made of and its ground (height in km above its sea, at a unit
        /// direction): its simulations made and, if it was saved, put back as they were. It is at its age now. An open one is returned as it is.</summary>
        public PlanetWorld Open(WorldState w, Frame body, PlanetSpec spec, Func<double, double, double, double> groundAt, IWorldLife life = null)
        {
            PlanetWorld p; if (_open.TryGetValue(body.Id, out p)) { if (life != null) p.Life = life; return p; }
            Waiting wt; bool saved = _waiting.TryGetValue(body.Id, out wt);
            if (saved) { double sk = spec.StarK; spec = wt.Spec; spec.StarK = sk; _waiting.Remove(body.Id); }   // (its star's temperature as it is now, never from the save)
            ulong sd = spec.Seed;
            p = new PlanetWorld { Frame = body.Id, Spec = spec, Lived = 0, Life = life ?? NoLife.Instance };
            p.Regions = new PlanetRegions(groundAt);
            p.Core = new PlanetCore(spec.RadiusKm, spec.Wet, Math.Abs(spec.DayHours), p.Age, sd ^ 0x9911UL);
            p.Plates = new PlanetPlates(spec.RadiusKm, sd ^ 0x9922UL);
            p.Impacts = new PlanetImpacts(sd ^ 0x9933UL);
            p.Air = new PlanetAir(spec.BaseK) { StarMass = Math.Pow(Math.Max(1000, spec.StarK) / 5772.0, 2.0) };   // (on the main sequence a star's mass from its surface heat, about (T / 5772 K)^2)
            p.Weather = new PlanetWeather(PlanetRegions.Count, spec.TideM) { TiltDeg = spec.TiltDeg };
            p.Surface = new PlanetSurface(p.Regions, p.Plates, groundAt, sd ^ 0x9944UL);
            if (saved)
            {
                foreach (var c in wt.Chunks)
                    switch (c.Name) { case "CORE": p.Core.Load(c); break; case "PLAT": p.Plates.Load(c); break; case "IMPC": p.Impacts.Load(c); break; case "AIR ": p.Air.Load(c); break; case "WTHR": p.Weather.Load(c); break; case "SURF": p.Surface.Load(c); break; }
                p.Lived = p.Core.Age - spec.AgeAtStart;                               // (as it was when saved: it catches up from there)
                CatchUp(p, wt.Lived);
            }
            else
            {
                // a lawful stand-in made real: every simulation set at the world's start (each starts its own clock there), then worked
                // on to the world's time now, so a world is the same whenever it is first looked at
                p.Core.Age = p.Age; p.Core.Update(); Step(p, -1);
                var f = w.Get(body.Id); CatchUp(p, w.Years * (f != null ? f.Rate / 4294967296.0 : 1));
            }
            // what happened while nobody was looking is its history, not news: only what happens from now on is said
            p.SaidQuakes = p.Plates.Total; p.SaidImpacts = p.Impacts.Total; p.SaidFlips = p.Core.Flips; p.SaidWeather = p.Weather.Events ?? "";
            _open[body.Id] = p;
            if (Opened != null) Opened(w, p);
            return p;
        }
        /// <summary>The most steps a world takes catching up, and the longest one (years): 100,000 years a step, as fine as the
        /// fastest time speed's ticks, up to 4,096 of them; a longer gap takes longer steps.</summary>
        public const int MostCatchUpSteps = 4096; public const double CatchUpStep = 1e5;
        // works a world on from where it is to <paramref name="lived"/> years past the world's start, in even steps (the same on
        // every machine, from the same gap)
        private static void CatchUp(PlanetWorld p, double lived)
        {
            double gap = lived - p.Lived; if (gap <= 0) return;
            int n = (int)Math.Min(MostCatchUpSteps, Math.Max(1, Math.Ceiling(gap / CatchUpStep))); double from = p.Lived;
            for (int k = 1; k <= n; k++) { p.Lived = from + gap * k / n; Step(p, -1); }
        }
        /// <summary>Lets a world go (its frame closed): opened again, it is made afresh from its seed at that time.</summary>
        public void Close(Frame body)
        {
            if (body == null) return; bool was = _open.Remove(body.Id) | _waiting.Remove(body.Id);
            if (was && Closed != null) Closed(body.Id);
        }

        // its simulations to its age, in order (seasonPhase negative: time too fast for seasons)
        private static void Step(PlanetWorld p, double seasonPhase)
        {
            var life = p.Life ?? NoLife.Instance;
            p.Core.Age = p.Age; p.Core.Update();
            p.Plates.Advance(p.Core, (x, y, z, share) => life.Disaster(x, y, z, share));
            p.Impacts.Advance(p.Core, life);
            double producers = 0; for (int i = 0; i < PlanetRegions.Count; i++) producers += life.RegionProducers(i);
            p.Air.Advance(p.Core, producers, 0, p.Spec.Wet);
            p.Weather.Update(p.Regions, p.Air, p.Age, p.Spec.Wet, seasonPhase);
            p.Surface.Advance(p.Core, life, p.Weather);
        }

        /// <summary>One world tick: every open world on by the tick's years at its frame's rate, and what happened said; a saved world
        /// waiting for its ground adds up its years.</summary>
        public void Tick(WorldState w, long tick, double years)
        {
            if (_hits.Count > 0)
            {
                foreach (var h in _hits) { PlanetWorld hp; if (_open.TryGetValue(h.Body, out hp)) { hp.Impacts.Hit(h.Km, h.Kms, hp.Life ?? NoLife.Instance); w.Events.Emit(tick, "planet.impact", WorldValue.OfId(hp.Frame), WorldValue.Of(hp.Impacts.Last ?? ""), WorldValue.Of(1L)); hp.SaidImpacts = hp.Impacts.Total; } }
                _hits.Clear();
            }
            if (years <= 0) return;
            foreach (var kv in _waiting) { var f = w.Get(kv.Key); kv.Value.Lived += years * (f != null ? f.Rate / 4294967296.0 : 1); }
            foreach (var p in _open.Values)
            {
                var f = w.Get(p.Frame); double rate = f != null ? f.Rate / 4294967296.0 : 1, yrs = years * rate;
                p.Lived += yrs;
                double yearLen = Math.Max(1e-3, p.Spec.YearDays / 365.25);
                double season = yrs < yearLen * 0.05 ? (p.Age / yearLen) - Math.Floor(p.Age / yearLen) : -1;   // (seasons only while a year takes many ticks)
                Step(p, season);
                Say(w, tick, p);
            }
        }

        // what happened on it since it was last said: earthquakes and eruptions, impacts, the field flipping, the weather turning
        private static void Say(WorldState w, long tick, PlanetWorld p)
        {
            var id = WorldValue.OfId(p.Frame);
            int newQuakes = p.Plates.Total - p.SaidQuakes;
            if (newQuakes > 0)
            {
                int from = Math.Max(0, p.Plates.Recent.Count - newQuakes);
                for (int i = from; i < p.Plates.Recent.Count; i++) { var e = p.Plates.Recent[i]; w.Events.Emit(tick, "planet.quake", id, WorldValue.Of(e.What ?? ""), WorldValue.Of(e.Size)); if ((e.What ?? "").Contains("eruption")) w.Events.Emit(tick, "planet.eruption", id, WorldValue.Of(e.Size), WorldValue.Of(e.X), WorldValue.Of(e.Y), WorldValue.Of(e.Z), WorldValue.Of(e.What ?? "")); }   // (an eruption said again as its own event: its VEI and where, for life's die-offs)
                if (newQuakes > p.Plates.Recent.Count) w.Events.Count(tick, "planet.quakes.unsaid", newQuakes - p.Plates.Recent.Count, id);
                p.SaidQuakes = p.Plates.Total;
            }
            if (p.Impacts.Total > p.SaidImpacts) { w.Events.Emit(tick, "planet.impact", id, WorldValue.Of(p.Impacts.Last ?? ""), WorldValue.Of((long)(p.Impacts.Total - p.SaidImpacts))); p.SaidImpacts = p.Impacts.Total; }
            if (p.Core.Flips > p.SaidFlips) { w.Events.Emit(tick, "planet.field.flipped", id, WorldValue.Of((long)(p.Core.Flips - p.SaidFlips))); p.SaidFlips = p.Core.Flips; }
            if (p.Weather.ReactorNew) { w.Events.Emit(tick, "planet.reactor", id, WorldValue.Of((long)p.Weather.Reactors)); p.Weather.ReactorNew = false; }   // (a natural fission reactor started: the strong force)
            if (!string.IsNullOrEmpty(p.Weather.ChemNew)) { w.Events.Emit(tick, "planet.chemistry", id, WorldValue.Of(p.Weather.ChemNew)); p.Weather.ChemNew = ""; }   // (compounds first made from the laid elements: their reaction ids, content/chemistry.unt)
            string we = p.Weather.Events ?? "";
            if (we.Length > 0 && we != p.SaidWeather) w.Events.Emit(tick, "planet.weather", id, WorldValue.Of(we));
            p.SaidWeather = we;
        }

        // ── saved with the world (PLNT): every world, open or waiting, its spec, its years and its simulations ──
        public Chunk Save()
        {
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms);
            var all = new SortedDictionary<ulong, Waiting>();
            foreach (var kv in _waiting) all[kv.Key] = kv.Value;
            foreach (var p in _open.Values)
                all[p.Frame] = new Waiting { Spec = p.Spec, Lived = p.Lived, Chunks = new[] { p.Core.Save(), p.Plates.Save(), p.Impacts.Save(), p.Air.Save(), p.Weather.Save(), p.Surface.Save() }, Said = new[] { p.SaidQuakes, p.SaidImpacts, p.SaidFlips }, SaidWeather = p.SaidWeather };
            o.Write(all.Count);
            foreach (var kv in all)
            {
                var wt = kv.Value; o.Write(kv.Key); wt.Spec.Write(o); o.Write(wt.Lived); foreach (int s in wt.Said) o.Write(s); o.Write(wt.SaidWeather ?? "");
                o.Write(wt.Chunks.Length); foreach (var c in wt.Chunks) { o.Write(c.Name); o.Write(c.Version); o.Write(c.Data.Length); o.Write(c.Data); }
            }
            o.Write(_hits.Count); foreach (var h in _hits) { o.Write(h.Body); o.Write(h.Km); o.Write(h.Kms); }   // (version 2: hits heard, not yet taken)
            o.Flush(); return new Chunk { Name = "PLNT", Version = 2, Data = ms.ToArray() };
        }
        /// <summary>Puts the saved worlds back: each waits for whoever opens it to give its ground and its life.</summary>
        public void Load(Chunk c)
        {
            if (c.Name != "PLNT" || c.Version > 2) throw new System.IO.InvalidDataException("not a planets chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data)); _open.Clear(); _waiting.Clear();
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                ulong id = r.ReadUInt64(); var wt = new Waiting { Spec = PlanetSpec.Read(r), Lived = r.ReadDouble(), Said = new[] { r.ReadInt32(), r.ReadInt32(), r.ReadInt32() }, SaidWeather = r.ReadString() };
                int m = r.ReadInt32(); wt.Chunks = new Chunk[m];
                for (int k = 0; k < m; k++) { var ch = new Chunk { Name = r.ReadString() }; ch.Version = r.ReadUInt32(); int len = r.ReadInt32(); ch.Data = r.ReadBytes(len); wt.Chunks[k] = ch; }
                _waiting[id] = wt;
            }
            _hits.Clear();
            if (c.Version >= 2) { int h = r.ReadInt32(); for (int i = 0; i < h; i++) _hits.Add(new HitHeard { Body = r.ReadUInt64(), Km = r.ReadDouble(), Kms = r.ReadDouble() }); }
        }
    }
}
