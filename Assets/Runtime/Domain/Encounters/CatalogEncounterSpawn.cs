using Tactics.Runtime.Domain.Actors;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Unity-free encounter spawn used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogEncounterSpawn : IEncounterSpawn
    {
        public IActorTemplate Actor { get; }
        public int X { get; }
        public int Z { get; }

        public CatalogEncounterSpawn(IActorTemplate actor, int x, int z)
        {
            this.Actor = actor;
            this.X = x;
            this.Z = z;
        }
    }
}
