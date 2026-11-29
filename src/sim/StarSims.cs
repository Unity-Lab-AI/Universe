// Universe · simulation · the stars burning on the world's tick (S5): each open system's star a StarBurn under its System frame,
// burnt each tick by the tick's years at its frame's own rate (its proper time), and saying as world events what happens to it
// (star.phase, star.died, supernova), so the game's souls and milestones hear them. A star not open is a lawful stand-in: the same
// model, burnt from its birth age to the world's time when it is opened, so a star is the same whenever and wherever it is looked at.
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class StarSims : ITickSim
    {
        private readonly SortedDictionary<ulong, StarBurn> _open = new SortedDictionary<ulong, StarBurn>();   // by frame id: the same order everywhere
        private readonly Dictionary<ulong, double> _birth = new Dictionary<ulong, double>();                   // each open star's age when the world began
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
            o.Flush(); return new Chunk { Name = "STRS", Version = 1, Data = ms.ToArray() };
        }
        public void Load(Chunk c)
        {
            if (c.Name != "STRS" || c.Version > 1) throw new System.IO.InvalidDataException("not a stars chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data)); _open.Clear(); _birth.Clear();
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) { ulong id = r.ReadUInt64(); _birth[id] = r.ReadDouble(); _open[id] = StarBurn.Read(r); }
        }
    }
}
