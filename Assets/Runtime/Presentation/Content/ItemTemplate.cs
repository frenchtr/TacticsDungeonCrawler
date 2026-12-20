using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Templates;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Item Template")]
    public sealed class ItemTemplate : ScriptableObject, IItemTemplate, IItemPresentation
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string slot;
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;

        [Header("Stats")]
        [SerializeField] private int str;
        [SerializeField] private int dex;
        [SerializeField] private int intel;
        [SerializeField] private int con;
        [SerializeField] private int wis;
        [SerializeField] private int armor;
        [SerializeField] private int maxHp;
        [SerializeField] private int damage;
        [SerializeField] private int critChance;
        [SerializeField] private int range;
        [SerializeField] private bool isUsable;
        [SerializeField] private bool isConsumable;
        [SerializeField] private EquipmentSlot slotKind;
        [SerializeField] private ItemKind kind;
        [SerializeField] private ItemSlot itemSlot;

        [Header("Perk")]
        [SerializeField] private EquipmentPerkKind perkKind;
        [SerializeField] private int perkAmount;
        [SerializeField] private int perkActionPoints;
        [SerializeField] private float perkMultiplier = 1f;
        [SerializeField] private string perkName;
        [SerializeField] private string perkDescription;
        [SerializeField] private string[] perkRequires;
        [SerializeField] private int perkAbilityActionPoints;
        [SerializeField] private int perkRange;
        [SerializeField] private int perkAreaRadius;
        [SerializeField] private int perkProjectiles;
        [SerializeField] private int perkDuration;
        [SerializeField] private float perkDamageMultiplier = 1f;
        [SerializeField] private EffectTemplate perkEffect;
        [SerializeField] private EffectTemplate[] perkEffects;
        [SerializeField] private EffectTemplate[] useEffects;

        [Header("Orb Fields")]
        [SerializeField] private string grantedAbilityId;
        [SerializeField] private int maxSupportSockets;
        [SerializeField] private string passiveId;
        [SerializeField] private string[] supportRequiresAnyTags;
        [SerializeField] private string[] supportRequiresAllTags;
        [SerializeField] private string[] supportForbidsTags;
        [SerializeField] private bool supportRequiresArea;
        [SerializeField] private bool supportRequiresDamage;
        [SerializeField] private bool supportRequiresHeal;
        [SerializeField] private bool supportRequiresPositiveRange;
        [SerializeField] private bool supportRequiresRepeatableEffects;
        [SerializeField] private bool supportUniquePerAbility;
        [SerializeField] private int supportActionPoints;
        [SerializeField] private int supportRange;
        [SerializeField] private int supportAreaRadius;
        [SerializeField] private int supportExtraCasts;
        [SerializeField] private int supportDuration;
        [SerializeField] private float supportDamageMultiplier = 1f;

        public string Id => this.id;
        public Sprite Icon => this.icon;
        public ItemDefinition Definition => this.CreateDefinition();

        public Item Create()
        {
            return this.CreateDefinition().Create();
        }

        public ItemDefinition CreateDefinition()
        {
            List<EffectDefinition> copiedPerkEffects = CopyEffects(this.perkEffects);
            List<EffectDefinition> copiedUseEffects = CopyEffects(this.useEffects);
            EffectDefinition copiedPerkEffect = this.perkEffect != null
                ? this.perkEffect.CreateDefinition()
                : (copiedPerkEffects.Count > 0 ? copiedPerkEffects[0] : null);

            return new ItemDefinition(
                this.id,
                this.displayName,
                this.slot,
                this.description,
                this.str,
                this.dex,
                this.intel,
                this.con,
                this.wis,
                this.armor,
                this.maxHp,
                this.damage,
                this.critChance,
                this.range,
                this.isUsable,
                this.isConsumable,
                this.slotKind,
                this.perkKind,
                this.perkAmount,
                this.perkActionPoints,
                this.perkMultiplier,
                this.perkName,
                Copy(this.perkRequires),
                copiedPerkEffect,
                this.kind,
                this.itemSlot,
                this.perkDescription,
                this.perkAbilityActionPoints,
                this.perkRange,
                this.perkAreaRadius,
                this.perkProjectiles,
                this.perkDuration,
                this.perkDamageMultiplier,
                copiedPerkEffects,
                copiedUseEffects,
                this.grantedAbilityId,
                this.maxSupportSockets,
                this.passiveId,
                Copy(this.supportRequiresAnyTags),
                Copy(this.supportRequiresAllTags),
                Copy(this.supportForbidsTags),
                this.supportRequiresArea,
                this.supportRequiresDamage,
                this.supportRequiresHeal,
                this.supportRequiresPositiveRange,
                this.supportRequiresRepeatableEffects,
                this.supportUniquePerAbility,
                this.supportActionPoints,
                this.supportRange,
                this.supportAreaRadius,
                this.supportExtraCasts,
                this.supportDuration,
                this.supportDamageMultiplier);
        }

        public void SetData(
            ItemDefinition definition,
            EffectTemplate perkEffectAsset,
            EffectTemplate[] perkEffectAssets,
            EffectTemplate[] useEffectAssets,
            Sprite iconSprite)
        {
            this.id = definition.Id;
            this.displayName = definition.Name;
            this.slot = definition.Slot;
            this.description = definition.Description;
            this.str = definition.Str;
            this.dex = definition.Dex;
            this.intel = definition.Int;
            this.con = definition.Con;
            this.wis = definition.Wis;
            this.armor = definition.Armor;
            this.maxHp = definition.MaxHp;
            this.damage = definition.Damage;
            this.critChance = definition.CritChance;
            this.range = definition.Range;
            this.isUsable = definition.IsUsable;
            this.isConsumable = definition.IsConsumable;
            this.slotKind = definition.SlotKind;
            this.kind = definition.Kind;
            this.itemSlot = definition.ItemSlot;
            this.perkKind = definition.PerkKind;
            this.perkAmount = definition.PerkAmount;
            this.perkActionPoints = definition.PerkActionPoints;
            this.perkMultiplier = definition.PerkMultiplier;
            this.perkName = definition.PerkName;
            this.perkDescription = definition.PerkDescription;
            this.perkRequires = Copy(definition.PerkRequires);
            this.perkAbilityActionPoints = definition.PerkAbilityActionPoints;
            this.perkRange = definition.PerkRange;
            this.perkAreaRadius = definition.PerkAreaRadius;
            this.perkProjectiles = definition.PerkProjectiles;
            this.perkDuration = definition.PerkDuration;
            this.perkDamageMultiplier = definition.PerkDamageMultiplier;
            this.perkEffect = perkEffectAsset;
            this.perkEffects = perkEffectAssets ?? Array.Empty<EffectTemplate>();
            this.useEffects = useEffectAssets ?? Array.Empty<EffectTemplate>();
            this.grantedAbilityId = definition.GrantedAbilityId;
            this.maxSupportSockets = definition.MaxSupportSockets;
            this.passiveId = definition.PassiveId;
            this.supportRequiresAnyTags = Copy(definition.SupportRequiresAnyTags);
            this.supportRequiresAllTags = Copy(definition.SupportRequiresAllTags);
            this.supportForbidsTags = Copy(definition.SupportForbidsTags);
            this.supportRequiresArea = definition.SupportRequiresArea;
            this.supportRequiresDamage = definition.SupportRequiresDamage;
            this.supportRequiresHeal = definition.SupportRequiresHeal;
            this.supportRequiresPositiveRange = definition.SupportRequiresPositiveRange;
            this.supportRequiresRepeatableEffects = definition.SupportRequiresRepeatableEffects;
            this.supportUniquePerAbility = definition.SupportUniquePerAbility;
            this.supportActionPoints = definition.SupportActionPoints;
            this.supportRange = definition.SupportRange;
            this.supportAreaRadius = definition.SupportAreaRadius;
            this.supportExtraCasts = definition.SupportExtraCasts;
            this.supportDuration = definition.SupportDuration;
            this.supportDamageMultiplier = definition.SupportDamageMultiplier;
            this.icon = iconSprite;
        }

        private static List<EffectDefinition> CopyEffects(EffectTemplate[] source)
        {
            var copy = new List<EffectDefinition>();
            if (source == null)
            {
                return copy;
            }

            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] != null)
                {
                    copy.Add(source[i].CreateDefinition());
                }
            }

            return copy;
        }

        private static string[] Copy(string[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<string>();
            }

            var copy = new string[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }
    }
}
