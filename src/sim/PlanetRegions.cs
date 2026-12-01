// Universe · simulation · a planet's regions: the ground the planet's own simulations share (its weather, its surface, its
// impacts), whether or not anything lives on it. A hundred points spread evenly over the sphere (a golden-angle spiral), each
// region everything nearest its point, its six nearest neighbours; and, for one world, how wet (sea or land), how warm and how
// lit each region is, measured from its own ground over 4,000 spots. This is the engine's: life reads it, it never reads life.
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class PlanetRegions
    {
        /// <summary>The 100 rule: 100 regions spread evenly over every planet.</summary>
        public const int Count = 100;
        internal static readonly double[] PX = new double[Count], PY = new double[Count], PZ = new double[Count];
        internal static readonly int[][] Near = new int[Count][];     // each region's six nearest neighbours

        static PlanetRegions()
        {
            for (int i = 0; i < Count; i++)
            {
                double y = 1 - 2 * (i + 0.5) / Count, r = Math.Sqrt(1 - y * y), th = i * 2.399963229728653;
                PX[i] = Universe.Core.DetMath.Cos(th) * r; PY[i] = y; PZ[i] = Universe.Core.DetMath.Sin(th) * r;
            }
            for (int i = 0; i < Count; i++)
            {
                var order = new List<int>(); for (int j = 0; j < Count; j++) if (j != i) order.Add(j);
                order.Sort((a, b) => (PX[b] * PX[i] + PY[b] * PY[i] + PZ[b] * PZ[i]).CompareTo(PX[a] * PX[i] + PY[a] * PY[i] + PZ[a] * PZ[i]));
                Near[i] = order.GetRange(0, 6).ToArray();
            }
        }

        /// <summary>This world's regions: how wet (1 sea, less on land, least high up), how warm (most at the middle, least at the
        /// poles and on mountains) and how lit (deep water dim), each the mean over its part of 4,000 spots of its own ground.</summary>
        public readonly double[] Wet = new double[Count], Warm = new double[Count], Light = new double[Count];
        /// <summary>Each region's mean land height above the sea (km; 0 for sea), for the mountains' rain shadow.</summary>
        public readonly double[] Land = new double[Count];
        /// <summary>The region the wind comes from (by its belt: the trade winds from the east below 30 degrees, the westerlies from the
        /// west to 60, the polar easterlies beyond), the neighbour lying most that way; -1 if none.</summary>
        public int Upwind(int i)
        {
            double x = PX[i], y = PY[i], z = PZ[i], lat = Math.Abs(Math.Asin(Math.Max(-1, Math.Min(1, y)))) * 180 / Math.PI;
            double ex = -z, ez = x, el = Math.Sqrt(ex * ex + ez * ez); if (el < 1e-9) return -1; ex /= el; ez /= el;
            double sgn = lat < 30 || lat > 60 ? 1 : -1;                      // from the east, or from the west
            int best = -1; double bd = 0.2;
            foreach (int j in Near[i]) { double dx = PX[j] - x, dz = PZ[j] - z, dy = PY[j] - y, dl = Math.Sqrt(dx * dx + dy * dy + dz * dz); if (dl <= 0) continue; double d = sgn * (dx * ex + dz * ez) / dl; if (d > bd) { bd = d; best = j; } }
            return best;
        }

        public PlanetRegions(Func<double, double, double, double> groundAt)
        {
            var cnt = new int[Count];
            const int S = 4000;
            // the ground heights are measured on every core at once (each spot writes only its own slot); the first one
            // is measured alone, so anything the ground sets up on first use is ready before the workers start
            var gs = new double[S];
            Func<int, double> spotY = k => 1 - 2 * (k + 0.5) / S;
            Action<int, double[]> spot = (k, xyz) => { double y = spotY(k), r = Math.Sqrt(1 - y * y), th = k * 2.399963229728653; xyz[0] = Universe.Core.DetMath.Cos(th) * r; xyz[1] = y; xyz[2] = Universe.Core.DetMath.Sin(th) * r; };
            { var p0 = new double[3]; spot(0, p0); gs[0] = groundAt(p0[0], p0[1], p0[2]); }
            Jobs.For(S - 1, j => { var p = new double[3]; spot(j + 1, p); gs[j + 1] = groundAt(p[0], p[1], p[2]); });
            for (int k = 0; k < S; k++)
            {
                double y = spotY(k), r = Math.Sqrt(1 - y * y), th = k * 2.399963229728653, x = Universe.Core.DetMath.Cos(th) * r, z = Universe.Core.DetMath.Sin(th) * r;
                int i = RegionAt(x, y, z); double g = gs[k];
                Wet[i] += g < 0 ? 1 : Math.Max(0, 0.5 - g * 0.2);          // seas are wet; low land is damp, high land is dry
                Warm[i] += 1 - Math.Abs(y) - Math.Max(0, g) * 0.06;        // warm at the middle, cold at the poles and on mountains
                Light[i] += g < -2 ? 0.3 : 1;                               // deep water is dim
                Land[i] += Math.Max(0, g);
                cnt[i]++;
            }
            for (int i = 0; i < Count; i++) { double c = Math.Max(1, cnt[i]); Wet[i] /= c; Warm[i] /= c; Light[i] /= c; Land[i] /= c; }
        }

        public int RegionCount { get { return Count; } }
        public double RegionY(int i) { return PY[i]; }
        public int[] Neighbours(int i) { return Near[i]; }
        public void RegionCentre(int i, out double x, out double y, out double z) { x = PX[i]; y = PY[i]; z = PZ[i]; }
        public double RegionSea(int i) { return Wet[i]; }
        public double RegionWarmth(int i) { return Warm[i]; }

        /// <summary>The region holding a unit direction: the one whose point is nearest.</summary>
        public static int RegionAt(double x, double y, double z)
        {
            int best = 0; double bd = -2;
            for (int i = 0; i < Count; i++) { double d = PX[i] * x + PY[i] * y + PZ[i] * z; if (d > bd) { bd = d; best = i; } }
            return best;
        }
    }
}
