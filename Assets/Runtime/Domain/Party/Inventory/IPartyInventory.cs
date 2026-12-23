using System.Collections.Generic;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Inventory
{
    /// <summary>
    /// Party Inventory contract. Membership is unequipped Items only.
    /// </summary>
    public interface IPartyInventory
    {
        Tactics.Runtime.Domain.Party.Inventory.Inventory Inventory { get; }
        IReadOnlyList<IItemTemplate> EquipmentPool { get; }
        IReadOnlyList<IItemTemplate> PassiveOrbPool { get; }
        IReadOnlyList<IItemTemplate> ActionBarItems { get; }
        int InventoryCount(IItemTemplate item);
        int AvailableCount(IItemTemplate item);
        bool ContainsInInventory(IItemTemplate item);
        bool HasItem(IItemTemplate item);
    }
}
