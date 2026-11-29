// Universe · simulation · what the planet's own simulations ask of life, and nothing more: the seam between the sterile universe
// and the game's life (the game's docs/LIFE-MODEL.md). The engine's weather, surface and impacts read and harm life only through
// this; Universe, a universe devoid of life, gives them NoLife, and the game gives them its life. Shared by both programs: changed
// only by agreement in the mailbox.
namespace Universe.Sim
{
    internal interface IWorldLife
    {
        /// <summary>Plant-like life in a region (crowds): its roots hold the soil, its cover feeds the ground.</summary>
        double RegionProducers(int region);
        /// <summary>A disaster at a spot on the planet (a unit direction) killing this share of what lives near it.</summary>
        void Disaster(double x, double y, double z, double share);
        /// <summary>A disaster over the whole planet (a great impact's winter) killing this share of everything living.</summary>
        void GlobalKill(double share);
    }

    /// <summary>No life at all: the sterile universe's. Nothing grows, nothing is harmed.</summary>
    internal sealed class NoLife : IWorldLife
    {
        public static readonly NoLife Instance = new NoLife();
        public double RegionProducers(int region) { return 0; }
        public void Disaster(double x, double y, double z, double share) { }
        public void GlobalKill(double share) { }
    }
}
