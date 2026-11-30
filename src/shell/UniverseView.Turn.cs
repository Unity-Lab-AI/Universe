// Universe · shell · the universe view, its part: a galaxy's clusters and nebulae turning with it (one class in several files:
// src/shell/UniverseView.cs is its start). A disc galaxy's stars go round its middle at the rim speed of its flat rotation curve
// (GalaxyTurn, UniverseView.Gravity.cs); its open clusters and its nebulae are of the disc and go round with them, each as one body
// at the angle of its own middle, never smeared by the turn across it; its globular clusters are of the halo, on orbits every way
// with no turn of their own as a whole, and stay. Each body's middle is turned in its feature record too, so its pick, card and
// gas are where it is drawn. You ride round with your own stars, so the turn is against yours.
using System;
using Universe.Render;

namespace Universe.Shell
{
    internal sealed partial class UniverseView
    {
        private StarVertex[] _turnBuf = new StarVertex[0];
        private void TurnFeatures(Galaxy g)
        {
            if (g.Features == null || g.StructBase == null || g.Struct == null) return;
            float camR; float d = GalaxyTurn(g, Placement(g), out camR);
            float key = d - (camR > 0 ? d / camR : 0) * 1e-3f;
            if (key == g.StructTurned) return;                                               // (nothing has turned since: nothing to do)
            if (!float.IsNaN(g.StructTurned) && Math.Abs(key - g.StructTurned) < 1e-5f * Math.Max(1f, Math.Abs(key))) return;
            g.StructTurned = key;
            var bas = g.StructBase; int n = bas.Length; if (_turnBuf.Length < n) _turnBuf = new StarVertex[n];
            Array.Copy(bas, _turnBuf, n);
            double ride = camR > 0 ? d / camR : 0; int start = 0;
            for (int fi = 0; fi < g.Features.Count; fi++)   // (by index: each record given room for its middle as made, the list never changed while it is walked)
            {
                var f = g.Features[fi]; if (f.Length < 7 || f.Length >= 9) continue;
                var e = new double[9]; Array.Copy(f, e, 7); e[7] = f[0]; e[8] = f[2]; g.Features[fi] = e;
            }
            foreach (var f in g.Features)
            {
                if (f.Length < 9) continue;
                int end = Math.Min(n, (int)f[6]); int kind = (int)f[4];
                double bx = f[7], bz = f[8], rc = Math.Sqrt(bx * bx + bz * bz);
                if (kind == 0 || d == 0 || rc < 1e-4) { f[0] = bx; f[2] = bz; start = end; continue; }   // (the halo's globulars, and the middle itself: as they are)
                double an = d / rc - ride, ca = Math.Cos(an), sa = Math.Sin(an);
                f[0] = bx * ca - bz * sa; f[2] = bx * sa + bz * ca;
                for (int i = start; i < end; i++)
                {
                    double px = bas[i].X, pz = bas[i].Z;
                    _turnBuf[i].X = (float)(px * ca - pz * sa); _turnBuf[i].Z = (float)(px * sa + pz * ca);
                }
                start = end;
            }
            g.Struct.Write(_turnBuf, n);
        }
    }
}
