using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Runtime ability instance. Owns live AP, range, area, cooldown, effect refs, and linked modifiers.
    /// </summary>
    public sealed class Ability
    {
        public const int MinimumActionPoints = 1;

        private readonly List<EffectDefinition> effects;
        private readonly List<AbilityModifier> linkedModifiers;
        private readonly List<string> supportNames;
        private readonly List<string> perkNames;

        public string TemplateId { get; }
        public string Name { get; private set; }
        public string Icon { get; }
        public string Description { get; private set; }
        public int ActionPoints { get; private set; }
        public int Range { get; private set; }
        public int AreaRadius { get; private set; }
        public int Cooldown { get; }
        public int RemainingCooldown { get; private set; }
        public TargetKind Target { get; }
        public AffectsKind Affects { get; private set; }
        public AreaShape AreaShape { get; }
        public bool IsTelegraphed { get; }
        public string[] Tags { get; private set; }
        public IReadOnlyList<EffectDefinition> Effects => this.effects;
        public IReadOnlyList<AbilityModifier> LinkedModifiers => this.linkedModifiers;
        public IReadOnlyList<string> SupportNames => this.supportNames;
        public IReadOnlyList<string> PerkNames => this.perkNames;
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
            this.effects = CopyEffects(definition.Effects);
            this.linkedModifiers = new List<AbilityModifier>();
            this.supportNames = new List<string>();
            this.perkNames = new List<string>();
            this.Projectiles = definition.Projectiles < 1 ? 1 : definition.Projectiles;
            this.Casts = definition.Casts < 1 ? 1 : definition.Casts;
            this.DurationBonus = definition.DurationBonus;
            this.DamageMultiplier = definition.DamageMultiplier;
        }

        private Ability(Ability source)
        {
            this.TemplateId = source.TemplateId;
            this.Name = source.Name;
            this.Icon = source.Icon;
            this.Description = source.Description;
            this.ActionPoints = source.ActionPoints;
            this.Range = source.Range;
            this.AreaRadius = source.AreaRadius;
            this.Cooldown = source.Cooldown;
            this.RemainingCooldown = source.RemainingCooldown;
            this.Target = source.Target;
            this.Affects = source.Affects;
            this.AreaShape = source.AreaShape;
            this.IsTelegraphed = source.IsTelegraphed;
            this.Tags = TemplateLists.Copy(source.Tags);
            this.effects = CopyEffects(source.effects);
            this.linkedModifiers = new List<AbilityModifier>(source.linkedModifiers);
            this.supportNames = new List<string>(source.supportNames);
            this.perkNames = new List<string>(source.perkNames);
            this.Projectiles = source.Projectiles;
            this.Casts = source.Casts;
            this.DurationBonus = source.DurationBonus;
            this.DamageMultiplier = source.DamageMultiplier;
        }

        public static Ability FromTemplate(AbilityDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return new Ability(definition);
        }

        public static Ability FromAbilityDef(AbilityDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            Ability ability = FromTemplate(AbilityDefinition.FromDef(source));
            ability.CopyLinkedNames(source.supportNames, source.perkNames);
            return ability;
        }

        public Ability Clone()
        {
            return new Ability(this);
        }

        public bool HasTag(string tag)
        {
            return this.Tags != null && Array.IndexOf(this.Tags, tag) >= 0;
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

        public void SetRemainingCooldown(int remainingCooldown)
        {
            this.RemainingCooldown = remainingCooldown < 0 ? 0 : remainingCooldown;
        }

        public void StartCooldown()
        {
            this.RemainingCooldown = this.Cooldown < 0 ? 0 : this.Cooldown;
        }

        public void TickCooldown()
        {
            if (this.RemainingCooldown > 0)
            {
                this.RemainingCooldown--;
            }
        }

        public void SetActionPoints(int actionPoints)
        {
            this.ActionPoints = actionPoints;
        }

        public void SetRange(int range)
        {
            this.Range = range;
        }

        public void SetAreaRadius(int areaRadius)
        {
            this.AreaRadius = areaRadius;
        }

        public void SetAffects(AffectsKind affects)
        {
            this.Affects = affects;
        }

        public void SetCasts(int casts)
        {
            this.Casts = casts < 1 ? 1 : casts;
        }

        public void SetDurationBonus(int durationBonus)
        {
            this.DurationBonus = durationBonus;
        }

        public void SetDamageMultiplier(float damageMultiplier)
        {
            this.DamageMultiplier = damageMultiplier;
        }

        public void SetDescription(string description)
        {
            this.Description = description ?? string.Empty;
        }

        public void SetTags(string[] tags)
        {
            this.Tags = TemplateLists.Copy(tags);
        }

        public void SetSupportNames(IReadOnlyList<string> names)
        {
            this.supportNames.Clear();
            this.CopyNames(this.supportNames, names);
        }

        public void SetPerkNames(IReadOnlyList<string> names)
        {
            this.perkNames.Clear();
            this.CopyNames(this.perkNames, names);
        }

        public void LinkModifier(AbilityModifier modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }

            this.linkedModifiers.Add(modifier);
        }

        public void AddEffect(EffectDefinition effect)
        {
            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            this.effects.Add(effect);
        }

        public void SetEffectStat(int index, StatKind stat)
        {
            if (index < 0 || index >= this.effects.Count)
            {
                return;
            }

            EffectDefinition current = this.effects[index];
            this.effects[index] = new EffectDefinition(
                current.Id,
                current.Kind,
                current.Min,
                current.Max,
                current.Duration,
                current.Amount,
                stat,
                current.StatusId);
        }

        /// <summary>
        /// Applies one authored modifier using the current combat rules for AP, range, area, and added effects.
        /// </summary>
        public void ApplyModifier(ModDef modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }

            if (modifier.ap != 0)
            {
                this.ActionPoints = CombatMath.Max(MinimumActionPoints, this.ActionPoints + modifier.ap);
            }

            if (modifier.range != 0 && this.Range > 0)
            {
                this.Range += modifier.range;
            }

            this.AreaRadius += modifier.aoe;
            this.Projectiles += modifier.projectiles;
            this.DamageMultiplier *= modifier.damageMult;
            this.DurationBonus += modifier.duration;
            if (modifier.addEffect != null)
            {
                this.AddEffect(EffectDefinition.FromDef(this.TemplateId + ":linked:" + this.effects.Count, modifier.addEffect));
            }

            this.LinkModifier(new AbilityModifier(modifier.name, modifier.name, "mod"));
        }

        public void ApplySupportComposition(
            int actionPointDelta,
            int rangeDelta,
            int areaDelta,
            int durationDelta,
            int extraCasts,
            float damageMultiplier,
            IReadOnlyList<EffectDef> addedEffects,
            IReadOnlyList<AbilityModifier> modifiers,
            IReadOnlyList<string> supportNames)
        {
            this.ActionPoints = CombatMath.Max(MinimumActionPoints, this.ActionPoints + actionPointDelta);
            if (this.Range > 0)
            {
                this.Range += rangeDelta;
            }

            this.AreaRadius += areaDelta;
            this.DurationBonus += durationDelta;
            this.Casts = CombatMath.Max(1, this.Casts + extraCasts);
            this.DamageMultiplier *= damageMultiplier;
            if (addedEffects != null)
            {
                for (int i = 0; i < addedEffects.Count; i++)
                {
                    EffectDef added = addedEffects[i];
                    if (added == null)
                    {
                        continue;
                    }

                    this.AddEffect(EffectDefinition.FromDef(this.TemplateId + ":support:" + this.effects.Count, added));
                }
            }

            if (modifiers != null)
            {
                for (int i = 0; i < modifiers.Count; i++)
                {
                    if (modifiers[i] != null)
                    {
                        this.LinkModifier(modifiers[i]);
                    }
                }
            }

            this.SetSupportNames(supportNames);
        }

        public void ConfigureInnateAttack(int range)
        {
            int resolvedRange = range > 0 ? range : 1;
            this.Range = resolvedRange;
            if (resolvedRange > 1)
            {
                this.Tags = new[] { "attack", "ranged" };
                this.Description = "Basic attack at weapon range. Rocks block line of sight.";
                this.SetEffectStat(0, StatKind.Dex);
            }
            else
            {
                this.Tags = new[] { "attack", "melee" };
                this.Description = "Basic attack at weapon range.";
                this.SetEffectStat(0, StatKind.Str);
            }

            this.LinkModifier(new AbilityModifier("innate_attack_range", "Weapon range", "innate"));
        }

        public AbilityDef ToAbilityDef()
        {
            var effectDefs = new List<EffectDef>();
            for (int i = 0; i < this.effects.Count; i++)
            {
                effectDefs.Add(this.effects[i].ToDef());
            }

            return new AbilityDef
            {
                id = this.TemplateId,
                name = this.Name,
                icon = this.Icon,
                desc = this.Description,
                ap = this.ActionPoints,
                range = this.Range,
                aoe = this.AreaRadius,
                cooldown = this.Cooldown,
                target = this.Target,
                affects = this.Affects,
                areaShape = this.AreaShape,
                telegraph = this.IsTelegraphed,
                tags = TemplateLists.Copy(this.Tags),
                effects = effectDefs,
                projectiles = this.Projectiles,
                casts = this.Casts < 1 ? 1 : this.Casts,
                durationBonus = this.DurationBonus,
                damageMult = this.DamageMultiplier,
                supportNames = new List<string>(this.supportNames),
                perkNames = new List<string>(this.perkNames)
            };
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

        private void CopyLinkedNames(IReadOnlyList<string> supports, IReadOnlyList<string> perks)
        {
            this.SetSupportNames(supports);
            this.SetPerkNames(perks);
            if (supports != null)
            {
                for (int i = 0; i < supports.Count; i++)
                {
                    this.LinkModifier(new AbilityModifier(supports[i], supports[i], "support"));
                }
            }

            if (perks != null)
            {
                for (int i = 0; i < perks.Count; i++)
                {
                    this.LinkModifier(new AbilityModifier(perks[i], perks[i], "perk"));
                }
            }
        }

        private void CopyNames(List<string> destination, IReadOnlyList<string> names)
        {
            if (names == null)
            {
                return;
            }

            for (int i = 0; i < names.Count; i++)
            {
                destination.Add(names[i]);
            }
        }

        private static List<EffectDefinition> CopyEffects(IReadOnlyList<EffectDefinition> source)
        {
            var copy = new List<EffectDefinition>();
            if (source == null)
            {
                return copy;
            }

            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] != null)
                {
                    copy.Add(source[i]);
                }
            }

            return copy;
        }
    }
}
