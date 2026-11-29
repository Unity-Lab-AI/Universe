// Universe · simulation · a star that burns (ENGINE-REVAMP S5): its mass, its core's make-up and its age, burning by its mass on a
// few zones, so its light, its size and its colour change as it uses its fuel, and its end comes when the fuel says so. Written
// from the laws and the textbook relations, never from another group's fitted tables:
//  - hydrogen to helium gives 0.7% of the mass as energy (E = 0.007 c^2 a kilogram), in the core: the inner share of the star that
//    burns before it runs out (the whole star when it is fully mixed, below about a third of the Sun's mass);
//  - its light on the main sequence by homology, L proportional to mu^4 M^3, mu the mean molecular weight, so it brightens as its
//    core turns to helium; its first light from the mass-luminosity relation;
//  - its size from the mass-radius relation, swelling as it brightens; its surface from Stefan-Boltzmann, L = 4 pi R^2 sigma T^4;
//  - once the core's hydrogen is gone, a shell burns round a growing helium core, its light from the core's mass (Refsdal and
//    Weigert), its surface near the Hayashi line (red giants about 4,500 K); helium lights at a core of 0.45 solar masses (in a
//    flash below two solar masses, quietly above), burning to carbon and oxygen at a tenth of hydrogen's energy a kilogram; then
//    the asymptotic giant branch, its light from its carbon-oxygen core (Paczynski's relation);
//  - it loses mass on the giant branches by Reimers' law, so what is left decides its end: below 8 solar masses at birth, a
//    white dwarf (its core, the envelope shed as a planetary nebula); 8 to 25, a core-collapse supernova leaving a neutron star;
//    above 25, a black hole.
// Deterministic (DetMath, fixed sub-steps): the same star on every machine, and a replay burns it the same.
using System;
using Universe.Core;

namespace Universe.Sim
{
    internal enum StarPhase : byte { MainSequence = 0, Subgiant = 1, RedGiant = 2, HeliumBurning = 3, AsymptoticGiant = 4, WhiteDwarf = 5, NeutronStar = 6, BlackHole = 7, Supernova = 8 }

    internal sealed class StarBurn
    {
        // ── the laws (SI) ──
        private const double MSun = 1.98847e30, LSun = 3.828e26, Year = 3.15576e7, C2 = 8.987551787e16;
        private const double EHydrogen = 0.007 * C2;        // J a kilogram of hydrogen turned to helium
        private const double EHelium = 0.00065 * C2;        // J a kilogram of helium turned to carbon and oxygen (about a tenth)
        private const double SunTeff = 5772;                // K

        // ── the model's own shape (not a fit to anyone's table: the share of the star that burns, and how much of the core's change shows) ──
        private const double CoreShare = 0.15;              // the burning core's share of the mass (the whole star when fully mixed)
        private const double CoreShow = 0.4;                // the share of the core's change in mean molecular weight seen in the whole star's light
        private const double HeliumAt = 0.45;               // the helium core's mass when helium lights (solar masses)
        private const double Reimers = 0.5;                 // Reimers' eta

        /// <summary>Its mass at birth, and now (solar masses); its metals (Z); its age (years).</summary>
        public readonly double BirthMass, Z;
        public double Mass, Age;
        /// <summary>The core's hydrogen share (X, 0..1); the helium core's mass and the carbon-oxygen core's (solar masses).</summary>
        public double CoreX, HeCore, CoCore;
        public StarPhase Phase;
        /// <summary>Its light (solar), radius (solar) and surface temperature (K) now.</summary>
        public double L, R, Teff;
        private readonly double _x0, _l0, _r0, _mu0, _share;
        private double _heLeft;                             // helium still to burn in the core (solar masses), in the helium-burning phase

        public StarBurn(double birthMass, double z = 0.02)
        {
            BirthMass = Math.Max(0.08, birthMass); Mass = BirthMass; Z = Math.Max(0, Math.Min(0.06, z));
            _x0 = 0.76 - 3 * Z; CoreX = _x0;                // (the hydrogen it is born with: less, the more metals)
            _share = BirthMass < 0.35 ? 1.0 : CoreShare;    // (fully mixed below about a third of the Sun: all of it is fuel)
            _mu0 = Mu(_x0);
            _l0 = 0.7 * MassLight(BirthMass);               // (its first light: the main sequence's start, about 70% of the middle of it)
            _r0 = 0.89 * (BirthMass < 1 ? DetMath.Pow(BirthMass, 0.8) : DetMath.Pow(BirthMass, 0.57));
            Phase = StarPhase.MainSequence; Shine();
        }

        // the mean molecular weight of fully ionised gas: 1 / (2X + 3Y/4 + Z/2)
        private double Mu(double x) { double y = Math.Max(0, 1 - x - Z); return 1 / (2 * x + 0.75 * y + 0.5 * Z); }
        // the mass-luminosity relation (solar): its four stretches
        private static double MassLight(double m)
        {
            if (m < 0.43) return 0.23 * DetMath.Pow(m, 2.3);
            if (m < 2) return DetMath.Pow(m, 4);
            if (m < 55) return 1.4 * DetMath.Pow(m, 3.5);
            return 32000 * m;
        }
        public bool Dead { get { return Phase >= StarPhase.WhiteDwarf; } }

        // its light, size and colour from its state
        private void Shine()
        {
            switch (Phase)
            {
                case StarPhase.MainSequence:
                    {
                        double mu = _mu0 + CoreShow * (Mu(CoreX) - _mu0), b = DetMath.Pow(mu / _mu0, 4);
                        L = _l0 * b; R = _r0 * DetMath.Pow(b, 0.35); break;
                    }
                case StarPhase.Subgiant:
                case StarPhase.RedGiant:
                    L = Math.Max(_l0 * 2, 2.3e5 * DetMath.Pow(HeCore, 6)); R = HayashiR(L, Phase == StarPhase.Subgiant ? 5000 : 4500); break;
                case StarPhase.HeliumBurning:
                    L = Math.Max(_l0 * 1.5, BirthMass < 2 ? 50 : _l0 * 1.6); R = HayashiR(L, BirthMass < 2 ? 5200 : 4800); break;
                case StarPhase.AsymptoticGiant:
                    L = Math.Max(_l0 * 2, 59250 * Math.Max(0.01, CoCore - 0.52) + 1000); R = HayashiR(L, 3300); break;
                case StarPhase.WhiteDwarf:
                    {
                        double coolGyr = Math.Max(1e-3, (Age - _endedAt) / 1e9);
                        L = 1e-3 * DetMath.Pow(coolGyr, -1.4) * Mass; R = 0.0126 * DetMath.Pow(Math.Max(0.2, Mass), -1.0 / 3); break;   // (cooling as Mestel's law; smaller the heavier)
                    }
                default: L = 0; R = Phase == StarPhase.NeutronStar ? 1.7e-5 : 4.24e-6 * Mass; break;   // (a neutron star about 12 km; a hole its horizon, 2GM/c^2, 2.95 km a solar mass)
            }
            Teff = R > 0 && L > 0 ? SunTeff * DetMath.Pow(L / (R * R), 0.25) : 0;
        }
        private static double HayashiR(double l, double teff) { double t = SunTeff / teff; return Math.Sqrt(l) * t * t; }
        private double _endedAt;
        /// <summary>Its age when it ended (white dwarf, neutron star or black hole): exactly, not the end of the step it ended in.</summary>
        public double EndedAt { get { return _endedAt; } }

        /// <summary>Burns it on by <paramref name="years"/>, in sub-steps short against what is left of its fuel, so a step of any length
        /// gives the same star. Returns the phase it was in before (unchanged if none changed).</summary>
        public StarPhase Advance(double years)
        {
            var was = Phase; int guard = 0;
            while (years > 0 && guard++ < 100000)
            {
                double dt = Math.Min(years, Step()); if (dt <= 0) break;
                Burn(dt); Age += dt; years -= dt; Shine();
            }
            return was;
        }
        // a sub-step: a hundredth of the time what is left of this phase's fuel would last at its light now (and never under a year)
        private double Step()
        {
            double lW = Math.Max(1e-6, L) * LSun, left;
            switch (Phase)
            {
                case StarPhase.MainSequence: left = CoreX * _share * Mass * MSun * EHydrogen / lW; break;
                case StarPhase.Subgiant:
                case StarPhase.RedGiant: left = Math.Max(0.01, HeliumAt - HeCore + Math.Max(0, Mass - HeCore) * 0.05) * MSun * EHydrogen * 0.7 / lW; break;
                case StarPhase.HeliumBurning: left = Math.Max(1e-4, _heLeft) * MSun * EHelium / lW; break;
                case StarPhase.AsymptoticGiant: left = Math.Max(0.005, Mass - CoCore) * MSun * EHydrogen * 0.05 / lW; break;
                default: return 1e8;
            }
            return Math.Max(1, left / Year * 0.01);
        }
        private void Burn(double dt)
        {
            double sec = dt * Year, lW = L * LSun;
            switch (Phase)
            {
                case StarPhase.MainSequence:
                    CoreX -= lW * sec / (EHydrogen * _share * Mass * MSun);
                    if (CoreX <= 0.001)
                    {
                        CoreX = 0; HeCore = _share * Mass;
                        Phase = BirthMass >= 2 ? StarPhase.HeliumBurning : StarPhase.Subgiant;   // (heavier stars light helium quietly as the core contracts)
                        if (Phase == StarPhase.HeliumBurning) _heLeft = HeCore;
                        if (BirthMass < 0.5 && HeCore >= Mass * 0.95) End();                     // (all of it burnt: a helium white dwarf)
                    }
                    break;
                case StarPhase.Subgiant:
                case StarPhase.RedGiant:
                    HeCore += lW * sec / (EHydrogen * 0.7) / MSun;                               // (the shell's ash adds to the core)
                    if (Phase == StarPhase.Subgiant && L > 10) Phase = StarPhase.RedGiant;
                    Lose(dt);
                    if (HeCore >= HeliumAt) { Phase = StarPhase.HeliumBurning; _heLeft = HeCore; }   // (the flash, below two solar masses)
                    else if (Mass - HeCore < 0.01) End();                                        // (its envelope gone first: a helium white dwarf)
                    break;
                case StarPhase.HeliumBurning:
                    _heLeft -= lW * sec / EHelium / MSun; CoCore = Math.Max(CoCore, HeCore - Math.Max(0, _heLeft));
                    Lose(dt * 0.3);
                    if (_heLeft <= 0) { CoCore = HeCore; Phase = BirthMass >= 8 ? StarPhase.Supernova : StarPhase.AsymptoticGiant; if (Phase == StarPhase.Supernova) End(); }
                    break;
                case StarPhase.AsymptoticGiant:
                    CoCore += lW * sec / (EHydrogen * 0.7) / MSun * 0.3;                         // (the shells add to the core; most of the light is helium shell flashes)
                    Lose(dt * 3);                                                                // (the superwind: an AGB star loses its envelope fast)
                    if (Mass - CoCore < 0.01 || CoCore >= 1.38) End();
                    break;
            }
        }
        // Reimers' law: 4e-13 eta L R / M solar masses a year
        private void Lose(double dt) { double dm = 4e-13 * Reimers * L * R / Math.Max(0.1, Mass) * dt; Mass = Math.Max(Math.Max(HeCore, CoCore), Mass - dm); }

        /// <summary>How it ended, set when it did: the remnant's kind is its phase.</summary>
        private void End()
        {
            _endedAt = Age;
            if (BirthMass < 8) { Phase = StarPhase.WhiteDwarf; Mass = Math.Max(0.1, Math.Max(HeCore, CoCore)); }
            else if (BirthMass < 25) { Phase = StarPhase.NeutronStar; Mass = 1.4; }
            else { Phase = StarPhase.BlackHole; Mass = Math.Max(3, 0.3 * Mass); }
        }
        /// <summary>True if it ended in a supernova (a neutron star or a black hole came of it).</summary>
        public bool ExplodedAtEnd { get { return Phase == StarPhase.NeutronStar || Phase == StarPhase.BlackHole; } }

        // ── saved with the world ──
        public void Write(System.IO.BinaryWriter o) { o.Write(BirthMass); o.Write(Z); o.Write(Mass); o.Write(Age); o.Write(CoreX); o.Write(HeCore); o.Write(CoCore); o.Write((byte)Phase); o.Write(_heLeft); o.Write(_endedAt); }
        public static StarBurn Read(System.IO.BinaryReader r)
        {
            var s = new StarBurn(r.ReadDouble(), r.ReadDouble()); s.Mass = r.ReadDouble(); s.Age = r.ReadDouble(); s.CoreX = r.ReadDouble(); s.HeCore = r.ReadDouble(); s.CoCore = r.ReadDouble();
            s.Phase = (StarPhase)r.ReadByte(); s._heLeft = r.ReadDouble(); s._endedAt = r.ReadDouble(); s.Shine(); return s;
        }
    }
}
