// Universe · render · the Direct3D 12 device, swap chain and frame loop.
// Display safety: always windowed, Alt+Enter blocked, vsync on, every GPU wait has a timeout.
using System;
using System.Runtime.InteropServices;

namespace Universe.Render
{
    /// <summary>A clip worked out on the card inside each frame (src/render/CardClip.cs, through the .cdf97w writer).</summary>
    internal interface ICardRecorder
    {
        bool WantsFrame();
        void Record(IntPtr list, IntPtr backBuffer, int width, int height);
        void Collect();
    }

    internal sealed class Gpu : IDisposable
    {
        private const int FrameCount = 2;
        private const uint GpuWaitMs = 2000; // never wait forever on the GPU

        private IntPtr _factory, _device, _queue, _swapChain, _rtvHeap, _allocator, _list, _fence, _fenceEvent;
        private IntPtr _dsvHeap, _depth, _dsv;   // depth: near things hide what is behind them
        private HdrTarget _hdr;                  // the picture in real light, brought to the screen at the frame's end (src/render/HdrTarget.cs)
        /// <summary>The picture's exposure and tone curve.</summary>
        public HdrTarget Hdr { get { return _hdr; } }
        private D3D12.ClearDepthStencilViewFn _clearDepth;
        private readonly IntPtr[] _backBuffers = new IntPtr[FrameCount];
        private uint _rtvStep; private IntPtr _rtvStart;
        private ulong _fenceValue;
        private uint _frameIndex;
        public int Width { get; private set; }
        public int Height { get; private set; }
        public IntPtr Device { get { return _device; } }
        public IntPtr CommandList { get { return _list; } }

        /// <summary>Set to a file path to save the next finished frame as a picture (.bmp). Only the game's own picture is saved.</summary>
        public string CaptureNext;
        /// <summary>Set to copy the next finished frame into <see cref="Grabbed"/> (RGB bytes, top row first), for clips.</summary>
        public bool GrabNext; public byte[] Grabbed;
        /// <summary>Every how many pixels the grab keeps one (2: half each way, for filming a big screen without slowing it); and the size of what was grabbed.</summary>
        public int GrabDown = 1; public int GrabW, GrabH;
        private IntPtr _grabRB; private long _grabRBBytes;   // (one copy-back buffer, kept: never a new one every frame)

        // per-frame calls, looked up once
        private D3D12.PresentFn _present; private D3D12.GetCurrentBackBufferIndexFn _getIndex;
        private D3D12.AllocatorResetFn _allocReset; private D3D12.ListResetFn _listReset; private D3D12.CloseFn _close;
        private D3D12.ResourceBarrierFn _barrier; private D3D12.OMSetRenderTargetsFn _setRT; private D3D12.ClearRenderTargetViewFn _clear;
        private D3D12.ExecuteCommandListsFn _execute; private D3D12.SignalFn _signal;
        private D3D12.GetCompletedValueFn _completed; private D3D12.SetEventOnCompletionFn _onCompletion;

        [DllImport("kernel32.dll")] private static extern IntPtr CreateEvent(IntPtr attrs, bool manualReset, bool initialState, string name);
        [DllImport("kernel32.dll")] private static extern uint WaitForSingleObject(IntPtr handle, uint ms);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

        public Gpu(IntPtr hwnd, int width, int height)
        {
            Width = Math.Max(1, width); Height = Math.Max(1, height);
            Guid iid = D3D12.IID_IDXGIFactory2;
            Com.Check(D3D12.CreateDXGIFactory2(0, ref iid, out _factory), "CreateDXGIFactory2");
            iid = D3D12.IID_ID3D12Device;
            // the strongest graphics card in this computer: the one with the most video memory of its own (software ones skipped),
            // so a laptop with two GPUs uses its real one; if none will do, Windows's own choice
            IntPtr best = PickAdapter();
            GpuLog.Enable();                                                             // (Windows' record of what the card does, for the crash log if it is lost)
            if (best == IntPtr.Zero || D3D12.D3D12CreateDevice(best, D3D12.D3D_FEATURE_LEVEL_11_0, ref iid, out _device) < 0)
                Com.Check(D3D12.D3D12CreateDevice(IntPtr.Zero, D3D12.D3D_FEATURE_LEVEL_11_0, ref iid, out _device), "D3D12CreateDevice");
            _adapter = best;                                                              // (kept: its memory counts are asked for the stats on screen)
            DeviceForLog = _device;

            var qd = new D3D12.CommandQueueDesc { Type = D3D12.COMMAND_LIST_TYPE_DIRECT };
            iid = D3D12.IID_ID3D12CommandQueue;
            Com.Check(Com.Method<D3D12.CreateCommandQueueFn>(_device, 8)(_device, ref qd, ref iid, out _queue), "CreateCommandQueue");

            var sd = new D3D12.SwapChainDesc1
            {
                Width = (uint)Width, Height = (uint)Height, Format = D3D12.DXGI_FORMAT_R8G8B8A8_UNORM,
                SampleCount = 1, BufferUsage = D3D12.DXGI_USAGE_RENDER_TARGET_OUTPUT, BufferCount = FrameCount,
                SwapEffect = D3D12.DXGI_SWAP_EFFECT_FLIP_DISCARD
            };
            IntPtr sc1;
            // fullscreen description is null: windowed only, never exclusive fullscreen
            Com.Check(Com.Method<D3D12.CreateSwapChainForHwndFn>(_factory, 15)(_factory, _queue, hwnd, ref sd, IntPtr.Zero, IntPtr.Zero, out sc1), "CreateSwapChainForHwnd");
            _swapChain = Com.Query(sc1, D3D12.IID_IDXGISwapChain3, "IDXGISwapChain3");
            Com.Release(ref sc1);
            Com.Method<D3D12.MakeWindowAssociationFn>(_factory, 8)(_factory, hwnd, D3D12.DXGI_MWA_NO_ALT_ENTER);

            var hd = new D3D12.DescriptorHeapDesc { Type = D3D12.DESCRIPTOR_HEAP_TYPE_RTV, NumDescriptors = FrameCount };
            iid = D3D12.IID_ID3D12DescriptorHeap;
            Com.Check(Com.Method<D3D12.CreateDescriptorHeapFn>(_device, 14)(_device, ref hd, ref iid, out _rtvHeap), "CreateDescriptorHeap");
            _rtvStep = Com.Method<D3D12.GetDescriptorHandleIncrementSizeFn>(_device, 15)(_device, D3D12.DESCRIPTOR_HEAP_TYPE_RTV);
            Com.Method<D3D12.GetCpuHandleStartFn>(_rtvHeap, 9)(_rtvHeap, out _rtvStart);
            CreateTargets();
            var dd = new D3D12.DescriptorHeapDesc { Type = D3D12.DESCRIPTOR_HEAP_TYPE_DSV, NumDescriptors = 1 };
            iid = D3D12.IID_ID3D12DescriptorHeap;
            Com.Check(Com.Method<D3D12.CreateDescriptorHeapFn>(_device, 14)(_device, ref dd, ref iid, out _dsvHeap), "CreateDescriptorHeap(depth)");
            Com.Method<D3D12.GetCpuHandleStartFn>(_dsvHeap, 9)(_dsvHeap, out _dsv);
            CreateDepth();
            _hdr = new HdrTarget(_device, Width, Height);

            iid = D3D12.IID_ID3D12CommandAllocator;
            Com.Check(Com.Method<D3D12.CreateCommandAllocatorFn>(_device, 9)(_device, D3D12.COMMAND_LIST_TYPE_DIRECT, ref iid, out _allocator), "CreateCommandAllocator");
            iid = D3D12.IID_ID3D12GraphicsCommandList;
            Com.Check(Com.Method<D3D12.CreateCommandListFn>(_device, 12)(_device, 0, D3D12.COMMAND_LIST_TYPE_DIRECT, _allocator, IntPtr.Zero, ref iid, out _list), "CreateCommandList");
            iid = D3D12.IID_ID3D12Fence;
            Com.Check(Com.Method<D3D12.CreateFenceFn>(_device, 36)(_device, 0, 0, ref iid, out _fence), "CreateFence");
            _fenceEvent = CreateEvent(IntPtr.Zero, false, false, null);

            _present = Com.Method<D3D12.PresentFn>(_swapChain, 8);
            _getIndex = Com.Method<D3D12.GetCurrentBackBufferIndexFn>(_swapChain, 36);
            _allocReset = Com.Method<D3D12.AllocatorResetFn>(_allocator, 8);
            _close = Com.Method<D3D12.CloseFn>(_list, 9);
            _listReset = Com.Method<D3D12.ListResetFn>(_list, 10);
            _barrier = Com.Method<D3D12.ResourceBarrierFn>(_list, 26);
            _setRT = Com.Method<D3D12.OMSetRenderTargetsFn>(_list, 46);
            _clear = Com.Method<D3D12.ClearRenderTargetViewFn>(_list, 48);
            _clearDepth = Com.Method<D3D12.ClearDepthStencilViewFn>(_list, 47);
            _execute = Com.Method<D3D12.ExecuteCommandListsFn>(_queue, 10);
            _signal = Com.Method<D3D12.SignalFn>(_queue, 14);
            _completed = Com.Method<D3D12.GetCompletedValueFn>(_fence, 8);
            _onCompletion = Com.Method<D3D12.SetEventOnCompletionFn>(_fence, 9);

            _close(_list); // command lists start open; close until the first frame
            _frameIndex = _getIndex(_swapChain);
        }

        private void CreateTargets()
        {
            var createRtv = Com.Method<D3D12.CreateRenderTargetViewFn>(_device, 20);
            var getBuffer = Com.Method<D3D12.GetBufferFn>(_swapChain, 9);
            for (uint i = 0; i < FrameCount; i++)
            {
                Guid iid = D3D12.IID_ID3D12Resource;
                Com.Check(getBuffer(_swapChain, i, ref iid, out _backBuffers[i]), "GetBuffer");
                createRtv(_device, _backBuffers[i], IntPtr.Zero, Rtv(i));
            }
        }

        private void CreateDepth()
        {
            var heap = new HeapProps { Type = 1, CreateMask = 1, VisibleMask = 1 };       // default heap: on the graphics card
            var desc = new ResDesc { Dimension = 3, Width = (ulong)Width, Height = (uint)Height, Depth = 1, Mips = 1,
                Format = D3D12.DXGI_FORMAT_D32_FLOAT, SampleCount = 1, Layout = 0, Flags = 2 };  // 2D, allow depth
            IntPtr clear = Marshal.AllocHGlobal(20);
            try
            {
                for (int i = 0; i < 20; i++) Marshal.WriteByte(clear, i, 0);
                Marshal.WriteInt32(clear, 0, (int)D3D12.DXGI_FORMAT_D32_FLOAT);
                Marshal.WriteInt32(clear, 4, BitConverter.ToInt32(BitConverter.GetBytes(0f), 0));   // reversed depth: far is 0
                Guid iid = D3D12.IID_ID3D12Resource;
                Com.Check(Com.Method<CreateCommittedResourceFn>(_device, 27)(_device, ref heap, 0, ref desc, D3D12.RESOURCE_STATE_DEPTH_WRITE, clear, ref iid, out _depth), "CreateCommittedResource(depth)");
            }
            finally { Marshal.FreeHGlobal(clear); }
            Com.Method<D3D12.CreateDepthStencilViewFn>(_device, 21)(_device, _depth, IntPtr.Zero, _dsv);
        }

        /// <summary>The graphics card in use, and its own video memory (MB), for the run log.</summary>
        public string AdapterName = "Windows's choice"; public long AdapterMemoryMB;

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int EnumAdapters1Fn(IntPtr self, uint index, out IntPtr adapter);   // IDXGIFactory1, 12
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetDesc1Fn(IntPtr self, IntPtr desc);                         // IDXGIAdapter1, 10

        private IntPtr PickAdapter()
        {
            IntPtr best = IntPtr.Zero; long bestMem = -1;
            IntPtr desc = Marshal.AllocHGlobal(320);
            try
            {
                for (uint i = 0; i < 16; i++)
                {
                    IntPtr ad;
                    if (Com.Method<EnumAdapters1Fn>(_factory, 12)(_factory, i, out ad) < 0) break;
                    if (Com.Method<GetDesc1Fn>(ad, 10)(ad, desc) < 0) { Com.Release(ref ad); continue; }
                    long mem = Marshal.ReadInt64(desc, 272); int flags = Marshal.ReadInt32(desc, 304);
                    string name = Marshal.PtrToStringUni(desc, 128).TrimEnd((char)0);
                    if ((flags & 2) != 0 || mem <= bestMem) { Com.Release(ref ad); continue; }   // software, or weaker than one already found
                    if (best != IntPtr.Zero) Com.Release(ref best);
                    best = ad; bestMem = mem; AdapterName = name; AdapterMemoryMB = mem / (1024 * 1024);
                }
            }
            catch { }
            finally { Marshal.FreeHGlobal(desc); }
            return best;
        }

        // ── the card's own memory, what this program holds of what Windows allows it (IDXGIAdapter3::QueryVideoMemoryInfo), for
        // the stats on screen ──
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int QueryVideoMemoryInfoFn(IntPtr self, uint node, int group, IntPtr info);   // IDXGIAdapter3, 14
        private IntPtr _adapter, _adapter3; private bool _noAdapter3;
        /// <summary>The card's own memory this program holds, and the budget Windows allows it, in MB; null if the card cannot say.</summary>
        public long[] VideoMemory()
        {
            if (_noAdapter3) return null;
            try
            {
                if (_adapter3 == IntPtr.Zero)
                {
                    if (_adapter == IntPtr.Zero) { _noAdapter3 = true; return null; }
                    var iid = new Guid("645967a4-1392-4310-a798-8053ce3e93fd");            // IDXGIAdapter3
                    if (Com.Method<Com.QueryInterfaceFn>(_adapter, 0)(_adapter, ref iid, out _adapter3) < 0 || _adapter3 == IntPtr.Zero) { _noAdapter3 = true; return null; }
                }
                IntPtr info = Marshal.AllocHGlobal(32);
                try
                {
                    if (Com.Method<QueryVideoMemoryInfoFn>(_adapter3, 14)(_adapter3, 0, 0, info) < 0) { _noAdapter3 = true; return null; }   // group 0: the card's own (local) memory
                    return new[] { Marshal.ReadInt64(info, 8) >> 20, Marshal.ReadInt64(info, 0) >> 20 };   // (CurrentUsage, Budget)
                }
                finally { Marshal.FreeHGlobal(info); }
            }
            catch { _noAdapter3 = true; return null; }
        }

        private IntPtr Rtv(uint i) { return new IntPtr(_rtvStart.ToInt64() + i * _rtvStep); }

        public void Resize(int width, int height)
        {
            if (width < 1 || height < 1 || (width == Width && height == Height)) return;
            WaitForGpu();
            for (int i = 0; i < FrameCount; i++) Com.Release(ref _backBuffers[i]);
            Com.Check(Com.Method<D3D12.ResizeBuffersFn>(_swapChain, 13)(_swapChain, FrameCount, (uint)width, (uint)height, D3D12.DXGI_FORMAT_R8G8B8A8_UNORM, 0), "ResizeBuffers");
            Width = width; Height = height;
            CreateTargets();
            Com.Release(ref _depth); CreateDepth(); _hdr.Resize(width, height);
            _frameIndex = _getIndex(_swapChain);
        }

        /// <summary>Starts a frame and clears the screen to a color.</summary>
        public void BeginFrame(float r, float g, float b)
        {
            _overlaid = false;                                                            // (the 2D layer not yet drawn this frame)
            // the card finishes the last frame while the next one's game work runs (the world, the tour, the simulation): only
            // here, before the frame's commands are recorded again, is it waited for, so the processor and the card work at once
            // instead of taking turns
            if (_pending != 0) { MustFinish(_pending, "the last frame"); _pending = 0; ReadTiming(); }   // (only once it truly passed are the clip's terms read and the list reset)
            _recorded = false;
            if (Recorder != null) { try { Recorder.Collect(); } catch (Exception ex) { Universe.Program.WriteLog("clip on the card: " + ex.Message); Recorder = null; } }   // (the last frame is done: its terms are read, the game never having waited for them)
            Com.Check(_allocReset(_allocator), "Allocator.Reset");
            Com.Check(_listReset(_list, _allocator, IntPtr.Zero), "CommandList.Reset");
            var toTarget = new D3D12.TransitionBarrier { Resource = _backBuffers[_frameIndex], Subresource = 0xFFFFFFFF,
                StateBefore = D3D12.RESOURCE_STATE_PRESENT, StateAfter = D3D12.RESOURCE_STATE_RENDER_TARGET };
            _barrier(_list, 1, ref toTarget);
            IntPtr rtv = _hdr.Rtv;                                                        // (the frame is drawn in real light; the screen gets it at the end)
            IntPtr dsv = _dsv;
            _setRT(_list, 1, ref rtv, 0, ref dsv);
            _clear(_list, rtv, new[] { r, g, b, 1f }, 0, IntPtr.Zero);
            _clearDepth(_list, _dsv, 1, 0f, 0, 0, IntPtr.Zero);
            if (!_timedStart) { _timedStart = true; StartTiming(); }
            if (_timing) Com.Method<EndQueryFn>(_list, 53)(_list, _queryHeap, 2, 0);          // the card starts this frame's work
        }
        private bool _timedStart;

        /// <summary>Clears the picture (and depth) again partway through a frame, to a new colour.</summary>
        public void ClearNow(float r, float g, float b)
        {
            _clear(_list, _hdr.Rtv, new[] { r, g, b, 1f }, 0, IntPtr.Zero);
            _clearDepth(_list, _dsv, 1, 0f, 0, 0, IntPtr.Zero);
        }
        // the picture so far brought to the screen (the exposure, the curve); drawing goes on into the real-light target after it
        private void ToScreen()
        {
            _hdr.ToScreen(_list, Rtv(_frameIndex), _barrier);
            IntPtr rtv = _hdr.Rtv, dsv = _dsv; _setRT(_list, 1, ref rtv, 0, ref dsv);
        }

        /// <summary>Clears only the depth, so what is drawn next shows on top of everything drawn so far.</summary>
        public void ClearDepth() { _clearDepth(_list, _dsv, 1, 0f, 0, 0, IntPtr.Zero); }

        /// <summary>Finishes the frame and shows it, synced to the monitor (vsync).</summary>
        private bool _capturedEarly; private string _earlyCapture; private bool _earlyGrab; private IntPtr _earlyRB; private uint _earlyPitch;
        /// <summary>Takes the frame's picture now, as it stands, for a screenshot or a clip's frame wanted this frame: what is drawn after
        /// this (the REC notice) shows on screen and stays out of the picture. EndFrame reads it back as usual.</summary>
        /// <summary>A clip made on the card, inside the frame (the .cdf97w): asked once a frame whether it wants this one, it records its
        /// work into the frame's own list from the finished picture; what the card worked out is collected once that frame is done.</summary>
        public ICardRecorder Recorder;
        private bool _recorded;
        private void RecordForClip()
        {
            if (_recorded || Recorder == null) return; _recorded = true;
            try { if (Recorder.WantsFrame()) Recorder.Record(_list, _backBuffers[_frameIndex], Width, Height); }
            catch (Exception ex) { Universe.Program.WriteLog("clip on the card: " + ex.Message); Recorder = null; }
        }
        /// <summary>Waits until the card has finished everything handed to it (before a clip's buffers on the card are let go).</summary>
        public void WaitIdle() { WaitForGpu(); }
        public void CaptureHere()
        {
            ToScreen();                                                                   // (the clip and the picture take what the player sees)
            DrawOverlay();                                                                // (the 2D layer first: the clip and the picture are the screen exactly as shown, every panel in them)
            RecordForClip();
            if (_capturedEarly || (CaptureNext == null && !GrabNext)) return;
            _earlyCapture = CaptureNext; CaptureNext = null; _earlyGrab = GrabNext; GrabNext = false;
            CopyBack(out _earlyRB, out _earlyPitch); _capturedEarly = true;
        }
        // the back buffer copied to the readback buffer, through the card's own copy (the list stays open)
        private void CopyBack(out IntPtr readback, out uint pitch)
        {
            pitch = (uint)((Width * 4 + 255) & ~255);
            if (_grabRB == IntPtr.Zero || _grabRBBytes != (long)pitch * Height) { if (_grabRB != IntPtr.Zero) Com.Release(ref _grabRB); _grabRB = MakeReadback((long)pitch * Height); _grabRBBytes = (long)pitch * Height; }
            readback = _grabRB;
            var toCopy = new D3D12.TransitionBarrier { Resource = _backBuffers[_frameIndex], Subresource = 0xFFFFFFFF,
                StateBefore = D3D12.RESOURCE_STATE_RENDER_TARGET, StateAfter = D3D12.RESOURCE_STATE_COPY_SOURCE };
            _barrier(_list, 1, ref toCopy);
            var src = new D3D12.TextureCopyLocation { Resource = _backBuffers[_frameIndex], Type = 0, SubresourceIndex = 0 };
            var dst = new D3D12.TextureCopyLocation { Resource = readback, Type = 1, Offset = 0, Format = D3D12.DXGI_FORMAT_R8G8B8A8_UNORM,
                Width = (uint)Width, Height = (uint)Height, Depth = 1, RowPitch = pitch };
            Com.Method<D3D12.CopyTextureRegionFn>(_list, 16)(_list, ref dst, 0, 0, 0, ref src, IntPtr.Zero);
            var back = new D3D12.TransitionBarrier { Resource = _backBuffers[_frameIndex], Subresource = 0xFFFFFFFF,
                StateBefore = D3D12.RESOURCE_STATE_COPY_SOURCE, StateAfter = D3D12.RESOURCE_STATE_RENDER_TARGET };
            _barrier(_list, 1, ref back);
        }
        // the picture behind the 2D layer, copied where the card's shaders can read it (a frosted panel blurs it): rows of pitch bytes, four to a pixel
        private IntPtr _backdrop; private long _backdropBytes; private bool _backdropReadable;
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate ulong BackdropAddressFn(IntPtr self); // resource 11
        /// <summary>Copies the picture now on the screen into a buffer the card's shaders read (RGBA, a byte each, rows of
        /// <paramref name="pitch"/> bytes), within the frame's own list; its address on the card. For the 2D layer's frosted glass.</summary>
        public ulong Backdrop(out uint pitch)
        {
            pitch = (uint)((Width * 4 + 255) & ~255); long bytes = (long)pitch * Height;
            if (_backdrop == IntPtr.Zero || _backdropBytes != bytes)
            {
                if (_backdrop != IntPtr.Zero) { WaitForGpu(); Com.Release(ref _backdrop); }
                var heap = new HeapProps { Type = 1, CreateMask = 1, VisibleMask = 1 };
                var desc = new ResDesc { Dimension = 1, Width = (ulong)bytes, Height = 1, Depth = 1, Mips = 1, SampleCount = 1, Layout = 1 };
                Guid iid = D3D12.IID_ID3D12Resource;
                Com.Check(Com.Method<CreateCommittedResourceFn>(_device, 27)(_device, ref heap, 0, ref desc, D3D12.RESOURCE_STATE_COPY_DEST, IntPtr.Zero, ref iid, out _backdrop), "CreateCommittedResource(backdrop)");
                _backdropBytes = bytes; _backdropReadable = false;
            }
            if (_backdropReadable) { var toDest = new D3D12.TransitionBarrier { Resource = _backdrop, Subresource = 0xFFFFFFFF, StateBefore = 0xC0, StateAfter = D3D12.RESOURCE_STATE_COPY_DEST }; _barrier(_list, 1, ref toDest); }
            var toCopy = new D3D12.TransitionBarrier { Resource = _backBuffers[_frameIndex], Subresource = 0xFFFFFFFF, StateBefore = D3D12.RESOURCE_STATE_RENDER_TARGET, StateAfter = D3D12.RESOURCE_STATE_COPY_SOURCE };
            _barrier(_list, 1, ref toCopy);
            var src = new D3D12.TextureCopyLocation { Resource = _backBuffers[_frameIndex], Type = 0, SubresourceIndex = 0 };
            var dst = new D3D12.TextureCopyLocation { Resource = _backdrop, Type = 1, Offset = 0, Format = D3D12.DXGI_FORMAT_R8G8B8A8_UNORM, Width = (uint)Width, Height = (uint)Height, Depth = 1, RowPitch = pitch };
            Com.Method<D3D12.CopyTextureRegionFn>(_list, 16)(_list, ref dst, 0, 0, 0, ref src, IntPtr.Zero);
            var back = new D3D12.TransitionBarrier { Resource = _backBuffers[_frameIndex], Subresource = 0xFFFFFFFF, StateBefore = D3D12.RESOURCE_STATE_COPY_SOURCE, StateAfter = D3D12.RESOURCE_STATE_RENDER_TARGET };
            _barrier(_list, 1, ref back);
            var toRead = new D3D12.TransitionBarrier { Resource = _backdrop, Subresource = 0xFFFFFFFF, StateBefore = D3D12.RESOURCE_STATE_COPY_DEST, StateAfter = 0xC0 };   // (read by every shader stage)
            _barrier(_list, 1, ref toRead); _backdropReadable = true;
            return Com.Method<BackdropAddressFn>(_backdrop, 11)(_backdrop);
        }
        /// <summary>Drawn on the screen after the picture is brought to it, each frame (the 2D layer: the widgets): the command list, the
        /// screen's target, its width and height. Not in a clip filmed from the card (that takes the picture before it).</summary>
        public Action<IntPtr, IntPtr, int, int> Overlay;
        private bool _overlaid;
        // the 2D layer onto the screen, once a frame (taken into the clip and the picture when they are taken, else at the frame's end)
        private void DrawOverlay()
        {
            if (_overlaid || Overlay == null) return; _overlaid = true;
            try { Overlay(_list, Rtv(_frameIndex), Width, Height); } catch (Exception ex) { Universe.Program.WriteLog("the 2D layer: " + ex.GetType().Name + ": " + ex.Message + " · at " + Universe.Platform.Scenes.FirstFrame(ex)); }
        }
        /// <summary>The overlay in screenshots too (--shot, --shots, --ui-test: so the widgets can be checked in a picture); never in a clip.</summary>
        public bool OverlayInShots;
        public void EndFrame()
        {
            ToScreen();                                                                   // (the whole frame, the REC notice too, to the screen)
            _overlaid = false; DrawOverlay();                                             // (again: bringing the picture to the screen once more covered the 2D layer the clip took)
            UploadBuffer.Collect();
            string capture = CaptureNext; CaptureNext = null; bool grab = GrabNext; GrabNext = false;
            IntPtr readback = IntPtr.Zero; uint pitch = 0;
            if (_capturedEarly) { capture = _earlyCapture; grab = _earlyGrab; readback = _earlyRB; pitch = _earlyPitch; _capturedEarly = false; }
            else if (capture != null || grab) CopyBack(out readback, out pitch);
            RecordForClip();
            var toPresent = new D3D12.TransitionBarrier { Resource = _backBuffers[_frameIndex], Subresource = 0xFFFFFFFF,
                StateBefore = D3D12.RESOURCE_STATE_RENDER_TARGET, StateAfter = D3D12.RESOURCE_STATE_PRESENT };
            _barrier(_list, 1, ref toPresent);
            if (_timing)
            {
                Com.Method<EndQueryFn>(_list, 53)(_list, _queryHeap, 2, 1);                   // ...and ends it
                Com.Method<ResolveQueryDataFn>(_list, 54)(_list, _queryHeap, 2, 0, 2, _queryRead, 0);
            }
            Com.Check(_close(_list), "CommandList.Close");
            _execute(_queue, 1, new[] { _list }); GpuLog.Submitted();
            Com.Check(_present(_swapChain, 1, 0), "Present");
            // the frame is handed to the card and not waited for here (the next frame's game work runs meanwhile), unless its
            // picture is wanted back now (a screenshot or a clip's frame)
            _pending = ++_fenceValue; Com.Check(_signal(_queue, _fence, _pending), "Queue.Signal");
            if (readback != IntPtr.Zero) { MustFinish(_pending, "the frame being copied back"); _pending = 0; ReadTiming(); }   // (the picture is read only once the copy is done)
            _frameIndex = _getIndex(_swapChain);
            if (readback != IntPtr.Zero) { if (capture != null) SaveBmp(readback, pitch, capture); if (grab) Grabbed = Rgb(readback, pitch); }   // (the buffer is kept for the next grab)
        }

        [StructLayout(LayoutKind.Sequential)] private struct HeapProps { public int Type, CpuPage, Pool; public uint CreateMask, VisibleMask; }
        [StructLayout(LayoutKind.Explicit, Size = 56)]
        private struct ResDesc
        {
            [FieldOffset(0)] public int Dimension; [FieldOffset(8)] public ulong Alignment; [FieldOffset(16)] public ulong Width;
            [FieldOffset(24)] public uint Height; [FieldOffset(28)] public ushort Depth; [FieldOffset(30)] public ushort Mips;
            [FieldOffset(32)] public uint Format; [FieldOffset(36)] public uint SampleCount; [FieldOffset(40)] public uint SampleQuality;
            [FieldOffset(44)] public int Layout; [FieldOffset(48)] public int Flags;
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CreateCommittedResourceFn(IntPtr self, ref HeapProps heap, int heapFlags, ref ResDesc desc, int state, IntPtr clear, ref Guid iid, out IntPtr res); // 27
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int MapFn(IntPtr self, uint sub, IntPtr range, out IntPtr data); // 8

        private IntPtr MakeReadback(long bytes)
        {
            var heap = new HeapProps { Type = 3, CreateMask = 1, VisibleMask = 1 };   // readback heap: the CPU can read it
            var desc = new ResDesc { Dimension = 1, Width = (ulong)bytes, Height = 1, Depth = 1, Mips = 1, SampleCount = 1, Layout = 1 };
            Guid iid = D3D12.IID_ID3D12Resource; IntPtr res;
            Com.Check(Com.Method<CreateCommittedResourceFn>(_device, 27)(_device, ref heap, 0, ref desc, D3D12.RESOURCE_STATE_COPY_DEST, IntPtr.Zero, ref iid, out res), "CreateCommittedResource(readback)");
            return res;
        }

        private byte[] Rgb(IntPtr readback, uint pitch)
        {
            IntPtr data;
            Com.Check(Com.Method<MapFn>(readback, 8)(readback, 0, IntPtr.Zero, out data), "Map(readback)");
            // only the rows kept are read (every GrabDown-th, and every GrabDown-th pixel of each)
            int dn = Math.Max(1, GrabDown), ow = Width / dn, oh = Height / dn; GrabW = ow; GrabH = oh;
            var row = new byte[pitch]; var rgb = new byte[ow * oh * 3];
            for (int y = 0; y < oh; y++)
            {
                Marshal.Copy(data + (int)pitch * y * dn, row, 0, Width * 4);
                for (int x = 0; x < ow; x++) { int sp = x * dn * 4, dp = (y * ow + x) * 3; rgb[dp] = row[sp]; rgb[dp + 1] = row[sp + 1]; rgb[dp + 2] = row[sp + 2]; }
            }
            Com.Method<UnmapFn2>(readback, 9)(readback, 0, IntPtr.Zero);
            return rgb;
        }

        private void SaveBmp(IntPtr readback, uint pitch, string path)
        {
            IntPtr data;
            Com.Check(Com.Method<MapFn>(readback, 8)(readback, 0, IntPtr.Zero, out data), "Map(readback)");
            int w = Width, h = Height, row = (w * 3 + 3) & ~3;
            var px = new byte[pitch * h];
            Marshal.Copy(data, px, 0, px.Length);
            Com.Method<UnmapFn2>(readback, 9)(readback, 0, IntPtr.Zero);                   // (the buffer is kept: let go of its mapping)
            var bmp = new byte[54 + row * h];
            bmp[0] = (byte)'B'; bmp[1] = (byte)'M';
            BitConverter.GetBytes(bmp.Length).CopyTo(bmp, 2); BitConverter.GetBytes(54).CopyTo(bmp, 10);
            BitConverter.GetBytes(40).CopyTo(bmp, 14); BitConverter.GetBytes(w).CopyTo(bmp, 18); BitConverter.GetBytes(h).CopyTo(bmp, 22);
            bmp[26] = 1; bmp[28] = 24;
            for (int y = 0; y < h; y++)
            {
                int srcRow = (int)pitch * (h - 1 - y), dstRow = 54 + row * y;   // pictures are stored bottom row first
                for (int x = 0; x < w; x++)
                {
                    bmp[dstRow + x * 3] = px[srcRow + x * 4 + 2]; bmp[dstRow + x * 3 + 1] = px[srcRow + x * 4 + 1]; bmp[dstRow + x * 3 + 2] = px[srcRow + x * 4];
                }
            }
            System.IO.File.WriteAllBytes(path, bmp);
        }

        // ── how long the card works on each frame: two timestamps, at the start and end of its work ──
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int CreateQueryHeapFn(IntPtr self, ref QueryHeapDesc desc, ref Guid iid, out IntPtr heap); // device 39
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void EndQueryFn(IntPtr self, IntPtr heap, int type, uint index);                     // list 53
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void ResolveQueryDataFn(IntPtr self, IntPtr heap, int type, uint start, uint count, IntPtr dest, ulong offset); // list 54
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetTimestampFrequencyFn(IntPtr self, out ulong freq);                          // queue 16
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void UnmapFn2(IntPtr self, uint sub, IntPtr range);                                // resource 9
        [StructLayout(LayoutKind.Sequential)] private struct QueryHeapDesc { public int Type; public uint Count, NodeMask; }
        private IntPtr _queryHeap, _queryRead; private ulong _tsFreq; private bool _timing;
        /// <summary>How long the card worked on the last frame, in milliseconds (0 until it is known).</summary>
        public double GpuMs { get; private set; }

        private void StartTiming()
        {
            try
            {
                var d = new QueryHeapDesc { Type = 1, Count = 2, NodeMask = 0 };           // a timestamp heap of two
                var iid = new Guid("0d9658ae-ed45-469e-a61d-970ec583cab4");               // ID3D12QueryHeap
                if (Com.Method<CreateQueryHeapFn>(_device, 39)(_device, ref d, ref iid, out _queryHeap) < 0) return;
                if (Com.Method<GetTimestampFrequencyFn>(_queue, 16)(_queue, out _tsFreq) < 0 || _tsFreq == 0) return;
                _queryRead = MakeReadback(16); _timing = true;
            }
            catch { _timing = false; }
        }

        private void WaitForGpu()
        {
            ulong value = ++_fenceValue;
            Com.Check(_signal(_queue, _fence, value), "Queue.Signal");
            MustFinish(value, "the card's work"); _pending = 0;
        }
        /// <summary>The device, for the crash log's account of what the card was doing when it was lost.</summary>
        public static IntPtr DeviceForLog;
        private ulong _pending;                                   // the frame handed to the card and not yet waited for (0: none)
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int RemovedReasonFn(IntPtr self);   // ID3D12Device, 37
        private const uint GpuGiveUpMs = 60000;                  // a card still working after this long, and not lost, is given up on
        // waits until the card has truly passed the fence value: a 2 s wait at a time, each one checking whether the card was lost
        // (a lost card reports its fence as all ones, so the value alone would look finished). A lost card is reported with why
        // and what it was doing, never worked on again. True once it passed; false if a living card still had not after a minute.
        private bool WaitFor(ulong value)
        {
            ulong done = _completed(_fence);
            if (done >= value && done != ulong.MaxValue) return true;
            if (done != ulong.MaxValue) Com.Check(_onCompletion(_fence, value, _fenceEvent), "Fence.SetEventOnCompletion");
            for (uint waited = 0; ; waited += GpuWaitMs)
            {
                if (done != ulong.MaxValue) WaitForSingleObject(_fenceEvent, GpuWaitMs);   // (a slice at a time: never one wait forever)
                done = _completed(_fence);
                int why = Com.Method<RemovedReasonFn>(_device, 37)(_device);
                if (why < 0 || done == ulong.MaxValue)
                {
                    string how = GpuLog.Describe(_device);
                    Universe.Program.WriteLog("graphics card lost while finishing a frame · " + how);
                    throw new InvalidOperationException("The graphics card was lost while finishing a frame (device removed 0x" + why.ToString("X8") + "): " + how);
                }
                if (done >= value) return true;
                Universe.Program.WriteLog("graphics card still working on a frame after " + ((waited + GpuWaitMs) / 1000) + " s (fence " + done + " of " + value + ") · " + GpuLog.Pass);
                if (waited + GpuWaitMs >= GpuGiveUpMs) return false;
            }
        }
        // the same, where going on without the card having finished would reset or read work it is still doing: that stops here
        private void MustFinish(ulong value, string what)
        {
            if (!WaitFor(value)) throw new TimeoutException("The graphics card did not finish " + what + " in " + (GpuGiveUpMs / 1000) + " s; its work was not reset or read over while it still ran.");
        }
        // how long the card worked on the frame just finished (its two timestamps)
        private void ReadTiming()
        {
            if (!_timing) return;
            IntPtr data;
            if (Com.Method<MapFn>(_queryRead, 8)(_queryRead, 0, IntPtr.Zero, out data) >= 0)
            {
                long t0 = Marshal.ReadInt64(data, 0), t1 = Marshal.ReadInt64(data, 8);
                Com.Method<UnmapFn2>(_queryRead, 9)(_queryRead, 0, IntPtr.Zero);
                if (t1 > t0) GpuMs = (t1 - t0) * 1000.0 / _tsFreq;
            }
        }

        public void Dispose()
        {
            if (_queue != IntPtr.Zero && _fence != IntPtr.Zero)
            {
                // closing: what the card still holds is let go only once it is done; a lost or stuck card's objects go with the program
                try { WaitForGpu(); } catch (Exception ex) { Universe.Program.WriteLog("closing the graphics card: " + ex.Message); return; }
            }
            Com.Release(ref _queryRead); Com.Release(ref _queryHeap);
            if (_adapter3 != IntPtr.Zero) Com.Release(ref _adapter3);
            if (_adapter != IntPtr.Zero) Com.Release(ref _adapter);
            for (int i = 0; i < FrameCount; i++) Com.Release(ref _backBuffers[i]);
            Com.Release(ref _backdrop); Com.Release(ref _depth); Com.Release(ref _dsvHeap); if (_hdr != null) _hdr.Dispose();
            Com.Release(ref _fence); Com.Release(ref _list); Com.Release(ref _allocator); Com.Release(ref _rtvHeap);
            Com.Release(ref _swapChain); Com.Release(ref _queue); Com.Release(ref _device); Com.Release(ref _factory);
            if (_fenceEvent != IntPtr.Zero) { CloseHandle(_fenceEvent); _fenceEvent = IntPtr.Zero; }
        }
    }
}
