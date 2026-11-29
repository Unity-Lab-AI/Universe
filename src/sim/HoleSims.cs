// Universe · simulation · the stars round a black hole in its N-body on the world's tick (S3): each star of the hole's swarm a body
// pulled by the hole and by every other star (direct sums, softened, each pair once), stepped by leapfrog in sub-steps no longer than a hundredth of the
// quickest star's turn where it is now (256 a tick at most), so close passes swing stars onto new orbits and some are flung out. A star
// that comes inside its tidal radius, its own radius times the hole's mass over its own to the third, is torn apart: its mass becomes a
// stream of 32 parcels spread by the tide's pull across it, about half bound to fall back, half flung away; what comes within three
// of the hole's horizon radii is swallowed. Units: AU, years, solar masses (G M = 4 pi^2 M). Said as star.disrupted, star.ejected and
// hole.fed; with gravity off, straight on. Deterministic; saved as HOLE.
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class HoleSwarm
    {
        public const double FourPi2 = 39.47841760435743;
        public const double CAuYr = 63241.077;
        public double HoleMass;                                  // solar masses
        public ulong Frame;                                      // the hole's frame
        public int N;
        public double[] X, Y, Z, Vx, Vy, Vz, M, Rsun;            // Rsun: a star's radius in AU (0: a parcel of a stream)
        public long[] Id;                                        // a star's lasting id (its slot in the swarm); a stream parcel: -(the star's id + 1)
        private double[] _ax, _ay, _az;
        public double T; public long Steps;
        public const int MostSubsteps = 256, StreamParcels = 32, MostBodies = 256;   // (MostBodies: stars and stream parcels together, so the pulls stay cheap)

        public HoleSwarm(int cap) { Grow(cap); }
        private void Grow(int cap)
        {
            Array.Resize(ref X, cap); Array.Resize(ref Y, cap); Array.Resize(ref Z, cap); Array.Resize(ref Vx, cap); Array.Resize(ref Vy, cap); Array.Resize(ref Vz, cap);
            Array.Resize(ref M, cap); Array.Resize(ref Rsun, cap); Array.Resize(ref Id, cap); Array.Resize(ref _ax, cap); Array.Resize(ref _ay, cap); Array.Resize(ref _az, cap);
        }
        public int Add(double x, double y, double z, double vx, double vy, double vz, double m, double rAu, long id)
        {
            if (N >= X.Length) Grow(Math.Max(16, X.Length * 2));
            int i = N++; X[i] = x; Y[i] = y; Z[i] = z; Vx[i] = vx; Vy[i] = vy; Vz[i] = vz; M[i] = m; Rsun[i] = rAu; Id[i] = id; return i;
        }
        private void RemoveAt(int i)
        {
            int last = --N; if (i == last) return;                                    // (the list keeps its order but for the gap, filled from its end)
            for (int k = i; k < last; k++) { X[k] = X[k + 1]; Y[k] = Y[k + 1]; Z[k] = Z[k + 1]; Vx[k] = Vx[k + 1]; Vy[k] = Vy[k + 1]; Vz[k] = Vz[k + 1]; M[k] = M[k + 1]; Rsun[k] = Rsun[k + 1]; Id[k] = Id[k + 1]; _ax[k] = _ax[k + 1]; _ay[k] = _ay[k + 1]; _az[k] = _az[k + 1]; }
        }
        public double HorizonAu { get { return 2 * FourPi2 * HoleMass / (CAuYr * CAuYr); } }

        private void Forces(bool pull)
        {
            if (!pull) { Array.Clear(_ax, 0, N); Array.Clear(_ay, 0, N); Array.Clear(_az, 0, N); return; }
            double gmh = FourPi2 * HoleMass, e2 = 1e-6;
            for (int i = 0; i < N; i++) { double r2 = X[i] * X[i] + Y[i] * Y[i] + Z[i] * Z[i] + e2, k = -gmh / (r2 * Math.Sqrt(r2)); _ax[i] = k * X[i]; _ay[i] = k * Y[i]; _az[i] = k * Z[i]; }
            // each pair once, both ways (in the same order everywhere)
            for (int i = 0; i < N; i++)
                for (int j = i + 1; j < N; j++)
                {
                    double dx = X[j] - X[i], dy = Y[j] - Y[i], dz = Z[j] - Z[i], q2 = dx * dx + dy * dy + dz * dz + e2, inv = FourPi2 / (q2 * Math.Sqrt(q2)), fi = M[j] * inv, fj = M[i] * inv;
                    _ax[i] += fi * dx; _ay[i] += fi * dy; _az[i] += fi * dz; _ax[j] -= fj * dx; _ay[j] -= fj * dy; _az[j] -= fj * dz;
                }
        }
        private double StepLimit()
        {
            double gmh = FourPi2 * HoleMass, dt = double.MaxValue;
            for (int i = 0; i < N; i++) { double r = Math.Sqrt(X[i] * X[i] + Y[i] * Y[i] + Z[i] * Z[i]) + 1e-6; dt = Math.Min(dt, 0.01 * 2 * Math.PI * Math.Sqrt(r * r * r / gmh)); }
            return dt;
        }

        /// <summary>Carries the swarm on by <paramref name="years"/>; what happens is said through the world's events.</summary>
        public void Advance(WorldState w, long tick, double years, bool pull)
        {
            if (years <= 0 || N == 0) return;
            Forces(pull);
            double left = years; int taken = 0;
            while (left > 0 && N > 0)
            {
                double dt = taken >= MostSubsteps - 1 ? left : Math.Min(left, StepLimit()); left -= dt; taken++;
                for (int i = 0; i < N; i++) { Vx[i] += _ax[i] * dt * 0.5; Vy[i] += _ay[i] * dt * 0.5; Vz[i] += _az[i] * dt * 0.5; X[i] += Vx[i] * dt; Y[i] += Vy[i] * dt; Z[i] += Vz[i] * dt; }
                Forces(pull);
                for (int i = 0; i < N; i++) { Vx[i] += _ax[i] * dt * 0.5; Vy[i] += _ay[i] * dt * 0.5; Vz[i] += _az[i] * dt * 0.5; }
                T += dt; Steps++;
                int was = N; Fates(w, tick); if (N != was) Forces(pull);                   // (torn, swallowed or flung: the pulls again)
            }
        }

        // what the hole does to them: torn past the tide, swallowed at the horizon, flung out for good
        private void Fates(WorldState w, long tick)
        {
            double gmh = FourPi2 * HoleMass, swallow = 3 * HorizonAu, fed = 0;
            for (int i = N - 1; i >= 0; i--)
            {
                double r = Math.Sqrt(X[i] * X[i] + Y[i] * Y[i] + Z[i] * Z[i]);
                if (r < swallow) { fed += M[i]; if (Rsun[i] > 0 && w != null) w.Events.Emit(tick, "star.swallowed", WorldValue.OfId(Frame), WorldValue.Of(Id[i]), WorldValue.Of(M[i])); RemoveAt(i); continue; }
                if (Rsun[i] > 0)
                {
                    double rt = Rsun[i] * DetMath.Cbrt(HoleMass / Math.Max(1e-3, M[i]));
                    if (r < rt) { Disrupt(w, tick, i, r); continue; }
                }
                double v2 = Vx[i] * Vx[i] + Vy[i] * Vy[i] + Vz[i] * Vz[i], e = 0.5 * v2 - gmh / r;
                if (e > 0 && r > 1e6 && (X[i] * Vx[i] + Y[i] * Vy[i] + Z[i] * Vz[i]) > 0)   // (unbound, far and going: gone from the hole for good)
                {
                    if (Rsun[i] > 0 && w != null) w.Events.Emit(tick, "star.ejected", WorldValue.OfId(Frame), WorldValue.Of(Id[i]), WorldValue.Of(Math.Sqrt(v2) * 4.7404));
                    RemoveAt(i);
                }
            }
            if (fed > 0 && w != null) w.Events.Emit(tick, "hole.fed", WorldValue.OfId(Frame), WorldValue.Of(fed));
            HoleMass += fed;
        }

        // a star torn apart: its mass a stream of parcels along its path, spread in speed by the tide across it (the spread in orbital
        // energy G M R / r^2 over its width), so about half are bound to come back and half flung away
        private void Disrupt(WorldState w, long tick, int i, double r)
        {
            double x = X[i], y = Y[i], z = Z[i], vx = Vx[i], vy = Vy[i], vz = Vz[i], m = M[i], rs = Rsun[i]; long id = Id[i];
            RemoveAt(i);
            if (N + StreamParcels > MostBodies)
            {
                // too many already moving: its stream is not followed parcel by parcel; its bound half falls to the hole, the rest flung away
                HoleMass += m * 0.5; if (w != null) { w.Events.Emit(tick, "star.disrupted", WorldValue.OfId(Frame), WorldValue.Of(id), WorldValue.Of(m)); w.Events.Emit(tick, "hole.fed", WorldValue.OfId(Frame), WorldValue.Of(m * 0.5)); }
                return;
            }
            double v = Math.Sqrt(vx * vx + vy * vy + vz * vz) + 1e-12, de = FourPi2 * HoleMass * rs / (r * r), dv = de / v;   // (the energy spread over its width, as a spread in speed along its path)
            for (int k = 0; k < StreamParcels; k++)
            {
                double f = (k + 0.5) / StreamParcels * 2 - 1;                             // (from the near side, bound, to the far side, flung)
                double s = 1 + f * dv / v;
                Add(x, y, z, vx * s, vy * s, vz * s, m / StreamParcels, 0, -(id + 1));
            }
            if (w != null) w.Events.Emit(tick, "star.disrupted", WorldValue.OfId(Frame), WorldValue.Of(id), WorldValue.Of(m));
        }

        public void Write(System.IO.BinaryWriter o)
        {
            o.Write(HoleMass); o.Write(Frame); o.Write(T); o.Write(Steps); o.Write(N);
            for (int i = 0; i < N; i++) { o.Write(X[i]); o.Write(Y[i]); o.Write(Z[i]); o.Write(Vx[i]); o.Write(Vy[i]); o.Write(Vz[i]); o.Write(M[i]); o.Write(Rsun[i]); o.Write(Id[i]); }
        }
        public static HoleSwarm Read(System.IO.BinaryReader r)
        {
            double hm = r.ReadDouble(); ulong fr = r.ReadUInt64(); double t = r.ReadDouble(); long st = r.ReadInt64(); int n = r.ReadInt32();
            var s = new HoleSwarm(Math.Max(16, n)) { HoleMass = hm, Frame = fr, T = t, Steps = st };
            for (int i = 0; i < n; i++) s.Add(r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadInt64());
            return s;
        }
    }

    internal sealed class HoleSims : ISavedSim
    {
        /// <summary>The swarm of the hole you are near (null: none).</summary>
        /// <summary>The most stars of a swarm held in the N-body (the nearest the hole; the rest stay on their drawn orbits).</summary>
        public const int MostStars = 128;
        public HoleSwarm Swarm { get; set; }
        public void Tick(WorldState w, long tick, double years)
        {
            var s = Swarm; if (s == null) return; var f = w.Get(s.Frame);
            s.Advance(w, tick, years * (f != null ? f.Rate / 4294967296.0 : 1), w.Laws.Gravity);
        }
        public Chunk Save()
        {
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms);
            o.Write(Swarm != null); if (Swarm != null) Swarm.Write(o);
            o.Flush(); return new Chunk { Name = "HOLE", Version = 1, Data = ms.ToArray() };
        }
        public void Load(Chunk c)
        {
            if (c.Name != "HOLE" || c.Version > 1) throw new System.IO.InvalidDataException("not a hole chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data)); Swarm = r.ReadBoolean() ? HoleSwarm.Read(r) : null;
        }
    }
}
