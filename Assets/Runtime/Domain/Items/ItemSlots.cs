using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Inventory;
using Inventory = Tactics.Runtime.Domain.Party.Inventory.Inventory;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Runtime occupancy for Weapon, Armor, and Accessory. Party Inventory remains the play-path Inventory.
    /// </summary>
    public sealed class ItemSlots
    {
        public Item Weapon { get; private set; }
        public Item Armor { get; private set; }
        public Item Accessory { get; private set; }

        public Item Get(EquipmentSlot slot)
        {
            if (slot == EquipmentSlot.Armor)
            {
                return this.Armor;
            }

            if (slot == EquipmentSlot.Accessory)
            {
                return this.Accessory;
            }

            return this.Weapon;
        }

        public CompatibilityResult TryEquip(Item item, out Item previous)
        {
            previous = null;
            if (item == null)
            {
                return CompatibilityResult.Incompatible("No item is selected.");
            }

            if (!item.CanEquipToEquipmentSlot)
            {
                return CompatibilityResult.Incompatible(item.Name + " cannot be equipped.");
            }

            previous = this.Get(item.SlotKind);
            this.Set(item.SlotKind, item);
            return CompatibilityResult.Compatible();
        }

        public CompatibilityResult TryUnequip(EquipmentSlot slot, out Item removed)
        {
            removed = this.Get(slot);
            if (removed == null)
            {
                return CompatibilityResult.Incompatible("That slot is empty.");
            }

            this.Set(slot, null);
            return CompatibilityResult.Compatible();
        }

        public ItemStatModifiers SumStats()
        {
            ItemStatModifiers total = ItemStatModifiers.Empty();
            total = AddStats(total, this.Weapon);
            total = AddStats(total, this.Armor);
            total = AddStats(total, this.Accessory);
            return total;
        }

        public int ResolveAttackRange(int fallbackRange)
        {
            if (this.Weapon != null && this.Weapon.Range > 0)
            {
                return this.Weapon.Range;
            }

            return fallbackRange > 0 ? fallbackRange : 1;
        }

        private void Set(EquipmentSlot slot, Item item)
        {
            if (slot == EquipmentSlot.Armor)
            {
                this.Armor = item;
                return;
            }

            if (slot == EquipmentSlot.Accessory)
            {
                this.Accessory = item;
                return;
            }

            this.Weapon = item;
        }

        private static ItemStatModifiers AddStats(ItemStatModifiers total, Item item)
        {
            if (item == null)
            {
                return total;
            }

            return total.Combine(item.Stats);
        }
    }
}
