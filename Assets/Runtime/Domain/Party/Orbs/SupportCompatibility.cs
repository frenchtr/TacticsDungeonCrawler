using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    /// <summary>
    /// Explicit, inspectable rules for whether a Support Orb can modify an ability.
    /// </summary>
    public static class SupportCompatibility
    {
        public static CompatibilityResult Evaluate(IAbilityTemplate ability, IItemTemplate support)
        {
            if (ability == null)
            {
                return CompatibilityResult.Incompatible("No ability is selected.");
            }

            return Evaluate(
                support,
                ability.HasTag,
                ability.Matches,
                ability.AreaRadius,
                ability.AreaShape,
                ability.Range,
                kind => HasEffect(ability, kind));
        }

        public static CompatibilityResult Evaluate(Ability ability, IItemTemplate support)
        {
            if (ability == null)
            {
                return CompatibilityResult.Incompatible("No ability is selected.");
            }

            return Evaluate(
                support,
                ability.HasTag,
                ability.Matches,
                ability.AreaRadius,
                ability.AreaShape,
                ability.Range,
                kind => HasEffect(ability.Effects, kind));
        }

        private static CompatibilityResult Evaluate(
            IItemTemplate support,
            System.Func<string, bool> hasTag,
            System.Func<string[], bool> matchesAny,
            int areaRadius,
            AreaShape areaShape,
            int range,
            System.Func<EffectKind, bool> hasEffect)
        {
            if (support == null)
            {
                return CompatibilityResult.Incompatible("No Support Orb is selected.");
            }

            if (support.SupportForbidsTags != null)
            {
                for (int i = 0; i < support.SupportForbidsTags.Length; i++)
                {
                    string tag = support.SupportForbidsTags[i];
                    if (hasTag(tag))
                    {
                        return CompatibilityResult.Incompatible($"{support.Name} cannot modify abilities tagged {tag}.");
                    }
                }
            }

            if (support.SupportRequiresAllTags != null)
            {
                for (int i = 0; i < support.SupportRequiresAllTags.Length; i++)
                {
                    string tag = support.SupportRequiresAllTags[i];
                    if (!hasTag(tag))
                    {
                        return CompatibilityResult.Incompatible($"{support.Name} requires the {tag} tag.");
                    }
                }
            }

            if (support.SupportRequiresAnyTags != null
                && support.SupportRequiresAnyTags.Length > 0
                && !matchesAny(support.SupportRequiresAnyTags))
            {
                return CompatibilityResult.Incompatible($"{support.Name} requires one of: {string.Join(", ", support.SupportRequiresAnyTags)}.");
            }

            if (support.SupportRequiresArea && areaRadius <= 0 && areaShape != AreaShape.Line)
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify area abilities.");
            }

            if (support.SupportRequiresDamage && !hasEffect(EffectKind.Damage))
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify abilities that deal damage.");
            }

            if (support.SupportRequiresHeal && !hasEffect(EffectKind.Heal))
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify healing abilities.");
            }

            if (support.SupportRequiresPositiveRange && range <= 0)
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify abilities with a targeting range.");
            }

            if (support.SupportRequiresRepeatableEffects
                && !hasEffect(EffectKind.Damage)
                && !hasEffect(EffectKind.Heal)
                && !hasEffect(EffectKind.Condition))
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify abilities that apply damage, healing, or conditions.");
            }

            return CompatibilityResult.Compatible();
        }

        public static bool HasEffect(IAbilityTemplate ability, EffectKind kind)
        {
            return HasEffect(ability?.Effects, kind);
        }

        private static bool HasEffect(IReadOnlyList<IEffectTemplate> effects, EffectKind kind)
        {
            if (effects == null)
            {
                return false;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                IEffectTemplate effect = effects[i];
                if (effect != null && effect.Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
