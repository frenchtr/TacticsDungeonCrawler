using System.Collections.Generic;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Immutable ability blueprint. Create returns a fresh runtime ability.
    /// </summary>
    public interface IAbilityTemplate
    {
        string Id { get; }
        string Name { get; }
        string Icon { get; }
        string Description { get; }
        int ActionPoints { get; }
        int ManaCost { get; }
        int Range { get; }
        int AreaRadius { get; }
        int Cooldown { get; }
        TargetKind Target { get; }
        AffectsKind Affects { get; }
        AreaShape AreaShape { get; }
        bool IsTelegraphed { get; }
        string[] Tags { get; }
        IReadOnlyList<IEffectTemplate> Effects { get; }
        int Projectiles { get; }
        int Casts { get; }
        int DurationBonus { get; }
        float DamageMultiplier { get; }

        bool HasTag(string tag);
        bool Matches(string[] required);
        Ability Create();
    }
}
