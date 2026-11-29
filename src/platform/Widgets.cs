// Universe · platform · the widgets: everything on screen that is not the world is a widget in one tree (docs, the game's UI-DESIGN).
// Each is placed by an anchor on its parent (a corner, an edge's middle, or the middle) and an offset in pixels, sized in pixels, shown
// or hidden, faded by its own alpha (times its parent's), and drawn on the 2D layer (src/render/Ui2D.cs) after the world, parents before
// children, so later ones lie on top. Hit-testing finds the topmost visible widget under a point. The first piece: the tree, layout,
// drawing, hit-testing, and a widget of text (its text given, or read each frame from where it lives). Drag and drop, focus, mouse
// capture, and actions and rebinding follow. All our own.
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
    }
}
