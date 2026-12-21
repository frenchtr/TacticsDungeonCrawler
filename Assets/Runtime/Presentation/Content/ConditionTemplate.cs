using System;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Conditions;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Condition Template")]
    public sealed class ConditionTemplate : ScriptableObject, IConditionTemplate, IConditionPresentation
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string description;
        [SerializeField] private ColorRgba color;

        [Header("Behavior")]
        [SerializeField] private int tickDamage;
        [SerializeField] private int armorBonus;
        [SerializeField] private bool canStack;
        [SerializeField] private float damageMultiplier = 1f;
        [SerializeField] private bool preventsActions;
        [SerializeField] private bool preventsMovement;
        [SerializeField] private bool forcesTarget;
        [SerializeField] private bool absorbsDamage;
        [FormerlySerializedAs("grantsStealth")]
        [SerializeField] private bool grantsHide;
        [SerializeField] private bool modifiesOutgoingDamage;
        [SerializeField] private bool appliesDefensiveArmorBonus;

        [Header("Granted Condition")]
        [SerializeField] private ConditionGrantTrigger grantTrigger;
        [SerializeField] private ConditionGrantKind grantKind;
        [SerializeField] private int amount;
        [SerializeField] private float multiplier = 1f;
        [SerializeField] private float healthThreshold;
        [SerializeField] private int onKillActionPoints;
        [SerializeField] private int turnStartHeal;
        [SerializeField] private int firstAbilityDiscount;
        [SerializeField] private ConditionTemplate[] bonusVsConditions;
        [SerializeField] private float bonusMultiplier = 1f;

        [Header("Effects")]
        [SerializeField] private EffectTemplate tickEffect;

        public string Id => this.id;
        public string Name => this.displayName;
        public string Description => this.description;
        public int TickDamage => this.tickDamage;
        public int ArmorBonus => this.armorBonus;
        public bool CanStack => this.canStack;
        public float DamageMultiplier => this.damageMultiplier;
        public ColorRgba Color => this.color;
        public bool PreventsActions => this.preventsActions;
        public bool PreventsMovement => this.preventsMovement;
        public bool ForcesTarget => this.forcesTarget;
        public bool AbsorbsDamage => this.absorbsDamage;
        public bool GrantsHide => this.grantsHide;
        public bool ModifiesOutgoingDamage => this.modifiesOutgoingDamage;
        public bool AppliesDefensiveArmorBonus => this.appliesDefensiveArmorBonus;
        public ConditionGrantTrigger GrantTrigger => this.grantTrigger;
        public ConditionGrantKind GrantKind => this.grantKind;
        public int Amount => this.amount;
        public float Multiplier => this.multiplier;
        public float HealthThreshold => this.healthThreshold;
        public int OnKillActionPoints => this.onKillActionPoints;
        public int TurnStartHeal => this.turnStartHeal;
        public int FirstAbilityDiscount => this.firstAbilityDiscount;
        public IConditionTemplate[] BonusVsConditions => this.CopyConditions();
        public float BonusMultiplier => this.bonusMultiplier;

        public Condition Create()
        {
            return this.Create(1, 0, 0);
        }

        public Condition Create(int duration, int amount, int sourceUid)
        {
            return Condition.FromTemplate(this, duration, amount, sourceUid);
        }

        public void SetData(IConditionTemplate template, EffectTemplate tickEffectAsset)
        {
            this.id = template.Id;
            this.displayName = template.Name;
            this.description = template.Description;
            this.tickDamage = template.TickDamage;
            this.armorBonus = template.ArmorBonus;
            this.canStack = template.CanStack;
            this.damageMultiplier = template.DamageMultiplier;
            this.color = template.Color;
            this.preventsActions = template.PreventsActions;
            this.preventsMovement = template.PreventsMovement;
            this.forcesTarget = template.ForcesTarget;
            this.absorbsDamage = template.AbsorbsDamage;
            this.grantsHide = template.GrantsHide;
            this.modifiesOutgoingDamage = template.ModifiesOutgoingDamage;
            this.appliesDefensiveArmorBonus = template.AppliesDefensiveArmorBonus;
            this.grantTrigger = template.GrantTrigger;
            this.grantKind = template.GrantKind;
            this.amount = template.Amount;
            this.multiplier = template.Multiplier;
            this.healthThreshold = template.HealthThreshold;
            this.onKillActionPoints = template.OnKillActionPoints;
            this.turnStartHeal = template.TurnStartHeal;
            this.firstAbilityDiscount = template.FirstAbilityDiscount;
            this.bonusMultiplier = template.BonusMultiplier;
            this.tickEffect = tickEffectAsset;
        }

        public void SetBonusVsConditions(ConditionTemplate[] conditions)
        {
            this.bonusVsConditions = conditions ?? Array.Empty<ConditionTemplate>();
        }

        private IConditionTemplate[] CopyConditions()
        {
            if (this.bonusVsConditions == null || this.bonusVsConditions.Length == 0)
            {
                return Array.Empty<IConditionTemplate>();
            }

            var copy = new IConditionTemplate[this.bonusVsConditions.Length];
            for (int i = 0; i < this.bonusVsConditions.Length; i++)
            {
                copy[i] = this.bonusVsConditions[i];
            }

            return copy;
        }
    }
}
