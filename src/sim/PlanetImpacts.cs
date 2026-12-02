// Universe · simulation · rocks from space hitting the planet, on its own clock: the 10 impact sizes of the space page.
// How often each size hits follows real counts for Earth today (a house-size rock about every 60 years, a 50 m one about
// every 1,000, a 1 km one about every 500,000, a 10 km one about every 100 million), many times more often while the young
// system is still full of leftover rock (the heavy bombardment), falling away over its first billion years.
// What each does to life follows the table: from nothing, through flattening a region, to a mass extinction.
using System;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class PlanetImpacts
    {
        public static readonly string[] Sizes = { "dust", "pebble", "boulder", "house-size rock", "stadium-size rock", "city-killer", "country-killer", "extinction-size rock", "world-breaker", "planet collision" };
        // years between hits on an Earth-sized world today (0: never by nature after the planet forms)
        private static readonly double[] Every = { 0, 0, 1, 60, 1000, 20000, 5e5, 1e8, 0, 0 };
        public int Biggest = -1;                 // the biggest size that has hit so far
        public int Total;                        // hits of size 5 (stadium) and up
        public string Last = "";
        /// <summary>How many carbon-rich meteorites have fallen (carbonaceous chondrites: water and organic carbon, the chemistry of life brought from space).</summary>
        public int CarbonHits;
        /// <summary>The changed ground as the save holds it: the ground's change fields as their wavelet terms (PlanetTerrain.ChangeTerms:
        /// mountain scale and the craters' and shapings' depths over the six cube faces), and how many of the edits they were baked from;
        /// null: never baked. The edits themselves stay as they were made (Craters); the ground is rebuilt from these terms when it opens.</summary>
        public Universe.Core.Wavelet97.Field[] Terms; public int TermsEdits = -1;
        // a meteorite's kind follows the asteroid it broke from (S-type stony, C-type carbon-rich, M-type metal), in the shares that fall
        // on Earth: about nine in ten stony (ordinary chondrites and achondrites), about one in twenty-five carbon-rich, about one in twenty iron
        private static string MeteoriteKind(double u) { return u < 0.04 ? "carbon" : u < 0.09 ? "iron" : u < 0.10 ? "stony-iron" : "stony"; }
        public double DarkYearsLeft;
        /// <summary>Craters left on the ground (direction and radius in km), newest last; the oldest wear away first.</summary>
        public readonly System.Collections.Generic.List<double[]> Craters = new System.Collections.Generic.List<double[]>();
        // crater radius in km by size (about ten to twenty times the rock): from a 150 m rock up to a 100 km one
        private static readonly double[] CraterKm = { 0, 0, 0, 0, 0, 1.5, 8, 90, 600, 0 };             // dust and soot dimming the star after a great impact
        private readonly Rng _rng;
        private double _age = -1;

        public PlanetImpacts(ulong seed) { _rng = new Rng(seed ^ 0x1A9AC7UL); }
        /// <summary>Changes whenever its marks on the ground change (a crater, a shaping): the ground is made again.</summary>
        public int Version;
        /// <summary>The ground shaped at a spot (a power cast there): its unit direction, its reach (km), its kind (1 raised, 2 lowered, 3 a
        /// cone with its crater, 4 a pit) and its height (km). Kept with the craters, saved with them, so it lasts.</summary>
        public void Shape(double x, double y, double z, double radiusKm, int kind, double heightKm)
        {
            double l = System.Math.Sqrt(x * x + y * y + z * z); if (l <= 0 || radiusKm <= 0) return;
            Craters.Add(new double[] { x / l, y / l, z / l, radiusKm, kind, heightKm }); Version++;
            if (Craters.Count > 200) Craters.RemoveAt(0);                                // (the oldest worn away first)
        }

        /// <summary>How many times more rock is flying about than today: high while the system is young.</summary>
        public static double Bombardment(double age) { return 1 + 300 * Universe.Core.DetMath.Exp(-age / 1.5e8); }

        public void Advance(PlanetCore core, IWorldLife life)
        {
            if (_age < 0) { _age = core.Age; return; }
            double years = core.Age - _age; _age = core.Age;
            if (years <= 0) return;
            DarkYearsLeft = Math.Max(0, DarkYearsLeft - years);
            double flux = Bombardment(core.Age) * core.Size * core.Size;          // bigger worlds are bigger targets
            // every size gets its own count of hits for the years that passed; each hit does its harm (the small ones are
            // counted, but their harm is felt once per step, as they are spread over the whole world and time)
            int biggest = -1;
            for (int sz = Every.Length - 1; sz >= 4; sz--)
            {
                double every = Every[sz];
                if (sz == 8) every = 5e7 * Bombardment(0) / Bombardment(core.Age);          // world-breakers: only in the heavy bombardment
                if (every <= 0) continue;
                int k = Hits(years * flux / every);
                if (k == 0) continue;
                Total += k; if (biggest < 0) biggest = sz;
                for (int h = 0; h < (sz >= 6 ? Math.Min(k, 5) : 1); h++) Harm(sz, life);
            }
            if (biggest < 0) return;
            Biggest = Math.Max(Biggest, biggest);
            Last = "a " + Sizes[biggest] + " hit the planet: " + Effect(biggest);
        }

        /// <summary>A rock or comet hitting at a chosen spot (a power cast there: meteor, comet): its crater there, sized by the rock
        /// (about twenty times its width), and its dust and harm to life as any hit of its size.</summary>
        /// <summary>The impacts' clock (years): the year each crater was made is kept with it (its fifth number), for wearing it away.</summary>
        public double Age { get { return _age; } }
        public void StrikeAt(double x, double y, double z, double km, double kms, IWorldLife life)
        {
            double l = Math.Sqrt(x * x + y * y + z * z); if (l <= 0) return;
            Hit(km, kms, life);
            double crater = Math.Max(0.5, km * 20);
            Craters.Add(new double[] { x / l, y / l, z / l, crater, _age }); if (Craters.Count > 200) Craters.RemoveAt(0); Version++;
        }
        /// <summary>A real rock hitting (one of the system's own small bodies, sim/SmallBodySims.cs): its size class from its width (a
        /// kilometre a country-killer, ten an extinction-size rock, five hundred a world-breaker), its crater, its dark and its harm to life
        /// as any hit of that size; where on the world, from the rock's own seed.</summary>
        public void Hit(double km, double kms, IWorldLife life)
        {
            Version++;
            int sz = km >= 500 ? 8 : km >= 10 ? 7 : km >= 1 ? 6 : km >= 0.15 ? 5 : km >= 0.05 ? 4 : 3;
            if (sz >= 4) Total++;
            Harm(sz, life); Biggest = Math.Max(Biggest, sz);
            string mk = MeteoriteKind(Universe.Core.DetMath.Hash01((ulong)Version * 0x9E3779B97F4A7C15UL, 0x4D45UL)); if (mk == "carbon") CarbonHits++;
            Last = ("aeiou".IndexOf(Sizes[sz][0]) >= 0 ? "an " : "a ") + Sizes[sz] + " (" + km.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " km, " + kms.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " km/s) hit the planet: " + Effect(sz);
            Last += mk == "carbon" ? "; a carbon-rich one, bringing water and organic carbon" : mk == "iron" ? "; an iron one, from a broken asteroid's core" : mk == "stony-iron" ? "; a stony-iron one" : "; a stony one";
        }

        // how many hits, given how many are expected (a Poisson count; large counts are close to the expected number)
        private int Hits(double expect)
        {
            if (expect > 50) return (int)Math.Min(int.MaxValue / 4, Math.Round(expect + Math.Sqrt(expect) * _rng.Gaussian()));
            double l = Universe.Core.DetMath.Exp(-expect), p = 1; int k = 0;
            do { k++; p *= _rng.NextDouble(); } while (p > l);
            return k - 1;
        }

        private void Harm(int size, IWorldLife life)
        {
            var d = new Vec3(_rng.Gaussian(), _rng.Gaussian(), _rng.Gaussian()).Normalized;
            if (CraterKm[size] > 0) { Craters.Add(new double[] { d.X, d.Y, d.Z, CraterKm[size], _age }); if (Craters.Count > 60) { int least = 0; for (int q = 1; q < Craters.Count; q++) if (Craters[q][3] < Craters[least][3]) least = q; Craters.RemoveAt(least); } }   /* the smallest wear away first */
            switch (size)
            {
                case 4: if (life != null) life.Disaster(d.X, d.Y, d.Z, 0.03); break;
                case 5: if (life != null) life.Disaster(d.X, d.Y, d.Z, 0.08); break;
                case 6: if (life != null) life.Disaster(d.X, d.Y, d.Z, 0.5); if (life != null) life.GlobalKill(0.05); DarkYearsLeft = Math.Max(DarkYearsLeft, 3); break;
                case 7: if (life != null) life.Disaster(d.X, d.Y, d.Z, 0.95); if (life != null) life.GlobalKill(0.75); DarkYearsLeft = Math.Max(DarkYearsLeft, 10); break;
                default: if (life != null) life.GlobalKill(0.98); DarkYearsLeft = Math.Max(DarkYearsLeft, 1000); break;
            }
        }

        private static string Effect(int size)
        {
            switch (size)
            {
                case 3: return "burst high in the air";
                case 4: return "flattened a forest's worth of land";
                case 5: return "wiped out life across a region";
                case 6: return "firestorms across a continent and a winter for the world";
                case 7: return "a global firestorm, years of dark, and a mass extinction";
                default: return "the oceans boiled and the crust melted; almost nothing survived";
            }
        }

        public string Describe() { return (Total == 0 ? "no big impacts yet" : Total.ToString("N0") + " impacts of stadium size or more, the biggest a " + Sizes[Biggest]) + (CarbonHits > 0 ? "; " + CarbonHits.ToString("N0") + " carbon-rich meteorites fallen, bringing water and organic carbon" : ""); }
        // ── saved (IMPC): everything that changes as it runs; what the seed makes again is not kept ──
        public Chunk Save()
        {
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms);
            o.Write(_age); o.Write(Biggest); o.Write(Total); o.Write(Last ?? ""); o.Write(DarkYearsLeft); foreach (var u in _rng.State) o.Write(u);
            o.Write(Craters.Count); foreach (var k in Craters) { o.Write(k.Length); foreach (var v in k) o.Write(v); }
            o.Write(CarbonHits);   // (version 2: the carbon-rich falls)
            o.Write(Terms != null); if (Terms != null) { o.Write(TermsEdits); o.Write(Terms.Length); foreach (var f in Terms) Universe.Core.Wavelet97.Write(o, f); }   // (version 3: the changed ground as its wavelet terms)
            o.Flush(); return new Chunk { Name = "IMPC", Version = 3, Data = ms.ToArray() };
        }
        public void Load(Chunk c)
        {
            if (c.Name != "IMPC" || c.Version > 3) throw new System.IO.InvalidDataException("not an impacts chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data));
            _age = r.ReadDouble(); Biggest = r.ReadInt32(); Total = r.ReadInt32(); Last = r.ReadString(); DarkYearsLeft = r.ReadDouble();
            _rng.SetState(new[] { r.ReadUInt64(), r.ReadUInt64(), r.ReadUInt64(), r.ReadUInt64() });
            Craters.Clear(); int n = r.ReadInt32(); for (int i = 0; i < n; i++) { var k = new double[r.ReadInt32()]; for (int j = 0; j < k.Length; j++) k[j] = r.ReadDouble(); Craters.Add(k); }
            CarbonHits = c.Version >= 2 ? r.ReadInt32() : 0;
            Terms = null; TermsEdits = -1;
            if (c.Version >= 3 && r.ReadBoolean()) { TermsEdits = r.ReadInt32(); var t = new Universe.Core.Wavelet97.Field[r.ReadInt32()]; for (int i = 0; i < t.Length; i++) t[i] = Universe.Core.Wavelet97.Read(r); Terms = t; }
        }
    }
}
