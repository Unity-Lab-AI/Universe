// Universe · core · the engine's own commands (the game's docs/COMMANDS-AND-EVENTS.md): what the world itself does when a law
// or the time control changes, the same for every view and every player. Registered once on each new world (Engine.Register);
// the game registers its own kinds beside these. Each one changes only the world's state, then says so as an event, which the
// views hear (to mark when it happened on screen, to tick the menu).
namespace Universe.Core
{
    internal static class Engine
    {
        /// <summary>Registers the engine's command kinds on a new world: law.set (law, value) and time.rate (step).</summary>
        public static void Register(WorldState w)
        {
            // law.set: content/physics.unt's @law switches; for now gravity. Off: from this tick every body goes straight on;
            // back on: they fall back under their pulls. The years it went and came back are kept in the laws, for everything after.
            w.Commands.Register("law.set", (c, events) =>
            {
                if (c.Args[0].S != "gravity") return "no such law: " + c.Args[0].S;
                bool on = c.Args[1].L != 0; if (on == w.Laws.Gravity) return null;
                w.Laws.Gravity = on;
                if (!on) { w.Laws.GravityOffYear = w.Years; w.Laws.GravityOnYear = double.NaN; } else w.Laws.GravityOnYear = w.Years;
                events.Emit(c.Tick, "law.changed", WorldValue.Of("gravity"), WorldValue.Of(on ? 1L : 0L));
                return null;
            }, WorldValue.Kinds.Text, WorldValue.Kinds.Long);
            // time.rate: the time control's step (0 paused), one of the world's TimeSpeeds
            w.Commands.Register("time.rate", (c, events) =>
            {
                int step = (int)c.Args[0].L;
                if (step < 0 || step >= w.TimeSpeeds.Length) return "no such time step: " + step;
                if (step == w.Laws.TimeStep) return null;
                w.Laws.TimeStep = step;
                events.Emit(c.Tick, "time.changed", WorldValue.Of((long)step));
                return null;
            }, WorldValue.Kinds.Long);
            // power.cast: a god's power on the world (the game has already checked and charged it: src/game in the game). Its physical side is
            // the engine's, by the world's laws (heat, cold, water, wind, quakes, impacts, an element added; the game's powers content says);
            // for now it is only said to have happened, and each effect comes with the simulation it acts through. The game never applies one.
            w.Commands.Register("power.cast", (c, events) =>
            {
                events.Emit(c.Tick, "power.applied", WorldValue.Of(c.Args[0].S ?? ""), WorldValue.OfId(c.Args[1].Id), c.Args[2], c.Args[3], c.Args[4], c.Args[5], c.Args[6]);   // (the power, the frame, the spot x y z, its area and strength: what the cast said)
                return null;
            }, WorldValue.Kinds.Text, WorldValue.Kinds.Id, WorldValue.Kinds.Double, WorldValue.Kinds.Double, WorldValue.Kinds.Double, WorldValue.Kinds.Long, WorldValue.Kinds.Long);
            // element.lay: the element brush, one named element laid in the ground round a spot (the frame, the spot x y z, its area and
            // strength 1 to 10, the element's symbol, as 'Fe' or 'U'). Said as element.laid; the view puts it in the world's regions
            // (src/sim/PlanetWeather.cs Lay), where it stays, a lab-made one decaying by its half-life
            w.Commands.Register("element.lay", (c, events) =>
            {
                events.Emit(c.Tick, "element.laid", WorldValue.OfId(c.Args[0].Id), c.Args[1], c.Args[2], c.Args[3], c.Args[4], c.Args[5], WorldValue.Of(c.Args[6].S ?? ""));
                return null;
            }, WorldValue.Kinds.Id, WorldValue.Kinds.Double, WorldValue.Kinds.Double, WorldValue.Kinds.Double, WorldValue.Kinds.Long, WorldValue.Kinds.Long, WorldValue.Kinds.Text);
            // field.mine: a deposit worked (the frame, the spot x y z, its area 1 to 10, the share of what is there taken, 0 to 1). Said as
            // field.mined; the view takes it from the world's regions (src/sim/PlanetWeather.cs Mine), and a region worked out has no field
            // left (content/resource-fields.unt field-deplete: civilizations that strip them must move on)
            // dyson.build: a Dyson build round a system's star raised by its builders (the system's frame, how complete 0 to 1, who built it).
            // Said as dyson.changed; the view keeps it with the systems (src/sim/SystemSims.cs Dyson), and says dyson.built when it closes
            w.Commands.Register("dyson.build", (c, events) =>
            {
                events.Emit(c.Tick, "dyson.changed", WorldValue.OfId(c.Args[0].Id), WorldValue.Of(System.Math.Max(0, System.Math.Min(1, c.Args[1].D))), WorldValue.Of(c.Args[2].S ?? ""));
                return null;
            }, WorldValue.Kinds.Id, WorldValue.Kinds.Double, WorldValue.Kinds.Text);
            w.Commands.Register("field.mine", (c, events) =>
            {
                events.Emit(c.Tick, "field.mined", WorldValue.OfId(c.Args[0].Id), c.Args[1], c.Args[2], c.Args[3], c.Args[4], c.Args[5]);
                return null;
            }, WorldValue.Kinds.Id, WorldValue.Kinds.Double, WorldValue.Kinds.Double, WorldValue.Kinds.Double, WorldValue.Kinds.Long, WorldValue.Kinds.Double);
        }
    }
}
