using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable actor blueprint. Create returns a fresh runtime actor for the given spawn.
    /// </summary>
    public interface IActorTemplate
    {
        string Id { get; }
        ActorDefinition Definition { get; }
        Actor Create(ActorSpawn spawn);
    }
}
