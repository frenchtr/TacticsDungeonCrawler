namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Domain execution for one authored effect verb. Presentation templates do not run combat.
    /// </summary>
    public interface IEffect
    {
        void Apply(EffectContext context);
    }
}
