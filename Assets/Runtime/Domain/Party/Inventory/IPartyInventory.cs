using System.Collections.Generic;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Inventory
{
    /// <summary>
    /// Party Inventory contract. Membership includes equipped Items.
    /// </summary>
    public interface IPartyInventory
    {
        PartyOrbLoadout Orbs { get; }
        Tactics.Runtime.Domain.Party.Inventory.Inventory Inventory { get; }
        IReadOnlyList<IItemTemplate> EquipmentPool { get; }
        IReadOnlyList<IPassiveTemplate> PassivePool { get; }
        IReadOnlyList<IItemTemplate> ActionBarItems { get; }
        int InventoryCount(IItemTemplate item);
        int AvailableCount(IItemTemplate item);
        bool ContainsInInventory(IItemTemplate item);
    }
}
