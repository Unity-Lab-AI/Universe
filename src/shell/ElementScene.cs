// Universe · shell · the periodic table as a scene (docs/SCENES.md in DNA-AND): opened over the universe from View > The periodic
// table, a whole view of its own (opaque, taking all its input), and Escape comes back to the universe where you were. The world
// goes on under it, stepped by the program's clock, as it does under every scene.
using System;
using Universe.Platform;
using Universe.Render;

namespace Universe.Shell
{
    internal sealed class ElementScene : IScene
    {
        private readonly ElementView _view; private SceneContext _c; private InputFrame _in;
        public ElementScene(ElementView view) { _view = view; }
        public string Name { get { return "periodic table"; } }
        public bool Opaque { get { return true; } }
        public bool PassesInput { get { return false; } }
        public void Enter(SceneContext c) { _c = c; }
        public void Leave() { }
        public bool Input(InputFrame input) { _in = input; return true; }
        public void Update(double realSeconds) { if (_in != null) _view.Update(_in.Raw, realSeconds); _in = null; }
        public void Draw(Gpu gpu) { _view.Draw(gpu, gpu.Width, gpu.Height, _c != null ? _c.Time : 0); }
        public void Dispose() { }   // (the table itself is the program's, kept for the next time it is opened)
    }
}
