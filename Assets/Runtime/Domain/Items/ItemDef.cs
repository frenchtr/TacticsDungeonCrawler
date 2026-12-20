using System;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Authored equipment definition. Runtime loadouts reference these by id; they do not own combat logic.
    /// </summary>
    [Serializable]
    public class ItemDef
    {
        public string id;
        public string name;
        public string slot;
        public string desc;
        public int str;
        public int dex;
        public int intl;
        public int con;
        public int wis;
        public int armor;
        public int maxHp;
        public int damage;
        public int critChance;
        public int range = 1;
        public bool usable;
        public EquipmentPerkKind perkKind;
        public int perkAmount;
        public int perkAp;
        public float perkMult = 1f;
        public ModDef perk;

        public bool IsConsumable
        {
            get
            {
                return this.usable || string.Equals(this.slot, "consumable", StringComparison.OrdinalIgnoreCase);
            }
        }

        public bool IsEquipment
        {
            get
            {
                return !this.IsConsumable;
            }
        }

        public EquipmentSlot SlotKind
        {
            get
            {
                if (string.Equals(this.slot, "armor", StringComparison.OrdinalIgnoreCase))
                {
                    return EquipmentSlot.Armor;
                }

                if (string.Equals(this.slot, "accessory", StringComparison.OrdinalIgnoreCase))
                {
                    return EquipmentSlot.Accessory;
                }

                return EquipmentSlot.Weapon;
            }
        }
    }
}
