using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Unity-free ability blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogAbilityTemplate : IAbilityTemplate
    {
        public string Id { get; }
        public string Name { get; }
        public string Icon { get; }
        public string Description { get; }
        public int ActionPoints { get; }
        public int ManaCost { get; }
        public int Range { get; }
        public int AreaRadius { get; }
        public int Cooldown { get; }
        public TargetKind Target { get; }
        public AffectsKind Affects { get; }
        public AreaShape AreaShape { get; }
        public bool IsTelegraphed { get; }
        public string[] Tags { get; }
        public IReadOnlyList<IEffectTemplate> Effects { get; }
        public int Projectiles { get; }
        public int Casts { get; }
        public int DurationBonus { get; }
        public float DamageMultiplier { get; }

        public CatalogAbilityTemplate(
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
            IReadOnlyList<IEffectTemplate> effects,
            int projectiles = 1,
            int casts = 1,
            int durationBonus = 0,
            float damageMultiplier = 1f,
            int manaCost = 0)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Icon = icon ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.ActionPoints = actionPoints;
            this.ManaCost = manaCost < 0 ? 0 : manaCost;
            this.Range = range;
            this.AreaRadius = areaRadius;
            this.Cooldown = cooldown;
            this.Target = target;
            this.Affects = affects;
            this.AreaShape = areaShape;
            this.IsTelegraphed = isTelegraphed;
            this.Tags = AbilityMana.WithDerivedTag(tags, this.ManaCost);
            this.Effects = CopyEffects(effects);
            this.Projectiles = projectiles < 1 ? 1 : projectiles;
            this.Casts = casts < 1 ? 1 : casts;
            this.DurationBonus = durationBonus;
            this.DamageMultiplier = damageMultiplier;
        }

        public bool HasTag(string tag)
        {
            return AbilityMana.HasTag(this.Tags, this.ManaCost, tag);
        }

        public bool Matches(string[] required)
        {
            if (required == null)
            {
                return true;
            }

            for (int i = 0; i < required.Length; i++)
            {
                if (this.HasTag(required[i]))
                {
                    return true;
                }
            }

            return false;
        }

        public Ability Create()
        {
            return Ability.FromTemplate(this);
        }

        public CatalogAbilityTemplate WithArea(int areaRadius, AffectsKind affects)
        {
            return this.Copy(areaRadius: areaRadius, affects: affects);
        }

        public CatalogAbilityTemplate WithCooldown(int cooldown)
        {
            return this.Copy(cooldown: cooldown);
        }

        public CatalogAbilityTemplate Telegraphed()
        {
            return this.Copy(isTelegraphed: true);
        }

        private CatalogAbilityTemplate Copy(
            int? areaRadius = null,
            AffectsKind? affects = null,
            int? cooldown = null,
            bool? isTelegraphed = null)
        {
            return new CatalogAbilityTemplate(
                this.Id,
                this.Name,
                this.Icon,
                this.Description,
                this.ActionPoints,
                this.Range,
                areaRadius ?? this.AreaRadius,
                cooldown ?? this.Cooldown,
                this.Target,
                affects ?? this.Affects,
                this.AreaShape,
                isTelegraphed ?? this.IsTelegraphed,
                this.Tags,
                this.Effects,
                this.Projectiles,
                this.Casts,
                this.DurationBonus,
                this.DamageMultiplier,
                this.ManaCost);
        }

        private static IReadOnlyList<IEffectTemplate> CopyEffects(IReadOnlyList<IEffectTemplate> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<IEffectTemplate>();
            }

            var copy = new IEffectTemplate[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
