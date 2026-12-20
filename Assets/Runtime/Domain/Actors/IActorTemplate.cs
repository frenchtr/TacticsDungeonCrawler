using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Actors
{
    /// <summary>
    /// Immutable actor blueprint. Create returns a fresh runtime actor for the given spawn.
    /// </summary>
    public interface IActorTemplate
    {
        string Id { get; }
        string DisplayName { get; }
        string ClassName { get; }
        string Roles { get; }
        string Ai { get; }
        bool IsHero { get; }
        ColorRgba Color { get; }
        float BodyScale { get; }
        int BaseHp { get; }
        int Str { get; }
        int Dex { get; }
        int Int { get; }
        int Con { get; }
        int Wis { get; }
        int Armor { get; }
        int MoveRange { get; }
        int Initiative { get; }
        int AttackRange { get; }
        IItemTemplate[] Equipment { get; }
        IPassiveTemplate[] Passives { get; }
        IItemTemplate[] StartingAbilityOrbs { get; }
        IAbilityLoadout[] Abilities { get; }

        Actor Create(ActorSpawn spawn);
    }
}
