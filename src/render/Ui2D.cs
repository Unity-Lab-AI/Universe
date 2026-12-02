// Universe · render · the 2D layer: everything flat on the screen (the widgets, their text), drawn after the picture is brought to the
// screen, so nothing of it glows or is toned like the world. Each thing a quad in screen pixels (origin top left): a flat colour, one of
// our own images (pixels the game makes, filtered between them), or one letter of our own font (src/gen/IconFont: 5 x 7 cells), its edges worked out per pixel from the cells so it is smooth at any size;
// each quad kept to its clip rectangle; blended by its alpha. The quads are records in a buffer, each made into two triangles on the
// card; six buffers in turn (two frames in flight, drawn at most twice each), so a frame never writes the one the card is still reading. All our own: no font, no library.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Universe.Render
{
    internal sealed class Ui2D : IDisposable
    {
        [DllImport("d3d12.dll")] private static extern int D3D12SerializeRootSignature(IntPtr desc, int version, out IntPtr blob, out IntPtr errors);
        [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
        private static extern int D3DCompile(byte[] src, UIntPtr size, string name, IntPtr defines, IntPtr include, string entry, string target, uint flags1, uint flags2, out IntPtr code, out IntPtr errors);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate IntPtr BlobPtrFn(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate UIntPtr BlobSizeFn(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateRootSignatureFn(IntPtr self, uint mask, IntPtr blob, UIntPtr size, ref Guid iid, out IntPtr rs);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateGraphicsPipelineStateFn(IntPtr self, IntPtr desc, ref Guid iid, out IntPtr pso);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetPsoFn(IntPtr self, IntPtr pso);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetRootSigFn(IntPtr self, IntPtr rs);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetConstantsFn(IntPtr self, uint index, uint count, float[] data, uint offset);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetRootSrvFn(IntPtr self, uint index, ulong address);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetTopologyFn(IntPtr self, int topology);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetViewportsFn(IntPtr self, uint count, ref Viewport vp);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetScissorsFn(IntPtr self, uint count, ref Rect r);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void DrawInstancedFn(IntPtr self, uint verts, uint instances, uint firstVert, uint firstInst);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetTargetNoDepthFn(IntPtr self, uint count, ref IntPtr rtv, int single, IntPtr dsv);
        [StructLayout(LayoutKind.Sequential)] private struct Viewport { public float X, Y, W, H, MinZ, MaxZ; }
        [StructLayout(LayoutKind.Sequential)] private struct Rect { public int L, T, R, B; }

        private const string Hlsl = @"
cbuffer K : register(b0) { float2 screen; float pitchU; float unused; };
StructuredBuffer<uint> backdrop : register(t3);   // the picture behind (a frosted panel blurs it): RGBA a byte each, pitchU to a row
StructuredBuffer<float4> quads : register(t0);    // eight to a quad: its rect (x y w h, pixels), its colour, its clip rect, (kind, glyph, ...), and for a shape: its own rect or line, (radius, width, spread, form), a second colour, (arc from, arc to)
StructuredBuffer<float2> images : register(t2);   // the images' pixels, two to a pixel: its colour as one whole number (r 65536 + g 256 + b), its alpha (0 to 255)
StructuredBuffer<float4> glyphs : register(t1);   // one to a letter: its 35 cells as bits, kept as whole numbers (x the low sixteen, y the next sixteen, z the last three)
struct VO { float4 pos : SV_Position; float2 uv : UV; float4 col : COL; float4 clip : CLIP; float2 px : PX; nointerpolation uint kind : KIND; nointerpolation uint g : GLYPH; nointerpolation uint img : IMG; nointerpolation uint iwh : IWH; nointerpolation float hw : HW; nointerpolation float4 sr : SR; nointerpolation float4 sp : SP; nointerpolation float4 c2 : C2; nointerpolation float4 sx : SX; };
VO VS(uint vid : SV_VertexID)
{
    uint q = vid / 6, c = vid % 6;
    float2 corner[6] = { float2(0, 0), float2(1, 0), float2(0, 1), float2(0, 1), float2(1, 0), float2(1, 1) };
    float4 r = quads[q * 8], col = quads[q * 8 + 1], cl = quads[q * 8 + 2], m = quads[q * 8 + 3];
    float2 p = r.xy + corner[c] * r.zw;
    VO o; o.pos = float4(p.x / screen.x * 2 - 1, 1 - p.y / screen.y * 2, 0, 1); o.uv = corner[c]; o.col = col; o.clip = cl; o.px = p;
    o.kind = (uint)m.x; o.g = (uint)m.y; o.img = (uint)m.z; o.iwh = (uint)m.w; o.hw = m.z; o.sr = quads[q * 8 + 4]; o.sp = quads[q * 8 + 5]; o.c2 = quads[q * 8 + 6]; o.sx = quads[q * 8 + 7]; return o;
}
float4 PS(VO i) : SV_Target
{
    if (i.px.x < i.clip.x || i.px.y < i.clip.y || i.px.x > i.clip.x + i.clip.z || i.px.y > i.clip.y + i.clip.w) discard;
    float a = 1;
    if (i.kind == 1)
    {
        // a letter (its record two float4s on: each is eight floats): its box six cells across and eight down (half a cell round its 5 x 7), and how far this pixel is from the nearest
        // filled cell (each a rounded square a little smaller than its cell), turned to coverage over about a pixel
        float4 gb = glyphs[i.g * 2]; uint lo = (uint)gb.x | ((uint)gb.y << 16), hi = (uint)gb.z;
        float2 cp = float2(i.uv.x * 6 - 0.5, i.uv.y * 8 - 0.5);
        float d = 9;
        [loop] for (uint cy = 0; cy < 7; cy++) [loop] for (uint cx = 0; cx < 5; cx++)
        {
            uint b = cy * 5 + cx; uint on = b < 32 ? (lo >> b) & 1 : (hi >> (b - 32)) & 1;
            if (on != 0) { float2 e = abs(cp - float2(cx + 0.5, cy + 0.5)) - 0.46; d = min(d, length(max(e, 0)) + min(max(e.x, e.y), 0)); }
        }
        float w = max(1e-4, length(float2(ddx(cp.x), ddy(cp.y))));
        a = saturate(0.5 - d / w);
    }
    if (i.kind == 3)
    {
        // one of our smooth letters: its cell of distances (56 x 64, after the old letters' 256 records, four to a record), read
        // between its four nearest samples; ink where the distance from the pen's middle is under half its width, the edge over a pixel
        float2 c = i.uv * float2(56, 64) - 0.5; int2 q = (int2)floor(c); float2 f = frac(c); float d4[4];
        [unroll] for (uint k = 0; k < 4; k++)
        {
            int2 at = clamp(q + int2(k & 1, k >> 1), int2(0, 0), int2(55, 63)); uint fi = i.g * 3584 + (uint)at.y * 56 + (uint)at.x, e = fi & 3;
            d4[k] = dot(glyphs[256 + fi / 4], float4(e == 0, e == 1, e == 2, e == 3));
        }
        float d = lerp(lerp(d4[0], d4[1], f.x), lerp(d4[2], d4[3], f.x), f.y);
        float upp = max(1e-4, max(fwidth(i.uv.x) * 14, fwidth(i.uv.y) * 16));    // units of the letter in one pixel
        if (i.hw < 0) { float gl = saturate(1 - d / -i.hw); a = gl * gl; }            // (a soft glow round the strokes, fading out over -hw units)
        else a = saturate(0.5 - (d - i.hw) / upp);
    }
    if (i.kind == 5)
    {
        // frosted glass: the picture behind, blurred (a 7 x 7 spread of samples over the blur's reach, weighted to the middle), tinted,
        // in a rounded rectangle with a smooth edge
        float2 hs = i.sr.zw * 0.5, c = i.sr.xy + hs, e = abs(i.px - c) - hs + i.sp.x; float d = length(max(e, 0)) + min(max(e.x, e.y), 0) - i.sp.x;
        a = saturate(0.5 - d); if (a <= 0) discard;
        float blur = max(1, i.sp.y); float3 acc = 0; float wsum = 0;
        [loop] for (int yy = -3; yy <= 3; yy++) [loop] for (int xx = -3; xx <= 3; xx++)
        {
            float2 at = clamp(i.px + float2(xx, yy) * (blur / 3), float2(0, 0), screen - 1); uint v = backdrop[(uint)at.y * (uint)pitchU + (uint)at.x];
            float w = exp(-(xx * xx + yy * yy) / 8.0); acc += float3(v & 255, (v >> 8) & 255, (v >> 16) & 255) / 255 * w; wsum += w;
        }
        float3 col = lerp(acc / wsum, i.col.rgb, i.col.a);
        return float4(col, a);
    }
    if (i.kind == 4)
    {
        // a shape, worked out per pixel as a distance from its edge (so every edge is smooth): form 0 a rounded rectangle filled,
        // 1 its outline, 2 its glow (a soft edge fading out over the spread: a drop shadow too), 3 a line with round ends, 4 a ring or
        // an arc of one; its colour, or a gradient to the second colour down it (1) or across it (2)
        float2 p = i.px; float d; uint form = (uint)i.sp.w; float rad = i.sp.x, wid = i.sp.y, spr = max(1e-3, i.sp.z);
        if (form == 3)
        {
            float2 a0 = i.sr.xy, ab = i.sr.zw - i.sr.xy; float t = saturate(dot(p - a0, ab) / max(1e-6, dot(ab, ab)));
            d = length(p - a0 - ab * t) - wid * 0.5;
        }
        else if (form == 4)
        {
            float2 c = i.sr.xy + i.sr.zw * 0.5, v = p - c; d = abs(length(v) - rad) - wid * 0.5;
            float ang = frac(atan2(v.x, -v.y) / 6.2831853 + 1);                 // (0 at the top, going round clockwise)
            if (i.sx.y - i.sx.x < 0.9999) { float fa = ang - i.sx.x, span = i.sx.y - i.sx.x; float outside = fa < 0 ? -fa : fa > span ? fa - span : 0; d = max(d, outside * 6.2831853 * rad - wid * 0.5); }
        }
        else
        {
            float2 hs = i.sr.zw * 0.5, c = i.sr.xy + hs, e = abs(p - c) - hs + rad; d = length(max(e, 0)) + min(max(e.x, e.y), 0) - rad;
            if (form == 1) d = abs(d + wid * 0.5) - wid * 0.5;
        }
        if (form == 2) { float g = saturate(1 - d / spr); a = g * g * (3 - 2 * g); }
        else a = saturate(0.5 - d);
        float4 cc = i.col; uint gm = i.iwh;
        if (gm == 1) cc = lerp(i.col, i.c2, saturate((p.y - i.sr.y) / max(1, i.sr.w)));
        if (gm == 2) cc = lerp(i.col, i.c2, saturate((p.x - i.sr.x) / max(1, i.sr.z)));
        return float4(cc.rgb, cc.a * a);
    }
    if (i.kind == 2)
    {
        // an image: its four nearest pixels blended by where this one falls among them, times its tint
        uint w = i.iwh / 4096, h = i.iwh % 4096; float2 p = i.uv * float2(w, h) - 0.5, f = frac(p); int2 q = (int2)floor(p);
        float4 c4[4]; [unroll] for (uint k = 0; k < 4; k++)
        {
            int2 at = clamp(q + int2(k & 1, k >> 1), int2(0, 0), int2(w - 1, h - 1)); float2 v = images[i.img + at.y * w + at.x]; uint rgb = (uint)v.x;
            c4[k] = float4((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255, v.y) / 255;
        }
        float4 c = lerp(lerp(c4[0], c4[1], f.x), lerp(c4[2], c4[3], f.x), f.y);
        return float4(c.rgb * i.col.rgb, c.a * i.col.a);
    }
    return float4(i.col.rgb, i.col.a * a);
}
";

        private readonly IntPtr _device; private IntPtr _rs, _pso;
        private const int Slots = 6; private readonly UploadBuffer[] _bufs = new UploadBuffer[Slots]; private readonly int[] _caps = new int[Slots]; private int _slot;
        private UploadBuffer _glyphBuf, _imgBuf; private int _imgCap;
        private readonly List<float> _imgData = new List<float>(); private readonly List<int[]> _imgs = new List<int[]>(); private bool _imgDirty = true;   // (each image: its first pixel and its size)
        private readonly List<StarVertex> _q = new List<StarVertex>(1024);
        private readonly Stack<float[]> _clips = new Stack<float[]>();
        private float[] _clip; private int _w, _h;

        public Ui2D(IntPtr device)
        {
            _device = device; RootSignature(); Pipeline(); Glyphs();
        }

        // ── each frame: Begin, the things in order (later on top), End ──
        public void Begin(int w, int h) { _w = w; _h = h; _q.Clear(); _frosted = false; _clips.Clear(); _clip = new float[] { 0, 0, w, h }; }
        /// <summary>A flat rectangle of colour.</summary>
        public void Quad(float x, float y, float w, float h, float r, float g, float b, float a) { Put(x, y, w, h, r, g, b, a, 0, 0); }
        /// <summary>A line of our own letters, <paramref name="sizePx"/> tall (its letters' box), from its top left; its width back.</summary>
        public float Text(float x, float y, string s, float sizePx, float r, float g, float b, float a, UiWeight weight = UiWeight.Regular, float tracking = 0)
        {
            return Letters(x, y, s, sizePx, r, g, b, a, weight, tracking, true);
        }
        /// <summary>The line's height for a size (the gap from one line's top to the next), and how far down its baseline sits.</summary>
        public float LineHeight(float sizePx) { return sizePx * UiFont.LineOfSize; }
        public float Baseline(float sizePx) { return sizePx * UiFont.BaselineOfSize; }
        // the letters laid out (drawn, or only measured: the same steps, so Measure is what Text draws): each at its advance, the
        // pairs that sit closer kerned, the weight's own extra room, and tracking (pixels) between them
        private float Letters(float x, float y, string s, float sizePx, float r, float g, float b, float a, UiWeight weight, float tracking, bool draw)
        {
            if (string.IsNullOrEmpty(s)) return 0; float u = sizePx * UiFont.UnitOfSize, bl = y + sizePx * UiFont.BaselineOfSize, cx = x, hw = UiFont.HalfPen(weight), extra = UiFont.ExtraAdvance(weight); char prev = (char)0;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i]; if (prev != (char)0) cx += UiFont.KernOf(prev, ch) * u;
                if (draw && ch != ' ') { int sl = UiFont.Slot(ch); if (sl >= 0) { _q.Add(new StarVertex { X = cx + UiFont.Left * u, Y = bl - UiFont.Top * u, Z = UiFont.CellW / UiFont.PerUnit * u, Size = UiFont.CellH / UiFont.PerUnit * u, R = r, G = g, B = b, A = a }); _q.Add(new StarVertex { X = _clip[0], Y = _clip[1], Z = _clip[2], Size = _clip[3], R = 3, G = sl, B = hw, A = 0 }); _q.Add(new StarVertex()); _q.Add(new StarVertex()); } }
                cx += (UiFont.Advance(ch) + extra) * u + (i < s.Length - 1 ? tracking : 0); prev = ch;
            }
            return cx - x;
        }
        /// <summary>Keeps an image (our own pixels: <paramref name="argb"/> row by row from the top, alpha in the top byte) for drawing;
        /// its id back. At most 4,095 pixels each way.</summary>
        public int AddImage(int w, int h, uint[] argb)
        {
            w = Math.Max(1, Math.Min(4095, w)); h = Math.Max(1, Math.Min(4095, h)); int at = _imgData.Count / 2;
            for (int i = 0; i < w * h; i++) { uint c = argb != null && i < argb.Length ? argb[i] : 0; _imgData.Add(c & 0xFFFFFF); _imgData.Add(c >> 24); }
            _imgs.Add(new[] { at, w, h }); _imgDirty = true; return _imgs.Count - 1;
        }
        /// <summary>An image drawn into a rectangle (stretched to it), times a tint (white, 1: as it is).</summary>
        public void Image(float x, float y, float w, float h, int id, float r = 1, float g = 1, float b = 1, float a = 1)
        {
            if (id < 0 || id >= _imgs.Count) return; var im = _imgs[id];
            _q.Add(new StarVertex { X = x, Y = y, Z = w, Size = h, R = r, G = g, B = b, A = a });
            _q.Add(new StarVertex { X = _clip[0], Y = _clip[1], Z = _clip[2], Size = _clip[3], R = 2, G = 0, B = im[0], A = im[1] * 4096 + im[2] }); _q.Add(new StarVertex()); _q.Add(new StarVertex());
        }
        /// <summary>How wide a line of letters is at a size.</summary>
        public float Measure(string s, float sizePx, UiWeight weight = UiWeight.Regular, float tracking = 0) { return Letters(0, 0, s, sizePx, 0, 0, 0, 0, weight, tracking, false); }
        // ── shapes: each edge worked out per pixel, smooth at any size ──
        private void Shape(float qx, float qy, float qw, float qh, float r, float g, float b, float a, int grad, float sx, float sy, float sw, float sh, float radius, float width, float spread, int form, float r2 = 0, float g2 = 0, float b2 = 0, float a2 = 0, float from = 0, float to = 1)
        {
            _q.Add(new StarVertex { X = qx, Y = qy, Z = qw, Size = qh, R = r, G = g, B = b, A = a });
            _q.Add(new StarVertex { X = _clip[0], Y = _clip[1], Z = _clip[2], Size = _clip[3], R = 4, G = 0, B = 0, A = grad });
            _q.Add(new StarVertex { X = sx, Y = sy, Z = sw, Size = sh, R = radius, G = width, B = spread, A = form });
            _q.Add(new StarVertex { X = r2, Y = g2, Z = b2, Size = a2, R = from, G = to });
        }
        private static float Rad(float radius, float w, float h) { return Math.Max(0, Math.Min(radius, Math.Min(w, h) * 0.5f)); }
        /// <summary>A rectangle with rounded corners (radius in pixels), filled.</summary>
        public void RoundRect(float x, float y, float w, float h, float radius, float r, float g, float b, float a) { Shape(x - 1, y - 1, w + 2, h + 2, r, g, b, a, 0, x, y, w, h, Rad(radius, w, h), 0, 0, 0); }
        /// <summary>A rounded rectangle's outline, <paramref name="width"/> pixels wide, inside its edge.</summary>
        public void RoundRectLine(float x, float y, float w, float h, float radius, float width, float r, float g, float b, float a) { Shape(x - 1, y - 1, w + 2, h + 2, r, g, b, a, 0, x, y, w, h, Rad(radius, w, h), Math.Max(0.5f, width), 0, 1); }
        /// <summary>A rounded rectangle filled with a gradient: from the first colour at its top to the second at its bottom (across: left to right).</summary>
        public void Gradient(float x, float y, float w, float h, float radius, float r0, float g0, float b0, float a0, float r1, float g1, float b1, float a1, bool across = false) { Shape(x - 1, y - 1, w + 2, h + 2, r0, g0, b0, a0, across ? 2 : 1, x, y, w, h, Rad(radius, w, h), 0, 0, 0, r1, g1, b1, a1); }
        /// <summary>A soft glow round a rounded rectangle, fading out over <paramref name="spread"/> pixels (black, offset and half see-through: its drop shadow); full under the rectangle itself.</summary>
        public void Glow(float x, float y, float w, float h, float radius, float spread, float r, float g, float b, float a) { spread = Math.Max(1, spread); Shape(x - spread, y - spread, w + 2 * spread, h + 2 * spread, r, g, b, a, 0, x, y, w, h, Rad(radius, w, h), 0, spread, 2); }
        /// <summary>A line of any width with round ends.</summary>
        public void Line(float x0, float y0, float x1, float y1, float width, float r, float g, float b, float a) { float m = width * 0.5f + 1; Shape(Math.Min(x0, x1) - m, Math.Min(y0, y1) - m, Math.Abs(x1 - x0) + 2 * m, Math.Abs(y1 - y0) + 2 * m, r, g, b, a, 0, x0, y0, x1, y1, 0, Math.Max(0.5f, width), 0, 3); }
        /// <summary>A filled circle.</summary>
        public void Circle(float cx, float cy, float radius, float r, float g, float b, float a) { RoundRect(cx - radius, cy - radius, 2 * radius, 2 * radius, radius, r, g, b, a); }
        /// <summary>A ring <paramref name="width"/> pixels wide, or an arc of it: from and to are shares of the way round (0 at the top, clockwise; 0 to 1 the whole ring), for meters.</summary>
        public void Ring(float cx, float cy, float radius, float width, float r, float g, float b, float a, float from = 0, float to = 1) { float m = radius + width * 0.5f + 1; Shape(cx - m, cy - m, 2 * m, 2 * m, r, g, b, a, 0, cx - radius, cy - radius, 2 * radius, 2 * radius, radius, Math.Max(0.5f, width), 0, 4, 0, 0, 0, 0, Math.Max(0, Math.Min(1, from)), Math.Max(0, Math.Min(1, to))); }
        /// <summary>One of our own icons (UiFont.IconNames: the power groups, the hand tools, the machine god's groups, the menu's items),
        /// drawn in thin lines in a box <paramref name="size"/> pixels across from its top left, with a little glow round it (glow 0: none).
        /// False if there is no icon by that name.</summary>
        public bool Icon(string name, float x, float y, float size, float r, float g, float b, float a, float glow = 1, float pen = 0.38f)
        {
            if (Icons3D && Icon3D(name, x, y, size, a)) return true;
            int sl = UiFont.IconSlot(name); if (sl < 0) return false; float u = size / 10f, qx = x + UiFont.Left * u, qy = y + (9.5f - UiFont.Top) * u, qw = UiFont.CellW / UiFont.PerUnit * u, qh = UiFont.CellH / UiFont.PerUnit * u;
            if (glow > 0) { _q.Add(new StarVertex { X = qx, Y = qy, Z = qw, Size = qh, R = r, G = g, B = b, A = a * 0.35f * Math.Min(1, glow) }); _q.Add(new StarVertex { X = _clip[0], Y = _clip[1], Z = _clip[2], Size = _clip[3], R = 3, G = sl, B = -1.6f * Math.Max(0.2f, glow), A = 0 }); _q.Add(new StarVertex()); _q.Add(new StarVertex()); }
            _q.Add(new StarVertex { X = qx, Y = qy, Z = qw, Size = qh, R = r, G = g, B = b, A = a }); _q.Add(new StarVertex { X = _clip[0], Y = _clip[1], Z = _clip[2], Size = _clip[3], R = 3, G = sl, B = Math.Max(0.1f, pen), A = 0 }); _q.Add(new StarVertex()); _q.Add(new StarVertex());
            return true;
        }
        /// <summary>The icons made in 3D by our own generator (src/gen/IconForge.cs, from content/icons.unt) in place of the line icons;
        /// off until a run has shown them (the setting icons-3d: on), the line icons kept as the fallback.</summary>
        public static bool Icons3D = Universe.Platform.Settings.Get("icons-3d", false);
        private readonly Dictionary<string, int> _icon3d = new Dictionary<string, int>();
        // an icon from the 3D generator, its picture added to this drawer's images the first time (false: not made yet, or none by that name)
        private bool Icon3D(string name, float x, float y, float size, float a)
        {
            int id;
            if (!_icon3d.TryGetValue(name, out id))
            {
                var all = Universe.Gen.IconForge.All(); uint[] px;
                if (all == null || !all.TryGetValue(name, out px)) return false;
                id = AddImage(Universe.Gen.IconForge.Size, Universe.Gen.IconForge.Size, px); _icon3d[name] = id;
            }
            Image(x, y, size, size, id, 1, 1, 1, a);
            return true;
        }
        /// <summary>Frosted glass: the picture behind a rounded rectangle blurred over <paramref name="blur"/> pixels, then tinted
        /// (<paramref name="tintA"/>: how much of the tint, 0 none). Draw it first, the panel's own colour over it.</summary>
        public void Frost(float x, float y, float w, float h, float radius, float blur, float r, float g, float b, float tintA)
        {
            _q.Add(new StarVertex { X = x - 1, Y = y - 1, Z = w + 2, Size = h + 2, R = r, G = g, B = b, A = tintA });
            _q.Add(new StarVertex { X = _clip[0], Y = _clip[1], Z = _clip[2], Size = _clip[3], R = 5 });
            _q.Add(new StarVertex { X = x, Y = y, Z = w, Size = h, R = Rad(radius, w, h), G = Math.Max(1, blur) });
            _q.Add(new StarVertex()); _frosted = true;
        }
        /// <summary>Where the picture behind comes from (set by the screen: Gpu.Backdrop): copied once a frame, only when frosted glass is drawn.</summary>
        public BackdropFn Backdrop;
        public delegate ulong BackdropFn(out uint pitch);
        private bool _frosted;
        /// <summary>Keeps what follows within a rectangle (inside the one in force), until PopClip.</summary>
        public void PushClip(float x, float y, float w, float h)
        {
            _clips.Push(_clip); float x0 = Math.Max(_clip[0], x), y0 = Math.Max(_clip[1], y), x1 = Math.Min(_clip[0] + _clip[2], x + w), y1 = Math.Min(_clip[1] + _clip[3], y + h);
            _clip = new[] { x0, y0, Math.Max(0, x1 - x0), Math.Max(0, y1 - y0) };
        }
        public void PopClip() { if (_clips.Count > 0) _clip = _clips.Pop(); }

        private void Put(float x, float y, float w, float h, float r, float g, float b, float a, int kind, int glyph)
        {
            _q.Add(new StarVertex { X = x, Y = y, Z = w, Size = h, R = r, G = g, B = b, A = a });
            _q.Add(new StarVertex { X = _clip[0], Y = _clip[1], Z = _clip[2], Size = _clip[3], R = kind, G = glyph, B = 0, A = 0 }); _q.Add(new StarVertex()); _q.Add(new StarVertex());
        }

        /// <summary>Draws the frame's things onto the screen target <paramref name="rtv"/> (no depth), in the order they were given.</summary>
        public void End(IntPtr list, IntPtr rtv)
        {
            int n = _q.Count / 4; if (n == 0 || _w <= 0 || _h <= 0) return;
            _slot = (_slot + 1) % Slots;
            if (_bufs[_slot] == null || _caps[_slot] < _q.Count) { if (_bufs[_slot] != null) _bufs[_slot].Dispose(); _caps[_slot] = Math.Max(_q.Count, 2048); _bufs[_slot] = new UploadBuffer(_device, (long)_caps[_slot] * 32); }
            _bufs[_slot].Write(_q.ToArray(), _q.Count);
            ulong back = 0; uint pitch = 0; if (_frosted && Backdrop != null) back = Backdrop(out pitch);   // (the picture behind copied before anything of the layer is drawn over it)
            Com.Method<SetTargetNoDepthFn>(list, 46)(list, 1, ref rtv, 0, IntPtr.Zero);
            Com.Method<SetRootSigFn>(list, 30)(list, _rs); Com.Method<SetPsoFn>(list, 25)(list, _pso);
            Com.Method<SetConstantsFn>(list, 36)(list, 0, 4, new float[] { _w, _h, pitch / 4f, 0 }, 0);
            if (_imgDirty) UploadImages();
            Com.Method<SetRootSrvFn>(list, 40)(list, 1, _bufs[_slot].GpuAddress); Com.Method<SetRootSrvFn>(list, 40)(list, 2, _glyphBuf.GpuAddress); Com.Method<SetRootSrvFn>(list, 40)(list, 3, _imgBuf.GpuAddress); Com.Method<SetRootSrvFn>(list, 40)(list, 4, back != 0 ? back : _glyphBuf.GpuAddress);
            Com.Method<SetTopologyFn>(list, 20)(list, 4);                                     // triangle list
            var vp = new Viewport { W = _w, H = _h, MaxZ = 1 }; var sc = new Rect { R = _w, B = _h };
            Com.Method<SetViewportsFn>(list, 21)(list, 1, ref vp); Com.Method<SetScissorsFn>(list, 22)(list, 1, ref sc);
            Com.Method<DrawInstancedFn>(list, 12)(list, (uint)(n * 6), 1, 0, 0);
        }

        // the images' pixels to the card, eight floats a record (four pixels); remade whole when one is added
        private void UploadImages()
        {
            _imgDirty = false; int n = Math.Max(1, (_imgData.Count + 7) / 8);
            var v = new StarVertex[n]; for (int i = 0; i < _imgData.Count; i++) { int r = i / 8, c = i % 8; float x = _imgData[i];
                switch (c) { case 0: v[r].X = x; break; case 1: v[r].Y = x; break; case 2: v[r].Z = x; break; case 3: v[r].Size = x; break; case 4: v[r].R = x; break; case 5: v[r].G = x; break; case 6: v[r].B = x; break; default: v[r].A = x; break; } }
            if (_imgBuf == null || _imgCap < n) { if (_imgBuf != null) _imgBuf.Dispose(); _imgCap = Math.Max(n, 1024); _imgBuf = new UploadBuffer(_device, (long)_imgCap * 32); }
            _imgBuf.Write(v, n);   // (written while no frame reads it: images are added at start, before they are drawn)
        }

        // our own letters' cells, as bits, one record to a character (128 of them)
        private void Glyphs()
        {
            var g = new StarVertex[128];
            for (int c = 0; c < 128; c++)
            {
                ulong bits = 0; foreach (var cell in Universe.Gen.IconFont.Cells((char)c)) bits |= 1UL << (cell[1] * 5 + cell[0]);
                g[c] = new StarVertex { X = (float)(bits & 0xFFFF), Y = (float)((bits >> 16) & 0xFFFF), Z = (float)(bits >> 32) };   // (whole numbers, exact as floats: bits put straight into a float's own were lost where they made it not a number)
            }
            // then the smooth letters' distance atlas, eight distances to a record
            var at = UiFont.Bake(); int na = (at.Length + 7) / 8; Array.Resize(ref g, 128 + na);
            for (int i = 0; i < at.Length; i++) { int rr = 128 + i / 8; switch (i % 8) { case 0: g[rr].X = at[i]; break; case 1: g[rr].Y = at[i]; break; case 2: g[rr].Z = at[i]; break; case 3: g[rr].Size = at[i]; break; case 4: g[rr].R = at[i]; break; case 5: g[rr].G = at[i]; break; case 6: g[rr].B = at[i]; break; default: g[rr].A = at[i]; break; } }
            _glyphBuf = new UploadBuffer(_device, (long)g.Length * 32); _glyphBuf.Write(g, g.Length);
        }

        private void RootSignature()
        {
            // four parameters for both stages: four constants (b0), the quads (t0), the letters (t1) and the images (t2) as root resources;
            // no table, no sampler (an image is filtered by hand)
            IntPtr parms = Marshal.AllocHGlobal(160), desc = Marshal.AllocHGlobal(40);
            try
            {
                for (int i = 0; i < 160; i++) Marshal.WriteByte(parms, i, 0); for (int i = 0; i < 40; i++) Marshal.WriteByte(desc, i, 0);
                Marshal.WriteInt32(parms, 0, 1); Marshal.WriteInt32(parms, 8, 0); Marshal.WriteInt32(parms, 12, 0); Marshal.WriteInt32(parms, 16, 4); Marshal.WriteInt32(parms, 24, 0);   // constants: b0, four, every stage
                Marshal.WriteInt32(parms, 32, 3); Marshal.WriteInt32(parms, 40, 0); Marshal.WriteInt32(parms, 44, 0); Marshal.WriteInt32(parms, 56, 0);                                  // a resource: t0
                Marshal.WriteInt32(parms, 64, 3); Marshal.WriteInt32(parms, 72, 1); Marshal.WriteInt32(parms, 76, 0); Marshal.WriteInt32(parms, 88, 0);                                  // a resource: t1
                Marshal.WriteInt32(parms, 96, 3); Marshal.WriteInt32(parms, 104, 2); Marshal.WriteInt32(parms, 108, 0); Marshal.WriteInt32(parms, 120, 0);                               // a resource: t2 (the images)
                Marshal.WriteInt32(parms, 128, 3); Marshal.WriteInt32(parms, 136, 3); Marshal.WriteInt32(parms, 140, 0); Marshal.WriteInt32(parms, 152, 0);                              // a resource: t3 (the picture behind)
                Marshal.WriteInt32(desc, 0, 5); Marshal.WriteIntPtr(desc, 8, parms); Marshal.WriteInt32(desc, 16, 0); Marshal.WriteIntPtr(desc, 24, IntPtr.Zero);
                IntPtr blob, err;
                if (D3D12SerializeRootSignature(desc, 1, out blob, out err) < 0) throw new InvalidOperationException("2D root signature: " + Text(err));
                Guid iid = D3D12.IID_ID3D12RootSignature;
                Com.Check(Com.Method<CreateRootSignatureFn>(_device, 16)(_device, 0, BlobPtr(blob), BlobSize(blob), ref iid, out _rs), "CreateRootSignature(2D)");
                Com.Release(ref blob);
            }
            finally { Marshal.FreeHGlobal(parms); Marshal.FreeHGlobal(desc); }
        }
        private IntPtr Compile(string entry, string target)
        {
            byte[] src = Encoding.ASCII.GetBytes(Hlsl); IntPtr code, err;
            if (D3DCompile(src, (UIntPtr)src.Length, "ui2d", IntPtr.Zero, IntPtr.Zero, entry, target, 1u << 15, 0, out code, out err) < 0) throw new InvalidOperationException("2D shader " + entry + ": " + Text(err));
            Com.Release(ref err); return code;
        }
        private void Pipeline()
        {
            IntPtr vs = Compile("VS", "vs_5_0"), ps = Compile("PS", "ps_5_0"), p = Marshal.AllocHGlobal(656);
            try
            {
                for (int i = 0; i < 656; i++) Marshal.WriteByte(p, i, 0);
                Marshal.WriteIntPtr(p, 0, _rs);
                Marshal.WriteIntPtr(p, 8, BlobPtr(vs)); Marshal.WriteInt64(p, 16, (long)BlobSize(vs).ToUInt64());
                Marshal.WriteIntPtr(p, 24, BlobPtr(ps)); Marshal.WriteInt64(p, 32, (long)BlobSize(ps).ToUInt64());
                int rt = 128;                                                                     // blended by its alpha over what is there
                Marshal.WriteInt32(p, rt, 1); Marshal.WriteInt32(p, rt + 8, 5); Marshal.WriteInt32(p, rt + 12, 6); Marshal.WriteInt32(p, rt + 16, 1);
                Marshal.WriteInt32(p, rt + 20, 2); Marshal.WriteInt32(p, rt + 24, 6); Marshal.WriteInt32(p, rt + 28, 1);
                for (int k = 0; k < 8; k++) { Marshal.WriteInt32(p, 128 + k * 40 + 32, 4); Marshal.WriteByte(p, 128 + k * 40 + 36, 0xF); }
                Marshal.WriteInt32(p, 448, -1);                                                  // sample mask
                Marshal.WriteInt32(p, 452, 3); Marshal.WriteInt32(p, 456, 1); Marshal.WriteInt32(p, 476, 1);   // solid, no culling, depth clip
                Marshal.WriteInt32(p, 572, 3); Marshal.WriteInt32(p, 576, 1);                    // triangles; one target
                Marshal.WriteInt32(p, 580, (int)D3D12.DXGI_FORMAT_R8G8B8A8_UNORM);              // the screen's own
                Marshal.WriteInt32(p, 616, 1);                                                   // no depth, one sample
                Guid iid = D3D12.IID_ID3D12PipelineState;
                Com.Check(Com.Method<CreateGraphicsPipelineStateFn>(_device, 10)(_device, p, ref iid, out _pso), "CreateGraphicsPipelineState(2D)");
            }
            finally { Marshal.FreeHGlobal(p); Com.Release(ref vs); Com.Release(ref ps); }
        }
        private static IntPtr BlobPtr(IntPtr b) { return Com.Method<BlobPtrFn>(b, 3)(b); }
        private static UIntPtr BlobSize(IntPtr b) { return Com.Method<BlobSizeFn>(b, 4)(b); }
        private static string Text(IntPtr b) { if (b == IntPtr.Zero) return "(no details)"; string s = Marshal.PtrToStringAnsi(BlobPtr(b), (int)BlobSize(b).ToUInt64()); Com.Release(ref b); return s; }

        public void Dispose()
        {
            for (int i = 0; i < Slots; i++) if (_bufs[i] != null) { _bufs[i].Dispose(); _bufs[i] = null; }
            if (_glyphBuf != null) { _glyphBuf.Dispose(); _glyphBuf = null; } if (_imgBuf != null) { _imgBuf.Dispose(); _imgBuf = null; }
            Com.Release(ref _pso); Com.Release(ref _rs);
        }
    }
}
