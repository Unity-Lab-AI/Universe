// Universe · shell · the universe view, its part: the view's words as readouts (one class in several files: src/shell/UniverseView.cs
// is its start). Every text the view writes on the screen (the frame's numbers, the scale, where you are, the tour's caption, the
// making of the universe, the card of what you picked, a bookmark's note) is also a live readout: an id, a title and its text now,
// read whenever wanted, so a screen of widgets can show each in a panel of its own. With OwnTexts off the view draws none of them
// itself (its rings and its waypoints' places stay), so nothing lies twice on the screen.
using System;
using System.Collections.Generic;
using Universe.Core;
using Universe.Platform;

namespace Universe.Shell
{
    /// <summary>One of the view's texts, live: its id, a title for its panel, and its text now (lines split by newlines, empty: nothing now).</summary>
    internal sealed class Readout
    {
        public string Id, Title; public Func<string> Text;
    }

    internal sealed partial class UniverseView
    {
        /// <summary>Whether the view writes its own texts on the screen (true in Universe); off, they are only <see cref="Readouts"/>.</summary>
        public bool OwnTexts { get { return !_noOwnTexts; } set { _noOwnTexts = !value; } }
        private bool _noOwnTexts;
        private double _viewKmNow;
        private List<Readout> _readouts;

        /// <summary>Every text the view writes, as live readouts: stats, scale, where, tour, making, picked, note.</summary>
        public List<Readout> Readouts
        {
            get
            {
                if (_readouts != null) return _readouts;
                _readouts = new List<Readout>
                {
                    new Readout { Id = "stats", Title = "Stats", Text = () => Settings.Get("show-fps", true) ? string.Join("\n", StatsLines()) : "" },
                    new Readout { Id = "scale", Title = "Scale", Text = () => _viewKmNow > 0 ? "the view: " + ScaleHud.Words(_viewKmNow) + " across" : "" },
                    new Readout { Id = "where", Title = "Where", Text = () => Loading ? "" : YouWords() },
                    new Readout { Id = "tour", Title = "Tour", Text = () => { float cap; var l = TourLines(out cap); return l == null ? "" : string.Join("\n", l); } },
                    new Readout { Id = "making", Title = "Making", Text = () => Loading ? string.Join("\n", _loadLines ?? new[] { "Making the universe" }) + "\n" + (int)(_loadShare * 100) + "% made" : "" },
                    new Readout { Id = "picked", Title = "Picked", Text = () => { var c = _matterScale > 0 || _spaceScale > 0 ? MatterCard() : _tKind >= 0 ? Card() : null; return c == null ? "" : string.Join("\n", c); } },
                    new Readout { Id = "note", Title = "Note", Text = () => _markNote ?? "" },
                };
                return _readouts;
            }
        }

        // the frame's numbers: frames a second, and with the stats asked for, the processor's and the card's time and their parts
        private List<string> StatsLines()
        {
            bool stats = Settings.Get("show-stats", true);
            var sl = new List<string> { Window.Fps.ToString("0") + " FPS" + (stats && Window.Fps > 0 ? ", " + (1000 / Window.Fps).ToString("0.0") + " ms a frame" : "") };
            if (stats) sl.AddRange(Stats.Lines);
            return sl;
        }

        // where you are: in the matter or the gas, how wide the view is (and where on the world); else your coordinates
        private string YouWords()
        {
            return _matterScale > 0 || _spaceScale > 0 ? "you: " + ScaleHud.Words(ViewDistanceKm()) + " across" + (_ground != null && _spaceScale <= 0 ? ", " + CoordWords(_ox, _oy, _oz) : "") : "you: " + CameraCoords();
        }

        // the tour's words now: its caption and what is in view (faded in by cap), or a paused or ended tour's words; null: none
        private List<string> TourLines(out float cap)
        {
            cap = 1;
            if (_tour != null)
            {
                var cs = _tourAt < _tour.Count ? _tour[_tourAt] : null;
                cap = cs == null ? 0 : (float)Math.Min(1, Math.Max(0, (_tourT - 0.8) / 1.5));
                if (cs == null || cs.Do == "pick" || cap <= 0.05 || TourCaption.Length == 0) return null;
                // the story, and under it what is really in view and in focus now, written from what is there (this galaxy's own name
                // and kind, this star, this world, this mineral, this atom), so every run tells its own journey
                var lines = new List<string> { TourCaption };
                var now = _matterScale > 0 || _spaceScale > 0 ? MatterCard() : (_tKind >= 0 ? Card() : null);
                if (now != null && now.Count > 0) lines.Add("now: " + now[0] + (now.Count > 1 ? ", " + now[1] : ""));
                return lines;
            }
            if (_pausedTour == null) return null;
            var pl = new List<string>();
            if (_pausedWhy == null) { pl.Add("The tour is over"); pl.Add("R: watch it again    Backspace: close this"); }
            else
            {
                string at = _pausedAt < _pausedTour.Count ? _pausedTour[_pausedAt].Caption : "";
                pl.Add("Tour paused: " + _pausedWhy);
                if (at.Length > 0) pl.Add("at: " + at);
                pl.Add("T: carry on    R: start again    Backspace: close this");
            }
            return pl;
        }
    }
}
