using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Ability-modifying or combat perk copied onto a runtime item.
    /// Added verbs reference shared effect templates instead of a private addEffect payload.
    /// </summary>
    public sealed class ItemPerk
    {
        private readonly EffectDefinition[] effects;

        public EquipmentPerkKind Kind { get; }
        public string Name { get; }
        public string Description { get; }
        public string[] Requires { get; }
        public int Amount { get; }
        public int ActionPoints { get; }
        public float Multiplier { get; }
        public int AbilityActionPoints { get; }
        public int Range { get; }
        public int AreaRadius { get; }
        public int Projectiles { get; }
        public int Duration { get; }
        public float DamageMultiplier { get; }
        public IReadOnlyList<EffectDefinition> Effects => this.effects;

        public ItemPerk(
            EquipmentPerkKind kind,
            string name,
            string description,
            string[] requires,
            int amount,
            int actionPoints,
            float multiplier,
            int abilityActionPoints,
            int range,
            int areaRadius,
            int projectiles,
            int duration,
            float damageMultiplier,
            IReadOnlyList<EffectDefinition> effects)
        {
            this.Kind = kind;
            this.Name = name ?? string.Empty;
            this.Description = description ?? string.Empty;
            this.Requires = CopyStrings(requires);
            this.Amount = amount;
            this.ActionPoints = actionPoints;
            this.Multiplier = multiplier;
            this.AbilityActionPoints = abilityActionPoints;
            this.Range = range;
            this.AreaRadius = areaRadius;
            this.Projectiles = projectiles;
            this.Duration = duration;
            this.DamageMultiplier = damageMultiplier <= 0f ? 1f : damageMultiplier;
            this.effects = CopyEffects(effects);
        }

        public static ItemPerk None()
        {
            return new ItemPerk(
                EquipmentPerkKind.None,
                string.Empty,
                string.Empty,
                Array.Empty<string>(),
                0,
                0,
                1f,
                0,
                0,
                0,
                0,
                0,
                1f,
                Array.Empty<EffectDefinition>());
        }

        public static ItemPerk FromDefinition(ItemDefinition definition)
        {
            if (definition == null)
            {
                return None();
            }

            if (definition.PerkKind == EquipmentPerkKind.None && string.IsNullOrEmpty(definition.PerkName) && definition.PerkEffects.Count == 0)
            {
                return None();
            }

            return new ItemPerk(
                definition.PerkKind,
                definition.PerkName,
                definition.PerkDescription,
                definition.PerkRequires,
                definition.PerkAmount,
                definition.PerkActionPoints,
                definition.PerkMultiplier,
                definition.PerkAbilityActionPoints,
                definition.PerkRange,
                definition.PerkAreaRadius,
                definition.PerkProjectiles,
                definition.PerkDuration,
                definition.PerkDamageMultiplier,
                definition.PerkEffects);
        }

        public bool HasPerk => this.Kind != EquipmentPerkKind.None || this.Effects.Count > 0 || !string.IsNullOrEmpty(this.Name);

        public bool MatchesTags(string[] tags)
        {
            if (this.Requires == null || this.Requires.Length == 0)
            {
                return true;
            }

            if (tags == null || tags.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < this.Requires.Length; i++)
            {
                string required = this.Requires[i];
                for (int j = 0; j < tags.Length; j++)
                {
                    if (string.Equals(required, tags[j], StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public IReadOnlyList<EffectDefinition> EffectsFor(EffectTrigger trigger)
        {
            if (this.effects.Length == 0)
            {
                return Array.Empty<EffectDefinition>();
            }

            if (this.Kind == EquipmentPerkKind.AbilityMod && trigger == EffectTrigger.OnAbilityHit)
            {
                return this.effects;
            }

            if (this.Kind == EquipmentPerkKind.AfterHealBonus && trigger == EffectTrigger.OnAfterHeal)
            {
                return this.effects;
            }

            return Array.Empty<EffectDefinition>();
        }

        private static string[] CopyStrings(string[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<string>();
            }

            var copy = new string[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        private static EffectDefinition[] CopyEffects(IReadOnlyList<EffectDefinition> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<EffectDefinition>();
            }

            var copy = new EffectDefinition[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
