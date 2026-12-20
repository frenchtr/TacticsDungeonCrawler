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

        [Header("Effects")]
        [SerializeField] private EffectTemplate tickEffect;

        public string Id => this.id;
        public string Name => this.displayName;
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
            this.tickEffect = tickEffectAsset;
        }
    }
}
