using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Unity-free condition blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogConditionTemplate : IConditionTemplate
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public int TickDamage { get; }
        public int ArmorBonus { get; }
        public bool CanStack { get; }
        public float DamageMultiplier { get; }
        public ColorRgba Color { get; }
        public bool PreventsActions { get; }
        public bool PreventsMovement { get; }
        public bool ForcesTarget { get; }
        public bool AbsorbsDamage { get; }
        public bool GrantsHide { get; }
        public bool ModifiesOutgoingDamage { get; }
        public bool AppliesDefensiveArmorBonus { get; }
        public ConditionGrantTrigger GrantTrigger { get; }
        public ConditionGrantKind GrantKind { get; }
        public int Amount { get; }
        public float Multiplier { get; }
        public float HealthThreshold { get; }
        public int OnKillActionPoints { get; }
        public int TurnStartHeal { get; }
        public int FirstAbilityDiscount { get; }
        public IConditionTemplate[] BonusVsConditions { get; }
        public float BonusMultiplier { get; }

        public CatalogConditionTemplate(
            string id,
            string name,
            int tickDamage,
            int armorBonus,
            bool canStack,
            float damageMultiplier,
            ColorRgba color,
            bool preventsActions,
            bool preventsMovement,
            bool forcesTarget,
            bool absorbsDamage,
            bool grantsHide,
            bool modifiesOutgoingDamage,
            bool appliesDefensiveArmorBonus = false,
            string description = "",
            ConditionGrantTrigger grantTrigger = ConditionGrantTrigger.None,
            ConditionGrantKind grantKind = ConditionGrantKind.None,
            int amount = 0,
            float multiplier = 1f,
            float healthThreshold = 0f,
            int onKillActionPoints = 0,
            int turnStartHeal = 0,
            int firstAbilityDiscount = 0,
            IConditionTemplate[] bonusVsConditions = null,
            float bonusMultiplier = 1f)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.TickDamage = tickDamage;
            this.ArmorBonus = armorBonus;
            this.CanStack = canStack;
            this.DamageMultiplier = damageMultiplier;
            this.Color = color;
            this.PreventsActions = preventsActions;
            this.PreventsMovement = preventsMovement;
            this.ForcesTarget = forcesTarget;
            this.AbsorbsDamage = absorbsDamage;
            this.GrantsHide = grantsHide;
            this.ModifiesOutgoingDamage = modifiesOutgoingDamage;
            this.AppliesDefensiveArmorBonus = appliesDefensiveArmorBonus;
            this.GrantTrigger = grantTrigger;
            this.GrantKind = grantKind;
            this.Amount = amount;
            this.Multiplier = multiplier;
            this.HealthThreshold = healthThreshold;
            this.OnKillActionPoints = onKillActionPoints;
            this.TurnStartHeal = turnStartHeal;
            this.FirstAbilityDiscount = firstAbilityDiscount;
            this.BonusVsConditions = TemplateLists.Copy(bonusVsConditions);
            this.BonusMultiplier = bonusMultiplier;
        }

        public Condition Create()
        {
            return this.Create(1, 0, 0);
        }

        public Condition Create(int duration, int amount, int sourceUid)
        {
            return Condition.FromTemplate(this, duration, amount, sourceUid);
        }
    }
}
