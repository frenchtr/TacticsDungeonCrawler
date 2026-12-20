namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Unity-free encounter spawn used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogEncounterSpawn : IEncounterSpawn
    {
        public string ActorId { get; }
        public int X { get; }
        public int Z { get; }

        public CatalogEncounterSpawn(string actorId, int x, int z)
        {
            this.ActorId = actorId ?? string.Empty;
            this.X = x;
            this.Z = z;
        }
    }
}
