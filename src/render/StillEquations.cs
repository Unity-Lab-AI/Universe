// Universe · render · a still picture as its equations: the same CDF 9/7 wavelet, colour split, steps and packing as the
// .cdf97w clip's whole frame, for one picture. A PNG the program writes carries these equations in a chunk of its own
// ('wvEq': ancillary, private, safe to copy), so any picture viewer shows the PNG's pixels and the program, its document
// viewer included, rebuilds the picture from the equations. Every line ours.
using System;
using System.IO;
using Universe.Core;

namespace Universe.Render
{
    internal static class StillEquations
    {
        public const uint Magic = 0x53373943;                // 'C97S': a still
        public const ushort Version = 1;
        /// <summary>The PNG chunk the equations ride in.</summary>
        public const string ChunkType = "wvEq";

        /// <summary>An RGB picture (3 bytes a pixel, top row first) as its equations: header, steps, then the packed terms.</summary>
        public static byte[] Encode(byte[] rgb, int w, int h)
        {
            int pw = Wavelet97.PadSide(w), ph = Wavelet97.PadSide(h);
            var planes = new[] { new double[pw * ph], new double[pw * ph], new double[pw * ph] };
            Jobs.For(ph, y =>
            {
                int ry = y < h ? y : Math.Max(0, 2 * (h - 1) - y);
                for (int x = 0; x < pw; x++)
                {
                    int rx = x < w ? x : Math.Max(0, 2 * (w - 1) - x), s = (ry * w + rx) * 3;
                    double r = rgb[s] / 255.0, g = rgb[s + 1] / 255.0, b = rgb[s + 2] / 255.0; int p = y * pw + x;
                    planes[0][p] = 0.299 * r + 0.587 * g + 0.114 * b;
                    planes[1][p] = 0.5 - 0.168736 * r - 0.331264 * g + 0.5 * b;
                    planes[2][p] = 0.5 + 0.5 * r - 0.418688 * g - 0.081312 * b;
                }
            });
            var steps = Cdf97wCodec.StepFor(w); var lw = Cdf97wCodec.LevelWeights(pw, ph);
            var q = new short[3][];
            for (int c = 0; c < 3; c++)
            {
                var qc = q[c] = new short[pw * ph]; var co = planes[c]; float st = steps[c];
                Wavelet97.ForwardDyadic(co, pw, ph);
                Jobs.For(ph, y => { for (int i = y * pw, e = i + pw; i < e; i++) qc[i] = Cdf97wCodec.Quantise(co[i], st * lw[i]); });
            }
            var packed = WaveletCoder.Pack(q, pw, ph);
            using (var ms = new MemoryStream())
            {
                var o = new BinaryWriter(ms);
                o.Write(Magic); o.Write(Version); o.Write(w); o.Write(h); foreach (float s in steps) o.Write(s);
                o.Write(packed.Length); o.Write(packed); o.Flush();
                return ms.ToArray();
            }
        }

        /// <summary>The picture rebuilt from its equations (RGB, 3 bytes a pixel, top row first); null: not a still's equations.</summary>
        public static byte[] Decode(byte[] data, out int w, out int h)
        {
            w = h = 0;
            try
            {
                var r = new BinaryReader(new MemoryStream(data));
                if (r.ReadUInt32() != Magic || r.ReadUInt16() > Version) return null;
                w = r.ReadInt32(); h = r.ReadInt32(); var steps = new[] { r.ReadSingle(), r.ReadSingle(), r.ReadSingle() };
                var packed = r.ReadBytes(r.ReadInt32());
                int pw = Wavelet97.PadSide(w), ph = Wavelet97.PadSide(h), W = w, H = h;
                var q = new[] { new short[pw * ph], new short[pw * ph], new short[pw * ph] };
                WaveletCoder.Unpack(packed, q, pw, ph);
                var lw = Cdf97wCodec.LevelWeights(pw, ph); var planes = new double[3][];
                for (int c = 0; c < 3; c++)
                {
                    var g = planes[c] = new double[pw * ph]; var qc = q[c]; float st = steps[c];
                    for (int i = 0; i < g.Length; i++) g[i] = Cdf97wCodec.Value(qc[i], st * lw[i]);
                    Wavelet97.InverseDyadic(g, pw, ph);
                }
                var rgb = new byte[w * h * 3];
                Jobs.For(H, y =>
                {
                    for (int x = 0; x < W; x++)
                    {
                        int p = y * pw + x, o = (y * W + x) * 3; double Y = planes[0][p], cb = planes[1][p] - 0.5, cr = planes[2][p] - 0.5;
                        rgb[o] = To8(Y + 1.402 * cr); rgb[o + 1] = To8(Y - 0.344136 * cb - 0.714136 * cr); rgb[o + 2] = To8(Y + 1.772 * cb);
                    }
                });
                return rgb;
            }
            catch (Exception) { w = h = 0; return null; }
        }
        private static byte To8(double v) { return (byte)Math.Max(0, Math.Min(255, Math.Round(v * 255))); }

        /// <summary>The equations a PNG carries (its wvEq chunk); null: none.</summary>
        public static byte[] FromPng(string path)
        {
            try
            {
                var b = File.ReadAllBytes(path); int at = 8;
                while (at + 12 <= b.Length)
                {
                    int len = (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3];
                    string type = System.Text.Encoding.ASCII.GetString(b, at + 4, 4);
                    if (len < 0 || at + 12 + len > b.Length) return null;
                    if (type == ChunkType) { var d = new byte[len]; Buffer.BlockCopy(b, at + 8, d, 0, len); return d; }
                    if (type == "IEND") return null;
                    at += 12 + len;
                }
            }
            catch (Exception) { }
            return null;
        }
    }
}
