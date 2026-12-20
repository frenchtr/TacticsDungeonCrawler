using Tactics.Runtime.Domain.Characters;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Authored Encounter spawn: Character template and starting Cell.
    /// </summary>
    public interface IEncounterSpawn
    {
        ICharacterTemplate Character { get; }
        int X { get; }
        int Z { get; }
        int Layer { get; }
    }
}
