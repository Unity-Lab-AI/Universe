// Universe · platform · the widgets: everything on screen that is not the world is a widget in one tree (docs, the game's UI-DESIGN).
// Each is placed by an anchor on its parent (a corner, an edge's middle, or the middle) and an offset in pixels, sized in pixels, shown
// or hidden, faded by its own alpha (times its parent's), and drawn on the 2D layer (src/render/Ui2D.cs) after the world, parents before
// children, so later ones lie on top. Hit-testing finds the topmost visible widget under a point. The first piece: the tree, layout,
// drawing, hit-testing, and a widget of text (its text given, or read each frame from where it lives); then the mouse: a press over a
// widget focuses it and holds the mouse until it is let go (capture), a press moved four pixels drags (a Draggable widget moves with it),
// let go over a widget that takes it is a drop, else a click; the wheel over a widget is the widget's; keys go to the widget with the
// focus first. What a widget takes, the world never sees. The actions and their keys are Input.Actions. All our own.
using System;
using System.Collections.Generic;
using Universe.Render;

namespace Universe.Platform
{
    internal enum Anchor { TopLeft, Top, TopRight, Left, Centre, Right, BottomLeft, Bottom, BottomRight }

    internal class Widget
    {
        public string Id = "";
        /// <summary>Where it sits on its parent, and how far from there (pixels, right and down).</summary>
        public Anchor Anchor = Anchor.TopLeft; public float OffsetX, OffsetY;
        /// <summary>Its size in pixels (a widget may set its own in Measure).</summary>
        public float Width, Height;
        public bool Visible = true; public float Alpha = 1;
        public readonly List<Widget> Children = new List<Widget>();
        public Widget Parent { get; private set; }
        /// <summary>Where it is on screen now, after Layout (pixels, its top left).</summary>
        public float X { get; private set; }
        public float Y { get; private set; }

        public T Add<T>(T child) where T : Widget { if (child.Parent != null) child.Parent.Children.Remove(child); child.Parent = this; Children.Add(child); return child; }
        public void Remove(Widget child) { if (Children.Remove(child)) child.Parent = null; }

        /// <summary>Sets its own size before it is placed (a text widget: as wide as its text).</summary>
        protected virtual void Measure(Ui2D ui) { }

        internal void LayoutIn(Ui2D ui, float px, float py, float pw, float ph)
        {
            Measure(ui);
            float ax = 0, ay = 0;
            switch (Anchor)
            {
                case Anchor.Top: ax = (pw - Width) / 2; break;
                case Anchor.TopRight: ax = pw - Width; break;
                case Anchor.Left: ay = (ph - Height) / 2; break;
                case Anchor.Centre: ax = (pw - Width) / 2; ay = (ph - Height) / 2; break;
                case Anchor.Right: ax = pw - Width; ay = (ph - Height) / 2; break;
                case Anchor.BottomLeft: ay = ph - Height; break;
                case Anchor.Bottom: ax = (pw - Width) / 2; ay = ph - Height; break;
                case Anchor.BottomRight: ax = pw - Width; ay = ph - Height; break;
            }
            X = px + ax + OffsetX; Y = py + ay + OffsetY;
            foreach (var c in Children) c.LayoutIn(ui, X, Y, Width, Height);
        }

        /// <summary>Draws itself (the 2D layer, its alpha already its parents' times its own); its children follow.</summary>
        protected virtual void Draw(Ui2D ui, float alpha) { }

        internal void DrawTree(Ui2D ui, float alpha)
        {
            if (!Visible) return; float a = alpha * Alpha; if (a <= 0) return;
            Draw(ui, a);
            foreach (var c in Children) c.DrawTree(ui, a);
        }

        /// <summary>The topmost visible widget under a point (later children over earlier, children over their parent), or null.</summary>
        internal Widget HitTest(float x, float y)
        {
            if (!Visible) return null;
            for (int i = Children.Count - 1; i >= 0; i--) { var h = Children[i].HitTest(x, y); if (h != null) return h; }
            return x >= X && y >= Y && x < X + Width && y < Y + Height && HitsSelf ? this : null;
        }
        /// <summary>Whether it takes the mouse itself (a plain holder of others does not).</summary>
        protected virtual bool HitsSelf { get { return false; } }

        // ── the mouse ──
        /// <summary>Dragged by the mouse, it moves with it (its offset changes by how far the mouse goes).</summary>
        public bool Draggable { get; set; }
        /// <summary>Clicked (pressed and let go without dragging); and the wheel turned over it (notches, up positive).</summary>
        public Action<Widget> Clicked { get; set; }
        public Action<Widget, double> Wheeled { get; set; }
        /// <summary>Whether it takes a widget dropped on it (a hotbar takes a power), and what it does with it.</summary>
        public Func<Widget, bool> Accepts { get; set; }
        public Action<Widget> Dropped { get; set; }
        /// <summary>A key pressed while it has the focus (a virtual key code); true: it used it, and nothing after it (the world) sees it.</summary>
        public Func<Widget, int, bool> KeyPressed { get; set; }
        /// <summary>It has the focus (the last widget pressed): what keys are routed to, once actions come.</summary>
        public bool Focused { get; internal set; }
        /// <summary>The mouse is over it (it is the topmost widget there), set each frame by the routing.</summary>
        public bool Hovered { get; internal set; }
        internal virtual void DragBy(float dx, float dy) { OffsetX += dx; OffsetY += dy; }
        internal Widget HitTestExcept(float x, float y, Widget not)
        {
            if (!Visible || ReferenceEquals(this, not)) return null;
            for (int i = Children.Count - 1; i >= 0; i--) { var h = Children[i].HitTestExcept(x, y, not); if (h != null) return h; }
            return x >= X && y >= Y && x < X + Width && y < Y + Height && (HitsSelf || Accepts != null) ? this : null;
        }
    }

    /// <summary>An image (one the 2D layer keeps: Ui2D.AddImage), drawn at its widget's size, times its tint: an icon, a power's picture.</summary>
    internal sealed class ImageWidget : Widget
    {
        public int Image = -1; public float R = 1, G = 1, B = 1;
        protected override void Draw(Ui2D ui, float alpha) { ui.Image(X, Y, Width, Height, Image, R, G, B, alpha); }
        protected override bool HitsSelf { get { return true; } }
    }

    /// <summary>A panel: a backing of colour that holds other widgets (a hotbar, a window), sized by its own Width and Height.</summary>
    internal sealed class PanelWidget : Widget
    {
        public float R = 0.02f, G = 0.03f, B = 0.06f, A = 0.6f;
        protected override void Draw(Ui2D ui, float alpha) { ui.Quad(X, Y, Width, Height, R, G, B, A * alpha); }
        protected override bool HitsSelf { get { return true; } }
    }

    /// <summary>A line of text: given, or read each frame from <see cref="Source"/> (the game's live values), in its colour and size.</summary>
    internal sealed class TextWidget : Widget
    {
        public string Text = ""; public Func<string> Source;
        public float SizePx = 20; public float R = 1, G = 1, B = 1;
        /// <summary>A backing behind it (alpha 0: none), and the room round the text inside it (pixels).</summary>
        public float BackR = 0.02f, BackG = 0.03f, BackB = 0.06f, BackA; public float Pad = 0;
        private string _now = "";
        protected override void Measure(Ui2D ui)
        {
            string s = Text; if (Source != null) { try { s = Source() ?? ""; } catch { s = "?"; } }
            _now = s ?? ""; Width = ui.Measure(_now, SizePx) + 2 * Pad; Height = SizePx + 2 * Pad;
        }
        protected override void Draw(Ui2D ui, float alpha)
        {
            if (BackA > 0) ui.Quad(X, Y, Width, Height, BackR, BackG, BackB, BackA * alpha);
            ui.Text(X + Pad, Y + Pad, _now, SizePx, R, G, B, alpha);
        }
        protected override bool HitsSelf { get { return true; } }
    }

    /// <summary>The whole screen's tree: its root holds every widget, laid out to the screen and drawn on the 2D layer each frame.</summary>
    internal sealed class WidgetRoot
    {
        public readonly Widget Root = new Widget { Id = "root" };
        public T Add<T>(T w) where T : Widget { return Root.Add(w); }
        /// <summary>Places every widget for a screen this size, and draws them (call between Ui2D.Begin and End).</summary>
        public void LayoutAndDraw(Ui2D ui, int w, int h)
        {
            Root.Width = w; Root.Height = h; Root.LayoutIn(ui, 0, 0, w, h);
            Root.DrawTree(ui, 1);
        }
        public Widget HitTest(float x, float y) { return Root.HitTest(x, y); }

        // the mouse's state between frames: who holds it, where the press began, whether it has become a drag
        private Widget _held, _focus; private bool _wasDown, _dragging; private int _pressX, _pressY, _lastX, _lastY;
        /// <summary>The widget with the focus (null: the world has it).</summary>
        public Widget Focus { get { return _focus; } }
        /// <summary>True while a widget holds the mouse (pressed on it and not yet let go).</summary>
        public bool Holding { get { return _held != null; } }
        /// <summary>Where the mouse is (pixels, from the top left), set each frame by Route; and the widget it is over (null: none).</summary>
        public int MouseX { get; private set; }
        public int MouseY { get; private set; }
        public Widget Hover { get; private set; }

        /// <summary>Gives the mouse to the widgets first, each frame before the world: whatever a widget takes is cleared from the input,
        /// so the world never acts on it (a press, a drag, a click, the wheel over a widget). True when the widgets took anything.</summary>
        public bool Route(Input input)
        {
            if (input == null) return false;
            int mx = input.MouseX, my = input.MouseY; bool down = input.LeftDown, took = false;
            var over = HitTest(mx, my); MouseX = mx; MouseY = my;
            if (!ReferenceEquals(over, Hover)) { if (Hover != null) Hover.Hovered = false; Hover = over; if (over != null) over.Hovered = true; }
            if (down && !_wasDown && over != null)
            {
                // a press on a widget: it takes the focus and holds the mouse until it is let go
                if (_focus != null) _focus.Focused = false; _focus = over; over.Focused = true;
                _held = over; _dragging = false; _pressX = _lastX = mx; _pressY = _lastY = my; took = true;
            }
            else if (down && !_wasDown && _focus != null) { _focus.Focused = false; _focus = null; }   // (a press on the world: the world has the focus)
            if (_held != null)
            {
                took = true;
                if (down)
                {
                    if (!_dragging && (Math.Abs(mx - _pressX) > 4 || Math.Abs(my - _pressY) > 4)) _dragging = true;
                    if (_dragging && _held.Draggable) _held.DragBy(mx - _lastX, my - _lastY);
                    _lastX = mx; _lastY = my;
                }
                else
                {
                    // let go: a drop where it lands (on a widget that takes it), else a click on what was pressed
                    var h = _held; _held = null;
                    if (_dragging)
                    {
                        var target = Root.HitTestExcept(mx, my, h);
                        while (target != null && (target.Accepts == null || !target.Accepts(h))) target = target.Parent;
                        if (target != null && target.Dropped != null) target.Dropped(h);
                    }
                    else if (h.Clicked != null && ReferenceEquals(over, h)) h.Clicked(h);
                    _dragging = false;
                }
            }
            if (!took && over != null && input.LeftClicked) { if (over.Clicked != null) over.Clicked(over); took = true; }   // (a click with no press seen: still the widget's, never the world's)
            if (!took && over != null && input.Wheel != 0 && over.Wheeled != null) { over.Wheeled(over, input.Wheel); took = true; input.Wheel = 0; }
            // keys to the widget with the focus first: one it uses is taken from the input
            if (_focus != null && _focus.Visible && _focus.KeyPressed != null)
                for (int k = 1; k < 256; k++) if (input.WasPressed(k) && input.Deliberate(k) && _focus.KeyPressed(_focus, k)) input.Consume(k);
            _wasDown = down;
            if (took) { input.LeftClicked = false; input.RightClicked = false; input.MouseDX = 0; input.MouseDY = 0; input.Wheel = 0; if (_held != null) input.LeftDown = false; }
            return took;
        }
    }
}
