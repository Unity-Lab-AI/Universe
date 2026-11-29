// Universe · render · the picture in real light (S5 pieces 3 and 4): every frame is drawn into a target of half-floats, so a star's
// glow and a bright nebula can be far brighter than white without clipping, and only at the end is it brought to the screen. On the
// way, what is brighter than white glows past its edges as it does in an eye or a lens (bloom): the light above white is taken out,
// halved again and again to a thirty-second of the screen, each step spread a little, then added back up the chain, so a small
// bright source gets a soft halo and a very bright one a wide one, by its real brightness. Then the exposure and a tone curve:
// exactly as drawn up to near white (the cards, the text, everything already within 0..1 looks as it did, and never glows), and
// beyond it rolling off smoothly toward white instead of cutting off. A clip's frame or a picture is taken from the screen after
// this, so they see what the player sees.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Universe.Render
{
    internal sealed class HdrTarget : IDisposable
    {
        public const uint Format = 10;                       // DXGI_FORMAT_R16G16B16A16_FLOAT
        private const int StateTarget = 4, StateShaderRead = 0x80;
        /// <summary>How many times the bright light is halved for the glow (a half of the screen down to a thirty-second).</summary>
        public const int Levels = 5;
        [DllImport("d3d12.dll")] private static extern int D3D12SerializeRootSignature(IntPtr desc, int version, out IntPtr blob, out IntPtr errors);
        [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
        private static extern int D3DCompile(byte[] src, UIntPtr size, string name, IntPtr defines, IntPtr include, string entry, string target, uint flags1, uint flags2, out IntPtr code, out IntPtr errors);
        [StructLayout(LayoutKind.Sequential)] private struct HeapProps { public int Type, CpuPage, Pool; public uint CreateMask, VisibleMask; }
        [StructLayout(LayoutKind.Explicit, Size = 56)]
        private struct ResDesc
        {
            [FieldOffset(0)] public int Dimension; [FieldOffset(8)] public ulong Alignment; [FieldOffset(16)] public ulong Width;
            [FieldOffset(24)] public uint Height; [FieldOffset(28)] public ushort Depth; [FieldOffset(30)] public ushort Mips;
            [FieldOffset(32)] public uint Format; [FieldOffset(36)] public uint SampleCount; [FieldOffset(40)] public uint SampleQuality;
            [FieldOffset(44)] public int Layout; [FieldOffset(48)] public int Flags;
        }
        [StructLayout(LayoutKind.Sequential)] private struct Viewport { public float X, Y, W, H, MinZ, MaxZ; }
        [StructLayout(LayoutKind.Sequential)] private struct Rect { public int L, T, R, B; }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateCommittedResourceFn(IntPtr self, ref HeapProps heap, int heapFlags, ref ResDesc desc, int state, IntPtr clear, ref Guid iid, out IntPtr res);   // device 27
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void CreateViewFn(IntPtr self, IntPtr res, IntPtr desc, IntPtr handle);   // device 18 (SRV), 20 (RTV)
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateRootSignatureFn(IntPtr self, uint mask, IntPtr blob, UIntPtr size, ref Guid iid, out IntPtr rs);   // device 16
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateGraphicsPipelineStateFn(IntPtr self, IntPtr desc, ref Guid iid, out IntPtr pso);   // device 10
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void GpuHandleStartFn(IntPtr self, out ulong handle);   // heap 10
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetHeapsFn(IntPtr self, uint n, IntPtr[] heaps);   // list 28
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetRootSigFn(IntPtr self, IntPtr rs);   // list 30
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetTableFn(IntPtr self, uint index, ulong handle);   // list 32
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetConstantsFn(IntPtr self, uint index, uint count, float[] data, uint offset);   // list 36
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetPsoFn(IntPtr self, IntPtr pso);   // list 25
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetTopologyFn(IntPtr self, int t);   // list 20
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetViewportsFn(IntPtr self, uint n, ref Viewport v);   // list 21
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetScissorsFn(IntPtr self, uint n, ref Rect r);   // list 22
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void SetTargetNoDepthFn(IntPtr self, uint n, ref IntPtr rtv, int single, IntPtr dsv);   // list 46, with no depth (a null pointer, not a zero handle)
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void DrawFn(IntPtr self, uint verts, uint inst, uint v0, uint i0);   // list 12
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate IntPtr BlobPtrFn(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate UIntPtr BlobSizeFn(IntPtr self);

        private const string Hlsl = @"
Texture2D<float4> src : register(t0);
Texture2D<float4> glow : register(t1);
SamplerState lin : register(s0);
cbuffer K : register(b0) { float2 texel; float threshold; float strength; float exposure; float knee; float spread; float pad; };
struct VO { float4 pos : SV_Position; float2 uv : TEXCOORD0; };
VO VS(uint id : SV_VertexID) { VO o; float2 uv = float2((id << 1) & 2, id & 2); o.pos = float4(uv * float2(2, -2) + float2(-1, 1), 0, 1); o.uv = uv; return o; }
// the light above white (a soft knee, so the glow fades in rather than starting at an edge)
float3 Bright(float3 c) { float l = max(c.r, max(c.g, c.b)); float soft = clamp(l - threshold + 0.5, 0, 1); soft = soft * soft * 0.5; float over = max(soft, l - threshold); return c * (over / max(l, 1e-4)); }
// halved: four bilinear taps at the corners of a 4 x 4 block (each the mean of four texels), so nothing between them is lost
float4 PSDownFirst(VO i) : SV_Target { float2 d = texel; float3 c = src.Sample(lin, i.uv + float2(-d.x, -d.y)).rgb + src.Sample(lin, i.uv + float2(d.x, -d.y)).rgb + src.Sample(lin, i.uv + float2(-d.x, d.y)).rgb + src.Sample(lin, i.uv + float2(d.x, d.y)).rgb; return float4(Bright(c * 0.25), 1); }
float4 PSDown(VO i) : SV_Target { float2 d = texel; float3 c = src.Sample(lin, i.uv + float2(-d.x, -d.y)).rgb + src.Sample(lin, i.uv + float2(d.x, -d.y)).rgb + src.Sample(lin, i.uv + float2(-d.x, d.y)).rgb + src.Sample(lin, i.uv + float2(d.x, d.y)).rgb; return float4(c * 0.25, 1); }
// spread up a level: a tent of nine taps, added into the larger level (its blend adds)
float4 PSUp(VO i) : SV_Target
{
    float2 d = texel * spread; float3 c = src.Sample(lin, i.uv).rgb * 4;
    c += (src.Sample(lin, i.uv + float2(-d.x, 0)).rgb + src.Sample(lin, i.uv + float2(d.x, 0)).rgb + src.Sample(lin, i.uv + float2(0, -d.y)).rgb + src.Sample(lin, i.uv + float2(0, d.y)).rgb) * 2;
    c += src.Sample(lin, i.uv + float2(-d.x, -d.y)).rgb + src.Sample(lin, i.uv + float2(d.x, -d.y)).rgb + src.Sample(lin, i.uv + float2(-d.x, d.y)).rgb + src.Sample(lin, i.uv + float2(d.x, d.y)).rgb;
    return float4(c / 16, 1);
}
// a streak along one direction (the starburst's spikes: light spread from a bright point along the lens's edges): four taps a step
// apart, each fainter by its distance; done three times, each step four times the last, it reaches far. (dir: threshold, strength;
// step: spread; fade: pad.)
float4 PSStreak(VO i) : SV_Target
{
    float2 dir = float2(threshold, strength) * texel * spread; float3 c = 0;
    [unroll] for (int k = 0; k < 4; k++) c += src.Sample(lin, i.uv + dir * k).rgb * pow(pad, spread * k);
    return float4(c * 0.25, 1);
}
float4 PSCopy(VO i) : SV_Target { return float4(src.Sample(lin, i.uv).rgb * strength, 1); }
// exactly as drawn below the knee; past it rolling off toward white, never past it (the curve and its slope run on at the knee)
float3 Curve(float3 c) { c = max(c, 0) * exposure; float3 over = max(c - knee, 0); return min(c, knee) + (1 - knee) * (1 - exp(-over / (1 - knee))); }
float4 PSTone(VO i) : SV_Target { float3 c = src.Load(int3((int2)i.pos.xy, 0)).rgb + glow.Sample(lin, i.uv).rgb * strength; return float4(Curve(c), 1); }
";
        private readonly IntPtr _device; private IntPtr _rtvHeap, _srvHeap, _rs, _psoTone, _psoDownFirst, _psoDown, _psoUp, _psoStreak, _psoCopyAdd, _psoCopy;
        private IntPtr _rtvStart, _srvCpuStart; private ulong _srvGpuStart; private uint _rtvStep, _srvStep;
        private const int StreakA = Levels + 1, StreakB = Levels + 2, Spikes = Levels + 3, Count = Levels + 4;
        private readonly IntPtr[] _tex = new IntPtr[Count];                       // 0: the picture; 1..Levels: the glow's halvings; then the starburst's
        private readonly int[] _w = new int[Count], _h = new int[Count];
        public int Width { get { return _w[0]; } }
        public int Height { get { return _h[0]; } }
        /// <summary>The picture's render-target view, for clearing and drawing into.</summary>
        public IntPtr Rtv { get { return _rtvStart; } }
        public IntPtr Resource { get { return _tex[0]; } }
        /// <summary>The exposure (1: as drawn), the knee of the curve (below it, exactly as drawn), how much of the glow is added, how far
        /// above white light must be to glow, and how far each step spreads it.</summary>
        public float Exposure = 1f, Knee = 0.95f, GlowStrength = 0.35f, GlowThreshold = 1f, GlowSpread = 1f;
        /// <summary>How strong the starburst's spikes are against the glow, and how fast they fade along their length (each texel).</summary>
        public float SpikeStrength = 0.6f, SpikeFade = 0.93f;

        public HdrTarget(IntPtr device, int width, int height)
        {
            _device = device; int n = Count;
            var hd = new D3D12.DescriptorHeapDesc { Type = D3D12.DESCRIPTOR_HEAP_TYPE_RTV, NumDescriptors = (uint)n }; Guid iid = D3D12.IID_ID3D12DescriptorHeap;
            Com.Check(Com.Method<D3D12.CreateDescriptorHeapFn>(_device, 14)(_device, ref hd, ref iid, out _rtvHeap), "CreateDescriptorHeap(hdr rtv)");
            Com.Method<D3D12.GetCpuHandleStartFn>(_rtvHeap, 9)(_rtvHeap, out _rtvStart);
            var sd = new D3D12.DescriptorHeapDesc { Type = 0, NumDescriptors = (uint)n, Flags = 1 };   // CBV/SRV/UAV, seen by the shaders
            Com.Check(Com.Method<D3D12.CreateDescriptorHeapFn>(_device, 14)(_device, ref sd, ref iid, out _srvHeap), "CreateDescriptorHeap(hdr srv)");
            Com.Method<D3D12.GetCpuHandleStartFn>(_srvHeap, 9)(_srvHeap, out _srvCpuStart); Com.Method<GpuHandleStartFn>(_srvHeap, 10)(_srvHeap, out _srvGpuStart);
            _rtvStep = Com.Method<D3D12.GetDescriptorHandleIncrementSizeFn>(_device, 15)(_device, D3D12.DESCRIPTOR_HEAP_TYPE_RTV);
            _srvStep = Com.Method<D3D12.GetDescriptorHandleIncrementSizeFn>(_device, 15)(_device, 0);
            RootSignature();
            _psoTone = Pipeline("PSTone", false, (int)D3D12.DXGI_FORMAT_R8G8B8A8_UNORM); _psoDownFirst = Pipeline("PSDownFirst", false, (int)Format);
            _psoDown = Pipeline("PSDown", false, (int)Format); _psoUp = Pipeline("PSUp", true, (int)Format);
            _psoStreak = Pipeline("PSStreak", false, (int)Format); _psoCopyAdd = Pipeline("PSCopy", true, (int)Format); _psoCopy = Pipeline("PSCopy", false, (int)Format);
            Resize(width, height);
        }
        private IntPtr RtvAt(int i) { return new IntPtr(_rtvStart.ToInt64() + i * _rtvStep); }
        private IntPtr SrvCpuAt(int i) { return new IntPtr(_srvCpuStart.ToInt64() + i * _srvStep); }
        private ulong SrvGpuAt(int i) { return _srvGpuStart + (ulong)(i * _srvStep); }

        /// <summary>Makes the picture and its glow's halvings at this size (the screen's).</summary>
        public void Resize(int width, int height)
        {
            width = Math.Max(1, width); height = Math.Max(1, height);
            if (_tex[0] != IntPtr.Zero && width == _w[0] && height == _h[0]) return;
            for (int i = 0; i < Count; i++)
            {
                if (_tex[i] != IntPtr.Zero) Com.Release(ref _tex[i]);
                int sh = i <= Levels ? i : 2;                                              // (the starburst's at a quarter of the screen)
                _w[i] = Math.Max(1, width >> sh); _h[i] = Math.Max(1, height >> sh);
                _tex[i] = Make(_w[i], _h[i], i == 0 ? StateTarget : StateShaderRead);
                Com.Method<CreateViewFn>(_device, 20)(_device, _tex[i], IntPtr.Zero, RtvAt(i));
                Com.Method<CreateViewFn>(_device, 18)(_device, _tex[i], IntPtr.Zero, SrvCpuAt(i));
            }
        }
        private IntPtr Make(int w, int h, int state)
        {
            var heap = new HeapProps { Type = 1, CreateMask = 1, VisibleMask = 1 };
            var desc = new ResDesc { Dimension = 3, Width = (ulong)w, Height = (uint)h, Depth = 1, Mips = 1, Format = Format, SampleCount = 1, Layout = 0, Flags = 1 };   // 2D, a render target
            IntPtr clear = Marshal.AllocHGlobal(20), t;
            try
            {
                for (int i = 0; i < 20; i++) Marshal.WriteByte(clear, i, 0); Marshal.WriteInt32(clear, 0, (int)Format);
                Guid iid = D3D12.IID_ID3D12Resource;
                Com.Check(Com.Method<CreateCommittedResourceFn>(_device, 27)(_device, ref heap, 0, ref desc, state, clear, ref iid, out t), "CreateCommittedResource(hdr)");
            }
            finally { Marshal.FreeHGlobal(clear); }
            return t;
        }

        private void RootSignature()
        {
            // three parameters, all for the pixel shader: a table of one resource (t0), eight constants (b0), a table of one (t1); one
            // linear sampler that clamps at the edges (s0)
            IntPtr r0 = Marshal.AllocHGlobal(20), r1 = Marshal.AllocHGlobal(20), parms = Marshal.AllocHGlobal(96), samp = Marshal.AllocHGlobal(52), desc = Marshal.AllocHGlobal(40);
            try
            {
                foreach (var kv in new[] { new { P = r0, N = 20 }, new { P = r1, N = 20 }, new { P = parms, N = 96 }, new { P = samp, N = 52 }, new { P = desc, N = 40 } }) for (int i = 0; i < kv.N; i++) Marshal.WriteByte(kv.P, i, 0);
                Marshal.WriteInt32(r0, 0, 0); Marshal.WriteInt32(r0, 4, 1); Marshal.WriteInt32(r0, 8, 0);   // a shader resource, one, t0
                Marshal.WriteInt32(r1, 0, 0); Marshal.WriteInt32(r1, 4, 1); Marshal.WriteInt32(r1, 8, 1);   // the same at t1
                Marshal.WriteInt32(parms, 0, 0); Marshal.WriteInt32(parms, 8, 1); Marshal.WriteIntPtr(parms, 16, r0); Marshal.WriteInt32(parms, 24, 5);
                Marshal.WriteInt32(parms, 32, 1); Marshal.WriteInt32(parms, 40, 0); Marshal.WriteInt32(parms, 44, 0); Marshal.WriteInt32(parms, 48, 8); Marshal.WriteInt32(parms, 56, 5);
                Marshal.WriteInt32(parms, 64, 0); Marshal.WriteInt32(parms, 72, 1); Marshal.WriteIntPtr(parms, 80, r1); Marshal.WriteInt32(parms, 88, 5);
                Marshal.WriteInt32(samp, 0, 0x15); Marshal.WriteInt32(samp, 4, 3); Marshal.WriteInt32(samp, 8, 3); Marshal.WriteInt32(samp, 12, 3);   // linear, clamped
                Marshal.WriteInt32(samp, 20, 1); Marshal.WriteInt32(samp, 24, 8);                // (anisotropy 1; never compared)
                Marshal.WriteInt32(samp, 36, BitConverter.ToInt32(BitConverter.GetBytes(3.4e38f), 0));   // every mip
                Marshal.WriteInt32(samp, 40, 0); Marshal.WriteInt32(samp, 48, 5);                // s0, for the pixel shader
                Marshal.WriteInt32(desc, 0, 3); Marshal.WriteIntPtr(desc, 8, parms); Marshal.WriteInt32(desc, 16, 1); Marshal.WriteIntPtr(desc, 24, samp);
                IntPtr blob, err;
                if (D3D12SerializeRootSignature(desc, 1, out blob, out err) < 0) throw new InvalidOperationException("hdr root signature: " + Text(err));
                Guid iid = D3D12.IID_ID3D12RootSignature;
                Com.Check(Com.Method<CreateRootSignatureFn>(_device, 16)(_device, 0, BlobPtr(blob), BlobSize(blob), ref iid, out _rs), "CreateRootSignature(hdr)");
                Com.Release(ref blob);
            }
            finally { Marshal.FreeHGlobal(r0); Marshal.FreeHGlobal(r1); Marshal.FreeHGlobal(parms); Marshal.FreeHGlobal(samp); Marshal.FreeHGlobal(desc); }
        }
        private IntPtr Compile(string entry, string target)
        {
            byte[] src = Encoding.ASCII.GetBytes(Hlsl); IntPtr code, err;
            if (D3DCompile(src, (UIntPtr)src.Length, "hdr", IntPtr.Zero, IntPtr.Zero, entry, target, 1u << 15, 0, out code, out err) < 0) throw new InvalidOperationException("hdr shader " + entry + ": " + Text(err));
            Com.Release(ref err); return code;
        }
        private IntPtr Pipeline(string psEntry, bool add, int format)
        {
            IntPtr vs = Compile("VS", "vs_5_0"), ps = Compile(psEntry, "ps_5_0"), p = Marshal.AllocHGlobal(656), pso;
            try
            {
                for (int i = 0; i < 656; i++) Marshal.WriteByte(p, i, 0);
                Marshal.WriteIntPtr(p, 0, _rs);
                Marshal.WriteIntPtr(p, 8, BlobPtr(vs)); Marshal.WriteInt64(p, 16, (long)BlobSize(vs).ToUInt64());
                Marshal.WriteIntPtr(p, 24, BlobPtr(ps)); Marshal.WriteInt64(p, 32, (long)BlobSize(ps).ToUInt64());
                if (add) { int rt = 128; Marshal.WriteInt32(p, rt, 1); Marshal.WriteInt32(p, rt + 8, 2); Marshal.WriteInt32(p, rt + 12, 2); Marshal.WriteInt32(p, rt + 16, 1); Marshal.WriteInt32(p, rt + 20, 2); Marshal.WriteInt32(p, rt + 24, 2); Marshal.WriteInt32(p, rt + 28, 1); }   // (added in)
                for (int k = 0; k < 8; k++) { Marshal.WriteInt32(p, 128 + k * 40 + 32, 4); Marshal.WriteByte(p, 128 + k * 40 + 36, 0xF); }
                Marshal.WriteInt32(p, 448, -1);                                                  // sample mask
                Marshal.WriteInt32(p, 452, 3); Marshal.WriteInt32(p, 456, 1); Marshal.WriteInt32(p, 476, 1);   // solid, no culling, depth clip
                Marshal.WriteInt32(p, 572, 3); Marshal.WriteInt32(p, 576, 1);                    // triangles; one target
                Marshal.WriteInt32(p, 580, format);
                Marshal.WriteInt32(p, 616, 1);                                                   // no depth, one sample
                Guid iid = D3D12.IID_ID3D12PipelineState;
                Com.Check(Com.Method<CreateGraphicsPipelineStateFn>(_device, 10)(_device, p, ref iid, out pso), "CreateGraphicsPipelineState(hdr " + psEntry + ")");
            }
            finally { Marshal.FreeHGlobal(p); Com.Release(ref vs); Com.Release(ref ps); }
            return pso;
        }

        private void Turn(IntPtr list, D3D12.ResourceBarrierFn barrier, int i, int from, int to) { var b = new D3D12.TransitionBarrier { Resource = _tex[i], Subresource = 0xFFFFFFFF, StateBefore = from, StateAfter = to }; barrier(list, 1, ref b); }
        private void Pass(IntPtr list, IntPtr pso, IntPtr target, int w, int h, int from, int also, float[] k)
        {
            Com.Method<SetTargetNoDepthFn>(list, 46)(list, 1, ref target, 0, IntPtr.Zero);
            Com.Method<SetPsoFn>(list, 25)(list, pso);
            Com.Method<SetTableFn>(list, 32)(list, 0, SrvGpuAt(from)); Com.Method<SetTableFn>(list, 32)(list, 2, SrvGpuAt(also));
            Com.Method<SetConstantsFn>(list, 36)(list, 1, 8, k, 0);
            var vp = new Viewport { W = w, H = h, MaxZ = 1 }; var r = new Rect { R = w, B = h };
            Com.Method<SetViewportsFn>(list, 21)(list, 1, ref vp); Com.Method<SetScissorsFn>(list, 22)(list, 1, ref r);
            Com.Method<DrawFn>(list, 12)(list, 3, 1, 0, 0);
        }

        /// <summary>Brings the picture to the screen into <paramref name="screenRtv"/>: its glow made and added, then the exposure and the
        /// curve. The picture is left ready to be drawn into again.</summary>
        public void ToScreen(IntPtr list, IntPtr screenRtv, D3D12.ResourceBarrierFn barrier)
        {
            Turn(list, barrier, 0, StateTarget, StateShaderRead);
            Com.Method<SetHeapsFn>(list, 28)(list, 1, new[] { _srvHeap });
            Com.Method<SetRootSigFn>(list, 30)(list, _rs);
            Com.Method<SetTopologyFn>(list, 20)(list, 4);
            // down: the light above white, halved again and again
            for (int i = 1; i <= Levels; i++)
            {
                Turn(list, barrier, i, StateShaderRead, StateTarget);
                var k = new[] { 1f / _w[i - 1], 1f / _h[i - 1], GlowThreshold, 0, 0, 0, 0, 0 };
                Pass(list, i == 1 ? _psoDownFirst : _psoDown, RtvAt(i), _w[i], _h[i], i - 1, i - 1, k);
                Turn(list, barrier, i, StateTarget, StateShaderRead);
            }
            // the starburst: three directions sixty degrees apart (six spikes), each streaked three times further, summed
            for (int d = 0; d < 3; d++)
            {
                double a = d * Math.PI / 3; float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a); int from = 1;
                for (int pass = 0; pass < 3; pass++)
                {
                    int to = pass % 2 == 0 ? StreakA : StreakB; float stepT = pass == 0 ? 1f : pass == 1 ? 4f : 16f;
                    Turn(list, barrier, to, StateShaderRead, StateTarget);
                    Pass(list, _psoStreak, RtvAt(to), _w[to], _h[to], from, from, new[] { 1f / _w[to], 1f / _h[to], dx, dy, 0, 0, stepT, SpikeFade });
                    Turn(list, barrier, to, StateTarget, StateShaderRead); from = to;
                }
                Turn(list, barrier, Spikes, StateShaderRead, StateTarget);
                Pass(list, d == 0 ? _psoCopy : _psoCopyAdd, RtvAt(Spikes), _w[Spikes], _h[Spikes], from, from, new[] { 0f, 0, 0, 1, 0, 0, 0, 0 });   // (the first one sets the sum, the others add)
                Turn(list, barrier, Spikes, StateTarget, StateShaderRead);
            }
            // up: each spread and added into the larger one, back to the first halving
            for (int i = Levels; i >= 2; i--)
            {
                Turn(list, barrier, i - 1, StateShaderRead, StateTarget);
                var k = new[] { 1f / _w[i], 1f / _h[i], 0, 0, 0, 0, GlowSpread, 0 };
                Pass(list, _psoUp, RtvAt(i - 1), _w[i - 1], _h[i - 1], i, i, k);
                Turn(list, barrier, i - 1, StateTarget, StateShaderRead);
            }
            // the spikes added into the glow after it is spread (so they stay sharp), at their strength against it
            Turn(list, barrier, 1, StateShaderRead, StateTarget);
            Pass(list, _psoCopyAdd, RtvAt(1), _w[1], _h[1], Spikes, Spikes, new[] { 0f, 0, 0, SpikeStrength, 0, 0, 0, 0 });
            Turn(list, barrier, 1, StateTarget, StateShaderRead);
            // the picture and its glow to the screen, through the exposure and the curve
            var t = new[] { 1f / _w[0], 1f / _h[0], 0, GlowStrength, Exposure, Knee, 0, 0 };
            Pass(list, _psoTone, screenRtv, _w[0], _h[0], 0, 1, t);
            Turn(list, barrier, 0, StateShaderRead, StateTarget);
        }

        private static IntPtr BlobPtr(IntPtr b) { return Com.Method<BlobPtrFn>(b, 3)(b); }
        private static UIntPtr BlobSize(IntPtr b) { return Com.Method<BlobSizeFn>(b, 4)(b); }
        private static string Text(IntPtr b) { if (b == IntPtr.Zero) return "(no details)"; string s = Marshal.PtrToStringAnsi(BlobPtr(b), (int)BlobSize(b).ToUInt64()); Com.Release(ref b); return s; }
        public void Dispose()
        {
            for (int i = 0; i < Count; i++) Com.Release(ref _tex[i]);
            foreach (var x in new[] { _psoTone, _psoDownFirst, _psoDown, _psoUp, _psoStreak, _psoCopyAdd, _psoCopy, _rs, _srvHeap, _rtvHeap }) { var y = x; Com.Release(ref y); }
        }
    }
}
