using System.Collections.Generic;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Party inventory contract over unequipped items, Passive Orbs, consumables, and orb assignments.
    /// PartyLoadout remains the current implementation during migration.
    /// </summary>
    public interface IPartyInventory
    {
        PartyOrbLoadout Orbs { get; }
        IReadOnlyList<IItemTemplate> EquipmentPool { get; }
        IReadOnlyList<IPassiveTemplate> PassivePool { get; }
        IReadOnlyList<IItemTemplate> ActionBarItems { get; }
    }
}
