// Universe · render · solid faceted ground: triangles lit by one star, every face flat-shaded (the Universe style).
// Uses the same root signature as the billboards: [0] 32 root constants at b0, [1] the vertex list at t0.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Universe.Render
{
    internal sealed class MeshPipeline : IDisposable
    {
        public IntPtr Pipeline;
        public readonly IntPtr RootSignature;

        [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
        private static extern int D3DCompile(byte[] src, UIntPtr size, string name, IntPtr defines, IntPtr include,
            string entry, string target, uint flags1, uint flags2, out IntPtr code, out IntPtr errors);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate IntPtr BlobPtrFn(IntPtr self);   // 3
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate UIntPtr BlobSizeFn(IntPtr self); // 4
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateGraphicsPipelineStateFn(IntPtr self, IntPtr desc, ref Guid iid, out IntPtr pso); // 10

        // constants: c[0..15] viewProj, c[16..18] direction the starlight comes from, c[20..22] camera position,
        // c[24] time, c[25] fog distance (0 = no fog; for the air glow, its thinning, 0 or 1 as it is), c[26] kind of surface (0 ground, 1 air glow, 2 clouds, 3 water),
        // c[28..30] fog colour
        private const string Hlsl = @"
cbuffer C : register(b0)
{
    row_major float4x4 viewProj;
    float4 light;
    float4 cam;
    float4 misc;
    float4 fog;
    float4 sunCol;      // the starlight's colour on this ground (the star's colour through the air); a = 0: plain white
    float4 nightCol;    // the night side's light: half bright, in the colour of the air's glow and the starlight
    float4 detA;        // detail mode: grain-local position = view position * w + xyz (the grain's own frame, its radius 1)
    float4 detB;        // x: the grain's key, y: its radius in view units, z: one atomic layer's height in the grain's own units (0: none), w: 1 = work its detail out here per pixel
};
struct V { float3 pos; float glow; float4 col; };
StructuredBuffer<float> wave : register(t1);
// ── the waveform on the card: stored CDF 9/7 octaves (made once on the CPU, uploaded), mode-E past them ──
static const int WT = 128; static const int WSTORED = 12;
uint whash(uint a, uint b) { uint h = a * 747796405u + b * 2891336453u + 1u; h = ((h >> ((h >> 28u) + 4u)) ^ h) * 277803737u; return (h >> 22u) ^ h; }
float wh01(uint a, uint b) { return (whash(a, b) & 0xFFFFFF) / 16777216.0; }
float wmirror(float p) { float m = fmod(p, 2.0 * (WT - 1)); if (m < 0) m += 2.0 * (WT - 1); return m > WT - 1 ? 2.0 * (WT - 1) - m : m; }
float wtile(uint k, float u, float v)
{
    u = wmirror(u * WT); v = wmirror(v * WT);
    int x0 = (int)u, y0 = (int)v, x1 = min(WT - 1, x0 + 1), y1 = min(WT - 1, y0 + 1); float fx = u - x0, fy = v - y0;
    int b = (int)(k % 6) * WT * WT;
    float a0 = lerp(wave[b + y0 * WT + x0], wave[b + y0 * WT + x1], fx), a1 = lerp(wave[b + y1 * WT + x0], wave[b + y1 * WT + x1], fx);
    return lerp(a0, a1, fy);
}
// mode-E past the stored octaves: Newton on z^3 - K, then cellular octaves that subdivide as the zoom rises
float wcell(float x, float y, float freq, float seed)
{
    float sx = x * freq, sy = y * freq, gx = floor(sx), gy = floor(sy), d1 = 9;
    for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
    {
        float cx = gx + ox, cy = gy + oy;
        float fx = frac(sin((cx + seed) * 127.1 + cy * 311.7) * 43758.5453), fy = frac(sin(cx * 127.1 + (cy + seed + 19.3) * 311.7) * 43758.5453);
        float dx = cx + fx - sx, dy = cy + fy - sy; d1 = min(d1, dx * dx + dy * dy);
    }
    return min(1, sqrt(d1));
}
float wmodeE(float X0, float Y0, float zoom, float seed, float kb, float ang)
{
    float K = 3 + kb * 2.4, ca = cos(ang), sa = sin(ang), X = X0 * ca - Y0 * sa, Y = X0 * sa + Y0 * ca, wf = 1.3 + log2(max(1, zoom)) * 0.05, ph = seed * 6.2832;
    float zr = X + 0.22 * sin(Y * wf + ph), zi = Y + 0.22 * cos(X * wf - ph); int it = 0;
    for (; it < 12; it++)
    {
        float r2 = zr * zr - zi * zi, i2 = 2 * zr * zi, r3 = r2 * zr - i2 * zi, i3 = r2 * zi + i2 * zr;
        float fr = r3 - K, fi = i3, dr = 3 * r2, di = 3 * i2, den = dr * dr + di * di + 1e-9;
        float qr = (fr * dr + fi * di) / den, qi = (fi * dr - fr * di) / den; zr -= qr; zi -= qi;
        if (qr * qr + qi * qi < 1e-6) break;
    }
    float bi = atan2(zi, zr) > 0 ? 1 : 0, c = 0, amp = 1, f = max(1, zoom) * 0.5, tot = 0;
    for (int oc = 0; oc < 4; oc++) { c += amp * wcell(X0, Y0, f, bi); tot += amp; amp *= 0.5; f *= 3.16227766; }
    return (0.4 + 0.6 * (it / 24.0)) * (0.45 + 0.9 * pow(c / tot, 0.55));
}
// the three sheets of pattern a surface's detail is read from, tilted to the diagonals: laid flat along the axes, a level
// face (or any face square to an axis) saw two of the three collapse into stripes, which crossed into a grid of straight
// edges, tiles and saws. Tilted, every face square to an axis reads a full pattern from all three
// Their frame is orthonormal (each sheet's two axes are the other two sheets' normals), and each sheet counts by how squarely it
// faces the surface (WSHEETS: the weights from the surface's direction), so a sheet seen edge-on, which can only draw stripes,
// counts for nothing: the rain of lines down every face at every size came from two sheets sharing an axis
static const float3 WPLANE_N[3] = { float3(0.5774, 0.5774, 0.5774), float3(0.7071, -0.7071, 0), float3(0.4082, 0.4082, -0.8165) };
static const float3 WPLANE_A[3] = { float3(0.7071, -0.7071, 0), float3(0.4082, 0.4082, -0.8165), float3(0.5774, 0.5774, 0.5774) };
static const float3 WPLANE_B[3] = { float3(0.4082, 0.4082, -0.8165), float3(0.5774, 0.5774, 0.5774), float3(0.7071, -0.7071, 0) };
float3 wsheets(float3 n) { float3 w = abs(float3(dot(n, WPLANE_N[0]), dot(n, WPLANE_N[1]), dot(n, WPLANE_N[2]))); w = w * w * w * w; return w / max(1e-6, w.x + w.y + w.z); }
float woctave(float3 p, uint key, uint k, float3 wts)
{
    float sum = 0;
    for (uint pl = 0; pl < 3; pl++)
    {
        if (wts[pl] < 0.002) continue;
        float u = dot(p, WPLANE_A[pl]), v = dot(p, WPLANE_B[pl]);
        float a = wh01(key + pl * 31u, k) * 6.2832, c = cos(a), s = sin(a);
        float uu = u * c - v * s + wh01(key + pl * 31u, k + 97u) * 37, vv = u * s + v * c + wh01(key + pl * 31u, k + 191u) * 41;
        if (k < (uint)WSTORED) sum += wts[pl] * wtile(k + pl, uu * 0.02, vv * 0.02);
        else sum += wts[pl] * (wmodeE(fmod(uu * 0.02, 3) - 1.5, fmod(vv * 0.02, 3) - 1.5, exp2(k - WSTORED + 1), wh01(key, k + 5u), wh01(key, k + 7u), wh01(key, k + 9u) * 6.28) - 0.75) * 1.4;
    }
    return sum;
}
// octaves from frequency f0, each twice as fine and gain as strong, as fine as maxF (the finest the pixel can show), the
// finest fading in, never switching
// ── the same detail with the place in double precision, so it stays sharp at any zoom: a float only resolves a grain to about
// a ten-millionth of its size (tens of nanometres on a sand grain), so below that every pixel would read the same place and the
// detail would freeze into flat colour; the place is kept in doubles and brought into each octave's own repeat before floats ──
float wreduce(double x, float P)
{
    float invP = 1.0 / P;
    double r = x - (double)floor((float)(x * (double)invP)) * (double)P;          // near: off by at most a few thousand repeats
    r = r - (double)floor((float)(r * (double)invP)) * (double)P;                  // exact
    float rf = (float)r; if (rf < 0) rf += P; if (rf >= P) rf -= P; return rf;
}
float wtileR(uint k, float mu, float mv)
{
    mu = mu > WT - 1 ? 2.0 * (WT - 1) - mu : mu; mv = mv > WT - 1 ? 2.0 * (WT - 1) - mv : mv;
    int x0 = (int)mu, y0 = (int)mv, x1 = min(WT - 1, x0 + 1), y1 = min(WT - 1, y0 + 1); float fx = mu - x0, fy = mv - y0;
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);   // eased between the stored points, so the height bends smoothly (straight blends put a kink at every point: a terrace's edge ran as a saw)
    int b = (int)(k % 6) * WT * WT;
    float a0 = lerp(wave[b + y0 * WT + x0], wave[b + y0 * WT + x1], fx), a1 = lerp(wave[b + y1 * WT + x0], wave[b + y1 * WT + x1], fx);
    return lerp(a0, a1, fy);
}
float woctaveD(double3 p, uint key, uint k, float3 wts)
{
    float sum = 0;
    for (uint pl = 0; pl < 3; pl++)
    {
        if (wts[pl] < 0.002) continue;
        double u = p.x * (double)WPLANE_A[pl].x + p.y * (double)WPLANE_A[pl].y + p.z * (double)WPLANE_A[pl].z, v = p.x * (double)WPLANE_B[pl].x + p.y * (double)WPLANE_B[pl].y + p.z * (double)WPLANE_B[pl].z;
        float a = wh01(key + pl * 31u, k) * 6.2832, c = cos(a), s = sin(a);
        double uu = u * (double)c - v * (double)s + (double)(wh01(key + pl * 31u, k + 97u) * 37), vv = u * (double)s + v * (double)c + (double)(wh01(key + pl * 31u, k + 191u) * 41);
        if (k < (uint)WSTORED) sum += wts[pl] * wtileR(k + pl, wreduce(uu * (double)(0.02 * WT), 2.0 * (WT - 1)), wreduce(vv * (double)(0.02 * WT), 2.0 * (WT - 1)));
        else sum += wts[pl] * (wmodeE(wreduce(uu * 0.02, 3) - 1.5, wreduce(vv * 0.02, 3) - 1.5, exp2(k - WSTORED + 1), wh01(key, k + 5u), wh01(key, k + 7u), wh01(key, k + 9u) * 6.28) - 0.75) * 1.4;
    }
    return sum;
}
float woctavesD(double3 p, uint key, float f0, float amp0, float gain, float maxF, float3 wts)
{
    float sum = 0, amp = amp0, f = f0;
    for (uint k = 0; k < 14u; k++)                                    // (never more than fourteen octaves for a pixel: the twelve stored, two of mode-E)
    {
        float fine = maxF / f; if (fine < 0.5) break;
        sum += smoothstep(0.5, 2.5, fine) * amp * woctaveD(p * (double)f, key, k, wts);     // (the finest layer eased in over a couple of pixels' worth: at the pixel's own size it drew moire, straight lines in rows)
        amp *= gain; f *= 2;
    }
    return sum;
}
// a world's clouds on the card, worked out for each pixel (never at the mesh's corners, which drew their edges as the
// triangles' straight lines): value noise whose every finer layer is turned to its own angle, so nothing lines up in rows
float cvh(int3 c, uint s) { return wh01(asuint(c.x) * 73856093u ^ asuint(c.y) * 19349663u ^ asuint(c.z) * 83492791u, s); }
float cvn(float3 p, uint s)
{
    float3 fl = floor(p), f = p - fl; f = f * f * (3 - 2 * f); int3 c = (int3)fl;
    float a = cvh(c, s), b = cvh(c + int3(1, 0, 0), s), cc = cvh(c + int3(0, 1, 0), s), d = cvh(c + int3(1, 1, 0), s);
    float e = cvh(c + int3(0, 0, 1), s), g = cvh(c + int3(1, 0, 1), s), h = cvh(c + int3(0, 1, 1), s), k = cvh(c + int3(1, 1, 1), s);
    return lerp(lerp(lerp(a, b, f.x), lerp(cc, d, f.x), f.y), lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y), f.z);
}
float cfbm(float3 p, uint s)
{
    static const float3x3 turn = float3x3(0.00, 0.80, 0.60, -0.80, 0.36, -0.48, -0.60, -0.48, 0.64);
    float sum = 0, amp = 0.5, norm = 0;
    for (uint k = 0; k < 9u; k++) { sum += cvn(p + k * 17.3, s + k * 101u) * amp; norm += amp; amp *= 0.5; p = mul(turn, p) * 2.0; }
    return sum / norm;
}
// the ground's grains on the card: the same 32-bit hash and cells as the processor's grain field, so the very same grains
static const int GPALB = 6 * WT * WT, GPALM = 16, GPALS = 2 + 16 + 48;
uint ghash(uint i, uint j, uint seedW) { uint h = i * 0x9E3779B1u ^ j * 0x85EBCA77u ^ seedW; h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16; return h; }
float g01(uint key, uint j, uint seedW) { return (ghash(key, j, seedW) & 0xFFFFFF) / 16777216.0; }
float woctaves(float3 p, uint key, float f0, float amp0, float gain, float maxF, float3 wts)
{
    float sum = 0, amp = amp0, f = f0;
    for (uint k = 0; k < 14u; k++)                                    // (never more than fourteen octaves for a pixel: the twelve stored, two of mode-E)
    {
        float fine = maxF / f; if (fine < 0.5) break;
        sum += smoothstep(0.5, 2.5, fine) * amp * woctave(p * f, key, k, wts);
        amp *= gain; f *= 2;
    }
    return sum;
}
StructuredBuffer<V> verts : register(t0);
struct VO { float4 pos : SV_Position; float3 wp : TEXCOORD0; float4 col : COLOR0; float glow : TEXCOORD1; float4 sn : TEXCOORD2; };

VO VS(uint vid : SV_VertexID)
{
    V v = verts[vid];
    VO o;
    o.pos = mul(float4(v.pos, 1), viewProj);
    o.wp = v.pos; o.col = v.col; o.glow = v.glow; o.sn = float4(0, 0, 0, 0);
    if (v.glow < -1)
    {
        // a smooth surface: this corner's own direction (packed in two 12-bit halves), unpacked here so it blends across
        // the triangle as a direction (blending the packed number itself would be noise)
        uint code = (uint)(-v.glow - 2 + 0.5);
        float2 e = float2((code & 4095) / 4095.0, (code >> 12) / 4095.0) * 2 - 1;
        float3 n = float3(e.x, 1 - abs(e.x) - abs(e.y), e.y);
        if (n.y < 0) { float2 t = (1 - abs(n.zx)) * float2(n.x >= 0 ? 1 : -1, n.z >= 0 ? 1 : -1); n.x = t.x; n.z = t.y; }
        o.sn = float4(normalize(n), 1); o.glow = 0;
    }
    return o;
}

float4 PS(VO i) : SV_Target
{
    // flat facets: the face direction from how the position changes across the triangle
    float3 cr = cross(ddx(i.wp), ddy(i.wp));
    float cl = length(cr);
    float3 n = cl > 1e-30 ? cr / cl : light.xyz;      // a tiny or broken triangle: treat it as facing the light
    if (i.sn.w > 0.5 && dot(i.sn.xyz, i.sn.xyz) > 1e-6) n = normalize(i.sn.xyz);   // a smooth surface: its corners' directions, blended
    float3 toCam = cam.xyz - i.wp;
    if (dot(n, toCam) < 0) n = -n;
    float3 v = normalize(toCam);
    if (misc.w > 0.5)
    {
        // shells: the inner land shows only from inside, the hull only from outside, so the two never fight on screen
        float3 radial = float3(light.w, cam.w, fog.w);
        float outward = dot(v, radial);
        if (misc.w < 1.5 && outward > 0.02) discard;
        if (misc.w > 1.5 && outward < -0.02) discard;
    }
    if (misc.z > 0.5 && misc.z < 1.5)
    {
        // the air: a glowing shell, brightest where you look through the most of it (the edge), only on the lit side
        float3 up = normalize(i.wp);
        float edge = 1 - saturate(abs(dot(up, v)));
        float day = saturate(dot(up, light.xyz) * 1.6 + 0.35);
        float a = (pow(edge, 3) * 1.1 + 0.08) * day;
        if (misc.y > 0) a *= misc.y;                                       // (its glow thinned: the air streaming off with gravity gone)
        return float4(i.col.rgb * a, 1);
    }
    float3 stain = float3(1, 1, 1);
    if (nightCol.a < 0.5 && detB.w > 0.5)
    {
        // the grain's face, worked out here per pixel (never on the processor): its roughness from the waveform, as fine as
        // this pixel can show, bending the light; its stains and cracks
        // where this pixel is on the grain, in its own frame (radius 1), in double precision: the part the camera's place gives
        // (high and low halves) and the pixel's own small offset
        double3 L = (double3)i.wp * (double)detA.w + (double3)detA.xyz + double3(light.w, cam.w, fog.w); uint key = asuint(detB.x);
        float fw = max(1e-15, length(fwidth(i.wp)) * detA.w), maxF = min(0.25 / fw, 16384);   // (no layer finer than four pixels across: finer drew moire)   // this pixel's size on the grain (from the view, exact); never more than about thirteen octaves for any pixel (each past the stored twelve runs mode-E: twenty-eight of them on every pixel of a big screen were seconds of work in one frame, and Windows reset the card). Finer than that the face's detail is its atomic terraces and atoms
        float3 wts = wsheets(normalize((float3)L));                                     // (the grain is a ball of radius 1 in its own frame: its surface faces outward from its middle)
        float h = woctavesD(L, key, 2.5, 0.16, 0.5, maxF, wts) * detB.y;               // in view units
        // close in, the face steps in single atomic layers: flat terraces with a step one layer high between them, as on a real
        // crystal face. They come in from about a micrometre across the view (a pixel three layers wide) to a tenth of that,
        // the face growing flatter as they do, so zooming on shows them open out, wider and wider, never the same look
        float stepE = 0;
        if (detB.z > 0)
        {
            float lay = detB.z, tw = saturate(log10(3 * lay / fw)); tw = tw * tw * (3 - 2 * tw);
            if (tw > 0)
            {
                float hg = h / max(1e-30, detB.y) * lerp(1, 0.25, tw), hq = floor(hg / lay + 0.5) * lay;
                stepE = saturate(fwidth(hq / lay)) * tw;                                   // where a step's edge runs through this pixel
                h = lerp(hg, hq, tw) * detB.y;
            }
        }
        float3 dpdx = ddx(i.wp), dpdy = ddy(i.wp); float dhx = ddx(h), dhy = ddy(h);
        float3 r1 = cross(dpdy, n), r2 = cross(n, dpdx); float det = dot(dpdx, r1);
        if (abs(det) > 1e-20)
        {
            // the bump's tilt, never more than about 50 degrees: where a pixel block straddles two triangles its slopes are wild,
            // and an untamed tilt there throws a sharp glint along every triangle edge (lines crawling as you move)
            float3 gv = sign(det) * (dhx * r1 + dhy * r2) / abs(det); float gl = length(gv); if (gl > 1.2) gv *= 1.2 / gl;
            n = normalize(n - gv);
        }
        float lim = min(maxF * 0.8, 16384);
        // its stains and cracks in single precision (colour needs no more, and doubles run many times slower on most cards)
        float3 Lf = (float3)L;
        float iron = woctaves(Lf, key * 7u + 300u, 2.0, 1, 0.6, lim, wts), clay = woctaves(Lf + float3(9, 0, -4), key * 7u + 400u, 2.0, 1, 0.6, lim, wts);
        float crk = woctaves(Lf * 1.7, key * 7u + 500u, 2.0, 1, 0.6, lim, wts), dark = clamp(0.5 - abs(crk) * 3, 0, 0.6);
        float ir = clamp(iron / 2.4 * 2.4 - 0.15, 0, 0.6), cl = clamp(clay / 2.4 * 2.4 - 0.2, 0, 0.5);
        stain = float3(1 + ir * 0.25 + cl * 0.3, 1 - ir * 0.35 + cl * 0.3, 1 - ir * 0.55 + cl * 0.25) * (1 - dark) * (1 - 0.3 * stepE);   // (each step's edge a fine shaded line)
        // and closer still, the face is its atoms: rows of them 0.25 nm apart in the crystal's plane, coming in as soon as a pixel
        // is a third of an atom across and sharpening as you come in, so the atoms made in full that follow land on a face
        // that already shows them (never a handoff)
        if (detB.z > 0)
        {
            float sp = detB.z * 0.8333;                                                      // 0.25 nm in the grain's own units
            float aw = saturate(log2(sp / (3 * fw)) * 0.5); aw = aw * aw * (3 - 2 * aw);
            if (aw > 0)
            {
                double isp = (double)(1.0 / sp); float2 fr = float2(wreduce(L.x * isp, 1.0), wreduce(L.z * isp, 1.0)) - 0.5;   // where in its atom's cell this pixel is (in double precision: far out on a grain the cells are millions)
                float dot01 = smoothstep(0.42, 0.18, length(fr));
                stain *= lerp(1, 0.5 + 0.8 * dot01, aw);
            }
        }
    }
    float3 baseCol = i.col.rgb;
    if (nightCol.a > 0.5 && misc.z < 0.5 && misc.w < 0.5)
    {
        // the ground's sand, grain by grain, worked out here per pixel (finer than the ground's corners can carry): which grain
        // tops the bed under this pixel, by the same hash and cells as the processor's grain field; its mineral, its shade, its
        // rounded top bending the light; a gap between grains in shadow. Coming in as the grains grow big enough to see.
        float invG = detA.w, pix = length(fwidth(i.wp)) * invG;
        float gw = saturate((0.25 - pix) / 0.15);
        if (gw > 0)
        {
            float3 up = float3(light.w, cam.w, fog.w); uint seedW = asuint(detB.w); uint3 base = uint3(asuint(detB.x), asuint(detB.y), asuint(detB.z));
            // looked up at the bed's own level (misc.x), never at this pixel's height: close in the ground's pieces are raised under
            // each grain to its top, and a lookup from up there fell into the cell above and found another grain (a doubled bed);
            // flat to the bed, every pixel of a grain's dome finds its own grain, and its true rounded normal shades the dome smooth
            float3 q = i.wp * invG + detA.xyz; q += up * (-misc.x - dot(q, up)); int3 c0 = (int3)floor(q - 0.5);              // the eight cells nearest this point: a grain is at most half a cell wide, its middle within the middle of its cell, so the one on top here is in one of them (27 cells were three times the work, and on a big screen more than a frame may take)
            int pb = GPALB + ((int)(nightCol.a + 0.5) - 1) * GPALS; int nm = (int)wave[pb];
            float best = -1e9, bcov = 1; bool any = false; float3 bc = 0, bn = up;
            for (int dz = 0; dz <= 1; dz++) for (int dy = 0; dy <= 1; dy++) for (int dx = 0; dx <= 1; dx++)
            for (uint layer = 0; layer < 2; layer++)
            {
                int3 cc = c0 + int3(dx, dy, dz); uint3 u = base + (uint3)cc;
                uint key = (u.x * 73856093u ^ u.y * 19349663u ^ u.z * 83492791u) * 16u + layer;
                float3 p = float3(cc) + 0.2 + 0.6 * float3(g01(key, 1, seedW), g01(key, 2, seedW), g01(key, 3, seedW));
                if (abs(dot(p, up) + misc.x) > 0.5) continue;
                float rad = 0.3 + 0.2 * g01(key, 4, seedW), depth = layer == 0 ? rad * (0.55 + 0.3 * g01(key, 5, seedW)) : 0.75 + rad * 0.6;
                float3 o = q - p, ot = o - up * dot(o, up); float d2 = dot(ot, ot);
                if (d2 >= rad * rad) continue;
                float hz = sqrt(rad * rad - d2), ty = hz - depth;
                if (ty > best)
                {
                    best = ty; any = true; bcov = saturate((rad - sqrt(d2)) / max(pix, 1e-6) + 0.5);   // (its edge eased over a pixel, never a hard ring of dots)
                    float t = g01(key, 6, seedW); int mi = max(0, nm - 1);
                    for (int m = 0; m < GPALM; m++) if (m < nm && t <= wave[pb + 2 + m]) { mi = m; break; }
                    float shd = 0.75 + 0.35 * g01(key, 7, seedW);
                    bc = float3(wave[pb + 2 + GPALM + mi * 3], wave[pb + 3 + GPALM + mi * 3], wave[pb + 4 + GPALM + mi * 3]) * shd;
                    bn = normalize(ot + up * hz);
                }
            }
            float3 gapc = i.col.rgb * 0.5;                                                 // (the gap between grains in shadow: dim, not black, so a bed of pale grains is not a sketch of dark rings)
            baseCol = lerp(i.col.rgb, any ? lerp(gapc, bc, bcov) : gapc, gw);
            if (any) n = normalize(lerp(n, bn, gw));
        }
    }
    float star = saturate(dot(n, light.xyz));
    float lit = 0.5 + 0.5 * star;                                  // a god sees by night: the night side is about half as bright, never black
    float3 sc = sunCol.a > 0 ? sunCol.rgb : float3(1, 1, 1), nc = sunCol.a > 0 ? nightCol.rgb : float3(0.5, 0.5, 0.5);
    float3 lit3 = lerp(nc, sc, star);                              // by day the star's own light through the air, by night the air's glow
    if (misc.z > 1.5 && misc.z < 2.5)
    {
        // clouds scatter light through themselves: lit from the star's side of the planet, glowing grey from below
        lit = 0.45 + 0.55 * saturate(abs(dot(n, light.xyz)));
    }
    float gl = max(i.glow, 0);
    float3 c = misc.z > 1.5 && misc.z < 2.5 ? i.col.rgb * max(lit, gl) * sc : baseCol * max(lit3, gl);
    c *= stain;
    // below light's wavelength there is no colour: the grain's face and its stones go to greys as an electron microscope sees
    // them (nightCol.r: how far below, 0 none, 1 wholly; only where no starlight colour is set)
    if (sunCol.a <= 0 && nightCol.r > 0) c = lerp(c, dot(c, float3(0.299, 0.587, 0.114)).xxx, saturate(nightCol.r));
    float alpha = misc.z > 1.5 ? i.col.a : 1;
    if (misc.z > 1.5 && misc.z < 2.5 && detA.w > 0)
    {
        // the cloud cover here, for this pixel: where on the world (in its radii, in the clouds' own turning frame), the
        // kind's own share of cloud (detB.x), and a tidally locked world's day side cloudier (detB.y)
        float3 d = normalize(i.wp * detA.w + detA.xyz);
        float cc = cfbm(d * 2.4, asuint(detB.z)) + 0.1 * cos(d.y * 7) + detB.x;
        if (detB.y > 0.5) cc += 0.25 * smoothstep(-0.3, 0.3, dot(d, light.xyz)) - 0.18;
        alpha = smoothstep(0.54, 0.7, cc) * 0.92 * light.w;                 // (light.w: the kind's cloud thickness)
    }
    if (misc.z < 0.5 && i.col.a < 0.995)
    {
        // a lustre (from the mineral's data): a = 0.9 vitreous, 0.8 metallic, 0.7 pearly, 0.6 resinous/waxy, 0.5 wet;
        // the clarity in the hundredths (0.0x clear, translucent, opaque by x = 2, 1, 0)
        float code = i.col.a; float lu = floor(code * 10 + 0.001) / 10; float clr = round((code - lu) * 100);
        float3 hv = normalize(light.xyz + v); float nh = saturate(dot(n, hv)), nv = saturate(dot(n, v));
        float fres = pow(1 - nv, 5);
        float shine = 0, power = 8; float3 spec = float3(1, 1, 1);
        if (lu > 0.85) { shine = 0.3; power = 90; }                                   // vitreous: a sharp glassy glint (a glint, never a whole face gone white)
        else if (lu > 0.75) { shine = 0.7; power = 40; spec = lerp(i.col.rgb, float3(1, 1, 1), 0.35); c *= 0.7; }   // metallic: the glint in its own colour, dark body
        else if (lu > 0.65) { shine = 0.35; power = 14; c += fres * 0.25 * sc; }      // pearly: a soft sheen across it
        else if (lu > 0.55) { shine = 0.3; power = 20; }                              // resinous, waxy: a soft greasy glint
        else if (lu > 0.45) { shine = 0.9; power = 140; }                             // wet: a mirror glint
        c += spec * sc * shine * pow(nh, power) * saturate(star * 4) * 0.8;   // a glint, never blown out to white
        c += sc * fres * (lu > 0.75 && lu < 0.85 ? 0.12 : 0.2) * shine;                // the edge catches the light (glass and ice most)
        if (clr > 0.5)
        {
            // light through it: clear and translucent things glow softly from within on the side away from the light
            float through = saturate(-dot(n, light.xyz)) * (clr > 1.5 ? 0.45 : 0.25);
            c += i.col.rgb * sc * through + i.col.rgb * (clr > 1.5 ? 0.12 : 0.05);
        }
    }
    if (misc.z > 2.5)
    {
        // water: a sharp glint of starlight, and more see-through when looked at from straight above
        float3 r = reflect(-light.xyz, n);
        c += pow(saturate(dot(r, v)), 60) * 0.8 * saturate(dot(n, light.xyz) * 4);
        alpha = lerp(alpha, 0.97, pow(1 - saturate(abs(dot(n, v))), 4));
        if (light.w > 0)
        {
            // gravity off: its face boiling and freezing over, the pressure on it gone (light.w: how much is ice): white, rough, solid
            float lit = saturate(dot(n, light.xyz)) * 0.85 + 0.15;
            c = lerp(c, float3(0.86, 0.9, 0.95) * lit, light.w); alpha = lerp(alpha, 1, light.w);
        }
    }
    if (misc.y > 0)
    {
        float f = saturate(length(toCam) / misc.y);
        c = lerp(c, fog.rgb, f * f);
    }
    return float4(c, alpha);
}
";

        /// <summary><paramref name="blend"/>: 0 solid, 1 adds light (glowing air), 2 see-through (clouds, water).</summary>
        public MeshPipeline(IntPtr device, IntPtr rootSignature, int blend) : this(device, rootSignature, blend, true) { }
        /// <summary><paramref name="doubles"/>: the detail's place worked out in double precision (sharp below tens of nanometres on a
        /// grain's face, the ground at a planet's scale). Costly on most cards (a sixty-fourth of the speed): a grain's face filling a 4K
        /// screen in doubles took a frame past the two seconds Windows allows, and the card was reset, so a grain's face draws without
        /// them but at the finest zoom.</summary>
        public MeshPipeline(IntPtr device, IntPtr rootSignature, int blend, bool doubles)
        {
            RootSignature = rootSignature; _doubles = doubles;
            IntPtr vs = Compile("VS", "vs_5_0", _doubles), ps = Compile("PS", "ps_5_0", _doubles);
            IntPtr p = Marshal.AllocHGlobal(656);
            try
            {
                for (int i = 0; i < 656; i++) Marshal.WriteByte(p, i, 0);
                Marshal.WriteIntPtr(p, 0, RootSignature);
                Marshal.WriteIntPtr(p, 8, BlobPtr(vs)); Marshal.WriteInt64(p, 16, (long)BlobSize(vs).ToUInt64());
                Marshal.WriteIntPtr(p, 24, BlobPtr(ps)); Marshal.WriteInt64(p, 32, (long)BlobSize(ps).ToUInt64());
                // blend: off (solid), every render target: no logic op, write all colours
                for (int k = 0; k < 8; k++)
                {
                    int rt = 128 + k * 40;
                    if (k == 0 && blend > 0)
                    {
                        Marshal.WriteInt32(p, rt, 1);
                        Marshal.WriteInt32(p, rt + 8, blend == 1 ? 2 : 5);     // ONE or SRC_ALPHA
                        Marshal.WriteInt32(p, rt + 12, blend == 1 ? 2 : 6);    // ONE or INV_SRC_ALPHA
                        Marshal.WriteInt32(p, rt + 16, 1);
                        Marshal.WriteInt32(p, rt + 20, 2); Marshal.WriteInt32(p, rt + 24, 2); Marshal.WriteInt32(p, rt + 28, 1);
                        Marshal.WriteInt32(p, rt + 32, 4); Marshal.WriteByte(p, rt + 36, 0xF);
                        continue;
                    }
                    Marshal.WriteInt32(p, rt + 8, 2); Marshal.WriteInt32(p, rt + 12, 1); Marshal.WriteInt32(p, rt + 16, 1);
                    Marshal.WriteInt32(p, rt + 20, 2); Marshal.WriteInt32(p, rt + 24, 1); Marshal.WriteInt32(p, rt + 28, 1);
                    Marshal.WriteInt32(p, rt + 32, 4); Marshal.WriteByte(p, rt + 36, 0xF);
                }
                Marshal.WriteInt32(p, 448, -1);     // sample mask
                Marshal.WriteInt32(p, 452, 3); Marshal.WriteInt32(p, 456, 1); Marshal.WriteInt32(p, 476, 1);   // solid, no culling, depth clip
                Marshal.WriteInt32(p, 496, 1); Marshal.WriteInt32(p, 500, blend == 0 ? 1 : 0); Marshal.WriteInt32(p, 504, blend == 0 ? 5 : 7);   // depth on (reversed: nearer is greater); only solid ground writes it
                for (int f = 0; f < 2; f++) { int b = 516 + f * 16; Marshal.WriteInt32(p, b, 1); Marshal.WriteInt32(p, b + 4, 1); Marshal.WriteInt32(p, b + 8, 1); Marshal.WriteInt32(p, b + 12, 8); }
                Marshal.WriteInt32(p, 572, 3);      // triangles
                Marshal.WriteInt32(p, 576, 1);
                Marshal.WriteInt32(p, 580, (int)HdrTarget.Format);            // (drawn in real light: the half-float target)
                Marshal.WriteInt32(p, 612, (int)D3D12.DXGI_FORMAT_D32_FLOAT);
                Marshal.WriteInt32(p, 616, 1);
                Guid iid = D3D12.IID_ID3D12PipelineState;
                int hr = Com.Method<CreateGraphicsPipelineStateFn>(device, 10)(device, p, ref iid, out Pipeline);
                if (hr < 0 && !NoDoubles && _doubles)
                {
                    // a card without double precision in its shaders: the same detail in single precision (sharp down to tens
                    // of nanometres on a sand grain, rather than to the atoms), never a game that will not start
                    NoDoubles = true; Com.Release(ref ps); ps = Compile("PS", "ps_5_0", _doubles);
                    Marshal.WriteIntPtr(p, 24, BlobPtr(ps)); Marshal.WriteInt64(p, 32, (long)BlobSize(ps).ToUInt64());
                    hr = Com.Method<CreateGraphicsPipelineStateFn>(device, 10)(device, p, ref iid, out Pipeline);
                }
                Com.Check(hr, "CreateGraphicsPipelineState(mesh)");
            }
            finally { Marshal.FreeHGlobal(p); Com.Release(ref vs); Com.Release(ref ps); }
        }

        private static bool NoDoubles; private readonly bool _doubles;
        private static IntPtr Compile(string entry, string target, bool doubles)
        {
            byte[] src = Encoding.ASCII.GetBytes(NoDoubles || !doubles ? Hlsl.Replace("double", "float") : Hlsl);
            IntPtr code, err;
            int hr = D3DCompile(src, (UIntPtr)src.Length, "mesh", IntPtr.Zero, IntPtr.Zero, entry, target, 1u << 15, 0, out code, out err);
            if (hr < 0)
            {
                string why = err == IntPtr.Zero ? "(no details)" : Marshal.PtrToStringAnsi(BlobPtr(err), (int)BlobSize(err).ToUInt64());
                throw new InvalidOperationException("Mesh shader " + entry + ": " + why);
            }
            Com.Release(ref err);
            return code;
        }

        private static IntPtr BlobPtr(IntPtr b) { return Com.Method<BlobPtrFn>(b, 3)(b); }
        private static UIntPtr BlobSize(IntPtr b) { return Com.Method<BlobSizeFn>(b, 4)(b); }

        public void Dispose() { Com.Release(ref Pipeline); }
    }

    /// <summary>The three kinds of triangle drawing, ready to record: solid ground, glowing air, see-through clouds and water.</summary>
    internal sealed class MeshPipes : IDisposable
    {
        public readonly MeshPipeline SolidPipe, GlowPipe, ClearPipe, CoarsePipe;
        public readonly MeshDrawer Solid, Glow, Clear;
        /// <summary>Solid faces with their detail's place in single precision: a grain's face but at the finest zoom (single precision
        /// holds a grain to about a ten-millionth of its size, and costs the card a sixty-fourth of what doubles do).</summary>
        public readonly MeshDrawer Coarse;
        public MeshPipes(Gpu gpu, IntPtr rootSignature)
        {
            SolidPipe = new MeshPipeline(gpu.Device, rootSignature, 0);
            GlowPipe = new MeshPipeline(gpu.Device, rootSignature, 1);
            ClearPipe = new MeshPipeline(gpu.Device, rootSignature, 2);
            CoarsePipe = new MeshPipeline(gpu.Device, rootSignature, 0, false); Coarse = new MeshDrawer(gpu.CommandList, CoarsePipe);
            Solid = new MeshDrawer(gpu.CommandList, SolidPipe); Glow = new MeshDrawer(gpu.CommandList, GlowPipe); Clear = new MeshDrawer(gpu.CommandList, ClearPipe);
        }
        public void Dispose() { SolidPipe.Dispose(); GlowPipe.Dispose(); ClearPipe.Dispose(); CoarsePipe.Dispose(); }
    }

    /// <summary>Records solid triangle draws into the frame's command list.</summary>
    internal sealed class MeshDrawer
    {
        [StructLayout(LayoutKind.Sequential)] private struct Viewport { public float X, Y, W, H, MinZ, MaxZ; }
        [StructLayout(LayoutKind.Sequential)] private struct Rect { public int L, T, R, B; }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetPsoFn(IntPtr self, IntPtr pso);                    // 25
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetRootSigFn(IntPtr self, IntPtr rs);                 // 30
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetConstantsFn(IntPtr self, uint index, uint count, float[] data, uint offset); // 36
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetRootSrvFn(IntPtr self, uint index, ulong address); // 40
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetTopologyFn(IntPtr self, int topology);             // 20
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetViewportsFn(IntPtr self, uint count, ref Viewport vp); // 21
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetScissorsFn(IntPtr self, uint count, ref Rect r);   // 22
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void DrawInstancedFn(IntPtr self, uint verts, uint instances, uint firstVert, uint firstInst); // 12

        private readonly SetPsoFn _pso; private readonly SetRootSigFn _rs; private readonly SetConstantsFn _consts; private readonly SetRootSrvFn _srv;
        private readonly SetTopologyFn _topo; private readonly SetViewportsFn _vp; private readonly SetScissorsFn _sc; private readonly DrawInstancedFn _draw;
        private readonly IntPtr _list; private readonly MeshPipeline _pipe;
        /// <summary>The stored waveforms on the card (Waveform.Upload), bound for every mesh draw.</summary>
        public static ulong WaveAddress;

        public MeshDrawer(IntPtr commandList, MeshPipeline pipeline)
        {
            _list = commandList; _pipe = pipeline;
            _pso = Com.Method<SetPsoFn>(_list, 25); _rs = Com.Method<SetRootSigFn>(_list, 30);
            _consts = Com.Method<SetConstantsFn>(_list, 36); _srv = Com.Method<SetRootSrvFn>(_list, 40);
            _topo = Com.Method<SetTopologyFn>(_list, 20); _vp = Com.Method<SetViewportsFn>(_list, 21);
            _sc = Com.Method<SetScissorsFn>(_list, 22); _draw = Com.Method<DrawInstancedFn>(_list, 12);
        }

        /// <summary>Draws vertexCount vertices starting at firstVertex of the buffer (one stone of many, its own constants).</summary>
        public void Draw(UploadBuffer buffer, int firstVertex, int vertexCount, float[] constants, int x, int y, int w, int h)
        {
            if (!Bound(buffer, firstVertex, ref vertexCount)) return;
            var vp = new Viewport { X = x, Y = y, W = w, H = h, MinZ = 0, MaxZ = 1 };
            var r = new Rect { L = x, T = y, R = x + w, B = y + h };
            _pso(_list, _pipe.Pipeline); _rs(_list, _pipe.RootSignature);
            _consts(_list, 0, BillboardPipeline.ConstantCount, constants, 0);
            _srv(_list, 1, buffer.GpuAddress);
            if (WaveAddress != 0) _srv(_list, 2, WaveAddress);
            _topo(_list, 4);
            _vp(_list, 1, ref vp); _sc(_list, 1, ref r);
            _draw(_list, (uint)vertexCount, 1, (uint)firstVertex, 0); GpuLog.Draw(vertexCount);
        }
        // a mesh draw goes to the card only within its buffer, whole triangles only, and never without the waveform its pixels read (t1)
        private static bool Bound(UploadBuffer buffer, int firstVertex, ref int vertexCount)
        {
            if (WaveAddress == 0) { DrawBounds.Once("mesh, no waveform", "a mesh draw was refused: the waveform (t1) was not on the card yet (" + GpuLog.Pass + ")"); return false; }
            vertexCount = DrawBounds.Fit(buffer, firstVertex, vertexCount, "mesh"); vertexCount -= vertexCount % 3;
            return vertexCount > 0;
        }
        public void Draw(UploadBuffer buffer, int vertexCount, float[] constants, int x, int y, int w, int h)
        {
            if (!Bound(buffer, 0, ref vertexCount)) return;
            var vp = new Viewport { X = x, Y = y, W = w, H = h, MinZ = 0, MaxZ = 1 };
            var r = new Rect { L = x, T = y, R = x + w, B = y + h };
            _pso(_list, _pipe.Pipeline); _rs(_list, _pipe.RootSignature);
            _consts(_list, 0, BillboardPipeline.ConstantCount, constants, 0);
            _srv(_list, 1, buffer.GpuAddress);
            if (WaveAddress != 0) _srv(_list, 2, WaveAddress);                          // the waveform, for detail worked out per pixel
            _topo(_list, 4);
            _vp(_list, 1, ref vp); _sc(_list, 1, ref r);
            _draw(_list, (uint)vertexCount, 1, 0, 0); GpuLog.Draw(vertexCount);
        }
    }
}
