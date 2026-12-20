using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Snapshots
{
    /// <summary>
    /// Read-only copy of a runtime item for HUD, AI, and views.
    /// </summary>
    public sealed class ItemSnapshot
    {
        public string TemplateId { get; }
        public string Name { get; }
        public string Slot { get; }
        public string Description { get; }
        public int Str { get; }
        public int Dex { get; }
        public int Int { get; }
        public int Con { get; }
        public int Wis { get; }
        public int Armor { get; }
        public int Range { get; }
        public bool IsConsumable { get; }
        public EquipmentSlot SlotKind { get; }
        public EquipmentPerkKind PerkKind { get; }
        public int StackCount { get; }
        public ItemKind Kind { get; }
        public ItemSlot ItemSlot { get; }
        public string GrantedAbilityId { get; }
        public int LinkedSupportCount { get; }

        public ItemSnapshot(
            string templateId,
            string name,
            string slot,
            string description,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int armor,
            int range,
            bool isConsumable,
            EquipmentSlot slotKind,
            EquipmentPerkKind perkKind,
            int stackCount,
            ItemKind kind = ItemKind.Equipment,
            ItemSlot itemSlot = ItemSlot.Weapon,
            string grantedAbilityId = "",
            int linkedSupportCount = 0)
        {
            this.TemplateId = templateId;
            this.Name = name;
            this.Slot = slot;
            this.Description = description;
            this.Str = str;
            this.Dex = dex;
            this.Int = intel;
            this.Con = con;
            this.Wis = wis;
            this.Armor = armor;
            this.Range = range;
            this.IsConsumable = isConsumable;
            this.SlotKind = slotKind;
            this.PerkKind = perkKind;
            this.StackCount = stackCount;
            this.Kind = kind;
            this.ItemSlot = itemSlot;
            this.GrantedAbilityId = grantedAbilityId ?? string.Empty;
            this.LinkedSupportCount = linkedSupportCount;
        }
    }
}
