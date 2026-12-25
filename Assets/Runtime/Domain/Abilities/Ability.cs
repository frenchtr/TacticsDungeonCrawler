using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Runtime ability instance. Owns live AP, range, area, cooldown, effect refs, and linked modifiers.
    /// </summary>
    public sealed class Ability
    {
        public const int MinimumActionPoints = 1;

        private readonly List<IEffectTemplate> effects;
        private readonly List<AbilityModifier> linkedModifiers;
        private readonly List<string> supportNames;
        private readonly List<string> perkNames;

        public IAbilityTemplate Template { get; }
        public string TemplateId => this.Template != null ? this.Template.Id : string.Empty;
        public string Name { get; private set; }
        public string Icon { get; }
        public string Description { get; private set; }
        public int ActionPoints { get; private set; }
        public int ManaCost { get; private set; }
        public int Range { get; private set; }
        public int AreaRadius { get; private set; }
        public int Cooldown { get; }
        public int RemainingCooldown { get; private set; }
        public TargetKind Target { get; }
        public AffectsKind Affects { get; private set; }
        public AreaShape AreaShape { get; }
        public bool IsTelegraphed { get; }
        public string[] Tags { get; private set; }
        public IReadOnlyList<IEffectTemplate> Effects => this.effects;
        public IReadOnlyList<AbilityModifier> LinkedModifiers => this.linkedModifiers;
        public IReadOnlyList<string> SupportNames => this.supportNames;
        public IReadOnlyList<string> PerkNames => this.perkNames;
        public int Projectiles { get; private set; }
        public int Casts { get; private set; }
        public int DurationBonus { get; private set; }
        public float DamageMultiplier { get; private set; }

        private Ability(IAbilityTemplate definition)
        {
            this.Template = definition;
            this.Name = definition.Name;
            this.Icon = definition.Icon;
            this.Description = definition.Description;
            this.ActionPoints = definition.ActionPoints;
            this.ManaCost = definition.ManaCost < 0 ? 0 : definition.ManaCost;
            this.Range = definition.Range;
            this.AreaRadius = definition.AreaRadius;
            this.Cooldown = definition.Cooldown;
            this.RemainingCooldown = 0;
            this.Target = definition.Target;
            this.Affects = definition.Affects;
            this.AreaShape = definition.AreaShape;
            this.IsTelegraphed = definition.IsTelegraphed;
            this.Tags = AbilityMana.WithDerivedTag(definition.Tags, this.ManaCost);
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
            this.Template = source.Template;
            this.Name = source.Name;
            this.Icon = source.Icon;
            this.Description = source.Description;
            this.ActionPoints = source.ActionPoints;
            this.ManaCost = source.ManaCost;
            this.Range = source.Range;
            this.AreaRadius = source.AreaRadius;
            this.Cooldown = source.Cooldown;
            this.RemainingCooldown = source.RemainingCooldown;
            this.Target = source.Target;
            this.Affects = source.Affects;
            this.AreaShape = source.AreaShape;
            this.IsTelegraphed = source.IsTelegraphed;
            this.Tags = AbilityMana.WithDerivedTag(source.Tags, this.ManaCost);
            this.effects = CopyEffects(source.effects);
            this.linkedModifiers = new List<AbilityModifier>(source.linkedModifiers);
            this.supportNames = new List<string>(source.supportNames);
            this.perkNames = new List<string>(source.perkNames);
            this.Projectiles = source.Projectiles;
            this.Casts = source.Casts;
            this.DurationBonus = source.DurationBonus;
            this.DamageMultiplier = source.DamageMultiplier;
        }

        public static Ability FromTemplate(IAbilityTemplate definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return new Ability(definition);
        }

        public Ability Clone()
        {
            return new Ability(this);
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
            this.Tags = AbilityMana.WithDerivedTag(tags, this.ManaCost);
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

        public void AddEffect(IEffectTemplate effect)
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

            IEffectTemplate current = this.effects[index];
            this.effects[index] = new CatalogEffectTemplate(
                current.Id,
                current.Kind,
                current.Min,
                current.Max,
                current.Duration,
                current.Amount,
                stat,
                current.Condition);
        }

        /// <summary>
        /// Applies one authored modifier using the current combat rules for AP, range, area, and added effects.
        /// </summary>
        public void ApplyModifier(IAbilityModifierTemplate modifier)
        {
            if (modifier == null)
            {
                throw new ArgumentNullException(nameof(modifier));
            }

            if (modifier.ActionPoints != 0)
            {
                this.ActionPoints = CombatMath.Max(MinimumActionPoints, this.ActionPoints + modifier.ActionPoints);
            }

            if (modifier.Range != 0 && this.Range > 0)
            {
                this.Range += modifier.Range;
            }

            this.AreaRadius += modifier.AreaRadius;
            this.Projectiles += modifier.Projectiles;
            this.DamageMultiplier *= modifier.DamageMultiplier;
            this.DurationBonus += modifier.Duration;
            if (modifier.AddedEffect != null)
            {
                this.AddEffect(modifier.AddedEffect);
            }

            this.LinkModifier(new AbilityModifier(modifier.Id, modifier.Name, "mod"));
        }

        public void ApplySupportComposition(
            int actionPointDelta,
            int rangeDelta,
            int areaDelta,
            int durationDelta,
            int extraCasts,
            float damageMultiplier,
            IReadOnlyList<IEffectTemplate> addedEffects,
            IReadOnlyList<AbilityModifier> modifiers,
            IReadOnlyList<string> supportNames,
            int manaCostDelta = 0)
        {
            this.ActionPoints = CombatMath.Max(MinimumActionPoints, this.ActionPoints + actionPointDelta);
            this.ManaCost = CombatMath.Max(0, this.ManaCost + manaCostDelta);
            this.Tags = AbilityMana.WithDerivedTag(this.Tags, this.ManaCost);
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
                    IEffectTemplate added = addedEffects[i];
                    if (added == null)
                    {
                        continue;
                    }

                    this.AddEffect(added);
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
                this.Tags = AbilityMana.WithDerivedTag(new[] { "attack", "ranged" }, this.ManaCost);
                this.Description = "Basic attack at weapon range. Rocks block line of sight.";
                this.SetEffectStat(0, StatKind.Power);
            }
            else
            {
                this.Tags = AbilityMana.WithDerivedTag(new[] { "attack", "melee" }, this.ManaCost);
                this.Description = "Basic attack at weapon range.";
                this.SetEffectStat(0, StatKind.Power);
            }

            this.LinkModifier(new AbilityModifier("innate_attack_range", "Weapon range", "innate"));
        }

        public AbilitySnapshot CreateSnapshot()
        {
            return new AbilitySnapshot(
                this.TemplateId,
                this.Name,
                this.Icon,
                this.Description,
                this.ActionPoints,
                this.ManaCost,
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

        private static List<IEffectTemplate> CopyEffects(IReadOnlyList<IEffectTemplate> source)
        {
            var copy = new List<IEffectTemplate>();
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
