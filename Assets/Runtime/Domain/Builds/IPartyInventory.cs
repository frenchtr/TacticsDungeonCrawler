using System.Collections.Generic;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Party inventory contract over unequipped items, Passive Orbs, consumables, and orb assignments.
    /// PartyLoadout remains the current implementation during migration.
    /// </summary>
    public interface IPartyInventory
    {
        PartyOrbLoadout Orbs { get; }
        IReadOnlyList<string> EquipmentPool { get; }
        IReadOnlyList<string> PassivePool { get; }
        IReadOnlyList<string> ActionBarItems { get; }
    }
}
