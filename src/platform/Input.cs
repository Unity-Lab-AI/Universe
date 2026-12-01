// Universe · platform · keyboard and mouse, read from the window's own messages; and the actions: each thing the player does has a
// name, and the keys it is on are the player's to change (rebinding), saved as plain text.
using System;
using System.Collections.Generic;

namespace Universe.Platform
{
    internal sealed class Input
    {
        private readonly bool[] _down = new bool[256];
        private readonly bool[] _pressed = new bool[256];
        public int MouseX, MouseY, MouseDX, MouseDY;
        /// <summary>The render scale: mouse positions are given in the pixels the game draws, not the window's.</summary>
        public double Scale = 1;
        /// <summary>How far to zoom this frame, in notches (+ away from you). The real wheel's notches are not applied at once:
        /// they glide in over about a tenth of a second (<see cref="Glide"/>), and each counts for 0.7 of a step, so zooming is smooth and steady.</summary>
        public double Wheel;
        private double _pending;

        /// <summary>Adds wheel notches to glide in (the real wheel, and test runs).</summary>
        public void Notch(double n) { _pending += n * 0.7; }

        /// <summary>Lets this frame's share of the waiting notches through. <paramref name="fast"/>: eight times as fast (Ctrl held).</summary>
        public void Glide(double dt, bool fast)
        {
            double take = Math.Abs(_pending) < 0.02 ? _pending : _pending * (1 - Math.Exp(-dt * 12));
            _pending -= take; Wheel = take * (fast ? 8 : 1);
        }
        public bool LeftDown, RightDown, LeftClicked, RightClicked;
        /// <summary>Every mouse button taken as let go (the window lost the mouse: a dialog, Alt+Tab), so no drag is left stuck.</summary>
        public void ReleaseButtons() { LeftDown = false; RightDown = false; }
        private int _lastX, _lastY; private bool _haveLast;

        /// <summary>For test runs: act as if the key was just pressed.</summary>
        public void Press(int key) { if (key >= 0 && key < 256) { _pressed[key] = true; _byTest[key] = true; } }
        private readonly bool[] _byTest = new bool[256];
        /// <summary>True if this frame's press of the key came from a test run's --press, not the person at the keyboard.</summary>
        public bool ByTest(int key) { return key >= 0 && key < 256 && _byTest[key]; }

        public bool IsDown(int key) { return key >= 0 && key < 256 && _down[key]; }
        public bool WasPressed(int key) { return key >= 0 && key < 256 && _pressed[key]; }
        /// <summary>Takes a key's press this frame (a widget used it: nothing after it sees it).</summary>
        public void Consume(int key) { if (key >= 0 && key < 256) _pressed[key] = false; }
        /// <summary>The first key pressed on purpose this frame (for rebinding: the key the player chooses), or -1.</summary>
        public int FirstPressed() { for (int k = 1; k < 256; k++) if (_pressed[k] && Deliberate(k)) return k; return -1; }
        /// <summary>The player's actions on this keyboard: each by name, on keys the player may change.</summary>
        public Actions Actions { get { if (_actions == null) _actions = new Actions(this); return _actions; } }
        private Actions _actions;

        private readonly System.Text.StringBuilder _typed = new System.Text.StringBuilder();
        /// <summary>The characters typed this frame (printable only), in order; a text box takes them.</summary>
        public string Typed { get { return _typed.ToString(); } }
        /// <summary>Takes the typed characters away (a text box used them: nothing after it sees them).</summary>
        public void ConsumeTyped() { _typed.Clear(); }
        /// <summary>Call once at the start of each frame, after messages are pumped.</summary>
        public void EndFrame()
        {
            Array.Clear(_pressed, 0, 256); Array.Clear(_byTest, 0, 256);
            MouseDX = MouseDY = 0; Wheel = 0; LeftClicked = false; RightClicked = false; _typed.Clear();
        }

        /// <summary>Feeds one window message. Returns true if it was an input message.</summary>
        /// <summary>Timed test runs ignore the real keyboard and mouse, so the person at the computer is never disturbed by them, and never throws them off.</summary>
        public bool IgnoreReal;

        /// <summary>Edge pan: set each frame by the main loop (the window at the front, the view's size in game pixels) and by the
        /// widgets (the pointer over a panel, or a panel holding the mouse).</summary>
        public bool Foreground, OverPanel; public int ViewW, ViewH;
        /// <summary>The mouse at the window's edge pans the view as W A S D do: right and forward in -1..1 (forward at the top edge),
        /// zero unless the window is at the front, the pointer is over no panel, and the setting edge-pan is on (it is by default).
        /// The pan starts two hundredths of the view (at least 6 pixels) from the edge and is full at the edge.</summary>
        public void EdgePan(out double right, out double forward)
        {
            right = 0; forward = 0;
            if (IgnoreReal || !Foreground || OverPanel || LeftDown || RightDown || ViewW <= 0 || ViewH <= 0 || !Settings.Get("edge-pan", true)) return;
            double band = Math.Max(6, Math.Min(ViewW, ViewH) * 0.02);
            right = Edge(MouseX, ViewW, band); forward = -Edge(MouseY, ViewH, band);
        }
        private static double Edge(int p, int size, double band)
        {
            if (p < band) return -Math.Min(1, (band - p) / band);
            if (p > size - 1 - band) return Math.Min(1, (p - (size - 1 - band)) / band);
            return 0;
        }

        /// <summary>When the window last came to the front (Environment.TickCount): the click or keys that bring it back are not meant for the game.</summary>
        public int ActivatedAt = Environment.TickCount - 100000;
        /// <summary>Came to the front within the last half second.</summary>
        public bool JustActivated { get { return unchecked(Environment.TickCount - ActivatedAt) < 500; } }
        /// <summary>A key pressed on purpose for the game: not Shift, Ctrl, Alt, the Windows keys or Caps Lock on their own, not part
        /// of a shortcut held with Alt, Ctrl or a Windows key (Alt+Tab, Win+Shift+S), and not while the window is just coming to the front.</summary>
        public bool Deliberate(int k)
        {
            if (k == 0x10 || k == 0x11 || k == 0x12 || k == 0x14 || k == 0x5B || k == 0x5C || k == 0x5D || (k >= 0xA0 && k <= 0xA5)) return false;
            if (_down[0x11] || _down[0x12] || _down[0x5B] || _down[0x5C]) return false;
            return !JustActivated;
        }

        /// <summary>Holds the controls for this frame (while the universe is still being made at the start): nothing pressed, moved or held.</summary>
        public void Hold() { Array.Clear(_pressed, 0, 256); Array.Clear(_down, 0, 256); Wheel = 0; _pending = 0; MouseDX = MouseDY = 0; LeftClicked = RightClicked = false; LeftDown = RightDown = false; }

        public bool OnMessage(uint msg, IntPtr wParam, IntPtr lParam)
        {
            // coming to the front or leaving it: nothing held is carried over (a key let go in another window never sticks down)
            if (msg == 0x0006 /* WM_ACTIVATE */) { if (((long)wParam & 0xFFFF) != 0) ActivatedAt = Environment.TickCount; Array.Clear(_down, 0, 256); return false; }
            if (msg == 0x0008 /* WM_KILLFOCUS */) { Array.Clear(_down, 0, 256); return false; }
            if (IgnoreReal && (msg == Win32.WM_KEYDOWN || msg == Win32.WM_SYSKEYDOWN || msg == Win32.WM_MOUSEMOVE || msg == Win32.WM_LBUTTONDOWN || msg == Win32.WM_RBUTTONDOWN || msg == Win32.WM_MOUSEWHEEL)) return true;
            switch (msg)
            {
                case Win32.WM_KEYDOWN:
                case Win32.WM_SYSKEYDOWN:
                {
                    int k = (int)wParam.ToInt64() & 0xFF;
                    if (!_down[k]) _pressed[k] = true;
                    _down[k] = true;
                    return !(msg == Win32.WM_SYSKEYDOWN && k == 0x73);   // (Alt+F4 left to Windows, which closes the window as any program's; the review found it swallowed)
                }
                case Win32.WM_KEYUP:
                case Win32.WM_SYSKEYUP:
                    _down[(int)wParam.ToInt64() & 0xFF] = false; return true;
                case Win32.WM_MOUSEMOVE:
                {
                    long lp = lParam.ToInt64();
                    int x = (int)((short)(lp & 0xFFFF) * Scale), y = (int)((short)((lp >> 16) & 0xFFFF) * Scale);
                    if (_haveLast) { MouseDX += x - _lastX; MouseDY += y - _lastY; }
                    _lastX = MouseX = x; _lastY = MouseY = y; _haveLast = true; return true;
                }
                case 0x0102:                                                              // WM_CHAR: a character typed (the keyboard's own layout, shift and all)
                { int ch = (int)wParam.ToInt64(); if (ch >= 32 && ch != 127) _typed.Append((char)ch); return true; }
                case Win32.WM_LBUTTONDOWN: LeftDown = true; LeftClicked = true; return true;
                case Win32.WM_LBUTTONUP: LeftDown = false; return true;
                case Win32.WM_RBUTTONDOWN: RightDown = true; RightClicked = true; return true;
                case Win32.WM_RBUTTONUP: RightDown = false; return true;
                case Win32.WM_MOUSEWHEEL:
                    Notch((short)((wParam.ToInt64() >> 16) & 0xFFFF) / 120.0); return true;
            }
            return false;
        }
    }

    /// <summary>The player's actions: each a name (what the game asks for: "pause", "time-faster"), what it does in words, and the keys it
    /// is on (Windows' virtual key codes), its own defaults kept so it can go back to them. The game registers its actions; the player
    /// rebinds them; the bindings save and load as plain text, one action a line: name=key,key.</summary>
    internal sealed class Actions
    {
        private sealed class Act { public string Name, Says; public int[] Default, Keys; }
        private readonly SortedDictionary<string, Act> _acts = new SortedDictionary<string, Act>(StringComparer.Ordinal);
        private readonly Input _input;
        internal Actions(Input input) { _input = input; }

        /// <summary>Adds an action on its default keys (once; registering again keeps the player's keys, and only renews the words).</summary>
        public void Register(string name, string says, params int[] keys)
        {
            keys = keys ?? new int[0]; Act a;
            if (_acts.TryGetValue(name, out a)) { a.Says = says ?? ""; a.Default = (int[])keys.Clone(); return; }
            _acts[name] = new Act { Name = name, Says = says ?? "", Default = (int[])keys.Clone(), Keys = (int[])keys.Clone() };
        }
        /// <summary>Held down now (any of its keys).</summary>
        public bool Down(string name) { Act a; if (!_acts.TryGetValue(name, out a)) return false; foreach (int k in a.Keys) if (_input.IsDown(k)) return true; return false; }
        /// <summary>Pressed this frame, on purpose (any of its keys; not part of a shortcut held with Ctrl, Alt or a Windows key).</summary>
        public bool Pressed(string name) { Act a; if (!_acts.TryGetValue(name, out a)) return false; foreach (int k in a.Keys) if (_input.WasPressed(k) && _input.Deliberate(k)) return true; return false; }
        /// <summary>Puts an action on these keys (the player's choice), taking them off any other action they were on.</summary>
        public void Rebind(string name, params int[] keys)
        {
            Act a; if (!_acts.TryGetValue(name, out a)) return; var ks = keys ?? new int[0];
            foreach (var o in _acts.Values) if (!ReferenceEquals(o, a)) o.Keys = Array.FindAll(o.Keys, k => Array.IndexOf(ks, k) < 0);
            a.Keys = (int[])ks.Clone();
        }
        /// <summary>Back to its own default keys (or every action's, with no name).</summary>
        public void Reset(string name = null) { foreach (var a in _acts.Values) if (name == null || a.Name == name) a.Keys = (int[])a.Default.Clone(); }
        public IEnumerable<string> Names { get { return _acts.Keys; } }
        public string Says(string name) { Act a; return _acts.TryGetValue(name, out a) ? a.Says : ""; }
        public int[] KeysOf(string name) { Act a; return _acts.TryGetValue(name, out a) ? (int[])a.Keys.Clone() : new int[0]; }

        /// <summary>The bindings as text: one action a line, name=key,key (keys as their virtual key codes).</summary>
        public string Save()
        {
            var b = new System.Text.StringBuilder();
            foreach (var a in _acts.Values) b.Append(a.Name).Append('=').Append(string.Join(",", Array.ConvertAll(a.Keys, k => k.ToString(System.Globalization.CultureInfo.InvariantCulture)))).Append('\n');
            return b.ToString();
        }
        /// <summary>Takes bindings saved by Save (an action not registered yet is kept for when it is; a broken line is passed over).</summary>
        public void Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (var line0 in text.Split('\n'))
            {
                string line = line0.Trim(); int eq = line.IndexOf('='); if (eq <= 0) continue;
                string name = line.Substring(0, eq); var keys = new List<int>();
                foreach (var p in line.Substring(eq + 1).Split(',')) { int k; if (int.TryParse(p.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out k) && k > 0 && k < 256) keys.Add(k); }
                Act a; if (_acts.TryGetValue(name, out a)) a.Keys = keys.ToArray();
                else _acts[name] = new Act { Name = name, Says = "", Default = keys.ToArray(), Keys = keys.ToArray() };
            }
        }

        /// <summary>A key's name for the player (A, 7, F5, Space, Left, Page Up...).</summary>
        public static string KeyName(int k)
        {
            if ((k >= 0x30 && k <= 0x39) || (k >= 0x41 && k <= 0x5A)) return ((char)k).ToString();
            if (k >= 0x70 && k <= 0x87) return "F" + (k - 0x6F);
            if (k >= 0x60 && k <= 0x69) return "Num " + (k - 0x60);
            switch (k)
            {
                case 0x08: return "Backspace"; case 0x09: return "Tab"; case 0x0D: return "Enter"; case 0x10: return "Shift"; case 0x11: return "Ctrl"; case 0x12: return "Alt";
                case 0x13: return "Pause"; case 0x1B: return "Esc"; case 0x20: return "Space"; case 0x21: return "Page Up"; case 0x22: return "Page Down";
                case 0x23: return "End"; case 0x24: return "Home"; case 0x25: return "Left"; case 0x26: return "Up"; case 0x27: return "Right"; case 0x28: return "Down";
                case 0x2D: return "Insert"; case 0x2E: return "Delete"; case 0xBA: return ";"; case 0xBB: return "="; case 0xBC: return ","; case 0xBD: return "-";
                case 0xBE: return "."; case 0xBF: return "/"; case 0xC0: return "`"; case 0xDB: return "["; case 0xDC: return "\\"; case 0xDD: return "]"; case 0xDE: return "'";
            }
            return "Key " + k;
        }
    }

    /// <summary>High-resolution frame clock from Windows' performance counter.</summary>
    internal sealed class Clock
    {
        private readonly long _freq; private long _last; private readonly long _start;
        public double Delta { get; private set; }   // seconds since last Tick
        /// <summary>When above 0, every Tick moves the game on exactly this much (a clip being filmed: thirty frames a second, every
        /// one of them in the clip, however long each takes to draw and code).</summary>
        public double FixedStep;
        public double Total { get { long n; Win32.QueryPerformanceCounter(out n); return (n - _start) / (double)_freq; } }

        public Clock()
        {
            Win32.QueryPerformanceFrequency(out _freq);
            Win32.QueryPerformanceCounter(out _start); _last = _start;
        }

        public void Tick()
        {
            long now; Win32.QueryPerformanceCounter(out now);
            Delta = FixedStep > 0 ? FixedStep : Math.Min(0.25, (now - _last) / (double)_freq);
            _last = now;
        }
    }
}
