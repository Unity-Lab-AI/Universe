// Universe · render · our own VP9 reading, the other side of Vp9Writer: the key frames our writer makes (on the processor or the
// graphics card), read back into their picture exactly as a player rebuilds them, every line ours, from the published VP9
// bitstream specification: the uncompressed header, the tiles, the boolean decoder (section 9.2), each superblock's partition, each
// block's skip, transform size and DC prediction, the coefficients in the token tree with the default odds, the inverse transforms
// and the loop filter (the writer's own, run as the decoder runs it); and the change frames between: each block the frame before
// moved by its motion (ZEROMV, NEARESTMV, NEARMV or NEWMV against the candidates round it, found as the writer finds them), plus
// its coefficients. Only what our writer writes is read: a frame using anything else (another prediction mode, a horizontal or
// vertical partition) is said to be beyond it. And the frames of a
// WebM our WebmFile wrote: each SimpleBlock's time, whether it is a key frame, and its bytes.
using System;
using System.Collections.Generic;

namespace Universe.Render
{
    internal sealed partial class Vp9Writer
    {
        // the boolean decoder of section 9.2, bit by bit
        private sealed class BoolR
        {
            private readonly byte[] _d; private int _pos, _bit; private readonly int _end; private int _value, _range;
            public BoolR(byte[] d, int at, int n) { _d = d; _pos = at; _end = at + n; _value = 0; for (int i = 0; i < 8; i++) _value = (_value << 1) | Bit(); _range = 255; if (Read(128) != 0) throw new InvalidOperationException("a tile's marker bit is not 0"); }
            int Bit() { if (_pos >= _end) return 0; int b = (_d[_pos] >> (7 - _bit)) & 1; if (++_bit == 8) { _bit = 0; _pos++; } return b; }
            public int Read(int p)
            {
                int split = 1 + (((_range - 1) * p) >> 8), r;
                if (_value < split) { _range = split; r = 0; } else { _range -= split; _value -= split; r = 1; }
                while (_range < 128) { _value = (_value << 1) | Bit(); _range <<= 1; }
                return r;
            }
        }
        // plain bits, most significant first
        private sealed class RawR
        {
            private readonly byte[] _d; private int _at; public RawR(byte[] d) { _d = d; }
            public int U(int n) { int v = 0; for (int i = 0; i < n; i++) { v = (v << 1) | ((_d[_at >> 3] >> (7 - (_at & 7))) & 1); _at++; } return v; }
            public int Bytes { get { return (_at + 7) >> 3; } }
        }

        /// <summary>A key frame our writer made, read into its picture: RGB, three bytes a pixel, top row first, at its shown size
        /// (<paramref name="w"/> x <paramref name="h"/>). Throws for a change frame or anything our writer never writes.</summary>
        public static byte[] DecodeKey(byte[] f, out int w, out int h) { Vp9Writer none = null; return Read(f, ref none, out w, out h); }

        /// <summary>A clip's frames read in their order, each kept as the next one's reference: key frames and the change frames
        /// between them.</summary>
        internal sealed class Reader
        {
            private Vp9Writer _v;
            /// <summary>The next frame of the clip, read into its picture (RGB, three bytes a pixel, top row first, its shown size).
            /// A change frame needs the frames before it read first (from its key frame on).</summary>
            public byte[] Next(byte[] f, out int w, out int h) { return Read(f, ref _v, out w, out h); }
        }
        private static byte[] Read(byte[] f, ref Vp9Writer prev, out int w, out int h)
        {
            var u = new RawR(f);
            if (u.U(2) != 2) throw new InvalidOperationException("not a VP9 frame");
            int prof = u.U(1) | (u.U(1) << 1); if (prof != 0) throw new InvalidOperationException("VP9 profile " + prof + " is beyond our reading");
            if (u.U(1) != 0) throw new InvalidOperationException("a frame shown again");
            bool key = u.U(1) == 0;
            if (u.U(1) == 0) throw new InvalidOperationException("a frame not shown"); bool resilient = u.U(1) != 0;   // shown; error resilient
            if (key)
            {
                if (u.U(8) != 0x49 || u.U(8) != 0x83 || u.U(8) != 0x42) throw new InvalidOperationException("no sync code");
                if (u.U(3) == 7) throw new InvalidOperationException("an RGB frame"); u.U(1);   // colour space; its range
                int fw = u.U(16) + 1, fh = u.U(16) + 1; w = fw; h = fh;
                if (u.U(1) != 0) { w = u.U(16) + 1; h = u.U(16) + 1; }
            }
            else
            {
                // a change frame: of the frame before, the same size (its references all that one, as our writer writes them)
                if (prev == null) throw new InvalidOperationException("a change frame with no frame before it read");
                if (!resilient) u.U(2);                                                     // (reset the context)
                u.U(8); for (int i = 0; i < 3; i++) { u.U(3); u.U(1); }                     // which references it refreshes; its three references
                if (u.U(1) == 0) throw new InvalidOperationException("a change frame of another size is beyond our reading");
                w = prev._w; h = prev._h;
                if (u.U(1) != 0) { w = u.U(16) + 1; h = u.U(16) + 1; }
                if (u.U(1) != 0) throw new InvalidOperationException("eighth-pixel motion is beyond our reading");
                if (u.U(1) != 0 || u.U(2) != 1) throw new InvalidOperationException("an interpolation filter other than EIGHTTAP is beyond our reading");
            }
            if (!resilient) { u.U(1); u.U(1); } u.U(2);                                      // keep the odds; frame-parallel; context
            int lvl = u.U(6); u.U(3); if (u.U(1) != 0) { if (u.U(1) != 0) { for (int i = 0; i < 4; i++) if (u.U(1) != 0) u.U(7); for (int i = 0; i < 2; i++) if (u.U(1) != 0) u.U(7); } }
            int q = u.U(8); for (int i = 0; i < 3; i++) if (u.U(1) != 0) throw new InvalidOperationException("quantiser deltas are beyond our reading");
            if (u.U(1) != 0) throw new InvalidOperationException("segmentation is beyond our reading");
            Vp9Writer v;
            if (key || prev == null || prev._w != (w & ~1) || prev._h != (h & ~1)) v = new Vp9Writer(null, w, h, q);
            else { v = prev; v.Quality = q; for (int p = 0; p < 3; p++) Buffer.BlockCopy(p == 0 ? v.Y : p == 1 ? v.Cb : v.Cr, 0, v._prev[p], 0, v._prev[p].Length); }   // (the reference: the frame before, as shown)
            prev = v;
            Array.Clear(v._mvR, 0, v._mvR.Length); Array.Clear(v._mvC, 0, v._mvC.Length); Array.Clear(v._mode, 0, v._mode.Length); Array.Clear(v._skips, 0, v._skips.Length);   // (as the writer starts each frame)
            int tl = v._minLog2; while (tl < v._maxLog2) { if (u.U(1) != 0) tl++; else break; }
            if (u.U(1) != 0) throw new InvalidOperationException("tile rows are beyond our reading");
            int compLen = u.U(16), at = u.Bytes + compLen;                                  // (the compressed header: every odds kept, the transforms each block's own; nothing in it to read)
            v._key = key; v._lvl = lvl; v._rec[0] = v.Y; v._rec[1] = v.Cb; v._rec[2] = v.Cr;
            v._aboveNz[0] = new byte[v._sbCols * 16]; v._aboveNz[1] = new byte[v._sbCols * 8]; v._aboveNz[2] = new byte[v._sbCols * 8]; v._abovePart = new byte[v._sbCols * 8];
            int nt = 1 << tl;
            // the tiles: where each begins, then each read on a core of its own (each its own columns, as the writer coded them)
            var tAt = new int[nt]; var tLen = new int[nt];
            for (int k = 0; k < nt; k++)
            {
                int n = f.Length - at; if (k < nt - 1) { n = (f[at] << 24) | (f[at + 1] << 16) | (f[at + 2] << 8) | f[at + 3]; at += 4; }
                tAt[k] = at; tLen[k] = n; at += n;
            }
            var vv = v; int tl2 = tl;
            Universe.Core.Jobs.For(nt, k =>
            {
                int c0 = Math.Min(((k * vv._sbCols) >> tl2) << 3, vv._miCols), c1 = Math.Min((((k + 1) * vv._sbCols) >> tl2) << 3, vv._miCols);
                new TileR(vv, c0, c1, new BoolR(f, tAt[k], tLen[k])).Read();
            });
            v.LoopFilter();
            // the picture: studio-range BT.601 Y, Cb, Cr (4:2:0) to RGB
            var rgb = new byte[w * h * 3]; int S = v.Stride, CS = S / 2; int ww = w;
            Universe.Core.Jobs.For(h, y =>
            {
                for (int x = 0; x < ww; x++)
                {
                    double Y = (v.Y[y * S + x] - 16) * 1.164383, cb = v.Cb[(y >> 1) * CS + (x >> 1)] - 128, cr = v.Cr[(y >> 1) * CS + (x >> 1)] - 128;
                    int o = (y * ww + x) * 3;
                    rgb[o] = Px(Y + 1.596027 * cr); rgb[o + 1] = Px(Y - 0.391762 * cb - 0.812968 * cr); rgb[o + 2] = Px(Y + 2.017232 * cb);
                }
            });
            return rgb;
        }
        static byte Px(double v) { int i = (int)(v + 0.5); return (byte)(i < 0 ? 0 : i > 255 ? 255 : i); }

        // one tile column read: decode_partition and decode_block for what our writer writes in a key frame
        private sealed class TileR
        {
            private readonly Vp9Writer _v; private readonly int _c0, _c1; private readonly BoolR _b;
            private readonly byte[][] _leftNz = { new byte[16], new byte[8], new byte[8] }; private readonly byte[] _leftPart = new byte[8];
            private readonly int[] _coef = new int[1024], _dq = new int[1024], _cache = new int[1024], _it = new int[32], _pred = new int[1024]; private int _dy, _dx;   // (the block's motion, whole pixels of luma)
            public TileR(Vp9Writer v, int c0, int c1, BoolR b) { _v = v; _c0 = c0; _c1 = c1; _b = b; }
            public void Read()
            {
                for (int r = 0; r < _v._miRows; r += 8)
                {
                    Array.Clear(_leftNz[0], 0, 16); Array.Clear(_leftNz[1], 0, 8); Array.Clear(_leftNz[2], 0, 8); Array.Clear(_leftPart, 0, 8);
                    for (int c = _c0; c < _c1; c += 8) Partition(r, c, 3);
                }
            }
            void Partition(int r, int c, int bsl)
            {
                var v = _v; if (r >= v._miRows || c >= v._miCols) return;
                int num8 = 1 << bsl, half = num8 >> 1; bool hasRows = r + half < v._miRows, hasCols = c + half < v._miCols;
                int above = 0, left = 0; for (int i = 0; i < num8; i++) { above |= v._abovePart[c + i]; left |= _leftPart[((r & 7) + i) & 7]; }
                int boff = 3 - bsl, ctx = bsl * 4 + (((left & (1 << boff)) > 0) ? 2 : 0) + (((above & (1 << boff)) > 0) ? 1 : 0), pb = ctx * 3; var probs = v._key ? Vp9Tables.KfPartitionProbs : Vp9Tables.DefaultPartitionProbs;
                bool split;
                if (hasRows && hasCols)
                {
                    if (_b.Read(probs[pb]) == 0) split = false;
                    else { if (_b.Read(probs[pb + 1]) == 0 || _b.Read(probs[pb + 2]) == 0) throw new InvalidOperationException("a horizontal or vertical partition is beyond our reading"); split = true; }
                }
                else if (hasCols) { if (_b.Read(probs[pb + 1]) == 0) throw new InvalidOperationException("a horizontal partition is beyond our reading"); split = true; }
                else if (hasRows) { if (_b.Read(probs[pb + 2]) == 0) throw new InvalidOperationException("a vertical partition is beyond our reading"); split = true; }
                else split = true;
                if (split && bsl > 0) { Partition(r, c, bsl - 1); Partition(r, c + half, bsl - 1); Partition(r + half, c, bsl - 1); Partition(r + half, c + half, bsl - 1); return; }
                if (split) throw new InvalidOperationException("an 8 x 8 split further is beyond our reading");
                Block(r, c, bsl);
                byte pv = (byte)(15 >> (bsl + 1));
                for (int i = 0; i < num8; i++) { if (c + i < v._abovePart.Length) v._abovePart[c + i] = pv; if ((r & 7) + i < 8) _leftPart[(r & 7) + i] = pv; }
            }
            void Block(int r, int c, int bsl)
            {
                var v = _v; bool availU = r > 0, availL = c > _c0; int maxT = Math.Min(bsl + 1, 3);
                int sctx = (availU ? v._skips[(r - 1) * v._miCols + c] : 0) + (availL ? v._skips[r * v._miCols + c - 1] : 0);
                int skip = _b.Read(Vp9Tables.DefaultSkipProb[sctx]), ytx, mode = ZeroMv; _dy = _dx = 0;
                if (v._key)
                {
                    ytx = TxSize(r, c, maxT, availU, availL);
                    if (_b.Read(Vp9Tables.KfYModeProbs[0]) != 0) throw new InvalidOperationException("a luma prediction other than DC is beyond our reading");
                    if (_b.Read(Vp9Tables.KfUvModeProbs[0]) != 0) throw new InvalidOperationException("a chroma prediction other than DC is beyond our reading");
                }
                else
                {
                    // a change frame's block: inter, of the last frame, its mode and motion against the candidates round it
                    if (_b.Read(Vp9Tables.DefaultIsInterProb[0]) == 0) throw new InvalidOperationException("an intra block in a change frame is beyond our reading");
                    ytx = skip == 0 ? TxSize(r, c, maxT, availU, availL) : maxT;          // (a skipped inter block's the largest, not written)
                    if (_b.Read(Vp9Tables.DefaultSingleRefProb[(availU || availL ? 4 : 2) * 2]) != 0) throw new InvalidOperationException("a reference other than the last frame is beyond our reading");
                    int nr0, nc0, nr1, nc1, mctx; Tile.FindRefsIn(v, _c0, _c1, r, c, bsl, out nr0, out nc0, out nr1, out nc1, out mctx);
                    int mp = mctx * 3; var imp = Vp9Tables.DefaultInterModeProbs;
                    if (_b.Read(imp[mp]) == 0) mode = ZeroMv;
                    else if (_b.Read(imp[mp + 1]) == 0) mode = NearestMv;
                    else mode = _b.Read(imp[mp + 2]) != 0 ? NewMv : NearMv;
                    int mr = 0, mc = 0;
                    if (mode == NearestMv) { mr = nr0; mc = nc0; }
                    else if (mode == NearMv) { mr = nr1; mc = nc1; }
                    else if (mode == NewMv) { int dr, dc; ReadMv(out dr, out dc); mr = nr0 + dr; mc = nc0 + dc; }
                    if ((mr & 7) != 0 || (mc & 7) != 0) throw new InvalidOperationException("motion in parts of a pixel is beyond our reading");
                    _dy = mr / 8; _dx = mc / 8;
                }
                int n8 = 1 << bsl;
                for (int y = 0; y < n8; y++) for (int x = 0; x < n8; x++) if (r + y < v._miRows && c + x < v._miCols)
                {
                    int g = (r + y) * v._miCols + c + x; v._skips[g] = (byte)skip; v._txs[g] = (byte)ytx; v._msz[g] = (byte)bsl;
                    v._mvR[g] = (short)(_dy * 8); v._mvC[g] = (short)(_dx * 8); v._mode[g] = (byte)mode;
                }
                for (int p = 0; p < 3; p++)
                {
                    int sub = p > 0 ? 1 : 0, tsz = p == 0 ? ytx : Math.Min(ytx, bsl), step = 1 << tsz;
                    int n4 = (2 << bsl) >> sub, baseX = (c * 8) >> sub, baseY = (r * 8) >> sub, maxx = (v._miCols * 8) >> sub, maxy = (v._miRows * 8) >> sub;
                    for (int y = 0; y < n4; y += step) for (int x = 0; x < n4; x += step)
                    {
                        int sx = baseX + 4 * x, sy = baseY + 4 * y; bool inside = sx < maxx && sy < maxy;
                        int eob = 0; byte nz = 0;
                        if (skip == 0 && inside) { eob = Tokens(p, sx, sy, tsz); nz = (byte)(eob > 0 ? 1 : 0); }
                        if (inside) Rebuild(p, sx, sy, tsz, eob, availL || x > 0, availU || y > 0);
                        int ax = sx >> 2, ly = sy >> 2, lm = (16 >> sub) - 1;
                        for (int i = 0; i < step; i++) { if (ax + i < v._aboveNz[p].Length) v._aboveNz[p][ax + i] = nz; _leftNz[p][(ly + i) & lm] = nz; }
                    }
                }
            }
            int TxSize(int r, int c, int maxT, bool availU, bool availL)
            {
                var v = _v; int above = maxT, left = maxT;
                if (availU && v._skips[(r - 1) * v._miCols + c] == 0) above = v._txs[(r - 1) * v._miCols + c];
                if (availL && v._skips[r * v._miCols + c - 1] == 0) left = v._txs[r * v._miCols + c - 1];
                if (!availL) left = above; if (!availU) above = left;
                int ctx = above + left > maxT ? 1 : 0; var pr = TxProbs[maxT]; int o = ctx * maxT;
                if (_b.Read(pr[o]) == 0) return 0; if (maxT == 1) return 1;
                if (_b.Read(pr[o + 1]) == 0) return 1; if (maxT == 2) return 2;
                return _b.Read(pr[o + 2]) == 0 ? 2 : 3;
            }
            int Tokens(int p, int x0, int y0, int tsz)
            {
                var v = _v; int N = 4 << tsz, NN = N * N, pl = p > 0 ? 1 : 0, sub = pl; var scan = Scans[tsz]; Array.Clear(_coef, 0, NN);
                int maxX4 = (2 * v._miCols) >> sub, maxY4 = (2 * v._miRows) >> sub, x4 = x0 >> 2, y4 = y0 >> 2, lm = (16 >> sub) - 1, above = 0, left = 0;
                for (int i = 0; i < (1 << tsz); i++) { if (x4 + i < maxX4) above |= v._aboveNz[p][x4 + i]; if (y4 + i < maxY4) left |= _leftNz[p][(y4 + i) & lm]; }
                int ctx0 = above + left, pbase0 = ((tsz * 2 + pl) * 2 + (v._key ? 0 : 1)) * 6, eob = 0; bool checkEob = true; var cache = _cache;
                for (int c = 0; c < NN; c++)
                {
                    int pos = scan[c], band = tsz == 0 ? Vp9Tables.Coefband4x4[c] : (c == 0 ? 0 : c < 3 ? 1 : c < 6 ? 2 : c < 10 ? 3 : c < 21 ? 4 : 5), ctx;
                    if (c == 0) ctx = ctx0;
                    else
                    {
                        int i = pos / N, j = pos % N, nb0, nb1;
                        if (i > 0 && j > 0) { nb0 = (i - 1) * N + j; nb1 = i * N + j - 1; } else if (i > 0) nb0 = nb1 = (i - 1) * N + j; else nb0 = nb1 = i * N + j - 1;
                        ctx = (1 + cache[nb0] + cache[nb1]) >> 1;
                    }
                    int pb = ((pbase0 + band) * 6 + ctx) * 3;
                    if (checkEob && _b.Read(Vp9Tables.DefaultCoefProbs[pb]) == 0) break;
                    int tok = Token(Vp9Tables.DefaultCoefProbs[pb + 1], Vp9Tables.DefaultCoefProbs[pb + 2]);
                    cache[pos] = Vp9Tables.EnergyClass[tok];
                    if (tok == 0) { checkEob = false; continue; }
                    int val = tok;
                    if (tok >= 5)
                    {
                        int cat = Vp9Tables.ExtraBits[tok * 3], ne = Vp9Tables.ExtraBits[tok * 3 + 1], bse = Vp9Tables.ExtraBits[tok * 3 + 2]; var cp = CatProbs(cat); int ex = 0;
                        for (int e = 0; e < ne; e++) ex = (ex << 1) | _b.Read(cp[e]);
                        val = bse + ex;
                    }
                    _coef[pos] = _b.Read(128) != 0 ? -val : val; checkEob = true; eob = c + 1;
                }
                return eob;
            }
            // read_mv, as our writer writes it: the joint, then each part not 0 (its sign, class, bits and fraction; the high precision
            // bit not sent, taken as 1), in eighths of a pixel
            void ReadMv(out int dr, out int dc)
            {
                int joint = _b.Read(32) == 0 ? 0 : _b.Read(64) == 0 ? 1 : _b.Read(96) == 0 ? 2 : 3;
                dr = (joint & 2) != 0 ? MvPart(0) : 0; dc = (joint & 1) != 0 ? MvPart(1) : 0;
            }
            int MvPart(int comp)
            {
                bool neg = _b.Read(128) != 0; var cp = Tile.MvClassProbs[comp]; var tree = Tile.MvClassTree; int n = 0, cls;
                while (true) { int ch = tree[n + _b.Read(cp[n >> 1])]; if (ch <= 0) { cls = -ch; break; } n = ch; }
                int ip; byte[] frp;
                if (cls == 0) { ip = _b.Read(Tile.MvClass0Bit[comp]); frp = Tile.MvClass0Fr[comp][ip]; }
                else { int d = 0; for (int i = 0; i < cls; i++) d |= _b.Read(Tile.MvBitsP[i]) << i; ip = (1 << cls) + d; frp = Tile.MvFr[comp]; }
                int fr = _b.Read(frp[0]) == 0 ? 0 : _b.Read(frp[1]) == 0 ? 1 : _b.Read(frp[2]) == 0 ? 2 : 3;
                int mag = ((ip << 3) | (fr << 1) | 1) + 1; return neg ? -mag : mag;
            }
            int Token(int p1, int p2)
            {
                int n = 0;
                while (true)
                {
                    int node = n >> 1, prob;
                    if (node == 0) prob = p1; else if (node == 1) prob = p2;
                    else { int x = (p2 - 1) / 2; prob = (p2 & 1) != 0 ? Vp9Tables.ParetoTable[x * 8 + node - 2] : (Vp9Tables.ParetoTable[x * 8 + node - 2] + Vp9Tables.ParetoTable[(x + 1) * 8 + node - 2]) >> 1; }
                    int ch = TokenTree[n + _b.Read(prob)]; if (ch <= 0) return -ch; n = ch;
                }
            }
            // DC_PRED from the picture rebuilt so far, plus the inverse transform of the coefficients (sections 8.5.1, 8.6.2, 8.7)
            void Rebuild(int p, int x0, int y0, int tsz, int eob, bool haveLeft, bool haveAbove)
            {
                var v = _v; int N = 4 << tsz, NN = N * N, S = p == 0 ? v.Stride : v.Stride / 2; var rec = v._rec[p];
                int maxX = (p == 0 ? v._miCols * 8 : (v._miCols * 8) >> 1) - 1, maxY = (p == 0 ? v._miRows * 8 : (v._miRows * 8) >> 1) - 1;
                var pred = _pred;
                if (v._key)
                {
                    int sa = 0, sl = 0, dc, lg = tsz + 2;
                    if (haveAbove) for (int i = 0; i < N; i++) sa += rec[(y0 - 1) * S + Math.Min(maxX, x0 + i)];
                    if (haveLeft) for (int i = 0; i < N; i++) sl += rec[Math.Min(maxY, y0 + i) * S + x0 - 1];
                    if (haveAbove && haveLeft) dc = (sa + sl + N) >> (lg + 1); else if (haveLeft) dc = (sl + (N >> 1)) >> lg; else if (haveAbove) dc = (sa + (N >> 1)) >> lg; else dc = 128;
                    for (int i = 0; i < NN; i++) pred[i] = dc;
                }
                else
                {
                    // the frame before, moved by the block's motion (whole pixels: a plain copy), each sample taken from inside the frame
                    // (clamped to its last row and column), as the writer predicts it
                    var pv = v._prev[p]; int my = p == 0 ? _dy : _dy / 2, mx = p == 0 ? _dx : _dx / 2;
                    int lastX = p == 0 ? v._fw - 1 : ((v._fw + 1) >> 1) - 1, lastY = p == 0 ? v._fh - 1 : ((v._fh + 1) >> 1) - 1;
                    int ry = y0 + my, rx = x0 + mx;
                    if (ry >= 0 && rx >= 0 && ry + N - 1 <= lastY && rx + N - 1 <= lastX) for (int i = 0; i < N; i++) { int o = (ry + i) * S + rx, q = i * N; for (int j = 0; j < N; j++) pred[q + j] = pv[o + j]; }
                    else for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { int yy = Math.Max(0, Math.Min(lastY, ry + i)), xx = Math.Max(0, Math.Min(lastX, rx + j)); pred[i * N + j] = pv[yy * S + xx]; }
                }
                var dq = _dq;
                if (eob > 0) { int den = tsz == 3 ? 2 : 1; for (int i = 0; i < NN; i++) dq[i] = _coef[i] * (i == 0 ? v._dcq : v._acq) / den; Inverse(dq, tsz + 2, _it); }
                for (int i = 0; i < N; i++) { int o = (y0 + i) * S + x0, q = i * N; for (int j = 0; j < N; j++) { int val = pred[q + j] + (eob > 0 ? dq[q + j] : 0); rec[o + j] = (byte)(val < 0 ? 0 : val > 255 ? 255 : val); } }
            }
        }

        /// <summary>The frames of a WebM our WebmFile wrote (one video track): each SimpleBlock's time in ms, whether it is a key frame, its bytes.</summary>
        public static void ReadWebm(string path, List<uint> times, List<bool> keys, List<byte[]> frames)
        {
            using (var s = System.IO.File.OpenRead(path))
            {
                var r = new System.IO.BinaryReader(s);
                Func<long> vint = () => { int b = r.ReadByte(), n = 1, m = 0x80; while (n <= 8 && (b & m) == 0) { n++; m >>= 1; } long v = b & (m - 1); for (int k = 1; k < n; k++) v = (v << 8) | r.ReadByte(); return v; };
                Func<uint> id = () => { int b = r.ReadByte(); int n = (b & 0x80) != 0 ? 1 : (b & 0x40) != 0 ? 2 : (b & 0x20) != 0 ? 3 : 4; uint v = (uint)b; for (int k = 1; k < n; k++) v = (v << 8) | r.ReadByte(); return v; };
                if (id() != 0x1A45DFA3) throw new InvalidOperationException("not a WebM"); { long hl = vint(); s.Position += hl; }
                if (id() != 0x18538067) throw new InvalidOperationException("no segment"); vint();
                while (s.Position < s.Length - 2)
                {
                    uint e = id(); long n = vint();
                    if (e != 0x1F43B675) { s.Position += n; continue; }
                    long end = s.Position + n; uint ct = 0;
                    while (s.Position < end)
                    {
                        uint c = id(); long cl = vint();
                        if (c == 0xE7) { ulong t = 0; for (int k = 0; k < cl; k++) t = (t << 8) | r.ReadByte(); ct = (uint)t; }
                        else if (c == 0xA3)
                        {
                            long bEnd = s.Position + cl; vint(); int rel = (short)((r.ReadByte() << 8) | r.ReadByte()); int flags = r.ReadByte();
                            times.Add((uint)(ct + rel)); keys.Add((flags & 0x80) != 0); frames.Add(r.ReadBytes((int)(bEnd - s.Position)));
                        }
                        else s.Position += cl;
                    }
                }
            }
        }
    }
}
