// Universe · simulation · galaxies falling together on the world's tick (S2, the web's scale): the galaxy you are near and its nearest
// neighbour (within fifteen of their widths) as softened point masses pulling on each other, and each one's test stars (its own far
// points) stepped through both moving pulls (Toomre and Toomre 1972), so tidal tails, bridges and mergers come of the physics. In
// universe units, years and G M. Carried on each tick by the tick's years, leapfrog steps of at most two million years (forty a tick at
// most); with gravity off, everything straight on. Saved as WEBS and folded into the world's hash.
using System;
using Universe.Core;

namespace Universe.Sim
{
    /// <summary>Two galaxies and their test stars, as gravity moves them.</summary>
    internal sealed class GalaxyPair
    {
        public double T; public double[] Cx = new double[2], Cy = new double[2], Cz = new double[2], Vx = new double[2], Vy = new double[2], Vz = new double[2], Gm = new double[2], Eps = new double[2];
        public double[] X, Y, Z, PVx, PVy, PVz; public int[] Of;
        public ulong SeedA, SeedB;                                 // (which two: the galaxies' own seeds, the same however they are listed)

        /// <summary>Carries the pair on by <paramref name="years"/>: leapfrog steps of at most two million years, forty at most.</summary>
        public void Advance(double years, bool pull)
        {
            if (years <= 0 || X == null) return;
            int steps = (int)Math.Min(40, Math.Ceiling(years / 2e6)); double dt = years / Math.Max(1, steps);
            for (int s = 0; s < steps; s++)
            {
                if (pull)
                {
                    double dx = Cx[1] - Cx[0], dy = Cy[1] - Cy[0], dz = Cz[1] - Cz[0], e2 = Eps[0] * Eps[0] + Eps[1] * Eps[1], r2 = dx * dx + dy * dy + dz * dz + e2, inv = 1 / (r2 * Math.Sqrt(r2));
                    Vx[0] += dx * Gm[1] * inv * dt; Vy[0] += dy * Gm[1] * inv * dt; Vz[0] += dz * Gm[1] * inv * dt; Vx[1] -= dx * Gm[0] * inv * dt; Vy[1] -= dy * Gm[0] * inv * dt; Vz[1] -= dz * Gm[0] * inv * dt;
                }
                for (int k = 0; k < 2; k++) { Cx[k] += Vx[k] * dt; Cy[k] += Vy[k] * dt; Cz[k] += Vz[k] * dt; }
                for (int i = 0; i < X.Length; i++)
                {
                    if (pull)
                    {
                        double ax = 0, ay = 0, az = 0;
                        for (int k = 0; k < 2; k++) { double ex = Cx[k] - X[i], ey = Cy[k] - Y[i], ez = Cz[k] - Z[i], q2 = ex * ex + ey * ey + ez * ez + Eps[k] * Eps[k], f = Gm[k] / (q2 * Math.Sqrt(q2)); ax += ex * f; ay += ey * f; az += ez * f; }
                        PVx[i] += ax * dt; PVy[i] += ay * dt; PVz[i] += az * dt;
                    }
                    X[i] += PVx[i] * dt; Y[i] += PVy[i] * dt; Z[i] += PVz[i] * dt;
                }
            }
            T += years;
        }

        public void Write(System.IO.BinaryWriter o)
        {
            o.Write(T); o.Write(SeedA); o.Write(SeedB);
            foreach (var a in new[] { Cx, Cy, Cz, Vx, Vy, Vz, Gm, Eps }) { o.Write(a[0]); o.Write(a[1]); }
            int n = X == null ? 0 : X.Length; o.Write(n);
            for (int i = 0; i < n; i++) { o.Write(X[i]); o.Write(Y[i]); o.Write(Z[i]); o.Write(PVx[i]); o.Write(PVy[i]); o.Write(PVz[i]); o.Write(Of[i]); }
        }
        public static GalaxyPair Read(System.IO.BinaryReader r)
        {
            var p = new GalaxyPair { T = r.ReadDouble(), SeedA = r.ReadUInt64(), SeedB = r.ReadUInt64() };
            foreach (var a in new[] { p.Cx, p.Cy, p.Cz, p.Vx, p.Vy, p.Vz, p.Gm, p.Eps }) { a[0] = r.ReadDouble(); a[1] = r.ReadDouble(); }
            int n = r.ReadInt32(); p.X = new double[n]; p.Y = new double[n]; p.Z = new double[n]; p.PVx = new double[n]; p.PVy = new double[n]; p.PVz = new double[n]; p.Of = new int[n];
            for (int i = 0; i < n; i++) { p.X[i] = r.ReadDouble(); p.Y[i] = r.ReadDouble(); p.Z[i] = r.ReadDouble(); p.PVx[i] = r.ReadDouble(); p.PVy[i] = r.ReadDouble(); p.PVz[i] = r.ReadDouble(); p.Of[i] = r.ReadInt32(); }
            return p;
        }
    }

    internal sealed class WebSims : ISavedSim
    {
        /// <summary>The pair falling together now (null: none near enough).</summary>
        public GalaxyPair Pair { get; set; }
        /// <summary>A pair loaded from a save, waiting for the view to find its two galaxies again (by their seeds).</summary>
        public GalaxyPair Saved { get; private set; }
        public void Tick(WorldState w, long tick, double years) { if (Pair != null) Pair.Advance(years, w.Laws.Gravity); }
        public Chunk Save()
        {
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms); var p = Pair ?? Saved;
            o.Write(p != null); if (p != null) p.Write(o);
            o.Flush(); return new Chunk { Name = "WEBS", Version = 1, Data = ms.ToArray() };
        }
        public void Load(Chunk c)
        {
            if (c.Name != "WEBS" || c.Version > 1) throw new System.IO.InvalidDataException("not a galaxies chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data)); Pair = null; Saved = r.ReadBoolean() ? GalaxyPair.Read(r) : null;
        }
        /// <summary>Takes the saved pair back (the view found its two galaxies).</summary>
        public GalaxyPair TakeSaved() { var p = Saved; Saved = null; return p; }
    }
}
