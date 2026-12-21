using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Party.Inventory;
using Inventory = Tactics.Runtime.Domain.Party.Inventory.Inventory;

namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// Shared icon kinds used by Inventory, equipment, Orbs, Abilities, and the action bar.
    /// </summary>
    public enum HudIconKind
    {
        Ability,
        Equipment,
        Consumable,
        Passive,
        AbilityOrb,
        SupportOrb
    }
}
