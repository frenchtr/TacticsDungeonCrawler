namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable authored effect verb such as Damage, Heal, ApplyStatus, Teleport, GainAP, or ModifyStat.
    /// </summary>
    public interface IEffectTemplate
    {
        string Id { get; }
        EffectDefinition Definition { get; }
    }
}
