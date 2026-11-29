// Universe · simulation · the stars burning on the world's tick (S5): each open system's star a StarBurn under its System frame,
// burnt each tick by the tick's years at its frame's own rate (its proper time), and saying as world events what happens to it
// (star.phase, star.died, supernova), so the game's souls and milestones hear them. A star not open is a lawful stand-in: the same
// model, burnt from its birth age to the world's time when it is opened, so a star is the same whenever and wherever it is looked at.
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class StarSims : ISavedSim
    {
        private readonly SortedDictionary<ulong, StarBurn> _open = new SortedDictionary<ulong, StarBurn>();   // by frame id: the same order everywhere
        private readonly Dictionary<ulong, double> _birth = new Dictionary<ulong, double>();                   // each open star's age when the world began
        // ── the catalogue (every player hears the same universe): the stars that matter, each with the world time it dies at and how,
        // worked out once from its own model; when the world's time passes it, its death is said, open or not ──
        private sealed class Known { public ulong Frame; public double DiesAt; public string How; public double Remnant, BirthMass; public bool Said; }
        private readonly SortedDictionary<ulong, Known> _known = new SortedDictionary<ulong, Known>();
        /// <summary>Puts a star in the catalogue (a system a player has opened: its worlds are known), its death worked out from its model.</summary>
        public void Catalogue(WorldState w, Frame f, double birthMass, double z, double ageAtStart)
        {
            if (f == null || _known.ContainsKey(f.Id)) return;
            var s = new StarBurn(birthMass, z); double lived = 0, step = 1e8, limit = 2e11;
            while (!s.Dead && lived < limit) { s.Advance(step); lived = s.Age; step = Math.Max(1e4, Math.Min(5e8, step)); }
            if (!s.Dead) { _known[f.Id] = new Known { Frame = f.Id, DiesAt = double.PositiveInfinity, BirthMass = birthMass }; return; }   // (it outlives everything the world will see)
            string how = s.Phase == StarPhase.WhiteDwarf ? "white dwarf" : s.Phase == StarPhase.NeutronStar ? "supernova, neutron star" : "supernova, black hole";
            _known[f.Id] = new Known { Frame = f.Id, DiesAt = s.EndedAt - ageAtStart, How = how, Remnant = s.Mass, BirthMass = birthMass, Said = s.EndedAt <= ageAtStart };   // (already dead when the world began: never said)
        }

        /// <summary>The open stars, by their System frame's id.</summary>
        public StarBurn Get(ulong frame) { StarBurn s; return _open.TryGetValue(frame, out s) ? s : null; }

        /// <summary>Opens a star under its frame: its birth mass and metals, and its age when the world began; it is burnt to the world's
        /// time now (the stand-in made real), and from here on burns tick by tick.</summary>
        public StarBurn Open(WorldState w, Frame f, double birthMass, double z, double ageAtStart)
        {
            StarBurn s; if (_open.TryGetValue(f.Id, out s)) return s;
            s = new StarBurn(birthMass, z); s.Advance(Math.Max(0, ageAtStart + w.Years));
            _open[f.Id] = s; _birth[f.Id] = ageAtStart;
            return s;
        }
        /// <summary>Lets a star go back to being a stand-in (its system closed): opened again, it is worked out afresh to that time.</summary>
        public void Close(Frame f) { if (f == null) return; _open.Remove(f.Id); _birth.Remove(f.Id); }

        /// <summary>One world tick: every open star burns by the tick's years at its frame's rate, and what changed is said.</summary>
        public void Tick(WorldState w, long tick, double years)
        {
            if (years <= 0) return;
            // the catalogue: every known star whose death the world's time has passed, said once, whether anyone is looking or not
            foreach (var k in _known.Values)
            {
                if (k.Said || k.DiesAt > w.Years || _open.ContainsKey(k.Frame)) continue;                // (an open star says its own, as it burns)
                k.Said = true;
                w.Events.Emit(tick, "star.died", WorldValue.OfId(k.Frame), WorldValue.Of(k.How), WorldValue.Of(k.Remnant));
                if (k.How.StartsWith("supernova", StringComparison.Ordinal)) w.Events.Emit(tick, "supernova", WorldValue.OfId(k.Frame), WorldValue.Of(k.BirthMass));
            }
            foreach (var kv in _open)
            {
                var f = w.Get(kv.Key); double rate = f != null ? f.Rate / 4294967296.0 : 1;
                var s = kv.Value; var was = s.Phase; bool wasDead = s.Dead;
                s.Advance(years * rate);
                if (s.Phase == was) continue;
                w.Events.Emit(tick, "star.phase", WorldValue.OfId(kv.Key), WorldValue.Of(s.Phase.ToString()));
                if (s.Dead && !wasDead)
                {
                    string how = s.Phase == StarPhase.WhiteDwarf ? "white dwarf" : s.Phase == StarPhase.NeutronStar ? "supernova, neutron star" : "supernova, black hole";
                    w.Events.Emit(tick, "star.died", WorldValue.OfId(kv.Key), WorldValue.Of(how), WorldValue.Of(s.Mass));
                    Known kn; if (_known.TryGetValue(kv.Key, out kn)) kn.Said = true;
                    // its worlds hear it: a supernova scours them, a dying giant's swelling and wind strip the near ones (the game's life
                    // pays its deaths as natural ones, through IWorldLife, when it hears this)
                    if (s.ExplodedAtEnd) w.Events.Emit(tick, "supernova", WorldValue.OfId(kv.Key), WorldValue.Of(s.BirthMass));
                }
            }
        }

        // ── saved with the world (STRS): the open stars as they burn ──
        public Chunk Save()
        {
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms);
            o.Write(_open.Count); foreach (var kv in _open) { o.Write(kv.Key); o.Write(_birth[kv.Key]); kv.Value.Write(o); }
            o.Write(_known.Count); foreach (var k in _known.Values) { o.Write(k.Frame); o.Write(k.DiesAt); o.Write(k.How ?? ""); o.Write(k.Remnant); o.Write(k.BirthMass); o.Write(k.Said); }   // (version 2: the catalogue)
            o.Flush(); return new Chunk { Name = "STRS", Version = 2, Data = ms.ToArray() };
        }
        public void Load(Chunk c)
        {
            if (c.Name != "STRS" || c.Version > 2) throw new System.IO.InvalidDataException("not a stars chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data)); _open.Clear(); _birth.Clear();
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) { ulong id = r.ReadUInt64(); _birth[id] = r.ReadDouble(); _open[id] = StarBurn.Read(r); }
            _known.Clear();
            if (c.Version >= 2) { int m = r.ReadInt32(); for (int i = 0; i < m; i++) { var k = new Known { Frame = r.ReadUInt64(), DiesAt = r.ReadDouble(), How = r.ReadString(), Remnant = r.ReadDouble(), BirthMass = r.ReadDouble(), Said = r.ReadBoolean() }; if (k.How.Length == 0) k.How = null; _known[k.Frame] = k; } }
        }
    }
}
