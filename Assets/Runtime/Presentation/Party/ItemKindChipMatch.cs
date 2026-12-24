using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Matches an Item against a browse kind chip.
    /// Orbs covers Ability Orbs, Support Orbs, and Passive Orbs.
    /// </summary>
    public static class ItemKindChipMatch
    {
        public static bool Matches(IItemTemplate item, ItemKindChip chip)
        {
            if (item == null)
            {
                return false;
            }

            if (chip == ItemKindChip.All)
            {
                return true;
            }

            if (chip == ItemKindChip.Equipment)
            {
                return item.Kind == ItemKind.Equipment;
            }

            if (chip == ItemKindChip.Consumables)
            {
                return item.Kind == ItemKind.Consumable;
            }

            if (chip == ItemKindChip.Orbs)
            {
                return item.Kind == ItemKind.AbilityOrb
                    || item.Kind == ItemKind.SupportOrb
                    || item.Kind == ItemKind.PassiveOrb;
            }

            return false;
        }
    }
}
