using System;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable item blueprint covering slot, stats, weapon range, consumable flag, and perk kind.
    /// </summary>
    public sealed class ItemDefinition : IItemTemplate
    {
        public string Id { get; }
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
        public bool IsUsable { get; }
        public bool IsConsumable { get; }
        public EquipmentSlot SlotKind { get; }
        public EquipmentPerkKind PerkKind { get; }
        public int PerkAmount { get; }
        public int PerkActionPoints { get; }
        public float PerkMultiplier { get; }
        public string PerkName { get; }
        public string[] PerkRequires { get; }
        public EffectDefinition PerkEffect { get; }

        public ItemDefinition Definition => this;

        public ItemDefinition(
            string id,
            string name,
            string slot,
            string description,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int armor,
            int maxHp,
            int damage,
            int critChance,
            int range,
            bool isUsable,
            bool isConsumable,
            EquipmentSlot slotKind,
            EquipmentPerkKind perkKind,
            int perkAmount,
            int perkActionPoints,
            float perkMultiplier,
            string perkName,
            string[] perkRequires,
            EffectDefinition perkEffect)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Slot = slot ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.Str = str;
            this.Dex = dex;
            this.Int = intel;
            this.Con = con;
            this.Wis = wis;
            this.Armor = armor;
            this.MaxHp = maxHp;
            this.Damage = damage;
            this.CritChance = critChance;
            this.Range = range;
            this.IsUsable = isUsable;
            this.IsConsumable = isConsumable;
            this.SlotKind = slotKind;
            this.PerkKind = perkKind;
            this.PerkAmount = perkAmount;
            this.PerkActionPoints = perkActionPoints;
            this.PerkMultiplier = perkMultiplier;
            this.PerkName = perkName ?? string.Empty;
            this.PerkRequires = TemplateLists.Copy(perkRequires);
            this.PerkEffect = perkEffect;
        }

        public static ItemDefinition FromDef(string id, ItemDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            string resolvedId = string.IsNullOrEmpty(source.id) ? id : source.id;
            EffectDefinition perkEffect = null;
            string perkName = string.Empty;
            string[] perkRequires = Array.Empty<string>();
            if (source.perk != null)
            {
                perkName = source.perk.name;
                perkRequires = source.perk.requires;
                if (source.perk.addEffect != null)
                {
                    perkEffect = EffectDefinition.FromDef(resolvedId + ":perk", source.perk.addEffect);
                }
            }

            return new ItemDefinition(
                resolvedId,
                source.name,
                source.slot,
                source.desc,
                source.str,
                source.dex,
                source.intl,
                source.con,
                source.wis,
                source.armor,
                source.maxHp,
                source.damage,
                source.critChance,
                source.range,
                source.usable,
                source.IsConsumable,
                source.SlotKind,
                source.perkKind,
                source.perkAmount,
                source.perkAp,
                source.perkMult,
                perkName,
                perkRequires,
                perkEffect);
        }

        public Item Create()
        {
            return Item.FromTemplate(this);
        }
    }
}
