// Universe · platform · the scene stack (the game's docs/SCENES.md; S1 piece 7c, the review's H13): the window shows a stack of
// scenes. The top one gets the input first, and input it does not use falls to the one below while each passes it on; every scene
// that shows draws, bottom up from the highest opaque one. Today's views are scenes; the game's menus, journal, pause and HUD are
// scenes on top of them. A scene never changes the world: it hands commands to the world's queue. Pushing, popping and replacing
// wait for the frame's end, so no scene is let go while its own input runs. Shared by both programs.
using System;
using System.Collections.Generic;
using Universe.Core;
using Universe.Render;

namespace Universe.Platform
{
    /// <summary>One frame's input for the scenes: today the window's keys, mouse and wheel (the named actions, text and mouse capture
    /// of the review's H14 come here).</summary>
    internal sealed class InputFrame
    {
        public readonly Input Raw; public readonly int Width, Height;
        public InputFrame(Input raw, int width, int height) { Raw = raw; Width = width; Height = height; }
    }

    /// <summary>What every scene is given: the one world (null for the samples, which have none), its commands and events, and the stack.</summary>
    internal sealed class SceneContext
    {
        public WorldState World;
        public Commands Commands { get { return World != null ? World.Commands : null; } }
        public WorldEvents Events { get { return World != null ? World.Events : null; } }
        public Scenes Stack;
        /// <summary>The watched time, seconds since the program began (for drawing what moves on its own: glows, twinkles).</summary>
        public double Time;
        // (settings: the program's own Settings, the same for every scene)
    }

    internal interface IScene : IDisposable
    {
        /// <summary>For the log and the menu: "universe", "planet", "journal", "pause".</summary>
        string Name { get; }
        /// <summary>True: the scenes under it are not drawn (a whole view). False: an overlay (a menu, the journal).</summary>
        bool Opaque { get; }
        /// <summary>True: input it does not use falls to the scene below (a HUD). False: it takes all input (a modal).</summary>
        bool PassesInput { get; }
        /// <summary>Pushed, or uncovered again.</summary>
        void Enter(SceneContext c);
        /// <summary>Popped, or covered.</summary>
        void Leave();
        /// <summary>This frame's input: true, used (it goes no further). Input never changes the world: it hands commands to c.Commands.</summary>
        bool Input(InputFrame input);
        /// <summary>The scene's own state that is not the world's (its camera, its animations).</summary>
        void Update(double realSeconds);
        /// <summary>Draws itself: reads the world, never writes it.</summary>
        void Draw(Gpu gpu);
    }

    internal sealed class Scenes
    {
        private readonly List<IScene> _stack = new List<IScene>();
        private readonly List<KeyValuePair<int, IScene>> _later = new List<KeyValuePair<int, IScene>>();   // 0 push, 1 pop, 2 replace
        public readonly SceneContext Context;
        public Scenes(WorldState world) { Context = new SceneContext { World = world, Stack = this }; }

        public IScene Top { get { return _stack.Count > 0 ? _stack[_stack.Count - 1] : null; } }
        public int Count { get { return _stack.Count; } }
        /// <summary>Puts a scene on top (at the frame's end).</summary>
        public void Push(IScene s) { if (s != null) _later.Add(new KeyValuePair<int, IScene>(0, s)); }
        /// <summary>Takes the top scene off (at the frame's end).</summary>
        public void Pop() { _later.Add(new KeyValuePair<int, IScene>(1, null)); }
        /// <summary>Takes the top scene off and puts this one in its place (at the frame's end).</summary>
        public void Replace(IScene s) { if (s != null) _later.Add(new KeyValuePair<int, IScene>(2, s)); }

        /// <summary>One frame: input to the top first, down while each passes it on, until one uses it; every scene's own update; drawing
        /// bottom up from the highest opaque scene; then the pushes and pops asked for during it.</summary>
        public void Frame(InputFrame input, double realSeconds, Gpu gpu) { Step(input, realSeconds); Paint(gpu, Context.Time + realSeconds); }
        /// <summary>The frame's first half: input to the top first, down while each passes it on, until one uses it; then every scene's own update.</summary>
        public void Step(InputFrame input, double realSeconds)
        {
            var now = _stack.ToArray();
            for (int i = now.Length - 1; i >= 0; i--)
            {
                bool used = false; try { used = now[i].Input(input); } catch (Exception e) { Failed(now[i], "its input", e); }
                if (used) break;
                if (!now[i].PassesInput) break;
            }
            foreach (var s in now) { try { s.Update(realSeconds); } catch (Exception e) { Failed(s, "its update", e); } }
        }
        /// <summary>The frame's second half (after the frame is begun on the card): drawing bottom up from the highest opaque scene, then the
        /// pushes and pops asked for during the frame.</summary>
        public void Paint(Gpu gpu, double time)
        {
            Context.Time = time; var now = _stack.ToArray();
            int from = 0; for (int i = now.Length - 1; i >= 0; i--) if (now[i].Opaque) { from = i; break; }
            for (int i = from; i < now.Length; i++) { try { now[i].Draw(gpu); } catch (Exception e) { Failed(now[i], "its drawing", e); } }
            Settle();
        }
        /// <summary>Carries out the pushes, pops and replaces asked for (also called when the program starts, before the first frame).</summary>
        public void Settle()
        {
            for (int k = 0; k < _later.Count; k++)
            {
                var op = _later[k];
                if (op.Key == 1 || op.Key == 2) { var top = Top; if (top != null) { top.Leave(); top.Dispose(); _stack.RemoveAt(_stack.Count - 1); if (Top != null && op.Key == 1) Top.Enter(Context); } }
                if (op.Key == 0 || op.Key == 2) { if (Top != null && op.Key == 0) Top.Leave(); _stack.Add(op.Value); op.Value.Enter(Context); }
            }
            _later.Clear();
        }
        // one scene failing never stops the frame or the others: it is written to the log (once a second at most for each scene and part)
        private readonly Dictionary<string, int> _saidAt = new Dictionary<string, int>();
        private void Failed(IScene s, string part, Exception e)
        {
            string k = s.Name + "|" + part; int at; if (_saidAt.TryGetValue(k, out at) && unchecked(Environment.TickCount - at) < 1000) return; _saidAt[k] = Environment.TickCount;
            try { Universe.Program.WriteLog("the " + s.Name + " scene failed in " + part + " · " + e.GetType().Name + ": " + e.Message + " · at " + FirstFrame(e)); } catch { }
        }
        /// <summary>Where an exception came from: the first line of its stack in our own code (its method, file and line), past the
        /// framework's own frames, so a failure says where.</summary>
        public static string FirstFrame(Exception e)
        {
            string st = e != null ? e.StackTrace : null; if (string.IsNullOrEmpty(st)) return "(no stack)";
            string first = null;
            foreach (var raw in st.Split((char)10))
            {
                string l = raw.Trim(); if (l.StartsWith("at ")) l = l.Substring(3); if (l.Length == 0) continue; if (first == null) first = l;
                if (!l.StartsWith("System.") && !l.StartsWith("Microsoft.")) return l;   // (the first frame of our own code: never the framework's throw helper)
            }
            return first ?? "(no stack)";
        }
        /// <summary>Lets every scene go, top first (the program closing).</summary>
        public void Clear() { while (_stack.Count > 0) { var s = Top; s.Leave(); s.Dispose(); _stack.RemoveAt(_stack.Count - 1); } _later.Clear(); }
    }
}
