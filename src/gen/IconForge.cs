// Universe · generators · the HUD's icons made in 3D by our own code: each icon a few solid shapes from its rules
// (content/icons.unt: spheres, rods, rounded boxes, rings, rings of beads, helices, each its colour), traced per pixel against
// their distance fields, lit by a key light with a rim and a highlight, its edge smoothed four rays a pixel, into a picture the
// panels draw. Made once on a worker from the rules (GenCore, made again when the rules change); no picture drawn by hand.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Universe.Gen
{
    internal static class IconForge
    {
        public const int Size = 96;
        private sealed class Shape { public char K; public double[] P; public double R, G, B, R2, G2, B2; }

        /// <summary>The icons' pictures by name (ARGB, Size x Size, top row first), or null while they are still being made.</summary>
        public static Dictionary<string, uint[]> All()
        {
            string text = Rules(); if (text == null) return null;
            return GenCore.MakeLater("icons", null, text, () => Make(text));
        }
        private static string _rules; private static bool _read;
        private static string Rules()
        {
            if (_read) return _rules; _read = true;
            try { string p = Path.Combine("content", "icons.unt"); if (File.Exists(p)) _rules = File.ReadAllText(p); } catch (Exception) { }
            return _rules;
        }

        private static Dictionary<string, uint[]> Make(string text)
        {
            var icons = new Dictionary<string, List<Shape>>(); List<Shape> cur = null;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim(); if (line.Length == 0 || line[0] == '#') continue;
                if (line.StartsWith("@icon ")) { cur = new List<Shape>(); icons[line.Substring(6).Trim()] = cur; continue; }
                if (cur == null) continue;
                var t = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); if (t.Length < 3) continue;
                var nums = new List<double>(); var cols = new List<string>();
                for (int i = 1; i < t.Length; i++) { double d; if (t[i].StartsWith("#")) cols.Add(t[i]); else if (double.TryParse(t[i], NumberStyles.Float, CultureInfo.InvariantCulture, out d)) nums.Add(d); }
                char k = t[0] == "sphere" ? 's' : t[0] == "rod" ? 'r' : t[0] == "box" ? 'b' : t[0] == "torus" ? 't' : t[0] == "beads" ? 'd' : t[0] == "helix" ? 'h' : '?';
                int need = k == 's' ? 4 : k == 'r' ? 7 : k == 'b' ? 6 : k == 't' ? 5 : k == 'd' ? 6 : k == 'h' ? 8 : int.MaxValue;
                if (nums.Count < need) continue;   // (a line it cannot read is left out, never a crash)
                var s = new Shape { K = k, P = nums.ToArray() };
                Hex(cols.Count > 0 ? cols[0] : "#cccccc", out s.R, out s.G, out s.B); Hex(cols.Count > 1 ? cols[1] : (cols.Count > 0 ? cols[0] : "#cccccc"), out s.R2, out s.G2, out s.B2);
                cur.Add(s);
            }
            var outp = new Dictionary<string, uint[]>();
            foreach (var kv in icons) if (kv.Value.Count > 0) outp[kv.Key] = Trace(kv.Value);
            return outp;
        }
        private static void Hex(string h, out double r, out double g, out double b)
        {
            uint v; if (!uint.TryParse(h.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) v = 0xCCCCCC;
            r = ((v >> 16) & 255) / 255.0; g = ((v >> 8) & 255) / 255.0; b = (v & 255) / 255.0;
        }

        // the distance from a point to one shape, and which of its two colours (0 or 1) the point takes
        private static double Dist(Shape s, double x, double y, double z, out int which)
        {
            var p = s.P; which = 0;
            switch (s.K)
            {
                case 's': return Len(x - p[0], y - p[1], z - p[2]) - p[3];                                       // sphere x y z r
                case 'r':                                                                                          // rod x0 y0 z0 x1 y1 z1 r0 [r1]: tapering
                {
                    double ax = p[3] - p[0], ay = p[4] - p[1], az = p[5] - p[2], l2 = ax * ax + ay * ay + az * az;
                    double t = l2 > 0 ? Math.Max(0, Math.Min(1, ((x - p[0]) * ax + (y - p[1]) * ay + (z - p[2]) * az) / l2)) : 0, r = p[6] + ((p.Length > 7 ? p[7] : p[6]) - p[6]) * t;
                    return (Len(x - p[0] - ax * t, y - p[1] - ay * t, z - p[2] - az * t) - r) * 0.8;   // (a tapering rod's field is not exact: stepped a little short)
                }
                case 'b':                                                                                          // box x y z hx hy hz [round]
                {
                    double rd = p.Length > 6 ? p[6] : 0, qx = Math.Abs(x - p[0]) - p[3] + rd, qy = Math.Abs(y - p[1]) - p[4] + rd, qz = Math.Abs(z - p[2]) - p[5] + rd;
                    return Len(Math.Max(qx, 0), Math.Max(qy, 0), Math.Max(qz, 0)) + Math.Min(Math.Max(qx, Math.Max(qy, qz)), 0) - rd;
                }
                case 't':                                                                                          // torus x y z R r [tilt]: a ring facing you, tipped back by tilt degrees
                {
                    double tl = (p.Length > 5 ? p[5] : 0) * Math.PI / 180, dx = x - p[0], dy = y - p[1], dz = z - p[2];
                    double y2 = dy * Math.Cos(tl) - dz * Math.Sin(tl), z2 = dy * Math.Sin(tl) + dz * Math.Cos(tl);
                    return Len(Math.Sqrt(dx * dx + y2 * y2) - p[3], z2, 0) - p[4];
                }
                case 'd':                                                                                          // beads x y z R n r: n balls round a ring facing you
                {
                    double best = 1e9; int n = Math.Max(1, (int)p[4]);
                    for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; best = Math.Min(best, Len(x - p[0] - Math.Cos(a) * p[3], y - p[1] - Math.Sin(a) * p[3], z - p[2]) - p[5]); }
                    return best;
                }
                case 'h':                                                                                          // helix x y z height R turns n r: two strands of balls, each its colour
                {
                    double best = 1e9; int n = Math.Max(2, (int)p[6]);
                    for (int i = 0; i < n; i++)
                    {
                        double u = i / (double)(n - 1), a = u * p[5] * 2 * Math.PI, yy = p[1] - p[3] / 2 + p[3] * u;
                        double d0 = Len(x - p[0] - Math.Cos(a) * p[4], y - yy, z - p[2] - Math.Sin(a) * p[4]) - p[7];
                        double d1 = Len(x - p[0] + Math.Cos(a) * p[4], y - yy, z - p[2] + Math.Sin(a) * p[4]) - p[7];
                        if (d0 < best) { best = d0; which = 0; }
                        if (d1 < best) { best = d1; which = 1; }
                    }
                    return best;
                }
            }
            return 1e9;
        }
        private static double Len(double x, double y, double z) { return Math.Sqrt(x * x + y * y + z * z); }

        private static double Scene(List<Shape> sh, double x, double y, double z, out int hit, out int which)
        {
            double best = 1e9; hit = -1; which = 0;
            for (int i = 0; i < sh.Count; i++) { int w; double d = Dist(sh[i], x, y, z, out w); if (d < best) { best = d; hit = i; which = w; } }
            return best;
        }
        private static double Scene(List<Shape> sh, double[] q) { int h, w; return Scene(sh, q[0], q[1], q[2], out h, out w); }

        // the view's frame to the shapes' own: turned 25 degrees round and tipped 18 back, so each is seen from a little above and right
        private static readonly double Ca = Math.Cos(0.436), Sa = Math.Sin(0.436), Cb = Math.Cos(0.314), Sb = Math.Sin(0.314);
        private static double[] ToShape(double x, double y, double z) { double y1 = y * Cb - z * Sb, z1 = y * Sb + z * Cb; return new[] { x * Ca + z1 * Sa, y1, -x * Sa + z1 * Ca }; }

        // the icon traced, the view from the front (shapes in -1..1), lit from the upper left, four rays a pixel so its edge is smooth,
        // the picture transparent round it
        private static uint[] Trace(List<Shape> sh)
        {
            var px = new uint[Size * Size];
            double lx = -0.5, ly = 0.7, lz = 0.55, ll = Len(lx, ly, lz); lx /= ll; ly /= ll; lz /= ll;
            double hx = lx, hy = ly, hz = lz + 1, hl = Len(hx, hy, hz); hx /= hl; hy /= hl; hz /= hl;
            System.Threading.Tasks.Parallel.For(0, Size, row =>
            {
                for (int col = 0; col < Size; col++)
                {
                    double R = 0, G = 0, B = 0, A = 0;
                    for (int sub = 0; sub < 4; sub++)
                    {
                        double sx = ((col + 0.25 + 0.5 * (sub & 1)) / Size * 2 - 1) * 1.05, sy = (1 - (row + 0.25 + 0.5 * (sub >> 1)) / Size * 2) * 1.05;
                        double t = 0; int hit = -1, which = 0; bool found = false;
                        for (int step = 0; step < 96 && t < 4; step++)
                        {
                            var q = ToShape(sx, sy, 2 - t); double d = Scene(sh, q[0], q[1], q[2], out hit, out which);
                            if (d < 0.002) { found = true; break; }
                            t += Math.Max(0.002, d);
                        }
                        if (!found || hit < 0) continue;
                        // the normal from the field, in the view's own frame
                        const double e = 0.003; double vz = 2 - t;
                        double nx = Scene(sh, ToShape(sx + e, sy, vz)) - Scene(sh, ToShape(sx - e, sy, vz));
                        double ny = Scene(sh, ToShape(sx, sy + e, vz)) - Scene(sh, ToShape(sx, sy - e, vz));
                        double nz = Scene(sh, ToShape(sx, sy, vz + e)) - Scene(sh, ToShape(sx, sy, vz - e));
                        double nl = Len(nx, ny, nz); if (nl > 0) { nx /= nl; ny /= nl; nz /= nl; }
                        double diff = Math.Max(0, nx * lx + ny * ly + nz * lz), rim = Math.Pow(1 - Math.Max(0, nz), 3) * 0.35;
                        double spec = Math.Pow(Math.Max(0, nx * hx + ny * hy + nz * hz), 40) * 0.5;
                        var s = sh[hit]; double cr = which == 0 ? s.R : s.R2, cg = which == 0 ? s.G : s.G2, cb = which == 0 ? s.B : s.B2, lit = 0.28 + 0.8 * diff;
                        R += Math.Min(1, cr * lit + spec + rim * 0.6); G += Math.Min(1, cg * lit + spec + rim * 0.7); B += Math.Min(1, cb * lit + spec + rim); A += 1;
                    }
                    if (A <= 0) continue;
                    double al = A / 4; R /= A; G /= A; B /= A;
                    px[row * Size + col] = ((uint)(al * 255) << 24) | ((uint)(R * 255) << 16) | ((uint)(G * 255) << 8) | (uint)(B * 255);
                }
            });
            return px;
        }
    }
}
