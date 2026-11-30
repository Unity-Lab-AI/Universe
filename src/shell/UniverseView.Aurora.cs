// Universe · shell · the universe view, its part: the auroras (one class in several files: src/shell/UniverseView.cs is its start).
// A world with a magnetic field (its core's dynamo: sim/PlanetCore.cs) steers its star's wind down round its magnetic poles, where it
// lights the high air: rings of glowing curtains about 20 degrees from each pole, green low down (oxygen, about 100 to 150 km up) and
// red above (oxygen thinner, up to about 300 km), folding and drifting slowly, seen on the night side; as bright as the field is
// strong; none on a world without a field. Drawn as glowing points in the planet's own space after its ground, from orbit and from the
// ground alike. Its magnetic poles are tilted from its spin by its own seeded angle, and swap ends when its field flips.
using System;
using Universe.Core;
using Universe.Render;

namespace Universe.Shell
{
    internal sealed partial class UniverseView
    {
        private StarVertex[] _auroraV = new StarVertex[0]; private UploadBuffer _auroraBuf; private int _auroraCap;

        // the magnetic axis: the spin axis (y) tilted by the world's own angle (about 10 degrees, Earth's), its end swapped by a flip;
        // and two axes square to it, for going round the ring
        private void AuroraAxes(out double ax, out double ay, out double az, out double ux, out double uy, out double uz, out double vx, out double vy, out double vz)
        {
            ulong seed = (ulong)(_ground.Radius * 1000) * 0x9E3779B97F4A7C15UL; double tilt = (4 + 10 * DetMath.Hash01(seed, 1)) * Math.PI / 180, turn = 2 * Math.PI * DetMath.Hash01(seed, 2);
            ax = Math.Sin(tilt) * Math.Cos(turn); ay = Math.Cos(tilt); az = Math.Sin(tilt) * Math.Sin(turn); if (!_wCore.FieldNormal) { ax = -ax; ay = -ay; az = -az; }
            ux = -az; uy = 0; uz = ax; double ul = Math.Sqrt(ux * ux + uz * uz); if (ul < 1e-6) { ux = 1; uz = 0; ul = 1; } ux /= ul; uz /= ul;
            vx = ay * uz - az * uy; vy = az * ux - ax * uz; vz = ax * uy - ay * ux;
        }
        /// <summary>The spot on the ground under the auroras' ring deepest in the night (a unit direction from the world's centre), for
        /// the tour's "aurora" pick; false on a world with no field (or none open).</summary>
        private bool AuroraSpot(out double x, out double y, out double z)
        {
            x = y = z = 0;
            if (_ground == null || !_ground.Solid || _wCore == null || _wCore.Field < 0.05 || _ground.StarDir == null) return false;
            double ax, ay, az, ux, uy, uz, vx, vy, vz; AuroraAxes(out ax, out ay, out az, out ux, out uy, out uz, out vx, out vy, out vz);
            double sx = _ground.StarDir[0], sy = _ground.StarDir[1], sz = _ground.StarDir[2], best = double.MinValue, so = Math.Sin(0.35), cs = Math.Cos(0.35);
            for (int pole = 0; pole < 2; pole++)
                for (int k = 0; k < 360; k++)
                {
                    double sgn = pole == 0 ? 1 : -1, a0 = k * Math.PI / 180, ca = Math.Cos(a0), sa = Math.Sin(a0);
                    double dx = sgn * ax * cs + (ux * ca + vx * sa) * so, dy = sgn * ay * cs + (uy * ca + vy * sa) * so, dz = sgn * az * cs + (uz * ca + vz * sa) * so;
                    double night = -(dx * sx + dy * sy + dz * sz); if (night > best) { best = night; x = dx; y = dy; z = dz; }
                }
            return best > 0;
        }

        private void DrawAurora(Mat4 view, Mat4 proj, double cx, double cy, double cz, int w, int h, double time)
        {
            if (_ground == null || !_ground.Solid || _wCore == null || _wCore.Field < 0.05 || _ground.StarDir == null) return;
            double R = _ground.Radius, field = Math.Min(3, _wCore.Field);
            double ax, ay, az, ux, uy, uz, vx, vy, vz; AuroraAxes(out ax, out ay, out az, out ux, out uy, out uz, out vx, out vy, out vz);
            double sx = _ground.StarDir[0], sy = _ground.StarDir[1], sz = _ground.StarDir[2];
            const int Cols = 360, Rows = 14; int n = 0, need = 2 * Cols * Rows; if (_auroraV.Length < need) _auroraV = new StarVertex[need];
            float t = (float)(time * 0.05);
            for (int pole = 0; pole < 2; pole++)
            {
                double sgn = pole == 0 ? 1 : -1;
                for (int k = 0; k < Cols; k++)
                {
                    double az0 = k * 2 * Math.PI / Cols;
                    // the ring's colatitude folds and drifts (slow waves round it): curtains, not a perfect circle
                    double fold = 0.035 * Math.Sin(az0 * 5 + t * 1.3) + 0.02 * Math.Sin(az0 * 13 - t * 2.1) + 0.012 * Math.Sin(az0 * 29 + t * 3.7);
                    double co = 0.35 + fold, so = Math.Sin(co), cs = Math.Cos(co), ca = Math.Cos(az0), sa = Math.Sin(az0);
                    double dx = sgn * ax * cs + (ux * ca + vx * sa) * so, dy = sgn * ay * cs + (uy * ca + vy * sa) * so, dz = sgn * az * cs + (uz * ca + vz * sa) * so;
                    double night = -(dx * sx + dy * sy + dz * sz); if (night < -0.15) continue;            // (the day side's light drowns it)
                    float dark = (float)Math.Min(1, (night + 0.15) / 0.35);
                    float bright = (float)(field * dark * (0.55 + 0.45 * Math.Sin(az0 * 7 - t * 2.9) * Math.Sin(az0 * 3 + t)));   // (brighter and dimmer stretches along it, moving)
                    if (bright <= 0.02f) continue;
                    for (int r = 0; r < Rows; r++)
                    {
                        double up = 100 + 200 * r / (double)(Rows - 1), hk = R + up; float hi = (float)(r / (double)(Rows - 1));
                        // green low, red high, fading to the top
                        float cr = 0.25f + 0.75f * hi * hi, cg = 1f - 0.75f * hi, cb = 0.45f - 0.3f * hi, a = Math.Min(0.8f, bright * (1 - 0.7f * hi) * 0.7f);
                        _auroraV[n++] = new StarVertex { X = (float)(dx * hk - cx), Y = (float)(dy * hk - cy), Z = (float)(dz * hk - cz), Size = (float)(2 * Math.PI * R * so / Cols * 4.5), R = cr * a, G = cg * a, B = cb * a, A = 1 };
                    }
                }
            }
            if (n == 0) return;
            if (_auroraBuf == null || _auroraCap < n) { if (_auroraBuf != null) _auroraBuf.Dispose(); _auroraCap = need; _auroraBuf = new UploadBuffer(_gpu.Device, (long)_auroraCap * Stride); }
            _auroraBuf.Write(_auroraV, n);
            var right = new Vec3(view.M11, view.M21, view.M31); var upv = new Vec3(view.M12, view.M22, view.M32);
            float sky0 = _sky, lz = _lens[2]; _sky = 1; _lens[2] = 0;
            DrawPoints(_auroraBuf, n, view * proj, right, upv, 1f, 0.0008f, w, h, time);
            _sky = sky0; _lens[2] = lz;
        }
    }
}
