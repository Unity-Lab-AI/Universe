// Universe · shell · the universe view as a scene (docs/SCENES.md in DNA-AND): the whole view, opaque, taking all its input. It
// reads the one world and sends it commands; the world itself is stepped once a frame by the program's loop, never by the scene.
using System;
using Universe.Platform;
using Universe.Render;

namespace Universe.Shell
{
    internal sealed class UniverseScene : IScene
    {
        public readonly UniverseView View;
        private SceneContext _c;
        /// <summary>True once the view has asked to close (its own Escape at the top, or the end of a test run).</summary>
        public bool WantsClose { get; private set; }
        public UniverseScene(UniverseView view) { View = view; }

        public string Name { get { return "universe"; } }
        public bool Opaque { get { return true; } }
        public bool PassesInput { get { return false; } }
        public void Enter(SceneContext c) { _c = c; }
        public void Leave() { }
        // the view reads its input inside its own update (its camera, its picks, its keys): it takes the frame's input here and uses it there
        private InputFrame _in;
        public bool Input(InputFrame input) { _in = input; return true; }
        public void Update(double realSeconds) { if (_in != null && !View.Update(_in.Raw, realSeconds, _in.Width, _in.Height)) WantsClose = true; _in = null; }
        public void Draw(Gpu gpu) { View.Draw(gpu.Width, gpu.Height, _c != null ? _c.Time : 0); }
        public void Dispose() { }   // (the view's card buffers are the program's, kept for the next universe: the view itself is let go with the scene)
    }
}
