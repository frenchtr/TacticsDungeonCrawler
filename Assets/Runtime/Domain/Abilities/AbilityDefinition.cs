using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Immutable ability blueprint copied from authored data.
    /// </summary>
    public sealed class AbilityDefinition : IAbilityTemplate
    {
        public string Id { get; }
        public string Name { get; }
        public string Icon { get; }
        public string Description { get; }
        public int ActionPoints { get; }
        public int Range { get; }
        public int AreaRadius { get; }
        public int Cooldown { get; }
        public TargetKind Target { get; }
        public AffectsKind Affects { get; }
        public AreaShape AreaShape { get; }
        public bool IsTelegraphed { get; }
        public string[] Tags { get; }
        public IReadOnlyList<EffectDefinition> Effects { get; }
        public int Projectiles { get; }
        public int Casts { get; }
        public int DurationBonus { get; }
        public float DamageMultiplier { get; }

        public AbilityDefinition Definition => this;

        public AbilityDefinition(
            string id,
            string name,
            string icon,
            string description,
            int actionPoints,
            int range,
            int areaRadius,
            int cooldown,
            TargetKind target,
            AffectsKind affects,
            AreaShape areaShape,
            bool isTelegraphed,
            string[] tags,
            IReadOnlyList<EffectDefinition> effects,
            int projectiles,
            int casts,
            int durationBonus,
            float damageMultiplier)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Icon = icon ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.ActionPoints = actionPoints;
            this.Range = range;
            this.AreaRadius = areaRadius;
            this.Cooldown = cooldown;
            this.Target = target;
            this.Affects = affects;
            this.AreaShape = areaShape;
            this.IsTelegraphed = isTelegraphed;
            this.Tags = TemplateLists.Copy(tags);
            this.Effects = TemplateLists.CopyList(effects);
            this.Projectiles = projectiles < 1 ? 1 : projectiles;
            this.Casts = casts < 1 ? 1 : casts;
            this.DurationBonus = durationBonus;
            this.DamageMultiplier = damageMultiplier;
        }

        public static AbilityDefinition FromDef(AbilityDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            var effects = new List<EffectDefinition>();
            if (source.effects != null)
            {
                for (int i = 0; i < source.effects.Count; i++)
                {
                    effects.Add(EffectDefinition.FromDef(source.id + ":" + i, source.effects[i]));
                }
            }

            return new AbilityDefinition(
                source.id,
                source.name,
                source.icon,
                source.desc,
                source.ap,
                source.range,
                source.aoe,
                source.cooldown,
                source.target,
                source.affects,
                source.areaShape,
                source.telegraph,
                source.tags,
                effects,
                source.projectiles,
                source.casts,
                source.durationBonus,
                source.damageMult);
        }

        public Ability Create()
        {
            return Ability.FromTemplate(this);
        }
    }
}
