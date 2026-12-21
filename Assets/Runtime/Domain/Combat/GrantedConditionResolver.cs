using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Evaluates granted Condition and equipment triggers through the shared combat resolution path.
    /// </summary>
    public sealed class GrantedConditionResolver
    {
        public float OutgoingDamageMultiplier(Character source, Character target, Ability ability)
        {
            if (source == null || target == null)
            {
                return 1f;
            }

            float multiplier = 1f;
            if (this.IsControlled(target))
            {
                multiplier *= source.OpportunistMultiplier;
                multiplier *= source.ControlledDamageMultiplier;
            }

            if (this.IsLowHealth(target))
            {
                multiplier *= source.ExecutionerMultiplier;
                multiplier *= source.LowHealthDamageMultiplier;
            }

            if (source.MomentumDamage > 0)
            {
                multiplier *= 1f + source.MomentumDamage / 10f;
            }

            return multiplier;
        }

        public int ModifyIncomingDamage(Character target, int amount)
        {
            if (target == null || amount <= 0)
            {
                return amount;
            }

            if (target.BulwarkMultiplier < 1f && target.MaxHealth > 0 && (float)target.Health / target.MaxHealth >= target.BulwarkThreshold)
            {
                return CombatMath.Max(1, CombatRules.RoundHalfUp(amount * target.BulwarkMultiplier));
            }

            return amount;
        }

        public void AfterDamage(
            Character target,
            Character source,
            int dealt,
            AbilityResult result,
            Action<Character, Character, AbilityResult> onKilled,
            EffectResolver effects)
        {
            if (target == null || source == null || dealt <= 0 || !target.IsAlive || !source.IsAlive)
            {
                return;
            }

            if (target.RetaliationDamage <= 0)
            {
                return;
            }

            if (effects != null)
            {
                var retaliation = new CatalogEffectTemplate(
                    "retaliation",
                    EffectKind.Damage,
                    target.RetaliationDamage,
                    target.RetaliationDamage,
                    0,
                    target.RetaliationDamage,
                    StatKind.None,
                    null);
                EffectContext context = EffectContext.ForCharacter(
                    target,
                    source,
                    "Retaliation",
                    EffectTrigger.OnDamageReceived,
                    1f,
                    result,
                    CellCoord.None,
                    false,
                    effects.Grid,
                    0,
                    "Retaliation",
                    onKilled);
                effects.ApplyEffects(new IEffectTemplate[] { retaliation }, context);
                return;
            }

            int retaliated = source.TakeDamage(target.RetaliationDamage, true);
            if (result != null)
            {
                result.logs.Add($"{target.Tag} Retaliation hits {source.Tag} for {retaliated}.");
            }

            if (!source.IsAlive)
            {
                onKilled?.Invoke(source, target, result);
            }
        }

        public void AfterKill(Character killer, Character victim, AbilityResult result)
        {
            if (killer == null || !killer.IsAlive || killer.MomentumBonus <= 0)
            {
                return;
            }

            killer.AddMomentum(killer.MomentumBonus);
            if (result != null)
            {
                result.logs.Add($"{killer.Tag} Momentum: +{killer.MomentumBonus} damage until end of turn.");
            }
        }

        public void AfterAbility(Character source, Ability ability, AbilityResult result, EffectResolver effects)
        {
            if (source == null || ability == null || !source.IsAlive || !ability.HasTag("heal"))
            {
                return;
            }

            if (source.AfterHealSelf > 0)
            {
                int before = source.Health;
                if (effects != null)
                {
                    var heal = new CatalogEffectTemplate(
                        "focus-band:after-heal",
                        EffectKind.Heal,
                        source.AfterHealSelf,
                        source.AfterHealSelf,
                        0,
                        0,
                        StatKind.None,
                        null);
                    EffectContext context = EffectContext.ForCharacter(
                        source,
                        source,
                        "Focus Band",
                        EffectTrigger.OnAfterHeal,
                        1f,
                        result,
                        CellCoord.None,
                        false,
                        effects.Grid,
                        0,
                        "Focus Band",
                        null);
                    effects.ApplyEffects(new IEffectTemplate[] { heal }, context);
                }
                else
                {
                    source.HealBy(source.AfterHealSelf);
                }

                int restored = source.Health - before;
                if (result != null)
                {
                    result.logs.Add($"{source.Tag} Focus Band restores {restored} health.");
                }
            }

            if (source.AfterHealAp > 0)
            {
                if (effects != null)
                {
                    var gainAp = new CatalogEffectTemplate(
                        "focus-band:after-heal-ap",
                        EffectKind.GainAP,
                        0,
                        0,
                        0,
                        source.AfterHealAp,
                        StatKind.None,
                        null);
                    EffectContext context = EffectContext.ForCharacter(
                        source,
                        source,
                        "Focus Band",
                        EffectTrigger.OnAfterHeal,
                        1f,
                        null,
                        CellCoord.None,
                        false,
                        effects.Grid,
                        0,
                        "Focus Band",
                        null);
                    effects.ApplyEffects(new IEffectTemplate[] { gainAp }, context);
                }
                else
                {
                    source.GainAP(source.AfterHealAp);
                }

                if (result != null)
                {
                    result.logs.Add($"{source.Tag} Focus Band: +{source.AfterHealAp} AP.");
                }
            }
        }

        public void OnTurnStart(Character character)
        {
            if (character != null)
            {
                character.AddMomentum(-character.MomentumDamage);
            }
        }

        public void OnEncounterEnd(Character character, EffectResolver effects)
        {
            if (character == null || !character.IsAlive || character.RenewalHeal <= 0)
            {
                return;
            }

            if (effects != null)
            {
                var heal = new CatalogEffectTemplate(
                    "renewal:encounter-end",
                    EffectKind.Heal,
                    character.RenewalHeal,
                    character.RenewalHeal,
                    0,
                    0,
                    StatKind.None,
                    null);
                EffectContext context = EffectContext.ForCharacter(
                    character,
                    character,
                    "Renewal",
                    EffectTrigger.OnEncounterEnd,
                    1f,
                    null,
                    CellCoord.None,
                    false,
                    effects.Grid,
                    0,
                    "Renewal",
                    null);
                effects.ApplyEffects(new IEffectTemplate[] { heal }, context);
                return;
            }

            character.HealBy(character.RenewalHeal);
        }

        public bool RollCritical(Character source, CombatRandom random)
        {
            if (source == null || random == null || source.CritChance <= 0)
            {
                return false;
            }

            return random.Range(0, 100) < source.CritChance;
        }

        private bool IsControlled(Character target)
        {
            return target.IsControlled();
        }

        private bool IsLowHealth(Character target)
        {
            return target.MaxHealth > 0 && (float)target.Health / target.MaxHealth < 0.4f;
        }
    }
}
