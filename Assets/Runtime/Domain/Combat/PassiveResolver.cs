using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Evaluates Passive Orb and equipment triggers through the shared combat resolution path.
    /// </summary>
    public sealed class PassiveResolver
    {
        public float OutgoingDamageMultiplier(Actor source, Actor target, Ability ability)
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

        public int ModifyIncomingDamage(Actor target, int amount)
        {
            if (target == null || amount <= 0)
            {
                return amount;
            }

            if (target.BulwarkMultiplier < 1f && target.MaxHp > 0 && (float)target.Hp / target.MaxHp >= target.BulwarkThreshold)
            {
                return CombatMath.Max(1, CombatRules.RoundHalfUp(amount * target.BulwarkMultiplier));
            }

            return amount;
        }

        public void AfterDamage(
            Actor target,
            Actor source,
            int dealt,
            AbilityResult result,
            Action<Actor, Actor, AbilityResult> onKilled,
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
                    string.Empty);
                EffectContext context = EffectContext.ForActor(
                    target,
                    source,
                    "Retaliation",
                    EffectTrigger.OnDamageReceived,
                    1f,
                    result,
                    HexCoord.None,
                    false,
                    effects.Board,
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

        public void AfterKill(Actor killer, Actor victim, AbilityResult result)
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

        public void AfterAbility(Actor source, Ability ability, AbilityResult result, EffectResolver effects)
        {
            if (source == null || ability == null || !source.IsAlive || !ability.HasTag("heal"))
            {
                return;
            }

            if (source.AfterHealSelf > 0)
            {
                int before = source.Hp;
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
                        string.Empty);
                    EffectContext context = EffectContext.ForActor(
                        source,
                        source,
                        "Focus Band",
                        EffectTrigger.OnAfterHeal,
                        1f,
                        result,
                        HexCoord.None,
                        false,
                        effects.Board,
                        0,
                        "Focus Band",
                        null);
                    effects.ApplyEffects(new IEffectTemplate[] { heal }, context);
                }
                else
                {
                    source.HealBy(source.AfterHealSelf);
                }

                int restored = source.Hp - before;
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
                        string.Empty);
                    EffectContext context = EffectContext.ForActor(
                        source,
                        source,
                        "Focus Band",
                        EffectTrigger.OnAfterHeal,
                        1f,
                        null,
                        HexCoord.None,
                        false,
                        effects.Board,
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

        public void OnTurnStart(Actor unit)
        {
            if (unit != null)
            {
                unit.AddMomentum(-unit.MomentumDamage);
            }
        }

        public void OnEncounterEnd(Actor unit, EffectResolver effects)
        {
            if (unit == null || !unit.IsAlive || unit.RenewalHeal <= 0)
            {
                return;
            }

            if (effects != null)
            {
                var heal = new CatalogEffectTemplate(
                    "renewal:encounter-end",
                    EffectKind.Heal,
                    unit.RenewalHeal,
                    unit.RenewalHeal,
                    0,
                    0,
                    StatKind.None,
                    string.Empty);
                EffectContext context = EffectContext.ForActor(
                    unit,
                    unit,
                    "Renewal",
                    EffectTrigger.OnEncounterEnd,
                    1f,
                    null,
                    HexCoord.None,
                    false,
                    effects.Board,
                    0,
                    "Renewal",
                    null);
                effects.ApplyEffects(new IEffectTemplate[] { heal }, context);
                return;
            }

            unit.HealBy(unit.RenewalHeal);
        }

        public bool RollCritical(Actor source, CombatRandom random)
        {
            if (source == null || random == null || source.CritChance <= 0)
            {
                return false;
            }

            return random.Range(0, 100) < source.CritChance;
        }

        private bool IsControlled(Actor target)
        {
            return target.IsControlled();
        }

        private bool IsLowHealth(Actor target)
        {
            return target.MaxHp > 0 && (float)target.Hp / target.MaxHp < 0.4f;
        }
    }
}
