using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Statuses
{
    /// <summary>
    /// Immutable status blueprint. Create returns a fresh runtime status.
    /// </summary>
    public interface IStatusTemplate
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

        Status Create();
        Status Create(int duration, int amount, int sourceUid);
    }
}
