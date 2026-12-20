using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Evaluates Passive Orb and equipment triggers through the shared combat resolution path.
    /// Passive definitions do not subscribe to events or own unrelated combat logic.
    /// </summary>
    public sealed class PassiveResolver
    {
        public float OutgoingDamageMultiplier(UnitState source, UnitState target, AbilityDef ability)
        {
            if (source == null || target == null)
            {
                return 1f;
            }

            float multiplier = 1f;
            if (this.IsControlled(target))
            {
                multiplier *= source.opportunistMult;
                multiplier *= source.controlledWeaponMult;
            }

            if (this.IsLowHealth(target))
            {
                multiplier *= source.executionerMult;
                multiplier *= source.lowHealthWeaponMult;
            }

            if (source.momentumDamage > 0)
            {
                multiplier *= 1f + source.momentumDamage / 10f;
            }

            return multiplier;
        }

        public int ModifyIncomingDamage(UnitState target, int amount)
        {
            if (target == null || amount <= 0)
            {
                return amount;
            }

            if (target.bulwarkMult < 1f && target.maxHp > 0 && (float)target.hp / target.maxHp >= target.bulwarkThreshold)
            {
                return CombatMath.Max(1, CombatRules.RoundHalfUp(amount * target.bulwarkMult));
            }

            return amount;
        }

        public void AfterDamage(
            UnitState target,
            UnitState source,
            int dealt,
            AbilityResult result,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            this.AfterDamage(target, source, dealt, result, onKilled, null);
        }

        public void AfterDamage(
            UnitState target,
            UnitState source,
            int dealt,
            AbilityResult result,
            Action<UnitState, UnitState, AbilityResult> onKilled,
            EffectResolver effects)
        {
            if (target == null || source == null || dealt <= 0 || !target.isAlive || !source.isAlive)
            {
                return;
            }

            if (target.retaliationDamage <= 0)
            {
                return;
            }

            if (effects != null)
            {
                var retaliation = new EffectDefinition(
                    "retaliation",
                    EffectKind.Damage,
                    target.retaliationDamage,
                    target.retaliationDamage,
                    0,
                    target.retaliationDamage,
                    StatKind.None,
                    string.Empty);
                EffectContext context = EffectContext.ForUnits(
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
                effects.ApplyEffects(new[] { retaliation }, context);
                return;
            }

            int retaliated = source.TakeDamage(target.retaliationDamage, true);
            if (result != null)
            {
                result.logs.Add($"{target.Tag} Retaliation hits {source.Tag} for {retaliated}.");
            }

            if (!source.isAlive)
            {
                onKilled?.Invoke(source, target, result);
            }
        }

        public void AfterKill(UnitState killer, UnitState victim, AbilityResult result)
        {
            if (killer == null || !killer.isAlive || killer.momentumGain <= 0)
            {
                return;
            }

            killer.momentumDamage += killer.momentumGain;
            killer.pendingFloats.Add(new FloatCue { uid = killer.uid, text = "Momentum", color = GameCatalog.Hex("FFD54A") });
            if (result != null)
            {
                result.logs.Add($"{killer.Tag} Momentum: +{killer.momentumGain} damage until end of turn.");
            }
        }

        public void AfterAbility(UnitState source, AbilityDef ability, AbilityResult result)
        {
            this.AfterAbility(source, ability, result, null);
        }

        public void AfterAbility(UnitState source, AbilityDef ability, AbilityResult result, EffectResolver effects)
        {
            if (source == null || ability == null || !source.isAlive || !ability.HasTag("heal"))
            {
                return;
            }

            if (source.afterHealSelf > 0)
            {
                int before = source.hp;
                if (effects != null)
                {
                    var heal = new EffectDefinition(
                        "focus-band:after-heal",
                        EffectKind.Heal,
                        source.afterHealSelf,
                        source.afterHealSelf,
                        0,
                        0,
                        StatKind.None,
                        string.Empty);
                    EffectContext context = EffectContext.ForUnits(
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
                    effects.ApplyEffects(new[] { heal }, context);
                }
                else
                {
                    source.HealBy(source.afterHealSelf);
                }

                int restored = source.hp - before;
                if (result != null)
                {
                    result.logs.Add($"{source.Tag} Focus Band restores {restored} health.");
                }
            }

            if (source.afterHealAp > 0)
            {
                if (effects != null)
                {
                    var gainAp = new EffectDefinition(
                        "focus-band:after-heal-ap",
                        EffectKind.GainAP,
                        0,
                        0,
                        0,
                        source.afterHealAp,
                        StatKind.None,
                        string.Empty);
                    EffectContext context = EffectContext.ForUnits(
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
                    effects.ApplyEffects(new[] { gainAp }, context);
                }
                else
                {
                    source.GainAP(source.afterHealAp);
                }

                if (result != null)
                {
                    result.logs.Add($"{source.Tag} Focus Band: +{source.afterHealAp} AP.");
                }
            }
        }

        public void OnTurnStart(UnitState unit)
        {
            if (unit != null)
            {
                unit.momentumDamage = 0;
            }
        }

        public void OnEncounterEnd(UnitState unit)
        {
            this.OnEncounterEnd(unit, null);
        }

        public void OnEncounterEnd(UnitState unit, EffectResolver effects)
        {
            if (unit == null || !unit.isAlive || unit.renewalHeal <= 0)
            {
                return;
            }

            if (effects != null)
            {
                var heal = new EffectDefinition(
                    "renewal:encounter-end",
                    EffectKind.Heal,
                    unit.renewalHeal,
                    unit.renewalHeal,
                    0,
                    0,
                    StatKind.None,
                    string.Empty);
                EffectContext context = EffectContext.ForUnits(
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
                effects.ApplyEffects(new[] { heal }, context);
                return;
            }

            unit.HealBy(unit.renewalHeal);
        }

        public bool RollCritical(UnitState source, CombatRandom random)
        {
            if (source == null || random == null || source.critChance <= 0)
            {
                return false;
            }

            return random.Range(0, 100) < source.critChance;
        }

        private bool IsControlled(UnitState target)
        {
            return target.IsControlled();
        }

        private bool IsLowHealth(UnitState target)
        {
            return target.maxHp > 0 && (float)target.hp / target.maxHp < 0.4f;
        }
    }
}
