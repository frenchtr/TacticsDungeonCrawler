using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable status blueprint. Create returns a fresh runtime status.
    /// </summary>
    public interface IStatusTemplate
    {
        string Id { get; }
        StatusDefinition Definition { get; }
        Status Create();
        Status Create(int duration, int amount, int sourceUid);
    }
}
