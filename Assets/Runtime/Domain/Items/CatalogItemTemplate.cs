using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Unity-free item blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogItemTemplate : IItemTemplate
    {
        public string Id { get; }
        public string Name { get; }
        public string Slot { get; }
        public string Description { get; }
        public int Power { get; }
        public int Toughness { get; }
        public int Speed { get; }
        public int Armor { get; }
        public int MaxHealth { get; }
        public int MaxMana { get; }
        public int Damage { get; }
        public int CritChance { get; }
        public int Range { get; }
        public bool IsUsable { get; }
        public bool IsConsumable { get; }
        public EquipmentSlot SlotKind { get; }
        public ItemKind Kind { get; }
        public ItemSlot ItemSlot { get; }
        public EquipmentPerkKind PerkKind { get; }
        public int PerkAmount { get; }
        public int PerkActionPoints { get; }
        public float PerkMultiplier { get; }
        public string PerkName { get; }
        public string PerkDescription { get; }
        public string[] PerkRequires { get; }
        public int PerkAbilityActionPoints { get; }
        public int PerkRange { get; }
        public int PerkAreaRadius { get; }
        public int PerkProjectiles { get; }
        public int PerkDuration { get; }
        public float PerkDamageMultiplier { get; }
        public IEffectTemplate PerkEffect { get; }
        public IReadOnlyList<IEffectTemplate> PerkEffects { get; }
        public IReadOnlyList<IEffectTemplate> UseEffects { get; }
        public int UseActionPoints { get; }
        public IAbilityTemplate GrantedAbility { get; }
        public int MaxLinkedSupportOrbs { get; }
        public IConditionTemplate GrantedCondition { get; }
        public string[] SupportRequiresAnyTags { get; }
        public string[] SupportRequiresAllTags { get; }
        public string[] SupportForbidsTags { get; }
        public bool SupportRequiresArea { get; }
        public bool SupportRequiresDamage { get; }
        public bool SupportRequiresHeal { get; }
        public bool SupportRequiresPositiveRange { get; }
        public bool SupportRequiresRepeatableEffects { get; }
        public bool SupportUniquePerAbility { get; }
        public int SupportActionPoints { get; }
        public int SupportRange { get; }
        public int SupportAreaRadius { get; }
        public int SupportExtraCasts { get; }
        public int SupportDuration { get; }
        public float SupportDamageMultiplier { get; }
        public int SupportManaCost { get; }

        public CatalogItemTemplate(
            string id,
            string name,
            string slot,
            string description,
            int power,
            int toughness,
            int speed,
            int armor,
            int maxHealth,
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
            IEffectTemplate perkEffect,
            ItemKind kind = ItemKind.Equipment,
            ItemSlot itemSlot = ItemSlot.Weapon,
            string perkDescription = "",
            int perkAbilityActionPoints = 0,
            int perkRange = 0,
            int perkAreaRadius = 0,
            int perkProjectiles = 0,
            int perkDuration = 0,
            float perkDamageMultiplier = 1f,
            IReadOnlyList<IEffectTemplate> perkEffects = null,
            IReadOnlyList<IEffectTemplate> useEffects = null,
            IAbilityTemplate grantedAbility = null,
            int maxLinkedSupportOrbs = 0,
            IConditionTemplate grantedCondition = null,
            string[] supportRequiresAnyTags = null,
            string[] supportRequiresAllTags = null,
            string[] supportForbidsTags = null,
            bool supportRequiresArea = false,
            bool supportRequiresDamage = false,
            bool supportRequiresHeal = false,
            bool supportRequiresPositiveRange = false,
            bool supportRequiresRepeatableEffects = false,
            bool supportUniquePerAbility = false,
            int supportActionPoints = 0,
            int supportRange = 0,
            int supportAreaRadius = 0,
            int supportExtraCasts = 0,
            int supportDuration = 0,
            float supportDamageMultiplier = 1f,
            int useActionPoints = 0,
            int maxMana = 0,
            int supportManaCost = 0)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Slot = slot ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.Power = power;
            this.Toughness = toughness;
            this.Speed = speed;
            this.Armor = armor;
            this.MaxHealth = maxHealth;
            this.MaxMana = maxMana;
            this.Damage = damage;
            this.CritChance = critChance;
            this.Range = range;
            this.IsUsable = isUsable;
            this.IsConsumable = isConsumable;
            this.SlotKind = slotKind;
            this.Kind = kind;
            this.ItemSlot = itemSlot;
            this.PerkKind = perkKind;
            this.PerkAmount = perkAmount;
            this.PerkActionPoints = perkActionPoints;
            this.PerkMultiplier = perkMultiplier;
            this.PerkName = perkName ?? string.Empty;
            this.PerkDescription = perkDescription ?? string.Empty;
            this.PerkRequires = TemplateLists.Copy(perkRequires);
            this.PerkAbilityActionPoints = perkAbilityActionPoints;
            this.PerkRange = perkRange;
            this.PerkAreaRadius = perkAreaRadius;
            this.PerkProjectiles = perkProjectiles;
            this.PerkDuration = perkDuration;
            this.PerkDamageMultiplier = perkDamageMultiplier <= 0f ? 1f : perkDamageMultiplier;
            this.PerkEffect = perkEffect;
            this.PerkEffects = CopyEffects(perkEffects, perkEffect);
            this.UseEffects = CopyEffects(useEffects, null);
            this.UseActionPoints = useActionPoints < 0 ? 0 : useActionPoints;
            this.GrantedAbility = grantedAbility;
            this.MaxLinkedSupportOrbs = maxLinkedSupportOrbs < 0 ? 0 : maxLinkedSupportOrbs;
            this.GrantedCondition = grantedCondition;
            this.SupportRequiresAnyTags = TemplateLists.Copy(supportRequiresAnyTags);
            this.SupportRequiresAllTags = TemplateLists.Copy(supportRequiresAllTags);
            this.SupportForbidsTags = TemplateLists.Copy(supportForbidsTags);
            this.SupportRequiresArea = supportRequiresArea;
            this.SupportRequiresDamage = supportRequiresDamage;
            this.SupportRequiresHeal = supportRequiresHeal;
            this.SupportRequiresPositiveRange = supportRequiresPositiveRange;
            this.SupportRequiresRepeatableEffects = supportRequiresRepeatableEffects;
            this.SupportUniquePerAbility = supportUniquePerAbility;
            this.SupportActionPoints = supportActionPoints;
            this.SupportRange = supportRange;
            this.SupportAreaRadius = supportAreaRadius;
            this.SupportExtraCasts = supportExtraCasts;
            this.SupportDuration = supportDuration;
            this.SupportDamageMultiplier = supportDamageMultiplier <= 0f ? 1f : supportDamageMultiplier;
            this.SupportManaCost = supportManaCost;
        }

        public Item Create()
        {
            return Item.FromTemplate(this);
        }

        private static IReadOnlyList<IEffectTemplate> CopyEffects(IReadOnlyList<IEffectTemplate> source, IEffectTemplate fallback)
        {
            if (source != null && source.Count > 0)
            {
                var copy = new IEffectTemplate[source.Count];
                for (int i = 0; i < source.Count; i++)
                {
                    copy[i] = source[i];
                }

                return copy;
            }

            if (fallback != null)
            {
                return new IEffectTemplate[] { fallback };
            }

            return Array.Empty<IEffectTemplate>();
        }
    }
}
