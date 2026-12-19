using System;
using Tactics.Runtime.Domain.Data;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Applies authored action effects to a combatant through one resolution path.
    /// </summary>
    public sealed class EffectResolver
    {
        private readonly EncounterDef encounter;
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;

        public EffectResolver(EncounterDef encounter, GameCatalog catalog, CombatRandom random)
        {
            this.encounter = encounter ?? throw new ArgumentNullException(nameof(encounter));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public void Apply(
            UnitState source,
            AbilityDef ability,
            UnitState target,
            AbilityResult result,
            float damageMultiplier,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            if (source == null || ability == null || target == null || result == null)
            {
                throw new ArgumentNullException("Effect resolution requires a source, ability, target, and result.");
            }

            foreach (var effect in ability.effects)
            {
                if (!target.isAlive)
                {
                    break;
                }

                switch (effect.type)
                {
                    case EffectKind.Damage:
                        this.ApplyDamage(source, ability, target, effect, result, damageMultiplier, onKilled);
                        break;
                    case EffectKind.Heal:
                        this.ApplyHeal(source, ability, target, effect, result);
                        break;
                    case EffectKind.Status:
                        this.ApplyStatus(source, ability, target, effect, result);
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
            int raw = this.random.Range(effect.min, effect.max + 1) + source.StatOf(effect.stat) / 2;
            int dealt = target.TakeDamage(CombatRules.RoundHalfUp(raw * damageMultiplier));
            result.logs.Add($"{source.Tag} {ability.name} hits {target.Tag} for {dealt}.");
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
