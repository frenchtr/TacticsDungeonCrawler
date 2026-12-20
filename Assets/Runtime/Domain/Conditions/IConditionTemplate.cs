using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Immutable condition blueprint. Create returns a fresh runtime condition.
    /// </summary>
    public interface IConditionTemplate
    {
        string Id { get; }
        string Name { get; }
        int TickDamage { get; }
        int ArmorBonus { get; }
        bool CanStack { get; }
        float DamageMultiplier { get; }
        ColorRgba Color { get; }
        bool PreventsActions { get; }
        bool PreventsMovement { get; }
        bool ForcesTarget { get; }
        bool AbsorbsDamage { get; }
        bool GrantsStealth { get; }
        bool ModifiesOutgoingDamage { get; }
        bool AppliesDefensiveArmorBonus { get; }

        Condition Create();
        Condition Create(int duration, int amount, int sourceUid);
    }
}
