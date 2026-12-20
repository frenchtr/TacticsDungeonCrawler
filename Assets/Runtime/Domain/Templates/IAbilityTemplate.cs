using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable ability blueprint. Create returns a fresh runtime ability.
    /// </summary>
    public interface IAbilityTemplate
    {
        string Id { get; }
        AbilityDefinition Definition { get; }
        Ability Create();
    }
}
