using System;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Snapshots;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Entities
{
    /// <summary>
    /// Runtime item instance. Owns live stack count; authored stats stay on the template.
    /// </summary>
    public sealed class Item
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
        public int MaxHp { get; }
        public int Damage { get; }
        public int CritChance { get; }
        public int Range { get; }
        public bool IsConsumable { get; }
        public EquipmentSlot SlotKind { get; }
        public EquipmentPerkKind PerkKind { get; }
        public int StackCount { get; private set; }

        private Item(ItemDefinition definition)
        {
            this.TemplateId = definition.Id;
            this.Name = definition.Name;
            this.Slot = definition.Slot;
            this.Description = definition.Description;
            this.Str = definition.Str;
            this.Dex = definition.Dex;
            this.Int = definition.Int;
            this.Con = definition.Con;
            this.Wis = definition.Wis;
            this.Armor = definition.Armor;
            this.MaxHp = definition.MaxHp;
            this.Damage = definition.Damage;
            this.CritChance = definition.CritChance;
            this.Range = definition.Range;
            this.IsConsumable = definition.IsConsumable;
            this.SlotKind = definition.SlotKind;
            this.PerkKind = definition.PerkKind;
            this.StackCount = 1;
        }

        public static Item FromTemplate(ItemDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return new Item(definition);
        }

        public void SetStackCount(int stackCount)
        {
            this.StackCount = stackCount < 0 ? 0 : stackCount;
        }

        public ItemSnapshot CreateSnapshot()
        {
            return new ItemSnapshot(
                this.TemplateId,
                this.Name,
                this.Slot,
                this.Description,
                this.Str,
                this.Dex,
                this.Int,
                this.Con,
                this.Wis,
                this.Armor,
                this.Range,
                this.IsConsumable,
                this.SlotKind,
                this.PerkKind,
                this.StackCount);
        }
    }
}
