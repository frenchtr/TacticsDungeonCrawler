namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Authored encounter spawn: actor template id and starting hex.
    /// </summary>
    public interface IEncounterSpawn
    {
        string ActorId { get; }
        int X { get; }
        int Z { get; }
    }
}
