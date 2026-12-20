using System;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Templates;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Passive Template")]
    public sealed class PassiveTemplate : ScriptableObject, IPassiveTemplate, IPassivePresentation
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;

        [Header("Behavior")]
        [SerializeField] private PassiveTrigger trigger;
        [SerializeField] private PassiveEffectKind effect;
        [SerializeField] private int amount;
        [SerializeField] private float multiplier = 1f;
        [SerializeField] private float healthThreshold;
        [SerializeField] private int onKillActionPoints;
        [SerializeField] private int turnStartHeal;
        [SerializeField] private int firstSpellDiscount;
        [SerializeField] private string[] bonusVsStatusIds;
        [SerializeField] private float bonusMultiplier = 1f;

        [Header("Effects")]
        [SerializeField] private EffectTemplate[] effects;

        public string Id => this.id;
        public Sprite Icon => this.icon;
        public PassiveDefinition Definition => this.CreateDefinition();

        public PassiveDefinition CreateDefinition()
        {
            return new PassiveDefinition(
                this.id,
                this.displayName,
                this.description,
                this.trigger,
                this.effect,
                this.amount,
                this.multiplier,
                this.healthThreshold,
                this.onKillActionPoints,
                this.turnStartHeal,
                this.firstSpellDiscount,
                Copy(this.bonusVsStatusIds),
                this.bonusMultiplier);
        }

        public void SetData(PassiveDefinition definition, EffectTemplate[] effectAssets, Sprite iconSprite)
        {
            this.id = definition.Id;
            this.displayName = definition.Name;
            this.description = definition.Description;
            this.trigger = definition.Trigger;
            this.effect = definition.Effect;
            this.amount = definition.Amount;
            this.multiplier = definition.Multiplier;
            this.healthThreshold = definition.HealthThreshold;
            this.onKillActionPoints = definition.OnKillActionPoints;
            this.turnStartHeal = definition.TurnStartHeal;
            this.firstSpellDiscount = definition.FirstSpellDiscount;
            this.bonusVsStatusIds = Copy(definition.BonusVsStatusIds);
            this.bonusMultiplier = definition.BonusMultiplier;
            this.effects = effectAssets ?? Array.Empty<EffectTemplate>();
            this.icon = iconSprite;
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
