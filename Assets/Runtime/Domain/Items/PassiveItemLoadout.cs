using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Prepared Passive Orb item slots. PartyLoadout assigns Passive Orb templates.
    /// </summary>
    public sealed class PassiveItemLoadout
    {
        public const int MaxPassiveItems = 4;

        private readonly List<Item> passiveItems = new List<Item>();

        public IReadOnlyList<Item> PassiveItems => this.passiveItems;

        public CompatibilityResult TryAssign(Item passiveItem)
        {
            if (passiveItem == null)
            {
                return CompatibilityResult.Incompatible("No Passive Orb item is selected.");
            }

            if (passiveItem.Kind != ItemKind.PassiveOrb)
            {
                return CompatibilityResult.Incompatible(passiveItem.Name + " is not a Passive Orb item.");
            }

            if (this.passiveItems.Count >= MaxPassiveItems)
            {
                return CompatibilityResult.Incompatible("This character already has " + MaxPassiveItems + " Passive Orbs.");
            }

            for (int i = 0; i < this.passiveItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.passiveItems[i].Template, passiveItem.Template))
                {
                    return CompatibilityResult.Incompatible(passiveItem.Name + " is already assigned.");
                }
            }

            this.passiveItems.Add(passiveItem);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnassign(IItemTemplate passiveItem, out Item removed)
        {
            removed = null;
            for (int i = 0; i < this.passiveItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.passiveItems[i].Template, passiveItem))
                {
                    removed = this.passiveItems[i];
                    this.passiveItems.RemoveAt(i);
                    return CompatibilityResult.Compatible();
                }
            }

            return CompatibilityResult.Incompatible("That Passive Orb item is not assigned.");
        }
    }
}
