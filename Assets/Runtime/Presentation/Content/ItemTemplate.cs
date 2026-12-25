using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using UnityEngine;
using UnityEngine.Serialization;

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
        [SerializeField] private int power;
        [SerializeField] private int toughness;
        [SerializeField] private int speed;
        [SerializeField] private int armor;
        [FormerlySerializedAs("maxHp")]
        [SerializeField] private int maxHealth;
        [SerializeField] private int maxMana;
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
        [SerializeField] private int useActionPoints;

        [Header("Orb Fields")]
        [SerializeField] private AbilityTemplate grantedAbility;
        [FormerlySerializedAs("maxSupportSockets")]
        [SerializeField] private int maxLinkedSupportOrbs;
        [SerializeField] private ConditionTemplate grantedCondition;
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
        [SerializeField] private int supportManaCost;

        public string Id => this.id;
        public string Name => this.displayName;
        public string Slot => this.slot;
        public string Description => this.description;
        public int Power => this.power;
        public int Toughness => this.toughness;
        public int Speed => this.speed;
        public int Armor => this.armor;
        public int MaxHealth => this.maxHealth;
        public int MaxMana => this.maxMana;
        public int Damage => this.damage;
        public int CritChance => this.critChance;
        public int Range => this.range;
        public bool IsUsable => this.isUsable;
        public bool IsConsumable => this.isConsumable;
        public EquipmentSlot SlotKind => this.slotKind;
        public ItemKind Kind => this.kind;
        public ItemSlot ItemSlot => this.itemSlot;
        public EquipmentPerkKind PerkKind => this.perkKind;
        public int PerkAmount => this.perkAmount;
        public int PerkActionPoints => this.perkActionPoints;
        public float PerkMultiplier => this.perkMultiplier;
        public string PerkName => this.perkName;
        public string PerkDescription => this.perkDescription;
        public string[] PerkRequires => this.perkRequires ?? Array.Empty<string>();
        public int PerkAbilityActionPoints => this.perkAbilityActionPoints;
        public int PerkRange => this.perkRange;
        public int PerkAreaRadius => this.perkAreaRadius;
        public int PerkProjectiles => this.perkProjectiles;
        public int PerkDuration => this.perkDuration;
        public float PerkDamageMultiplier => this.perkDamageMultiplier;
        public IEffectTemplate PerkEffect => this.perkEffect;
        public IReadOnlyList<IEffectTemplate> PerkEffects => CopyEffects(this.perkEffects, this.perkEffect);
        public IReadOnlyList<IEffectTemplate> UseEffects => CopyEffects(this.useEffects, null);
        public int UseActionPoints => this.useActionPoints;
        public IAbilityTemplate GrantedAbility => this.grantedAbility;
        public int MaxLinkedSupportOrbs => this.maxLinkedSupportOrbs;
        public IConditionTemplate GrantedCondition => this.grantedCondition;
        public string[] SupportRequiresAnyTags => this.supportRequiresAnyTags ?? Array.Empty<string>();
        public string[] SupportRequiresAllTags => this.supportRequiresAllTags ?? Array.Empty<string>();
        public string[] SupportForbidsTags => this.supportForbidsTags ?? Array.Empty<string>();
        public bool SupportRequiresArea => this.supportRequiresArea;
        public bool SupportRequiresDamage => this.supportRequiresDamage;
        public bool SupportRequiresHeal => this.supportRequiresHeal;
        public bool SupportRequiresPositiveRange => this.supportRequiresPositiveRange;
        public bool SupportRequiresRepeatableEffects => this.supportRequiresRepeatableEffects;
        public bool SupportUniquePerAbility => this.supportUniquePerAbility;
        public int SupportActionPoints => this.supportActionPoints;
        public int SupportRange => this.supportRange;
        public int SupportAreaRadius => this.supportAreaRadius;
        public int SupportExtraCasts => this.supportExtraCasts;
        public int SupportDuration => this.supportDuration;
        public float SupportDamageMultiplier => this.supportDamageMultiplier;
        public int SupportManaCost => this.supportManaCost;
        public Sprite Icon => this.icon;

        public Item Create()
        {
            return Item.FromTemplate(this);
        }

        public void SetData(
            IItemTemplate template,
            EffectTemplate perkEffectAsset,
            EffectTemplate[] perkEffectAssets,
            EffectTemplate[] useEffectAssets,
            Sprite iconSprite)
        {
            this.id = template.Id;
            this.displayName = template.Name;
            this.slot = template.Slot;
            this.description = template.Description;
            this.power = template.Power;
            this.toughness = template.Toughness;
            this.speed = template.Speed;
            this.armor = template.Armor;
            this.maxHealth = template.MaxHealth;
            this.maxMana = template.MaxMana;
            this.damage = template.Damage;
            this.critChance = template.CritChance;
            this.range = template.Range;
            this.isUsable = template.IsUsable;
            this.isConsumable = template.IsConsumable;
            this.slotKind = template.SlotKind;
            this.kind = template.Kind;
            this.itemSlot = template.ItemSlot;
            this.perkKind = template.PerkKind;
            this.perkAmount = template.PerkAmount;
            this.perkActionPoints = template.PerkActionPoints;
            this.perkMultiplier = template.PerkMultiplier;
            this.perkName = template.PerkName;
            this.perkDescription = template.PerkDescription;
            this.perkRequires = Copy(template.PerkRequires);
            this.perkAbilityActionPoints = template.PerkAbilityActionPoints;
            this.perkRange = template.PerkRange;
            this.perkAreaRadius = template.PerkAreaRadius;
            this.perkProjectiles = template.PerkProjectiles;
            this.perkDuration = template.PerkDuration;
            this.perkDamageMultiplier = template.PerkDamageMultiplier;
            this.perkEffect = perkEffectAsset;
            this.perkEffects = perkEffectAssets ?? Array.Empty<EffectTemplate>();
            this.useEffects = useEffectAssets ?? Array.Empty<EffectTemplate>();
            this.useActionPoints = template.UseActionPoints;
            this.maxLinkedSupportOrbs = template.MaxLinkedSupportOrbs;
            this.supportRequiresAnyTags = Copy(template.SupportRequiresAnyTags);
            this.supportRequiresAllTags = Copy(template.SupportRequiresAllTags);
            this.supportForbidsTags = Copy(template.SupportForbidsTags);
            this.supportRequiresArea = template.SupportRequiresArea;
            this.supportRequiresDamage = template.SupportRequiresDamage;
            this.supportRequiresHeal = template.SupportRequiresHeal;
            this.supportRequiresPositiveRange = template.SupportRequiresPositiveRange;
            this.supportRequiresRepeatableEffects = template.SupportRequiresRepeatableEffects;
            this.supportUniquePerAbility = template.SupportUniquePerAbility;
            this.supportActionPoints = template.SupportActionPoints;
            this.supportRange = template.SupportRange;
            this.supportAreaRadius = template.SupportAreaRadius;
            this.supportExtraCasts = template.SupportExtraCasts;
            this.supportDuration = template.SupportDuration;
            this.supportDamageMultiplier = template.SupportDamageMultiplier;
            this.supportManaCost = template.SupportManaCost;
            this.icon = iconSprite;
        }

        public void SetOrbLinks(AbilityTemplate grantedAbilityAsset, ConditionTemplate grantedConditionAsset)
        {
            this.grantedAbility = grantedAbilityAsset;
            this.grantedCondition = grantedConditionAsset;
        }

        private static IReadOnlyList<IEffectTemplate> CopyEffects(EffectTemplate[] source, EffectTemplate fallback)
        {
            if (source != null && source.Length > 0)
            {
                var copy = new List<IEffectTemplate>();
                for (int i = 0; i < source.Length; i++)
                {
                    if (source[i] != null)
                    {
                        copy.Add(source[i]);
                    }
                }

                if (copy.Count > 0)
                {
                    return copy;
                }
            }

            if (fallback != null)
            {
                return new IEffectTemplate[] { fallback };
            }

            return Array.Empty<IEffectTemplate>();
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
