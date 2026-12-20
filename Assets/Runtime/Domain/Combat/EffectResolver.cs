using System;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Applies authored action effects to a combatant through one resolution path.
    /// Ability hits convert onto the runtime Ability entity, then resolve through the current combat adapter.
    /// </summary>
    public sealed class EffectResolver
    {
        private readonly EncounterDef encounter;
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;
        private readonly PassiveResolver passives;

        public EffectResolver(EncounterDef encounter, GameCatalog catalog, CombatRandom random)
            : this(encounter, catalog, random, new PassiveResolver())
        {
        }

        public EffectResolver(EncounterDef encounter, GameCatalog catalog, CombatRandom random, PassiveResolver passives)
        {
            this.encounter = encounter ?? throw new ArgumentNullException(nameof(encounter));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.passives = passives ?? throw new ArgumentNullException(nameof(passives));
        }

        public void Apply(
            UnitState source,
            AbilityDef ability,
            UnitState target,
            AbilityResult result,
            float damageMultiplier,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            this.Apply(source, AbilityComposition.Create(ability), target, result, damageMultiplier, onKilled);
        }

        public void Apply(
            UnitState source,
            Ability ability,
            UnitState target,
            AbilityResult result,
            float damageMultiplier,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            if (source == null || ability == null || target == null || result == null)
            {
                throw new ArgumentNullException("Effect resolution requires a source, ability, target, and result.");
            }

            AbilityDef adapter = ability.ToAbilityDef();
            foreach (EffectDefinition effect in ability.Effects)
            {
                if (!target.isAlive)
                {
                    break;
                }

                switch (effect.Kind)
                {
                    case EffectKind.Damage:
                        this.ApplyDamage(source, adapter, target, effect.ToDef(), result, damageMultiplier, onKilled);
                        break;
                    case EffectKind.Heal:
                        this.ApplyHeal(source, adapter, target, effect.ToDef(), result);
                        break;
                    case EffectKind.Status:
                        this.ApplyStatus(source, adapter, target, effect.ToDef(), result);
                        break;
                }
            }
        }

        private void ApplyDamage(
            UnitState source,
            AbilityDef ability,
            UnitState target,
            EffectDef effect,
            AbilityResult result,
            float damageMultiplier,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            int raw = this.random.Range(effect.min, effect.max + 1) + source.StatOf(effect.stat) / 2 + source.damageBonus;
            float multiplier = damageMultiplier * this.passives.OutgoingDamageMultiplier(source, target, ability);
            bool critical = this.passives.RollCritical(source, this.random);
            if (critical)
            {
                multiplier *= 1.5f;
            }

            int dealt = target.TakeDamage(CombatRules.RoundHalfUp(raw * multiplier));
            result.logs.Add($"{source.Tag} {ability.name} hits {target.Tag} for {dealt}{(critical ? " (critical)" : "")}.");
            this.passives.AfterDamage(target, source, dealt, result, onKilled);
            if (!target.isAlive)
            {
                onKilled?.Invoke(target, source, result);
            }
        }

        private void ApplyHeal(UnitState source, AbilityDef ability, UnitState target, EffectDef effect, AbilityResult result)
        {
            int raw = this.random.Range(effect.min, effect.max + 1) + source.StatOf(effect.stat) / 2;
            int restored = target.HealBy(CombatRules.RoundHalfUp(raw * ability.damageMult));
            result.logs.Add($"{source.Tag} {ability.name} heals {target.Tag} for {restored}.");
            this.passives.AfterAbility(source, ability, result);
        }

        private void ApplyStatus(UnitState source, AbilityDef ability, UnitState target, EffectDef effect, AbilityResult result)
        {
            if (!this.encounter.statuses)
            {
                return;
            }

            int duration = effect.dur + ability.durationBonus;
            target.AddStatus(effect.status, duration, effect.amount, source.uid);
            if (this.catalog.Statuses.TryGetValue(effect.status, out var status))
            {
                result.logs.Add($"{source.Tag} {ability.name} applies {status.name} to {target.Tag}.");
            }
        }
    }
}
