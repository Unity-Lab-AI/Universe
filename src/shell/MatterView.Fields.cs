// Universe · shell · the matter view, its part: the fields particles are waves in (one class in several files: src/shell/MatterView.cs
// is its start). A quark is a point as far as anyone has measured; what physics says is there is its field: the quark a wave in the
// quark field, a packet of oscillating amplitude about where it is, in its colour charge, its phase turning; and the vacuum never still,
// every field's fluctuations flickering through the space round it, the strong field's eight colours among them. Nothing sets a scale
// below what is measured, so the picture is the same at every size you go to: the packet and the flicker always a few views across.
// Drawn from inside a nucleon's size down without end; above it the quarks and gluon tubes as before.
using System;
using System.Collections.Generic;
using Universe.Render;

namespace Universe.Shell
{
    internal sealed partial class MatterView
    {
        private static readonly float[][] FieldColour = { new[] { 1f, 0.2f, 0.2f }, new[] { 0.2f, 1f, 0.2f }, new[] { 0.3f, 0.4f, 1f } };
        // the field round the view's middle: a lattice of samples a few views wide, each its amplitude now (the packet's standing wave
        // under its envelope, plus the vacuum's flicker), drawn as a glow as bright as the amplitude, its colour the quark's charge where
        // the packet is and the strong field's mixed colours where only the vacuum is
        private void QuarkField(List<StarVertex> glow, double s, double time, double qx, double qy, double qz, int charge)
        {
            float fade = (float)Math.Max(0, Math.Min(1, Math.Log10(Nucleon * 0.02 / s) / 1.5));   // (coming in over a tenfold and a half below a fiftieth of a nucleon)
            if (fade <= 0) return;
            var qc = FieldColour[Math.Max(0, Math.Min(2, charge))];
            const int N = 11; double span = s * 3, step = span / (N - 1), k = 2 * Math.PI / (s * 0.9), w = 1.3;   // (the wave's length about a view: the same at every size)
            long tick = (long)Math.Floor(time * 3);                                       // (the vacuum's flicker changes three times a second: watchable)
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) for (int l = 0; l < N; l++)
            {
                double x = _fx + (i - (N - 1) / 2.0) * step, y = _fy - _yOff + (j - (N - 1) / 2.0) * step, z = _fz + (l - (N - 1) / 2.0) * step;
                double dx = x - qx, dy = y - qy, dz = z - qz, r = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                double env = Math.Exp(-r * r / (2 * s * s * 0.8)), packet = env * Math.Cos(k * r - w * time);   // (the quark: a wave packet, its phase going out)
                double vac = (Hash(i * 131 + j, l, tick, 0xF1E1DUL) - 0.5) * 0.5 * (1 - env);                   // (the vacuum: every field's fluctuations)
                double amp = Math.Abs(packet) + Math.Abs(vac); if (amp < 0.06) continue;
                float a = (float)Math.Min(1, amp) * fade, mix = (float)env;
                int gc = (int)(Hash(i, j * 7 + l, tick + 1, 0x61UL) * 3);                 // (the strong field's colours, flickering among the three)
                float r0 = qc[0] * mix + FieldColour[gc][0] * (1 - mix) * 0.6f, g0 = qc[1] * mix + FieldColour[gc][1] * (1 - mix) * 0.6f, b0 = qc[2] * mix + FieldColour[gc][2] * (1 - mix) * 0.6f;
                Universe.Gen.PlanetTerrain.ForColourMode(ref r0, ref g0, ref b0);   // (the three colour charges told apart by red and green: the colour mode's rule)
                float sign = packet >= 0 ? 1f : 0.55f;                                     // (the wave's two signs: crest bright, trough dimmer)
                Add(glow, x, y, z, step * (0.35 + 0.5 * amp), r0 * a * sign, g0 * a * sign, b0 * a * sign, s);
            }
        }
    }
}
