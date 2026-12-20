using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Builds
{
    public sealed class CharacterEquipment
    {
        public string WeaponId { get; set; }
        public string ArmorId { get; set; }
        public string AccessoryId { get; set; }

        public string Get(EquipmentSlot slot)
        {
            if (slot == EquipmentSlot.Armor)
            {
                return this.ArmorId;
            }

            if (slot == EquipmentSlot.Accessory)
            {
                return this.AccessoryId;
            }

            return this.WeaponId;
        }

        public void Set(EquipmentSlot slot, string itemId)
        {
            if (slot == EquipmentSlot.Armor)
            {
                this.ArmorId = itemId;
                return;
            }

            if (slot == EquipmentSlot.Accessory)
            {
                this.AccessoryId = itemId;
                return;
            }

            this.WeaponId = itemId;
        }
    }
}
