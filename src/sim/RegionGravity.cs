// Universe · simulation · the stars round you moving by gravity (S2, the open galaxy region): each real star near the camera a
// body pulled by every other (a Barnes-Hut tree: near ones star by star, far clumps as their middle and mass) and by the rest of the
// galaxy, which stands in as a smooth disc (Miyamoto-Nagai), bulge (Hernquist) and halo (logarithmic). Units: kiloparsecs, solar
// masses, millions of years. Stepped by leapfrog in sub-steps no longer than a two-hundredth of the quickest orbit (four a tick at most), the pulls worked out on every core; with gravity off,
// straight on. Deterministic (the tree built and walked in the same order everywhere) and saved exactly.
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class RegionGravity
    {
        public const double G = 4.4985e-12;                     // kpc^3 / (Msun Myr^2)
        public const double KmS = 1.0227e-3;                    // kpc a Myr in a km/s
        /// <summary>The galaxy the stars move in (the rest of it, smooth): disc, bulge and halo.</summary>
        public double DiscMass = 5e10, DiscA = 3, DiscB = 0.3, BulgeMass = 1e10, BulgeC = 0.5, HaloV = 200 * KmS, HaloCore = 12;
        public double Theta = 0.6, Soft = 1e-4;                 // the tree's opening angle; softening (0.1 pc)
        public const int MostSubsteps = 4;   // (a tick's most: at a fast time speed the steps grow, never the frame)

        public int N { get; private set; }
        public double[] X, Y, Z, Vx, Vy, Vz, M;
        private double[] _ax, _ay, _az;
        public double T; public long Steps;

        public RegionGravity(int n)
        {
            N = n; X = new double[n]; Y = new double[n]; Z = new double[n]; Vx = new double[n]; Vy = new double[n]; Vz = new double[n]; M = new double[n];
            _ax = new double[n]; _ay = new double[n]; _az = new double[n];
        }

        /// <summary>The smooth galaxy's pull at a place (kpc/Myr^2), and its potential (kpc^2/Myr^2).</summary>
        public void Smooth(double x, double y, double z, out double ax, out double ay, out double az, out double phi)
        {
            // the disc in x-z, y its axis (as the galaxy's local frame has it)
            double R2 = x * x + z * z, zb = Math.Sqrt(y * y + DiscB * DiscB), s = DiscA + zb, d2 = R2 + s * s, d = Math.Sqrt(d2), k = G * DiscMass / (d2 * d);
            ax = -k * x; az = -k * z; ay = -k * y * s / zb; phi = -G * DiscMass / d;
            double r = Math.Sqrt(R2 + y * y), rc = r + BulgeC, kb = G * BulgeMass / (rc * rc * Math.Max(1e-12, r));
            ax -= kb * x; ay -= kb * y; az -= kb * z; phi -= G * BulgeMass / rc;
            double h2 = r * r + HaloCore * HaloCore, kh = HaloV * HaloV / h2;
            ax -= kh * x; ay -= kh * y; az -= kh * z; phi += 0.5 * HaloV * HaloV * DetMath.Log(h2);
        }
        /// <summary>The speed of a circular orbit in the plane at radius R (kpc/Myr), from the smooth galaxy's pull.</summary>
        public double Circular(double R) { double ax, ay, az, p; Smooth(R, 0, 0, out ax, out ay, out az, out p); return Math.Sqrt(Math.Max(0, -ax * R)); }

        // ── the tree: cells of eight, each with its mass and middle, built in the stars' order ──
        private int[] _child; private double[] _cx, _cy, _cz, _half, _cm, _mx, _my, _mz; private int _cells; private int[] _leaf;
        private int NewCell(double x, double y, double z, double h)
        {
            if (_cells >= _cx.Length) Grow();
            int c = _cells++; _cx[c] = x; _cy[c] = y; _cz[c] = z; _half[c] = h; _cm[c] = 0; _mx[c] = _my[c] = _mz[c] = 0; _leaf[c] = -1;
            for (int k = 0; k < 8; k++) _child[c * 8 + k] = -1; return c;
        }
        private void Grow()
        {
            int n = Math.Max(64, _cx.Length * 2);
            Array.Resize(ref _cx, n); Array.Resize(ref _cy, n); Array.Resize(ref _cz, n); Array.Resize(ref _half, n); Array.Resize(ref _cm, n);
            Array.Resize(ref _mx, n); Array.Resize(ref _my, n); Array.Resize(ref _mz, n); Array.Resize(ref _leaf, n); Array.Resize(ref _child, n * 8);
        }
        private void Build()
        {
            if (_cx == null) { _cx = new double[0]; _cy = new double[0]; _cz = new double[0]; _half = new double[0]; _cm = new double[0]; _mx = new double[0]; _my = new double[0]; _mz = new double[0]; _leaf = new int[0]; _child = new int[0]; }
            _cells = 0;
            double lo = double.MaxValue, hi = double.MinValue;
            for (int i = 0; i < N; i++) { lo = Math.Min(lo, Math.Min(X[i], Math.Min(Y[i], Z[i]))); hi = Math.Max(hi, Math.Max(X[i], Math.Max(Y[i], Z[i]))); }
            double mid = 0.5 * (lo + hi), h = Math.Max(1e-6, 0.5 * (hi - lo)) * 1.0001;
            NewCell(mid, mid, mid, h);
            for (int i = 0; i < N; i++) Insert(0, i, 0);
            Sum(0);
        }
        private int Oct(int c, int i) { return (X[i] >= _cx[c] ? 1 : 0) | (Y[i] >= _cy[c] ? 2 : 0) | (Z[i] >= _cz[c] ? 4 : 0); }
        private void Insert(int c, int i, int depth)
        {
            while (true)
            {
                if (_leaf[c] == -1 && IsEmpty(c)) { _leaf[c] = i; return; }
                if (_leaf[c] >= 0)
                {
                    int j = _leaf[c]; _leaf[c] = -2;                                      // (a cell that held one star now holds cells)
                    if (depth > 40) { _leaf[c] = j; return; }                             // (two stars at one place: kept as one, their pulls still from the cell)
                    PushDown(c, j);
                }
                int o = Oct(c, i), ch = _child[c * 8 + o];
                if (ch < 0) { double q = _half[c] * 0.5; ch = NewCell(_cx[c] + ((o & 1) != 0 ? q : -q), _cy[c] + ((o & 2) != 0 ? q : -q), _cz[c] + ((o & 4) != 0 ? q : -q), q); _child[c * 8 + o] = ch; _leaf[ch] = i; return; }
                c = ch; depth++;
            }
        }
        private bool IsEmpty(int c) { for (int k = 0; k < 8; k++) if (_child[c * 8 + k] >= 0) return false; return true; }
        private void PushDown(int c, int j)
        {
            int o = Oct(c, j); double q = _half[c] * 0.5;
            int ch = NewCell(_cx[c] + ((o & 1) != 0 ? q : -q), _cy[c] + ((o & 2) != 0 ? q : -q), _cz[c] + ((o & 4) != 0 ? q : -q), q); _child[c * 8 + o] = ch; _leaf[ch] = j;
        }
        private void Sum(int c)
        {
            if (_leaf[c] >= 0) { int i = _leaf[c]; _cm[c] = M[i]; _mx[c] = X[i]; _my[c] = Y[i]; _mz[c] = Z[i]; return; }
            double m = 0, x = 0, y = 0, z = 0;
            for (int k = 0; k < 8; k++) { int ch = _child[c * 8 + k]; if (ch < 0) continue; Sum(ch); m += _cm[ch]; x += _cm[ch] * _mx[ch]; y += _cm[ch] * _my[ch]; z += _cm[ch] * _mz[ch]; }
            _cm[c] = m; if (m > 0) { _mx[c] = x / m; _my[c] = y / m; _mz[c] = z / m; }
        }
        // one star's pull from the tree (its own stack: every core walks at once, each star's sum in the same order as ever)
        private void TreePull(int i, ref double ax, ref double ay, ref double az)
        {
            var walk = new int[64 * 8]; int top = 0; walk[top++] = 0; double t2 = Theta * Theta, e2 = Soft * Soft;
            while (top > 0)
            {
                int c = walk[--top]; if (_cm[c] <= 0) continue;
                double dx = _mx[c] - X[i], dy = _my[c] - Y[i], dz = _mz[c] - Z[i], r2 = dx * dx + dy * dy + dz * dz, s = 2 * _half[c];
                if (_leaf[c] >= 0 || s * s < t2 * r2)
                {
                    if (_leaf[c] == i) continue;
                    double rr = r2 + e2, k = G * _cm[c] / (rr * Math.Sqrt(rr)); ax += k * dx; ay += k * dy; az += k * dz; continue;
                }
                for (int k = 7; k >= 0; k--) { int ch = _child[c * 8 + k]; if (ch >= 0) walk[top++] = ch; }
            }
        }

        private void Forces(bool pull)
        {
            if (!pull) { Array.Clear(_ax, 0, N); Array.Clear(_ay, 0, N); Array.Clear(_az, 0, N); return; }
            if (N > 1) Build();
            Jobs.For(N, i =>
            {
                double ax, ay, az, p; Smooth(X[i], Y[i], Z[i], out ax, out ay, out az, out p);
                if (N > 1) TreePull(i, ref ax, ref ay, ref az);
                _ax[i] = ax; _ay[i] = ay; _az[i] = az;
            });
        }
        private bool _ready;

        /// <summary>Carries the stars on by <paramref name="myr"/>, in sub-steps of at most a two-hundredth of the quickest orbit here
        /// (at most 64: past that the steps are longer); <paramref name="pull"/> false: gravity off, straight on.</summary>
        public void Advance(double myr, bool pull)
        {
            if (myr <= 0 || N == 0) return;
            if (!_ready) { Forces(pull); _ready = true; }
            double quick = double.MaxValue;
            for (int i = 0; i < N; i++) { double R = Math.Sqrt(X[i] * X[i] + Y[i] * Y[i] + Z[i] * Z[i]) + 0.05, v = Math.Max(1e-6, Circular(R)); quick = Math.Min(quick, 2 * Math.PI * R / v); }
            int n = (int)Math.Min(MostSubsteps, Math.Max(1, Math.Ceiling(myr / (quick / 200)))); double dt = myr / n;
            for (int s = 0; s < n; s++)
            {
                for (int i = 0; i < N; i++) { Vx[i] += _ax[i] * dt * 0.5; Vy[i] += _ay[i] * dt * 0.5; Vz[i] += _az[i] * dt * 0.5; X[i] += Vx[i] * dt; Y[i] += Vy[i] * dt; Z[i] += Vz[i] * dt; }
                Forces(pull);
                for (int i = 0; i < N; i++) { Vx[i] += _ax[i] * dt * 0.5; Vy[i] += _ay[i] * dt * 0.5; Vz[i] += _az[i] * dt * 0.5; }
                T += dt; Steps++;
            }
        }

        /// <summary>The stars' energy: moving, in the smooth galaxy, and pulling each other (for checks).</summary>
        public double Energy()
        {
            double e = 0;
            for (int i = 0; i < N; i++) { double ax, ay, az, p; Smooth(X[i], Y[i], Z[i], out ax, out ay, out az, out p); e += M[i] * (0.5 * (Vx[i] * Vx[i] + Vy[i] * Vy[i] + Vz[i] * Vz[i]) + p); }
            for (int i = 0; i < N; i++) for (int j = i + 1; j < N; j++) { double dx = X[j] - X[i], dy = Y[j] - Y[i], dz = Z[j] - Z[i]; e -= G * M[i] * M[j] / Math.Sqrt(dx * dx + dy * dy + dz * dz + Soft * Soft); }
            return e;
        }

        // ── saved exactly ──
        public void Write(System.IO.BinaryWriter o)
        {
            o.Write(N); o.Write(T); o.Write(Steps); o.Write(DiscMass); o.Write(DiscA); o.Write(DiscB); o.Write(BulgeMass); o.Write(BulgeC); o.Write(HaloV); o.Write(HaloCore); o.Write(Theta); o.Write(Soft);
            for (int i = 0; i < N; i++) { o.Write(X[i]); o.Write(Y[i]); o.Write(Z[i]); o.Write(Vx[i]); o.Write(Vy[i]); o.Write(Vz[i]); o.Write(M[i]); o.Write(_ax[i]); o.Write(_ay[i]); o.Write(_az[i]); }
            o.Write(_ready);
        }
        public static RegionGravity Read(System.IO.BinaryReader r)
        {
            var g = new RegionGravity(r.ReadInt32()); g.T = r.ReadDouble(); g.Steps = r.ReadInt64();
            g.DiscMass = r.ReadDouble(); g.DiscA = r.ReadDouble(); g.DiscB = r.ReadDouble(); g.BulgeMass = r.ReadDouble(); g.BulgeC = r.ReadDouble(); g.HaloV = r.ReadDouble(); g.HaloCore = r.ReadDouble(); g.Theta = r.ReadDouble(); g.Soft = r.ReadDouble();
            for (int i = 0; i < g.N; i++) { g.X[i] = r.ReadDouble(); g.Y[i] = r.ReadDouble(); g.Z[i] = r.ReadDouble(); g.Vx[i] = r.ReadDouble(); g.Vy[i] = r.ReadDouble(); g.Vz[i] = r.ReadDouble(); g.M[i] = r.ReadDouble(); g._ax[i] = r.ReadDouble(); g._ay[i] = r.ReadDouble(); g._az[i] = r.ReadDouble(); }
            g._ready = r.ReadBoolean();
            return g;
        }
    }
}
