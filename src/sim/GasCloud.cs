// Universe · simulation · gas that moves (ENGINE-REVAMP S4): a cloud of gas as particles (smoothed-particle hydrodynamics), each
// a parcel with its mass, place, speed and heat, in its cloud's own frame. Written from the laws: its density the parcels near it
// weighed by a smooth kernel (the cubic spline); its pressure the ideal gas's, P = (gamma - 1) rho u; the push of pressure between
// each two parcels and its heating by compression, exactly opposite on each (Monaghan's symmetric form), with an artificial
// viscosity where they rush together so a shock is a thin hot wall; its own gravity, every parcel pulling every other (softened
// over a parcel's size); heating by the stars' real light and cooling by its own glow, toward the warmth they balance at. Stepped
// kick, drift, kick (leapfrog) in fixed sub-steps short enough that no sound outruns a parcel's size (the Courant condition), a
// whole number of them each world tick, every sum in the same order: the same cloud on every machine, and a replay moves it alike.
// Units inside: parsecs, solar masses, millions of years (G = 4.4985e-3; 1 km/s = 1.0227 pc a Myr).
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class GasCloud
    {
        public const double G = 4.4985e-3;                           // pc^3 / (Msun Myr^2)
        public const double Gamma = 5.0 / 3;
        private const double KmS = 1.0227;                           // pc a Myr in a km/s
        private const double KPerU = (2.0 / 3) * 121.21 / (KmS * KmS);   // kelvin per unit of u ((pc/Myr)^2), for mean weight 1: T = KPerU mu u
        public double Mu = 1.27;                                     // mean molecular weight (neutral atomic gas; 0.6 ionised, 2.33 molecular)
        public bool Gravity = true, Cooling = true;
        /// <summary>The warmth the starlight here would hold the gas at (K), and how fast it gets there at 10^4 K (Myr).</summary>
        public double HeatToK = 10, CoolTimeAt1e4 = 0.1;

        public int N { get; private set; }
        public double[] X, Y, Z, Vx, Vy, Vz, M, U, H, Rho, P;
        private double[] _ax, _ay, _az, _du, _cs, _vsig;   // (_vsig: the fastest signal between a parcel and its neighbours, for its step)
        /// <summary>The cloud's own time (Myr) and how many sub-steps it has taken.</summary>
        public double T; public long Steps;
        private const double Eta = 1.2, Alpha = 1, Beta = 2, Courant = 0.3;
        private const int MostSubsteps = 4096;

        public GasCloud(int n)
        {
            N = n; X = new double[n]; Y = new double[n]; Z = new double[n]; Vx = new double[n]; Vy = new double[n]; Vz = new double[n];
            M = new double[n]; U = new double[n]; H = new double[n]; Rho = new double[n]; P = new double[n];
            _ax = new double[n]; _ay = new double[n]; _az = new double[n]; _du = new double[n]; _cs = new double[n]; _vsig = new double[n];
        }
        /// <summary>Kelvin from a parcel's heat, and back.</summary>
        public double TempK(int i) { return KPerU * Mu * U[i]; }
        public double UFromK(double k) { return k / (KPerU * Mu); }

        // ── the kernel (cubic spline, reaching two smoothing lengths) and its slope ──
        private static double W(double r, double h) { double q = r / h, s = 1 / (Math.PI * h * h * h); if (q < 1) return s * (1 - 1.5 * q * q + 0.75 * q * q * q); if (q < 2) { double t = 2 - q; return s * 0.25 * t * t * t; } return 0; }
        private static double DW(double r, double h) { double q = r / h, s = 1 / (Math.PI * h * h * h * h); if (q < 1) return s * (-3 * q + 2.25 * q * q); if (q < 2) { double t = 2 - q; return s * -0.75 * t * t; } return 0; }

        // ── the neighbour grid: cells two of the largest smoothing lengths wide, each parcel's index in its cell's run, in index order ──
        private int[] _order, _cellStart, _cellCount; private long[] _cellKey; private double _cell, _ox, _oy, _oz; private int _nc;
        private void Grid()
        {
            double hmax = 0, minx = double.MaxValue, miny = double.MaxValue, minz = double.MaxValue;
            for (int i = 0; i < N; i++) { hmax = Math.Max(hmax, H[i]); minx = Math.Min(minx, X[i]); miny = Math.Min(miny, Y[i]); minz = Math.Min(minz, Z[i]); }
            _cell = Math.Max(1e-9, 2 * hmax); _ox = minx; _oy = miny; _oz = minz;
            var keys = new long[N]; if (_order == null || _order.Length != N) _order = new int[N];
            for (int i = 0; i < N; i++) { keys[i] = Key(Cx(X[i]), Cy(Y[i]), Cz(Z[i])) * N + i; _order[i] = i; }   // (the index breaks every tie: the same order everywhere)
            Array.Sort(keys, _order);
            var ck = new List<long>(); var cs = new List<int>(); var cc = new List<int>();
            for (int k = 0; k < N; k++) { long c = keys[k] / N; if (ck.Count == 0 || ck[ck.Count - 1] != c) { ck.Add(c); cs.Add(k); cc.Add(0); } cc[cc.Count - 1]++; }
            _cellKey = ck.ToArray(); _cellStart = cs.ToArray(); _cellCount = cc.ToArray(); _nc = _cellKey.Length;
        }
        private long Cx(double x) { return (long)Math.Floor((x - _ox) / _cell); }
        private long Cy(double y) { return (long)Math.Floor((y - _oy) / _cell); }
        private long Cz(double z) { return (long)Math.Floor((z - _oz) / _cell); }
        private static long Key(long x, long y, long z) { return ((x & 0xFFFFF) << 40) | ((y & 0xFFFFF) << 20) | (z & 0xFFFFF); }
        private int FindCell(long key) { int lo = 0, hi = _nc - 1; while (lo <= hi) { int m = (lo + hi) >> 1; if (_cellKey[m] < key) lo = m + 1; else if (_cellKey[m] > key) hi = m - 1; else return m; } return -1; }
        // every parcel near i (within the grid's 27 cells), in the grid's order, handed to f
        private void Near(int i, Action<int> f)
        {
            long cx = Cx(X[i]), cy = Cy(Y[i]), cz = Cz(Z[i]);
            for (long a = -1; a <= 1; a++) for (long b = -1; b <= 1; b++) for (long c = -1; c <= 1; c++)
            {
                int ci = FindCell(Key(cx + a, cy + b, cz + c)); if (ci < 0) continue;
                for (int k = _cellStart[ci], e = k + _cellCount[ci]; k < e; k++) f(_order[k]);
            }
        }

        // ── one evaluation: density, pressure, the forces and heating between parcels, gravity ──
        private void Forces()
        {
            Grid();
            for (int i = 0; i < N; i++)
            {
                double rho = 0; int ii = i; Near(i, j => { double dx = X[ii] - X[j], dy = Y[ii] - Y[j], dz = Z[ii] - Z[j]; double r = Math.Sqrt(dx * dx + dy * dy + dz * dz); rho += M[j] * 0.5 * (W(r, H[ii]) + W(r, H[j])); });   // (the kernel averaged over both parcels' sizes, as in the forces: Hernquist and Katz, so energy and momentum are kept)
                Rho[i] = Math.Max(1e-30, rho);
            }
            for (int i = 0; i < N; i++) { P[i] = (Gamma - 1) * Rho[i] * U[i]; _cs[i] = Math.Sqrt(Gamma * P[i] / Rho[i]); _ax[i] = _ay[i] = _az[i] = _du[i] = 0; _vsig[i] = _cs[i]; }
            for (int i = 0; i < N; i++)
            {
                int ii = i; double pi = P[i] / (Rho[i] * Rho[i]);
                Near(i, j =>
                {
                    if (j == ii) return;
                    double dx = X[ii] - X[j], dy = Y[ii] - Y[j], dz = Z[ii] - Z[j], r2 = dx * dx + dy * dy + dz * dz, r = Math.Sqrt(r2), h = 0.5 * (H[ii] + H[j]);
                    if (r >= 2 * Math.Max(H[ii], H[j]) || r <= 0) return;
                    double dvx = Vx[ii] - Vx[j], dvy = Vy[ii] - Vy[j], dvz = Vz[ii] - Vz[j], vr = dvx * dx + dvy * dy + dvz * dz, visc = 0;
                    double sig = _cs[ii] + _cs[j] - 3 * Math.Min(0, vr / r); if (sig > _vsig[ii]) _vsig[ii] = sig;   // (Monaghan's signal speed: a cold parcel by a hot one steps as fast as the hot one's sound)
                    if (vr < 0) { double mu = h * vr / (r2 + 0.01 * h * h), c = 0.5 * (_cs[ii] + _cs[j]), rh = 0.5 * (Rho[ii] + Rho[j]); visc = (-Alpha * c * mu + Beta * mu * mu) / rh; }
                    double f = M[j] * (pi + P[j] / (Rho[j] * Rho[j]) + visc) * 0.5 * (DW(r, H[ii]) + DW(r, H[j])) / r;   // (the slope averaged the same way)
                    _ax[ii] -= f * dx; _ay[ii] -= f * dy; _az[ii] -= f * dz;
                    _du[ii] += 0.5 * f * vr;
                });
            }
            if (Gravity)
            {
                for (int i = 0; i < N; i++)
                    for (int j = i + 1; j < N; j++)
                    {
                        double dx = X[j] - X[i], dy = Y[j] - Y[i], dz = Z[j] - Z[i], e = 0.5 * (H[i] + H[j]), r2 = dx * dx + dy * dy + dz * dz + e * e, inv = 1 / (r2 * Math.Sqrt(r2));
                        double fi = G * M[j] * inv, fj = G * M[i] * inv;
                        _ax[i] += fi * dx; _ay[i] += fi * dy; _az[i] += fi * dz; _ax[j] -= fj * dx; _ay[j] -= fj * dy; _az[j] -= fj * dz;
                    }
            }
        }
        // each parcel's smoothing length from its density (about 32 neighbours)
        private void Smooth() { for (int i = 0; i < N; i++) H[i] = Eta * DetMath.Cbrt(M[i] / Math.Max(1e-30, Rho[i])); }

        /// <summary>Sets every parcel's smoothing length and density from where they are (call once after placing them).</summary>
        public void Settle(double h0)
        {
            for (int i = 0; i < N; i++) H[i] = h0;
            for (int k = 0; k < 3; k++) { Forces(); Smooth(); }
            Forces();
        }

        /// <summary>The sub-step the Courant condition allows now (Myr): no sound or speed crosses a parcel's size in less than three.</summary>
        public double StepLimit()
        {
            double dt = double.MaxValue;
            for (int i = 0; i < N; i++) { double c = Math.Sqrt(Gamma * (Gamma - 1) * Math.Max(0, U[i])); dt = Math.Min(dt, Courant * H[i] / Math.Max(1e-12, Math.Max(_vsig[i], 2 * c))); double a = Math.Sqrt(_ax[i] * _ax[i] + _ay[i] * _ay[i] + _az[i] * _az[i]); if (a > 0) dt = Math.Min(dt, Courant * Math.Sqrt(H[i] / a)); }   // (its sound speed from its heat now; and never so long a step that its push carries it past its size)
            return dt;
        }

        /// <summary>Carries the cloud on by <paramref name="myr"/>, each sub-step within the Courant limit as it stands at that sub-step (so
        /// gas a blast is speeding up never outruns its step); deterministic, as the limit is the state's. At most 4096 a call: past that the
        /// last ones are longer (coarser, never slower than its frame).</summary>
        public void Advance(double myr) { Advance(myr, MostSubsteps); }
        /// <summary>The same with at most <paramref name="most"/> sub-steps (the world's tick holds each cloud to a few: at a fast time speed the
        /// gas is stepped coarser, never the frame slower).</summary>
        public void Advance(double myr, int most)
        {
            if (myr <= 0 || N == 0) return;
            double left = myr; int taken = 0; int cap = Math.Max(1, Math.Min(most, MostSubsteps));
            while (left > 1e-15)
            {
                double dt = taken >= cap - 1 ? left : Math.Min(left, StepLimit()); left -= dt; taken++;
                for (int i = 0; i < N; i++) { Vx[i] += _ax[i] * dt * 0.5; Vy[i] += _ay[i] * dt * 0.5; Vz[i] += _az[i] * dt * 0.5; U[i] = Math.Max(1e-12, U[i] + _du[i] * dt * 0.5); }
                for (int i = 0; i < N; i++) { X[i] += Vx[i] * dt; Y[i] += Vy[i] * dt; Z[i] += Vz[i] * dt; }
                Forces(); Smooth();
                for (int i = 0; i < N; i++) { Vx[i] += _ax[i] * dt * 0.5; Vy[i] += _ay[i] * dt * 0.5; Vz[i] += _az[i] * dt * 0.5; U[i] = Math.Max(1e-12, U[i] + _du[i] * dt * 0.5); }
                if (Cooling) Heat(dt);
                T += dt; Steps++;
            }
        }
        // its glow and the starlight: each parcel's heat drawn toward the warmth they balance at, fastest when hot (radiative cooling
        // grows with temperature), an exact exponential approach so a step of any length lands the same
        private void Heat(double dt)
        {
            double ueq = UFromK(HeatToK);
            for (int i = 0; i < N; i++)
            {
                double tk = Math.Max(10, TempK(i)), tcool = CoolTimeAt1e4 * DetMath.Pow(1e4 / tk, 0.7) * (1 / Math.Max(1e-3, Rho[i]));   // (denser gas cools faster)
                U[i] = ueq + (U[i] - ueq) * DetMath.Exp(-dt / Math.Max(1e-9, tcool));
            }
        }

        /// <summary>Takes these parcels out of the gas (a star made of them), keeping the rest in their order.</summary>
        public void Remove(System.Collections.Generic.HashSet<int> gone)
        {
            if (gone == null || gone.Count == 0) return;
            int n = N - gone.Count; var g = new GasCloud(n) { T = T, Steps = Steps, Mu = Mu, Gravity = Gravity, Cooling = Cooling, HeatToK = HeatToK, CoolTimeAt1e4 = CoolTimeAt1e4 }; int k = 0;
            for (int i = 0; i < N; i++) if (!gone.Contains(i)) { g.X[k] = X[i]; g.Y[k] = Y[i]; g.Z[k] = Z[i]; g.Vx[k] = Vx[i]; g.Vy[k] = Vy[i]; g.Vz[k] = Vz[i]; g.M[k] = M[i]; g.U[k] = U[i]; g.H[k] = H[i]; k++; }
            N = n; X = g.X; Y = g.Y; Z = g.Z; Vx = g.Vx; Vy = g.Vy; Vz = g.Vz; M = g.M; U = g.U; H = g.H; Rho = g.Rho; P = g.P; _ax = g._ax; _ay = g._ay; _az = g._az; _du = g._du; _cs = g._cs; _vsig = g._vsig;
            if (N > 0) Forces();
        }
        /// <summary>The parcels within <paramref name="r"/> of parcel i (i itself first).</summary>
        public System.Collections.Generic.List<int> Within(int i, double r)
        {
            var l = new System.Collections.Generic.List<int> { i }; int ii = i; double r2 = r * r;
            Grid(); Near(i, j => { if (j == ii) return; double dx = X[ii] - X[j], dy = Y[ii] - Y[j], dz = Z[ii] - Z[j]; if (dx * dx + dy * dy + dz * dz <= r2) l.Add(j); });
            return l;
        }

        // ── what it holds, for checks and for its stand-in far away ──
        public double Mass() { double m = 0; for (int i = 0; i < N; i++) m += M[i]; return m; }
        public void Centre(out double x, out double y, out double z) { double m = 0; x = y = z = 0; for (int i = 0; i < N; i++) { x += M[i] * X[i]; y += M[i] * Y[i]; z += M[i] * Z[i]; m += M[i]; } x /= m; y /= m; z /= m; }
        public double Energy()
        {
            double e = 0;
            for (int i = 0; i < N; i++) e += M[i] * (0.5 * (Vx[i] * Vx[i] + Vy[i] * Vy[i] + Vz[i] * Vz[i]) + U[i]);
            if (Gravity) for (int i = 0; i < N; i++) for (int j = i + 1; j < N; j++) { double dx = X[j] - X[i], dy = Y[j] - Y[i], dz = Z[j] - Z[i], e2 = 0.5 * (H[i] + H[j]); e -= G * M[i] * M[j] / Math.Sqrt(dx * dx + dy * dy + dz * dz + e2 * e2); }
            return e;
        }
        /// <summary>The Jeans mass for gas at this temperature and density (solar masses; density in Msun per pc^3).</summary>
        public double JeansMass(double tempK, double rho) { double cs2 = Gamma * (Gamma - 1) * UFromK(tempK); return DetMath.Pow(Math.PI, 2.5) / 6 * DetMath.Pow(cs2, 1.5) / (DetMath.Pow(G, 1.5) * Math.Sqrt(rho)); }

        // ── saved with the world ──
        public void Write(System.IO.BinaryWriter o)
        {
            o.Write(N); o.Write(T); o.Write(Steps); o.Write(Mu); o.Write(Gravity); o.Write(Cooling); o.Write(HeatToK); o.Write(CoolTimeAt1e4);
            for (int i = 0; i < N; i++) { o.Write(X[i]); o.Write(Y[i]); o.Write(Z[i]); o.Write(Vx[i]); o.Write(Vy[i]); o.Write(Vz[i]); o.Write(M[i]); o.Write(U[i]); o.Write(H[i]); }
            // (the last pushes, heating and densities as they were worked out: a cloud read back goes on exactly as the one saved)
            for (int i = 0; i < N; i++) { o.Write(_ax[i]); o.Write(_ay[i]); o.Write(_az[i]); o.Write(_du[i]); o.Write(_vsig[i]); o.Write(Rho[i]); o.Write(P[i]); o.Write(_cs[i]); }
        }
        public static GasCloud Read(System.IO.BinaryReader r)
        {
            var g = new GasCloud(r.ReadInt32()); g.T = r.ReadDouble(); g.Steps = r.ReadInt64(); g.Mu = r.ReadDouble(); g.Gravity = r.ReadBoolean(); g.Cooling = r.ReadBoolean(); g.HeatToK = r.ReadDouble(); g.CoolTimeAt1e4 = r.ReadDouble();
            for (int i = 0; i < g.N; i++) { g.X[i] = r.ReadDouble(); g.Y[i] = r.ReadDouble(); g.Z[i] = r.ReadDouble(); g.Vx[i] = r.ReadDouble(); g.Vy[i] = r.ReadDouble(); g.Vz[i] = r.ReadDouble(); g.M[i] = r.ReadDouble(); g.U[i] = r.ReadDouble(); g.H[i] = r.ReadDouble(); }
            for (int i = 0; i < g.N; i++) { g._ax[i] = r.ReadDouble(); g._ay[i] = r.ReadDouble(); g._az[i] = r.ReadDouble(); g._du[i] = r.ReadDouble(); g._vsig[i] = r.ReadDouble(); g.Rho[i] = r.ReadDouble(); g.P[i] = r.ReadDouble(); g._cs[i] = r.ReadDouble(); }
            return g;
        }
    }
}
