using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    public sealed class CharacterEquipment
    {
        public Item Weapon { get; set; }
        public Item Armor { get; set; }
        public Item Accessory { get; set; }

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

        public void Set(EquipmentSlot slot, Item item)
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
    }
}
