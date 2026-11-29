// Universe · shell · the universe view, its part: the stars round a feeding black hole in its N-body (one class in several files:
// src/shell/UniverseView.cs is its start). The feeding hole drawn nearest you has the last stars of its swarm (128 at most) put on the
// world's tick in the hole's N-body (sim/HoleSims.cs), each starting on the orbit its record gives it (its size in horizon radii, its
// shape, its phase and its seeded tilt, as the card and the click have it) at its real speed; from then on they swing past each other,
// are flung out, or are torn into streams by the tide, and they are drawn from there; the rest of the swarm stays on the card.
using System;
using Universe.Core;
using Universe.Render;

namespace Universe.Shell
{
    internal sealed partial class UniverseView
    {
        private Extra _holeFor; private UploadBuffer _holeBuf; private int _holeCap; private StarVertex[] _holeVerts = new StarVertex[0];
        private float[] _holeR, _holeG, _holeB;

        // a name as a number the same on every machine (string hashes differ between runtimes): FNV-1a over its characters
        private static ulong NameKey(string s) { ulong h = 14695981039346656037UL; if (s != null) foreach (char c in s) { h ^= c; h *= 1099511628211UL; } return h; }
        /// <summary>How many of a swarm's records the N-body holds (the last ones): the card draws the rest.</summary>
        private int HeldOfSwarm(Extra ex, HoleParts hp) { return ReferenceEquals(ex, _holeFor) && Holes.Swarm != null ? Math.Min(Universe.Sim.HoleSims.MostStars, hp.SwarmN) : 0; }

        // the hole's swarm put in its N-body when it is the nearest feeding hole drawn (once; another let go first)
        private void HoleSwarmFor(Extra ex, HoleParts hp)
        {
            if (ReferenceEquals(ex, _holeFor) && Holes.Swarm != null) return;
            if (_near < 0 || hp.SwarmRecs == null || hp.SwarmN == 0) return;
            _holeFor = ex;
            double rsAu = Physics.HorizonKm(ex.Mass) / 1.495978707e8, gm = Universe.Sim.HoleSwarm.FourPi2 * ex.Mass;
            int held = Math.Min(Universe.Sim.HoleSims.MostStars, hp.SwarmN), first = hp.SwarmN - held;
            var frame = World.Open(World.Open(World.Root, FrameKind.Galaxy, _near), FrameKind.Region, (1L << 41) + (long)(DetMath.Hash(NameKey(ex.Name), 0x401EUL) >> 24));
            var s = new Universe.Sim.HoleSwarm(held + 64) { HoleMass = ex.Mass, Frame = frame.Id };
            _holeR = new float[held]; _holeG = new float[held]; _holeB = new float[held];
            for (int q = 0; q < held; q++)
            {
                var r = hp.SwarmRecs[first + q]; double a = r.X * rsAu, e = Math.Min(0.99, r.Y), M = r.Z, E = M;
                for (int i = 0; i < 12; i++) E -= (E - e * Math.Sin(E) - M) / (1 - e * Math.Cos(E));
                double px = a * (Math.Cos(E) - e), pz = a * Math.Sqrt(1 - e * e) * Math.Sin(E), rr = a * (1 - e * Math.Cos(E)), n = Math.Sqrt(gm / (a * a * a)), Ed = n / (1 - e * Math.Cos(E));
                double vx = -a * Math.Sin(E) * Ed, vz = a * Math.Sqrt(1 - e * e) * Math.Cos(E) * Ed;
                uint seed = BitConverter.ToUInt32(BitConverter.GetBytes(r.Size), 0);
                double inc = Oh01(seed, 1u) * 1.4 - 0.7, node = Oh01(seed, 2u) * 6.2832, peri = Oh01(seed, 3u) * 6.2832;
                double cp = Math.Cos(peri), sp = Math.Sin(peri), ci = Math.Cos(inc), si = Math.Sin(inc), cn = Math.Cos(node), sn = Math.Sin(node);
                Func<double, double, double[]> turn = (ux, uz) => { double x1 = ux * cp - uz * sp, z1 = ux * sp + uz * cp, y2 = z1 * si, z2 = z1 * ci; return new[] { x1 * cn - z2 * sn, y2, x1 * sn + z2 * cn }; };
                var p = turn(px, pz); var v = turn(vx, vz);
                s.Add(p[0], p[1], p[2], v[0], v[1], v[2], 1, 0.00465, first + q);
                _holeR[q] = r.R; _holeG[q] = r.G; _holeB[q] = r.B;
            }
            Holes.Swarm = s;
        }
        private void LetHoleGo() { if (_holeFor != null) { Holes.Swarm = null; _holeFor = null; } }

        // the held stars and streams where the N-body has them, in the hole's frame (horizon radii), through the same placing as the card
        private void DrawHoleSwarm(Extra ex, Mat4 placeVp, Vec3 right, Vec3 up, float sc, int w, int h, double time)
        {
            var s = Holes.Swarm; if (s == null || !ReferenceEquals(ex, _holeFor) || s.N == 0) return;
            double rsAu = Physics.HorizonKm(ex.Mass) / 1.495978707e8; int n = s.N;
            if (_holeVerts.Length < n) _holeVerts = new StarVertex[Math.Max(n, 256)];
            var hp = PartsFor(ex.Pl, ex.Spin); int firstRec = hp.SwarmN - (_holeR != null ? _holeR.Length : 0);
            for (int i = 0; i < n; i++)
            {
                long id = s.Id[i]; float r = 1f, g = 0.55f, b = 0.45f, size = 0.35f;        // (a torn star's stream: red-white gas)
                if (id >= 0) { int q = (int)(id - firstRec); if (q >= 0 && q < _holeR.Length) { r = _holeR[q]; g = _holeG[q]; b = _holeB[q]; } size = 0.6f; }
                _holeVerts[i] = new StarVertex { X = (float)(s.X[i] / rsAu), Y = (float)(s.Y[i] / rsAu), Z = (float)(s.Z[i] / rsAu), Size = size, R = r, G = g, B = b, A = 1 };
            }
            if (_holeBuf == null || _holeCap < n) { if (_holeBuf != null) _holeBuf.Dispose(); _holeCap = Math.Max(n, 256); _holeBuf = new UploadBuffer(_gpu.Device, (long)_holeCap * Stride); }
            _holeBuf.Write(_holeVerts, n);
            DrawPoints(_holeBuf, n, placeVp, right, up, 1f, 0.0018f / sc, w, h, time, 0.03f / sc, 1f);
        }
    }
}
