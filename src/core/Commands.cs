// Universe · core · commands: everything that changes the world comes in as one (docs/COMMANDS-AND-EVENTS.md in DNA-AND, the
// contract between the engine and the game). A command names the world tick it applies at, who sent it and their own running
// number, its kind and its arguments, all plain typed values, so it is written to a replay or sent to another player exactly.
// Commands apply only at tick boundaries, in (tick, player, seq) order; one that cannot apply does nothing and is refused out loud
// (the command.refused event), so every machine agrees. The world is its seed and this ordered list. Shared by both programs.
using System;
using System.Collections.Generic;
using System.IO;

namespace Universe.Core
{
    /// <summary>A command's or an event's argument: a whole number, a real number (kept bit for bit), text, or an id.</summary>
    internal struct WorldValue
    {
        public enum Kinds : byte { Long = 1, Double = 2, Text = 3, Id = 4 }
        public Kinds Kind; public long L; public double D; public string S; public ulong Id;
        public static WorldValue Of(long v) { return new WorldValue { Kind = Kinds.Long, L = v }; }
        public static WorldValue Of(double v) { return new WorldValue { Kind = Kinds.Double, D = v }; }
        public static WorldValue Of(string v) { return new WorldValue { Kind = Kinds.Text, S = v ?? "" }; }
        public static WorldValue OfId(ulong v) { return new WorldValue { Kind = Kinds.Id, Id = v }; }
        public void Write(BinaryWriter o)
        {
            o.Write((byte)Kind);
            switch (Kind) { case Kinds.Long: o.Write(L); break; case Kinds.Double: o.Write(BitConverter.DoubleToInt64Bits(D)); break; case Kinds.Text: o.Write(S ?? ""); break; default: o.Write(Id); break; }
        }
        public static WorldValue Read(BinaryReader r)
        {
            var k = (Kinds)r.ReadByte();
            switch (k)
            {
                case Kinds.Long: return Of(r.ReadInt64());
                case Kinds.Double: return Of(BitConverter.Int64BitsToDouble(r.ReadInt64()));
                case Kinds.Text: return Of(r.ReadString());
                case Kinds.Id: return OfId(r.ReadUInt64());
                default: throw new InvalidDataException("a world value of unknown kind " + (int)k);
            }
        }
        public override string ToString() { switch (Kind) { case Kinds.Long: return L.ToString(System.Globalization.CultureInfo.InvariantCulture); case Kinds.Double: return D.ToString("R", System.Globalization.CultureInfo.InvariantCulture); case Kinds.Text: return "\"" + S + "\""; default: return "#" + Id.ToString("X"); } }
    }

    /// <summary>One command: (tick, player, seq) orders it; kind names what it does; args are its typed values.</summary>
    internal sealed class Command
    {
        public long Tick; public int Player; public long Seq; public string Kind; public WorldValue[] Args = new WorldValue[0];
        internal long Arrived;   // (the order it was handed in: breaks a tie of two with the same tick, player and seq, the same on a replay)
        /// <summary>The tick the world dealt with it (applied or refused); long.MinValue until then. Kept in the history and the replay, so
        /// a command that came late (after its tick, as a far player's may) is dealt with at the same tick, and refused the same way, on a replay.</summary>
        public long AppliedAt = long.MinValue;
        internal long Due { get { return AppliedAt != long.MinValue ? AppliedAt : Tick; } }
        public void Write(BinaryWriter o) { o.Write(Tick); o.Write((byte)Player); o.Write(Seq); o.Write(AppliedAt); o.Write(Kind ?? ""); o.Write((ushort)Args.Length); foreach (var a in Args) a.Write(o); }
        public static Command Read(BinaryReader r)
        {
            var c = new Command { Tick = r.ReadInt64(), Player = r.ReadByte(), Seq = r.ReadInt64(), AppliedAt = r.ReadInt64(), Kind = r.ReadString() };
            int n = r.ReadUInt16(); c.Args = new WorldValue[n]; for (int i = 0; i < n; i++) c.Args[i] = WorldValue.Read(r);
            return c;
        }
        public override string ToString() { return "tick " + Tick + " player " + Player + " #" + Seq + " " + Kind + "(" + string.Join(", ", Array.ConvertAll(Args, a => a.ToString())) + ")"; }
        internal static int Order(Command a, Command b) { int c = a.Tick.CompareTo(b.Tick); if (c != 0) return c; c = a.Player.CompareTo(b.Player); if (c != 0) return c; c = a.Seq.CompareTo(b.Seq); return c != 0 ? c : a.Arrived.CompareTo(b.Arrived); }
    }

    /// <summary>What a command's handler says: null, it applied; otherwise why it could not (sent out as command.refused).</summary>
    internal delegate string CommandHandler(Command c, WorldEvents events);

    /// <summary>The commands waiting for their ticks, the kinds there are, and the list of every command applied (the world's history).</summary>
    internal sealed class Commands
    {
        private sealed class Kind { public WorldValue.Kinds[] Schema; public CommandHandler Handle; }
        private readonly Dictionary<string, Kind> _kinds = new Dictionary<string, Kind>(StringComparer.Ordinal);
        private readonly List<Command> _waiting = new List<Command>();
        private readonly List<Command> _history = new List<Command>();
        private readonly Dictionary<int, long> _lastSeq = new Dictionary<int, long>();
        private long _arrivals;
        /// <summary>The tick the world is at: commands for an earlier one are refused (they came too late).</summary>
        public long Now { get; private set; }

        /// <summary>Makes a kind of command known: its arguments' kinds, in order, and what applies it. The engine registers its own
        /// (time, laws, the physical side of powers); the game registers its kinds from outside.</summary>
        public void Register(string kind, CommandHandler handle, params WorldValue.Kinds[] schema)
        {
            if (string.IsNullOrEmpty(kind)) throw new ArgumentException("a command kind needs a name");
            if (_kinds.ContainsKey(kind)) throw new InvalidOperationException("the command kind " + kind + " is registered twice");
            _kinds[kind] = new Kind { Schema = schema ?? new WorldValue.Kinds[0], Handle = handle };
        }
        public bool Knows(string kind) { return _kinds.ContainsKey(kind); }

        /// <summary>Hands in a command for its tick (from the input, the UI, a power, another player, or a replay). False: refused at once
        /// (too late, or out of its player's order); the refusal is also sent out when the tick is applied.</summary>
        public bool Add(Command c)
        {
            if (c == null) return false;
            lock (_waiting) { c.Arrived = _arrivals++; _waiting.Add(c); return c.Tick >= Now; }
        }

        /// <summary>Applies every command for this tick, in (tick, player, seq) order, and moves the world on to the next tick. Each one
        /// either applies or is refused out loud: a kind no one knows, arguments of the wrong kinds, a seq not after its player's last,
        /// a tick already gone, or its handler's own reason.</summary>
        public void Apply(long tick, WorldEvents events)
        {
            List<Command> now = new List<Command>();
            lock (_waiting)
            {
                for (int i = _waiting.Count - 1; i >= 0; i--) if (_waiting[i].Due <= tick) { now.Add(_waiting[i]); _waiting.RemoveAt(i); }
            }
            now.Sort(Command.Order);
            foreach (var c in now)
            {
                string why = Check(c, tick);
                if (why == null)
                {
                    _lastSeq[c.Player] = c.Seq;
                    try { why = _kinds[c.Kind].Handle(c, events); }
                    catch (Exception e) { why = "its handler failed: " + e.GetType().Name; }   // (a tick never half-applied: the command is refused and the tick goes on)
                }
                c.AppliedAt = tick; _history.Add(c);
                if (why != null) events.Emit(tick, "command.refused", WorldValue.Of(c.Tick), WorldValue.Of((long)c.Player), WorldValue.Of(c.Seq), WorldValue.Of(c.Kind ?? ""), WorldValue.Of(why));   // (typed: the UI finds the button that sent it by player and seq)
            }
            Now = tick + 1;
        }
        private string Check(Command c, long tick)
        {
            if (c.Player < 0 || c.Player > 7) return "no such player (" + c.Player + "): players are 0 to 7";
            if (c.Tick < tick) return "it came after its tick (" + c.Tick + ") had passed";
            Kind k; if (c.Kind == null || !_kinds.TryGetValue(c.Kind, out k)) return "no such command";
            if (c.Args.Length != k.Schema.Length) return "it takes " + k.Schema.Length + " arguments, not " + c.Args.Length;
            for (int i = 0; i < k.Schema.Length; i++) if (c.Args[i].Kind != k.Schema[i]) return "argument " + (i + 1) + " should be " + k.Schema[i] + ", not " + c.Args[i].Kind;
            long last; if (_lastSeq.TryGetValue(c.Player, out last) && c.Seq <= last) return "its number (" + c.Seq + ") is not after its player's last (" + last + ")";
            return null;
        }

        /// <summary>The commands handed in for ticks still to come, in their order (a save keeps them, so a scheduled one still happens).</summary>
        public List<Command> Waiting() { List<Command> l; lock (_waiting) l = new List<Command>(_waiting); l.Sort(Command.Order); return l; }
        /// <summary>Puts the world's command history and its waiting commands back as a save had them (only when opening a save).</summary>
        public void Restore(long now, IList<Command> history, IList<Command> waiting, IDictionary<int, long> lastSeq)
        {
            _history.Clear(); _lastSeq.Clear(); lock (_waiting) _waiting.Clear(); Now = now;
            _history.AddRange(history); foreach (var kv in lastSeq) _lastSeq[kv.Key] = kv.Value;
            foreach (var c in waiting) Add(c);
        }
        /// <summary>Each player's last applied command number, for a save (a refused one never moves it, so it is kept, not worked out).</summary>
        public Dictionary<int, long> LastSeqs() { return new Dictionary<int, long>(_lastSeq); }

        /// <summary>Every command handed to the world so far, applied or refused, in the order they were taken: with the seed, the
        /// whole world. A replay hands these in again and gets the same world.</summary>
        public IList<Command> History { get { return _history.AsReadOnly(); } }
        public void WriteHistory(BinaryWriter o) { o.Write(_history.Count); foreach (var c in _history) c.Write(o); }
        public static List<Command> ReadHistory(BinaryReader r) { int n = r.ReadInt32(); var l = new List<Command>(n); for (int i = 0; i < n; i++) l.Add(Command.Read(r)); return l; }
    }
}
