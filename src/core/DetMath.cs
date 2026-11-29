// Universe · core · deterministic maths: the same bits on every machine, for everything that runs inside the world's tick.
// Math.Sin, Cos, Exp, Log and Pow are not promised to give the same last bit on every computer and every .NET; a world replayed
// from its seed and its commands must, so the simulation's paths use these instead (the drawing may use Math freely). Each is built
// only from + - * /, Math.Sqrt and bit operations, which IEEE 754 makes exact everywhere, after fdlibm's own argument reductions
// and polynomials (Sun Microsystems' freely distributable libm, as Java's StrictMath uses): within a unit or two in the last place.
using System;

namespace Universe.Core
{
    internal static class DetMath
    {
        public const double PI = 3.14159265358979311600e+00, TwoPi = 2 * PI, HalfPi = 1.57079632679489655800e+00;
        private const double PiLo = 1.2246467991473531772e-16;

        // ── sine and cosine: x brought to [-pi/4, pi/4] by whole quarter turns (pi/2 in three parts, Cody and Waite), then the kernels ──
        private const double Pio2_1 = 1.57079632673412561417e+00, Pio2_2 = 6.07710050630396597660e-11, Pio2_3 = 2.02226624871116645580e-21;
        private const double S1 = -1.66666666666666324348e-01, S2 = 8.33333333332248946124e-03, S3 = -1.98412698298579493134e-04,
                             S4 = 2.75573137070700676789e-06, S5 = -2.50507602534068634195e-08, S6 = 1.58969099521155010221e-10;
        private const double C1 = 4.16666666666666019037e-02, C2 = -1.38888888888741095749e-03, C3 = 2.48015872894767294178e-05,
                             C4 = -2.75573143513906633035e-07, C5 = 2.08757232129817482790e-09, C6 = -1.13596475577881948265e-11;
        private static double KSin(double x) { double z = x * x, v = z * x, r = S2 + z * (S3 + z * (S4 + z * (S5 + z * S6))); return x + v * (S1 + z * r); }
        private static double KCos(double x) { double z = x * x, r = z * (C1 + z * (C2 + z * (C3 + z * (C4 + z * (C5 + z * C6))))); return 1 - 0.5 * z + z * r; }
        // the quarter turn (0..3) and what is left of x
        private static int Reduce(double x, out double r)
        {
            if (Math.Abs(x) > 1e6) x = Math.IEEERemainder(x, TwoPi);                    // (far out: an exact IEEE remainder first, the same everywhere)
            double k = Math.Round(x * (2 / PI), MidpointRounding.ToEven);
            r = ((x - k * Pio2_1) - k * Pio2_2) - k * Pio2_3;
            return (int)((long)k & 3);
        }
        public static double Sin(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return double.NaN;
            double r; int q = Reduce(x, out r);
            switch (q) { case 0: return KSin(r); case 1: return KCos(r); case 2: return -KSin(r); default: return -KCos(r); }
        }
        public static double Cos(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return double.NaN;
            double r; int q = Reduce(x, out r);
            switch (q) { case 0: return KCos(r); case 1: return -KSin(r); case 2: return -KCos(r); default: return KSin(r); }
        }
        public static double Tan(double x) { return Sin(x) / Cos(x); }

        // ── e to the x: x = k ln 2 + r, e^r by fdlibm's rational form, times 2^k from the bits ──
        private const double Ln2Hi = 6.93147180369123816490e-01, Ln2Lo = 1.90821492927058770002e-10, InvLn2 = 1.44269504088896338700e+00;
        private const double P1 = 1.66666666666666019037e-01, P2 = -2.77777777770155933842e-03, P3 = 6.61375632143793436117e-05,
                             P4 = -1.65339022054652515390e-06, P5 = 4.13813679705723846039e-08;
        public static double Exp(double x)
        {
            if (double.IsNaN(x)) return x;
            if (x > 709.782712893383973096) return double.PositiveInfinity;
            if (x < -745.13321910194110842) return 0;
            double k = Math.Round(x * InvLn2, MidpointRounding.ToEven);
            double hi = x - k * Ln2Hi, lo = k * Ln2Lo, r = hi - lo;
            double t = r * r, c = r - t * (P1 + t * (P2 + t * (P3 + t * (P4 + t * P5))));
            double y = 1 - ((lo - (r * c) / (2 - c)) - hi);
            return Scale(y, (int)k);
        }
        // y times 2^k, exactly (in two steps when 2^k alone would leave the doubles)
        private static double Scale(double y, int k)
        {
            if (k > 1023) { y *= Pow2(1023); k -= 1023; if (k > 1023) k = 1023; }
            else if (k < -1022) { y *= Pow2(-1022); k += 1022; if (k < -1022) { y *= Pow2(-1022); k += 1022; if (k < -1022) k = -1022; } }
            return y * Pow2(k);
        }
        private static double Pow2(int k) { return BitConverter.Int64BitsToDouble((long)(k + 1023) << 52); }

        // ── the natural logarithm: x = 2^k m, m near 1, log(m) by fdlibm's series in s = f / (2 + f) ──
        private const double Lg1 = 6.666666666666735130e-01, Lg2 = 3.999999999940941908e-01, Lg3 = 2.857142874366239149e-01, Lg4 = 2.222219843214978396e-01,
                             Lg5 = 1.818357216161805012e-01, Lg6 = 1.531383769920937332e-01, Lg7 = 1.479819860511658591e-01;
        public static double Log(double x)
        {
            if (double.IsNaN(x) || x < 0) return double.NaN;
            if (x == 0) return double.NegativeInfinity;
            if (double.IsPositiveInfinity(x)) return x;
            long bits = BitConverter.DoubleToInt64Bits(x); int k = 0;
            if ((bits >> 52) == 0) { x *= 18014398509481984.0; bits = BitConverter.DoubleToInt64Bits(x); k = -54; }   // (a subnormal: scaled by 2^54 first)
            k += (int)((bits >> 52) & 0x7FF) - 1023;
            double m = BitConverter.Int64BitsToDouble((bits & 0x000FFFFFFFFFFFFFL) | 0x3FF0000000000000L);   // in [1, 2)
            if (m > 1.41421356237309504880) { m *= 0.5; k++; }                           // (then in [sqrt 2 / 2, sqrt 2))
            double f = m - 1, s = f / (2 + f), z = s * s, w = z * z;
            double t1 = w * (Lg2 + w * (Lg4 + w * Lg6)), t2 = z * (Lg1 + w * (Lg3 + w * (Lg5 + w * Lg7))), R = t2 + t1, hfsq = 0.5 * f * f;
            return k * Ln2Hi - ((hfsq - (s * (hfsq + R) + k * Ln2Lo)) - f);
        }
        public static double Log10(double x) { return Log(x) * 0.43429448190325181667; }
        public static double Log2(double x) { return Log(x) * 1.44269504088896338700; }

        /// <summary>x to the y. A negative x only to a whole power.</summary>
        public static double Pow(double x, double y)
        {
            if (y == 0) return 1;
            if (double.IsNaN(x) || double.IsNaN(y)) return double.NaN;
            if (x == 1) return 1;
            if (y == 1) return x;
            if (y == 2) return x * x;
            if (y == 0.5 && x >= 0) return Math.Sqrt(x);
            if (x == 0) return y > 0 ? 0 : double.PositiveInfinity;
            if (x < 0)
            {
                if (y != Math.Floor(y)) return double.NaN;
                double p = Exp(y * Log(-x)); return Math.Abs(y % 2) == 1 ? -p : p;
            }
            return Exp(y * Log(x));
        }

        // ── arc tangent: fdlibm's reduction to five ranges and its series ──
        private static readonly double[] AtanHi = { 4.63647609000806093515e-01, 7.85398163397448278999e-01, 9.82793723247329054082e-01, 1.57079632679489655800e+00 };
        private static readonly double[] AtanLo = { 2.26987774529616870924e-17, 3.06161699786838301793e-17, 1.39033110312309984516e-17, 6.12323399573676603587e-17 };
        private static readonly double[] AT = { 3.33333333333329318027e-01, -1.99999999998764832476e-01, 1.42857142725034663711e-01, -1.11111104054623557880e-01,
            9.09088713343650656196e-02, -7.69187620504482999495e-02, 6.66107313738753120669e-02, -5.83357013379057348645e-02,
            4.97687799461593236017e-02, -3.65315727442169155270e-02, 1.62858201153657823623e-02 };
        public static double Atan(double x)
        {
            if (double.IsNaN(x)) return x;
            bool neg = x < 0; double a = Math.Abs(x); int id;
            if (a > 1.0e19) return neg ? -(AtanHi[3] + AtanLo[3]) : AtanHi[3] + AtanLo[3];
            if (a < 0.4375) id = -1;
            else if (a < 0.6875) { id = 0; a = (2 * a - 1) / (2 + a); }
            else if (a < 1.1875) { id = 1; a = (a - 1) / (a + 1); }
            else if (a < 2.4375) { id = 2; a = (a - 1.5) / (1 + 1.5 * a); }
            else { id = 3; a = -1 / a; }
            double z = a * a, w = z * z;
            double s1 = z * (AT[0] + w * (AT[2] + w * (AT[4] + w * (AT[6] + w * (AT[8] + w * AT[10])))));
            double s2 = w * (AT[1] + w * (AT[3] + w * (AT[5] + w * (AT[7] + w * AT[9]))));
            double r = id < 0 ? a - a * (s1 + s2) : AtanHi[id] - ((a * (s1 + s2) - AtanLo[id]) - a);
            return neg ? -r : r;
        }
        public static double Atan2(double y, double x)
        {
            if (double.IsNaN(x) || double.IsNaN(y)) return double.NaN;
            if (x == 1) return Atan(y);
            if (y == 0) return x > 0 || (x == 0 && BitConverter.DoubleToInt64Bits(x) >= 0) ? y : (BitConverter.DoubleToInt64Bits(y) < 0 ? -PI - PiLo : PI + PiLo);
            if (x == 0) return y > 0 ? HalfPi : -HalfPi;
            if (double.IsInfinity(x) || double.IsInfinity(y))
            {
                if (double.IsInfinity(x) && double.IsInfinity(y)) return (x > 0 ? PI / 4 : 3 * PI / 4) * Math.Sign(y);
                if (double.IsInfinity(y)) return y > 0 ? HalfPi : -HalfPi;
                return x > 0 ? 0 * Math.Sign(y) : (y >= 0 ? PI : -PI);
            }
            double z = Atan(Math.Abs(y / x));
            if (x > 0) return y > 0 ? z : -z;
            return y > 0 ? PI - (z - PiLo) : (z - PiLo) - PI;
        }
        public static double Asin(double x) { if (x > 1 || x < -1 || double.IsNaN(x)) return double.NaN; return Atan2(x, Math.Sqrt((1 - x) * (1 + x))); }
        public static double Acos(double x) { if (x > 1 || x < -1 || double.IsNaN(x)) return double.NaN; return Atan2(Math.Sqrt((1 - x) * (1 + x)), x); }
        public static double Sinh(double x) { double e = Exp(x); return 0.5 * (e - 1 / e); }
        public static double Cosh(double x) { double e = Exp(x); return 0.5 * (e + 1 / e); }
        public static double Tanh(double x) { if (x > 20) return 1; if (x < -20) return -1; double e = Exp(2 * x); return (e - 1) / (e + 1); }
        public static double Cbrt(double x) { if (x == 0 || double.IsNaN(x) || double.IsInfinity(x)) return x; double r = Exp(Log(Math.Abs(x)) / 3); r = r - (r * r * r - Math.Abs(x)) / (3 * r * r); return x < 0 ? -r : r; }

        // ── hashes for things placed from a seed: whole-number mixing, never the fractional part of a big sine (Frac(sin x * 43758),
        // whose last bits differ from machine to machine) ──
        /// <summary>A well-mixed 64-bit value from up to four words.</summary>
        public static ulong Hash(ulong a, ulong b = 0, ulong c = 0, ulong d = 0)
        {
            unchecked
            {
                ulong h = a * 0x9E3779B97F4A7C15UL ^ (b + 0x632BE59BD9B4E019UL) * 0xBF58476D1CE4E5B9UL ^ (c + 0x8CB92BA72F3D8DD7UL) * 0x94D049BB133111EBUL ^ (d + 0x2545F4914F6CDD1DUL) * 0xD6E8FEB86659FD93UL;
                h ^= h >> 30; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 27; h *= 0x94D049BB133111EBUL; h ^= h >> 31;
                return h;
            }
        }
        /// <summary>0 (inclusive) to 1 (exclusive) from up to four words.</summary>
        public static double Hash01(ulong a, ulong b = 0, ulong c = 0, ulong d = 0) { return (Hash(a, b, c, d) >> 11) * (1.0 / 9007199254740992.0); }
        /// <summary>The bits of a double as a word, to hash a number exactly (0.0 and -0.0 the same).</summary>
        public static ulong Bits(double x) { return x == 0 ? 0 : (ulong)BitConverter.DoubleToInt64Bits(x); }
    }
}
