// Universe · simulation · the stars round you on the world's tick (S2, the open galaxy region): the nearest real stars (a few thousand)
// of the galaxy you are in, put in RegionGravity under the galaxy's frame, each starting on its circular orbit about the middle with its
// own small wander (from its own id), carried on each tick by the tick's years at the galaxy frame's rate: pulled by each other and by
// the rest of the galaxy. What it gives the drawing is each star's way from its own circular orbit (its epicycle and its neighbours'
// tugs): the galaxy's turn as a whole is drawn already, so it is never counted twice. Saved as RGNS; with gravity off, straight on.
using System;
using System.Collections.Generic;
using Universe.Core;

namespace Universe.Sim
{
    internal sealed class RegionSims : ISavedSim
    {
        /// <summary>The most stars the region holds.</summary>
        public const int MostStars = 2000;
        private ulong _frame; private RegionGravity _g; private double _kpcPerUnit;
        private long[] _ids; private double[] _r0, _a0, _om, _y0;   // each star's lasting id, its start (radius, angle, height in kpc) and its orbit's turning rate (a Myr)
        private readonly Dictionary<long, int> _index = new Dictionary<long, int>();

        public bool IsOpen { get { return _g != null; } }
        public ulong Frame { get { return _frame; } }
        public int Count { get { return _g == null ? 0 : _g.N; } }

        /// <summary>Puts these stars (their lasting ids and their places in the galaxy's own units, the disc in x-z about the middle) in
        /// motion under the galaxy's frame; <paramref name="kpcPerUnit"/> the galaxy's size. Any stars it held before are let go.</summary>
        public void Open(WorldState w, Frame galaxy, IList<long> ids, IList<double> x, IList<double> y, IList<double> z, double kpcPerUnit)
        {
            int n = Math.Min(MostStars, ids.Count); _frame = galaxy.Id; _kpcPerUnit = kpcPerUnit; _index.Clear();
            _g = new RegionGravity(n); _ids = new long[n]; _r0 = new double[n]; _a0 = new double[n]; _om = new double[n]; _y0 = new double[n];
            for (int i = 0; i < n; i++)
            {
                double X = x[i] * kpcPerUnit, Y = y[i] * kpcPerUnit, Z = z[i] * kpcPerUnit, R = Math.Max(0.05, Math.Sqrt(X * X + Z * Z)), a = DetMath.Atan2(Z, X), v = _g.Circular(R);
                ulong h = (ulong)ids[i]; double sd = 15 * RegionGravity.KmS;              // (a star's own wander about its orbit: about 15 km/s each way, as the Sun's neighbours)
                _g.X[i] = X; _g.Y[i] = Y; _g.Z[i] = Z; _g.M[i] = 1;
                _g.Vx[i] = -v * DetMath.Sin(a) + sd * (2 * DetMath.Hash01(h, 1) - 1); _g.Vz[i] = v * DetMath.Cos(a) + sd * (2 * DetMath.Hash01(h, 2) - 1); _g.Vy[i] = sd * 0.6 * (2 * DetMath.Hash01(h, 3) - 1);
                _ids[i] = ids[i]; _r0[i] = R; _a0[i] = a; _om[i] = v / R; _y0[i] = Y; _index[ids[i]] = i;
            }
            _g.T = 0;
        }
        /// <summary>Lets the stars go (the galaxy left, or the camera moved on).</summary>
        public void Close() { _g = null; _ids = null; _index.Clear(); }

        public void Tick(WorldState w, long tick, double years)
        {
            if (_g == null || years <= 0) return;
            var f = w.Get(_frame); if (f == null) { Close(); return; }
            _g.Advance(years * (f.Rate / 4294967296.0) / 1e6, w.Laws.Gravity);
        }

        /// <summary>The held star at slot i's lasting id.</summary>
        public long IdAt(int i) { return _ids[i]; }
        /// <summary>How far a held star has come from where its circular orbit would have carried it, in the galaxy's own units (in the
        /// frame turning with that orbit, so the galaxy's turn as drawn is not counted again). False when it isn't held.</summary>
        public bool Wander(long id, out double dx, out double dy, out double dz)
        {
            dx = dy = dz = 0; int i; if (_g == null || !_index.TryGetValue(id, out i)) return false;
            WanderAt(i, out dx, out dy, out dz); return true;
        }
        /// <summary>The same for the held star at slot i.</summary>
        public void WanderAt(int i, out double dx, out double dy, out double dz)
        {
            double a = -_om[i] * _g.T, c = DetMath.Cos(a), s = DetMath.Sin(a);
            double X = _g.X[i] * c - _g.Z[i] * s, Z = _g.X[i] * s + _g.Z[i] * c;      // (turned back by its orbit's own turn so far)
            double X0 = _r0[i] * DetMath.Cos(_a0[i]), Z0 = _r0[i] * DetMath.Sin(_a0[i]);
            dx = (X - X0) / _kpcPerUnit; dy = (_g.Y[i] - _y0[i]) / _kpcPerUnit; dz = (Z - Z0) / _kpcPerUnit;
        }

        // ── saved with the world (RGNS) ──
        public Chunk Save()
        {
            var ms = new System.IO.MemoryStream(); var o = new System.IO.BinaryWriter(ms);
            o.Write(_g != null);
            if (_g != null)
            {
                o.Write(_frame); o.Write(_kpcPerUnit); _g.Write(o);
                for (int i = 0; i < _g.N; i++) { o.Write(_ids[i]); o.Write(_r0[i]); o.Write(_a0[i]); o.Write(_om[i]); o.Write(_y0[i]); }
            }
            o.Flush(); return new Chunk { Name = "RGNS", Version = 1, Data = ms.ToArray() };
        }
        public void Load(Chunk c)
        {
            if (c.Name != "RGNS" || c.Version > 1) throw new System.IO.InvalidDataException("not a region chunk this game can read");
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(c.Data)); Close();
            if (!r.ReadBoolean()) return;
            _frame = r.ReadUInt64(); _kpcPerUnit = r.ReadDouble(); _g = RegionGravity.Read(r); int n = _g.N;
            _ids = new long[n]; _r0 = new double[n]; _a0 = new double[n]; _om = new double[n]; _y0 = new double[n];
            for (int i = 0; i < n; i++) { _ids[i] = r.ReadInt64(); _r0[i] = r.ReadDouble(); _a0[i] = r.ReadDouble(); _om[i] = r.ReadDouble(); _y0[i] = r.ReadDouble(); _index[_ids[i]] = i; }
        }
    }
}
