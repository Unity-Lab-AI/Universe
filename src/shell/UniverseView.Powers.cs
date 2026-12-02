// Universe · shell · the universe view, its part: powers you can see (one class in several files: src/shell/UniverseView.cs is its
// start). When a power is applied to the world you are at (power.applied: the power, the world's frame, the spot as a direction from
// its centre, its area and strength, each 1 to 10), its physical side is drawn there for a few seconds, as glowing points in the planet's
// own space after its ground: lightning bolts from the cloud base to the ground with a flash; a storm's many; fire a flickering front
// of flame and rising sparks; cold a white spreading frost; water rain falling; a quake or volcano a shockwave with glowing ash; the
// life nudges a soft coloured wave across the ground (bloom green, blight grey, plague sickly yellow, cure gold, fertility pink,
// barren brown); reap a violet sweep with souls of light rising into the sky; a spark of life a burst of gold. The area sets its reach
// (half a kilometre at 1, doubling each step, 256 km at 10), the strength its brightness and how many. Each lasts long enough, and
// no point of it is smaller than about a 250th of your height over the ground, so a cast reads from the height a god plays at. Only
// drawn, never simulated.
using System;
using System.Collections.Generic;
using Universe.Core;
using Universe.Render;

namespace Universe.Shell
{
    internal sealed partial class UniverseView
    {
        private sealed class PowerFx { public string Kind; public ulong Frame; public double X, Y, Z, Rkm, Str, T0, Life; public int Seed; }
        private readonly List<PowerFx> _powFx = new List<PowerFx>(); private bool _fxHeard; private int _fxSeed;
        private readonly List<StarVertex> _fxV = new List<StarVertex>(); private UploadBuffer _fxBuf; private int _fxCap;

        /// <summary>What a power looks like, from its name: lightning, storm, fire, cold, water, quake, reap, spark, or a life wave's colour.</summary>
        private static string FxKind(string p)
        {
            p = (p ?? "").ToLowerInvariant();
            if (p.Contains("reap") || p.Contains("harvest")) return "reap";
            if (p.Contains("spark")) return "spark";
            if (p.Contains("lightning") || p.Contains("bolt")) return "lightning";
            if (p.Contains("storm") || p.Contains("hurricane") || p.Contains("thunder")) return "storm";
            if (p.Contains("fire") || p.Contains("heat") || p.Contains("burn") || p.Contains("flame")) return "fire";
            if (p.Contains("cold") || p.Contains("snow") || p.Contains("frost") || p.Contains("ice") || p.Contains("freeze")) return "cold";
            if (p.Contains("rain") || p.Contains("water") || p.Contains("flood") || p.Contains("sea")) return "water";
            if (p.Contains("quake") || p.Contains("volcan") || p.Contains("meteor") || p.Contains("impact") || p.Contains("land")) return "quake";
            if (p.Contains("bloom") || p.Contains("grow") || p.Contains("life")) return "wave:0.35,1,0.45";
            if (p.Contains("blight") || p.Contains("wither")) return "wave:0.55,0.55,0.5";
            if (p.Contains("plague") || p.Contains("disease") || p.Contains("sick")) return "wave:0.85,0.9,0.25";
            if (p.Contains("cure") || p.Contains("heal")) return "wave:1,0.82,0.35";
            if (p.Contains("fertil")) return "wave:1,0.5,0.75";
            if (p.Contains("barren") || p.Contains("sterile")) return "wave:0.6,0.42,0.25";
            return "wave:0.4,0.85,1";
        }

        // heard once the world is up: every power applied, and the game's spark of life and reaping
        private void HearPowers()
        {
            if (_fxHeard) return; _fxHeard = true;
            lock (Universe.Sim.PlanetWeather.Reactions)
                if (Universe.Sim.PlanetWeather.Reactions.Count == 0)
                    foreach (var e in _content.OfKind("chemistry.unt", "reaction"))
                    {
                        double o2 = 0, co2 = 0, yr = 1, lo, hi;
                        if (e.TryRange("o2", out lo, out hi)) o2 = lo; if (e.TryRange("co2", out lo, out hi)) co2 = lo; if (e.TryRange("years", out lo, out hi)) yr = lo;
                        Universe.Sim.PlanetWeather.Reactions.Add(new Universe.Sim.PlanetWeather.Reaction { Id = e.Id, Forms = e.Get("forms", e.Id), Needs = e.Get("needs", "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), O2 = o2, Co2 = co2, Years = yr, Water = e.Get("water", "no") == "yes", Nutrient = e.Get("nutrient", "no") == "yes" });
                    }
            World.Events.Hear("power.applied", e => { _lastPower = (e.Args[0].S ?? "").ToLowerInvariant(); }); World.Events.Hear("power.applied", e => AddFx(FxKind(e.Args[0].S), e.Args[1].Id, e.Args[2].D, e.Args[3].D, e.Args[4].D, e.Args[5].L, e.Args[6].L));
            World.Events.Hear("element.laid", e => { if (e.Args.Length >= 7) LayElement(e.Args[0].Id, e.Args[1].D, e.Args[2].D, e.Args[3].D, e.Args[4].L, e.Args[5].L, e.Args[6].S); });
            World.Events.Hear("dyson.changed", e =>
            {
                if (e.Args.Length < 3) return; ulong f = e.Args[0].Id; double was = Systems.DysonOf(f), now = Math.Max(was, Math.Max(0, Math.Min(1, e.Args[1].D)));   // (absolute, and never less than it was: a resend after a load keeps the larger)
                Systems.Dyson[f] = new KeyValuePair<double, string>(now, e.Args[2].S ?? "");
                if (was < 1 && now >= 1) World.Events.Emit(World.Tick, "dyson.built", WorldValue.OfId(f), WorldValue.Of(e.Args[2].S ?? ""));   // (closed: a full sphere)
            });
            World.Events.Hear("field.mined", e =>
            {
                if (e.Args.Length < 6 || _wWorld == null || _wBody == null || e.Args[0].Id != _wBody.Id || _ground == null || _wWorld.Weather == null || _wWorld.Regions == null) return;
                double mx = e.Args[1].D, my = e.Args[2].D, mz = e.Args[3].D, ml = Math.Sqrt(mx * mx + my * my + mz * mz); if (ml <= 0 || double.IsNaN(ml)) return;
                double rkm = 0.5 * Math.Pow(2, Math.Max(1, Math.Min(10, e.Args[4].L)) - 1);
                if (_wWorld.Weather.Mine(_wWorld.Regions, mx / ml, my / ml, mz / ml, Math.Max(0.01, rkm / Math.Max(1, _ground.Radius)), Math.Max(0, Math.Min(1, e.Args[5].D))) > 0) { HookLaid(); System.Threading.Interlocked.Increment(ref _ground.Generation); }   // (a region worked out: the ground made again without its field)
            });
            World.Events.Hear("harvest.reaped", e => { if (e.Args.Length >= 6) AddFx("reap", e.Args[0].Id, e.Args[1].D, e.Args[2].D, e.Args[3].D, e.Args[4].L, e.Args[5].L); });
            World.Events.Hear("life.sparked.at", e => { if (e.Args.Length >= 4) AddFx("spark", e.Args[0].Id, e.Args[1].D, e.Args[2].D, e.Args[3].D, 2, 8); });
        }
        // the element brush's physical side: the element itself laid in the ground of the world at the spot (its reach as for minerals,
        // three times the drawn reach; a fifth of the ground's makeup at the middle at full strength), and its half-life from content
        private void LayElement(ulong frame, double x, double y, double z, long area, long strength, string symbol)
        {
            if (_wWorld == null || _wBody == null || frame != _wBody.Id || _ground == null || _wWorld.Weather == null || _wWorld.Regions == null || string.IsNullOrEmpty(symbol)) return;
            double l = Math.Sqrt(x * x + y * y + z * z); if (l <= 0 || double.IsNaN(l)) return;
            double a = Math.Max(1, Math.Min(10, area)), s = Math.Max(1, Math.Min(10, strength)) / 10, rkm = 0.5 * Math.Pow(2, a - 1);
            var wx = _wWorld.Weather;
            if (!wx.HalfLifeYears.ContainsKey(symbol)) wx.HalfLifeYears[symbol] = HalfLifeYearsOf(symbol);
            wx.Lay(_wWorld.Regions, symbol, x / l, y / l, z / l, Math.Max(0.05, rkm / Math.Max(1, _ground.Radius) * 3), 0.2 * s);
        }
        /// <summary>An element's half-life in years from content/elements.unt (its symbol), 0 if it has a stable form.</summary>
        private double HalfLifeYearsOf(string symbol)
        {
            foreach (var e in _content.OfKind("elements.unt", "element"))
            {
                if (!string.Equals(e.Get("symbol", e.Id), symbol, StringComparison.OrdinalIgnoreCase)) continue;
                var t = e.Get("half-life", "").Trim().Split(' '); double v;
                if (t.Length < 2 || !double.TryParse(t[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return 0;
                string u = string.Join(" ", t, 1, t.Length - 1).ToLowerInvariant(); double m = 1;
                if (u.StartsWith("million")) m = 1e6; else if (u.StartsWith("billion")) m = 1e9; else if (u.StartsWith("thousand")) m = 1e3;
                else if (u.StartsWith("day")) m = 1 / 365.25; else if (u.StartsWith("hour")) m = 1 / 8766.0; else if (u.StartsWith("minute")) m = 1 / 525960.0;
                else if (u.StartsWith("second")) m = 1 / 31557600.0; else if (u.StartsWith("millisecond")) m = 1 / 31557600000.0; else if (u.StartsWith("microsecond")) m = 1 / 31557600000000.0;
                return v * m;
            }
            return 0;
        }
        private void AddFx(string kind, ulong frame, double x, double y, double z, long area, long strength)
        {
            double l = Math.Sqrt(x * x + y * y + z * z); if (l <= 0 || double.IsNaN(l)) return;
            double a = Math.Max(1, Math.Min(10, area)), s = Math.Max(1, Math.Min(10, strength));
            var f = new PowerFx { Kind = kind, Frame = frame, X = x / l, Y = y / l, Z = z / l, Rkm = 0.5 * Math.Pow(2, a - 1), Str = s / 10, T0 = _lastDrawTime, Seed = ++_fxSeed };
            f.Life = kind == "lightning" ? 5 : kind == "storm" ? 12 : kind == "reap" ? 8 : kind == "spark" ? 4 : kind == "fire" ? 10 : 8;   // (long enough to be seen from the height a god plays at)
            _powFx.Add(f); if (_powFx.Count > 40) _powFx.RemoveAt(0);
            ShapeGround(frame, f.X, f.Y, f.Z, f.Rkm, f.Str);
        }
        // the land powers' lasting mark on the world itself (the engine's side of the powers): raised land a dome, lowered land a basin,
        // a volcano its cone and crater, an island land raised out of its sea, a sinkhole a steep pit, a quake a low scarp; by the power's
        // reach and strength, kept with the world's craters (src/sim/PlanetImpacts.cs Shape) so it saves, the ground made again at once
        private string _lastPower = "";
        private void ShapeGround(ulong frame, double x, double y, double z, double rkm, double str)
        {
            if (_wWorld == null || _wBody == null || frame != _wBody.Id || _ground == null || !_ground.Solid) return;
            string p = _lastPower; int k = 0; double hk = Math.Min(8, rkm * 0.12 * (0.3 + str));   // (about a tenth of its reach high at full strength, 8 km at most)
            if (p.Contains("raise-land") || p.Contains("continental")) k = 1;
            else if (p.Contains("lower-land")) k = 2;
            else if (p.Contains("volcano")) k = 3;
            else if (p.Contains("island")) { k = 1; hk = Math.Max(hk, Math.Max(0, -_ground.GroundAt(x, y, z)) + 0.3 + 0.5 * str); }   // (out of the sea: its top above the water)
            else if (p.Contains("sinkhole")) { k = 4; rkm = Math.Max(0.05, rkm * 0.2); hk = Math.Min(2, rkm * 0.8); }
            else if (p.Contains("earthquake")) { k = 2; hk = Math.Min(0.3, 0.02 + 0.03 * str); }   // (a quake: a low scarp where the ground dropped)
            if (p.Contains("earthquake") || p.Contains("volcano"))
            {
                // landslides: the shaking brings down the steep slopes round it: where the ground falls more than a fifth of the way across a
                // spot's own width, a slump there (its ground lowered at the top of the slope), up to a dozen within the quake's reach
                double ex = -z, ez = x, el = Math.Sqrt(ex * ex + ez * ez); if (el < 1e-9) { ex = 1; ez = 0; el = 1; } ex /= el; ez /= el;
                double nx = y * ez, ny = z * ex - x * ez, nz = -y * ex, reachRad = rkm / Math.Max(1, _ground.Radius), cell = Math.Max(0.05, rkm * 0.08);
                int slid = 0;
                for (int q = 0; q < 48 && slid < 12; q++)
                {
                    double a2 = q * 2.399963, r2 = reachRad * Math.Sqrt((q + 0.5) / 48), px = x + (ex * Math.Cos(a2) + nx * Math.Sin(a2)) * r2, py = y + ny * Math.Sin(a2) * r2, pz = z + (ez * Math.Cos(a2) + nz * Math.Sin(a2)) * r2;
                    double pl = Math.Sqrt(px * px + py * py + pz * pz); px /= pl; py /= pl; pz /= pl;
                    double step = cell / _ground.Radius, h0 = _ground.GroundAt(px, py, pz), h1 = _ground.GroundAt(px + ex * step, py, pz + ez * step), h2 = _ground.GroundAt(px + nx * step, py + ny * step, pz + nz * step);
                    if (h0 <= 0) continue;
                    double slope = Math.Max(Math.Abs(h1 - h0), Math.Abs(h2 - h0)) / cell;
                    if (slope > 0.2) { _wWorld.Impacts.Shape(px, py, pz, cell, 2, Math.Min(0.2, slope * cell * 0.3)); slid++; }
                }
            }
            if (k == 0) { WeatherPowers(p, x, y, z, rkm, str); return; }
            _wWorld.Impacts.Shape(x, y, z, rkm, k, hk);
        }
        // the weather and sea powers' touch on the world itself, region by region, fading over its own years: fire, heat and starshine
        // warm it, cold and snow chill it (snow and a glacier lay ice), rain and water wet it, drought dries it, the sea raised or lowered
        private void WeatherPowers(string p, double x, double y, double z, double rkm, double str)
        {
            var wx = _wWorld.Weather; if (wx == null || _wWorld.Regions == null) return;
            double reach = Math.Max(0.05, rkm / Math.Max(1, _ground.Radius) * 3), s = 0.3 + str;   // (its reach as an angle, wider than the drawn effect: the weather spreads)
            double heat = 0, rain = 0, ice = 0;
            if (p.Contains("fire") || p.Contains("heat") || p.Contains("starshine")) heat = 6 * s;
            else if (p.Contains("cold")) heat = -6 * s;
            else if (p.Contains("snow")) { heat = -3 * s; ice = 0.4 * s; }
            else if (p.Contains("glacier")) { heat = -4 * s; ice = 0.8 * s; }
            else if (p.Contains("drought")) { heat = 2 * s; rain = -0.6 * s; }
            else if (p.Contains("rain") || p.Contains("water") || p.Contains("storm") || p.Contains("hurricane") || p.Contains("lake") || p.Contains("river")) rain = 0.5 * s;
            else if (p.Contains("climate-nudge")) heat = 3 * s;
            else if (p.Contains("lightning")) heat = 1.5 * s;                             // (its strikes heating where they fall)
            else if (p.Contains("wind")) rain = -0.25 * s;                                // (the air moving: drying the ground)
            else if (p.Contains("ocean-current")) heat = 3 * s;                                 // (a warm current along its coasts: their climate milder)
            // the ground and the sea round the spot (src/sim/PlanetWeather.cs Touch): a tidal wave floods the low coast, fog lies on it, the
            // soil made more fertile, laid with minerals or salted; and a tornado scours a track across the ground
            {
                double flood = p.Contains("tidal-wave") ? 0.8 * s : 0, fog = p.Contains("fog") ? 0.7 * s : 0, fert = p.Contains("fertile") ? 0.5 * s : 0, mins = p.Contains("minerals") ? 0.5 * s : 0, salt = p.Contains("salt") ? 0.5 * s : 0;
                if (p.Contains("primordial-soup") || p.Contains("soup")) wx.Stir(_wWorld.Regions, x, y, z, reach, 0.6 * s);   // (organics stirred into the sea)
                if (flood + fog + fert + mins + salt > 0) wx.Touch(_wWorld.Regions, x, y, z, reach, flood, fog, fert, mins, salt);
                if (p.Contains("tornado"))
                {
                    // its track: a line of shallow scours a few times its width long, the way it ran (east, from its seed)
                    double ex = -z, ez = x, el = Math.Sqrt(ex * ex + ez * ez); if (el < 1e-9) { ex = 1; ez = 0; el = 1; } ex /= el; ez /= el;
                    double step = rkm * 0.4 / Math.Max(1, _ground.Radius);
                    for (int q = -3; q <= 3; q++) _wWorld.Impacts.Shape(x + ex * step * q, y, z + ez * step * q, Math.Max(0.05, rkm * 0.15), 2, Math.Min(0.02, 0.005 + 0.01 * s));
                    rain = -0.1 * s;
                }
            }
            // the radiation powers: a stellar flare (a burst from its star: radiation, some of the ozone torn away, the day side warmed), cosmic
            // rays (a rain of radiation), a supernova nearby (radiation far past either, most of the ozone gone, the world warmed a little)
            {
                double rad = 0, o3Lost = 0, warm = 0;
                if (p.Contains("stellar-flare") || p.Contains("flare")) { rad = 3 * s; o3Lost = 0.3 * s; warm = 2 * s; }
                else if (p.Contains("cosmic-ray")) rad = 5 * s;
                else if (p.Contains("supernova")) { rad = 50 * s; o3Lost = 0.7 * Math.Min(1, s); warm = 1 * s; }
                if (rad > 0)
                {
                    wx.Radiation += rad;
                    if (_wWorld.Air != null) _wWorld.Air.O3 *= Math.Max(0, 1 - o3Lost);
                    if (warm > 0) wx.Nudge(_wWorld.Regions, x, y, z, Math.PI / 2, warm, 0, 0);   // (the side facing the burst)
                }
            }
            if (_wWorld.Air != null && p.Contains("ozone")) _wWorld.Air.O3 = Math.Min(3, _wWorld.Air.O3 + 0.5 * s);   // (the ultraviolet shield thickened)
            if (p.Contains("sea-level")) wx.SeaNudgeM += 20 * s;                         // (the sea raised by tens of metres)
            // the air powers: the world's whole air changed (it carries the change forward as it runs: CO2 settling back toward the balance
            // rain on rock keeps, over hundreds of thousands of years)
            var air = _wWorld.Air;
            // the space powers: a meteor or comet strikes at the spot (its crater there, its dust and harm as any hit of its size); the
            // star made brighter or dimmer for good (its light on the world times a factor, as the air and the climate feel it)
            if (p.Contains("meteor") || p.Contains("comet"))
                _wWorld.Impacts.StrikeAt(x, y, z, Math.Min(20, 0.05 * Math.Pow(2, Math.Max(0, s * 6))), p.Contains("comet") ? 50 : 20, _wWorld.Life);   // (a rock of tens of metres at the least, some kilometres at full strength)
            // moons and orbits nudged: the world's own orbit (orbit-nudge) or its moons' (moon-shift) sped up by a share of its strength, so it
            // swings out onto a wider, longer orbit, the live gravity carrying it on (src/gen/SystemGravity.cs Nudge)
            if (_system != null && _system.Live != null && _planet >= 0 && _planet < _system.Bodies.Count)
            {
                if (p.Contains("orbit-nudge")) _system.Live.Nudge(_planet, _system.Bodies[_planet].Parent, 0.02 * s);
                if (p.Contains("moon-shift")) for (int i = 0; i < _system.Bodies.Count; i++) if (_system.Bodies[i].Parent == _planet) _system.Live.Nudge(i, _planet, 0.05 * s);
            }
            // a nebula: the world drawn into a cloud of gas and dust, its star's light dimmed by it for good (as the air and climate feel it);
            // an asteroid belt: a rain of rocks on the ground round the spot (a dozen strikes, tens of metres to a kilometre); a black hole
            // passing: its pull drags the world inward on its orbit (the live gravity carrying it on) and its tides heat the whole world
            if (air != null && p.Contains("nebula")) air.StarFactor = Math.Max(0.3, air.StarFactor * (1 - 0.08 * s));
            if (p.Contains("asteroid"))
            {
                var rr = new Random((int)(_lastDrawTime * 1000) ^ 0x5A17); double spread = Math.Max(0.02, rkm / Math.Max(1, _ground.Radius));
                for (int q = 0; q < 12; q++) { double ox = (rr.NextDouble() * 2 - 1) * spread, oy = (rr.NextDouble() * 2 - 1) * spread, oz = (rr.NextDouble() * 2 - 1) * spread; _wWorld.Impacts.StrikeAt(x + ox, y + oy, z + oz, 0.02 + rr.NextDouble() * rr.NextDouble() * s, 20, _wWorld.Life); }
            }
            if (p.Contains("black-hole"))
            {
                if (_system != null && _system.Live != null && _planet >= 0 && _planet < _system.Bodies.Count) _system.Live.Nudge(_planet, _system.Bodies[_planet].Parent, -0.03 * s);
                if (_wWorld.Weather != null && _wWorld.Regions != null) _wWorld.Weather.Nudge(_wWorld.Regions, x, y, z, Math.PI, 2 * s, 0, 0);
            }
            // a wormhole opened over the spot: what pours through from another world (a body of ice and rock falling out of it, its crater,
            // its water raising the sea a little, the radiation of the throat at the ground); a genebank meteorite or a life-seed: a small rock
            // carrying life's makings strikes at the spot (its crater), stirs organics into the water round it, and tells life it was seeded
            // there ("life.seeded": the world, the spot, the strength, the kind) for the life sim to seed from
            if (p.Contains("wormhole"))
            {
                _wWorld.Impacts.StrikeAt(x, y, z, 0.2 + 1.5 * s, 30, _wWorld.Life);
                if (_wWorld.Weather != null) { _wWorld.Weather.SeaNudgeM += 2 * s; _wWorld.Weather.Radiation += 1 * s; }
            }
            if (p.Contains("genebank") || p.Contains("life-seed"))
            {
                _wWorld.Impacts.StrikeAt(x, y, z, 0.01 + 0.05 * s, 12, _wWorld.Life);
                if (_wWorld.Weather != null && _wWorld.Regions != null) _wWorld.Weather.Stir(_wWorld.Regions, x, y, z, Math.Max(0.05, rkm / Math.Max(1, _ground.Radius) * 3), 0.5 * s);
                World.Events.Emit(World.Tick, "life.seeded", WorldValue.OfId(_wBody.Id), WorldValue.Of(x), WorldValue.Of(y), WorldValue.Of(z), WorldValue.Of(s), WorldValue.Of(p.Contains("genebank") ? "genebank-meteorite" : "life-seed"));
            }
            if (air != null && p.Contains("star-brighten")) air.StarFactor = Math.Min(3, air.StarFactor * (1 + 0.05 * s));
            if (air != null && p.Contains("star-dim")) air.StarFactor = Math.Max(0.3, air.StarFactor * (1 - 0.05 * s));
            if (air != null)
            {
                if (p.Contains("greenhouse")) { air.CO2 *= 1 + 0.5 * s; air.CH4 *= 1 + 1.0 * s; }
                else if (p.Contains("more-oxygen")) air.O2 = Math.Min(0.35, air.O2 + 0.03 * s);   // (at most 35%: past that, fires everywhere)
                else if (p.Contains("less-oxygen")) air.O2 = Math.Max(0, air.O2 - 0.03 * s);
                else if (p.Contains("clear-air")) air.DarkK = 0;                          // (the dust and soot of a great impact cleared)
                else if (p.Contains("acid-rain")) air.CO2 = Math.Max(0.1, air.CO2 * (1 - 0.2 * s));   // (the acid washing CO2 out into the rock)
            }
            if (heat == 0 && rain == 0 && ice == 0) return;
            wx.Nudge(_wWorld.Regions, x, y, z, reach, heat, rain, ice);
        }

        // the world's own weather round you, read from its fields where you are (src/sim/PlanetWeather.cs FieldAt: temperature, rain,
        // fog) and drawn with the powers' points: rain where it is wetter than its average and above freezing, snow below it, a storm's
        // clouds and lightning where it is wet and warm (thunderstorms), fog where the fog lies; showers come and go over minutes, by a
        // slow beat of their own at each place. Only below 40 km and on a world with air; reach about three times your height
        private readonly List<PowerFx> _skyWx = new List<PowerFx>(); private double _skyAt = -1; private float _skyRain, _skyTemp, _skyFog;
        private List<PowerFx> SkyWeather(double time)
        {
            _skyWx.Clear();
            if (_wWorld == null || _wWorld.Weather == null || _wWorld.Regions == null || _ground.AirKm <= 0 || _matterScale > 0) return _skyWx;
            double camKm = AboveGround() / Universe.Gen.Units.Km(1); if (camKm > 40 || camKm <= 0) return _skyWx;
            double x, y, z; CamFromPlanet(out x, out y, out z); double l = Math.Sqrt(x * x + y * y + z * z); if (l <= 0) return _skyWx; x /= l; y /= l; z /= l;
            if (time - _skyAt > 2 || time < _skyAt)   // (the fields read every two seconds: they move over the world's days)
            {
                _skyAt = time; var wx = _wWorld.Weather;
                _skyTemp = (float)wx.FieldAt(_wWorld.Regions, 0, x, y, z); _skyRain = (float)wx.FieldAt(_wWorld.Regions, 1, x, y, z); _skyFog = (float)wx.FieldAt(_wWorld.Regions, 3, x, y, z);
            }
            int spot = (int)(Math.Floor(x * 40) * 7919 + Math.Floor(y * 40) * 104729 + Math.Floor(z * 40) * 1299709);
            double beat = 0.5 + 0.5 * Math.Sin(time / 180.0 * 6.283 + (spot & 1023)), wet = (_skyRain - 0.9) * 1.6 * beat;   // (a shower's minutes, then dry spells)
            double rk = Math.Max(0.5, Math.Min(60, camKm * 3)); ulong me = _wBody.Id;
            Func<string, double, int, PowerFx> F = (kind, str, seed) => new PowerFx { Kind = kind, Frame = me, X = x, Y = y, Z = z, Rkm = rk, Str = Math.Max(0, Math.Min(1, str)), T0 = time - 1, Life = 1e9, Seed = seed };
            if (wet > 0.05) _skyWx.Add(F(_skyTemp < 0 ? "sky:snow" : "sky:rain", wet, spot));
            if (wet > 0.6 && _skyTemp > 18)
            {
                // a thunderstorm: the storm's bolts, a fresh storm every twelve seconds (its own seed each time)
                long n = (long)Math.Floor(time / 12); var s = F("storm", wet - 0.5, spot ^ (int)(n * 2654435761L)); s.T0 = n * 12.0; s.Life = 12; _skyWx.Add(s);
            }
            if (_skyFog > 0.25) _skyWx.Add(F("sky:fog", _skyFog, spot + 1));
            return _skyWx;
        }
        private static double Fh(int seed, int k, int j) { return DetMath.Hash01(DetMath.Hash((ulong)seed, (ulong)k, 0xF7UL), (ulong)j); }

        // the ground's grains told of the elements laid on the world you are at (the grains show the top one as a mineral of its own)
        private void HookLaid()
        {
            if (_ground == null) return;
            var ww = _wWorld; var body = _wBody;
            if (ww != null && ww.Weather != null && ww.Regions != null && ww.Weather.Mined != null) { var mw = ww.Weather; var mr = ww.Regions; _ground.MinedAt = (mx, my, mz) => mw.MinedAt(mr, mx, my, mz); } else _ground.MinedAt = null;
            if (ww == null || ww.Weather == null || ww.Regions == null || ww.Weather.Laid.Count == 0) { _ground.LaidAt = null; return; }
            var wx = ww.Weather; var regs = ww.Regions;
            _ground.LaidAt = (double x, double y, double z, out string sym, out double sh, out float[] col) =>
            {
                sym = null; sh = 0; col = null;
                var l = wx.LaidAt(regs, x, y, z); if (l.Count == 0) return false;
                sym = l[0].Key; sh = l[0].Value; col = ElementColour(sym); return true;
            };
        }
        /// <summary>For the game: the resource field at a spot on the world you are at (its id from content/resource-fields.unt, or null:
        /// none, or worked out), and how much of it has been worked out (0 to 1). Mining it: the field.mine command.</summary>
        public string FieldHere(double x, double y, double z, out double mined)
        {
            mined = 0; if (_ground == null) return null; double l = Math.Sqrt(x * x + y * y + z * z); if (l <= 0) return null; x /= l; y /= l; z /= l;
            if (_wWorld != null && _wWorld.Weather != null && _wWorld.Regions != null) mined = _wWorld.Weather.MinedAt(_wWorld.Regions, x, y, z);
            int f = _ground.FieldAt(x, y, z); return f >= 0 && f < Universe.Gen.PlanetTerrain.Fields.Count ? Universe.Gen.PlanetTerrain.Fields[f].Id : null;
        }
        /// <summary>For the game: the frame of the star system you are in (0: none open), the one dyson.build takes.</summary>
        public ulong OpenSystemFrame { get { return _sysFrame != null && _system != null ? _sysFrame.Id : 0; } }
        private readonly Dictionary<string, float[]> _elColour = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);
        private float[] ElementColour(string symbol)
        {
            float[] c; if (_elColour.TryGetValue(symbol, out c)) return c;
            c = new[] { 0.7f, 0.7f, 0.7f };
            foreach (var e in _content.OfKind("elements.unt", "element"))
            {
                if (!string.Equals(e.Get("symbol", e.Id), symbol, StringComparison.OrdinalIgnoreCase)) continue;
                var p = e.Get("colour", "").Split(' '); float r, g, b;
                if (p.Length == 3 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r) && float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out g) && float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out b)) c = new[] { r, g, b };
                break;
            }
            _elColour[symbol] = c; return c;
        }

        private void DrawPowers(Mat4 view, Mat4 proj, double cx, double cy, double cz, int w, int h, double time)
        {
            HearPowers(); HookLaid();
            for (int i = _powFx.Count - 1; i >= 0; i--) if (time - _powFx[i].T0 > _powFx[i].Life || time < _powFx[i].T0 - 1) _powFx.RemoveAt(i);
            if (_ground == null || _wBody == null) return;
            var sky = SkyWeather(time); if (_powFx.Count == 0 && sky.Count == 0) return;
            var v = _fxV; v.Clear(); double R = _ground.Radius;
            // seen from the height a god plays at: no point of a cast smaller than about a two-hundred-and-fiftieth of your height over
            // the ground (from 300 km up, 1.2 km), so a strike, a fire front or a storm reads on screen however high you are
            double camKm = Math.Max(0.05, AboveGround() / Universe.Gen.Units.Km(1)), floorKm = camKm * 0.004;
            foreach (var f in _powFx.Count == 0 ? sky : sky.Count == 0 ? _powFx : new List<PowerFx>(System.Linq.Enumerable.Concat(sky, _powFx)))
            {
                if (f.Frame != _wBody.Id) continue;
                double age = time - f.T0, life = f.Life, u = age / life, fade = Math.Min(1, age * 4) * Math.Min(1, (life - age) * 1.5);
                if (fade <= 0) continue;
                _lifeGround.T = _ground;
                double gs = _lifeGround.SurfaceKm(f.X, f.Y, f.Z);
                // two directions along the ground at the spot (east and north), and up
                double ux = f.X, uy = f.Y, uz = f.Z, ex = -uz, ez = ux, el = Math.Sqrt(ex * ex + ez * ez); if (el < 1e-6) { ex = 1; ez = 0; el = 1; } ex /= el; ez /= el;
                double nx = uy * ez, ny = uz * ex - ux * ez, nz = -uy * ex;
                Action<double, double, double, double, float, float, float, float> P = (east, north, up, sizeKm, r, g, b, a) =>
                {
                    double px = ux * (gs + up) + ex * east + nx * north, py = uy * (gs + up) + ny * north, pz = uz * (gs + up) + ez * east + nz * north;
                    v.Add(new StarVertex { X = (float)(px - cx), Y = (float)(py - cy), Z = (float)(pz - cz), Size = (float)Math.Max(sizeKm, floorKm), R = r * a, G = g * a, B = b * a, A = 1 });
                };
                double rk = f.Rkm; float st = (float)(0.4 + 0.6 * f.Str), fd = (float)fade;
                switch (f.Kind)
                {
                    case "lightning":
                    case "storm":
                    {
                        // bolts: each lives a fifth of a second, flickering, from the cloud base (a couple of km up, higher for a wide storm) down a
                        // jagged path to the ground, with a branch or two; a flash on the cloud and the ground round it
                        int bolts = f.Kind == "storm" ? (int)(8 + 22 * f.Str) : (int)(2 + 5 * f.Str); double cloud = Math.Min(12, 1.5 + rk * 0.15);
                        if (f.Kind == "storm") for (int k = 0; k < 60; k++) { double a0 = Fh(f.Seed, k, 1) * 6.283, d0 = Math.Sqrt(Fh(f.Seed, k, 2)) * rk; P(Math.Cos(a0) * d0, Math.Sin(a0) * d0, cloud + Fh(f.Seed, k, 3) * cloud * 0.4, rk * 0.5 + cloud * 1.5, 0.3f, 0.32f, 0.38f, 0.45f * fd); }   // (the storm's cloud mass, lit from inside)
                        for (int k = 0; k < bolts; k++)
                        {
                            double at = Fh(f.Seed, k, 0) * (life - 0.8), ba = age - at; if (ba < 0 || ba > 0.45) continue;   // (each bolt lit near half a second: seen, not a blink)
                            float flick = (float)(0.6 + 0.4 * Math.Sin(ba * 90 + k));
                            double a0 = Fh(f.Seed, k, 1) * 6.283, d0 = Math.Sqrt(Fh(f.Seed, k, 2)) * rk * 0.9, bx = Math.Cos(a0) * d0, by = Math.Sin(a0) * d0;
                            P(bx, by, 0, cloud * 2.6, 0.6f, 0.7f, 1f, 0.7f * flick * st);                     // the flash round its foot
                            { double ring = cloud * (0.5 + 6 * ba); for (int q = 0; q < 48; q++) { double aq = q * 6.283 / 48; P(bx + Math.Cos(aq) * ring, by + Math.Sin(aq) * ring, 0.02, cloud * 0.25, 0.75f, 0.85f, 1f, (float)(0.6 * (1 - ba / 0.45)) * st); } }   // its shockwave going out across the ground
                            P(bx, by, cloud, cloud * 3.2, 0.55f, 0.6f, 0.9f, 0.45f * flick * st);             // and in the cloud
                            double x = bx + (Fh(f.Seed, k, 3) - 0.5) * cloud * 0.6, y = by + (Fh(f.Seed, k, 4) - 0.5) * cloud * 0.6, z = cloud;
                            const int Steps = 14;
                            for (int s = 1; s <= Steps; s++)
                            {
                                double tz = cloud * (1 - s / (double)Steps), jit = cloud * 0.12;
                                double x1 = bx + (x - bx) * (1 - s / (double)Steps) + (Fh(f.Seed, k * 31 + s, 5) - 0.5) * jit * 2, y1 = by + (y - by) * (1 - s / (double)Steps) + (Fh(f.Seed, k * 31 + s, 6) - 0.5) * jit * 2;
                                if (s == Steps) { x1 = bx; y1 = by; tz = 0; }
                                for (int q = 0; q < 6; q++) { double m = q / 6.0; P(x + (x1 - x) * m, y + (y1 - y) * m, z + (tz - z) * m, cloud * 0.08, 0.85f, 0.9f, 1f, 1.5f * flick * st); }   // (the channel thick enough to read)
                                if (s == 5 || s == 9)
                                {
                                    // a branch off to the side, fading
                                    double bx2 = x1 + (Fh(f.Seed, k * 31 + s, 7) - 0.5) * cloud * 0.8, by2 = y1 + (Fh(f.Seed, k * 31 + s, 8) - 0.5) * cloud * 0.8, bz2 = tz - cloud * 0.25;
                                    for (int q = 0; q < 10; q++) { double m = q / 10.0; P(x1 + (bx2 - x1) * m, y1 + (by2 - y1) * m, tz + (bz2 - tz) * m, cloud * 0.05, 0.7f, 0.8f, 1f, (float)(0.8 * (1 - m)) * flick * st); }
                                }
                                x = x1; y = y1; z = tz;
                            }
                        }
                        break;
                    }
                    case "reap":
                    {
                        // a violet sweep going out across the ground, and souls of light rising from it, swirling, into the sky
                        double front = rk * Math.Min(1, u * 2.2);
                        for (int k = 0; k < 140; k++) { double a0 = k * 6.283 / 140; P(Math.Cos(a0) * front, Math.Sin(a0) * front, rk * 0.01, rk * 0.18, 0.45f, 0.15f, 0.7f, 0.7f * fd * st); }
                        int souls = (int)(60 + 200 * f.Str);
                        for (int k = 0; k < souls; k++)
                        {
                            double born = Fh(f.Seed, k, 0) * 0.5 * life, sa = age - born; if (sa < 0) continue;
                            double a0 = Fh(f.Seed, k, 1) * 6.283, d0 = Math.Sqrt(Fh(f.Seed, k, 2)) * front, rise = sa * sa * (0.4 + Fh(f.Seed, k, 3)) * Math.Max(1, rk * 0.6), sw = sa * 1.5 + a0;
                            float lf = (float)Math.Max(0, 1 - sa / (life - born + 0.01));
                            P(Math.Cos(a0) * d0 + Math.Cos(sw) * rk * 0.05, Math.Sin(a0) * d0 + Math.Sin(sw) * rk * 0.05, rk * 0.02 + rise, Math.Max(0.004, rk * 0.025), 0.85f, 0.9f, 1f, 0.9f * lf * fd * st);
                        }
                        break;
                    }
                    case "spark":
                    {
                        // a burst of gold where life begins: a bright core and motes flying out and up
                        P(0, 0, 0.01, 0.05 + 0.25 * (1 - u), 1f, 0.85f, 0.4f, (float)(1.5 * (1 - u)) * fd);
                        for (int k = 0; k < 80; k++) { double a0 = Fh(f.Seed, k, 1) * 6.283, sp = 0.05 + 0.3 * Fh(f.Seed, k, 2), d = sp * Math.Sqrt(u); P(Math.Cos(a0) * d, Math.Sin(a0) * d, 0.01 + sp * u * (1 - u) * 2, 0.008, 1f, 0.9f, 0.5f, (float)(1 - u) * fd); }
                        break;
                    }
                    case "fire":
                    {
                        // a flickering front of flame spreading out, sparks and smoke rising from it
                        double front = rk * Math.Min(1, u * 1.8);
                        for (int k = 0; k < 220; k++)
                        {
                            double a0 = k * 6.283 / 220 + Fh(f.Seed, k, 1) * 0.05, d = front * (0.85 + 0.15 * Fh(f.Seed, k, 2)), fl = 0.5 + 0.5 * Math.Sin(time * 23 + k * 1.7);
                            P(Math.Cos(a0) * d, Math.Sin(a0) * d, rk * 0.03 * fl, rk * 0.11, 1f, 0.45f, 0.1f, (float)(0.8 + 0.7 * fl) * fd * st);
                            double sr = ((time * 0.7 + Fh(f.Seed, k, 3)) % 1.0);
                            P(Math.Cos(a0) * d * 0.95, Math.Sin(a0) * d * 0.95, rk * 0.35 * sr, rk * 0.03, 1f, 0.7f, 0.3f, (float)(1 - sr) * 0.7f * fd * st);
                        }
                        for (int k = 0; k < 40; k++) { double a0 = Fh(f.Seed, k, 4) * 6.283, d = Math.Sqrt(Fh(f.Seed, k, 5)) * front; P(Math.Cos(a0) * d, Math.Sin(a0) * d, rk * (0.1 + 0.6 * ((time * 0.2 + Fh(f.Seed, k, 6)) % 1)), rk * 0.4, 0.3f, 0.25f, 0.22f, 0.3f * fd); }   // (its smoke a tall column)
                        { double glow = front * 0.7; P(0, 0, rk * 0.02, Math.Max(glow, rk * 0.2), 1f, 0.4f, 0.08f, 0.35f * fd * st); }   // (the burnt ground glowing behind the front)
                        break;
                    }
                    case "sky:rain":
                    {
                        // the world's own rain round you: streaks falling from the cloud base, as many as it is raining hard
                        double top = Math.Min(rk * 0.5, Math.Max(0.3, _ground.CloudKm > 0 ? _ground.CloudKm : 2)); int drops = (int)(200 + 900 * f.Str);
                        for (int k = 0; k < drops; k++)
                        {
                            double a0 = Fh(f.Seed, k, 3) * 6.283, d = Math.Sqrt(Fh(f.Seed, k, 4)) * rk, fall = (time * 0.9 + Fh(f.Seed, k, 5)) % 1, z0 = top * (1 - fall);
                            for (int q = 0; q < 4; q++) P(Math.Cos(a0) * d, Math.Sin(a0) * d, z0 + q * top * 0.012, rk * 0.002, 0.62f, 0.72f, 0.9f, 0.35f * st);
                        }
                        break;
                    }
                    case "sky:snow":
                    {
                        // the world's own snow: flakes drifting down slowly, swaying, blown a little along the wind's way
                        double top = Math.Min(rk * 0.5, Math.Max(0.3, _ground.CloudKm > 0 ? _ground.CloudKm : 2)); int flakes = (int)(200 + 700 * f.Str);
                        for (int k = 0; k < flakes; k++)
                        {
                            double a0 = Fh(f.Seed, k, 3) * 6.283, d = Math.Sqrt(Fh(f.Seed, k, 4)) * rk, fall = (time * 0.12 + Fh(f.Seed, k, 5)) % 1, sway = Math.Sin(time * 1.3 + k) * rk * 0.004;
                            P(Math.Cos(a0) * d + sway + fall * rk * 0.03, Math.Sin(a0) * d + sway * 0.5, top * (1 - fall), rk * 0.003, 0.95f, 0.97f, 1f, 0.6f * st);
                        }
                        break;
                    }
                    case "sky:fog":
                    {
                        // the world's own fog: a low grey veil lying on the ground round you, thickest where the fog is
                        for (int k = 0; k < 260; k++)
                        {
                            double a0 = Fh(f.Seed, k, 3) * 6.283, d = Math.Sqrt(Fh(f.Seed, k, 4)) * rk, drift = Math.Sin(time * 0.05 + k * 0.7) * rk * 0.02;
                            P(Math.Cos(a0) * d + drift, Math.Sin(a0) * d, rk * 0.004 * Fh(f.Seed, k, 6), rk * 0.09, 0.78f, 0.8f, 0.82f, 0.09f * st);
                        }
                        break;
                    }
                    case "cold":
                    case "water":
                    case "quake":
                    default:
                    {
                        // a soft wave going out across the ground in the power's colour, a glow behind it; rain falls, ash rises, frost settles
                        float r = 0.4f, g = 0.85f, b = 1f;
                        if (f.Kind == "cold") { r = 0.85f; g = 0.93f; b = 1f; }
                        else if (f.Kind == "water") { r = 0.35f; g = 0.6f; b = 1f; }
                        else if (f.Kind == "quake") { r = 1f; g = 0.55f; b = 0.2f; }
                        else if (f.Kind.StartsWith("wave:")) { var c3 = f.Kind.Substring(5).Split(','); r = float.Parse(c3[0], System.Globalization.CultureInfo.InvariantCulture); g = float.Parse(c3[1], System.Globalization.CultureInfo.InvariantCulture); b = float.Parse(c3[2], System.Globalization.CultureInfo.InvariantCulture); }
                        double front = rk * Math.Min(1, u * 1.6);
                        for (int k = 0; k < 180; k++) { double a0 = k * 6.283 / 180; P(Math.Cos(a0) * front, Math.Sin(a0) * front, rk * 0.01, rk * 0.16, r, g, b, 0.8f * fd * st); }
                        for (int k = 0; k < 120; k++) { double a0 = Fh(f.Seed, k, 1) * 6.283, d = Math.Sqrt(Fh(f.Seed, k, 2)) * front; P(Math.Cos(a0) * d, Math.Sin(a0) * d, rk * 0.005, rk * 0.16, r, g, b, 0.28f * fd * st); }
                        if (f.Kind == "water") for (int k = 0; k < 300; k++) { double a0 = Fh(f.Seed, k, 3) * 6.283, d = Math.Sqrt(Fh(f.Seed, k, 4)) * rk, fall = (time * 0.8 + Fh(f.Seed, k, 5)) % 1; for (int q = 0; q < 3; q++) P(Math.Cos(a0) * d, Math.Sin(a0) * d, rk * 0.3 * (1 - fall) + q * rk * 0.01, rk * 0.006, 0.6f, 0.75f, 1f, 0.5f * fd); }
                        if (f.Kind == "quake") for (int k = 0; k < 150; k++) { double a0 = Fh(f.Seed, k, 3) * 6.283, d = Math.Sqrt(Fh(f.Seed, k, 4)) * rk * 0.3, rise = rk * 0.5 * ((time * 0.3 + Fh(f.Seed, k, 5)) % 1); P(Math.Cos(a0) * d, Math.Sin(a0) * d, rise, rk * 0.05, 1f, 0.4f, 0.1f, (float)(0.7 * (1 - rise / (rk * 0.5))) * fd); }
                        if (f.Kind == "cold") for (int k = 0; k < 200; k++) { double a0 = Fh(f.Seed, k, 3) * 6.283, d = Math.Sqrt(Fh(f.Seed, k, 4)) * rk, fall = (time * 0.25 + Fh(f.Seed, k, 5)) % 1; P(Math.Cos(a0) * d, Math.Sin(a0) * d, rk * 0.25 * (1 - fall), rk * 0.008, 1f, 1f, 1f, 0.6f * fd); }
                        break;
                    }
                }
            }
            int n = v.Count; if (n == 0) return;
            if (_fxBuf == null || _fxCap < n) { if (_fxBuf != null) _fxBuf.Dispose(); _fxCap = Math.Max(4096, n + n / 2); _fxBuf = new UploadBuffer(_gpu.Device, (long)_fxCap * Stride); }
            _fxBuf.Write(v.ToArray(), n);
            var right = new Vec3(view.M11, view.M21, view.M31); var upv = new Vec3(view.M12, view.M22, view.M32);
            float sky0 = _sky, lz = _lens[2]; _sky = 1; _lens[2] = 0;
            DrawPoints(_fxBuf, n, view * proj, right, upv, 1f, 0.0006f, w, h, time);
            _sky = sky0; _lens[2] = lz;
        }
    }
}
