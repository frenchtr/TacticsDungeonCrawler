namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Immutable encounter spawn: actor template id and starting hex.
    /// </summary>
    public sealed class EncounterSpawnDefinition
    {
        public string ActorId { get; }
        public int X { get; }
        public int Z { get; }

        public EncounterSpawnDefinition(string actorId, int x, int z)
        {
            this.ActorId = actorId ?? string.Empty;
            this.X = x;
            this.Z = z;
        }
    }
}
