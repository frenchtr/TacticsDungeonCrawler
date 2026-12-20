using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Snapshots;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Entities
{
    /// <summary>
    /// Runtime ability instance. Owns live cooldown and copied combat values.
    /// </summary>
    public sealed class Ability
    {
        private readonly List<EffectDefinition> effects;

        public string TemplateId { get; }
        public string Name { get; }
        public string Icon { get; }
        public string Description { get; }
        public int ActionPoints { get; private set; }
        public int Range { get; private set; }
        public int AreaRadius { get; private set; }
        public int Cooldown { get; }
        public int RemainingCooldown { get; private set; }
        public Data.TargetKind Target { get; }
        public Data.AffectsKind Affects { get; }
        public Data.AreaShape AreaShape { get; }
        public bool IsTelegraphed { get; }
        public string[] Tags { get; }
        public IReadOnlyList<EffectDefinition> Effects => this.effects;
        public int Projectiles { get; private set; }
        public int Casts { get; private set; }
        public int DurationBonus { get; private set; }
        public float DamageMultiplier { get; private set; }

        private Ability(AbilityDefinition definition)
        {
            this.TemplateId = definition.Id;
            this.Name = definition.Name;
            this.Icon = definition.Icon;
            this.Description = definition.Description;
            this.ActionPoints = definition.ActionPoints;
            this.Range = definition.Range;
            this.AreaRadius = definition.AreaRadius;
            this.Cooldown = definition.Cooldown;
            this.RemainingCooldown = 0;
            this.Target = definition.Target;
            this.Affects = definition.Affects;
            this.AreaShape = definition.AreaShape;
            this.IsTelegraphed = definition.IsTelegraphed;
            this.Tags = TemplateLists.Copy(definition.Tags);
            this.effects = new List<EffectDefinition>(definition.Effects);
            this.Projectiles = definition.Projectiles;
            this.Casts = definition.Casts;
            this.DurationBonus = definition.DurationBonus;
            this.DamageMultiplier = definition.DamageMultiplier;
        }

        public static Ability FromTemplate(AbilityDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return new Ability(definition);
        }

        public void SetRemainingCooldown(int remainingCooldown)
        {
            this.RemainingCooldown = remainingCooldown < 0 ? 0 : remainingCooldown;
        }

        public void SetActionPoints(int actionPoints)
        {
            this.ActionPoints = actionPoints;
        }

        public void SetRange(int range)
        {
            this.Range = range;
        }

        public AbilitySnapshot CreateSnapshot()
        {
            return new AbilitySnapshot(
                this.TemplateId,
                this.Name,
                this.Icon,
                this.Description,
                this.ActionPoints,
                this.Range,
                this.AreaRadius,
                this.Cooldown,
                this.RemainingCooldown,
                this.Target,
                this.Affects,
                this.IsTelegraphed,
                TemplateLists.Copy(this.Tags),
                this.DamageMultiplier);
        }
    }
}
