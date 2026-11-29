// Universe · core · events: everything the game learns from the world goes out as one (the game's docs/COMMANDS-AND-EVENTS.md).
// The simulation emits them in tick order after the tick's commands; at the tick's end they are handed to every subscriber (the
// game, the UI, milestones), in the order they were emitted. The game never reads the simulation's insides. Events are worked out
// from the world, never put into it: a replay makes them again, so they are never saved and never sent between players. Things
// that happen in great numbers (deaths) are counted through the tick and go out as one event per (body, species, cause) with the
// count. Shared by both programs.
using System;
using System.Collections.Generic;

namespace Universe.Core
{
    /// <summary>One event: the tick it happened in, its kind, its typed values.</summary>
    internal sealed class WorldEvent
    {
        public long Tick; public string Kind; public WorldValue[] Args;
        public override string ToString() { return "tick " + Tick + " " + Kind + "(" + string.Join(", ", Array.ConvertAll(Args, a => a.ToString())) + ")"; }
    }

    /// <summary>The tick's events, and who hears them.</summary>
    internal sealed class WorldEvents
    {
        private readonly List<WorldEvent> _tick = new List<WorldEvent>();
        private readonly Dictionary<string, List<Action<WorldEvent>>> _hear = new Dictionary<string, List<Action<WorldEvent>>>(StringComparer.Ordinal);
        private readonly List<Action<WorldEvent>> _hearAll = new List<Action<WorldEvent>>();
        // counted events: kind, then the key's values joined, kept in the order first counted (so they go out in the same order everywhere)
        private sealed class Tally { public string Kind; public WorldValue[] Key; public long Count; }
        private readonly Dictionary<string, Tally> _tallies = new Dictionary<string, Tally>(StringComparer.Ordinal);
        private readonly List<Tally> _tallyOrder = new List<Tally>();
        private long _at = long.MinValue;

        /// <summary>Sends out an event for this tick.</summary>
        public void Emit(long tick, string kind, params WorldValue[] args)
        {
            Mark(tick);
            _tick.Add(new WorldEvent { Tick = tick, Kind = kind, Args = args ?? new WorldValue[0] });
        }
        /// <summary>Counts one more of a thing that happens in great numbers (key: e.g. body, species, cause); at the tick's end it goes out
        /// once, as kind(key..., count).</summary>
        public void Count(long tick, string kind, long n, params WorldValue[] key)
        {
            Mark(tick); if (n == 0) return;
            string k = TallyKey(kind, key ?? new WorldValue[0]);
            Tally t; if (!_tallies.TryGetValue(k, out t)) { t = new Tally { Kind = kind, Key = key ?? new WorldValue[0] }; _tallies[k] = t; _tallyOrder.Add(t); }
            t.Count += n;
        }
        // a key no two different tallies can share: each value its kind and its exact bits, text with its length before it
        private static string TallyKey(string kind, WorldValue[] key)
        {
            var b = new System.Text.StringBuilder(); b.Append(kind.Length).Append(':').Append(kind);
            foreach (var v in key)
            {
                b.Append((char)('0' + (int)v.Kind));
                switch (v.Kind) { case WorldValue.Kinds.Long: b.Append(v.L.ToString("X16")); break; case WorldValue.Kinds.Double: b.Append(BitConverter.DoubleToInt64Bits(v.D).ToString("X16")); break; case WorldValue.Kinds.Id: b.Append(v.Id.ToString("X16")); break; default: string s = v.S ?? ""; b.Append(s.Length).Append(':').Append(s); break; }
            }
            return b.ToString();
        }
        private void Mark(long tick)
        {
            if (_at != long.MinValue && tick != _at) throw new InvalidOperationException("an event for tick " + tick + " while tick " + _at + " is still open: end the tick first");
            _at = tick;
        }

        /// <summary>Hears every event of one kind ("*": every kind), at each tick's end, in the order they happened.</summary>
        public void Hear(string kind, Action<WorldEvent> to)
        {
            if (kind == "*") { _hearAll.Add(to); return; }
            List<Action<WorldEvent>> l; if (!_hear.TryGetValue(kind, out l)) _hear[kind] = l = new List<Action<WorldEvent>>(); l.Add(to);
        }

        // one listener failing never stops the others, nor the world (which has already moved on): it is written to the log
        private static void Tell(Action<WorldEvent> h, WorldEvent e)
        {
            try { h(e); }
            catch (Exception x) { try { Universe.Program.WriteLog("an event listener failed on " + e.Kind + " · " + x.GetType().Name + ": " + x.Message); } catch { } }
        }

        /// <summary>Ends the tick: the counted ones join the rest, and all of them go to whoever hears them. What a listener does with
        /// them (the game's souls, the UI) is its own; a listener never changes the world from here (it sends a command instead).</summary>
        public List<WorldEvent> EndTick()
        {
            foreach (var t in _tallyOrder)
            {
                var a = new WorldValue[t.Key.Length + 1]; Array.Copy(t.Key, a, t.Key.Length); a[t.Key.Length] = WorldValue.Of(t.Count);
                _tick.Add(new WorldEvent { Tick = _at, Kind = t.Kind, Args = a });
            }
            _tallies.Clear(); _tallyOrder.Clear();
            var done = new List<WorldEvent>(_tick); _tick.Clear(); _at = long.MinValue;
            foreach (var e in done)
            {
                List<Action<WorldEvent>> l;
                if (_hear.TryGetValue(e.Kind, out l)) foreach (var h in l) Tell(h, e);
                foreach (var h in _hearAll) Tell(h, e);
            }
            return done;
        }
    }
}
