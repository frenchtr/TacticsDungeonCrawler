using Tactics.Runtime.Domain.Abilities;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Equip or assignment slot for a runtime item. Current party loadouts still use EquipmentSlot.
    /// </summary>
    public enum ItemSlot
    {
        Weapon,
        Armor,
        Accessory,
        Consumable,
        Ability,
        Support,
        Passive
    }
}
