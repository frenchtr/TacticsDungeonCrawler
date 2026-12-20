using System;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;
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
        [SerializeField] private StatusTemplate[] bonusVsStatuses;
        [SerializeField] private float bonusMultiplier = 1f;

        [Header("Effects")]
        [SerializeField] private EffectTemplate[] effects;

        public string Id => this.id;
        public string Name => this.displayName;
        public string Description => this.description;
        public PassiveTrigger Trigger => this.trigger;
        public PassiveEffectKind Effect => this.effect;
        public int Amount => this.amount;
        public float Multiplier => this.multiplier;
        public float HealthThreshold => this.healthThreshold;
        public int OnKillActionPoints => this.onKillActionPoints;
        public int TurnStartHeal => this.turnStartHeal;
        public int FirstSpellDiscount => this.firstSpellDiscount;
        public IStatusTemplate[] BonusVsStatuses => this.CopyStatuses();
        public float BonusMultiplier => this.bonusMultiplier;
        public Sprite Icon => this.icon;

        public void SetData(IPassiveTemplate template, EffectTemplate[] effectAssets, Sprite iconSprite)
        {
            this.id = template.Id;
            this.displayName = template.Name;
            this.description = template.Description;
            this.trigger = template.Trigger;
            this.effect = template.Effect;
            this.amount = template.Amount;
            this.multiplier = template.Multiplier;
            this.healthThreshold = template.HealthThreshold;
            this.onKillActionPoints = template.OnKillActionPoints;
            this.turnStartHeal = template.TurnStartHeal;
            this.firstSpellDiscount = template.FirstSpellDiscount;
            this.bonusMultiplier = template.BonusMultiplier;
            this.effects = effectAssets ?? Array.Empty<EffectTemplate>();
            this.icon = iconSprite;
        }

        public void SetBonusVsStatuses(StatusTemplate[] statuses)
        {
            this.bonusVsStatuses = statuses ?? Array.Empty<StatusTemplate>();
        }

        private IStatusTemplate[] CopyStatuses()
        {
            if (this.bonusVsStatuses == null || this.bonusVsStatuses.Length == 0)
            {
                return Array.Empty<IStatusTemplate>();
            }

            var copy = new IStatusTemplate[this.bonusVsStatuses.Length];
            for (int i = 0; i < this.bonusVsStatuses.Length; i++)
            {
                copy[i] = this.bonusVsStatuses[i];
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
