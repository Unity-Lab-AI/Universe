// Universe · simulation · the small bodies of an open system on the world's tick (S6): its asteroids and comets as rocks of their own,
// each from its own seed (its size, its make-up: a rubble pile, a monolith, an icy body, a contact binary), moving in the system's live
// gravity (the star and every world pulling: the worlds' places from SystemGravity at the tick's start and end, between them along a
// line), and the ones that truly come within a world's radius hit it: said as body.impact (the system, the world, the rock, its size
// in km and its speed in km/s) for the world's simulations and life to feel. Units: AU, years, solar masses. Deterministic; saved as SMBD.
using System;
using System.Collections.Generic;
using Universe.Core;
using Universe.Gen;

namespace Universe.Sim
{
    internal sealed class SmallBodies
    {
        public const double FourPi2 = 39.47841760435743;
        public static readonly string[] Makes = { "rubble pile", "monolith", "icy body", "contact binary" };
        public ulong Frame; public int N; public double T;
        public double[] X, Y, Z, Vx, Vy, Vz, Km; public int[] Make; public long[] Id;
        public int Hits;
        /// <summary>The rocks caught as irregular moons round a giant (by their ids).</summary>
        public readonly HashSet<long> Captured = new HashSet<long>();

        public SmallBodies(int n) { X = new double[n]; Y = new double[n]; Z = new double[n]; Vx = new double[n]; Vy = new double[n]; Vz = new double[n]; Km = new double[n]; Make = new int[n]; Id = new long[n]; }

        /// <summary>A system's rocks from its seed: an asteroid belt round 2.2 to 3.3 AU (by the star's light), and comets on long, steep
        /// orbits from the far cold; sizes by the real count (many small, few big: N(&gt;D) as D^-2.5 from 1 km), each its own make-up.</summary>
        public static SmallBodies Make0(ulong seed, double starMassSol, double lum, int n)
        {
            var s = new SmallBodies(n); double gm = FourPi2 * Math.Max(0.08, starMassSol), scale = Math.Sqrt(Math.Max(1e-4, lum));
            for (int i = 0; i < n; i++)
            {
                ulong h = DetMath.Hash(seed, (ulong)i, 0x5B0DUL); bool comet = DetMath.Hash01(h, 1) < 0.15;
                double a = comet ? scale * (20 + 200 * DetMath.Hash01(h, 2)) : scale * (2.2 + 1.1 * DetMath.Hash01(h, 2));
                double e = comet ? 0.9 + 0.09 * DetMath.Hash01(h, 3) : 0.2 * DetMath.Hash01(h, 3), inc = comet ? Math.PI * DetMath.Hash01(h, 4) : 0.35 * (DetMath.Hash01(h, 4) - 0.5);
                double node = 2 * Math.PI * DetMath.Hash01(h, 5), peri = 2 * Math.PI * DetMath.Hash01(h, 6), M = 2 * Math.PI * DetMath.Hash01(h, 7), E = M;
                for (int k = 0; k < 20; k++) E -= (E - e * DetMath.Sin(E) - M) / (1 - e * DetMath.Cos(E));
                double nn = Math.Sqrt(gm / (a * a * a)), Ed = nn / (1 - e * DetMath.Cos(E));
                double px = a * (DetMath.Cos(E) - e), pz = a * Math.Sqrt(1 - e * e) * DetMath.Sin(E), vx = -a * DetMath.Sin(E) * Ed, vz = a * Math.Sqrt(1 - e * e) * DetMath.Cos(E) * Ed;
                double cp = DetMath.Cos(peri), sp = DetMath.Sin(peri), ci = DetMath.Cos(inc), si = DetMath.Sin(inc), cn = DetMath.Cos(node), sn = DetMath.Sin(node);
                double x1 = px * cp - pz * sp, z1 = px * sp + pz * cp, y2 = z1 * si, z2 = z1 * ci, u1 = vx * cp - vz * sp, w1 = vx * sp + vz * cp, v2 = w1 * si, w2 = w1 * ci;
                s.X[i] = x1 * cn - z2 * sn; s.Y[i] = y2; s.Z[i] = x1 * sn + z2 * cn; s.Vx[i] = u1 * cn - w2 * sn; s.Vy[i] = v2; s.Vz[i] = u1 * sn + w2 * cn;
                s.Km[i] = DetMath.Pow(Math.Max(1e-9, 1 - DetMath.Hash01(h, 8)), -1 / 2.5);   // (1 km and up, as the counts fall)
                s.Make[i] = comet ? 2 : (s.Km[i] > 30 ? 1 : DetMath.Hash01(h, 9) < 0.15 ? 3 : 0); s.Id[i] = i;
            }
            s.N = n; return s;
        }

        /// <summary>Carries the rocks on by <paramref name="years"/> through the system's gravity, the worlds between their places at the
        /// start (<paramref name="p0"/>) and end (<paramref name="p1"/>) of the stretch (AU, against the star; their pulls G M in
        /// <paramref name="gm"/>, their radii in <paramref name="rad"/>); every true hit said.</summary>
        public void Advance(WorldState w, long tick, double years, double starGm, double[] p0, double[] p1, double[] gm, double[] rad, bool pull)
        {
            if (years <= 0 || N == 0) return; int nb = gm.Length;
            double quick = double.MaxValue; for (int i = 0; i < N; i++) { double r = Math.Sqrt(X[i] * X[i] + Y[i] * Y[i] + Z[i] * Z[i]) + 1e-3; quick = Math.Min(quick, Math.Sqrt(r * r * r / starGm)); }
            int steps = (int)Math.Min(16, Math.Max(1, Math.Ceiling(years / (quick * 0.05)))); double dt = years / steps;   // (sixteen a tick at most: at a fast time speed the steps grow, never the frame)
            var bx = new double[nb]; var by = new double[nb]; var bz = new double[nb];
            for (int s = 0; s < steps; s++)
            {
                double f = (s + 0.5) / steps;
                for (int b = 0; b < nb; b++) { bx[b] = p0[3 * b] + (p1[3 * b] - p0[3 * b]) * f; by[b] = p0[3 * b + 1] + (p1[3 * b + 1] - p0[3 * b + 1]) * f; bz[b] = p0[3 * b + 2] + (p1[3 * b + 2] - p0[3 * b + 2]) * f; }
                double bvx, bvy, bvz;
                for (int i = N - 1; i >= 0; i--)
                {
                    // kick, drift, kick in the star's and the worlds' pulls (the worlds held at the middle of the step)
                    double ax = 0, ay = 0, az = 0;
                    if (pull)
                    {
                        double r2 = X[i] * X[i] + Y[i] * Y[i] + Z[i] * Z[i], k = -starGm / (r2 * Math.Sqrt(r2)); ax = k * X[i]; ay = k * Y[i]; az = k * Z[i];
                        for (int b = 0; b < nb; b++) { if (gm[b] <= 0) continue; double dx = bx[b] - X[i], dy = by[b] - Y[i], dz = bz[b] - Z[i], q2 = dx * dx + dy * dy + dz * dz + 1e-12, g = gm[b] / (q2 * Math.Sqrt(q2)); ax += g * dx; ay += g * dy; az += g * dz; }
                    }
                    Vx[i] += ax * dt; Vy[i] += ay * dt; Vz[i] += az * dt;
                    double x0 = X[i], y0 = Y[i], z0 = Z[i]; X[i] += Vx[i] * dt; Y[i] += Vy[i] * dt; Z[i] += Vz[i] * dt;
                    // a capture: a rock passing slowly deep in a giant's Hill sphere (within a third of it, slower than half again its circular
                    // speed there) is caught onto an orbit round it, as giants' irregular moons were (the energy lost to the giant's young gas
                    // or a third body): put on a circle round it at that distance, said as body.captured (the system, the world, the rock)
                    for (int b = 0; b < nb; b++)
                    {
                        if (gm[b] <= starGm * 1e-5) continue;                                   // (giants only: more than about three Earths)
                        double rx = X[i] - bx[b], ry = Y[i] - by[b], rz = Z[i] - bz[b], rr = Math.Sqrt(rx * rx + ry * ry + rz * rz);
                        double rStar = Math.Sqrt(bx[b] * bx[b] + by[b] * by[b] + bz[b] * bz[b]), hill = rStar * Math.Pow(gm[b] / (3 * starGm), 1.0 / 3);
                        if (rr > hill / 3 || rr <= rad[b] * 3) continue;
                        double gvx = (p1[3 * b] - p0[3 * b]) / years, gvy = (p1[3 * b + 1] - p0[3 * b + 1]) / years, gvz = (p1[3 * b + 2] - p0[3 * b + 2]) / years;
                        double ux = Vx[i] - gvx, uy = Vy[i] - gvy, uz = Vz[i] - gvz, u = Math.Sqrt(ux * ux + uy * uy + uz * uz), vc = Math.Sqrt(gm[b] / rr);
                        if (u > vc * 1.5 || Captured.Contains(Id[i])) continue;
                        // its new orbit: circular round the giant, in the plane its passing made (its own sideways motion kept)
                        double ox = uy * rz - uz * ry, oy = uz * rx - ux * rz, oz = ux * ry - uy * rx, ol = Math.Sqrt(ox * ox + oy * oy + oz * oz);
                        if (ol < 1e-30) { ox = 0; oy = 1; oz = 0; ol = 1; }
                        double tx = (oy * rz - oz * ry) / (ol * rr), ty = (oz * rx - ox * rz) / (ol * rr), tz = (ox * ry - oy * rx) / (ol * rr);
                        Vx[i] = gvx - tx * vc; Vy[i] = gvy - ty * vc; Vz[i] = gvz - tz * vc;   // ((u x r) x r points against its sideways motion: so the minus) Captured.Add(Id[i]);
                        if (w != null) w.Events.Emit(tick, "body.captured", WorldValue.OfId(Frame), WorldValue.Of((long)b), WorldValue.Of(Id[i]), WorldValue.Of(Km[i]));
                        break;
                    }
                    // a true hit: its path this step against each world's (both straight over so short a step) coming within the world's radius
                    for (int b = 0; b < nb; b++)
                    {
                        if (rad[b] <= 0) continue;
                        bvx = (p1[3 * b] - p0[3 * b]) / years; bvy = (p1[3 * b + 1] - p0[3 * b + 1]) / years; bvz = (p1[3 * b + 2] - p0[3 * b + 2]) / years;
                        double ox = x0 - (bx[b] - bvx * dt * 0.5), oy = y0 - (by[b] - bvy * dt * 0.5), oz = z0 - (bz[b] - bvz * dt * 0.5);
                        double rvx = Vx[i] - bvx, rvy = Vy[i] - bvy, rvz = Vz[i] - bvz, vv = rvx * rvx + rvy * rvy + rvz * rvz;
                        double tc = vv > 0 ? Math.Max(0, Math.Min(dt, -(ox * rvx + oy * rvy + oz * rvz) / vv)) : 0;
                        double cx = ox + rvx * tc, cy = oy + rvy * tc, cz = oz + rvz * tc;
                        if (cx * cx + cy * cy + cz * cz <= rad[b] * rad[b])
                        {
                            Hits++; double kms = Math.Sqrt(vv) * 4.7404;
                            if (w != null) w.Events.Emit(tick, "body.impact", WorldValue.OfId(Frame), WorldValue.Of((long)b), WorldValue.Of(Id[i]), WorldValue.Of(Km[i]), WorldValue.Of(kms), WorldValue.Of(Makes[Make[i]]));
                            Remove(i); break;
                        }
                    }
                }
                T += dt;
            }
            // new comets falling in from the far cold over time (passing stars and the galaxy's tide nudging the Oort cloud's comets onto
            // orbits that dive into the inner system): one every twenty years of the system's own time here, each on a near-parabolic
            // orbit from 2,000 to 50,000 AU, any tilt, into a slot the rocks that hit freed (so the count never grows past what was made)
            for (long due = (long)Math.Floor(T / 20) - (long)Math.Floor((T - years) / 20); due > 0 && N < X.Length; due--)
            {
                ulong h = DetMath.Hash((ulong)(long)Math.Floor(T / 20) * 7919UL + (ulong)due, Frame, 0xC0E7UL);
                double q = 0.3 + 4 * DetMath.Hash01(h, 1), aa = 2000 + 48000 * DetMath.Hash01(h, 2), r = 40 + 20 * DetMath.Hash01(h, 3);   // (its nearest pass q AU, its orbit's size, where it is now: falling through 40 to 60 AU)
                double u = 2 * DetMath.Hash01(h, 4) - 1, ph = 2 * Math.PI * DetMath.Hash01(h, 5), sq = Math.Sqrt(1 - u * u);
                double ux = sq * DetMath.Cos(ph), uy = u, uz = sq * DetMath.Sin(ph);   // (its direction from the star)
                double v = Math.Sqrt(starGm * (2 / r - 1 / aa)), vt = Math.Sqrt(starGm * q * (2 - q / aa)) / r, vr = -Math.Sqrt(Math.Max(0, v * v - vt * vt));   // (its speed by vis-viva; its sideways part keeping its nearest pass q; the rest inward)
                double tx = -uz, tz = ux, tl = Math.Sqrt(tx * tx + tz * tz); if (tl < 1e-9) { tx = 1; tz = 0; tl = 1; } tx /= tl; tz /= tl;
                int i = N++; X[i] = ux * r; Y[i] = uy * r; Z[i] = uz * r; Vx[i] = ux * vr + tx * vt; Vy[i] = uy * vr; Vz[i] = uz * vr + tz * vt;
                Km[i] = DetMath.Pow(Math.Max(1e-9, 1 - DetMath.Hash01(h, 6)), -1 / 2.5); Make[i] = 2; Id[i] = 1000000 + (long)Math.Floor(T / 20) * 16 + due;
            }
        }
        private void Remove(int i) { N--; for (int k = i; k < N; k++) { X[k] = X[k + 1]; Y[k] = Y[k + 1]; Z[k] = Z[k + 1]; Vx[k] = Vx[k + 1]; Vy[k] = Vy[k + 1]; Vz[k] = Vz[k + 1]; Km[k] = Km[k + 1]; Make[k] = Make[k + 1]; Id[k] = Id[k + 1]; } }

        public void Write(System.IO.BinaryWriter o)
        {
            o.Write(Frame); o.Write(T); o.Write(Hits); o.Write(N);
            for (int i = 0; i < N; i++) { o.Write(X[i]); o.Write(Y[i]); o.Write(Z[i]); o.Write(Vx[i]); o.Write(Vy[i]); o.Write(Vz[i]); o.Write(Km[i]); o.Write(Make[i]); o.Write(Id[i]); }
        }
        public static SmallBodies Read(System.IO.BinaryReader r)
        {
            ulong fr = r.ReadUInt64(); double t = r.ReadDouble(); int hits = r.ReadInt32(), n = r.ReadInt32(); var s = new SmallBodies(n) { Frame = fr, T = t, Hits = hits, N = n };
            for (int i = 0; i < n; i++) { s.X[i] = r.ReadDouble(); s.Y[i] = r.ReadDouble(); s.Z[i] = r.ReadDouble(); s.Vx[i] = r.ReadDouble(); s.Vy[i] = r.ReadDouble(); s.Vz[i] = r.ReadDouble(); s.Km[i] = r.ReadDouble(); s.Make[i] = r.ReadInt32(); s.Id[i] = r.ReadInt64(); }
            return s;
        }
    }
}
