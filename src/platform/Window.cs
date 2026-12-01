// Universe · platform · the game window, made with direct Windows calls.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Universe.Platform
{
    internal sealed class Window
    {
        private static readonly string ClassName = Universe.Shell.PreviewText.AppName.Replace("-", "") + "Window";   // (its own: UniverseWindow)
        private readonly Win32.WndProc _proc; // kept alive so Windows can call it
        public IntPtr Handle { get; private set; }
        [DllImport("gdi32.dll")] private static extern IntPtr GetStockObject(int i);
        public bool IsOpen { get; private set; }
        public readonly Input Input = new Input();
        public int Width { get { Win32.RECT r; Win32.GetClientRect(Handle, out r); return r.Right - r.Left; } }
        public int Height { get { Win32.RECT r; Win32.GetClientRect(Handle, out r); return r.Bottom - r.Top; } }
        public bool Resized;
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
        /// <summary>The window is minimized (its inside nothing): the picture keeps its size till it comes back.</summary>
        public bool Minimized { get { return IsIconic(Handle); } }
        /// <summary>Whether the picture should be made again to the window's size now: it differs, and the window is not minimized.</summary>
        public bool NeedsResize(int w, int h) { return !Minimized && Width > 1 && Height > 1 && (Resized || w != RenderWidth || h != RenderHeight); }
        /// <summary>How many pixels the game draws per window pixel (0.5 to 2); the picture is stretched to fit the window.</summary>
        public double RenderScale { get { return Input.Scale; } set { Input.Scale = Math.Max(0.5, Math.Min(2, value)); Resized = true; } }
        /// <summary>For the game's Settings (it has no window of its own): ask for a menu command as if picked from the menu, done on the next
        /// frame: a render scale (CmdScaleBase + i, i into ScalePercents), full screen (CmdFullScreen), or any other.</summary>
        public static void Ask(int cmd) { lock (_asked) _asked.Enqueue(cmd); }
        private static readonly System.Collections.Generic.Queue<int> _asked = new System.Collections.Generic.Queue<int>();
        /// <summary>The next asked command, or 0 (Program takes them one a frame).</summary>
        public static int TakeAsked() { lock (_asked) return _asked.Count > 0 ? _asked.Dequeue() : 0; }
        /// <summary>The render scale the player chose (1 = the window's own pixels), and whether the window is full screen now; for the game's Settings to show.</summary>
        public static double ChosenScale = 1; public static bool IsFullScreen;
        public const int CmdFullScreen = 233;
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
        [StructLayout(LayoutKind.Sequential)] private struct MonInfo { public int Size; public int L, T, R, B, WL, WT, WR, WB; public uint Flags; }
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr m, ref MonInfo i);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        private int _savedStyle;
        /// <summary>Full screen on the monitor the window is on (a borderless window over the whole of it, the taskbar too; display settings
        /// untouched), or back to the normal maximized window.</summary>
        public void SetFullScreen(bool on)
        {
            if (Handle == IntPtr.Zero || on == IsFullScreen) return;
            const int GWL_STYLE = -16; const uint SWP_FRAMECHANGED = 0x20, SWP_NOZORDER = 0x4, SWP_NOOWNERZORDER = 0x200;
            if (on)
            {
                _savedStyle = GetWindowLong(Handle, GWL_STYLE);
                var mi = new MonInfo { Size = Marshal.SizeOf(typeof(MonInfo)) }; GetMonitorInfo(MonitorFromWindow(Handle, 2 /* nearest */), ref mi);
                SetWindowLong(Handle, GWL_STYLE, (int)((uint)_savedStyle & ~0x00CF0000u) | unchecked((int)0x80000000u) | 0x10000000);   // (no caption, frame or buttons: WS_POPUP | WS_VISIBLE)
                SetWindowPos(Handle, IntPtr.Zero, mi.L, mi.T, mi.R - mi.L, mi.B - mi.T, SWP_FRAMECHANGED | SWP_NOZORDER | SWP_NOOWNERZORDER);
            }
            else
            {
                SetWindowLong(Handle, GWL_STYLE, _savedStyle != 0 ? _savedStyle : (int)(Win32.WS_OVERLAPPEDWINDOW | Win32.WS_VISIBLE));
                SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_FRAMECHANGED | SWP_NOZORDER | SWP_NOOWNERZORDER | 0x1 | 0x2);
                Win32.ShowWindow(Handle, Win32.SW_SHOWMAXIMIZED);
            }
            IsFullScreen = on; Resized = true;
        }
        public int RenderWidth { get { return Math.Max(1, (int)(Width * Input.Scale)); } }
        public int RenderHeight { get { return Math.Max(1, (int)(Height * Input.Scale)); } }
        public static readonly int[] ScalePercents = { 50, 75, 100, 150, 200 };
        public const int CmdScaleBase = 50;   // render scale i is CmdScaleBase + i
        public const int CmdGpuBase = 70;
        public const int CmdDragBase = 160;   // drag speed i (1 to 10 times) is CmdDragBase + i
        /// <summary>The size of the galaxy you begin in, picked on the landing page: 0 small, 1 medium (ours), 2 large, 3 massive.</summary>
        public static int GalaxySize { get { return Math.Max(0, Math.Min(3, Settings.Get("galaxy-size", 1))); } }
        public static int DragSpeed { get { return Math.Max(1, Math.Min(10, Settings.Get("drag-speed", 4))); } }     // GPU use i is CmdGpuBase + i
        /// <summary>How much of the graphics card's time the universe may use, in per cent of each frame (never more than 90).</summary>
        public static readonly int[] GpuPercents = { 10, 25, 40, 50, 60, 75, 90 };
        /// <summary>The GPU use asked for, as a fraction (0.9 = 90%); the detail is turned up or down until the card is that busy.</summary>
        public static double GpuUse = 0.6;
        /// <summary>The detail now (1 = the usual): raised or lowered a little at a time to keep the card at the GPU use asked for.</summary>
        public static double Detail = 1;
        /// <summary>How busy the card was, last measured (0 to 1).</summary>
        public static double GpuBusy;
        public static string GpuName = ""; public static long GpuMB;
        /// <summary>The oldest menu item picked and not yet handled (0: none); setting it to 0 takes that one off. Picks wait their turn
        /// in order, so two in one frame are both handled (one had been lost).</summary>
        public int MenuCommand { get { lock (_cmds) return _cmds.Count > 0 ? _cmds.Peek() : 0; } set { lock (_cmds) { if (value == 0) { if (_cmds.Count > 0) _cmds.Dequeue(); } else _cmds.Enqueue(value); } } }
        private readonly Queue<int> _cmds = new Queue<int>();

        public const int CmdExit = 1, CmdAskNow = 2, CmdClearMarks = 3;

        public const int CmdLegend = 4, CmdKeeperBase = 100; // keeper i is CmdKeeperBase + i
        private IntPtr _menu = IntPtr.Zero;

        /// <summary>Builds the review menu bar: Exit, Keep going or revert, Legend, and Keepers with a tick box per sample.</summary>
        public void SetReviewMenu(string[] keeperLabels, bool[] ticked)
        {
            if (Plain) { Win32.SetMenu(Handle, IntPtr.Zero); return; }
            IntPtr bar = Win32.CreateMenu(), keep = Win32.CreatePopupMenu();
            for (int i = 0; i < keeperLabels.Length; i++)
                Win32.AppendMenu(keep, Win32.MF_STRING | (ticked[i] ? Win32.MF_CHECKED : 0), (IntPtr)(CmdKeeperBase + i), keeperLabels[i]);
            Win32.AppendMenu(keep, Win32.MF_SEPARATOR, IntPtr.Zero, null);
            Win32.AppendMenu(keep, Win32.MF_STRING, (IntPtr)CmdClearMarks, "Clear all keepers in this set");
            Win32.AppendMenu(bar, Win32.MF_STRING, (IntPtr)CmdExit, "Exit");
            Win32.AppendMenu(bar, Win32.MF_STRING, (IntPtr)CmdAskNow, "Keep going or revert...");
            Win32.AppendMenu(bar, Win32.MF_POPUP, keep, "Keepers");
            Win32.AppendMenu(bar, Win32.MF_STRING, (IntPtr)CmdLegend, "Legend");
            IntPtr scale = Win32.CreatePopupMenu();
            for (int i = 0; i < ScalePercents.Length; i++)
                Win32.AppendMenu(scale, Win32.MF_STRING | (Math.Abs(ScalePercents[i] - Input.Scale * 100) < 1 ? Win32.MF_CHECKED : 0), (IntPtr)(CmdScaleBase + i), ScalePercents[i] + "%" + (ScalePercents[i] < 100 ? " (faster, softer)" : ScalePercents[i] > 100 ? " (sharper, slower)" : " (the window's own size)"));
            Win32.AppendMenu(bar, Win32.MF_POPUP, scale, "Render scale");
            Win32.SetMenu(Handle, bar);
            if (_menu != IntPtr.Zero) Win32.DestroyMenu(_menu);
            _menu = bar;
            Win32.DrawMenuBar(Handle);
        }

        public const int CmdAbout = 200, CmdReadme = 201, CmdCredits = 202, CmdScaleHud = 203, CmdInvertX = 204, CmdInvertY = 205, CmdHowItWorks = 206, CmdPause = 207, CmdFps = 208, CmdShot = 209, CmdRecord = 210, CmdTour = 211, CmdLanding = 212, CmdAlwaysDay = 213, CmdStats = 214, CmdDocs = 215, CmdCompared = 216, CmdElements = 217, CmdGravity = 230, CmdClipBase = 220, CmdMark = 231, CmdWaypoints = 232, CmdFlyBase = 300, CmdUnmarkBase = 500;   // bookmark i (from 0): CmdFlyBase + i to fly to it, CmdUnmarkBase + i to let it go   // clip size d (1 full, 2 half, 4 quarter) is CmdClipBase + d
        /// <summary>Whether a clip is being recorded, and the panoramic tour is playing (ticked in the View menu).</summary>
        public static bool Recording, Touring;
        /// <summary>Gravity on (the Time menu): off, every body goes straight on at its speed, every star is blown apart by its own pressure, a galaxy's stars fly off (content/physics.unt @law gravity-off).</summary>
        public static bool GravityOn = true;
        /// <summary>The landing page is up (the game's own close button then quits from it); and its close was pressed.</summary>
        public static volatile bool LandingOpen, CloseAsked;
        /// <summary>Frames a second, measured over the last half second or so (shown on screen when View > Show FPS is on).</summary>
        public static double Fps;
        public const int CmdTimeBase = 90;    // time speed i is CmdTimeBase + i
        public static string[] TimeNames = new string[0]; public static int TimeStep;
        /// <summary>The preview's menu bar: Exit; View (the scale on screen, render scale); Help (Readme, Credits, About).</summary>
        /// <summary>The bookmarks' names, for the Bookmarks menu, and whether the waypoints are shown.</summary>
        public static List<string> Bookmarks = new List<string>(); public static bool Waypoints = true;
        /// <summary>The game as a player sees it: no menu bar and a plain title (its own screen does all of it).</summary>
        public static bool Plain { get; set; }
        /// <summary>One item of the world's menu: a label, its command (0: none, a note or a heading), ticked or not, greyed, a line
        /// between groups, or a menu of its own. The one list both the Windows menu bar and the HUD's own menu are made from.</summary>
        public sealed class MenuItem
        {
            public string Label = ""; public int Cmd; public bool Checked, Disabled, Separator; public List<MenuItem> Children;
            public static MenuItem Sep() { return new MenuItem { Separator = true }; }
            public static MenuItem Of(string label, List<MenuItem> children) { return new MenuItem { Label = label, Children = children }; }
            public static MenuItem Do(string label, int cmd, bool ticked = false) { return new MenuItem { Label = label, Cmd = cmd, Checked = ticked }; }
            public static MenuItem Note(string label) { return new MenuItem { Label = label, Disabled = true }; }
        }
        /// <summary>The world's menu as items: Exit, Start page, View, Time, Bookmarks, Help (ticks as they are now).</summary>
        public List<MenuItem> WorldMenu(bool scaleOn)
        {
            var view = new List<MenuItem>(); var help = new List<MenuItem>(); var scale = new List<MenuItem>();
            view.Add(MenuItem.Do("Scale on screen\tH", CmdScaleHud, scaleOn));
            for (int i = 0; i < ScalePercents.Length; i++)
                scale.Add(MenuItem.Do(ScalePercents[i] + "%" + (ScalePercents[i] < 100 ? " (faster, softer)" : ScalePercents[i] > 100 ? " (sharper, slower)" : " (the window's own size)"), CmdScaleBase + i, Math.Abs(ScalePercents[i] - Input.Scale * 100) < 1));
            view.Add(MenuItem.Of("Render scale", scale));
            var gpuMenu = new List<MenuItem>();
            if (GpuName.Length > 0) { gpuMenu.Add(MenuItem.Note(GpuName + (GpuMB > 0 ? ", " + GpuMB + " MB" : ""))); gpuMenu.Add(MenuItem.Sep()); }
            for (int i = 0; i < GpuPercents.Length; i++)
                gpuMenu.Add(MenuItem.Do(GpuPercents[i] + "%" + (GpuPercents[i] <= 25 ? " (light)" : GpuPercents[i] <= 50 ? " (balanced)" : GpuPercents[i] < 90 ? " (high)" : " (the most: never more than 90%)"), CmdGpuBase + i, Math.Abs(GpuPercents[i] - GpuUse * 100) < 1));
            gpuMenu.Add(MenuItem.Sep());
            gpuMenu.Add(MenuItem.Note("now: card " + (int)Math.Round(GpuBusy * 100) + "% busy, detail " + (int)Math.Round(Detail * 100) + "%"));
            view.Add(MenuItem.Of("GPU use", gpuMenu));
            var timeMenu = new List<MenuItem>();
            timeMenu.Add(MenuItem.Do("Always day (no night on the worlds)", CmdAlwaysDay, Settings.Get("always-day", true)));
            timeMenu.Add(MenuItem.Do("Gravity (off: every body straight on at its speed, every star blown apart by its own pressure, a galaxy's stars flung off)", CmdGravity, GravityOn));
            timeMenu.Add(MenuItem.Do("Pause\tSpace", CmdPause, TimeStep == 0));
            timeMenu.Add(MenuItem.Sep());
            for (int i = 1; i < TimeNames.Length; i++) timeMenu.Add(MenuItem.Do(TimeNames[i], CmdTimeBase + i, TimeStep == i));
            timeMenu.Add(MenuItem.Sep());
            timeMenu.Add(MenuItem.Note("slower: ,   faster: ."));
            view.Add(MenuItem.Sep());
            view.Add(MenuItem.Do("Show FPS (frames a second)", CmdFps, Settings.Get("show-fps", true)));
            view.Add(MenuItem.Do("Show GPU and CPU stats (time a frame, cores, memory)", CmdStats, Settings.Get("show-stats", true)));
            view.Add(MenuItem.Sep());
            view.Add(MenuItem.Do("Panoramic tour (galaxies down to the quarks)\tT", CmdTour, Touring));
            view.Add(MenuItem.Do("The periodic table (all 118 elements, each as it really is; Escape comes back)", CmdElements));
            view.Add(MenuItem.Do("Screenshot (PNG, in captures)\tF12", CmdShot));
            view.Add(MenuItem.Do("Record a clip (a .cdf97w in captures: its front man plays in any video player, its equations inside)\tF9", CmdRecord, Recording));
            {
                // the clip's size against the screen: full (4K on a 4K screen), half or a quarter (a quarter of the pixels, about a quarter of the file)
                var clipMenu = new List<MenuItem>(); int cd = Universe.Render.ClipWriters.Down;
                int[] downs = { 1, 2, 4 }; string[] names = new[] { "Full: the screen's size (4K on a 4K screen)", "Half: half the width and height (about a quarter of the pixels)", "Quarter: a quarter each way (about a sixteenth)" };
                for (int i = 0; i < downs.Length; i++) clipMenu.Add(MenuItem.Do(names[i], CmdClipBase + downs[i], cd == downs[i]));
                view.Add(MenuItem.Of("Clip size", clipMenu));
            }
            var dragMenu = new List<MenuItem>();
            for (int i = 1; i <= 10; i++) dragMenu.Add(MenuItem.Do(i + "x" + (i == 1 ? " (the view moves with the mouse exactly)" : i == 4 ? " (the usual)" : ""), CmdDragBase + i, DragSpeed == i));
            view.Add(MenuItem.Of("Drag speed (look and turn)", dragMenu));
            view.Add(MenuItem.Do("Invert left-right drag", CmdInvertX, Settings.Get("invert-left-right", false)));
            view.Add(MenuItem.Do("Invert up-down drag", CmdInvertY, Settings.Get("invert-up-down", false)));
            help.Add(MenuItem.Do("Documents: what's here", CmdDocs));
            help.Add(MenuItem.Sep());
            help.Add(MenuItem.Do("Readme", CmdReadme));
            help.Add(MenuItem.Do("How it works (waveform, infinite zoom)", CmdHowItWorks));
            help.Add(MenuItem.Do("Against the field (size, scope, performance)", CmdCompared));
            help.Add(MenuItem.Do("Credits", CmdCredits));
            help.Add(MenuItem.Sep());
            help.Add(MenuItem.Do("About " + Universe.Shell.PreviewText.AppName, CmdAbout));
            // the bookmarks: keep the view, fly to any kept one, let one go, the waypoints on screen
            var marks = new List<MenuItem>(); var letGo = new List<MenuItem>();
            marks.Add(MenuItem.Do("Keep this view as a bookmark\tM", CmdMark));
            marks.Add(MenuItem.Do("Show waypoints (every bookmark ringed where it lies)", CmdWaypoints, Waypoints));
            if (Bookmarks.Count > 0) marks.Add(MenuItem.Sep());
            for (int i = 0; i < Bookmarks.Count && i < 200; i++)
            {
                marks.Add(MenuItem.Do("Fly to " + (i + 1) + ". " + Bookmarks[i] + (i < 9 ? "\t" + (i + 1) : ""), CmdFlyBase + i));
                letGo.Add(MenuItem.Do((i + 1) + ". " + Bookmarks[i], CmdUnmarkBase + i));
            }
            if (Bookmarks.Count > 0) marks.Add(MenuItem.Of("Let a bookmark go", letGo));
            return new List<MenuItem>
            {
                MenuItem.Do("Exit", CmdExit), MenuItem.Do("Start page", CmdLanding),   // back to the landing page: a new seed, the tour, the clips
                MenuItem.Of("View", view), MenuItem.Of("Time", timeMenu), MenuItem.Of("Bookmarks", marks), MenuItem.Of("Help", help),
            };
        }
        // the items as a Windows menu (a bar, or a pop-up of a bar)
        private static IntPtr ToWin32(List<MenuItem> items, bool bar)
        {
            IntPtr m = bar ? Win32.CreateMenu() : Win32.CreatePopupMenu();
            foreach (var it in items)
            {
                if (it.Separator) Win32.AppendMenu(m, Win32.MF_SEPARATOR, IntPtr.Zero, null);
                else if (it.Children != null) Win32.AppendMenu(m, Win32.MF_POPUP, ToWin32(it.Children, false), it.Label);
                else Win32.AppendMenu(m, Win32.MF_STRING | (it.Checked ? Win32.MF_CHECKED : 0) | (it.Disabled ? 0x1u : 0), (IntPtr)it.Cmd, it.Label);
            }
            return m;
        }
        public void SetWorldMenu(bool scaleOn)
        {
            if (Plain) { Win32.SetMenu(Handle, IntPtr.Zero); return; }
            IntPtr bar = ToWin32(WorldMenu(scaleOn), true);
            Win32.SetMenu(Handle, bar);
            if (_menu != IntPtr.Zero) Win32.DestroyMenu(_menu);
            _menu = bar;
            Win32.DrawMenuBar(Handle);
        }

        /// <summary>A Windows pop-up with just an OK button.</summary>
        public void Tell(string text, string caption)
        {
            InSizeMove = true;
            try { Win32.MessageBoxTimeout(Handle, text, caption, Win32.MB_OK | Win32.MB_ICONINFORMATION | Win32.MB_TOPMOST, 0, 0xFFFFFFFF); }
            finally { InSizeMove = false; }
        }

        /// <summary>A Windows pop-up with Yes and No buttons. Returns Win32.IDYES, another button id, or Win32.MB_TIMEDOUT.
        /// The game is held still while it is open, so the watchdog is told to wait.</summary>
        public int Ask(string text, string caption, uint seconds)
        {
            InSizeMove = true;
            try { return Win32.MessageBoxTimeout(Handle, text, caption, Win32.MB_YESNO | Win32.MB_ICONQUESTION | Win32.MB_TOPMOST, 0, seconds * 1000); }
            finally { InSizeMove = false; }
        }
        public static volatile bool InSizeMove; // the game is held still on purpose: window moved or resized, or a pop-up is open
        public static volatile bool InMenu;     // a menu is open: Windows runs its own loop while it is, and the game's main loop waits (not a hang)
        public static volatile int ModalIdleTick;
        /// <summary>When the last menu opened or closed (for the log of a safety exit).</summary>
        public static volatile string LastMenuNote; // the clock's last tick inside any modal loop of Windows' (a menu, a dialog, a message box): WM_ENTERIDLE comes while one waits

        /// <summary><paramref name="quiet"/>: a short automatic check. It opens small in the bottom-right corner and does not
        /// take the keyboard, so it never gets in the way of the window the player is using.</summary>
        /// <param name="native">Open as a normal window covering the whole screen at its own resolution (no display change), for checks at the size the player plays at; it does not take the keyboard.</param>
        public Window(string title, int width, int height, bool quiet = false, bool native = false)
        {
            _proc = OnMessage;
            IntPtr instance = Win32.GetModuleHandle(null);
            var wc = new Win32.WNDCLASSEX
            {
                cbSize = (uint)Marshal.SizeOf(typeof(Win32.WNDCLASSEX)),
                style = Win32.CS_HREDRAW | Win32.CS_VREDRAW,
                lpfnWndProc = _proc,
                hInstance = instance,
                hCursor = Win32.LoadCursor(IntPtr.Zero, (IntPtr)Win32.IDC_ARROW),
                lpszClassName = ClassName
            };
            Win32.OwnIcons(out wc.hIcon, out wc.hIconSm);                                   // its own icon in the title bar and the taskbar
            wc.hbrBackground = GetStockObject(4);                                          // black from the first moment (before the card draws its first frame), never a white box
            if (Win32.RegisterClassEx(ref wc) == 0)
                throw new InvalidOperationException("RegisterClassEx failed: " + Marshal.GetLastWin32Error());

            int x = Win32.CW_USEDEFAULT, y = Win32.CW_USEDEFAULT;
            if (native)
            {
                width = Win32.GetSystemMetrics(0); height = Win32.GetSystemMetrics(1); x = 0; y = 0; quiet = true;
            }
            else if (quiet)
            {
                int sw = Win32.GetSystemMetrics(0), sh = Win32.GetSystemMetrics(1);   // the screen size
                width = 640; height = 360; x = sw - width - 8; y = sh - height - 56;
            }
            // (WS_EX_APPWINDOW, 0x40000: always a taskbar button, so it minimizes to the taskbar like any program; a no-activate window
            // without it had minimized to a little title box of its own above the taskbar)
            Handle = Win32.CreateWindowEx((quiet ? Win32.WS_EX_NOACTIVATE : 0u) | 0x40000u, ClassName, title, Win32.WS_OVERLAPPEDWINDOW | (quiet ? 0u : Win32.WS_VISIBLE),
                x, y, width, height,
                IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
            if (Handle == IntPtr.Zero)
                throw new InvalidOperationException("CreateWindowEx failed: " + Marshal.GetLastWin32Error());

            // normal play opens maximized, so the game draws at the screen's full resolution (still a window: display settings untouched)
            Win32.ShowWindow(Handle, quiet ? Win32.SW_SHOWNOACTIVATE : Win32.SW_SHOWMAXIMIZED);
            IsOpen = true;
        }

        /// <summary>Handles every waiting Windows message. Returns false once the window has closed.</summary>
        public bool Pump()
        {
            Win32.MSG msg;
            while (Win32.PeekMessage(out msg, IntPtr.Zero, 0, 0, Win32.PM_REMOVE))
            {
                if (msg.message == Win32.WM_QUIT) { IsOpen = false; break; }
                if (DocViewer.PreTranslate(ref msg)) continue;                        // the document viewer's own keys
                Win32.TranslateMessage(ref msg);
                Win32.DispatchMessage(ref msg);
            }
            return IsOpen;
        }

        public void SetTitle(string title) { Win32.SetWindowText(Handle, Plain ? Universe.Shell.PreviewText.AppName : title); }

        public void Close()
        {
            if (Handle != IntPtr.Zero) Win32.DestroyWindow(Handle);
        }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        /// <summary>True while this window is the one at the front (has the keyboard).</summary>
        public bool Foreground { get { return Handle != IntPtr.Zero && GetForegroundWindow() == Handle; } }
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")] private static extern IntPtr SetCapture(IntPtr h);
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        private IntPtr OnMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            // a click anywhere in the window brings it to the front and gives it the keyboard (never left behind other windows
            // after a click on it), and Windows' question "may I activate you on this click?" is answered yes outright
            if (msg == 0x21 /* WM_MOUSEACTIVATE */) return (IntPtr)1;   // MA_ACTIVATE
            if ((msg == Win32.WM_LBUTTONDOWN || msg == Win32.WM_RBUTTONDOWN || msg == 0x207 /* WM_MBUTTONDOWN */) && GetForegroundWindow() != hWnd) { BringWindowToTop(hWnd); SetForegroundWindow(hWnd); }
            // the mouse held by this window while a button is down (a drag that leaves the window still ends here when the button comes
            // up, never left stuck down), let go when the last button is
            if (msg == Win32.WM_LBUTTONDOWN || msg == Win32.WM_RBUTTONDOWN || msg == 0x207) SetCapture(hWnd);
            else if ((msg == Win32.WM_LBUTTONUP || msg == Win32.WM_RBUTTONUP || msg == 0x208) && ((long)wParam & 0x13) == 0) ReleaseCapture();   // (MK_LBUTTON, MK_RBUTTON, MK_MBUTTON all up)
            else if (msg == 0x215 /* WM_CAPTURECHANGED */) { Input.ReleaseButtons(); }   // (the capture taken away, a dialog or Alt+Tab: the buttons let go)
            if (Input.OnMessage(msg, wParam, lParam)) return IntPtr.Zero;
            if (msg == Win32.WM_SIZE) Resized = true;
            if (msg == Win32.WM_COMMAND) { MenuCommand = (int)((long)wParam & 0xFFFF); return IntPtr.Zero; }
            if (msg == Win32.WM_ENTERSIZEMOVE) InSizeMove = true;
            if (msg == Win32.WM_EXITSIZEMOVE) InSizeMove = false;
            if (msg == 0x211) { InMenu = true; ModalIdleTick = Environment.TickCount; LastMenuNote = "a menu opened at " + DateTime.Now.ToString("HH:mm:ss"); Universe.Program.WriteLog("menu opened"); }      // WM_ENTERMENULOOP: a menu held open is not a hang (the watchdog had shut the program down after six seconds of one)
            if (msg == 0x212) { InMenu = false; LastMenuNote = "the last menu closed at " + DateTime.Now.ToString("HH:mm:ss"); Universe.Program.WriteLog("menu closed"); }                                                 // WM_EXITMENULOOP
            if (msg == 0x121) ModalIdleTick = Environment.TickCount;                           // WM_ENTERIDLE: inside a menu's, a dialog's or a message box's own loop, waiting on the user
            if (msg == 0x10 && LandingOpen) { CloseAsked = true; return IntPtr.Zero; }
            if (msg == 0x10) Universe.Program.WriteLog("the window was asked to close (its close button, Alt+F4, or Windows)");   // the window's own close while the landing page is up: Quit
            if (msg == Win32.WM_DESTROY)
            {
                Win32.PostQuitMessage(0);
                return IntPtr.Zero;
            }
            return Win32.DefWindowProc(hWnd, msg, wParam, lParam);
        }
    }
}
