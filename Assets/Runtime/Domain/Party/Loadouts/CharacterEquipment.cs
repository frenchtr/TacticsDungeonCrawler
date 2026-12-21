using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    public sealed class CharacterEquipment
    {
        public IItemTemplate Weapon { get; set; }
        public IItemTemplate Armor { get; set; }
        public IItemTemplate Accessory { get; set; }

        public IItemTemplate Get(EquipmentSlot slot)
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

        public void Set(EquipmentSlot slot, IItemTemplate item)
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
