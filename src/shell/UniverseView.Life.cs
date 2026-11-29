// Universe · shell · the universe view, its part: life seen on the ground (one class in several files: src/shell/UniverseView.cs is
// its start). While the ground of the world you are at is drawn, whatever rides the world (the game's life) is given the camera, the
// ground (its radius, its height at any direction, its sea) and the world's frame, and a drawer of many small things at once: each a
// glowing dot in the world's own space (km round the planet's centre, the space of GroundAt and CamFromPlanet) with its own size and
// colour, all drawn in one call after the ground. Universe has no body for DrawLife, so nothing is drawn here.
using System;
using Universe.Core;
using Universe.Render;

namespace Universe.Shell
{
    /// <summary>Many small things on a world drawn at once: each a dot at a place in the planet's space (km from its centre), its size
    /// (km across) and colour; filled each frame by the game's life, drawn after the ground.</summary>
    internal sealed class LifeDots
    {
        private StarVertex[] _v = new StarVertex[1024];
        private double _cx, _cy, _cz;
        /// <summary>How many are filled this frame.</summary>
        public int Count { get; private set; }
        /// <summary>The most a frame draws (more are dropped).</summary>
        public const int Most = 200000;
        internal void Begin(double camX, double camY, double camZ) { _cx = camX; _cy = camY; _cz = camZ; Count = 0; }
        internal StarVertex[] Verts { get { return _v; } }
        /// <summary>One dot at (x, y, z) km in the planet's space, <paramref name="sizeKm"/> across, its colour and alpha (0 to 1).</summary>
        public void Add(double x, double y, double z, double sizeKm, float r, float g, float b, float a)
        {
            if (Count >= Most) return;
            if (Count >= _v.Length) Array.Resize(ref _v, Math.Min(Most, _v.Length * 2));
            _v[Count++] = new StarVertex { X = (float)(x - _cx), Y = (float)(y - _cy), Z = (float)(z - _cz), Size = (float)sizeKm, R = r, G = g, B = b, A = a };   // (against the camera: floats stay exact close in)
        }
        /// <summary>A dot on the ground (or on the sea where it is under water): <paramref name="up"/> km above it, along the unit direction.</summary>
        public void AddOnGround(LifeGround ground, double ux, double uy, double uz, double up, double sizeKm, float r, float g, float b, float a)
        {
            double h = ground.SurfaceKm(ux, uy, uz) + up; Add(ux * h, uy * h, uz * h, sizeKm, r, g, b, a);
        }
    }

    /// <summary>The ground of the world you are at, as life needs it: its radius, its height at a direction, its sea.</summary>
    internal sealed class LifeGround
    {
        internal Universe.Gen.PlanetTerrain T;
        /// <summary>Its radius at sea level, km.</summary>
        public double RadiusKm { get { return T.Radius; } }
        public bool HasWater { get { return T.HasWater; } }
        /// <summary>The land's height over sea level at a unit direction, km (below 0: under the sea where it has one).</summary>
        public double HeightAt(double ux, double uy, double uz) { return T.Solid ? T.GroundAt(ux, uy, uz) : 0; }
        /// <summary>How far from the centre the top is at a unit direction, km: the land, or the sea's face over sunk land.</summary>
        public double SurfaceKm(double ux, double uy, double uz) { double h = HeightAt(ux, uy, uz); return T.Radius + (T.HasWater ? Math.Max(0, h) : h); }
    }

    internal sealed partial class UniverseView
    {
        private readonly LifeDots _lifeDots = new LifeDots(); private readonly LifeGround _lifeGround = new LifeGround();
        private UploadBuffer _lifeBuf; private int _lifeCap;

        /// <summary>While the ground of the world you are at is drawn: the game fills <paramref name="dots"/> with its life near the camera
        /// (camera at camX, camY, camZ km in the planet's space; the frame the world's own, null if it has none yet). Universe has no body for it.</summary>
        partial void DrawLife(LifeDots dots, LifeGround ground, Frame world, double camX, double camY, double camZ, double time);

        // after the ground: the game's life drawn as dots, in the ground's own view (km round the planet, against the camera)
        private void DrawLifeOnGround(Mat4 view, Mat4 proj, double cx, double cy, double cz, int w, int h, double time)
        {
            _lifeDots.Begin(cx, cy, cz); _lifeGround.T = _ground;
            DrawLife(_lifeDots, _lifeGround, _wBody, cx, cy, cz, time);
            int n = _lifeDots.Count; if (n <= 0) return;
            if (_lifeBuf == null || _lifeCap < n) { if (_lifeBuf != null) _lifeBuf.Dispose(); _lifeCap = Math.Max(1024, n + n / 2); _lifeBuf = new UploadBuffer(_gpu.Device, (long)_lifeCap * Stride); }
            _lifeBuf.Write(_lifeDots.Verts, n);
            var right = new Vec3(view.M11, view.M21, view.M31); var up = new Vec3(view.M12, view.M22, view.M32);
            float sky0 = _sky, lz = _lens[2]; _sky = 1; _lens[2] = 0;                         // (life on the ground is never faded with the sky, nor bent by a lens)
            DrawPoints(_lifeBuf, n, view * proj, right, up, 1f, 0.0008f, w, h, time);
            _sky = sky0; _lens[2] = lz;
        }
    }
}
