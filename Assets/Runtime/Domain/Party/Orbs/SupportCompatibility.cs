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

            if (support == null)
            {
                return CompatibilityResult.Incompatible("No Support Orb is selected.");
            }

            if (support.SupportForbidsTags != null)
            {
                for (int i = 0; i < support.SupportForbidsTags.Length; i++)
                {
                    string tag = support.SupportForbidsTags[i];
                    if (ability.HasTag(tag))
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
                    if (!ability.HasTag(tag))
                    {
                        return CompatibilityResult.Incompatible($"{support.Name} requires the {tag} tag.");
                    }
                }
            }

            if (support.SupportRequiresAnyTags != null
                && support.SupportRequiresAnyTags.Length > 0
                && !ability.Matches(support.SupportRequiresAnyTags))
            {
                return CompatibilityResult.Incompatible($"{support.Name} requires one of: {string.Join(", ", support.SupportRequiresAnyTags)}.");
            }

            if (support.SupportRequiresArea && ability.AreaRadius <= 0 && ability.AreaShape != AreaShape.Line)
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify area abilities.");
            }

            if (support.SupportRequiresDamage && !HasEffect(ability, EffectKind.Damage))
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify abilities that deal damage.");
            }

            if (support.SupportRequiresHeal && !HasEffect(ability, EffectKind.Heal))
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify healing abilities.");
            }

            if (support.SupportRequiresPositiveRange && ability.Range <= 0)
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify abilities with a targeting range.");
            }

            if (support.SupportRequiresRepeatableEffects && !HasRepeatableEffects(ability))
            {
                return CompatibilityResult.Incompatible($"{support.Name} can only modify abilities that apply damage, healing, or conditions.");
            }

            return CompatibilityResult.Compatible();
        }

        public static bool HasEffect(IAbilityTemplate ability, EffectKind kind)
        {
            if (ability?.Effects == null)
            {
                return false;
            }

            for (int i = 0; i < ability.Effects.Count; i++)
            {
                IEffectTemplate effect = ability.Effects[i];
                if (effect != null && effect.Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasRepeatableEffects(IAbilityTemplate ability)
        {
            return HasEffect(ability, EffectKind.Damage)
                || HasEffect(ability, EffectKind.Heal)
                || HasEffect(ability, EffectKind.Condition);
        }
    }
}
