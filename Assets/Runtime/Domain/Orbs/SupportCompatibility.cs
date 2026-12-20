using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Explicit, inspectable rules for whether a Support Orb can modify an ability.
    /// </summary>
    public static class SupportCompatibility
    {
        public static CompatibilityResult Evaluate(AbilityDef ability, SupportOrbDef support)
        {
            if (ability == null)
            {
                return CompatibilityResult.Incompatible("No ability is selected.");
            }

            if (support == null)
            {
                return CompatibilityResult.Incompatible("No Support Orb is selected.");
            }

            if (support.forbidsTags != null)
            {
                foreach (var tag in support.forbidsTags)
                {
                    if (ability.HasTag(tag))
                    {
                        return CompatibilityResult.Incompatible($"{support.name} cannot modify abilities tagged {tag}.");
                    }
                }
            }

            if (support.requiresAllTags != null)
            {
                foreach (var tag in support.requiresAllTags)
                {
                    if (!ability.HasTag(tag))
                    {
                        return CompatibilityResult.Incompatible($"{support.name} requires the {tag} tag.");
                    }
                }
            }

            if (support.requiresAnyTag != null && support.requiresAnyTag.Length > 0 && !ability.Matches(support.requiresAnyTag))
            {
                return CompatibilityResult.Incompatible($"{support.name} requires one of: {string.Join(", ", support.requiresAnyTag)}.");
            }

            if (support.requiresArea && ability.aoe <= 0 && ability.areaShape != AreaShape.Line)
            {
                return CompatibilityResult.Incompatible($"{support.name} can only modify area abilities.");
            }

            if (support.requiresDamage && !HasEffect(ability, EffectKind.Damage))
            {
                return CompatibilityResult.Incompatible($"{support.name} can only modify abilities that deal damage.");
            }

            if (support.requiresHeal && !HasEffect(ability, EffectKind.Heal))
            {
                return CompatibilityResult.Incompatible($"{support.name} can only modify healing abilities.");
            }

            if (support.requiresPositiveRange && ability.range <= 0)
            {
                return CompatibilityResult.Incompatible($"{support.name} can only modify abilities with a targeting range.");
            }

            if (support.requiresRepeatableEffects && !HasRepeatableEffects(ability))
            {
                return CompatibilityResult.Incompatible($"{support.name} can only modify abilities that apply damage, healing, or statuses.");
            }

            return CompatibilityResult.Compatible();
        }

        public static bool HasEffect(AbilityDef ability, EffectKind kind)
        {
            if (ability?.effects == null)
            {
                return false;
            }

            foreach (var effect in ability.effects)
            {
                if (effect != null && effect.type == kind)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasRepeatableEffects(AbilityDef ability)
        {
            return HasEffect(ability, EffectKind.Damage)
                || HasEffect(ability, EffectKind.Heal)
                || HasEffect(ability, EffectKind.Status);
        }
    }
}
