namespace Tactics.Runtime.Domain.Items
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
