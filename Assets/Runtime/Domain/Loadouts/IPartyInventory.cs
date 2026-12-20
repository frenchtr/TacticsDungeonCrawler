using System.Collections.Generic;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Loadouts
{
    /// <summary>
    /// Party Inventory contract. Membership includes equipped Items.
    /// </summary>
    public interface IPartyInventory
    {
        PartyOrbLoadout Orbs { get; }
        Inventory Inventory { get; }
        IReadOnlyList<IItemTemplate> EquipmentPool { get; }
        IReadOnlyList<IPassiveTemplate> PassivePool { get; }
        IReadOnlyList<IItemTemplate> ActionBarItems { get; }
        int InventoryCount(IItemTemplate item);
        int AvailableCount(IItemTemplate item);
        bool ContainsInInventory(IItemTemplate item);
    }
}
