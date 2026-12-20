using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Authored ability modifier such as a linked support or equipment perk.
    /// </summary>
    public interface IAbilityModifierTemplate
    {
        string Id { get; }
        string Name { get; }
        string Description { get; }
        string[] Requires { get; }
        int ActionPoints { get; }
        int Range { get; }
        int AreaRadius { get; }
        int Projectiles { get; }
        int Duration { get; }
        float DamageMultiplier { get; }
        IEffectTemplate AddedEffect { get; }
    }
}
