// Universe · gen · live generators for the deep zoom: galaxy structures (clusters, nebulas), the core's
// supermassive black hole, and full star systems. All built from the seed and the content files.
using System;
using System.Collections.Generic;
using Universe.Core;
using Universe.Render;

namespace Universe.Gen
{
    /// <summary>Distance units. One galaxy unit is 50,000 light-years (about a galaxy's radius).</summary>
    internal static class Units
    {
        public const double LightYearsPerUnit = 50000.0;
        public const double KmPerLightYear = 9.4607e12;
        public const double KmPerAu = 1.496e8;
        public const double AuPerLightYear = 63241.0;
        public static double Km(double km) { return km / KmPerLightYear / LightYearsPerUnit; }
        public static double Au(double au) { return Km(au * KmPerAu); }

        public static string Describe(double units)
        {
            double ly = units * LightYearsPerUnit;
            if (ly >= 1) return ly.ToString(ly >= 100 ? "N0" : "0.0") + " light-years";
            double au = ly * AuPerLightYear;
            if (au >= 0.01) return au.ToString(au >= 100 ? "N0" : "0.00") + " au";
            return (au * KmPerAu).ToString("N0") + " km";
        }
    }

    internal static class SpaceGen
    {
        // ── galaxy structures: globular clusters, open clusters, nebulas ──
        public static StarVertex[] Structures(string galaxyType, ulong seed, List<StarKind> kinds, out int clusterCount, out int nebulaCount)
        { return Structures(galaxyType, seed, kinds, out clusterCount, out nebulaCount, null); }

        /// <summary>The same, and each cluster and nebula as one feature (galaxy units: x, y, z, radius, kind: 0 globular cluster,
        /// 1 open cluster, 2 emission nebula, 3 reflection nebula), for picking.</summary>
        /// <summary>What a nebula is made of, by its kind and its own mix u (0 to 1): each part's name, its element (for its gas),
        /// its share, and the colour it shines or shows in. Emission: hydrogen glowing deep red (H-alpha), oxygen teal-green ([O III]),
        /// sulfur and nitrogen deeper reds; planetary: oxygen green-blue strongest, hydrogen and nitrogen red rims; supernova
        /// remnants: hydrogen with the star's own oxygen, sulfur, silicon and iron; dark clouds: molecular hydrogen, carbon monoxide,
        /// water ice, ammonia, methanol and ethanol (alcohols), formaldehyde, hydrogen cyanide, and dust; reflection: dust scattering blue.</summary>
        public sealed class Part { public int Zone; public uint Salt; public string Name, El; public double Share; public float R, G, B; public Part(string n, string e, double s, float r, float g, float b) { Name = n; El = e; Share = s; R = r; G = g; B = b; } }
        public static Part[] Composition(int kind, double u)
        {
            Part[] p;
            // a glowing nebula (emission, planetary, a supernova's remnant): its gas from every element by its cosmic abundance,
            // each ion in its own real lines (src/gen/NebulaGas.cs); the cold and the dusty kinds below
            if (kind == 3 && NebulaGas.Loaded) { var rf = NebulaGas.Reflection(u); if (rf != null) return rf; }
            if ((kind == 2 || kind == 4 || kind == 5) && NebulaGas.Loaded) { var g = NebulaGas.Parts(kind, u); if (g != null && g.Length > 0) { double s0 = 0; foreach (var q in g) s0 += q.Share; foreach (var q in g) q.Share /= s0; return g; } }
            switch (kind)
            {
                case 2: p = new[] { new Part("hydrogen (glowing red)", "H", 0.55 + 0.25 * (1 - u), 1f, 0.18f, 0.25f), new Part("oxygen (teal-green)", "O", 0.05 + 0.3 * u, 0.15f, 1f, 0.8f), new Part("sulfur (deep red)", "S", 0.02 + 0.06 * (1 - u), 0.75f, 0.08f, 0.1f), new Part("nitrogen (red)", "N", 0.03 + 0.07 * u, 1f, 0.3f, 0.3f), new Part("helium", "He", 0.09, 0.9f, 0.85f, 1f) }; break;
                case 3: p = new[] { new Part("dust: silicate and carbon grains (scattering blue)", "Si", 0.6, 0.35f, 0.5f, 1f), new Part("hydrogen", "H", 0.3, 0.5f, 0.55f, 0.9f), new Part("helium", "He", 0.1, 0.6f, 0.65f, 1f) }; break;
                case 4: p = new[] { new Part("oxygen (green-blue)", "O", 0.3 + 0.25 * u, 0.2f, 1f, 0.75f), new Part("hydrogen (red)", "H", 0.3, 1f, 0.2f, 0.3f), new Part("nitrogen (red rim)", "N", 0.08 + 0.15 * (1 - u), 1f, 0.35f, 0.3f), new Part("helium", "He", 0.12, 0.6f, 0.7f, 1f) }; break;
                case 5: p = new[] { new Part("hydrogen (red)", "H", 0.35, 1f, 0.25f, 0.3f), new Part("oxygen (teal)", "O", 0.2 + 0.2 * u, 0.2f, 0.9f, 0.85f), new Part("sulfur (deep red)", "S", 0.1, 0.8f, 0.1f, 0.15f), new Part("silicon", "Si", 0.08, 0.7f, 0.6f, 0.5f), new Part("iron", "Fe", 0.05 + 0.1 * (1 - u), 0.9f, 0.5f, 0.3f), new Part("neon", "Ne", 0.05, 1f, 0.45f, 0.2f) }; break;
                case 6: p = new[] { new Part("molecular hydrogen (H2)", "H", 0.7, 0.3f, 0.2f, 0.15f), new Part("carbon monoxide (CO)", "C", 0.08, 0.35f, 0.22f, 0.16f), new Part("water ice (H2O)", "O", 0.06, 0.4f, 0.4f, 0.45f), new Part("ammonia (NH3)", "N", 0.02, 0.35f, 0.3f, 0.25f),
                    new Part("methanol (CH3OH, an alcohol)", "C", 0.015 + 0.02 * u, 0.4f, 0.28f, 0.2f), new Part("ethanol (C2H5OH, an alcohol)", "C", 0.002 + 0.008 * u, 0.4f, 0.3f, 0.2f), new Part("formaldehyde (H2CO)", "O", 0.006, 0.35f, 0.25f, 0.2f), new Part("hydrogen cyanide (HCN)", "N", 0.004, 0.3f, 0.25f, 0.2f), new Part("vinyl alcohol and propanol (alcohols)", "C", 0.001 + 0.002 * u, 0.4f, 0.3f, 0.2f), new Part("ethyl formate (the raspberry ester)", "C", 0.0005 + 0.001 * u, 0.4f, 0.3f, 0.22f), new Part("dust grains", "Si", 0.1, 0.25f, 0.16f, 0.1f) }; break;
                default: p = new[] { new Part("hydrogen", "H", 0.9, 1f, 1f, 1f), new Part("helium", "He", 0.1, 1f, 1f, 1f) }; break;
            }
            double sum = 0; foreach (var q in p) sum += q.Share; foreach (var q in p) q.Share /= sum;
            return p;
        }
        // a nebula's colour: its parts' colours by their shares
        public static void Colour(int kind, double u, out float r, out float g, out float b)
        {
            var parts = (kind == 2 || kind == 4 || kind == 5) && NebulaGas.Loaded ? NebulaGas.Parts(kind, u, 16, false) : null; if (parts == null || parts.Length == 0) parts = Composition(kind, u);   // (no names: worked out for every nebula of a galaxy)
            double tot = 0; foreach (var q in parts) tot += q.Share; if (tot <= 0) tot = 1;
            r = g = b = 0; foreach (var q in parts) { q.Share /= tot; r += q.R * (float)q.Share; g += q.G * (float)q.Share; b += q.B * (float)q.Share; }
            float m = Math.Max(0.01f, Math.Max(r, Math.Max(g, b))); r /= m; g /= m; b /= m;
        }

        public static StarVertex[] Structures(string galaxyType, ulong seed, List<StarKind> kinds, out int clusterCount, out int nebulaCount, List<double[]> features)
        {
            // every kind of body a galaxy holds, in its real numbers for its kind (sampled, so the sky stays light), each a feature
            // (x, y, z, radius, kind): 0 globular cluster, 1 open cluster, 2 emission nebula, 3 reflection nebula, 4 planetary nebula,
            // 5 supernova remnant, 6 dark nebula (a cold cloud of dust and molecules). Real counts for a galaxy like ours: about 150
            // globular clusters, thousands of open clusters, nebulae and dark clouds, hundreds of planetary nebulae seen (thousands
            // there), a few hundred supernova remnants; a giant elliptical thousands of globulars, few young things, but planetary
            // nebulae and remnants from its old stars.
            var rng = new Rng(seed ^ 0xC1u);
            var list = new List<StarVertex>();
            // all from its kind's template (content/galaxies.unt), never its name: whether its young things lie on arms, whether
            // its bodies swarm in a ball or lie in a disc, how much it still makes stars, how much it holds, its old clusters
            bool spiral = GalaxyGen.Yes(galaxyType, "bodies-on-arms", false);
            bool elliptical = GalaxyGen.Word(galaxyType, "bodies-spread", "disc") == "ball";
            double young = GalaxyGen.Trait(galaxyType, "star-forming-rate", 0.2, seed);   // how much it is still making stars
            double size = GalaxyGen.Trait(galaxyType, "structure-size", 1, seed);
            // researched counts: the Milky Way about 150-180 globular clusters, a few tens of thousands of open clusters (about 10,000
            // known), about 10,000-30,000 planetary nebulae (about 3,500 known), about 1,000 supernova remnants (about 300 known);
            // a giant elliptical like M87 about 12,000-15,000 globular clusters
            int globulars = (int)(GalaxyGen.Trait(galaxyType, "globular-clusters", 160, seed) * (0.8 + 0.4 * rng.NextDouble()));
            int opens = (int)(3000 * young * size), emis = (int)(2000 * young * size), refl = (int)(500 * young * size), dark = (int)(3000 * young * size);
            int planetary = (int)(3000 * size), remnants = (int)((300 + 700 * young) * size);
            clusterCount = 0; nebulaCount = 0;
            Func<Vec3> disc = () =>
            {
                // in the disc: on the arms for a spiral, anywhere for the rest
                float rr = (float)Math.Pow(rng.NextDouble(), 0.7) * 0.85f + 0.1f;
                float ang = spiral ? rng.Int(2) * (float)Math.PI + (float)Math.Log(rr / 0.05f + 1) * 3.2f + rng.Gaussian() * 0.25f : (float)(rng.NextDouble() * Math.PI * 2);
                return new Vec3((float)Math.Cos(ang) * rr, rng.Gaussian() * (elliptical ? 0.3f : 0.01f), (float)Math.Sin(ang) * rr);
            };
            Func<Vec3> old = () => elliptical ? new Vec3(rng.Gaussian() * 0.35f, rng.Gaussian() * 0.3f, rng.Gaussian() * 0.35f) : disc();   // among the old stars
            float ly = (float)(1 / Units.LightYearsPerUnit);
            double mix = 0;                                                               // the next body's own mix (its make-up)
            Action<Vec3, float, int> add = (c, r, kind) => { if (features != null) features.Add(new double[] { c.X, c.Y, c.Z, r, kind, mix, list.Count }); };   // ([6]: where its points end in the list, each body's added just before it)
            for (int g = 0; g < globulars; g++)
            {
                // halo: tight balls of ancient stars
                var c = new Vec3(rng.Gaussian() * 0.5f, rng.Gaussian() * 0.35f, rng.Gaussian() * 0.5f); float r = 60 * ly;
                int pts = globulars > 3000 ? 6 : globulars > 300 ? 20 : 40;   // drawn lightly, so even thousands stay smooth
                for (int i = 0; i < pts; i++) list.Add(Star(c + new Vec3(rng.Gaussian(), rng.Gaussian(), rng.Gaussian()) * (r * (float)Math.Abs(rng.Gaussian()) * 0.6f), 0f, 1f, 0.75f, 0.45f, rng.Range(0.05f, 0.2f)));
                clusterCount++; add(c, r, 0);
            }
            for (int k = 0; k < opens; k++)
            {
                var c = disc(); float r = 15 * ly;
                for (int i = 0; i < 6; i++) list.Add(Star(c + new Vec3(rng.Gaussian(), rng.Gaussian() * 0.4f, rng.Gaussian()) * r, 0f, 0.7f, 0.8f, 1f, rng.Range(0.1f, 0.35f)));
                clusterCount++; add(c, r, 1);
            }
            for (int k = 0; k < emis + refl; k++)
            {
                // emission nebulae: hydrogen glowing red round hot young stars; reflection nebulae: dust lit blue
                bool emission = k < emis; var c = disc(); float r = rng.Range(40, 300) * ly;
                mix = rng.NextDouble(); float cr, cg, cb; Colour(emission ? 2 : 3, mix, out cr, out cg, out cb);   // its colours from what it is made of
                for (int i = 0; i < 8; i++)
                {
                    // each part of it glows in its own part's colour (oxygen's teal toward its middle, hydrogen's red throughout)
                    var parts = emission && NebulaGas.Loaded ? NebulaGas.Parts(2, mix, 16, false) : Composition(emission ? 2 : 3, mix); if (parts == null || parts.Length == 0) parts = Composition(emission ? 2 : 3, mix); /* (no names: a galaxy holds thousands) */ var pp = parts[(int)(rng.NextDouble() * parts.Length) % parts.Length];
                    float wr = (cr + pp.R) * 0.5f, wg = (cg + pp.G) * 0.5f, wb = (cb + pp.B) * 0.5f;
                    list.Add(Star(c + new Vec3(rng.Gaussian(), rng.Gaussian() * 0.5f, rng.Gaussian()) * r * (pp.El == "O" ? 0.6f : 1f), r * 2.5f, wr, wg, wb, 0.03f));
                }
                nebulaCount++; add(c, r * 1.5f, emission ? 2 : 3);
            }
            for (int k = 0; k < dark; k++)
            {
                // dark nebulae: cold clouds of dust and molecules, shown by the faint dusky glow at their edges (stars are born inside)
                var c = disc(); float r = rng.Range(5, 60) * ly;
                mix = rng.NextDouble(); float dr, dg, db; Colour(6, mix, out dr, out dg, out db);
                for (int i = 0; i < 3; i++) list.Add(Star(c + new Vec3(rng.Gaussian(), rng.Gaussian() * 0.4f, rng.Gaussian()) * r, r * 1.8f, dr * 0.4f, dg * 0.4f, db * 0.4f, 0.02f));
                nebulaCount++; add(c, r * 1.3f, 6);
            }
            for (int k = 0; k < planetary; k++)
            {
                // planetary nebulae: glowing shells a light-year or so across, puffed off by dying stars of about one solar mass (in every galaxy)
                var c = old(); float r = rng.Range(0.3f, 1.5f) * ly;
                mix = rng.NextDouble(); float pr, pg, pb; Colour(4, mix, out pr, out pg, out pb);
                for (int i = 0; i < 4; i++) { var d = new Vec3(rng.Gaussian(), rng.Gaussian(), rng.Gaussian()).Normalized; list.Add(Star(c + d * r, r * 0.8f, pr, pg, pb, 0.06f)); }
                nebulaCount++; add(c, r * 1.2f, 4);
            }
            for (int k = 0; k < remnants; k++)
            {
                // supernova remnants: expanding shells tens of light-years across, from stars that exploded
                var c = rng.NextDouble() < young / (young + 0.3) ? disc() : old(); float r = rng.Range(10, 80) * ly;
                mix = rng.NextDouble(); float sr, sg, sb; Colour(5, mix, out sr, out sg, out sb);
                for (int i = 0; i < 6; i++) { var d = new Vec3(rng.Gaussian(), rng.Gaussian(), rng.Gaussian()).Normalized; list.Add(Star(c + d * r, r * 0.5f, sr, sg, sb, 0.03f)); }
                nebulaCount++; add(c, r * 1.1f, 5);
            }
            return list.ToArray();
        }

        // ── the core's supermassive black hole ──
        public sealed class BlackHole
        {
            public double MassSol, HorizonUnits; public bool Active;
            public StarVertex[] Disk, Jets, Glow;
        }

        public static BlackHole CoreBlackHole(ContentLibrary content, ulong seed)
        {
            var rng = new Rng(seed ^ 0xB1ACu);
            double lo = 1e6, hi = 1e10;
            foreach (var e in content.OfKind("black-holes.unt", "blackhole"))
                if (e.Id == "supermassive") e.TryRange("mass-sol", out lo, out hi);
            double mass = Math.Exp(Math.Log(lo) + rng.NextDouble() * (Math.Log(Math.Min(hi, 1e9)) - Math.Log(lo)));
            Physics.Load(content); double rs = Units.Km(Physics.HorizonKm(mass));   // event horizon radius (2GM/c², content/physics.unt)
            var bh = new BlackHole { MassSol = mass, HorizonUnits = rs, Active = rng.NextDouble() < 0.5 };

            var disk = new List<StarVertex>();
            for (int i = 0; i < 9000; i++)
            {
                // accretion disk from just outside the photon sphere outward; hotter (whiter) toward the inside
                double r = rs * (2.6 + Math.Pow(rng.NextDouble(), 1.6) * 30);
                double a = rng.NextDouble() * Math.PI * 2;
                float heat = (float)Math.Max(0, 1 - (r / rs - 2.6) / 30);
                disk.Add(Star(new Vec3((float)(Math.Cos(a) * r), (float)(rng.Gaussian() * rs * 0.08), (float)(Math.Sin(a) * r)),
                    (float)(rs * 0.5), 1f, 0.45f + heat * 0.5f, 0.15f + heat * 0.8f, 0.05f + heat * 0.12f));
            }
            for (int i = 0; i < 1200; i++)
            {
                // photon ring: light bent all the way around the hole
                double a = rng.NextDouble() * Math.PI * 2, r = rs * 1.5;
                disk.Add(Star(new Vec3((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r * 0.9), (float)(rng.Gaussian() * rs * 0.05)), (float)(rs * 0.2), 1f, 0.9f, 0.7f, 0.18f));
            }
            bh.Disk = disk.ToArray();

            var jets = new List<StarVertex>();
            if (bh.Active)
                for (int i = 0; i < 5000; i++)
                {
                    // jets fired from the poles (content: jets, relativistic jet)
                    double h = rs * (3 + Math.Pow(rng.NextDouble(), 2.2) * 3000) * (rng.NextDouble() < 0.5 ? 1 : -1);
                    double w = Math.Abs(h) * 0.04 * Math.Abs(rng.Gaussian());
                    double a = rng.NextDouble() * Math.PI * 2;
                    jets.Add(Star(new Vec3((float)(Math.Cos(a) * w), (float)h, (float)(Math.Sin(a) * w)), (float)(Math.Abs(h) * 0.02 + rs * 0.3), 0.45f, 0.65f, 1f, 0.06f));
                }
            bh.Jets = jets.ToArray();

            var glow = new List<StarVertex>();
            for (int i = 0; i < 2500; i++)
            {
                // dense star crowd around the core, spread over the inner light-years
                Vec3 d = new Vec3(rng.Gaussian(), rng.Gaussian() * 0.7f, rng.Gaussian()).Normalized;
                double r = Units.Au(500) * Math.Pow(rng.NextDouble(), 2.5) * 4000;
                glow.Add(Star(d * (float)r, 0, 1f, 0.8f, 0.55f, rng.Range(0.1f, 0.5f)));
            }
            bh.Glow = glow.ToArray();
            return bh;
        }

        // ── a full star system ──
        public sealed class Body
        {
            public string Kind; public double OrbitUnits, RadiusUnits, Period, Phase; public float R, G, B;
            /// <summary>Its kind's template in content/terrain.unt (null for a moon), and whether it is a giant (no ground).</summary>
            public string Terrain; public bool Giant, Rings, Locked;   // Locked: one face always to its star (by its orbit: physics.unt tidal-lock)
            /// <summary>What it is made of, for its card; and how much the tour's director wants to visit it.</summary>
            public string[] MakeUp, MakeUpDry; public double Interest = 1; public double MassKg;   // its mass (kg) from its size and its kind's density (content/terrain.unt density-g-cc) public double MassKg;   // its mass (kg) from its size and its kind's density (content/terrain.unt density-g-cc) public double MassKg;   // its mass (kg) from its size and its kind's density (content/terrain.unt density-g-cc) public double MassKg;   // its mass (kg) from its size and its kind's density (content/terrain.unt density-g-cc) public double MassKg;   // its mass (kg) from its size and its kind's density (content/terrain.unt density-g-cc) public double MassKg;   // its mass (kg) from its size and its kind's density (content/terrain.unt density-g-cc)
            // its orbit's tilt to the system's plane and where it crosses it (radians): planets lie within a few degrees of one
            // plane (ours: Mercury 7, Pluto 17; around other stars mostly 1 to 3 degrees between planets, some far out of line);
            // close moons in their planet's plane, far captured ones at any tilt, even going round backwards
            public double Incl, Node;
            /// <summary>Its orbit's eccentricity (0 a circle) and where its closest point lies along it, from where it crosses the plane (radians).</summary>
            public double Ecc, Peri;
            /// <summary>How far its closest point turns round what it circles each orbit (radians): relativity's advance of the perihelion.</summary>
            public double PeriRate;
            /// <summary>Where on its orbit it is at angle <paramref name="ang"/> from where it crosses the plane, from what it circles.</summary>
            public void At(double ang, out double x, out double y, out double z)
            {
                // ang runs evenly with time (the mean anomaly): Kepler's equation gives where on its ellipse that puts it, fast
                // at its closest point, slow at its farthest; its distance from what it circles follows
                double e = Math.Min(0.95, Math.Max(0, Ecc)), M = ang % (2 * Math.PI), E = M + e * DetMath.Sin(M);
                for (int it = 0; it < 12; it++) { double dE = (E - e * DetMath.Sin(E) - M) / (1 - e * DetMath.Cos(E)); E -= dE; if (Math.Abs(dE) < 1e-12) break; }
                double nu = 2 * DetMath.Atan2(Math.Sqrt(1 + e) * DetMath.Sin(E / 2), Math.Sqrt(1 - e) * DetMath.Cos(E / 2)), r = OrbitUnits * (1 - e * DetMath.Cos(E)), u = nu + Peri + PeriRate * (ang - Phase) / (2 * Math.PI);   // (its closest point turning on, by relativity, with each orbit)
                double cu = DetMath.Cos(u), su = DetMath.Sin(u), cn = DetMath.Cos(Node), sn = DetMath.Sin(Node), ci = DetMath.Cos(Incl), si = DetMath.Sin(Incl);
                x = r * (cn * cu - sn * su * ci); y = r * su * si; z = r * (sn * cu + cn * su * ci);
            }
            public int Parent = -1; // index of the planet a moon circles
        }
        private static double Frac(double v) { return v - Math.Floor(v); }
        /// <summary>A moon's tidal heating (content/moons.unt moon-tides), as heat out through its surface (W per square metre): its planet
        /// flexes it on an oval orbit, P = 21/2 (k2/Q) G Mp^2 R^5 n e^2 / a^6 (k2/Q 0.015 for rock, 0.005 for ice; Io's 0.015 gives its 2.5
        /// W/m2). A neighbouring moon on a near whole-number period ratio (2:1, 3:2, 4:3, as Io, Europa and Ganymede) keeps its orbit pumped
        /// oval (at least 0.004) where it would otherwise round off. 0 for a planet.</summary>
        /// <summary>Where life could be (content/solar-systems.unt system-life-zone, content/moons.unt moon-life): most likely on a world with
        /// seas and air in its star's habitable zone; possible too in an ocean kept liquid under a moon's ice by its tides, on a moon with
        /// thick air, or in a warm world's deep ground; null where it could not (a giant's air, molten rock, airless dry rock).</summary>
        public static string LifeOdds(StarSystem sys, int i)
        {
            if (sys == null || i < 0 || i >= sys.Bodies.Count) return null;
            var b = sys.Bodies[i]; if (b.Giant) return null;
            var k = PlanetTerrain.TerrainKind(b.Terrain); if (!k.Solid || k.Molten) return null;
            var top = b.Parent >= 0 ? sys.Bodies[b.Parent] : b;
            double au = top.OrbitUnits / Units.Au(1), hz = sys.HabitableAu > 0 ? au / sys.HabitableAu : 9;
            bool inZone = hz > 0.75 && hz < 1.7, icy = (b.Terrain ?? "").Contains("ice") || (b.Terrain ?? "").Contains("snow");
            if (k.Water && k.AirKm > 20 && inZone) return "life: most likely here: seas and air in its star's habitable zone";
            if (b.Parent >= 0 && icy && k.Water && TidalFlux(sys, i) >= 0.01) return "life: possible in the ocean kept liquid under its ice by tides";
            if (b.Parent >= 0 && k.AirKm >= 60) return "life: possible under its thick air, as Titan's";
            if (k.Water && icy) return "life: possible in water under its ice, if its inside is warm enough";
            if (k.Water || (k.AirKm > 20 && hz > 0.5 && hz < 2.5)) return "life: possible but hard, outside the habitable zone";
            return null;
        }
        public static double TidalFlux(StarSystem sys, int i)
        {
            if (sys == null || i < 0 || i >= sys.Bodies.Count) return 0;
            var m = sys.Bodies[i]; if (m.Parent < 0 || m.Parent >= sys.Bodies.Count) return 0;
            var p = sys.Bodies[m.Parent];
            double e = Math.Max(0, Math.Min(0.5, m.Ecc));
            for (int j = 0; j < sys.Bodies.Count; j++)
            {
                var o = sys.Bodies[j]; if (j == i || o.Parent != m.Parent || o.Period <= 0 || m.Period <= 0) continue;
                double r = o.Period > m.Period ? o.Period / m.Period : m.Period / o.Period;
                foreach (var w in new[] { 2.0, 1.5, 4.0 / 3 }) if (Math.Abs(r - w) < 0.02 * w) e = Math.Max(e, 0.004);
            }
            if (e <= 0) return 0;
            double aM = m.OrbitUnits / Units.Km(1) * 1000, R = m.RadiusUnits / Units.Km(1) * 1000; if (aM <= 0 || R <= 0) return 0;
            const double G = 6.674e-11; double n = Math.Sqrt(G * (p.MassKg + m.MassKg) / (aM * aM * aM));
            bool icy = (m.Terrain ?? "").Contains("ice") || (m.Terrain ?? "").Contains("snow");
            double kq = icy ? 0.005 : 0.015;
            double P = 10.5 * kq * G * p.MassKg * p.MassKg * Math.Pow(R, 5) * n * e * e / Math.Pow(aM, 6);
            return P / (4 * Math.PI * R * R);
        }
        public sealed class StarSystem
        {
            public string StarName; /// <summary>Its star's own name (and its system's: the system of that name).</summary>
            public string Proper;
            public double StarRadius, Luminosity, FrostLineAu, HabitableAu, MassSol, TempK, RadiusSol;
            public double BeltInAu, BeltOutAu, KuiperInAu, KuiperOutAu, OortInAu, OortOutAu;   // the asteroid belt (0 if none), Kuiper belt and Oort cloud
            public float SR, SG, SB;
            public readonly List<Body> Bodies = new List<Body>();
            public StarVertex[] Static; // belts, Kuiper belt, Oort cloud, orbit lines
            public float[] StaticRate;  // each point's mean motion (radians a year) round the star, Kepler's rate for its orbit's size; 0 for the orbit lines
            public float[] StaticEl;    // each point's orbit, six to a point: semi-major axis (units), eccentricity, tilt, node, closest point, place at the clock's zero (radians); zeros for the orbit lines
            public string OortShape;    // "shell", "ring", or null where the system has no Oort cloud
            public int Planets;
            /// <summary>Gravity as a live force once the system is open (src/gen/SystemGravity.cs); made on first use.</summary>
            public SystemGravity Live;
            /// <summary>Its companion stars (a binary's second star, a triple's third): about a third of stars have one, about a tenth of
            /// those a third, on wide orbits (tens to a thousand AU, where the planets' orbits stay stable round the main star). Each:
            /// its kind words, mass (solar), distance (AU), period (years), colour.</summary>
            public readonly List<Companion> Companions = new List<Companion>();
            /// <summary>Whether its worlds lie in a resonant chain (whole-number period ratios), as TRAPPIST-1's.</summary>
            public bool Resonant;
            /// <summary>Its age in millions of years; a young system (under 50) still has the dusty disk its worlds form in (DiskOutAu out).</summary>
            public double AgeMyr; public double DiskOutAu;
            /// <summary>Its star's heavy elements against the Sun's, [Fe/H] in dex (0 the Sun's, -1 a tenth, +0.3 twice): stars make the
            /// heavy elements and give them back as they die, so the older the star, the fewer it was born with. HeavyShare: its share of
            /// everything heavier than helium (the Sun's 1.4%).</summary>
            public double FeH; public double HeavyShare { get { return 0.014 * Math.Pow(10, FeH); } }
        }
        public sealed class Companion { public string Kind; public double MassSol, Au, PeriodYears; public float R, G, B; }

        public static StarSystem System(ContentLibrary content, StarKind kind, ulong seed, string layout = null)
        {
            var rng = new Rng(seed);
            var sys = new StarSystem { Proper = Universe.Core.Names.Proper(seed), StarName = kind.Name, SR = kind.R, SG = kind.G, SB = kind.B };
            double massLo = 1, massHi = 1;
            foreach (var e in content.OfKind("stars.unt", "star"))
                if (e.Id == kind.Id) e.TryRange("mass-sol", out massLo, out massHi);
            double mass = Math.Max(0.08, massLo + rng.NextDouble() * (massHi - massLo));
            sys.Luminosity = Math.Pow(mass, 3.5); sys.MassSol = mass;
            // its real size, from content (giants and supergiants are far wider than their mass alone would make them)
            double rLo = -1, rHi = -1;
            foreach (var e in content.OfKind("stars.unt", "star")) if (e.Id == kind.Id) e.TryRange("radius-sol", out rLo, out rHi);
            double radiusSol = rLo > 0 ? rLo + rng.NextDouble() * (rHi - rLo) : Math.Pow(mass, 0.8);
            sys.StarRadius = Units.Km(696000 * radiusSol);
            // how bright it shines, from its size and surface temperature (one solar radius at 5772 K: one solar luminosity), when both are known
            double tLo = -1, tHi = -1;
            foreach (var e in content.OfKind("stars.unt", "star")) if (e.Id == kind.Id) e.TryRange("temp-k", out tLo, out tHi);
            if (tLo > 0 && rLo > 0) { double tk = tLo + rng.NextDouble() * (tHi - tLo); sys.Luminosity = radiusSol * radiusSol * Math.Pow(tk / 5772, 4); }
            sys.RadiusSol = radiusSol; sys.TempK = 5772 * Math.Pow(sys.Luminosity / (radiusSol * radiusSol), 0.25);   // its surface temperature, from its brightness and size
            double frostSun = ZoneAu(content, "frost-line", 2.7), hzSun = ZoneAu(content, "habitable", 1.0);
            double scale = Math.Sqrt(sys.Luminosity);
            sys.FrostLineAu = frostSun * scale; sys.HabitableAu = hzSun * scale;

            // its layout from the system kinds in content/solar-systems.unt (none named here): the usual one (usual) first,
            // then the kind asked for over it, each trait it gives taking the place of the usual one's; planets: how many,
            // first-orbit-au and first-orbit-spread: the first world's orbit, scales-with-star: moved out by the star's
            // brightness, spacing: each orbit over the one before; share-in-universe: how often a system is of that kind
            int count; double a, step; double lo, hi;
            Func<string, string, double, double, double[]> sysT = (id, key, l0, h0) => { foreach (var e in content.OfKind("solar-systems.unt", "system")) if (e.Id == id && e.TryRange(key, out lo, out hi)) return new[] { lo, hi }; return null; };
            Func<string, bool> scales = id => { foreach (var e in content.OfKind("solar-systems.unt", "system")) if (e.Id == id && e.Props.ContainsKey("scales-with-star")) return e.Get("scales-with-star", "yes") == "yes"; return true; };
            Action<string, bool> layoutOf = (id, first) =>
            {
                var pl = sysT(id, "planets", 0, 0); var fo = sysT(id, "first-orbit-au", 0, 0); var fs2 = sysT(id, "first-orbit-spread", 0, 0); var sp = sysT(id, "spacing", 0, 0);
                if (pl != null || first) count = (int)(pl != null ? pl[0] : 3) + rng.Int((int)(pl != null ? pl[1] - pl[0] : 7) + 1);
                if (fo != null || first) a = (fo != null ? fo[0] : 0.3) * (scales(id) ? scale : 1) * rng.Range((float)(fs2 != null ? fs2[0] : 0.6), (float)(fs2 != null ? fs2[1] : 1.4));
                if (sp != null || first) step = rng.Range((float)(sp != null ? sp[0] : 1.45), (float)(sp != null ? sp[1] : 1.9));
            };
            count = 0; a = 0; step = 1;
            layoutOf("usual", true);
            if (layout != null && layout != "usual") layoutOf(layout, false);
            var hj = sysT("hot-jupiter", "share-in-universe", 0, 0);
            bool hotJupiter = layout == "hot-jupiter" || (layout == null && rng.NextDouble() < (hj != null ? hj[0] : 0.1));
            // how far out of the system's plane its worlds lie: born in one flat disc they stay within a few degrees, but a
            // share of systems are stirred (a star passing close, a second star) and their worlds scattered tens of degrees
            // apart (content/solar-systems.unt tilt-spread, wild-tilt-share, wild-tilt; the stirred kind by its share, from the
            // seed itself so every other system stays as it was)
            var stirredShare = sysT("stirred", "share-in-universe", 0, 0);
            ulong sh = (seed ^ 0x5A17UL) * 0x9E3779B97F4A7C15UL; sh ^= sh >> 29;
            bool stirred = layout == "stirred" || (layout == null && stirredShare != null && (sh >> 11) * (1.0 / 9007199254740992.0) < stirredShare[0]);
            string tiltKind = stirred ? "stirred" : (layout ?? "usual");
            double[] ts = sysT(tiltKind, "tilt-spread", 0, 0) ?? sysT("usual", "tilt-spread", 0, 0), ws = sysT(tiltKind, "wild-tilt-share", 0, 0) ?? sysT("usual", "wild-tilt-share", 0, 0), wt = sysT(tiltKind, "wild-tilt", 0, 0) ?? sysT("usual", "wild-tilt", 0, 0);
            double tiltSpread = ts != null ? ts[0] : 1.5, wildShare = ws != null ? ws[0] : 0.06, wildLo = wt != null ? wt[0] : 8, wildHi = wt != null ? wt[1] : 33;
            double lastRocky = 0, firstGiant = 0, outer = 0;
            bool resonant = sys.Resonant = layout == "resonant" || (layout == null && DetMath.Hash01(seed, 0x2E50AUL) < 0.14);
            for (int i = 0; i < count; i++, a *= step)
            {
                // a resonant chain (about one system in seven, as TRAPPIST-1 and Kepler-223): its worlds migrated in together through their
                // young disk and locked into whole-number period ratios, each next one's period 3/2, 4/3 or 5/3 of the last (from the seed
                // itself, so every other system stays as it was)
                if (resonant) { var ratios = new[] { 1.5, 4.0 / 3, 5.0 / 3 }; step = Math.Pow(ratios[(int)(DetMath.Hash01(seed, (ulong)i + 0x2E50UL) * 2.999)], 2.0 / 3); }
                var b = new Body { OrbitUnits = Units.Au(a), Phase = rng.NextDouble() * Math.PI * 2, Period = Math.Sqrt(a * a * a / mass) };
                bool giant = a > sys.FrostLineAu || (hotJupiter && i == 0);
                // which kind of world forms here: every kind in content/terrain.unt whose rules fit this orbit (where it lies
                // against the habitable zone and the frost line, how bright its star is), one chosen by their weights; its
                // size, moons, colour and make-up from its template
                var k = WorldKind(content, giant ? (hotJupiter && i == 0 ? "hot-jupiter" : "giant") : "rocky", a / sys.HabitableAu, a / sys.FrostLineAu, sys.Luminosity, rng);
                b.Terrain = k.Id; b.Giant = giant; b.Kind = k.Label; b.MakeUp = k.MakeUp; b.MakeUpDry = k.MakeUpDry; b.Interest = k.Interest;
                b.RadiusUnits = Units.Km(k.SpreadLo != k.SpreadHi ? k.SizeKm * rng.Range((float)k.SpreadLo, (float)k.SpreadHi) : k.SizeKm * k.SpreadLo);
                b.R = k.Dot[0]; b.G = k.Dot[1]; b.B = k.Dot[2]; b.MassKg = MassOf(b.RadiusUnits, k.Density);
                // a hypothetical kind now and then (content/planets.unt planet-hypothetical: about one rocky world in fifty, each marked so): carbon,
                // coreless, helium, a hycean world near the habitable zone, a chthonian core close in; its make-up said from the content, its
                // ground drawn as its kind's (from its own place, so the rest of the system stays as it was)
                if (!giant)
                {
                    double hu = DetMath.Hash01(seed ^ ((ulong)(i + 1) * 0xA24BAED4963EE407UL), 0x4859UL);
                    if (hu < 0.02)
                    {
                        var opts = new List<string> { "carbon", "coreless", "helium" };
                        if (a / sys.HabitableAu > 0.7 && a / sys.HabitableAu < 2.5) opts.Add("hycean");
                        if (a < 0.1) opts.Add("chthonian");
                        string pid = opts[(int)(hu / 0.02 * opts.Count) % opts.Count];
                        foreach (var e in content.OfKind("planets.unt", "planet"))
                            if (e.Id == pid && e.Get("real", "yes") == "hypothetical") { b.Kind = e.Name + " (hypothetical)"; b.MakeUp = new[] { e.Get("says", "") }; b.MakeUpDry = b.MakeUp; b.Interest *= 1.5; string lookId = pid == "carbon" ? "carbon-world" : pid == "hycean" ? "ocean" : pid == "chthonian" ? "lava" : null;   // (a hycean world all sea; a chthonian core baked bare beside its star)
                                if (lookId != null) { var ck = WorldKind(content, null, 0, 0, 0, null, lookId); if (ck.Id == lookId && ck.Dot != null) { b.Terrain = ck.Id; b.R = ck.Dot[0]; b.G = ck.Dot[1]; b.B = ck.Dot[2]; b.MassKg = MassOf(b.RadiusUnits, ck.Density); } } break; }
                    }
                }
                b.Locked = a < LockAu(content) * Math.Pow(mass, 1 / 3.0);                      // close enough to its star to be tidally locked: its day is its year
                // rings by its template's chance (rings-chance), from its own place, so the seed's other worlds stay as they were
                { ulong rh = (seed ^ (ulong)(i + 1) * 0x9E3779B97F4A7C15UL) * 0xBF58476D1CE4E5B9UL; rh ^= rh >> 31; b.Rings = (rh >> 11) * (1.0 / 9007199254740992.0) < k.RingChance; }
                if (giant) { if (firstGiant == 0) firstGiant = a; } else lastRocky = a;
                sys.Bodies.Add(b); outer = a;
                int planetIndex = sys.Bodies.Count - 1;
                var mk = WorldKind(content, null, 0, 0, 0, null, b.Terrain); int moons = mk.MoonsLo + rng.Int(mk.MoonsHi - mk.MoonsLo + 1);
                for (int m = 0; m < moons; m++)
                {
                    var mo = new Body
                    {
                        Parent = planetIndex, OrbitUnits = b.RadiusUnits * rng.Range(3f, 40f),
                        RadiusUnits = b.RadiusUnits * rng.Range(0.03f, 0.12f), Phase = rng.NextDouble() * Math.PI * 2
                    };
                    // a moon is a world too: its kind from the same templates as the planets (moon-weight), by where its planet
                    // circles the star; most airless rock or ice, now and then an ocean, a lava world or one with air (chosen from
                    // its own place, so the system's other worlds stay as they were)
                    var mr = new Rng(seed ^ ((ulong)(planetIndex + 1) * 0x9E3779B97F4A7C15UL) ^ ((ulong)(m + 1) * 0xBF58476D1CE4E5B9UL));
                    var mkd = WorldKind(content, "moon", a / sys.HabitableAu, a / sys.FrostLineAu, sys.Luminosity, mr);
                    mo.Kind = mkd.Label; mo.Terrain = mkd.Id; mo.MakeUp = mkd.MakeUp; mo.MakeUpDry = mkd.MakeUpDry; mo.Interest = mkd.Interest * 0.5;
                    mo.R = mkd.Dot[0]; mo.G = mkd.Dot[1]; mo.B = mkd.Dot[2]; mo.MassKg = MassOf(mo.RadiusUnits, mkd.Density);
                    { rng.Range(0.002f, 0.08f); double am = mo.OrbitUnits / Units.Au(1), mm = Math.Max(1e-30, (b.MassKg + mo.MassKg) / 1.989e30); mo.Period = Math.Sqrt(am * am * am / mm); }   // its period from Kepler's third law (years, AU, solar masses), its planet's and its own mass (the draw kept, so the system's other numbers stay as they were)
                    // kept within its planet's Hill sphere (where the planet's pull outweighs its star's): a moon stays only inside about half of
                    // it; a planet so close to its star that half its Hill sphere is within three of its own radii keeps none (hot Jupiters' moons
                    // are torn away)
                    {
                        double hill = Units.Au(a) * Math.Pow(Math.Max(1e-30, b.MassKg / 1.989e30) / (3 * Math.Max(0.08, mass)), 1.0 / 3), keep = hill * 0.5;
                        if (keep < b.RadiusUnits * 3) continue;
                        if (mo.OrbitUnits > keep) { mo.OrbitUnits = b.RadiusUnits * 3 + (keep - b.RadiusUnits * 3) * (mo.OrbitUnits / (b.RadiusUnits * 40)); double am = mo.OrbitUnits / Units.Au(1), mm = Math.Max(1e-30, (b.MassKg + mo.MassKg) / 1.989e30); mo.Period = Math.Sqrt(am * am * am / mm); }
                    }
                    sys.Bodies.Add(mo);
                }
                // a giant's captured moons (content/moons.unt moon-count, moon-capture): passing asteroids and comets caught long ago, the
                // most of a giant's moons by number (Jupiter's some 80 of 95), each a rock or ice body a few to some tens of km across, far
                // out (a tenth to half its Hill sphere), so at any tilt and often backwards (set below by how far out it is); rocky
                // worlds keep none. More for a heavier giant. From its own place, so the rest of the system stays as it was
                if (giant)
                {
                    var cr = new Rng(seed ^ ((ulong)(planetIndex + 1) * 0x94D049BB133111EBUL));
                    double hill = Units.Au(a) * Math.Pow(Math.Max(1e-30, b.MassKg / 1.989e30) / (3 * Math.Max(0.08, mass)), 1.0 / 3);
                    double cLo = Math.Max(b.RadiusUnits * 30, hill * 0.1), cHi = hill * 0.5;
                    int caught = cHi > cLo ? (int)Math.Round(Math.Min(24, 4 + 8 * Math.Sqrt(b.MassKg / 1.898e27)) * cr.Range(0.6f, 1.2f)) : 0;
                    for (int m = 0; m < caught; m++)
                    {
                        var ck = WorldKind(content, "moon", a / sys.HabitableAu, a / sys.FrostLineAu, sys.Luminosity, cr);
                        var cm = new Body { Parent = planetIndex, OrbitUnits = cLo + (cHi - cLo) * cr.NextDouble(), RadiusUnits = Units.Km(cr.Range(1.5f, 40f)), Phase = cr.NextDouble() * Math.PI * 2 };
                        cm.Kind = "captured " + ck.Label; cm.Terrain = ck.Id; cm.MakeUp = ck.MakeUp; cm.MakeUpDry = ck.MakeUpDry; cm.Interest = ck.Interest * 0.2;
                        cm.R = ck.Dot[0]; cm.G = ck.Dot[1]; cm.B = ck.Dot[2]; cm.MassKg = MassOf(cm.RadiusUnits, ck.Density);
                        double am = cm.OrbitUnits / Units.Au(1), mm = Math.Max(1e-30, (b.MassKg + cm.MassKg) / 1.989e30); cm.Period = Math.Sqrt(am * am * am / mm);
                        sys.Bodies.Add(cm);
                    }
                }
                // a giant impact's moon: now and then (about one rocky world in eight) a body the size of a small planet struck it early on,
                // and the debris thrown out gathered into one large moon (as Earth's, a quarter its width) on a wide orbit, within its Hill
                // sphere; from its own place, so every other part of the system stays as it was
                if (!giant)
                {
                    var gr = new Rng(seed ^ ((ulong)(planetIndex + 1) * 0xD1B54A32D192ED03UL));
                    double hill = Units.Au(a) * Math.Pow(Math.Max(1e-30, b.MassKg / 1.989e30) / (3 * Math.Max(0.08, mass)), 1.0 / 3);
                    if (gr.NextDouble() < 0.125 && hill * 0.5 > b.RadiusUnits * 20)
                    {
                        var big = new Body { Parent = planetIndex, OrbitUnits = Math.Min(hill * 0.4, b.RadiusUnits * gr.Range(30f, 60f)), RadiusUnits = b.RadiusUnits * gr.Range(0.2f, 0.3f), Phase = gr.NextDouble() * Math.PI * 2 };
                        var bk = WorldKind(content, "moon", a / sys.HabitableAu, a / sys.FrostLineAu, sys.Luminosity, gr);
                        big.Kind = bk.Label; big.Terrain = bk.Id; big.MakeUp = bk.MakeUp; big.MakeUpDry = bk.MakeUpDry; big.Interest = bk.Interest * 0.7;
                        big.R = bk.Dot[0]; big.G = bk.Dot[1]; big.B = bk.Dot[2]; big.MassKg = MassOf(big.RadiusUnits, bk.Density);
                        double am = big.OrbitUnits / Units.Au(1), mm = Math.Max(1e-30, (b.MassKg + big.MassKg) / 1.989e30); big.Period = Math.Sqrt(am * am * am / mm);
                        sys.Bodies.Add(big);
                    }
                }
            }
            sys.Planets = count;
            foreach (var b in sys.Bodies)
            {
                double u1 = DetMath.Hash01(DetMath.Bits(b.Phase * 91.7 + b.OrbitUnits * 1e-3), 0x1B00UL), u2 = DetMath.Hash01(DetMath.Bits(b.Phase * 37.3 + 4.1), 0x1B01UL), u3 = DetMath.Hash01(DetMath.Bits(b.Phase * 13.1 + 9.7), 0x1B02UL);
                b.Node = u2 * Math.PI * 2;
                if (b.Parent < 0)
                    b.Incl = (u3 < wildShare ? wildLo + u1 * (wildHi - wildLo) : Math.Sqrt(-2 * Math.Log(Math.Max(1e-9, u1))) * tiltSpread) * Math.PI / 180;   // most within the kind's spread; a share far out of line
                else
                {
                    double far = b.OrbitUnits / Math.Max(1e-30, sys.Bodies[b.Parent].RadiusUnits);
                    b.Incl = far > 25 ? Math.Acos(1 - 2 * u1) : u1 * 2 * Math.PI / 180;    // close moons in the planet's plane; far ones captured, any tilt (past 90: backwards)
                }
                // its orbit from its speed, as the laws of motion have it (content/physics.unt orbits): where it was placed it
                // moves at some share of the circular speed there (f); exactly 1 is a circle, a little off an oval, near escape
                // speed (root 2) a long thin loop flown through its closest point ultra-fast and crawled through its farthest.
                // Faster than circular, the place is its closest point: a = r / (2 - f^2), e = f^2 - 1; slower, its farthest:
                // e = 1 - f^2. Everything else (its size, its period, its speed everywhere) follows
                double u4 = DetMath.Hash01(DetMath.Bits(b.Phase * 7.7 + 2.3), 0x1B03UL), u5 = DetMath.Hash01(DetMath.Bits(b.Phase * 3.1 + 7.9), 0x1B04UL), u6 = DetMath.Hash01(DetMath.Bits(b.Phase * 5.3 + 1.1), 0x1B05UL);
                b.Peri = u5 * Math.PI * 2;
                double f;
                if (b.Parent < 0)
                    f = u6 < Orbit(content, "wild-share", 0.08) ? Orbit(content, "wild-speed", 1.15) + (Orbit(content, "wild-speed", 1.38, true) - Orbit(content, "wild-speed", 1.15)) * u4
                      : 1 + Orbit(content, "planet-speed-spread", 0.06) * Math.Sqrt(-2 * Math.Log(Math.Max(1e-9, u4))) * Math.Cos(u5 * Math.PI * 2);   // most near circular, a share wild
                else
                {
                    double far = b.OrbitUnits / Math.Max(1e-30, sys.Bodies[b.Parent].RadiusUnits);
                    f = far > Orbit(content, "moon-far-radii", 25) ? Orbit(content, "moon-far-speed", 1.05) + (Orbit(content, "moon-far-speed", 1.3, true) - Orbit(content, "moon-far-speed", 1.05)) * u4 : 1 + Orbit(content, "moon-close-speed", 0.02) * (u4 * 2 - 1);
                }
                f = Math.Max(0.3, Math.Min(1.39, f)); double f2 = f * f, r0 = b.OrbitUnits;
                b.OrbitUnits = r0 / (2 - f2); b.Ecc = Math.Abs(f2 - 1);
                b.Period *= Math.Pow(b.OrbitUnits / r0, 1.5);                                   // Kepler's third law, from the orbit's true size
                if (f < 1) b.Peri += Math.PI;                                                     // (placed at its farthest: its closest point lies opposite)
                // relativity: the orbit's closest point turns round the star, by 6 pi G M / (c^2 a (1 - e^2)) each orbit (Mercury's
                // 43 arcseconds a century; whole turns each orbit close to a black hole)
                if (b.Parent < 0)
                {
                    double aM = b.OrbitUnits / Units.Km(1) * 1000, gm = Physics.GmSol * sys.MassSol;
                    b.PeriRate = 6 * Math.PI * gm / (Physics.C * Physics.C * aM * Math.Max(1e-9, 1 - b.Ecc * b.Ecc));
                }
            }

            var stat = new List<StarVertex>(); var rates = new List<float>();
            // orbit lines
            foreach (var b in sys.Bodies)
                if (b.Parent < 0)
                    for (int k = 0; k < 1200; k++)
                    {
                        // a faint continuous line, its points at random along the orbit, never evenly spaced dots: two hundred and forty
                        // evenly spaced dots on every orbit had read, from the system's edge, as rows of bodies set out in straight lines
                        double t = rng.NextDouble() * Math.PI * 2;
                        { double ox, oy, oz; b.At(t, out ox, out oy, out oz); stat.Add(Star(new Vec3((float)ox, (float)oy, (float)oz), 0, 0.35f, 0.45f, 0.6f, 0.025f)); rates.Add(0); }   // (faint: a guide to the orbit, never a drawn ring of bodies)
                    }
            // the small bodies, each on its own tilted oval round the star (content/physics.unt orbits): the asteroid belt in the
            // gap between the rocky planets and the giants, the Kuiper belt's three crowds beyond the last planet, and an Oort
            // cloud only where giants built one; they had been one flat sheet of circles
            var els = new List<float>(); for (int k = 0; k < stat.Count * 6; k++) els.Add(0);
            double ms = sys.MassSol;
            if (firstGiant > 0 && lastRocky > 0)
            {
                double bes = Orbit(content, "belt-ecc-spread", 0.1), bts = Orbit(content, "belt-tilt-spread", 8);
                for (int k = 0; k < 3000; k++)
                {
                    double a0 = Units.Au(lastRocky * 1.15 + rng.NextDouble() * (firstGiant * 0.85 - lastRocky * 1.15));
                    Small(stat, rates, els, rng, a0, Math.Min(0.4, Math.Abs(rng.Gaussian()) * bes), Rayleigh(rng, bts), 0.7f, 0.6f, 0.5f, 0.16f, ms);   // (faint: a real belt is rubble spread thin, a haze from afar, never a white annulus)
                }
                sys.BeltInAu = lastRocky * 1.15; sys.BeltOutAu = firstGiant * 0.85;
            }
            {
                double cold = Orbit(content, "kuiper-cold-share", 0.35), scat = Orbit(content, "scattered-share", 0.2);
                double ct = Orbit(content, "kuiper-cold-tilt", 2), ce = Orbit(content, "kuiper-cold-ecc", 0.05), ht = Orbit(content, "kuiper-hot-tilt", 13), he0 = Orbit(content, "kuiper-hot-ecc", 0.08), he1 = Orbit(content, "kuiper-hot-ecc", 0.3, true);
                double se0 = Orbit(content, "scattered-ecc", 0.3), se1 = Orbit(content, "scattered-ecc", 0.8, true), stl = Orbit(content, "scattered-tilt", 20);
                double ki = outer * 1.3, ko = outer * 2.0;
                for (int k = 0; k < 4000; k++)
                {
                    double u = rng.NextDouble();
                    if (u < cold) Small(stat, rates, els, rng, Units.Au(ki + rng.NextDouble() * (ko - ki)), Math.Abs(rng.Gaussian()) * ce, Rayleigh(rng, ct), 0.6f, 0.75f, 0.9f, 0.12f, ms);
                    else if (u < 1 - scat) Small(stat, rates, els, rng, Units.Au(ki + rng.NextDouble() * (ko - ki)), he0 + rng.NextDouble() * (he1 - he0), Rayleigh(rng, ht), 0.6f, 0.75f, 0.9f, 0.12f, ms);
                    else
                    {
                        // the scattered disc: its closest points near the last planet, flung out on long ovals hundreds of AU long
                        double e = se0 + rng.NextDouble() * (se1 - se0), q = outer * (1 + 0.5 * rng.NextDouble());
                        Small(stat, rates, els, rng, Units.Au(q / (1 - e)), e, Rayleigh(rng, stl), 0.6f, 0.75f, 0.9f, 0.1f, ms);
                    }
                }
                sys.KuiperInAu = ki; sys.KuiperOutAu = ko;
            }
            // the Oort cloud: built only where giants flung ice outward, and kept only in a share of systems; a shell with its
            // inner (Hills) part flattened toward the planets' plane, or, young or stripped, a thick ring
            sys.OortShape = null; sys.OortInAu = 0; sys.OortOutAu = 0;
            if (firstGiant > 0 && rng.NextDouble() < Orbit(content, "oort-share", 0.8))
            {
                bool ring = rng.NextDouble() < Orbit(content, "oort-ring-share", 0.25);
                // its size by where the star's pull outlasts the galaxy's tide, which strips the comets away beyond it: that grows with the
                // cube root of the star's mass, not with its light (by its light, an O star's cloud came out 250 light-years across)
                double oortScale = DetMath.Cbrt(Math.Max(0.08, sys.MassSol));
                sys.OortShape = ring ? "ring" : "shell"; sys.OortInAu = 2000 * oortScale; sys.OortOutAu = 50000 * oortScale;
                double hills = Units.Au(Orbit(content, "oort-hills-au", 20000) * oortScale), htl = Orbit(content, "oort-hills-tilt", 30), rtl = Orbit(content, "oort-ring-tilt", 15);
                for (int i = 0; i < 6000; i++)
                {
                    double aa = Units.Au(rng.Range(2000, 50000) * oortScale);
                    double tilt = ring ? Rayleigh(rng, rtl) : aa < hills ? Rayleigh(rng, htl) : Math.Acos(1 - 2 * rng.NextDouble()) * 180 / Math.PI;   // (beyond the Hills cloud: any tilt, backwards too)
                    Small(stat, rates, els, rng, aa, rng.NextDouble() * 0.6, tilt, 0.55f, 0.7f, 0.85f, 0.06f, ms);
                }
            }
            // its companion stars (from the seed itself, so every other part of the system stays as it was): a third of systems a binary,
            // a tenth of those a triple; each a smaller star (a tenth to nine tenths of the main one's mass, an M, K or G dwarf by its mass)
            // far out on its own wide orbit, drawn as a point of its own colour where it stands now
            {
                var cr = new Rng(seed ^ 0xB1A7E5UL); int n = cr.NextDouble() < 0.33 ? (cr.NextDouble() < 0.1 ? 2 : 1) : 0;
                double au = 0;
                for (int c = 0; c < n; c++)
                {
                    double m = Math.Max(0.08, sys.MassSol * cr.Range(0.1f, 0.9f));
                    au = Math.Max(au * 4, Math.Max(outer * 3, 30) * Math.Exp(cr.NextDouble() * 3.4));   // (beyond three times the outermost world: the planets stay stable)
                    var cp = new Companion { MassSol = m, Au = au, PeriodYears = Math.Sqrt(au * au * au / (sys.MassSol + m)) };
                    if (m < 0.45) { cp.Kind = "red dwarf (M)"; cp.R = 1f; cp.G = 0.55f; cp.B = 0.35f; } else if (m < 0.8) { cp.Kind = "orange dwarf (K)"; cp.R = 1f; cp.G = 0.75f; cp.B = 0.5f; } else { cp.Kind = "yellow dwarf (G)"; cp.R = 1f; cp.G = 0.95f; cp.B = 0.8f; }
                    sys.Companions.Add(cp);
                    double ph = cr.NextDouble() * Math.PI * 2, d = Units.Au(au);
                    stat.Add(Star(new Vec3((float)(Math.Cos(ph) * d), (float)(d * 0.05 * (cr.NextDouble() - 0.5)), (float)(Math.Sin(ph) * d)), 0, cp.R, cp.G, cp.B, 1.2f)); rates.Add(0); for (int k = 0; k < 6; k++) els.Add(0);
                }
            }
            // its age: most systems billions of years old (spread evenly over the galaxy's ten billion), about one in fifty under 50 million
            // years, still wrapped in the disk of dust and gas its worlds form in: thick and warm-brown, out to about a hundred AU by the star's
            // mass, the forming worlds in it (from the seed itself, so the rest of the system stays as it was)
            {
                var ar = new Rng(seed ^ 0xA6E5UL);
                sys.AgeMyr = ar.NextDouble() < 0.02 ? 1 + ar.NextDouble() * 49 : 50 + ar.NextDouble() * 9950;
                // its heavy elements by its age (the age-metallicity relation of the galaxy's disc: about +0.1 dex for a young star, falling
                // to about -0.5 for one ten billion years old) with the real scatter of about 0.2 dex at any age
                sys.FeH = Math.Max(-2.5, Math.Min(0.5, 0.1 - 0.06 * sys.AgeMyr / 1000 + 0.2 * ar.Gaussian()));
                if (sys.AgeMyr < 50)
                {
                    double ms2 = sys.MassSol; sys.DiskOutAu = 100 * Math.Sqrt(Math.Max(0.1, ms2)) * (1 - sys.AgeMyr / 60);
                    for (int i = 0; i < 5000; i++)
                    {
                        double aa = Units.Au(0.1 + sys.DiskOutAu * Math.Pow(ar.NextDouble(), 1.6));
                        Small(stat, rates, els, ar, aa, ar.NextDouble() * 0.05, Rayleigh(ar, 3), 0.75f, 0.55f, 0.4f, 0.18f, ms2);
                    }
                }
            }
            sys.StaticEl = els.ToArray();
            sys.Static = stat.ToArray(); sys.StaticRate = rates.ToArray();
            return sys;
        }

        // ── the kinds of world a system can make: templates in content/terrain.unt, each with the rules for where it forms ──
        public sealed class WorldKindRule
        {
            public string Id, Label, Forms; public double HzLo = -1, HzHi = -1, FrostLo = -1, FrostHi = -1, LumLo = -1, LumHi = -1, Weight = 1, Interest = 1;
            public double SizeKm = 6371, SpreadLo = 1, SpreadHi = 1, RingChance, MoonWeight; public int MoonsLo, MoonsHi; public float[] Dot = { 0.75f, 0.65f, 0.55f };
            public string[] MakeUp, MakeUpDry; public double Density = 5.5;   // g/cc (content/terrain.unt density-g-cc)
        }
        private static List<WorldKindRule> _kinds;
        private static List<WorldKindRule> Kinds(ContentLibrary content)
        {
            if (_kinds != null) return _kinds;
            var list = new List<WorldKindRule>(); var ci = global::System.Globalization.CultureInfo.InvariantCulture; var nf = global::System.Globalization.NumberStyles.Float;
            foreach (var e in content.OfKind("terrain.unt", "terrain"))
            {
                if (!e.Props.ContainsKey("forms") && !e.Props.ContainsKey("moon-weight")) continue;
                var k = new WorldKindRule { Id = e.Id, Label = e.Get("label", e.Name), Forms = e.Get("forms", "rocky") };
                double lo, hi;
                if (e.TryRange("orbit-hz", out lo, out hi)) { k.HzLo = lo; k.HzHi = hi; }
                if (e.TryRange("orbit-frost", out lo, out hi)) { k.FrostLo = lo; k.FrostHi = hi; }
                if (e.TryRange("star-brightness", out lo, out hi)) { k.LumLo = lo; k.LumHi = hi; }
                if (e.TryRange("weight", out lo, out hi)) k.Weight = lo;
                if (e.TryRange("interest", out lo, out hi)) k.Interest = lo;
                if (e.TryRange("moon-weight", out lo, out hi)) k.MoonWeight = lo;
                if (e.TryRange("rings-chance", out lo, out hi)) k.RingChance = lo;
                if (e.TryRange("size-km", out lo, out hi)) k.SizeKm = lo;
                if (e.TryRange("density-g-cc", out lo, out hi)) k.Density = lo;
                if (e.TryRange("size-spread", out lo, out hi)) { k.SpreadLo = lo; k.SpreadHi = hi; }
                if (e.TryRange("moons", out lo, out hi)) { k.MoonsLo = (int)lo; k.MoonsHi = (int)hi; }
                var w = e.Get("dot-colour", "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); float x, y, z;
                if (w.Length == 3 && float.TryParse(w[0], nf, ci, out x) && float.TryParse(w[1], nf, ci, out y) && float.TryParse(w[2], nf, ci, out z)) k.Dot = new[] { x, y, z };
                Func<string, string[]> lines = key => { var v = e.Get(key, ""); if (v.Length == 0) return null; var parts = v.Split(';'); for (int q = 0; q < parts.Length; q++) parts[q] = parts[q].Trim(); return parts; };
                k.MakeUp = lines("makeup"); k.MakeUpDry = lines("makeup-dry");
                list.Add(k);
            }
            _kinds = list; return list;
        }
        /// <summary>The kind of world that forms in a place: <paramref name="forms"/> rocky, giant or hot-jupiter; x the orbit over
        /// the habitable zone's distance, f over the frost line's, lum the star's brightness (one solar luminosity 1). With
        /// <paramref name="byId"/>, that kind itself. Only one kind fitting: no chance spent, so a seed's worlds stay its own.</summary>
        public static WorldKindRule WorldKind(ContentLibrary content, string forms, double x, double f, double lum, Rng rng, string byId = null)
        {
            var all = Kinds(content);
            if (byId != null) { foreach (var k in all) if (k.Id == byId) return k; return new WorldKindRule { Id = byId, Label = byId }; }
            var fit = new List<WorldKindRule>(); double total = 0;
            bool moon = forms == "moon";
            foreach (var k in all)
            {
                if (moon ? k.MoonWeight <= 0 : k.Forms != forms) continue;      // (a moon: any kind that can be one, by its moon-weight)
                if (k.HzLo >= 0 && (x < k.HzLo || x >= k.HzHi)) continue;
                if (k.FrostLo >= 0 && (f < k.FrostLo || f >= k.FrostHi)) continue;
                if (k.LumLo >= 0 && (lum < k.LumLo || lum >= k.LumHi)) continue;
                fit.Add(k); total += moon ? k.MoonWeight : k.Weight;
            }
            if (fit.Count == 0) { foreach (var k in all) if (moon ? k.MoonWeight > 0 : k.Forms == forms) return k; return new WorldKindRule { Id = "default", Label = "World" }; }
            if (fit.Count == 1) return fit[0];
            double pick = rng.NextDouble() * total;
            foreach (var k in fit) { pick -= moon ? k.MoonWeight : k.Weight; if (pick <= 0) return k; }
            return fit[fit.Count - 1];
        }

        // a number of the law of orbit shapes (content/physics.unt orbits): a range's low end, or its high end
        private static double Orbit(ContentLibrary content, string key, double fallback, bool high = false)
        {
            foreach (var e in content.OfKind("physics.unt", "law")) { double lo, hi; if (e.Id == "orbits" && e.TryRange(key, out lo, out hi)) return high ? hi : lo; }
            return fallback;
        }

        // how close to a star of one solar mass a world is tidally locked (content/physics.unt tidal-lock)
        private static double LockAu(ContentLibrary content)
        {
            foreach (var e in content.OfKind("physics.unt", "law")) { double lo, hi; if (e.Id == "tidal-lock" && e.TryRange("lock-au-sol", out lo, out hi)) return lo; }
            return 0.5;
        }

        private static double ZoneAu(ContentLibrary content, string id, double fallback)
        {
            foreach (var e in content.OfKind("solar-systems.unt", "zone"))
                if (e.Id == id)
                {
                    string v = e.Get("solar-system-au", "").Replace("about", "").Trim();
                    var tmp = new ContentEntry(); tmp.Props["v"] = v;
                    double lo, hi; if (tmp.TryRange("v", out lo, out hi)) return (lo + hi) * 0.5;
                }
            return fallback;
        }

        /// <summary>A tilt in degrees from a Rayleigh spread of <paramref name="sigma"/> degrees (most low, a tail far out of line).</summary>
        private static double Rayleigh(Rng rng, double sigma) { return Math.Min(179, sigma * Math.Sqrt(-2 * Math.Log(Math.Max(1e-9, rng.NextDouble())))); }
        /// <summary>A small body on its own orbit: semi-major axis <paramref name="a"/> (units), eccentricity, tilt (degrees), its
        /// node, closest point and place along it at random; its point placed where it is at the clock's zero, its elements kept
        /// (six to a body) and its mean motion (radians a year, Kepler's third law) in <paramref name="rates"/>.</summary>
        private static void Small(List<StarVertex> list, List<float> rates, List<float> els, Rng rng, double a, double e, double tiltDeg, float r, float g, float b, float al, double massSol)
        {
            double node = rng.NextDouble() * Math.PI * 2, peri = rng.NextDouble() * Math.PI * 2, m0 = rng.NextDouble() * Math.PI * 2, incl = tiltDeg * Math.PI / 180;
            e = Math.Max(0, Math.Min(0.95, e));
            rates.Add((float)(2 * Math.PI / Math.Sqrt(Math.Pow(a / Units.Au(1), 3) / Math.Max(0.05, massSol))));
            els.Add((float)a); els.Add((float)e); els.Add((float)incl); els.Add((float)node); els.Add((float)peri); els.Add((float)m0);
            double x, y, z, vx, vy, vz; OrbitState(a, e, incl, node, peri, m0, out x, out y, out z, out vx, out vy, out vz);
            list.Add(Star(new Vec3((float)x, (float)y, (float)z), 0, r, g, b, al));
        }
        /// <summary>Where a body is on its ellipse at mean anomaly <paramref name="m"/>, and its velocity per radian of mean
        /// anomaly (times the mean motion for per year); y up from the system's plane, the same frame as <see cref="Body.At"/>.</summary>
        public static void OrbitState(double a, double e, double incl, double node, double peri, double m, out double x, out double y, out double z, out double vx, out double vy, out double vz)
        {
            e = Math.Max(0, Math.Min(0.9999, e)); m %= 2 * Math.PI; double E = e > 0.8 ? Math.PI : m + e * DetMath.Sin(m);   // (a bound orbit only; a long thin one started at its far end, where Newton always settles)
            for (int it = 0; it < 30; it++) { double dE = (E - e * DetMath.Sin(E) - m) / (1 - e * DetMath.Cos(E)); if (double.IsNaN(dE) || double.IsInfinity(dE)) break; E -= dE; if (Math.Abs(dE) < 1e-10) break; }
            double cE = DetMath.Cos(E), sE = DetMath.Sin(E), q = Math.Sqrt(1 - e * e), px = a * (cE - e), py = a * q * sE, k = a / (1 - e * cE), pvx = -k * sE, pvy = k * q * cE;
            double cw = DetMath.Cos(peri), sw = DetMath.Sin(peri), cn = DetMath.Cos(node), sn = DetMath.Sin(node), ci = DetMath.Cos(incl), si = DetMath.Sin(incl);
            double ux = px * cw - py * sw, uy = px * sw + py * cw, wx = pvx * cw - pvy * sw, wy = pvx * sw + pvy * cw;
            x = cn * ux - sn * uy * ci; y = uy * si; z = sn * ux + cn * uy * ci;
            vx = cn * wx - sn * wy * ci; vy = wy * si; vz = sn * wx + cn * wy * ci;
        }

        /// <summary>A world's mass (kg) from its radius (units) and its density (g/cc): four thirds pi r cubed rho.</summary>
        public static double MassOf(double radiusUnits, double densityGcc) { double r = radiusUnits / Units.Km(1) * 1000; return 4.0 / 3 * Math.PI * r * r * r * densityGcc * 1000; }
        /// <summary>Every body's place on its Kepler orbit at time t (years), against the star, universe units, three numbers a body
        /// (a moon's with its planet's): where gravity as a live force starts from.</summary>
        public static double[] KeplerPlaces(StarSystem sys, double t)
        {
            int count = sys.Bodies.Count; var p = new double[count * 3];
            for (int i = 0; i < count; i++)
            {
                var b = sys.Bodies[i]; double period = Math.Max(1e-4, b.Period), ox, oy, oz;
                b.At(b.Phase + t / period * Math.PI * 2, out ox, out oy, out oz);
                double cx = b.Parent >= 0 ? p[b.Parent * 3] : 0, cy = b.Parent >= 0 ? p[b.Parent * 3 + 1] : 0, cz = b.Parent >= 0 ? p[b.Parent * 3 + 2] : 0;
                p[i * 3] = cx + ox; p[i * 3 + 1] = cy + oy; p[i * 3 + 2] = cz + oz;
            }
            return p;
        }
        // the laws as nothing has changed them (gravity on, no star swollen): for views with no world of their own (the samples, the deep zoom)
        private static readonly Laws NoChange = new Laws();

        /// <summary>
        /// Builds this frame's star, planet and moon billboards. Calm motion: a body whose on-screen turn would be faster
        /// than <paramref name="maxTurnPerSecond"/> is drawn as a soft orbit trail instead of a moving dot.
        /// </summary>
        public static int BodyVerts(StarSystem sys, double simYears, double yearsPerSecond, double maxTurnPerSecond, StarVertex[] outV, int trailPoints)
        {
            double fx, fy, fz;
            return BodyVerts(sys, simYears, yearsPerSecond, maxTurnPerSecond, outV, -1, 1.0, out fx, out fy, out fz);
        }

        /// <summary>Star and bodies, worked out in double precision, written relative to the focus body
        /// (-1 = the star) and multiplied by <paramref name="scale"/>, so a single planet can fill the screen
        /// without shaking. The focus position (unscaled, star-centred) is given back for anything drawn with it.</summary>
        public static int BodyVerts(StarSystem sys, double simYears, double yearsPerSecond, double maxTurnPerSecond, StarVertex[] outV,
            int focus, double scale, out double fx, out double fy, out double fz)
        { return BodyVerts(sys, simYears, yearsPerSecond, maxTurnPerSecond, outV, focus, scale, null, out fx, out fy, out fz); }
        /// <summary>The same under the world's laws as they stand (gravity off from a year, the star swollen): null, unchanged.</summary>
        public static int BodyVerts(StarSystem sys, double simYears, double yearsPerSecond, double maxTurnPerSecond, StarVertex[] outV,
            int focus, double scale, Laws laws, out double fx, out double fy, out double fz)
        {
            if (laws == null) laws = NoChange;
            int count = sys.Bodies.Count;
            var px = new double[count]; var py = new double[count]; var pz = new double[count];
            // every body where it truly is (no calm motion standing in for a fast one): from gravity as a live force, the bodies'
            // own pulls moment by moment (src/gen/SystemGravity.cs), started from their Kepler orbits; with gravity off, straight on
            if (sys.Live == null) sys.Live = new SystemGravity(sys, simYears);
            if (!sys.Live.OnTick) sys.Live.Advance(sys, simYears, laws.GravityOffYear, laws.GravityOnYear);   // (on the world's tick it is stepped there, read here)
            for (int i = 0; i < count; i++) sys.Live.Place(i + 1, out px[i], out py[i], out pz[i]);
            fx = focus >= 0 && focus < count ? px[focus] : 0; fy = focus >= 0 && focus < count ? py[focus] : 0; fz = focus >= 0 && focus < count ? pz[focus] : 0;
            int n = 0;
            outV[n++] = Star(new Vec3((float)(-fx * scale), (float)(-fy * scale), (float)(-fz * scale)), (float)(sys.StarRadius * laws.StarSwell * scale), sys.SR, sys.SG, sys.SB, 1f);
            for (int i = 0; i < count; i++)
            {
                var b = sys.Bodies[i];
                outV[n++] = Star(new Vec3((float)((px[i] - fx) * scale), (float)((py[i] - fy) * scale), (float)((pz[i] - fz) * scale)), (float)(b.RadiusUnits * scale),
                    b.R, b.G, b.B, b.Parent >= 0 ? 0.6f : 1f);
            }
            return n;
        }

        public static StarVertex Star(Vec3 p, float size, float r, float g, float b, float bright)
        {
            return new StarVertex { X = p.X, Y = p.Y, Z = p.Z, Size = size, R = r * bright, G = g * bright, B = b * bright, A = 1 };
        }
    }
}
