// Universe · platform · safety watchdog.
// If the main loop stops answering, or a timed test run overruns, the game shuts itself down
// so the graphics card and the window are always released. The game never changes display
// settings, so exiting the process is a full revert.
using System;
using System.IO;
using System.Threading;

namespace Universe.Platform
{
    internal sealed class Watchdog
    {
        private long _lastBeat;
        private readonly double _stallSeconds;
        private readonly double _hardLimitSeconds; // < 0 means no limit (normal play)
        private readonly Clock _clock;
        private volatile bool _stop;
        private volatile bool _running; // false during start-up
        private const double StartupLimitSeconds = 60.0;   // (a busy machine at a large size can take a while to start; only a true hang is stopped)

        public Watchdog(Clock clock, double stallSeconds, double hardLimitSeconds)
        {
            _clock = clock; _stallSeconds = stallSeconds; _hardLimitSeconds = hardLimitSeconds; _main = Thread.CurrentThread;
            Beat();
            var t = new Thread(Run) { IsBackground = true, Name = Universe.Shell.PreviewText.AppName + " watchdog" };
            t.Start();
        }

        /// <summary>Call once per frame from the main loop. A safety exit the watchdog has asked for is carried out here, on the main
        /// thread: the clip and the graphics card are let go by the thread that uses them, never from under it.</summary>
        public void Beat() { Touch(); string why = _exitWhy; if (why != null) Bail(why); }
        private void Touch() { Interlocked.Exchange(ref _lastBeat, BitConverter.DoubleToInt64Bits(_clock.Total)); }

        // ── holds: a save or the universe being made may keep the main thread busy far past a stall's limit; while any is held the
        // watchdog waits (the hard limit of a timed test run still counts) ──
        private static int _holds;
        private sealed class Held : IDisposable { private int _done; public void Dispose() { if (Interlocked.Exchange(ref _done, 1) == 0) Interlocked.Decrement(ref _holds); } }
        /// <summary>Holds off the stall check until the returned handle is disposed (use: using (Watchdog.Hold()) { ... }).</summary>
        public static IDisposable Hold() { Interlocked.Increment(ref _holds); return new Held(); }

        // a stall seen: the main thread is asked to exit (at its next beat); only if it has not answered after this long is it truly
        // stuck, and the watchdog exits for it (nothing else is then using the clip or the card)
        private const double GraceSeconds = 10.0;
        private volatile string _exitWhy; private double _askedAt; private readonly Thread _main;

        // where the main thread is, for the log: stopped for a moment, its stack read, let go (the only way .NET Framework gives another
        // thread's stack; it is done once, at a stall, so the log says what held the frame)
        private string MainStack()
        {
#pragma warning disable 618
            try
            {
                if (_main == null || !_main.IsAlive) return "(the main thread is gone)";
                _main.Suspend(); System.Diagnostics.StackTrace st;
                try { st = new System.Diagnostics.StackTrace(_main, false); } finally { _main.Resume(); }
                return st.ToString();
            }
            catch (System.Exception ex) { return "(its stack could not be read: " + ex.GetType().Name + ")"; }
#pragma warning restore 618
        }
        private void Ask(string why, double now)
        {
            if (_exitWhy == null) { _askedAt = now; _exitWhy = why; Universe.Program.WriteLog("watchdog: " + why + "; asking the main loop to close; the main thread was at:" + Environment.NewLine + MainStack()); }
            else if (now - _askedAt > GraceSeconds) Bail(_exitWhy + " (the main loop did not answer in " + GraceSeconds.ToString("0") + " s)");
        }

        /// <summary>Call once the first frame has been shown: from then on the strict stall limit applies.</summary>
        public void Running() { Beat(); _running = true; }

        public void Stop() { _stop = true; }

        private void Run()
        {
            while (!_stop)
            {
                Thread.Sleep(250);
                double now = _clock.Total;
                double last = BitConverter.Int64BitsToDouble(Interlocked.Read(ref _lastBeat));
                if (_hardLimitSeconds >= 0 && now > _hardLimitSeconds + (_running ? 0 : StartupLimitSeconds)) { Ask("test run passed its hard limit of " + _hardLimitSeconds + " s", now); continue; }
                if (_exitWhy != null) { Ask(_exitWhy, now); continue; }                   // (already asked: waiting for the main loop, or past the grace)
                if (Window.InSizeMove || Window.InMenu || Environment.TickCount - Window.ModalIdleTick < 2000 || Interlocked.CompareExchange(ref _holds, 0, 0) > 0) { Touch(); continue; } // not a stall: the window being moved, a menu held open, a dialog; or a save or the universe being made holding it off
                double limit = _running ? _stallSeconds : StartupLimitSeconds;
                if (now - last > limit) Ask((_running ? "main loop stalled for " : "start-up took longer than ") + (now - last).ToString("0.0") + " s", now);
            }
        }

        /// <summary>Run before a safety exit: a clip being filmed is finished first, so it plays.</summary>
        public static Action BeforeExit;
        private static int _bailing;
        private static void Bail(string why)
        {
            if (Interlocked.Exchange(ref _bailing, 1) != 0) return;                       // (once: the main thread or the watchdog, whichever is first)
            // the finish (a clip being filmed closed so it plays) on a thread of its own, given three seconds: the main thread has stopped
            // answering, so whatever it is stuck in may hold what the finish needs, and the exit never waits on it for good
            if (BeforeExit != null)
            {
                var fin = new Thread(() => { try { BeforeExit(); } catch (System.Exception ex) { Universe.Program.WriteLog("failed in finishing before a safety exit: " + ex.Message); } }) { IsBackground = true };
                fin.Start();
                if (!fin.Join(3000)) Universe.Program.WriteLog("the finish before a safety exit did not end in 3 s (the main thread holds what it needs); exiting without it: a clip being filmed may be cut short");
            }
            try
            {
                string dir = Universe.Program.LogDir; Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "watchdog.log"), DateTime.Now.ToString("s") + "  SAFETY EXIT: " + why + Environment.NewLine);
                Universe.Program.WriteLog("SAFETY EXIT by the watchdog: " + why + (Window.LastMenuNote != null ? " (" + Window.LastMenuNote + ")" : ""));
            }
            catch { }
            Environment.Exit(3);
        }
    }
}
