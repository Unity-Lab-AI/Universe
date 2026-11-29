// Universe · platform · easing: how a widget's movement, fade or size goes from one value to another over time, so nothing on the
// screen jumps. Each curve takes t from 0 to 1 (the share of the time gone) and gives the share of the way gone; Toward eases a value
// to its target a little each frame, at the same pace whatever the frame rate. All our own.
using System;

namespace Universe.Platform
{
    internal static class Ease
    {
        private static double C(double t) { return t < 0 ? 0 : t > 1 ? 1 : t; }
        /// <summary>Slow at both ends, smooth between (the usual one).</summary>
        public static float Smooth(float t) { double x = C(t); return (float)(x * x * (3 - 2 * x)); }
        /// <summary>Fast at first, settling softly (a panel sliding in).</summary>
        public static float Out(float t) { double x = 1 - C(t); return (float)(1 - x * x * x); }
        /// <summary>Starting softly, ending fast (a panel leaving).</summary>
        public static float In(float t) { double x = C(t); return (float)(x * x * x); }
        /// <summary>Soft at both ends, quicker in the middle than Smooth.</summary>
        public static float InOut(float t) { double x = C(t); return (float)(x < 0.5 ? 4 * x * x * x : 1 - Math.Pow(-2 * x + 2, 3) / 2); }
        /// <summary>Overshoots a little and comes back (a button that pops).</summary>
        public static float Back(float t) { double x = C(t), c1 = 1.70158, c3 = c1 + 1; return (float)(1 + c3 * Math.Pow(x - 1, 3) + c1 * Math.Pow(x - 1, 2)); }
        /// <summary>Springs past and rings down to rest (a lively arrival).</summary>
        public static float Spring(float t) { double x = C(t); return x >= 1 ? 1 : (float)(1 - Math.Exp(-6 * x) * Math.Cos(x * 4.5 * Math.PI)); }
        /// <summary>Between two values by a share eased by a curve.</summary>
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        /// <summary>A value moved toward its target this frame: <paramref name="ratePerSecond"/> is how quickly (about the share of the
        /// way gone in a fifth of a second at 5), the same feel at any frame rate; it lands exactly once within a hair.</summary>
        public static float Toward(float current, float target, float ratePerSecond, double dt)
        {
            float v = current + (target - current) * (float)(1 - Math.Exp(-Math.Max(0, ratePerSecond) * Math.Max(0, dt)));
            return Math.Abs(target - v) < 1e-3f * Math.Max(1, Math.Abs(target)) ? target : v;
        }
    }
}
