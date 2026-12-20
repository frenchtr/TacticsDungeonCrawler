using Tactics.Runtime.Domain.Characters;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Authored encounter spawn: character template and starting hex.
    /// </summary>
    public interface IEncounterSpawn
    {
        ICharacterTemplate Character { get; }
        int X { get; }
        int Z { get; }
    }
}
