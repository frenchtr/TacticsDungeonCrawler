using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Authored ability grant with optional support item templates.
    /// </summary>
    public interface IAbilityLoadout
    {
        IAbilityTemplate Ability { get; }
        IItemTemplate[] Supports { get; }
    }
}
