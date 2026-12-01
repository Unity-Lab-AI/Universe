// Universe · shell · the universe view, its part: the way in and out (one class in several files: src/shell/UniverseView.cs is its
// start). Escape is offered first to whatever rides the world (the game opens its pause menu there); quitting is asked for, never
// forced from inside; a saved world or a new universe is asked for here and made by the program's loop between frames (a whole
// new view, as a new seed has always been made); and behind a landing page the camera drifts slowly round the first galaxy, the
// controls held, until the page lets it go.
using System;
using Universe.Core;
using Universe.Platform;
#if !UNIVERSE
using Universe.Game;   // (the game's own namespace in its build)
#endif

namespace Universe.Shell
{
    internal sealed partial class UniverseView
    {
        /// <summary>Escape pressed (and not taken by a widget): the game's body may take it (<paramref name="handled"/> true: the
        /// view goes on); untaken, the view ends as it always has. Universe has no body for it.</summary>
        partial void EscapePressed(ref bool handled);
        /// <summary>The game's front door opening a saved game (error null when it opened) and a new universe from a seed: filled here
        /// for the game's build; the door itself is the game's.</summary>
        partial void OpenSaved(string path, ref string error);
        partial void NewUniverse(ulong seed);
#if !UNIVERSE
        partial void OpenSaved(string path, ref string error)
        {
            try
            {
                var l = GameSave.Read(path, _content, w => Engine.Register(w), EngineName, ContentHash(_content), ZoomLog);
                Load(l.World, v =>
                {
                    // the saved sims put back by their own chunks' names, then the god's own state
                    foreach (var s in v.World.Sims) { var ss = s as ISavedSim; if (ss == null) continue; Chunk c; string nm = ss.Save().Name; if (l.Sims.TryGetValue(nm, out c)) { try { var ld = s.GetType().GetMethod("Load", new[] { typeof(Chunk) }); if (ld != null) ld.Invoke(s, new object[] { c }); } catch (Exception ex) { v.ZoomLog("a saved sim (" + nm + ") could not be put back: " + ex.Message); } } }
                    v.Game = l.Game;
                });
                error = null;
            }
            catch (Exception ex) { error = ex.Message; }
        }
        partial void NewUniverse(ulong seed) { RequestNewUniverse(seed); }
#endif

        /// <summary>Set to end the view at its next update (the game's Quit).</summary>
        public bool QuitRequested { get; set; }

        /// <summary>Behind a landing page: the camera drifts slowly round the first galaxy and the controls are held for the widgets alone.</summary>
        public bool Attract { get { return _attract; } set { if (value && !_attract) _attractA = Math.Atan2(_oz, _ox); _attract = value; } }
        private bool _attract; private double _attractA;

        /// <summary>The world to open in place of this one (a save read back: its WorldState with its command kinds registered), and
        /// what to do with the new view once it is made (put the saved sims' chunks and the game's state back). Done by the program
        /// between frames.</summary>
        public WorldState LoadRequested { get; private set; }
        /// <summary>A new universe from this seed in place of this one, done by the program between frames (null: none asked).</summary>
        public ulong? NewUniverseRequested { get; private set; }
        public Action<UniverseView> AfterReplace { get; private set; }
        public void Load(WorldState w, Action<UniverseView> then = null) { if (w == null) return; LoadRequested = w; NewUniverseRequested = null; AfterReplace = then; }
        public void RequestNewUniverse(ulong seed, Action<UniverseView> then = null) { NewUniverseRequested = seed; LoadRequested = null; AfterReplace = then; }
        public bool ReplaceRequested { get { return LoadRequested != null || NewUniverseRequested.HasValue; } }

        // the slow drift behind the landing page: once round the first galaxy in about four minutes, a little above its plane
        private void AttractStep(Input input, double dt)
        {
            input.Hold();
            if (Loading) return;
            double r = Math.Max(10, Math.Sqrt(_ox * _ox + _oz * _oz)); _attractA += dt * 0.026;
            _ox = r * Math.Cos(_attractA); _oz = r * Math.Sin(_attractA); _oy = 14 + 3 * Math.Sin(_attractA * 0.7);
            LookAt(0, 0, 0);
        }
    }
}
