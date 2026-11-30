// Universe · shell · the universe view, its part: the gas (S4). The glowing nebula you are nearest (an emission nebula, a planetary
// nebula, a supernova's remnant), once you are within six of its radii, is real gas on the world's tick (sim/GasSims.cs), and is drawn
// from it: each parcel where it is now, as big as its own size, glowing in its nebula's own lines (NebulaGas) as bright as its
// emission measure (its density times its mass, times how ionised it is, squared), so it brightens where the gas is squeezed and fades
// as it spreads and cools; where it is cool and dense its dust shows instead, lit by the starlight and reddened through itself. Drawn
// into the HDR target with the rest. Further off, or past six of its radii, the card's grown cloud stands in for it.
using System;
using System.Collections.Generic;
using Universe.Core;
using Universe.Gen;
using Universe.Render;
using Universe.Sim;

namespace Universe.Shell
{
    internal sealed partial class UniverseView
    {
        private Frame _gasFrame; private long _gasKey = -1; private double _gasRadiusPc, _gasB0, _gasRho0; private UploadBuffer _gasBuf; private int _gasCap;
        private float _ionR, _ionG, _ionB, _dustR, _dustG, _dustB;
        private StarVertex[] _gasVerts = new StarVertex[0];

        // the nebula that is gas now: the nearest glowing one (for its size) within six of its radii, or -1
        private int GasTarget(List<KeyValuePair<double, int>> near)
        {
            int best = -1; double bd = 6;
            foreach (var kv in near) { int fk = (int)_features[kv.Value][4]; if ((fk == 2 || fk == 4 || fk == 5 || fk == 6) && kv.Key < bd) { bd = kv.Key; best = kv.Value; } }
            return best;
        }

        // opens its gas (once; another nebula's let go first) with the size, mass and heat its kind has, and its colours from its lines
        private GasCloud GasFor(Galaxy g, int q, int fk, double mix, long key)
        {
            if (Gas == null) return null;
            if (_gasKey == key && _gasFrame != null) { var have = Gas.Get(_gasFrame.Id); if (have != null) return have; }
            if (_gasFrame != null) { Gas.Close(_gasFrame); World.Close(_gasFrame); _gasFrame = null; }
            _gasKey = key; _gasB0 = 0;
            var gal = World.Open(World.Root, FrameKind.Galaxy, _near); _gasFrame = World.Open(gal, FrameKind.Region, (1L << 40) + q);
            // an emission nebula: 300 suns of gas 5 pc across lit to 10,000 K by its young stars, swelling at 10 km/s; a planetary
            // nebula: a third of a sun 0.15 pc across blown out at 20 km/s; a remnant: ten suns of shocked gas 5 pc across at a million
            // kelvin, its shell at 300 km/s. None pulls itself together (its own light and heat outweigh its gravity)
            GasCloud c;
            if (fk == 4) { _gasRadiusPc = 0.15; c = Gas.OpenCloud(World, _gasFrame, 0.3, _gasRadiusPc, 1e4, 400, false, 1e4, 0.6, 20); }
            else if (fk == 5) { _gasRadiusPc = 5; c = Gas.OpenCloud(World, _gasFrame, 10, _gasRadiusPc, 1e6, 600, false, 1e4, 0.6, 300); }
            // a dark nebula: a cold molecular cloud, 1,000 suns of gas 2 pc across at 10 K, unlit; the one kind that pulls itself together:
            // its densest knots past their Jeans density fall in and are new stars (src/sim/GasSims.cs Births, said as star.born)
            else if (fk == 6) { _gasRadiusPc = 2; c = Gas.OpenCloud(World, _gasFrame, 1000, _gasRadiusPc, 10, 800, true, 10, 1.27, 0); }
            else { _gasRadiusPc = 5; c = Gas.OpenCloud(World, _gasFrame, 300, _gasRadiusPc, 1e4, 800, false, 1e4, 0.6, 10); }
            if (c == null) { World.Close(_gasFrame); _gasFrame = null; _gasKey = -1; return null; }
            ZoomLog("GAS nebula " + q + " (kind " + fk + ") is gas now: " + c.N + " parcels, " + _gasRadiusPc + " pc");
            // its ionised gas's colour (every line of it as its share of the light) and its dust's (the starlight it scatters)
            var parts = NebulaGas.Loaded ? NebulaGas.Parts(fk, mix, 16, false) : null;
            double ir = 0, ig = 0, ib = 0, dr = 0.55, dg = 0.5, db = 0.45, ds = 0;
            if (parts != null) foreach (var p in parts) { if (p.Salt == 0x5D57u) { dr = p.R; dg = p.G; db = p.B; ds = p.Share; continue; } ir += p.R * p.Share; ig += p.G * p.Share; ib += p.B * p.Share; }
            double im = Math.Max(1e-6, Math.Max(ir, Math.Max(ig, ib))); if (ir + ig + ib <= 0) { ir = 1; ig = 0.35; ib = 0.4; im = 1; }
            _ionR = (float)(ir / im); _ionG = (float)(ig / im); _ionB = (float)(ib / im); _dustR = (float)dr; _dustG = (float)dg; _dustB = (float)db;
            double rho = 0; for (int i = 0; i < c.N; i++) rho += c.Rho[i]; _gasRho0 = Math.Max(1e-30, rho / Math.Max(1, c.N));
            return c;
        }

        // draws the nebula from its gas; false when it isn't gas (then the card's cloud is drawn)
        private bool DrawGasLook(Galaxy g, int q, int fk, double mix, long key, Mat4 mvp, Vec3 right, Vec3 up, int w, int h, double time)
        {
            var c = GasFor(g, q, fk, mix, key); if (c == null || c.N == 0) return false;
            int n = c.N; if (_gasVerts.Length < n) _gasVerts = new StarVertex[n];
            double inv = 1 / _gasRadiusPc, bmax = 0;
            var bs = new double[n];
            for (int i = 0; i < n; i++)
            {
                double t = c.TempK(i), x = Math.Max(0, Math.Min(1, (t - 4000) / 6000));   // (how ionised: none below about 4,000 K, all of it by 10,000)
                bs[i] = c.M[i] * c.Rho[i] * x * x; if (bs[i] > bmax) bmax = bs[i];
            }
            double share = 120.0 / n;                                                   // (each parcel its share of the cloud's light, the whole about the card's)
            if (_gasB0 <= 0) _gasB0 = Math.Max(1e-30, bmax);                          // (its brightest at first: it brightens past that where squeezed, fades as it spreads)
            for (int i = 0; i < n; i++)
            {
                double t = c.TempK(i), x = Math.Max(0, Math.Min(1, (t - 4000) / 6000)), glow = bs[i] / _gasB0 * share;
                // its dust where it is cool and dense, lit by the starlight, and everything it gives seen through its own dust (blue most)
                double dust = (1 - x) * Math.Min(4, c.Rho[i] / _gasRho0) * 0.25 * share, tau = (1 - x) * Math.Min(8, c.Rho[i] / _gasRho0) * 0.6;
                double er = Math.Exp(-tau * 550 / 610.0), eg = Math.Exp(-tau), eb = Math.Exp(-tau * 550 / 465.0);
                float r = (float)((_ionR * glow + _dustR * dust) * er), gg = (float)((_ionG * glow + _dustG * dust) * eg), b = (float)((_ionB * glow + _dustB * dust) * eb);
                _gasVerts[i] = new StarVertex { X = (float)(c.X[i] * inv), Y = (float)(c.Y[i] * inv), Z = (float)(c.Z[i] * inv), Size = (float)(c.H[i] * inv * 0.9), R = r, G = gg, B = b, A = 1 };
            }
            if (_gasBuf == null || _gasCap < n) { if (_gasBuf != null) _gasBuf.Dispose(); _gasCap = Math.Max(n, 1024); _gasBuf = new UploadBuffer(_gpu.Device, (long)_gasCap * Stride); }
            _gasBuf.Write(_gasVerts, n);
            DrawPoints(_gasBuf, n, mvp, right, up, 1f, 0.0012f, w, h, time, 0, 0.15f);
            return true;
        }

        // lets the gas go (the galaxy left)
        private void LetGasGo()
        {
            if (_gasFrame != null && Gas != null) { Gas.Close(_gasFrame); World.Close(_gasFrame); }
            _gasFrame = null; _gasKey = -1;
        }
    }
}
