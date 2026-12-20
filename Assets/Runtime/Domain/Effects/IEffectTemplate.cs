using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Immutable authored effect verb such as Damage, Heal, ApplyStatus, Teleport, GainAP, or ModifyStat.
    /// </summary>
    public interface IEffectTemplate
    {
        string Id { get; }
        EffectKind Kind { get; }
        int Min { get; }
        int Max { get; }
        int Duration { get; }
        int Amount { get; }
        StatKind Stat { get; }
        string StatusId { get; }
    }
}
