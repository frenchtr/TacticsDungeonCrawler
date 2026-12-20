using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable item blueprint covering equipment, consumables, and later orb items.
    /// </summary>
    public interface IItemTemplate
    {
        string Id { get; }
        ItemDefinition Definition { get; }
        Item Create();
    }
}
