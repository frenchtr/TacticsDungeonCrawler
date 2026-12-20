using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Templates;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Status Template")]
    public sealed class StatusTemplate : ScriptableObject, IStatusTemplate, IStatusPresentation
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
        [SerializeField] private bool grantsStealth;
        [SerializeField] private bool modifiesOutgoingDamage;
        [SerializeField] private bool appliesDefensiveArmorBonus;

        [Header("Effects")]
        [SerializeField] private EffectTemplate tickEffect;

        public string Id => this.id;
        public ColorRgba Color => this.color;
        public StatusDefinition Definition => this.CreateDefinition();

        public Status Create()
        {
            return this.CreateDefinition().Create();
        }

        public Status Create(int duration, int amount, int sourceUid)
        {
            return this.CreateDefinition().Create(duration, amount, sourceUid);
        }

        public StatusDefinition CreateDefinition()
        {
            return new StatusDefinition(
                this.id,
                this.displayName,
                this.tickDamage,
                this.armorBonus,
                this.canStack,
                this.damageMultiplier,
                this.color,
                this.preventsActions,
                this.preventsMovement,
                this.forcesTarget,
                this.absorbsDamage,
                this.grantsStealth,
                this.modifiesOutgoingDamage,
                this.appliesDefensiveArmorBonus);
        }

        public void SetData(StatusDefinition definition, EffectTemplate tickEffectAsset)
        {
            this.id = definition.Id;
            this.displayName = definition.Name;
            this.tickDamage = definition.TickDamage;
            this.armorBonus = definition.ArmorBonus;
            this.canStack = definition.CanStack;
            this.damageMultiplier = definition.DamageMultiplier;
            this.color = definition.Color;
            this.preventsActions = definition.PreventsActions;
            this.preventsMovement = definition.PreventsMovement;
            this.forcesTarget = definition.ForcesTarget;
            this.absorbsDamage = definition.AbsorbsDamage;
            this.grantsStealth = definition.GrantsStealth;
            this.modifiesOutgoingDamage = definition.ModifiesOutgoingDamage;
            this.appliesDefensiveArmorBonus = definition.AppliesDefensiveArmorBonus;
            this.tickEffect = tickEffectAsset;
        }
    }
}
