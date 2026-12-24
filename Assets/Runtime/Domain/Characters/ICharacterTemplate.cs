using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Characters
{
    /// <summary>
    /// Immutable character blueprint. Create returns a fresh runtime character for the given spawn.
    /// </summary>
    public interface ICharacterTemplate
    {
        string Id { get; }
        string DisplayName { get; }
        string PresetName { get; }
        string Roles { get; }
        string Ai { get; }
        ColorRgba Color { get; }
        float BodyScale { get; }
        int BaseHealth { get; }
        int MaxMana { get; }
        int Power { get; }
        int Toughness { get; }
        int Speed { get; }
        int Armor { get; }
        int MoveRange { get; }
        int Initiative { get; }
        int AttackRange { get; }
        IItemTemplate[] Equipment { get; }
        IConditionTemplate[] Conditions { get; }
        IItemTemplate[] StartingAbilityOrbs { get; }
        IAbilityLoadout[] Abilities { get; }

        Character Create(CharacterSpawn spawn);
    }
}
