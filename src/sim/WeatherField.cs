// Universe · simulation · the weather as wavelet fields: the world's region-by-region weather (heat, rain, ice, fog, flood) laid on a
// 64 × 32 grid of latitude and longitude (each cell from its three nearest regions, smoothly), turned into CDF 9/7 wavelet equations
// (src/core/Wavelet97.cs: the strongest terms kept until all but a ten-thousandth of its energy is held), and read back anywhere on the
// world smoothly from them, never the blocks of its hundred regions. Made again whenever the weather is asked after it changed.
using System;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class WeatherField
    {
        public const int W = 64, H = 32;
        public Wavelet97.Field Terms; private double[] _grid;
        /// <summary>The field from a value per region (PlanetRegions.Count of them).</summary>
        public static WeatherField From(PlanetRegions regions, double[] perRegion)
        {
            var g = new double[W * H];
            for (int j = 0; j < H; j++)
            {
                double lat = Math.PI * ((j + 0.5) / H - 0.5), cl = Math.Cos(lat), y = Math.Sin(lat);
                for (int i = 0; i < W; i++)
                {
                    double lon = 2 * Math.PI * (i + 0.5) / W, x = cl * Math.Cos(lon), z = cl * Math.Sin(lon);
                    // its three nearest regions, weighted by closeness
                    int a = -1, b = -1, c = -1; double da = -2, db = -2, dc = -2;
                    for (int r = 0; r < perRegion.Length; r++)
                    {
                        double rx, ry, rz; regions.RegionCentre(r, out rx, out ry, out rz); double d = rx * x + ry * y + rz * z;
                        if (d > da) { c = b; dc = db; b = a; db = da; a = r; da = d; } else if (d > db) { c = b; dc = db; b = r; db = d; } else if (d > dc) { c = r; dc = d; }
                    }
                    double wa = 1 / (1.0001 - da), wb = b >= 0 ? 1 / (1.0001 - db) : 0, wc = c >= 0 ? 1 / (1.0001 - dc) : 0;
                    g[j * W + i] = (perRegion[a] * wa + (b >= 0 ? perRegion[b] * wb : 0) + (c >= 0 ? perRegion[c] * wc : 0)) / (wa + wb + wc);
                }
            }
            Wavelet97.Forward(g, W, H);
            var f = new WeatherField { Terms = Wavelet97.Keep(g, W, H, 0.01) };
            f._grid = Wavelet97.Rebuild(f.Terms);
            return f;
        }
        /// <summary>The field at a spot (a unit direction), from its equations, smooth between the cells.</summary>
        public double At(double x, double y, double z)
        {
            double lat = Math.Asin(Math.Max(-1, Math.Min(1, y))), lon = Math.Atan2(z, x); if (lon < 0) lon += 2 * Math.PI;
            double u = lon / (2 * Math.PI) * W - 0.5, v = (lat / Math.PI + 0.5) * H - 0.5;
            int i0 = (int)Math.Floor(u), j0 = Math.Max(0, Math.Min(H - 2, (int)Math.Floor(v))); double fu = u - i0, fv = Math.Max(0, Math.Min(1, v - j0));
            int ia = ((i0 % W) + W) % W, ib = (ia + 1) % W;
            double p = _grid[j0 * W + ia] + (_grid[j0 * W + ib] - _grid[j0 * W + ia]) * fu, q = _grid[(j0 + 1) * W + ia] + (_grid[(j0 + 1) * W + ib] - _grid[(j0 + 1) * W + ia]) * fu;
            return p + (q - p) * fv;
        }
    }
}
