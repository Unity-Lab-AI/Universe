// Universe · shell · the universe view, its part: Universe's own HUD (one class in several files: src/shell/UniverseView.cs is its
// start). In Universe itself (the game has its own screen) every text the view writes is a panel of its own, the HUD's frosted
// windows (src/platform/HudPanel.cs): the frame's numbers, the scale, where you are, the tour, the making of the universe, the card of
// what you picked, a bookmark's note. Each is dragged where you like, hidden by its close button and brought back from the menu, and
// kept where you left it between runs. The Windows menu bar is gone: its items are the HUD's own menu (the Menu button, or Escape),
// made from the same list (Window.WorldMenu), with a Panels menu of its own to show or hide each panel or put them all back.
#if UNIVERSE
using System;
using System.Collections.Generic;
using Universe.Platform;

namespace Universe.Shell
{
    internal sealed partial class UniverseView
    {
        /// <summary>The world's menu items now (the program gives it: Window.WorldMenu), for the HUD's menu.</summary>
        public Func<List<Window.MenuItem>> MenuItems;
        private int _hudCmd; private readonly List<HudPanel> _panels = new List<HudPanel>(); private HudMenu _hudMenu;
        /// <summary>A command picked in the HUD's menu since last asked (0: none), handled as the menu bar's were.</summary>
        public int TakeHudCommand() { int c = _hudCmd; _hudCmd = 0; return c; }
        /// <summary>Whether the HUD's menu is open (Escape closes it before anything else).</summary>
        public bool HudMenuOpen { get { return _hudMenu != null && _hudMenu.Open; } }

        private bool _hudWanted;
        partial void GameAttach() { _hudWanted = true; }   // (made by the drawing thread, before its next frame: BeforeUi)
        partial void BeforeUi() { if (_hudWanted) { _hudWanted = false; BuildHud(); } }
        partial void EscapePressed(ref bool handled) { if (_hudMenu != null) { _hudMenu.Toggle(); handled = true; } }

        private void BuildHud()
        {
            OwnTexts = false;                                                            // (its texts are the panels now, never pasted on too)
            Ui.Add(new HudTick { Tick = HudFrame });
            var r = new Dictionary<string, Readout>(); foreach (var x in Readouts) r[x.Id] = x;
            Func<string, Func<string>> text = id => r.ContainsKey(id) ? r[id].Text : () => "";
            AddPanel(new HudPanel("picked", "What you picked", text("picked"), Universe.Platform.Anchor.TopLeft, 0, 56) { MaxW = 460 });
            AddPanel(new HudPanel("stats", "Frame", text("stats"), Universe.Platform.Anchor.TopRight, 0, 0) { MaxW = 420, SizePx = 14 });
            AddPanel(new HudPanel("note", "Bookmark", text("note"), Universe.Platform.Anchor.Top, 0, 8));
            AddPanel(new HudPanel("tour", "Tour", text("tour"), Universe.Platform.Anchor.Bottom, 0, -96) { MaxW = 900, SizePx = 19 });
            AddPanel(new HudPanel("where", "Where you are", text("where"), Universe.Platform.Anchor.Bottom, 0, 0) { MaxW = 900 });
            AddPanel(new HudPanel("scale", "Scale", text("scale"), Universe.Platform.Anchor.BottomRight, 0, 0));
            AddPanel(new HudPanel("making", "Making the universe", text("making"), Universe.Platform.Anchor.Centre, 0, 0) { SizePx = 20 });
            var menuButton = Ui.Add(new HudButton { Id = "hud.menu", Icon = "menu", Label = "Menu", Tip = "the menu (Escape)" });
            _menuButton = menuButton; menuButton.Clicked = w => _hudMenu.Toggle();
            _hudMenu = Ui.Add(new HudMenu { Id = "hud.menu.items", Items = HudItems, Picked = HudPicked });
        }
        private HudButton _menuButton;
        private void AddPanel(HudPanel p) { _panels.Add(p); Ui.Add(p); }

        // each frame before the HUD is laid out: the menu button and the menu at their places for the screen's size; and once the mouse
        // lets go, any panel moved or hidden kept in the settings
        private void HudFrame()
        {
            float s = HudLook.S;
            if (_menuButton != null) { _menuButton.OffsetX = 8 * s; _menuButton.OffsetY = 8 * s; _menuButton.Width = 0; _menuButton.Height = 0; }
            if (_hudMenu != null) { _hudMenu.OffsetX = 8 * s; _hudMenu.OffsetY = 52 * s; }
            if (!Ui.Holding)
            {
                bool any = false; foreach (var p in _panels) if (p.Changed) { p.Keep(); any = true; }
                if (any) Settings.Flush();
            }
        }

        // the menu: the panels' own (shown or not, all put back), then the world's
        private const int CmdPanelBase = -1000, CmdPanelsBack = -999;
        private List<Window.MenuItem> HudItems()
        {
            var panels = new List<Window.MenuItem>();
            for (int i = 0; i < _panels.Count; i++) panels.Add(Window.MenuItem.Do(_panels[i].Title, CmdPanelBase - i, _panels[i].On));
            panels.Add(Window.MenuItem.Sep());
            panels.Add(Window.MenuItem.Do("Put every panel back where it was", CmdPanelsBack));
            panels.Add(Window.MenuItem.Note("drag a panel by any part of it; its x hides it"));
            var all = new List<Window.MenuItem> { Window.MenuItem.Of("Panels", panels) };
            if (MenuItems != null) { try { all.AddRange(MenuItems()); } catch (Exception ex) { Universe.Program.WriteLog("the HUD's menu: " + ex.Message); } }
            return all;
        }
        private void HudPicked(int cmd)
        {
            if (cmd == CmdPanelsBack) { foreach (var p in _panels) p.Reset(); return; }
            if (cmd <= CmdPanelBase && cmd > CmdPanelBase - _panels.Count) { var p = _panels[CmdPanelBase - cmd]; p.On = !p.On; p.Changed = true; return; }
            _hudCmd = cmd;
        }
    }
}
#endif
