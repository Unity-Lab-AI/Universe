// Universe · render · our own JPEG 2000 Part 1 codestream (.j2k) for one picture's quantised wavelet terms, written and read by our
// own code from the published specification (ITU-T T.800, the same text as ISO/IEC 15444-1): the irreversible 9/7 transform's terms,
// three planes under the irreversible colour transform, a dead-zone quantiser with one step per subband (QCD, scalar expounded), one
// tile, one quality layer, LRCP order, 64 x 64 code-blocks. Tier 1: the three coding passes per bit plane (significance propagation,
// magnitude refinement, cleanup with its run mode) and the MQ arithmetic coder with its 19 contexts (Annexes C and D). Tier 2: one
// packet per resolution and plane, its header with tag trees for inclusion and zero bit-planes, the passes' code words, the lengths
// (Annex B). The reader is the exact inverse, so the terms read back can be checked against the terms written, with our code only.
// Every line ours; nothing of anyone else's in it. (docs/CONVERSION-C1.md, R1 and R2.)
using System;
using System.Collections.Generic;

namespace Universe.Render
{
    internal static class J2kCodestream
    {
        public const int Cb = 64;   // the code-blocks' side

        // ── the MQ coder (T.800 Annex C): the probability states, the encoder and the decoder ──
        private static readonly ushort[] Qe = { 0x5601, 0x3401, 0x1801, 0x0AC1, 0x0521, 0x0221, 0x5601, 0x5401, 0x4801, 0x3801, 0x3001, 0x2401, 0x1C01, 0x1601, 0x5601, 0x5401, 0x5101, 0x4801, 0x3801, 0x3401, 0x3001, 0x2801, 0x2401, 0x2201, 0x1C01, 0x1801, 0x1601, 0x1401, 0x1201, 0x1101, 0x0AC1, 0x09C1, 0x08A1, 0x0521, 0x0441, 0x02A1, 0x0221, 0x0141, 0x0111, 0x0085, 0x0049, 0x0025, 0x0015, 0x0009, 0x0005, 0x0001, 0x5601 };
        private static readonly byte[] Nmps = { 1, 2, 3, 4, 5, 38, 7, 8, 9, 10, 11, 12, 13, 29, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 45, 46 };
        private static readonly byte[] Nlps = { 1, 6, 9, 12, 29, 33, 6, 14, 14, 14, 17, 18, 20, 21, 14, 14, 15, 16, 17, 18, 19, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 46 };
        private static readonly byte[] Swit = { 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        private const int CtxRun = 17, CtxUni = 18;
        // each context's state index and its more probable symbol, at the start of every code-block (D.7: run 3, uniform 46, zero coding 0 at 4)
        private static void ResetContexts(byte[] st, byte[] mps) { for (int i = 0; i < 19; i++) { st[i] = 0; mps[i] = 0; } st[0] = 4; st[CtxRun] = 3; st[CtxUni] = 46; }

        private sealed class MqEncoder
        {
            private uint _a = 0x8000, _c; private int _ct = 12; private readonly List<byte> _out = new List<byte> { 0 }; private int _bp;   // (_out[0]: the byte before the first, never written)
            public readonly byte[] St = new byte[19], Mps = new byte[19];
            public MqEncoder() { ResetContexts(St, Mps); }
            public void Encode(int d, int cx)
            {
                int i = St[cx]; uint q = Qe[i];
                if (d == Mps[cx])
                {
                    _a -= q;
                    if ((_a & 0x8000) == 0) { if (_a < q) _a = q; else _c += q; St[cx] = Nmps[i]; Renorm(); }
                    else _c += q;
                }
                else
                {
                    _a -= q;
                    if (_a < q) _c += q; else _a = q;
                    if (Swit[i] != 0) Mps[cx] = (byte)(1 - Mps[cx]);
                    St[cx] = Nlps[i]; Renorm();
                }
            }
            private void Renorm() { do { _a <<= 1; _c <<= 1; _ct--; if (_ct == 0) ByteOut(); } while ((_a & 0x8000) == 0); }
            private void Put(int b) { _bp++; if (_bp < _out.Count) _out[_bp] = (byte)b; else _out.Add((byte)b); }
            private void ByteOut()
            {
                if (_out[_bp] == 0xFF) { Put((int)(_c >> 20)); _c &= 0xFFFFF; _ct = 7; }
                else if (_c < 0x8000000) { Put((int)(_c >> 19)); _c &= 0x7FFFF; _ct = 8; }
                else
                {
                    _out[_bp]++;
                    if (_out[_bp] == 0xFF) { _c &= 0x7FFFFFF; Put((int)(_c >> 20)); _c &= 0xFFFFF; _ct = 7; }
                    else { Put((int)(_c >> 19)); _c &= 0x7FFFF; _ct = 8; }
                }
            }
            /// <summary>Ends the code word (C.2.9: as many 1 bits as can be set, two bytes out) and gives its bytes.</summary>
            public byte[] Flush()
            {
                uint temp = _c + _a; _c |= 0xFFFF; if (_c >= temp) _c -= 0x8000;
                _c <<= _ct; ByteOut(); _c <<= _ct; ByteOut();
                int n = _bp; if (_out[n] == 0xFF) n--;                                   // (a last 0xFF is left out)
                var b = new byte[n]; for (int i = 0; i < n; i++) b[i] = _out[i + 1]; return b;
            }
        }

        private sealed class MqDecoder
        {
            private uint _a, _c; private int _ct, _bp; private readonly byte[] _d; private readonly int _end;
            public readonly byte[] St = new byte[19], Mps = new byte[19];
            public MqDecoder(byte[] d, int start, int len)
            {
                _d = d; _bp = start; _end = start + len; ResetContexts(St, Mps);
                _c = (uint)B(_bp) << 16; ByteIn(); _c <<= 7; _ct -= 7; _a = 0x8000;
            }
            private int B(int at) { return at < _end ? _d[at] : 0xFF; }                 // (past the end it reads as 0xFF)
            private void ByteIn()
            {
                if (B(_bp) == 0xFF)
                {
                    if (B(_bp + 1) > 0x8F) { _c += 0xFF00; _ct = 8; }
                    else { _bp++; _c += (uint)B(_bp) << 9; _ct = 7; }
                }
                else { _bp++; _c += (uint)B(_bp) << 8; _ct = 8; }
            }
            public int Decode(int cx)
            {
                int i = St[cx]; uint q = Qe[i]; int d;
                _a -= q;
                if ((_c >> 16) < q)
                {
                    if (_a < q) { _a = q; d = Mps[cx]; St[cx] = Nmps[i]; }
                    else { _a = q; d = 1 - Mps[cx]; if (Swit[i] != 0) Mps[cx] = (byte)(1 - Mps[cx]); St[cx] = Nlps[i]; }
                    Renorm();
                }
                else
                {
                    _c -= q << 16;
                    if ((_a & 0x8000) == 0)
                    {
                        if (_a < q) { d = 1 - Mps[cx]; if (Swit[i] != 0) Mps[cx] = (byte)(1 - Mps[cx]); St[cx] = Nlps[i]; }
                        else { d = Mps[cx]; St[cx] = Nmps[i]; }
                        Renorm();
                    }
                    else d = Mps[cx];
                }
                return d;
            }
            private void Renorm() { do { if (_ct == 0) ByteIn(); _a <<= 1; _c <<= 1; _ct--; } while ((_a & 0x8000) == 0); }
        }

        // ── tier 1 (T.800 Annex D): one code-block's terms coded bit plane by bit plane ──
        // the band: 0 LL, 1 HL, 2 LH, 3 HH. The zero-coding context from the significant neighbours (Table D.1)
        private static int ZcCtx(int band, int h, int v, int d)
        {
            if (band == 1) { int t = h; h = v; v = t; }
            if (band == 3)
            {
                int hv = h + v;
                if (d >= 3) return 8;
                if (d == 2) return hv >= 1 ? 7 : 6;
                if (d == 1) return hv >= 2 ? 5 : hv == 1 ? 4 : 3;
                return hv >= 2 ? 2 : hv == 1 ? 1 : 0;
            }
            if (h == 2) return 8;
            if (h == 1) return v >= 1 ? 7 : d >= 1 ? 6 : 5;
            if (v == 2) return 4;
            if (v == 1) return 3;
            return d >= 2 ? 2 : d == 1 ? 1 : 0;
        }

        // the block's state: each term's significance, its sign, whether it was coded in this plane's first pass, whether it was refined
        private sealed class Block
        {
            public readonly int W, H, Band; public readonly bool[] Sig, Neg, Visit, Refined; public readonly int[] Mag;
            public Block(int w, int h, int band) { W = w; H = h; Band = band; int n = w * h; Sig = new bool[n]; Neg = new bool[n]; Visit = new bool[n]; Refined = new bool[n]; Mag = new int[n]; }
            private bool S(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && Sig[y * W + x]; }
            private int Sgn(int x, int y) { if (!S(x, y)) return 0; return Neg[y * W + x] ? -1 : 1; }
            public void Counts(int x, int y, out int h, out int v, out int d)
            {
                h = (S(x - 1, y) ? 1 : 0) + (S(x + 1, y) ? 1 : 0); v = (S(x, y - 1) ? 1 : 0) + (S(x, y + 1) ? 1 : 0);
                d = (S(x - 1, y - 1) ? 1 : 0) + (S(x + 1, y - 1) ? 1 : 0) + (S(x - 1, y + 1) ? 1 : 0) + (S(x + 1, y + 1) ? 1 : 0);
            }
            public int Zc(int x, int y) { int h, v, d; Counts(x, y, out h, out v, out d); return ZcCtx(Band, h, v, d); }
            // the sign's context and the bit it is turned by (Tables D.2 and D.3)
            public int Sc(int x, int y, out int xor)
            {
                int hc = Math.Max(-1, Math.Min(1, Sgn(x - 1, y) + Sgn(x + 1, y))), vc = Math.Max(-1, Math.Min(1, Sgn(x, y - 1) + Sgn(x, y + 1)));
                xor = 0;
                if (hc == 1) return vc == 1 ? 13 : vc == 0 ? 12 : 11;
                if (hc == 0) { if (vc == -1) { xor = 1; return 10; } return vc == 1 ? 10 : 9; }
                xor = 1; return vc == 1 ? 11 : vc == 0 ? 12 : 13;
            }
            public int Mr(int x, int y) { int i = y * W + x; if (Refined[i]) return 16; int h, v, d; Counts(x, y, out h, out v, out d); return h + v + d > 0 ? 15 : 14; }
        }

        // the order the terms are visited in: stripes four rows tall, each column of a stripe top to bottom, the columns left to right
        private static IEnumerable<int[]> Stripes(int w, int h)
        {
            for (int y0 = 0; y0 < h; y0 += 4)
                for (int x = 0; x < w; x++)
                    yield return new[] { x, y0, Math.Min(4, h - y0) };
        }

        /// <summary>One code-block's terms (sign and magnitude) coded: its bytes, how many bit planes it has, how many passes.</summary>
        private static byte[] CodeBlock(int[] val, int w, int h, int band, out int planes, out int passes)
        {
            var b = new Block(w, h, band); int top = 0;
            for (int i = 0; i < val.Length; i++) { b.Mag[i] = Math.Abs(val[i]); b.Neg[i] = val[i] < 0; top = Math.Max(top, b.Mag[i]); }
            planes = 0; while ((top >> planes) != 0) planes++;
            passes = 0; if (planes == 0) return new byte[0];
            var mq = new MqEncoder();
            for (int p = planes - 1; p >= 0; p--)
            {
                if (p != planes - 1)
                {
                    // significance propagation: the terms not yet significant with a significant neighbour
                    foreach (var s in Stripes(w, h))
                        for (int k = 0; k < s[2]; k++)
                        {
                            int x = s[0], y = s[1] + k, i = y * w + x; if (b.Sig[i]) continue;
                            int cx = b.Zc(x, y); if (cx == 0) continue;
                            int bit = (b.Mag[i] >> p) & 1; mq.Encode(bit, cx); b.Visit[i] = true;
                            if (bit == 1) { int xor; int sc = b.Sc(x, y, out xor); mq.Encode((b.Neg[i] ? 1 : 0) ^ xor, sc); b.Sig[i] = true; }
                        }
                    passes++;
                    // magnitude refinement: the terms significant before this plane
                    foreach (var s in Stripes(w, h))
                        for (int k = 0; k < s[2]; k++)
                        {
                            int x = s[0], y = s[1] + k, i = y * w + x; if (!b.Sig[i] || b.Visit[i]) continue;
                            mq.Encode((b.Mag[i] >> p) & 1, b.Mr(x, y)); b.Refined[i] = true;
                        }
                    passes++;
                }
                // cleanup: everything not yet coded in this plane, four at a time where a whole column is quiet
                foreach (var s in Stripes(w, h))
                {
                    int x = s[0], y0 = s[1], k0 = 0;
                    if (s[2] == 4)
                    {
                        bool quiet = true;
                        for (int k = 0; k < 4 && quiet; k++) { int i = (y0 + k) * w + x; if (b.Sig[i] || b.Visit[i] || b.Zc(x, y0 + k) != 0) quiet = false; }
                        if (quiet)
                        {
                            int first = -1; for (int k = 0; k < 4; k++) if (((b.Mag[(y0 + k) * w + x] >> p) & 1) == 1) { first = k; break; }
                            mq.Encode(first >= 0 ? 1 : 0, CtxRun);
                            if (first < 0) continue;
                            mq.Encode(first >> 1, CtxUni); mq.Encode(first & 1, CtxUni);
                            { int i = (y0 + first) * w + x, xor; int sc = b.Sc(x, y0 + first, out xor); mq.Encode((b.Neg[i] ? 1 : 0) ^ xor, sc); b.Sig[i] = true; }
                            k0 = first + 1;
                        }
                    }
                    for (int k = k0; k < s[2]; k++)
                    {
                        int y = y0 + k, i = y * w + x; if (b.Sig[i] || b.Visit[i]) continue;
                        int bit = (b.Mag[i] >> p) & 1; mq.Encode(bit, b.Zc(x, y));
                        if (bit == 1) { int xor; int sc = b.Sc(x, y, out xor); mq.Encode((b.Neg[i] ? 1 : 0) ^ xor, sc); b.Sig[i] = true; }
                    }
                }
                passes++;
                Array.Clear(b.Visit, 0, b.Visit.Length);
            }
            return mq.Flush();
        }

        /// <summary>The inverse of <see cref="CodeBlock"/>: the terms back from the block's bytes, its top bit plane and its passes.</summary>
        private static int[] DecodeBlock(byte[] d, int at, int len, int w, int h, int band, int planes, int passes)
        {
            var b = new Block(w, h, band); var val = new int[w * h]; if (planes <= 0 || passes <= 0) return val;
            var mq = new MqDecoder(d, at, len); int done = 0;
            for (int p = planes - 1; p >= 0 && done < passes; p--)
            {
                if (p != planes - 1)
                {
                    foreach (var s in Stripes(w, h))
                        for (int k = 0; k < s[2]; k++)
                        {
                            int x = s[0], y = s[1] + k, i = y * w + x; if (b.Sig[i]) continue;
                            int cx = b.Zc(x, y); if (cx == 0) continue;
                            int bit = mq.Decode(cx); b.Visit[i] = true;
                            if (bit == 1) { int xor; int sc = b.Sc(x, y, out xor); b.Neg[i] = (mq.Decode(sc) ^ xor) == 1; b.Sig[i] = true; b.Mag[i] |= 1 << p; }
                        }
                    if (++done >= passes) break;
                    foreach (var s in Stripes(w, h))
                        for (int k = 0; k < s[2]; k++)
                        {
                            int x = s[0], y = s[1] + k, i = y * w + x; if (!b.Sig[i] || b.Visit[i]) continue;
                            if (mq.Decode(b.Mr(x, y)) == 1) b.Mag[i] |= 1 << p; b.Refined[i] = true;
                        }
                    if (++done >= passes) break;
                }
                foreach (var s in Stripes(w, h))
                {
                    int x = s[0], y0 = s[1], k0 = 0;
                    if (s[2] == 4)
                    {
                        bool quiet = true;
                        for (int k = 0; k < 4 && quiet; k++) { int i = (y0 + k) * w + x; if (b.Sig[i] || b.Visit[i] || b.Zc(x, y0 + k) != 0) quiet = false; }
                        if (quiet)
                        {
                            if (mq.Decode(CtxRun) == 0) continue;
                            int first = (mq.Decode(CtxUni) << 1) | mq.Decode(CtxUni);
                            { int i = (y0 + first) * w + x, xor; int sc = b.Sc(x, y0 + first, out xor); b.Neg[i] = (mq.Decode(sc) ^ xor) == 1; b.Sig[i] = true; b.Mag[i] |= 1 << p; }
                            k0 = first + 1;
                        }
                    }
                    for (int k = k0; k < s[2]; k++)
                    {
                        int y = y0 + k, i = y * w + x; if (b.Sig[i] || b.Visit[i]) continue;
                        if (mq.Decode(b.Zc(x, y)) == 1) { int xor; int sc = b.Sc(x, y, out xor); b.Neg[i] = (mq.Decode(sc) ^ xor) == 1; b.Sig[i] = true; b.Mag[i] |= 1 << p; }
                    }
                }
                done++;
                Array.Clear(b.Visit, 0, b.Visit.Length);
            }
            for (int i = 0; i < val.Length; i++) val[i] = b.Neg[i] ? -b.Mag[i] : b.Mag[i];
            return val;
        }

        // ── tier 2 (T.800 Annex B): packet headers, bit by bit with the stuffing after 0xFF, and the tag trees ──
        private sealed class BitOut
        {
            public readonly List<byte> Bytes = new List<byte>(); private int _cur, _n, _room = 8;
            public void Bit(int b)
            {
                _cur = (_cur << 1) | (b & 1); _n++;
                if (_n == _room) { Bytes.Add((byte)_cur); _room = _cur == 0xFF ? 7 : 8; _cur = 0; _n = 0; }
            }
            public void Bits(int v, int n) { for (int i = n - 1; i >= 0; i--) Bit((v >> i) & 1); }
            /// <summary>Pads the last byte with zeros; after a final 0xFF a zero byte follows (B.10.1).</summary>
            public void End() { if (_n > 0) { Bytes.Add((byte)(_cur << (_room - _n))); _room = Bytes[Bytes.Count - 1] == 0xFF ? 7 : 8; } if (Bytes.Count > 0 && Bytes[Bytes.Count - 1] == 0xFF) Bytes.Add(0); }
        }
        private sealed class BitIn
        {
            private readonly byte[] _d; public int At; private int _cur, _left, _prev = -1;
            public BitIn(byte[] d, int at) { _d = d; At = at; }
            public int Bit()
            {
                if (_left == 0) { _cur = At < _d.Length ? _d[At] : 0; At++; _left = _prev == 0xFF ? 7 : 8; _prev = _cur; }
                _left--; return (_cur >> _left) & 1;
            }
            public int Bits(int n) { int v = 0; for (int i = 0; i < n; i++) v = (v << 1) | Bit(); return v; }
            /// <summary>Skips to the next whole byte (and the zero byte that follows a final 0xFF).</summary>
            public void End() { _left = 0; if (_prev == 0xFF) At++; _prev = -1; }
        }

        // a tag tree over a grid of code-blocks: each node the least of the values under it; each value said only as far as asked
        private sealed class TagTree
        {
            private readonly int[][] _val, _low; private readonly bool[][] _known; private readonly int[] _w, _h; private readonly int _levels;
            public TagTree(int w, int h)
            {
                var ws = new List<int>(); var hs = new List<int>();
                do { ws.Add(w); hs.Add(h); w = (w + 1) / 2; h = (h + 1) / 2; } while (ws[ws.Count - 1] * hs[hs.Count - 1] > 1);
                _levels = ws.Count; _w = ws.ToArray(); _h = hs.ToArray();
                _val = new int[_levels][]; _low = new int[_levels][]; _known = new bool[_levels][];
                for (int l = 0; l < _levels; l++) { int n = _w[l] * _h[l]; _val[l] = new int[n]; _low[l] = new int[n]; _known[l] = new bool[n]; for (int i = 0; i < n; i++) _val[l][i] = int.MaxValue; }
            }
            public void Set(int x, int y, int v)
            {
                for (int l = 0; l < _levels; l++) { int i = y * _w[l] + x; if (v < _val[l][i]) _val[l][i] = v; x >>= 1; y >>= 1; }
            }
            private int[] Path(int x, int y) { var p = new int[_levels]; for (int l = 0; l < _levels; l++) { p[l] = y * _w[l] + x; x >>= 1; y >>= 1; } return p; }
            public void Encode(BitOut o, int x, int y, int threshold)
            {
                var p = Path(x, y); int low = 0;
                for (int l = _levels - 1; l >= 0; l--)
                {
                    int i = p[l]; if (low > _low[l][i]) _low[l][i] = low; else low = _low[l][i];
                    while (low < threshold)
                    {
                        if (low >= _val[l][i]) { if (!_known[l][i]) { o.Bit(1); _known[l][i] = true; } break; }
                        o.Bit(0); low++;
                    }
                    _low[l][i] = low;
                }
            }
            /// <summary>Reads as far as the threshold; the value if it is below it, otherwise the threshold or more (unknown yet).</summary>
            public int Decode(BitIn r, int x, int y, int threshold)
            {
                var p = Path(x, y); int low = 0;
                for (int l = _levels - 1; l >= 0; l--)
                {
                    int i = p[l]; if (low > _low[l][i]) _low[l][i] = low; else low = _low[l][i];
                    while (low < threshold && low < _val[l][i])
                    {
                        if (r.Bit() == 1) _val[l][i] = low; else low++;
                    }
                    _low[l][i] = low;
                }
                return _val[0][p[0]] < int.MaxValue ? _val[0][p[0]] : low;
            }
        }

        private static void Passes(BitOut o, int n)
        {
            if (n == 1) o.Bit(0);
            else if (n == 2) o.Bits(2, 2);
            else if (n <= 5) { o.Bits(3, 2); o.Bits(n - 3, 2); }
            else if (n <= 36) { o.Bits(15, 4); o.Bits(n - 6, 5); }
            else { o.Bits(511, 9); o.Bits(n - 37, 7); }
        }
        private static int Passes(BitIn r)
        {
            if (r.Bit() == 0) return 1;
            if (r.Bit() == 0) return 2;
            int v = r.Bits(2); if (v < 3) return 3 + v;
            v = r.Bits(5); if (v < 31) return 6 + v;
            return 37 + r.Bits(7);
        }
        private static int Log2(int n) { int k = 0; while ((1 << (k + 1)) <= n) k++; return k; }

        // ── the picture's layout: our dyadic one (each level's low corner top left, the high halves right and below) as JPEG 2000's
        // resolutions and subbands, every side a multiple of 64 so each subband is exactly half the one above ──
        private sealed class Sub { public int Band, X0, Y0, W, H, Index; public int Bw, Bh; }
        private static List<Sub>[] Layout(int w, int h, int levels)
        {
            var res = new List<Sub>[levels + 1]; int idx = 0;
            res[0] = new List<Sub> { new Sub { Band = 0, X0 = 0, Y0 = 0, W = w >> levels, H = h >> levels, Index = idx++ } };
            for (int r = 1; r <= levels; r++)
            {
                int lv = levels - r + 1, sw = w >> lv, sh = h >> lv;   // (resolution r: the subbands of decomposition level levels - r + 1)
                res[r] = new List<Sub> { new Sub { Band = 1, X0 = sw, Y0 = 0, W = sw, H = sh, Index = idx++ }, new Sub { Band = 2, X0 = 0, Y0 = sh, W = sw, H = sh, Index = idx++ }, new Sub { Band = 3, X0 = sw, Y0 = sh, W = sw, H = sh, Index = idx++ } };
            }
            foreach (var rl in res) foreach (var s in rl) { s.Bw = (s.W + Cb - 1) / Cb; s.Bh = (s.H + Cb - 1) / Cb; }
            return res;
        }

        private static void U16(List<byte> o, int v) { o.Add((byte)(v >> 8)); o.Add((byte)v); }
        private static void U32(List<byte> o, long v) { o.Add((byte)(v >> 24)); o.Add((byte)(v >> 16)); o.Add((byte)(v >> 8)); o.Add((byte)v); }
        private static int R16(byte[] d, int at) { return (d[at] << 8) | d[at + 1]; }
        private static long R32(byte[] d, int at) { return ((long)d[at] << 24) | ((long)d[at + 1] << 16) | ((long)d[at + 2] << 8) | d[at + 3]; }

        /// <summary>A subband's step on JPEG 2000's grid (QCD, scalar expounded): Δ = 2^(R − ε)(1 + μ/2048), R the nominal range of the
        /// band (8 bits plus 0 for LL, 1 for HL and LH, 2 for HH); the 16-bit entry (ε above μ) and the step it stands for.</summary>
        public static ushort StepEntry(double step, int band, out double gridStep)
        {
            int R = 8 + (band == 0 ? 0 : band == 3 ? 2 : 1);
            int e = R - (int)Math.Floor(Math.Log(step, 2)); double m = (step / Math.Pow(2, R - e) - 1) * 2048; int mu = (int)Math.Round(m);
            if (mu >= 2048) { mu = 0; e--; }
            e = Math.Max(0, Math.Min(31, e)); mu = Math.Max(0, Math.Min(2047, mu));
            gridStep = Math.Pow(2, R - e) * (1 + mu / 2048.0);
            return (ushort)((e << 11) | mu);
        }
        public static double StepOf(ushort entry, int band) { int R = 8 + (band == 0 ? 0 : band == 3 ? 2 : 1), e = entry >> 11, mu = entry & 2047; return Math.Pow(2, R - e) * (1 + mu / 2048.0); }

        /// <summary>The codestream for three planes of quantised terms (each w x h in our dyadic layout, the planes Y, Cb, Cr under the
        /// irreversible colour transform), <paramref name="levels"/> decompositions, and each plane's steps: one entry per subband (LL, then
        /// HL, LH, HH from the coarsest level down: 3 levels + 1); the first plane's in the QCD, any other plane's that differ in a QCC.</summary>
        public static byte[] Write(int[][] q, int w, int h, int levels, ushort[][] qcd)
        {
            var res = Layout(w, h, levels); int nsub = 3 * levels + 1;
            // the guard bits: enough that every term's magnitude fits under Mb = G + ε − 1 bit planes
            int guard = 1;
            foreach (var rl in res) foreach (var s in rl)
            {
                for (int c = 0; c < q.Length; c++)
                {
                    int eps = qcd[c][s.Index] >> 11, top = 0;
                    for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++) top = Math.Max(top, Math.Abs(q[c][(s.Y0 + y) * w + s.X0 + x]));
                    int planes = 0; while ((top >> planes) != 0) planes++;
                    guard = Math.Max(guard, planes - eps + 1);
                }
            }
            if (guard > 7) throw new InvalidOperationException("the terms are too large for the steps (more than 7 guard bits)");

            var o = new List<byte>();
            U16(o, 0xFF4F);                                                                      // SOC
            U16(o, 0xFF51); U16(o, 38 + 3 * q.Length); U16(o, 0);                               // SIZ: its length, Rsiz 0 (Part 1)
            U32(o, w); U32(o, h); U32(o, 0); U32(o, 0); U32(o, w); U32(o, h); U32(o, 0); U32(o, 0); U16(o, q.Length);
            for (int c = 0; c < q.Length; c++) { o.Add(7); o.Add(1); o.Add(1); }               // (each plane 8-bit unsigned, not subsampled)
            U16(o, 0xFF52); U16(o, 12); o.Add(0); o.Add(0); U16(o, 1); o.Add((byte)(q.Length == 3 ? 1 : 0));   // COD: LRCP, one layer, the colour transform
            o.Add((byte)levels); o.Add(4); o.Add(4); o.Add(0); o.Add(0);                        // (levels, 64 x 64 blocks, no block options, the 9/7)
            U16(o, 0xFF5C); U16(o, 3 + 2 * nsub); o.Add((byte)((guard << 5) | 2)); for (int i = 0; i < nsub; i++) U16(o, qcd[0][i]);   // QCD: the first plane's steps
            for (int c = 1; c < q.Length; c++)
            {
                bool same = true; for (int i = 0; i < nsub; i++) if (qcd[c][i] != qcd[0][i]) same = false; if (same) continue;
                U16(o, 0xFF5D); U16(o, 4 + 2 * nsub); o.Add((byte)c); o.Add((byte)((guard << 5) | 2)); for (int i = 0; i < nsub; i++) U16(o, qcd[c][i]);   // QCC: this plane's own
            }
            int sot = o.Count; U16(o, 0xFF90); U16(o, 10); U16(o, 0); U32(o, 0); o.Add(0); o.Add(1);   // SOT (its length filled in below)
            U16(o, 0xFF93);                                                                      // SOD

            // LRCP with one layer: each resolution, each plane, one packet
            for (int r = 0; r <= levels; r++)
                for (int c = 0; c < q.Length; c++)
                {
                    var head = new BitOut(); var body = new List<byte>(); bool any = false;
                    var blocks = new List<KeyValuePair<Sub, object[]>>();
                    foreach (var s in res[r])
                    {
                        int eps = qcd[c][s.Index] >> 11, mb = guard + eps - 1;
                        var incl = new TagTree(s.Bw, s.Bh); var zero = new TagTree(s.Bw, s.Bh); var coded = new object[s.Bw * s.Bh];
                        for (int by = 0; by < s.Bh; by++)
                            for (int bx = 0; bx < s.Bw; bx++)
                            {
                                int cw = Math.Min(Cb, s.W - bx * Cb), ch = Math.Min(Cb, s.H - by * Cb); var v = new int[cw * ch];
                                for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) v[y * cw + x] = q[c][(s.Y0 + by * Cb + y) * w + s.X0 + bx * Cb + x];
                                int planes, passes; var bytes = CodeBlock(v, cw, ch, s.Band, out planes, out passes);
                                coded[by * s.Bw + bx] = new object[] { bytes, planes, passes };
                                incl.Set(bx, by, passes > 0 ? 0 : 1); zero.Set(bx, by, mb - planes); if (passes > 0) any = true;
                            }
                        blocks.Add(new KeyValuePair<Sub, object[]>(s, new object[] { incl, zero, coded }));
                    }
                    head.Bit(any ? 1 : 0);
                    if (any)
                        foreach (var kv in blocks)
                        {
                            var s = kv.Key; var incl = (TagTree)kv.Value[0]; var zero = (TagTree)kv.Value[1]; var coded = (object[])kv.Value[2];
                            for (int by = 0; by < s.Bh; by++)
                                for (int bx = 0; bx < s.Bw; bx++)
                                {
                                    var cb = (object[])coded[by * s.Bw + bx]; var bytes = (byte[])cb[0]; int passes = (int)cb[2];
                                    incl.Encode(head, bx, by, 1); if (passes == 0) continue;
                                    zero.Encode(head, bx, by, int.MaxValue);
                                    Passes(head, passes);
                                    int lblock = 3, need = 0; while ((1 << need) <= bytes.Length) need++;   // (the bits its length needs)
                                    int extra = Math.Max(0, need - (lblock + Log2(passes)));
                                    for (int k = 0; k < extra; k++) head.Bit(1); head.Bit(0); lblock += extra;
                                    head.Bits(bytes.Length, lblock + Log2(passes));
                                    body.AddRange(bytes);
                                }
                        }
                    head.End(); o.AddRange(head.Bytes); o.AddRange(body);
                }
            long psot = o.Count - sot; o[sot + 6] = (byte)(psot >> 24); o[sot + 7] = (byte)(psot >> 16); o[sot + 8] = (byte)(psot >> 8); o[sot + 9] = (byte)psot;
            U16(o, 0xFFD9);                                                                      // EOC
            return o.ToArray();
        }

        /// <summary>The inverse of <see cref="Write"/>: the planes of terms back (our dyadic layout), the size, the levels and the QCD's
        /// entries. Reads the codestreams <see cref="Write"/> makes (one tile, one layer, LRCP); null for anything else.</summary>
        public static int[][] Read(byte[] d, out int w, out int h, out int levels, out ushort[][] qcd)
        {
            w = h = levels = 0; qcd = null; ushort[] main = null; var own = new Dictionary<int, ushort[]>();
            if (d.Length < 4 || R16(d, 0) != 0xFF4F) return null;
            int at = 2, comps = 0, guard = 0, layers = 0;
            while (at + 4 <= d.Length)
            {
                int m = R16(d, at), len = R16(d, at + 2);
                if (m == 0xFF51) { w = (int)R32(d, at + 6); h = (int)R32(d, at + 10); comps = R16(d, at + 38); }
                else if (m == 0xFF52) { if (d[at + 4] != 0 || d[at + 5] != 0) return null; layers = R16(d, at + 6); levels = d[at + 9]; if (d[at + 10] != 4 || d[at + 11] != 4 || d[at + 13] != 0) return null; }
                else if (m == 0xFF5C) { if ((d[at + 4] & 31) != 2) return null; guard = d[at + 4] >> 5; int n = (len - 3) / 2; main = new ushort[n]; for (int i = 0; i < n; i++) main[i] = (ushort)R16(d, at + 5 + 2 * i); }
                else if (m == 0xFF5D) { if ((d[at + 5] & 31) != 2 || (d[at + 5] >> 5) != guard) return null; int n = (len - 4) / 2; var e = new ushort[n]; for (int i = 0; i < n; i++) e[i] = (ushort)R16(d, at + 6 + 2 * i); own[d[at + 4]] = e; }   // (a plane's own steps; the guard bits ours are the same in all)
                else if (m == 0xFF90) { at += 2 + len; if (R16(d, at) != 0xFF93) return null; at += 2; break; }
                at += 2 + len;
            }
            if (w <= 0 || h <= 0 || comps <= 0 || main == null || layers != 1 || main.Length != 3 * levels + 1) return null;
            qcd = new ushort[comps][]; for (int c = 0; c < comps; c++) { ushort[] e; qcd[c] = own.TryGetValue(c, out e) && e.Length == main.Length ? e : main; }
            var res = Layout(w, h, levels); var q = new int[comps][]; for (int c = 0; c < comps; c++) q[c] = new int[w * h];
            for (int r = 0; r <= levels; r++)
                for (int c = 0; c < comps; c++)
                {
                    var bin = new BitIn(d, at); var plan = new List<int[]>();   // (each block read: subband index, bx, by, planes, passes, length)
                    if (bin.Bit() == 1)
                        foreach (var s in res[r])
                        {
                            int eps = qcd[c][s.Index] >> 11, mb = guard + eps - 1; var incl = new TagTree(s.Bw, s.Bh); var zero = new TagTree(s.Bw, s.Bh);
                            for (int by = 0; by < s.Bh; by++)
                                for (int bx = 0; bx < s.Bw; bx++)
                                {
                                    if (incl.Decode(bin, bx, by, 1) >= 1) continue;
                                    int z = zero.Decode(bin, bx, by, int.MaxValue), passes = Passes(bin), lblock = 3;
                                    while (bin.Bit() == 1) lblock++;
                                    int len = bin.Bits(lblock + Log2(passes));
                                    plan.Add(new[] { s.Index, bx, by, mb - z, passes, len });
                                }
                        }
                    bin.End(); at = bin.At;
                    foreach (var pb in plan)
                    {
                        Sub s = null; foreach (var x in res[r]) if (x.Index == pb[0]) s = x;
                        int cw = Math.Min(Cb, s.W - pb[1] * Cb), ch = Math.Min(Cb, s.H - pb[2] * Cb);
                        var v = DecodeBlock(d, at, pb[5], cw, ch, s.Band, pb[3], pb[4]); at += pb[5];
                        for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) q[c][(s.Y0 + pb[2] * Cb + y) * w + s.X0 + pb[1] * Cb + x] = v[y * cw + x];
                    }
                }
            return q;
        }
    }
}
