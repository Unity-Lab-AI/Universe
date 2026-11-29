// Universe · render · the picture in real light (S5 piece 3): every frame is drawn into a target of half-floats, so a star's glow
// and a bright nebula can be far brighter than white without clipping, and only at the end is it brought to the screen, through
// the exposure and a tone curve: exactly as drawn up to near white (the cards, the text, everything already within 0..1 looks as it
// did), and beyond it rolling off smoothly toward white instead of cutting off. A clip's frame or a picture is taken from the
// screen after this, so they see what the player sees.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Universe.Render
{
    internal sealed class HdrTarget : IDisposable
    {
        public const uint Format = 10;                       // DXGI_FORMAT_R16G16B16A16_FLOAT
        private const int StateTarget = 4, StateShaderRead = 0x80;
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
Texture2D<float4> hdr : register(t0);
cbuffer K : register(b0) { float exposure; float knee; float pad0; float pad1; };
float4 VS(uint id : SV_VertexID) : SV_Position { float2 uv = float2((id << 1) & 2, id & 2); return float4(uv * float2(2, -2) + float2(-1, 1), 0, 1); }
// exactly as drawn below the knee; past it rolling off toward white, never past it (the curve and its slope run on at the knee)
float3 Curve(float3 c) { c = max(c, 0) * exposure; float3 over = max(c - knee, 0); return min(c, knee) + (1 - knee) * (1 - exp(-over / (1 - knee))); }
float4 PS(float4 p : SV_Position) : SV_Target { float4 c = hdr.Load(int3((int2)p.xy, 0)); return float4(Curve(c.rgb), 1); }
";
        private readonly IntPtr _device; private IntPtr _tex, _rtvHeap, _srvHeap, _rs, _pso; private IntPtr _rtv, _srvCpu; private ulong _srvGpu;
        public int Width { get; private set; }
        public int Height { get; private set; }
        /// <summary>The target's render-target view, for clearing and drawing into.</summary>
        public IntPtr Rtv { get { return _rtv; } }
        public IntPtr Resource { get { return _tex; } }
        /// <summary>The exposure (1: as drawn) and the knee of the curve (below it, exactly as drawn).</summary>
        public float Exposure = 1f, Knee = 0.95f;

        public HdrTarget(IntPtr device, int width, int height)
        {
            _device = device;
            var hd = new D3D12.DescriptorHeapDesc { Type = D3D12.DESCRIPTOR_HEAP_TYPE_RTV, NumDescriptors = 1 }; Guid iid = D3D12.IID_ID3D12DescriptorHeap;
            Com.Check(Com.Method<D3D12.CreateDescriptorHeapFn>(_device, 14)(_device, ref hd, ref iid, out _rtvHeap), "CreateDescriptorHeap(hdr rtv)");
            Com.Method<D3D12.GetCpuHandleStartFn>(_rtvHeap, 9)(_rtvHeap, out _rtv);
            var sd = new D3D12.DescriptorHeapDesc { Type = 0, NumDescriptors = 1, Flags = 1 };   // CBV/SRV/UAV, seen by the shaders
            Com.Check(Com.Method<D3D12.CreateDescriptorHeapFn>(_device, 14)(_device, ref sd, ref iid, out _srvHeap), "CreateDescriptorHeap(hdr srv)");
            Com.Method<D3D12.GetCpuHandleStartFn>(_srvHeap, 9)(_srvHeap, out _srvCpu); Com.Method<GpuHandleStartFn>(_srvHeap, 10)(_srvHeap, out _srvGpu);
            RootSignature(); Pipeline();
            Resize(width, height);
        }

        /// <summary>Makes the target at this size (the screen's).</summary>
        public void Resize(int width, int height)
        {
            width = Math.Max(1, width); height = Math.Max(1, height);
            if (_tex != IntPtr.Zero && width == Width && height == Height) return;
            if (_tex != IntPtr.Zero) Com.Release(ref _tex);
            Width = width; Height = height;
            var heap = new HeapProps { Type = 1, CreateMask = 1, VisibleMask = 1 };
            var desc = new ResDesc { Dimension = 3, Width = (ulong)width, Height = (uint)height, Depth = 1, Mips = 1, Format = Format, SampleCount = 1, Layout = 0, Flags = 1 };   // 2D, a render target
            IntPtr clear = Marshal.AllocHGlobal(20);
            try
            {
                for (int i = 0; i < 20; i++) Marshal.WriteByte(clear, i, 0); Marshal.WriteInt32(clear, 0, (int)Format);
                Guid iid = D3D12.IID_ID3D12Resource;
                Com.Check(Com.Method<CreateCommittedResourceFn>(_device, 27)(_device, ref heap, 0, ref desc, StateTarget, clear, ref iid, out _tex), "CreateCommittedResource(hdr)");
            }
            finally { Marshal.FreeHGlobal(clear); }
            Com.Method<CreateViewFn>(_device, 20)(_device, _tex, IntPtr.Zero, _rtv);
            Com.Method<CreateViewFn>(_device, 18)(_device, _tex, IntPtr.Zero, _srvCpu);
        }

        private void RootSignature()
        {
            // two parameters: the target as a table of one shader resource (t0), and four constants (b0: the exposure and the knee)
            IntPtr range = Marshal.AllocHGlobal(20), parms = Marshal.AllocHGlobal(64), desc = Marshal.AllocHGlobal(40);
            try
            {
                for (int i = 0; i < 20; i++) Marshal.WriteByte(range, i, 0); for (int i = 0; i < 64; i++) Marshal.WriteByte(parms, i, 0); for (int i = 0; i < 40; i++) Marshal.WriteByte(desc, i, 0);
                Marshal.WriteInt32(range, 0, 0); Marshal.WriteInt32(range, 4, 1);            // a shader resource, one, t0, space 0, at the table's start
                Marshal.WriteInt32(parms, 0, 0); Marshal.WriteInt32(parms, 8, 1); Marshal.WriteIntPtr(parms, 16, range); Marshal.WriteInt32(parms, 24, 5);   // a table; seen by the pixel shader
                Marshal.WriteInt32(parms, 32, 1); Marshal.WriteInt32(parms, 40, 0); Marshal.WriteInt32(parms, 44, 0); Marshal.WriteInt32(parms, 48, 4); Marshal.WriteInt32(parms, 56, 5);   // four constants at b0
                Marshal.WriteInt32(desc, 0, 2); Marshal.WriteIntPtr(desc, 8, parms);
                IntPtr blob, err;
                if (D3D12SerializeRootSignature(desc, 1, out blob, out err) < 0) throw new InvalidOperationException("hdr root signature: " + Text(err));
                Guid iid = D3D12.IID_ID3D12RootSignature;
                Com.Check(Com.Method<CreateRootSignatureFn>(_device, 16)(_device, 0, BlobPtr(blob), BlobSize(blob), ref iid, out _rs), "CreateRootSignature(hdr)");
                Com.Release(ref blob);
            }
            finally { Marshal.FreeHGlobal(range); Marshal.FreeHGlobal(parms); Marshal.FreeHGlobal(desc); }
        }
        private IntPtr Compile(string entry, string target)
        {
            byte[] src = Encoding.ASCII.GetBytes(Hlsl); IntPtr code, err;
            if (D3DCompile(src, (UIntPtr)src.Length, "hdr", IntPtr.Zero, IntPtr.Zero, entry, target, 1u << 15, 0, out code, out err) < 0) throw new InvalidOperationException("hdr shader " + entry + ": " + Text(err));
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
                for (int k = 0; k < 8; k++) { Marshal.WriteInt32(p, 128 + k * 40 + 32, 4); Marshal.WriteByte(p, 128 + k * 40 + 36, 0xF); }   // no blending: the curve's result is the picture
                Marshal.WriteInt32(p, 448, -1);                                                  // sample mask
                Marshal.WriteInt32(p, 452, 3); Marshal.WriteInt32(p, 456, 1); Marshal.WriteInt32(p, 476, 1);   // solid, no culling, depth clip
                Marshal.WriteInt32(p, 572, 3); Marshal.WriteInt32(p, 576, 1);                    // triangles; one target
                Marshal.WriteInt32(p, 580, (int)D3D12.DXGI_FORMAT_R8G8B8A8_UNORM);              // the screen
                Marshal.WriteInt32(p, 616, 1);                                                   // no depth, one sample
                Guid iid = D3D12.IID_ID3D12PipelineState;
                Com.Check(Com.Method<CreateGraphicsPipelineStateFn>(_device, 10)(_device, p, ref iid, out _pso), "CreateGraphicsPipelineState(hdr)");
            }
            finally { Marshal.FreeHGlobal(p); Com.Release(ref vs); Com.Release(ref ps); }
        }

        /// <summary>Brings the target to the screen through the exposure and the curve, into <paramref name="screenRtv"/>; the target is left
        /// ready to be drawn into again.</summary>
        public void ToScreen(IntPtr list, IntPtr screenRtv, D3D12.ResourceBarrierFn barrier, D3D12.OMSetRenderTargetsFn setRT)
        {
            var b = new D3D12.TransitionBarrier { Resource = _tex, Subresource = 0xFFFFFFFF, StateBefore = StateTarget, StateAfter = StateShaderRead }; barrier(list, 1, ref b);
            Com.Method<SetTargetNoDepthFn>(list, 46)(list, 1, ref screenRtv, 0, IntPtr.Zero);
            Com.Method<SetHeapsFn>(list, 28)(list, 1, new[] { _srvHeap });
            Com.Method<SetRootSigFn>(list, 30)(list, _rs);
            Com.Method<SetPsoFn>(list, 25)(list, _pso);
            Com.Method<SetTableFn>(list, 32)(list, 0, _srvGpu);
            Com.Method<SetConstantsFn>(list, 36)(list, 1, 4, new[] { Exposure, Knee, 0f, 0f }, 0);
            Com.Method<SetTopologyFn>(list, 20)(list, 4);
            var vp = new Viewport { W = Width, H = Height, MaxZ = 1 }; var r = new Rect { R = Width, B = Height };
            Com.Method<SetViewportsFn>(list, 21)(list, 1, ref vp); Com.Method<SetScissorsFn>(list, 22)(list, 1, ref r);
            Com.Method<DrawFn>(list, 12)(list, 3, 1, 0, 0);
            b = new D3D12.TransitionBarrier { Resource = _tex, Subresource = 0xFFFFFFFF, StateBefore = StateShaderRead, StateAfter = StateTarget }; barrier(list, 1, ref b);
        }

        private static IntPtr BlobPtr(IntPtr b) { return Com.Method<BlobPtrFn>(b, 3)(b); }
        private static UIntPtr BlobSize(IntPtr b) { return Com.Method<BlobSizeFn>(b, 4)(b); }
        private static string Text(IntPtr b) { if (b == IntPtr.Zero) return "(no details)"; string s = Marshal.PtrToStringAnsi(BlobPtr(b), (int)BlobSize(b).ToUInt64()); Com.Release(ref b); return s; }
        public void Dispose() { Com.Release(ref _tex); Com.Release(ref _pso); Com.Release(ref _rs); Com.Release(ref _srvHeap); Com.Release(ref _rtvHeap); }
    }
}
