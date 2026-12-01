// Universe · simulation · a planet's water and weather, region by region, on the planet's own clock.
// Each of the 100 regions gets its own temperature (from the world's air, its latitude and its height), its own rain and
// its own ice. Rain follows the real belts of the air's circulation: wet at the equator, dry deserts near 30 degrees, wet
// again near 60, dry at the poles; warmer air carries more water. Ice ages come and go with the real wobbles of a planet's
// orbit (about 100,000, 41,000 and 23,000 years); ice caps grow toward the warm middle and the seas fall as water is locked
// in ice (on Earth, by up to about 120 m). Hurricanes form over seas warmer than 26.5 °C, 5 to 20 degrees from the equator
// (about 80 a year on Earth). Seasons come from the planet's tilt, and show at slow game speeds.
using System;

namespace Universe.Sim
{
    internal sealed class PlanetWeather
    {
        public readonly double[] TempC, Rain, Ice;   // per region: temperature, rain (1 = average), ice cover (0 to 1)
        public readonly double[] Upwelling;          // per region: extra nutrients brought up from the deep by currents (0 to 0.4)
        public double TideM = 0.5;                   // the tide's typical rise and fall at the coast, in metres (Earth: about half a metre in open sea)
        public double IceAgeK;                       // how much the orbit wobbles cool (minus) or warm (plus) the world right now
        public double IceShare;                      // share of the planet under ice
        public double SeaLevelM;                     // sea level against today's (minus: water locked in ice)
        public double HurricanesPerYear;
        public double TiltDeg = 23.4;
        public string Events = "";
        private bool _wasGlacial;

        /// <summary>What a god's powers have done to the weather, region by region (heat in degrees, rain as a share more or less, ice
        /// cover laid down) and to the sea's level (metres), each fading back over the world's own years (a half-life of 50): fire and
        /// heat warm, cold and snow chill, rain and water wet, drought dries, a glacier lays ice, the sea raised or lowered.</summary>
        public readonly double[] HeatNudgeC, RainNudge, IceNudge; public double SeaNudgeM;
        /// <summary>More of what a god's powers do, region by region: Flood (0..1, a tidal wave's sea over the low coast, gone in about a
        /// year), Fog (0..1, cloud at the ground cutting the light, gone in about a year), and the ground's own makeup for life's nutrients,
        /// lasting (no fading): Fertile (more or less fertile soil, a share), Minerals (more or less minerals laid in it, a share), Salt
        /// (salt in it, 0..1). Life reads these by region.</summary>
        public readonly double[] Flood, Fog, Fertile, Minerals, Salt;
        /// <summary>The sea's chemistry for life's start, region by region (0..1): the organic soup a god stirred into its waters (amino
        /// acids, sugars, lipids), thinning slowly as it settles and breaks down (a half-life of 500 years). Life reads it by region.</summary>
        public readonly double[] Soup;
        /// <summary>Radiation at the ground beyond the world's own background (in times that background): a stellar flare, cosmic rays,
        /// a nearby supernova raise it; it falls back with a half-life of 10 years. Life reads it (harm, and the mutations it drives).</summary>
        public double Radiation;
        /// <summary>The weather read smoothly anywhere on the world from its wavelet equations (src/sim/WeatherField.cs), not by its blocky
        /// regions: what 0 temperature (C), 1 rain, 2 ice, 3 fog, 4 flood. Remade when the weather has moved on since it was last made.</summary>
        public double FieldAt(PlanetRegions regions, int what, double x, double y, double z)
        {
            double[] src = what == 0 ? TempC : what == 1 ? Rain : what == 2 ? Ice : what == 3 ? Fog : Flood;
            if (_fields == null || !(_fieldsAge == _nudgeAge || double.IsNaN(_fieldsAge) && double.IsNaN(_nudgeAge))) { _fields = new WeatherField[5]; _fieldsAge = _nudgeAge; }
            var f = _fields[what]; if (f == null) _fields[what] = f = WeatherField.From(regions, src);
            return f.At(x, y, z);
        }
        private WeatherField[] _fields; private double _fieldsAge = double.NaN;
        public void Stir(PlanetRegions regions, double x, double y, double z, double reachRad, double amount)
        {
            double cr = System.Math.Cos(System.Math.Min(System.Math.PI, System.Math.Max(reachRad, 0.05)));
            for (int i = 0; i < Soup.Length; i++) { double rx, ry, rz; regions.RegionCentre(i, out rx, out ry, out rz); double c = rx * x + ry * y + rz * z; if (c < cr) continue; Soup[i] = System.Math.Min(1, Soup[i] + amount * (c - cr) / System.Math.Max(1e-6, 1 - cr)); }
        }
        /// <summary>A touch on the regions within reach for the fields above (each added, by strength, strongest at the middle).</summary>
        public void Touch(PlanetRegions regions, double x, double y, double z, double reachRad, double flood, double fog, double fertile, double minerals, double salt)
        {
            double cr = System.Math.Cos(System.Math.Min(System.Math.PI, System.Math.Max(reachRad, 0.05)));
            for (int i = 0; i < Flood.Length; i++)
            {
                double rx, ry, rz; regions.RegionCentre(i, out rx, out ry, out rz); double c = rx * x + ry * y + rz * z; if (c < cr) continue;
                double w = (c - cr) / System.Math.Max(1e-6, 1 - cr);
                Flood[i] = System.Math.Min(1, Flood[i] + flood * w); Fog[i] = System.Math.Min(1, Fog[i] + fog * w);
                Fertile[i] = System.Math.Max(-1, Fertile[i] + fertile * w); Minerals[i] = System.Math.Max(-1, Minerals[i] + minerals * w); Salt[i] = System.Math.Min(1, Salt[i] + salt * w);
            }
        }
        private double _nudgeAge = double.NaN;
        /// <summary>The elements laid by the god's element brush, by symbol: per region, the share of the ground they make (0 to 1);
        /// lasting, except a radioactive one, which decays by its half-life in years (<see cref="HalfLifeYears"/>, set by the view
        /// from content/elements.unt; none: stable).</summary>
        /// <summary>Per region, how much of its deposits has been worked out (0 none, 1 all: no field left there). Lasting.</summary>
        public double[] Mined;
        /// <summary>Works the deposits in the regions within reach (unit direction, reach in radians), taking amount of what is left,
        /// strongest at the middle. Returns how many regions it worked out completely this time.</summary>
        public int Mine(PlanetRegions regions, double x, double y, double z, double reachRad, double amount)
        {
            if (Mined == null) Mined = new double[Flood.Length];
            double cr = System.Math.Cos(System.Math.Min(System.Math.PI, System.Math.Max(reachRad, 0.01))); int gone = 0;
            for (int i = 0; i < Mined.Length; i++)
            {
                double rx, ry, rz; regions.RegionCentre(i, out rx, out ry, out rz); double c = rx * x + ry * y + rz * z; if (c < cr) continue;
                double before = Mined[i]; Mined[i] = System.Math.Min(1, Mined[i] + (1 - Mined[i]) * amount * System.Math.Max(0.25, (c - cr) / System.Math.Max(1e-6, 1 - cr)));
                if (Mined[i] > 0.999) Mined[i] = 1;
                if (before < 1 && Mined[i] >= 1) gone++;
            }
            return gone;
        }
        /// <summary>How much of the deposits at a spot have been worked out (its region: the one whose middle is nearest), 0 to 1.</summary>
        public double MinedAt(PlanetRegions regions, double x, double y, double z)
        {
            if (Mined == null) return 0;
            int best = -1; double bc = -2;
            for (int i = 0; i < Mined.Length; i++) { double rx, ry, rz; regions.RegionCentre(i, out rx, out ry, out rz); double c = rx * x + ry * y + rz * z; if (c > bc) { bc = c; best = i; } }
            return best >= 0 ? Mined[best] : 0;
        }
        /// <summary>One way elements laid on a world combine (content/chemistry.unt): what it needs, how fast, what it makes.</summary>
        public sealed class Reaction { public string Id, Forms; public string[] Needs = new string[0]; public double O2, Co2, Years = 1; public bool Water, Nutrient; }
        /// <summary>Every reaction, from content/chemistry.unt (loaded once by the view).</summary>
        public static readonly System.Collections.Generic.List<Reaction> Reactions = new System.Collections.Generic.List<Reaction>();
        /// <summary>The compounds the laid elements have made, by reaction id: per region, their share of the ground (0 to 1). Lasting.</summary>
        public readonly System.Collections.Generic.SortedDictionary<string, double[]> Formed = new System.Collections.Generic.SortedDictionary<string, double[]>(System.StringComparer.Ordinal);
        /// <summary>Compounds first made since this was last said (the reaction ids, comma-separated); the planet's sims say it as planet.chemistry and clear it.</summary>
        public string ChemNew = "";
        // the laid elements react with the air, the water and each other over years (dt), each region on its own: the share that can react
        // (the scarcest element it needs) going over at its own pace, half in its years (ten times faster in water if it does not need water)
        private void React(double dt, PlanetAir air, bool hasWater)
        {
            if (Laid.Count == 0 || Reactions.Count == 0 || dt <= 0) return;
            bool wet = hasWater && air != null && !air.Snowball;
            foreach (var re in Reactions)
            {
                if (re.Needs.Length == 0 || (re.Water && !wet) || (air != null && (air.O2 < re.O2 || air.CO2 < re.Co2))) continue;
                var ins = new double[re.Needs.Length][]; bool all = true;
                for (int q = 0; q < re.Needs.Length; q++) if (!Laid.TryGetValue(re.Needs[q], out ins[q])) { all = false; break; }
                if (!all) continue;
                double years = re.Water || !wet ? re.Years : re.Years * 0.1, k = 1 - Universe.Core.DetMath.Exp(-dt * 0.693 / System.Math.Max(1e-6, years));
                double[] made; bool fresh = !Formed.TryGetValue(re.Id, out made); bool any = false; double burnt = 0;
                for (int i = 0; i < Flood.Length; i++)
                {
                    double can = double.MaxValue; for (int q = 0; q < ins.Length; q++) can = System.Math.Min(can, i < ins[q].Length ? ins[q][i] : 0);
                    if (can < 1e-6) continue;
                    double take = can * k; for (int q = 0; q < ins.Length; q++) ins[q][i] -= take;
                    if (made == null) made = new double[Flood.Length];
                    made[i] = System.Math.Min(1, made[i] + take * ins.Length); any = true; burnt += take;
                }
                if (re.Forms.Contains("given to the air") && air != null && burnt > 0) air.CO2 += burnt / Flood.Length * 20;   // (carbon burnt into the air: a whole world's ground of it would raise the air's CO2 twentyfold)
                if (any && fresh) { Formed[re.Id] = made; ChemNew = ChemNew.Length == 0 ? re.Id : ChemNew + "," + re.Id; }
            }
        }
        /// <summary>True the first time a natural fission reactor starts on this world (said as planet.reactor, then cleared).</summary>
        public bool ReactorNew; private bool _reactorEver;
        /// <summary>How many regions hold a running natural reactor now.</summary>
        public int Reactors;
        // the strong force: natural fission (as at Oklo, Gabon, two billion years ago). Uranium laid with water runs as a reactor where its
        // fissile uranium-235 is rich enough, over 3% of it: the water slows the neutrons so they split the next nuclei. U-235 decays faster than
        // U-238 (half-lives 704 million and 4.47 billion years), so its share falls with the world's age from about 31% at its birth (0.72% after
        // 4.5 billion years, as Earth's now); past about 2.8 billion years no reactor can start. A running one burns its uranium (half in a hundred
        // thousand years), heats its region and raises the radiation
        private void Fission(double age, double dt, bool hasWater, PlanetAir air)
        {
            Reactors = 0; double[] u; if (!hasWater || dt <= 0 || !Laid.TryGetValue("U", out u)) return;
            double u235 = 0.31 * Universe.Core.DetMath.Exp(-Math.Max(0, age) * (9.8485e-10 - 1.5513e-10)); if (u235 < 0.03) return;
            double k = 1 - Universe.Core.DetMath.Exp(-dt * 0.693 / 1e5);
            for (int i = 0; i < u.Length && i < HeatNudgeC.Length; i++)
            {
                if (u[i] < 0.01) continue;
                Reactors++; double burn = u[i] * k; u[i] -= burn;
                HeatNudgeC[i] = Math.Min(HeatNudgeC[i] + 2, 40);   // (its hot water: kept warm while it runs)
            }
            if (Reactors > 0) { Radiation = Math.Max(Radiation, 2 * Reactors); if (!_reactorEver) { _reactorEver = true; ReactorNew = true; } }
        }
        /// <summary>The compounds formed at a spot (its region), each with its share, largest first; shares under a thousandth left out.</summary>
        public System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, double>> FormedAt(PlanetRegions regions, double x, double y, double z)
        {
            var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, double>>(); if (Formed.Count == 0) return list;
            int best = -1; double bc = -2;
            for (int i = 0; i < Flood.Length; i++) { double rx, ry, rz; regions.RegionCentre(i, out rx, out ry, out rz); double c = rx * x + ry * y + rz * z; if (c > bc) { bc = c; best = i; } }
            if (best < 0) return list;
            foreach (var kv in Formed) if (best < kv.Value.Length && kv.Value[best] >= 0.001) list.Add(new System.Collections.Generic.KeyValuePair<string, double>(kv.Key, kv.Value[best]));
            list.Sort((p, q) => q.Value.CompareTo(p.Value)); return list;
        }
        public readonly System.Collections.Generic.SortedDictionary<string, double[]> Laid = new System.Collections.Generic.SortedDictionary<string, double[]>(System.StringComparer.Ordinal);
        public readonly System.Collections.Generic.Dictionary<string, double> HalfLifeYears = new System.Collections.Generic.Dictionary<string, double>(System.StringComparer.Ordinal);
        /// <summary>Lays an element in the regions within reach (unit direction, reach in radians), strongest at the middle; amount a share of the ground.</summary>
        public void Lay(PlanetRegions regions, string symbol, double x, double y, double z, double reachRad, double amount)
        {
            if (string.IsNullOrEmpty(symbol)) return;
            double[] a; if (!Laid.TryGetValue(symbol, out a)) Laid[symbol] = a = new double[Flood.Length];
            double cr = System.Math.Cos(System.Math.Min(System.Math.PI, System.Math.Max(reachRad, 0.05)));
            for (int i = 0; i < a.Length; i++)
            {
                double rx, ry, rz; regions.RegionCentre(i, out rx, out ry, out rz); double c = rx * x + ry * y + rz * z; if (c < cr) continue;
                a[i] = System.Math.Min(1, a[i] + amount * (c - cr) / System.Math.Max(1e-6, 1 - cr));
            }
        }
        /// <summary>The laid elements at a spot (its region: the one whose middle is nearest), each with its share, largest first; shares under a thousandth left out.</summary>
        public System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, double>> LaidAt(PlanetRegions regions, double x, double y, double z)
        {
            var list = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, double>>(); if (Laid.Count == 0) return list;
            int best = -1; double bc = -2;
            for (int i = 0; i < Flood.Length; i++) { double rx, ry, rz; regions.RegionCentre(i, out rx, out ry, out rz); double c = rx * x + ry * y + rz * z; if (c > bc) { bc = c; best = i; } }
            if (best < 0) return list;
            foreach (var kv in Laid) if (best < kv.Value.Length && kv.Value[best] >= 0.001) list.Add(new System.Collections.Generic.KeyValuePair<string, double>(kv.Key, kv.Value[best]));
            list.Sort((p, q) => q.Value.CompareTo(p.Value)); return list;
        }
        /// <summary>A power's touch on the regions within its reach (unit direction, reach as an angle in radians), by strength.</summary>
        public void Nudge(PlanetRegions regions, double x, double y, double z, double reachRad, double heatC, double rain, double ice)
        {
            double cr = System.Math.Cos(System.Math.Min(System.Math.PI, System.Math.Max(reachRad, 0.05)));
            for (int i = 0; i < HeatNudgeC.Length; i++)
            {
                double rx, ry, rz; regions.RegionCentre(i, out rx, out ry, out rz); double c = rx * x + ry * y + rz * z; if (c < cr) continue;
                double w = (c - cr) / System.Math.Max(1e-6, 1 - cr);                    // (strongest at its middle)
                HeatNudgeC[i] += heatC * w; RainNudge[i] = System.Math.Max(-0.95, RainNudge[i] + rain * w); IceNudge[i] = System.Math.Min(1, IceNudge[i] + ice * w);
            }
        }
        public PlanetWeather(int regions, double tideM) { Soup = new double[regions]; Flood = new double[regions]; Fog = new double[regions]; Fertile = new double[regions]; Minerals = new double[regions]; Salt = new double[regions]; HeatNudgeC = new double[regions]; RainNudge = new double[regions]; IceNudge = new double[regions]; TempC = new double[regions]; Rain = new double[regions]; Ice = new double[regions]; Upwelling = new double[regions]; TideM = tideM; }

        /// <summary>Works out every region's weather at the planet's age. <paramref name="seasonPhase"/>: 0 to 1 through the year,
        /// or a negative number when time runs too fast for seasons to show.</summary>
        public void Update(PlanetRegions life, PlanetAir air, double age, bool hasWater, double seasonPhase)
        {
            double tw = 2 * Math.PI;
            IceAgeK = 2.5 * Universe.Core.DetMath.Sin(tw * age / 100000) + 1.2 * Universe.Core.DetMath.Sin(tw * age / 41000) + 0.8 * Universe.Core.DetMath.Sin(tw * age / 23000);
            double tg = air.TempK - 273.15 + IceAgeK;
            double wetAir = hasWater && !air.Snowball && !air.Runaway ? Math.Max(0.1, Universe.Core.DetMath.Exp((tg - 15) / 15)) : 0;   // warmer air holds more water
            int n = TempC.Length, iced = 0, hurricaneRegions = 0;
            // the powers' touches fade back over the world's own years (half in 50)
            if (!double.IsNaN(_nudgeAge) && age > _nudgeAge) { double k = Universe.Core.DetMath.Exp(-(age - _nudgeAge) * 0.693 / 50); for (int i = 0; i < n; i++) { HeatNudgeC[i] *= k; RainNudge[i] *= k; IceNudge[i] *= k; } SeaNudgeM *= k; double kq = Universe.Core.DetMath.Exp(-(age - _nudgeAge) * 0.693 / 0.25); for (int i = 0; i < n; i++) { Flood[i] *= kq; Fog[i] *= kq; } double ks = Universe.Core.DetMath.Exp(-(age - _nudgeAge) * 0.693 / 500); for (int i = 0; i < n; i++) Soup[i] *= ks; Radiation *= Universe.Core.DetMath.Exp(-(age - _nudgeAge) * 0.693 / 10); }   // (a flood and a fog gone in about a year: a quarter-year half-life)
            if (!double.IsNaN(_nudgeAge) && age > _nudgeAge) React(age - _nudgeAge, air, hasWater); Fission(age, age - _nudgeAge, hasWater, air);   // (the laid elements combining: content/chemistry.unt)
            if (!double.IsNaN(_nudgeAge) && age > _nudgeAge)
                foreach (var kv in Laid) { double hl; if (!HalfLifeYears.TryGetValue(kv.Key, out hl) || hl <= 0) continue; double k = Universe.Core.DetMath.Exp(-(age - _nudgeAge) * 0.693 / hl); for (int i = 0; i < kv.Value.Length; i++) kv.Value[i] *= k; }   // (a radioactive element laid decays by its half-life)
            _nudgeAge = age;
            for (int i = 0; i < n; i++)
            {
                double y = life.RegionY(i), lat = Universe.Core.DetMath.Asin(Math.Min(1, Math.Abs(y)));
                double season = seasonPhase >= 0 ? TiltDeg / 90 * 25 * y * Universe.Core.DetMath.Cos(tw * seasonPhase) : 0;   // summer in one half while it is winter in the other
                TempC[i] = tg + 40 * (life.RegionWarmth(i) - 0.62) + season + HeatNudgeC[i];
                Rain[i] = Math.Max(0.05, Math.Min(1.6, (0.6 + 0.9 * Universe.Core.DetMath.Cos(lat * 6)) * wetAir)) * (1 + RainNudge[i]);
                {
                    // mountains change the rain: air pushed up a range drops its rain on the side the wind comes from, and the far side lies in its
                    // rain shadow, dry (the Andes, the Himalaya): by how much higher the land upwind stands than here (km)
                    int up = life.Upwind(i);
                    if (up >= 0)
                    {
                        double rise = life.Land[i] - life.Land[up];
                        if (rise > 0.3) Rain[i] *= 1 + Math.Min(0.6, rise * 0.4);                          // the windward slope
                        else if (rise < -0.3) Rain[i] *= Math.Max(0.25, Universe.Core.DetMath.Exp(rise * 0.7));   // the lee: its rain shadow
                    }
                }
                Ice[i] = air.Snowball ? 1 : Math.Max(IceNudge[i], Math.Max(0, Math.Min(1, (-TempC[i] - 2) / 10)));
                if (Ice[i] > 0.5) iced++;
                if (life.RegionSea(i) > 0.6 && TempC[i] > 26.5 && lat > 0.087 && lat < 0.35) hurricaneRegions++;
            }
            // ocean currents carry heat from the warm middle toward the poles: seas swing less than the world around them,
            // and the coasts beside them are milder than the inland
            if (hasWater && !air.Snowball)
            {
                var sea = new double[n]; Array.Copy(TempC, sea, n);
                for (int i = 0; i < n; i++)
                {
                    if (life.RegionSea(i) > 0.6) { TempC[i] = TempC[i] * 0.7 + tg * 0.3; continue; }
                    double near = 0; int ns = 0; foreach (int j in life.Neighbours(i)) if (life.RegionSea(j) > 0.6) { near += sea[j] * 0.7 + tg * 0.3; ns++; }
                    if (ns > 0) TempC[i] = TempC[i] * 0.75 + near / ns * 0.25;
                }
            }
            // upwelling: where currents push surface water away from a coast, 15 to 35 degrees out and along the equator,
            // cold deep water full of nutrients rises; tides stir the shallows too
            for (int i = 0; i < n; i++)
            {
                Upwelling[i] = 0;
                if (!hasWater || life.RegionSea(i) <= 0.6) continue;
                double lat = Universe.Core.DetMath.Asin(Math.Min(1, Math.Abs(life.RegionY(i)))) * 57.3;
                bool coast = false; foreach (int j in life.Neighbours(i)) if (life.RegionSea(j) < 0.6) coast = true;
                if (coast && lat > 15 && lat < 35) Upwelling[i] += 0.3;
                if (lat < 5) Upwelling[i] += 0.15;
                if (coast) Upwelling[i] += Math.Min(0.1, TideM * 0.05);
                Upwelling[i] = Math.Min(0.4, Upwelling[i]);
                if (Ice[i] > 0) Ice[i] = Math.Max(0, Math.Min(1, (-TempC[i] - 2) / 10));
            }
            IceShare = 0; for (int i = 0; i < n; i++) if (Ice[i] > 0.5) IceShare++;
            IceShare /= n;
            SeaLevelM = hasWater ? -130 * Math.Max(0, Math.Min(1, (IceShare - 0.06) / 0.3)) + SeaNudgeM : 0;
            HurricanesPerYear = hurricaneRegions * 8;
            bool glacial = IceShare > 0.16;
            Events = glacial && !_wasGlacial ? "an ice age: the ice caps are spreading and the seas are falling" : !glacial && _wasGlacial ? "the ice age is ending: the ice is melting back and the seas are rising" : "";
            _wasGlacial = glacial;
        }

        public string Describe()
        {
            return "ice covers " + (IceShare * 100).ToString("0") + "%" + (SeaLevelM < -1 ? ", seas " + (-SeaLevelM).ToString("0") + " m lower" : "") +
                   ", tides " + TideM.ToString("0.0") + " m" +
                   (HurricanesPerYear > 0 ? ", about " + HurricanesPerYear.ToString("0") + " hurricanes a year" : "") +
                   (IceAgeK < -2 ? " (orbit cooling)" : IceAgeK > 2 ? " (orbit warming)" : "");
        }
        // ── saved (WTHR): everything that changes as it runs; what the seed makes again is not kept ──
        public Universe.Core.Chunk Save()
        {
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms);
            o.Write(IceShare); o.Write(HurricanesPerYear); o.Write(TiltDeg); o.Write(Events ?? ""); o.Write(_wasGlacial);
            o.Write(HeatNudgeC.Length); for (int i = 0; i < HeatNudgeC.Length; i++) { o.Write(HeatNudgeC[i]); o.Write(RainNudge[i]); o.Write(IceNudge[i]); } o.Write(SeaNudgeM);   // (version 2: the powers' touches)
            for (int i = 0; i < Flood.Length; i++) { o.Write(Flood[i]); o.Write(Fog[i]); o.Write(Fertile[i]); o.Write(Minerals[i]); o.Write(Salt[i]); }   // (version 3: flood, fog and the ground's makeup)
            for (int i = 0; i < Soup.Length; i++) o.Write(Soup[i]);   // (version 4: the sea's soup)
            o.Write(Radiation);   // (version 5: radiation)
            o.Write(Laid.Count); foreach (var kv in Laid) { o.Write(kv.Key); for (int i = 0; i < Flood.Length; i++) o.Write(i < kv.Value.Length ? kv.Value[i] : 0); }   // (version 6: the elements laid)
            o.Write(Mined != null); if (Mined != null) for (int i = 0; i < Flood.Length; i++) o.Write(i < Mined.Length ? Mined[i] : 0);   // (version 7: the deposits worked out)
            o.Write(Formed.Count); foreach (var kv in Formed) { o.Write(kv.Key); for (int i = 0; i < Flood.Length; i++) o.Write(i < kv.Value.Length ? kv.Value[i] : 0); }   // (version 8: the compounds formed)
            o.Write(_reactorEver);   // (version 9: a natural reactor has run here, so planet.reactor is said once only, across saves)
            o.Flush(); return new Universe.Core.Chunk { Name = "WTHR", Version = 9, Data = ms.ToArray() };
        }
        public void Load(Universe.Core.Chunk c)
        {
            if (c.Name != "WTHR" || c.Version > 9) throw new System.IO.InvalidDataException("not a weather chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data));
            IceShare = r.ReadDouble(); HurricanesPerYear = r.ReadDouble(); TiltDeg = r.ReadDouble(); Events = r.ReadString(); _wasGlacial = r.ReadBoolean();
            if (c.Version >= 2) { int n = r.ReadInt32(); for (int i = 0; i < n; i++) { double h = r.ReadDouble(), ra = r.ReadDouble(), ic = r.ReadDouble(); if (i < HeatNudgeC.Length) { HeatNudgeC[i] = h; RainNudge[i] = ra; IceNudge[i] = ic; } } SeaNudgeM = r.ReadDouble(); }
            if (c.Version >= 3) for (int i = 0; i < Flood.Length; i++) { Flood[i] = r.ReadDouble(); Fog[i] = r.ReadDouble(); Fertile[i] = r.ReadDouble(); Minerals[i] = r.ReadDouble(); Salt[i] = r.ReadDouble(); }
            if (c.Version >= 4) for (int i = 0; i < Soup.Length; i++) Soup[i] = r.ReadDouble();
            if (c.Version >= 5) Radiation = r.ReadDouble();
            Laid.Clear();
            Mined = null;
            if (c.Version >= 6) { int ne = r.ReadInt32(); for (int e = 0; e < ne; e++) { string sym = r.ReadString(); var a = new double[Flood.Length]; for (int i = 0; i < Flood.Length; i++) a[i] = r.ReadDouble(); Laid[sym] = a; } }
            if (c.Version >= 7 && r.ReadBoolean()) { Mined = new double[Flood.Length]; for (int i = 0; i < Flood.Length; i++) Mined[i] = r.ReadDouble(); }
            Formed.Clear();
            if (c.Version >= 8) { int nf = r.ReadInt32(); for (int e = 0; e < nf; e++) { string id = r.ReadString(); var a = new double[Flood.Length]; for (int i = 0; i < Flood.Length; i++) a[i] = r.ReadDouble(); Formed[id] = a; } }
            _reactorEver = c.Version >= 9 && r.ReadBoolean();
        }
    }
}
