// Universe · platform · sound: the master music equation. Each field the view stands in sings its own coefficients: the waveform
// layers of the place you are (one per octave, from the cosmic web's largest down to the finest the view holds) are the loudness of
// that octave's partial over a root note set by your scale (the universe deep and slow, the ground in the middle, matter high), so the
// sound is the place itself heard, changing as you move and zoom. Played through the Windows wave-out device (winmm), 44.1 kHz mono,
// four buffers of 50 ms filled on a background thread; quiet by default, N turns it on and off (kept in the settings as "sound").
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Universe.Platform
{
    internal static class Sound
    {
        private const int Rate = 44100, BufSamples = Rate / 20, Bufs = 4, Partials = 8;
        [StructLayout(LayoutKind.Sequential)] private struct WaveFormat { public ushort Tag, Channels; public uint Rate, BytesPerSec; public ushort Align, Bits, Extra; }
        [StructLayout(LayoutKind.Sequential)] private struct WaveHdr { public IntPtr Data; public uint Length, Recorded; public IntPtr User; public uint Flags, Loops; public IntPtr Next, Reserved; }
        [DllImport("winmm.dll")] private static extern int waveOutOpen(out IntPtr h, int dev, ref WaveFormat f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] private static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] private static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] private static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] private static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] private static extern int waveOutClose(IntPtr h);
        private const uint WHDR_DONE = 1;

        private static IntPtr _dev; private static Thread _thread; private static volatile bool _run;
        private static readonly double[] _amp = new double[Partials], _target = new double[Partials];
        private static double _root = 55, _rootTarget = 55; private static readonly double[] _phase = new double[Partials];
        private static readonly object _lock = new object();

        /// <summary>Test runs (--smoke, --shot, --shots, --clip-frames) never make a sound.</summary>
        public static bool Muted;
        public static bool On { get { return !Muted && Settings.Get("sound", true); } }

        /// <summary>What the place sings: its coefficients (one an octave, -1..1, the largest first) and the root note (Hz) by your scale.</summary>
        public static void Sing(double[] coefficients, double rootHz)
        {
            lock (_lock)
            {
                for (int k = 0; k < Partials; k++) _target[k] = k < coefficients.Length ? Math.Min(1, Math.Abs(coefficients[k])) / (1 + k * 0.6) : 0;
                _rootTarget = Math.Max(27.5, Math.Min(880, rootHz));
            }
        }

        /// <summary>The bodies round you, each a voice of its own over the place's song: its pitch (Hz) and loudness (0..1); at most four.</summary>
        public static void Voices(double[] hz, double[] amp)
        {
            lock (_lock) for (int k = 0; k < VoiceN; k++) { _vHzT[k] = hz != null && k < hz.Length ? Math.Max(40, Math.Min(2000, hz[k])) : _vHzT[k]; _vAmpT[k] = amp != null && k < amp.Length ? Math.Max(0, Math.Min(1, amp[k])) : 0; }
        }
        private const int VoiceN = 4;
        private static readonly double[] _vHz = { 220, 220, 220, 220 }, _vHzT = { 220, 220, 220, 220 }, _vAmp = new double[VoiceN], _vAmpT = new double[VoiceN], _vPh = new double[VoiceN];
        public static void Toggle() { Settings.Set("sound", !On); if (On) Start(); else Stop(); }

        public static void Start()
        {
            if (_run || !On) return;
            var f = new WaveFormat { Tag = 1, Channels = 1, Rate = Rate, Bits = 16, Align = 2, BytesPerSec = Rate * 2 };
            try { if (waveOutOpen(out _dev, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) { _dev = IntPtr.Zero; return; } }
            catch (Exception ex) { Universe.Program.WriteLog("sound: no wave-out device · " + ex.Message); return; }
            _run = true; _thread = new Thread(Loop) { IsBackground = true, Name = "sound" }; _thread.Start();
        }

        public static void Stop()
        {
            _run = false; var t = _thread; if (t != null) t.Join(500); _thread = null;
        }

        private static void Loop()
        {
            int hs = Marshal.SizeOf(typeof(WaveHdr)); var hdrs = new IntPtr[Bufs]; var data = new IntPtr[Bufs]; var pcm = new short[BufSamples];
            try
            {
                for (int i = 0; i < Bufs; i++)
                {
                    data[i] = Marshal.AllocHGlobal(BufSamples * 2); hdrs[i] = Marshal.AllocHGlobal(hs);
                    var h = new WaveHdr { Data = data[i], Length = BufSamples * 2 }; Marshal.StructureToPtr(h, hdrs[i], false);
                    waveOutPrepareHeader(_dev, hdrs[i], hs); Fill(pcm); Marshal.Copy(pcm, 0, data[i], BufSamples); waveOutWrite(_dev, hdrs[i], hs);
                }
                while (_run)
                {
                    bool wrote = false;
                    for (int i = 0; i < Bufs; i++)
                    {
                        var h = (WaveHdr)Marshal.PtrToStructure(hdrs[i], typeof(WaveHdr));
                        if ((h.Flags & WHDR_DONE) == 0) continue;
                        Fill(pcm); Marshal.Copy(pcm, 0, data[i], BufSamples); waveOutWrite(_dev, hdrs[i], hs); wrote = true;
                    }
                    if (!wrote) Thread.Sleep(5);
                }
            }
            catch (Exception ex) { Universe.Program.WriteLog("sound stopped · " + ex.Message); }
            finally
            {
                waveOutReset(_dev);
                for (int i = 0; i < Bufs; i++) { if (hdrs[i] != IntPtr.Zero) { waveOutUnprepareHeader(_dev, hdrs[i], hs); Marshal.FreeHGlobal(hdrs[i]); } if (data[i] != IntPtr.Zero) Marshal.FreeHGlobal(data[i]); }
                waveOutClose(_dev); _dev = IntPtr.Zero;
            }
        }

        // one buffer: each partial at the root times its octave, its loudness glided toward what the place sings (no clicks), all quiet
        private static void Fill(short[] pcm)
        {
            double[] tgt = new double[Partials]; double rt; double[] vh = new double[VoiceN], va = new double[VoiceN];
            lock (_lock) { Array.Copy(_target, tgt, Partials); rt = _rootTarget; Array.Copy(_vHzT, vh, VoiceN); Array.Copy(_vAmpT, va, VoiceN); }
            const double glide = 1.0 / (Rate * 0.4);
            for (int n = 0; n < pcm.Length; n++)
            {
                _root += (rt - _root) * glide; double s = 0;
                for (int k = 0; k < Partials; k++)
                {
                    _amp[k] += (tgt[k] - _amp[k]) * glide;
                    double fq = _root * (1 << k) * (1 + 0.003 * k); if (fq > 12000) continue;   // (a hair off each octave: alive, never a pure organ)
                    _phase[k] += 2 * Math.PI * fq / Rate; if (_phase[k] > 2 * Math.PI) _phase[k] -= 2 * Math.PI;
                    s += _amp[k] * Math.Sin(_phase[k]);
                }
                for (int v = 0; v < VoiceN; v++)
                {
                    // a body's own voice: a soft bell-like tone (its note and its octave's fifth), gliding to its pitch and loudness
                    _vHz[v] += (vh[v] - _vHz[v]) * glide; _vAmp[v] += (va[v] - _vAmp[v]) * glide; if (_vAmp[v] < 1e-4) continue;
                    _vPh[v] += 2 * Math.PI * _vHz[v] / Rate; if (_vPh[v] > 2 * Math.PI) _vPh[v] -= 2 * Math.PI;
                    s += _vAmp[v] * 0.5 * (Math.Sin(_vPh[v]) + 0.3 * Math.Sin(_vPh[v] * 1.5));
                }
                pcm[n] = (short)(Math.Max(-1, Math.Min(1, s * 0.06)) * 32767);
            }
        }
    }
}
