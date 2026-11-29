// Universe · simulation · the gas on the world's tick (S4): each open cloud a GasCloud under its Region frame, carried on each tick by
// the tick's years at its frame's rate (at most a few sub-steps a tick: at a fast time speed the gas is stepped coarser, never the
// frame slower). What the stars do makes gas: a supernova it hears opens a remnant (the blast spread over the kernel round the star,
// a Sedov-Taylor shell sweeping the gas round it), a white dwarf's birth opens a planetary nebula (the mass the star shed, blown out).
// And gas makes stars: a parcel denser than its Jeans density, with the dense gas round it, falls in on itself and is a star, taken out
// of the gas, burning in its own frame and catalogued so its death is heard, said as star.born. Deterministic; saved as GASS.
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class GasSims : ISavedSim
    {
        /// <summary>The most clouds open at once (more are not opened: the nearest gas is what is simulated).</summary>
        public const int MostClouds = 8;
        /// <summary>The most gas sub-steps a cloud takes in one world tick.</summary>
        public const int SubstepsATick = 8;
        /// <summary>The most a short-lived cloud (a remnant, a nebula) takes: a blast needs its steps, and it is gone in a few thousand years.</summary>
        public const int SubstepsATickShort = 256;
        private const double JoulesPerUnit = 1.9017e36;   // one Msun (pc/Myr)^2 in joules
        private const double KmS = 1.0227;                // pc a Myr in a km/s

        private sealed class Cloud { public ulong Frame; public string Kind; public bool SelfGravity; public long Born; public double E0, FadesAt; public GasCloud Gas; }
        private readonly SortedDictionary<ulong, Cloud> _clouds = new SortedDictionary<ulong, Cloud>();   // by frame id: the same order everywhere
        // what was heard at the end of a tick, acted on at the start of the next (a listener never changes the world as it hears)
        private sealed class Heard { public ulong Star; public string Kind; public double BirthMass, Remnant; }
        private readonly List<Heard> _heard = new List<Heard>();
        private readonly Dictionary<ulong, double> _remnantOf = new Dictionary<ulong, double>();   // (this tick's deaths: what each left)
        private readonly StarSims _stars;

        public GasSims(WorldState w, StarSims stars)
        {
            _stars = stars;
            w.Events.Hear("star.died", e =>
            {
                if (e.Args.Length < 3) return; ulong id = e.Args[0].Id; string how = e.Args[1].S ?? ""; double rem = e.Args[2].D;
                _remnantOf[id] = rem;
                if (how == "white dwarf") { var s = _stars != null ? _stars.Get(id) : null; if (s != null) _heard.Add(new Heard { Star = id, Kind = "nebula", BirthMass = s.BirthMass, Remnant = rem }); }
            });
            w.Events.Hear("supernova", e =>
            {
                if (e.Args.Length < 2) return; ulong id = e.Args[0].Id; double rem; if (!_remnantOf.TryGetValue(id, out rem)) rem = 1.4;
                _heard.Add(new Heard { Star = id, Kind = "remnant", BirthMass = e.Args[1].D, Remnant = rem });
            });
        }

        public int Count { get { return _clouds.Count; } }
        public GasCloud Get(ulong frame) { Cloud c; return _clouds.TryGetValue(frame, out c) ? c.Gas : null; }
        public IEnumerable<ulong> Frames { get { return _clouds.Keys; } }

        /// <summary>Opens a cloud of gas under a Region frame: a sphere of this mass (Msun) and radius (pc) at this temperature, its parcels
        /// placed from the seed; self-gravitating, so it can make stars (or not, for a nebula already blown out: then it expands at
        /// <paramref name="outKmS"/> at its edge). Its stars light it to <paramref name="litToK"/>; <paramref name="mu"/> its gas's mean
        /// weight (0.6 ionised). An open one is returned as it is; null if too many are open.</summary>
        public GasCloud OpenCloud(WorldState w, Frame region, double mass, double radiusPc, double tempK, int parcels, bool selfGravity = true, double litToK = 10, double mu = 1.27, double outKmS = 0)
        {
            if (region == null) return null; Cloud have; if (_clouds.TryGetValue(region.Id, out have)) return have.Gas;
            if (_clouds.Count >= MostClouds) return null;
            var g = Sphere(region.Id, Math.Max(64, Math.Min(3000, parcels)), mass, radiusPc, tempK, outKmS * KmS / Math.Max(1e-6, radiusPc));
            g.Mu = mu; g.HeatToK = litToK; g.Gravity = selfGravity && w.Laws.Gravity; g.Settle(radiusPc * DetMath.Cbrt(40.0 / g.N));
            _clouds[region.Id] = new Cloud { Frame = region.Id, Kind = "cloud", SelfGravity = selfGravity, E0 = g.Energy(), FadesAt = double.PositiveInfinity, Gas = g };
            return g;
        }
        /// <summary>Lets a cloud go (its region closed).</summary>
        public void Close(Frame region) { if (region != null) _clouds.Remove(region.Id); }

        // a sphere of n parcels of equal mass, placed evenly at random from the frame's id (the same on every machine)
        private static GasCloud Sphere(ulong id, int n, double mass, double r, double tempK, double vOut)
        {
            var g = new GasCloud(n); ulong k = 0; double u = g.UFromK(tempK);
            for (int i = 0; i < n; i++)
            {
                double x, y, z;
                do { x = 2 * DetMath.Hash01(id, k, 1) - 1; y = 2 * DetMath.Hash01(id, k, 2) - 1; z = 2 * DetMath.Hash01(id, k, 3) - 1; k++; } while (x * x + y * y + z * z > 1);
                g.X[i] = x * r; g.Y[i] = y * r; g.Z[i] = z * r; g.M[i] = mass / n; g.U[i] = u;
                g.Vx[i] = x * vOut; g.Vy[i] = y * vOut; g.Vz[i] = z * vOut;     // (outward, faster the further out: a free expansion)
            }
            return g;
        }

        // the frame a dead star's gas goes in: a Region inside the star's galaxy, where the star was (null: the star isn't open)
        private static Frame GasFrameFor(WorldState w, ulong star)
        {
            var sf = w.Get(star); if (sf == null || sf.Parent == null) return null;
            var gal = sf.Parent; while (gal != null && gal.Kind > FrameKind.Galaxy) gal = gal.Parent; if (gal == null) return null;
            var f = w.Open(gal, FrameKind.Region, (long)(DetMath.Hash(star, 0x6A5UL) >> 2));
            f.X = sf.X; f.Y = sf.Y; f.Z = sf.Z; f.Vx = sf.Vx; f.Vy = sf.Vy; f.Vz = sf.Vz;
            return f;
        }

        private void Act(WorldState w, long tick, Heard h)
        {
            if (_clouds.Count >= MostClouds) return;
            var f = GasFrameFor(w, h.Star); if (f == null || _clouds.ContainsKey(f.Id)) return;
            GasCloud g; Cloud c;
            if (h.Kind == "remnant")
            {
                // the gas round the star (one atom a cubic centimetre, 0.035 Msun a cubic parsec, 15 pc out) and the blast: the ejecta
                // and 10^44 J spread over the hundred parcels nearest the star, as a supernova's kernel takes it
                const double R = 15, Rho = 0.035; int n = 400;
                g = Sphere(f.Id, n, Rho * 4.18879 * R * R * R, R, 1e4, 0); g.Gravity = false; g.Cooling = false;   // (the blast's adiabatic phase: the Sedov-Taylor shell)
                var near = new List<int>(); for (int i = 0; i < n; i++) near.Add(i);
                near.Sort((a, b) => { int s = (g.X[a] * g.X[a] + g.Y[a] * g.Y[a] + g.Z[a] * g.Z[a]).CompareTo(g.X[b] * g.X[b] + g.Y[b] * g.Y[b] + g.Z[b] * g.Z[b]); return s != 0 ? s : a.CompareTo(b); });
                int kern = Math.Min(100, n); double ejecta = Math.Max(0, h.BirthMass - h.Remnant), mk = 0;
                for (int j = 0; j < kern; j++) { g.M[near[j]] += ejecta / kern; mk += g.M[near[j]]; }
                double e = 1e44 / JoulesPerUnit; for (int j = 0; j < kern; j++) g.U[near[j]] += e / mk;
                g.Settle(R * DetMath.Cbrt(40.0 / n));
                c = new Cloud { Frame = f.Id, Kind = "remnant", SelfGravity = false, E0 = g.Energy(), FadesAt = 0.05, Gas = g };   // (by 50,000 years the shell is past the gas held)
            }
            else
            {
                // the mass the star shed on its way to a white dwarf, blown out at 20 km/s, lit by the dwarf to 10,000 K (ionised)
                const double R = 0.1; int n = 200; double shed = Math.Max(0.05, h.BirthMass - h.Remnant);
                g = Sphere(f.Id, n, shed, R, 1e4, 20 * KmS / R); g.Mu = 0.6; g.HeatToK = 1e4; g.Gravity = false;
                g.Settle(R * DetMath.Cbrt(40.0 / n));
                c = new Cloud { Frame = f.Id, Kind = "nebula", SelfGravity = false, E0 = g.Energy(), FadesAt = 0.05, Gas = g };   // (a planetary nebula shines some tens of thousands of years)
            }
            _clouds[f.Id] = c;
            w.Events.Emit(tick, "gas.opened", WorldValue.OfId(f.Id), WorldValue.Of(c.Kind), WorldValue.OfId(h.Star));
        }

        /// <summary>One world tick: what was heard opens its gas, every cloud moves on by the tick's years at its frame's rate, the dense
        /// gas makes stars, and the gas that has spread past what is held fades.</summary>
        public void Tick(WorldState w, long tick, double years)
        {
            if (_heard.Count > 0) { var hs = _heard.ToArray(); _heard.Clear(); foreach (var h in hs) Act(w, tick, h); }
            _remnantOf.Clear();
            if (years <= 0 || _clouds.Count == 0) return;
            List<ulong> gone = null;
            foreach (var c in _clouds.Values)
            {
                var f = w.Get(c.Frame); if (f == null) { (gone = gone ?? new List<ulong>()).Add(c.Frame); continue; }
                double rate = f.Rate / 4294967296.0;
                c.Gas.Gravity = c.SelfGravity && w.Laws.Gravity; double myr = years * rate / 1e6;
                if (!double.IsInfinity(c.FadesAt) && c.Gas.T + myr > c.FadesAt && c.Gas.T == 0)
                {
                    // the whole of its life inside one tick (a fast time speed): it comes and goes between two looks, never stepped wrongly
                    w.Events.Emit(tick, "gas.faded", WorldValue.OfId(c.Frame), WorldValue.Of(c.Kind), WorldValue.Of(0.0));
                    (gone = gone ?? new List<ulong>()).Add(c.Frame); continue;
                }
                c.Gas.Advance(myr, double.IsInfinity(c.FadesAt) ? SubstepsATick : SubstepsATickShort);
                if (c.SelfGravity && c.Gas.Gravity) Births(w, tick, f, c);
                if (c.Gas.T >= c.FadesAt)
                {
                    double drift = c.E0 != 0 ? (c.Gas.Energy() - c.E0) / Math.Abs(c.E0) : 0;
                    w.Events.Emit(tick, "gas.faded", WorldValue.OfId(c.Frame), WorldValue.Of(c.Kind), WorldValue.Of(drift));
                    try { Universe.Program.WriteLog("gas " + c.Kind + " #" + c.Frame.ToString("X16") + " faded after " + c.Gas.Steps + " sub-steps, energy drift " + (drift * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%"); } catch { }
                    (gone = gone ?? new List<ulong>()).Add(c.Frame);
                }
            }
            if (gone != null) foreach (var id in gone) { _clouds.Remove(id); var f = w.Get(id); if (f != null) w.Close(f); }
        }

        // the stars a cloud makes: a parcel past its Jeans density, the gas within twice its size round it at least a Jeans mass and
        // falling in, is taken out of the gas and is a star of that mass (from 0.08 Msun, the least that burns, to 150)
        private void Births(WorldState w, long tick, Frame region, Cloud c)
        {
            var g = c.Gas; HashSet<int> taken = null;
            for (int i = 0; i < g.N; i++)
            {
                if (taken != null && taken.Contains(i)) continue;
                double t = g.TempK(i), mj = g.JeansMass(t, g.Rho[i]);
                if (mj > g.M[i] * 64) continue;                                       // (far from it: not worth looking round)
                // the gas nearest it first, until it holds a Jeans mass: that much falls in, the rest stays gas
                var round = g.Within(i, 2 * g.H[i]); int ii = i;
                round.Sort((a, b) => { if (a == ii) return b == ii ? 0 : -1; if (b == ii) return 1; double da = Dist2(g, ii, a), db = Dist2(g, ii, b); int s = da.CompareTo(db); return s != 0 ? s : a.CompareTo(b); });
                var near = new List<int>(); double m = 0, mx = 0, my = 0, mz = 0, inflow = 0;
                foreach (int j in round) { if (taken != null && taken.Contains(j)) continue; near.Add(j); m += g.M[j]; mx += g.M[j] * g.X[j]; my += g.M[j] * g.Y[j]; mz += g.M[j] * g.Z[j]; if (m >= mj && m >= 0.08) break; }
                if (m < mj || m < 0.08) continue;
                mx /= m; my /= m; mz /= m;
                foreach (int j in near) { double dx = g.X[j] - mx, dy = g.Y[j] - my, dz = g.Z[j] - mz; inflow += g.M[j] * (dx * g.Vx[j] + dy * g.Vy[j] + dz * g.Vz[j]); }
                if (inflow >= 0) continue;                                            // (not falling in: it may yet spread)
                taken = taken ?? new HashSet<int>(); foreach (int j in near) taken.Add(j);
                // a core this size breaks up as it falls into a cluster of stars, their masses as the Kroupa initial mass function
                // gives them (from the core's frame and its count, the same everywhere): each of a solar mass or more is named, burning in
                // its own frame and catalogued; the many smaller ones (they outlive any world) are counted
                double left = m; long small = 0; double smallMass = 0; int named = 0; ulong seed = DetMath.Hash(region.Id, (ulong)c.Born, 0x1AFUL); ulong d = 0;
                while (left >= 0.08)
                {
                    double s = Math.Min(left, Kroupa(DetMath.Hash01(seed, d++, 1), DetMath.Hash01(seed, d++, 2))); left -= s;
                    if (s < 1 || named >= 32) { small++; smallMass += s; continue; }
                    named++;
                    var sf = w.Open(region, FrameKind.System, c.Born++); sf.X = mx; sf.Y = my; sf.Z = mz;
                    if (_stars != null) { _stars.Open(w, sf, s, 0.02, -w.Years); _stars.Catalogue(w, sf, s, 0.02, -w.Years); }   // (born now: its age at the world's start is minus the world's time)
                    w.Events.Emit(tick, "star.born", WorldValue.OfId(region.Id), WorldValue.Of(s), WorldValue.OfId(sf.Id));
                }
                if (named == 0) c.Born++;                                             // (the next core draws afresh)
                if (small > 0) w.Events.Count(tick, "stars.born.small", small, WorldValue.OfId(region.Id));
            }
            if (taken != null) g.Remove(taken);
        }

        // the Kroupa initial mass function (dN/dm as m^-1.3 from 0.08 to 0.5 Msun, m^-2.3 from 0.5 to 150), drawn from two uniforms
        private static double Kroupa(double pick, double u)
        {
            double a, b, al; if (pick < 0.7607) { a = 0.08; b = 0.5; al = 1.3; } else { a = 0.5; b = 150; al = 2.3; }
            double e = 1 - al, lo = DetMath.Pow(a, e), hi = DetMath.Pow(b, e);
            return DetMath.Pow(lo + u * (hi - lo), 1 / e);
        }
        private static double Dist2(GasCloud g, int a, int b) { double dx = g.X[a] - g.X[b], dy = g.Y[a] - g.Y[b], dz = g.Z[a] - g.Z[b]; return dx * dx + dy * dy + dz * dz; }

        // ── saved with the world (GASS): what was heard and not yet acted on, and every open cloud as it moves ──
        public Chunk Save()
        {
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms);
            o.Write(_heard.Count); foreach (var h in _heard) { o.Write(h.Star); o.Write(h.Kind); o.Write(h.BirthMass); o.Write(h.Remnant); }
            o.Write(_clouds.Count); foreach (var c in _clouds.Values) { o.Write(c.Frame); o.Write(c.Kind); o.Write(c.SelfGravity); o.Write(c.Born); o.Write(c.E0); o.Write(c.FadesAt); c.Gas.Write(o); }
            o.Flush(); return new Chunk { Name = "GASS", Version = 1, Data = ms.ToArray() };
        }
        public void Load(Chunk c)
        {
            if (c.Name != "GASS" || c.Version > 1) throw new System.IO.InvalidDataException("not a gas chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data)); _heard.Clear(); _clouds.Clear(); _remnantOf.Clear();
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) _heard.Add(new Heard { Star = r.ReadUInt64(), Kind = r.ReadString(), BirthMass = r.ReadDouble(), Remnant = r.ReadDouble() });
            int m = r.ReadInt32(); for (int i = 0; i < m; i++) { var k = new Cloud { Frame = r.ReadUInt64(), Kind = r.ReadString(), SelfGravity = r.ReadBoolean(), Born = r.ReadInt64(), E0 = r.ReadDouble(), FadesAt = r.ReadDouble(), Gas = GasCloud.Read(r) }; _clouds[k.Frame] = k; }
        }
    }
}
