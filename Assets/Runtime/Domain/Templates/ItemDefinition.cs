using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable item blueprint covering slot, stats, weapon range, consumable flag, perk kind,
    /// shared perk effect templates, and prepared ability/support/passive item fields.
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
        public EffectDefinition PerkEffect { get; }
        public IReadOnlyList<EffectDefinition> PerkEffects { get; }
        public IReadOnlyList<EffectDefinition> UseEffects { get; }
        public string GrantedAbilityId { get; }
        public int MaxSupportSockets { get; }
        public string PassiveId { get; }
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
            EffectDefinition perkEffect,
            ItemKind kind = ItemKind.Equipment,
            ItemSlot itemSlot = ItemSlot.Weapon,
            string perkDescription = "",
            int perkAbilityActionPoints = 0,
            int perkRange = 0,
            int perkAreaRadius = 0,
            int perkProjectiles = 0,
            int perkDuration = 0,
            float perkDamageMultiplier = 1f,
            IReadOnlyList<EffectDefinition> perkEffects = null,
            IReadOnlyList<EffectDefinition> useEffects = null,
            string grantedAbilityId = "",
            int maxSupportSockets = 0,
            string passiveId = "",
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
            float supportDamageMultiplier = 1f)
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
            this.GrantedAbilityId = grantedAbilityId ?? string.Empty;
            this.MaxSupportSockets = maxSupportSockets < 0 ? 0 : maxSupportSockets;
            this.PassiveId = passiveId ?? string.Empty;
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
            string perkDescription = string.Empty;
            string[] perkRequires = Array.Empty<string>();
            int perkAbilityActionPoints = 0;
            int perkRange = 0;
            int perkAreaRadius = 0;
            int perkProjectiles = 0;
            int perkDuration = 0;
            float perkDamageMultiplier = 1f;
            var perkEffects = new List<EffectDefinition>();
            if (source.perk != null)
            {
                perkName = source.perk.name;
                perkDescription = source.perk.desc;
                perkRequires = source.perk.requires;
                perkAbilityActionPoints = source.perk.ap;
                perkRange = source.perk.range;
                perkAreaRadius = source.perk.aoe;
                perkProjectiles = source.perk.projectiles;
                perkDuration = source.perk.duration;
                perkDamageMultiplier = source.perk.damageMult;
                if (source.perk.addEffect != null)
                {
                    perkEffect = EffectDefinition.FromDef(resolvedId + ":perk", source.perk.addEffect);
                    perkEffects.Add(perkEffect);
                }
            }

            if (source.perkKind == EquipmentPerkKind.AfterHealBonus && source.perkAmount > 0)
            {
                perkEffects.Add(new EffectDefinition(
                    resolvedId + ":after-heal",
                    EffectKind.Heal,
                    source.perkAmount,
                    source.perkAmount,
                    0,
                    source.perkAmount,
                    StatKind.None,
                    string.Empty));
            }

            if (source.perkKind == EquipmentPerkKind.AfterHealBonus && source.perkAp > 0)
            {
                perkEffects.Add(new EffectDefinition(
                    resolvedId + ":after-heal-ap",
                    EffectKind.GainAP,
                    0,
                    0,
                    0,
                    source.perkAp,
                    StatKind.None,
                    string.Empty));
            }

            bool isConsumable = source.IsConsumable;
            ItemKind kind = isConsumable ? ItemKind.Consumable : ItemKind.Equipment;
            ItemSlot itemSlot = ResolveItemSlot(source, isConsumable);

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
                isConsumable,
                source.SlotKind,
                source.perkKind,
                source.perkAmount,
                source.perkAp,
                source.perkMult,
                perkName,
                perkRequires,
                perkEffect,
                kind,
                itemSlot,
                perkDescription,
                perkAbilityActionPoints,
                perkRange,
                perkAreaRadius,
                perkProjectiles,
                perkDuration,
                perkDamageMultiplier,
                perkEffects,
                Array.Empty<EffectDefinition>(),
                string.Empty,
                0,
                string.Empty,
                null,
                null,
                null,
                false,
                false,
                false,
                false,
                false,
                false,
                0,
                0,
                0,
                0,
                0,
                1f);
        }

        /// <summary>
        /// Builds an ability-granting item template from the current Ability Orb definition.
        /// Catalog conversion stays on AbilityOrbDef until Phase 6.
        /// </summary>
        public static ItemDefinition FromAbilityOrb(AbilityOrbDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            int sockets = source.maxSupports > 0 ? source.maxSupports : AbilityGrantLoadout.MaxSupportItems;
            return new ItemDefinition(
                source.id,
                source.name,
                "ability",
                source.desc,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                false,
                false,
                EquipmentSlot.Accessory,
                EquipmentPerkKind.None,
                0,
                0,
                1f,
                string.Empty,
                Array.Empty<string>(),
                null,
                ItemKind.AbilityGrant,
                ItemSlot.Ability,
                string.Empty,
                0, 0, 0, 0, 0, 1f,
                Array.Empty<EffectDefinition>(),
                Array.Empty<EffectDefinition>(),
                source.abilityId,
                sockets);
        }

        /// <summary>
        /// Builds a support-socket item template from the current Support Orb definition.
        /// Added verbs stay on shared effect templates.
        /// </summary>
        public static ItemDefinition FromSupportOrb(SupportOrbDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            EffectDefinition perkEffect = null;
            var perkEffects = new List<EffectDefinition>();
            if (source.addEffect != null)
            {
                perkEffect = EffectDefinition.FromDef(source.id + ":orb", source.addEffect);
                perkEffects.Add(perkEffect);
            }

            return new ItemDefinition(
                source.id,
                source.name,
                "support",
                source.desc,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                false,
                false,
                EquipmentSlot.Accessory,
                perkEffect == null ? EquipmentPerkKind.None : EquipmentPerkKind.AbilityMod,
                0,
                0,
                1f,
                source.name,
                source.requiresAnyTag,
                perkEffect,
                ItemKind.SupportSocket,
                ItemSlot.Support,
                source.desc,
                source.ap,
                source.range,
                source.aoe,
                0,
                source.duration,
                source.damageMult,
                perkEffects,
                Array.Empty<EffectDefinition>(),
                string.Empty,
                0,
                string.Empty,
                source.requiresAnyTag,
                source.requiresAllTags,
                source.forbidsTags,
                source.requiresArea,
                source.requiresDamage,
                source.requiresHeal,
                source.requiresPositiveRange,
                source.requiresRepeatableEffects,
                source.uniquePerAbility,
                source.ap,
                source.range,
                source.aoe,
                source.extraCasts,
                source.duration,
                source.damageMult);
        }

        /// <summary>
        /// Builds a Passive Orb item template from the current PassiveDef.
        /// PartyLoadout still assigns PassiveDef ids until Phase 6.
        /// </summary>
        public static ItemDefinition FromPassiveOrb(PassiveDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return new ItemDefinition(
                source.id,
                source.name,
                "passive",
                source.desc,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                false,
                false,
                EquipmentSlot.Accessory,
                EquipmentPerkKind.None,
                0,
                0,
                1f,
                string.Empty,
                Array.Empty<string>(),
                null,
                ItemKind.PassiveOrb,
                ItemSlot.Passive,
                string.Empty,
                0, 0, 0, 0, 0, 1f,
                Array.Empty<EffectDefinition>(),
                Array.Empty<EffectDefinition>(),
                string.Empty,
                0,
                source.id);
        }

        public Item Create()
        {
            return Item.FromTemplate(this);
        }

        private static ItemSlot ResolveItemSlot(ItemDef source, bool isConsumable)
        {
            if (isConsumable)
            {
                return ItemSlot.Consumable;
            }

            if (source.SlotKind == EquipmentSlot.Armor)
            {
                return ItemSlot.Armor;
            }

            if (source.SlotKind == EquipmentSlot.Accessory)
            {
                return ItemSlot.Accessory;
            }

            return ItemSlot.Weapon;
        }

        private static IReadOnlyList<EffectDefinition> CopyEffects(IReadOnlyList<EffectDefinition> source, EffectDefinition fallback)
        {
            if (source != null && source.Count > 0)
            {
                var copy = new EffectDefinition[source.Count];
                for (int i = 0; i < source.Count; i++)
                {
                    copy[i] = source[i];
                }

                return copy;
            }

            if (fallback != null)
            {
                return new[] { fallback };
            }

            return Array.Empty<EffectDefinition>();
        }
    }
}
