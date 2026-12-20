using Tactics.Runtime.Domain.Actors;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Authored encounter spawn: actor template and starting hex.
    /// </summary>
    public interface IEncounterSpawn
    {
        IActorTemplate Actor { get; }
        int X { get; }
        int Z { get; }
    }
}
