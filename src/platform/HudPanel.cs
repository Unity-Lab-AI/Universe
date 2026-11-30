// Universe · platform · the HUD's panels: framed windows of the 2D layer (our own frosted glass, a cyan edge, a gold title, our own
// font and icons; the same look as the game's screen), each holding one live text. A panel is dragged by any part of it, hidden by
// its close button, sized to its text (wrapped at its widest), and kept inside the screen; everything is laid out for a screen 1080
// pixels high and scaled to the real one. Its place and whether it is shown are kept in the settings, so the screen comes back as it
// was left. A HUD button is a framed button with an icon or a label; the HUD's menu is columns of items that open to the right.
using System;
using System.Collections.Generic;
using Universe.Render;

namespace Universe.Platform
{
    /// <summary>The HUD's look: deep glass, a cyan edge, a gold title, warm ivory words (readable over black space and bright ground).</summary>
    internal static class HudLook
    {
        public const float BackR = 0.015f, BackG = 0.03f, BackB = 0.07f;
        public const float EdgeR = 0.25f, EdgeG = 0.85f, EdgeB = 1.0f;
        public const float GoldR = 1.0f, GoldG = 0.82f, GoldB = 0.38f;
        public const float TextR = 0.96f, TextG = 0.93f, TextB = 0.85f;
        /// <summary>The screen's scale: laid out for 1080 pixels high, grown or shrunk with the real screen.</summary>
        public static float S = 1;
        public static void Frame(Ui2D ui, float x, float y, float w, float h, float a, bool lit)
        {
            float sc = S, r = 12 * sc;
            ui.Glow(x, y + 5 * sc, w, h, r, 16 * sc, 0, 0, 0, 0.4f * a);                                           // its shadow
            if (lit) ui.Glow(x, y, w, h, r, 10 * sc, EdgeR, EdgeG, EdgeB, 0.2f * a);                                // under the mouse: a soft halo
            ui.Frost(x, y, w, h, r, 10 * sc, BackR, BackG, BackB, 0.5f * a);                                        // the picture behind, blurred
            ui.Gradient(x, y, w, h, r, 0.06f, 0.11f, 0.19f, 0.55f * a, BackR, BackG, BackB, 0.62f * a);                 // deep glass, lighter at the top
            ui.Gradient(x + 2 * sc, y + 2 * sc, w - 4 * sc, Math.Min(h * 0.4f, 48 * sc), r - 2 * sc, 1, 1, 1, 0.05f * a, 1, 1, 1, 0);   // its sheen
            ui.RoundRectLine(x, y, w, h, r, 1.2f * sc, EdgeR, EdgeG, EdgeB, (lit ? 0.6f : 0.38f) * a);              // its edge
        }
        /// <summary>Words wrapped to a width: each line of the text broken at spaces to fit.</summary>
        public static List<string> Wrap(Ui2D ui, string text, float size, float maxW)
        {
            var o = new List<string>();
            foreach (var raw in (text ?? "").Split('\n'))
            {
                string line = raw.TrimEnd(); if (ui.Measure(line, size) <= maxW) { o.Add(line); continue; }
                string cur = "";
                foreach (var word in line.Split(' '))
                {
                    string t = cur.Length == 0 ? word : cur + " " + word;
                    if (cur.Length > 0 && ui.Measure(t, size) > maxW) { o.Add(cur); cur = "  " + word; } else cur = t;
                }
                if (cur.Length > 0) o.Add(cur);
            }
            return o;
        }
    }

    /// <summary>A panel of the HUD: a framed window with a gold title and one live text, dragged by any part of it, hidden by its
    /// close button, its place and showing kept in the settings (hud.ID.x, .y, .on).</summary>
    internal sealed class HudPanel : Widget
    {
        public string Title = ""; public Func<string> Source;
        /// <summary>Its place at a 1080-high screen, from its anchor (kept); its widest line before the words wrap (pixels at 1080).</summary>
        public float BaseX, BaseY, MaxW = 520, SizePx = 17;
        /// <summary>Whether it is shown (kept), apart from having nothing to say now (then it is not drawn at all).</summary>
        public bool On = true; public bool Empty { get; private set; }
        /// <summary>Its place or its showing changed (dragged, closed): the HUD keeps it.</summary>
        public bool Changed;
        private float _defX, _defY; private bool _defOn; private List<string> _lines = new List<string>(); private readonly HudButton _close;
        public HudPanel(string id, string title, Func<string> source, Anchor anchor, float x, float y, bool on = true)
        {
            Id = id; Title = title; Source = source; Anchor = anchor; _defX = x; _defY = y; _defOn = on; Draggable = true;
            BaseX = Settings.Get("hud." + id + ".x", (int)x); BaseY = Settings.Get("hud." + id + ".y", (int)y); On = Settings.Get("hud." + id + ".on", on);
            _close = Add(new HudButton { Icon = "close", Anchor = Anchor.TopRight, Tip = "hide this panel (the menu's Panels brings it back)" });
            _close.Clicked = w => { On = false; Changed = true; };
        }
        /// <summary>Back to where it first was, shown.</summary>
        public void Reset() { BaseX = _defX; BaseY = _defY; On = _defOn; Changed = true; }
        /// <summary>Keeps its place and showing in the settings (written once, by the HUD, when the mouse lets go).</summary>
        public void Keep() { Settings.Put("hud." + Id + ".x", (int)Math.Round(BaseX)); Settings.Put("hud." + Id + ".y", (int)Math.Round(BaseY)); Settings.Put("hud." + Id + ".on", On); Changed = false; }
        internal override void DragBy(float dx, float dy) { BaseX += dx / HudLook.S; BaseY += dy / HudLook.S; Changed = true; }
        protected override void Measure(Ui2D ui)
        {
            float s = HudLook.S, pad = 12 * s, size = SizePx * s, tsize = 14 * s;
            string text = ""; if (Source != null) { try { text = Source() ?? ""; } catch (Exception ex) { text = "(" + ex.Message + ")"; } }
            Empty = text.Trim().Length == 0; Visible = On && !Empty;
            _lines = HudLook.Wrap(ui, text, size, MaxW * s);
            float w = ui.Measure(Title.ToUpperInvariant(), tsize, UiWeight.Bold, 1.5f * s) + 40 * s;
            foreach (var l in _lines) w = Math.Max(w, ui.Measure(l, size));
            Width = w + 2 * pad; Height = pad + tsize * 1.4f + _lines.Count * ui.LineHeight(size) + pad;
            OffsetX = BaseX * s; OffsetY = BaseY * s;
            _close.Width = _close.Height = 22 * s; _close.OffsetX = -6 * s; _close.OffsetY = 6 * s;
            // never past the screen's edges: wherever its anchor and a drag put it, pulled back inside (a margin of 8 at 1080)
            if (Parent != null && Parent.Width > 0)
            {
                float pw = Parent.Width, ph = Parent.Height, m = 8 * s, ax = 0, ay = 0;
                switch (Anchor) { case Anchor.Top: ax = (pw - Width) / 2; break; case Anchor.TopRight: ax = pw - Width; break; case Anchor.Left: ay = (ph - Height) / 2; break; case Anchor.Centre: ax = (pw - Width) / 2; ay = (ph - Height) / 2; break; case Anchor.Right: ax = pw - Width; ay = (ph - Height) / 2; break; case Anchor.BottomLeft: ay = ph - Height; break; case Anchor.Bottom: ax = (pw - Width) / 2; ay = ph - Height; break; case Anchor.BottomRight: ax = pw - Width; ay = ph - Height; break; }
                float x = ax + OffsetX, y = ay + OffsetY;
                if (x + Width > pw - m) OffsetX -= x + Width - (pw - m); if (ax + OffsetX < m) OffsetX = m - ax;
                if (y + Height > ph - m) OffsetY -= y + Height - (ph - m); if (ay + OffsetY < m) OffsetY = m - ay;
            }
        }
        protected override void Draw(Ui2D ui, float alpha)
        {
            float s = HudLook.S, pad = 12 * s, size = SizePx * s, tsize = 14 * s;
            HudLook.Frame(ui, X, Y, Width, Height, alpha, Hovered);
            ui.Text(X + pad, Y + pad - 2 * s, Title.ToUpperInvariant(), tsize, HudLook.GoldR, HudLook.GoldG, HudLook.GoldB, alpha, UiWeight.Bold, 1.5f * s);
            float y = Y + pad + tsize * 1.4f;
            foreach (var l in _lines) { ui.Text(X + pad, y, l, size, HudLook.TextR, HudLook.TextG, HudLook.TextB, alpha); y += ui.LineHeight(size); }
        }
        protected override bool HitsSelf { get { return true; } }
    }

    /// <summary>A framed button of the HUD: an icon or a label (or both), lit under the mouse, ticked or not.</summary>
    internal sealed class HudButton : Widget
    {
        public string Icon, Label = "", Tip = ""; public bool Ticked, Greyed, Opens; public float SizePx = 16;
        protected override void Measure(Ui2D ui)
        {
            float s = HudLook.S;
            if (Label.Length > 0 && Width <= 0) Width = ui.Measure(Label, SizePx * s) + (Icon != null ? 34 : 16) * s;
            if (Height <= 0) Height = (SizePx + 14) * s;
        }
        protected override void Draw(Ui2D ui, float alpha)
        {
            float s = HudLook.S, r = Math.Min(8 * s, Height / 2);
            if (Hovered && !Greyed) ui.RoundRect(X, Y, Width, Height, r, HudLook.EdgeR, HudLook.EdgeG, HudLook.EdgeB, 0.18f * alpha);
            float a = Greyed ? 0.45f * alpha : alpha, x = X + 8 * s;
            if (Ticked) ui.Circle(X + 9 * s, Y + Height / 2, 3.5f * s, HudLook.EdgeR, HudLook.EdgeG, HudLook.EdgeB, a);
            if (Ticked) x += 10 * s;
            if (Icon != null) { float isz = Math.Min(Height, 20 * s); ui.Icon(Icon, Label.Length > 0 ? x : X + (Width - isz) / 2, Y + (Height - isz) / 2, isz, HudLook.EdgeR, HudLook.EdgeG, HudLook.EdgeB, a); x += isz + 8 * s; }
            if (Label.Length > 0)
            {
                string lab = Label; int tab = lab.IndexOf('\t'); string key = tab >= 0 ? lab.Substring(tab + 1) : null; if (tab >= 0) lab = lab.Substring(0, tab);
                float sz = SizePx * s, ty = Y + (Height - sz * 1.25f) / 2 + 2 * s;
                ui.Text(x, ty, lab, sz, HudLook.TextR, HudLook.TextG, HudLook.TextB, a);
                if (key != null) { float kw = ui.Measure(key, sz * 0.85f); ui.Text(X + Width - kw - (Opens ? 26 : 10) * s, ty + sz * 0.1f, key, sz * 0.85f, HudLook.GoldR, HudLook.GoldG, HudLook.GoldB, a * 0.8f); }
                if (Opens) ui.Text(X + Width - 16 * s, ty, ">", sz, HudLook.GoldR, HudLook.GoldG, HudLook.GoldB, a);
            }
        }
        protected override bool HitsSelf { get { return !Greyed; } }
    }

    /// <summary>The HUD's menu: the world's menu items (Window.WorldMenu) as columns of buttons, a menu's own items opening in the column
    /// to its right; picking an item hands its command over and closes the menu.</summary>
    internal sealed class HudMenu : Widget
    {
        /// <summary>The items now (asked afresh each time the menu opens, so its ticks are as they are).</summary>
        public Func<List<Window.MenuItem>> Items = null;
        /// <summary>An item picked: its command.</summary>
        public Action<int> Picked = null;
        private readonly List<List<Window.MenuItem>> _cols = new List<List<Window.MenuItem>>();
        private readonly List<int> _open = new List<int>();
        public bool Open { get { return Visible; } }
        public HudMenu() { Visible = false; }
        public void Show() { _cols.Clear(); _open.Clear(); var top = Items != null ? Items() : new List<Window.MenuItem>(); _cols.Add(top); Visible = true; Rebuild(); }
        public void Hide() { Visible = false; Children.Clear(); }
        public void Toggle() { if (Visible) Hide(); else Show(); }
        // the columns as buttons: each column a framed strip, its items one under another
        private void Rebuild()
        {
            Children.Clear(); float s = HudLook.S, colX = 0, rowH = 30 * s, gap = 8 * s;
            for (int c = 0; c < _cols.Count; c++)
            {
                var col = _cols[c]; float w = 0;
                foreach (var it in col) if (!it.Separator) w = Math.Max(w, MeasureItem(it));
                w = Math.Min(Math.Max(w + 60 * s, 200 * s), 760 * s);
                float y = 10 * s; int ci = c;
                var back = new HudColumn { OffsetX = colX, OffsetY = 0, Width = w + 20 * s };
                Add(back);
                for (int i = 0; i < col.Count; i++)
                {
                    var it = col[i];
                    if (it.Separator) { y += 10 * s; continue; }
                    int ii = i;
                    var b = new HudButton { Label = it.Label, Ticked = it.Checked, Greyed = it.Disabled || (it.Cmd == 0 && it.Children == null), Opens = it.Children != null, OffsetX = colX + 10 * s, OffsetY = y, Width = w, Height = rowH };
                    if (it.Children != null) b.Clicked = x => { while (_cols.Count > ci + 1) _cols.RemoveAt(_cols.Count - 1); _cols.Add(it.Children); Rebuild(); };
                    else if (it.Cmd != 0) b.Clicked = x => { Hide(); if (Picked != null) Picked(it.Cmd); };
                    Add(b); y += rowH;
                }
                back.Height = y + 10 * s; colX += w + 20 * s + gap;
            }
            Width = colX; Height = 0; foreach (var ch in Children) Height = Math.Max(Height, ch.OffsetY + ch.Height);
        }
        private static Ui2D _ui;
        private float MeasureItem(Window.MenuItem it) { if (_ui == null) return it.Label.Length * 9 * HudLook.S; string l = it.Label.Replace('\t', ' '); return Math.Min(700 * HudLook.S, _ui.Measure(l, 16 * HudLook.S)); }
        protected override void Measure(Ui2D ui) { if (_ui == null) { _ui = ui; if (Visible) Rebuild(); } }
        protected override bool HitsSelf { get { return true; } }   // (the menu's own room takes the mouse: a click beside its items never falls to the world)
    }

    /// <summary>Nothing on screen: its owner's work done each frame before the rest is laid out (the HUD's places for the screen's size).</summary>
    internal sealed class HudTick : Widget
    {
        public Action Tick = null;
        protected override void Measure(Ui2D ui) { Width = Height = 0; if (Tick != null) Tick(); }
    }

    /// <summary>The backing of one of the menu's columns: the HUD's frame.</summary>
    internal sealed class HudColumn : Widget
    {
        protected override void Draw(Ui2D ui, float alpha) { HudLook.Frame(ui, X, Y, Width, Height, alpha, false); }
        protected override bool HitsSelf { get { return true; } }
    }
}
