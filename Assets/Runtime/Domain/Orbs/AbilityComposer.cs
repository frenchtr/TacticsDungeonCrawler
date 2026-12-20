using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Builds a modified ability from a base definition and linked Support Orbs.
    /// Independent numeric modifiers are collected first so link order cannot change the result.
    /// Compatibility still evaluates against the ability definition.
    /// </summary>
    public sealed class AbilityComposer
    {
        public const int MinimumApCost = 1;

        public ModifiedAbility Compose(AbilityDef definition, IReadOnlyList<SupportOrbDef> supports)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            var linked = supports ?? Array.Empty<SupportOrbDef>();
            var compatibility = new List<CompatibilityResult>();
            var accepted = new List<SupportOrbDef>();
            foreach (var support in linked)
            {
                var result = SupportCompatibility.Evaluate(definition, support);
                compatibility.Add(result);
                if (result.IsCompatible && support != null)
                {
                    accepted.Add(support);
                }
            }

            var ordered = accepted.OrderBy(s => s.id, StringComparer.Ordinal).ToList();
            Ability runtime = AbilityComposition.Create(definition);
            int apDelta = 0;
            int rangeDelta = 0;
            int aoeDelta = 0;
            int durationDelta = 0;
            int extraCasts = 0;
            float damageMult = 1f;
            var addedEffects = new List<EffectDef>();
            var supportIds = new List<string>();
            var supportNames = new List<string>();
            var modifiers = new List<AbilityModifier>();

            foreach (var support in ordered)
            {
                apDelta += support.ap;
                if (definition.range > 0)
                {
                    rangeDelta += support.range;
                }

                aoeDelta += support.aoe;
                durationDelta += support.duration;
                extraCasts += support.extraCasts;
                damageMult *= support.damageMult;
                if (support.addEffect != null)
                {
                    addedEffects.Add(support.addEffect.Clone());
                }

                supportIds.Add(support.id);
                supportNames.Add(support.name);
                modifiers.Add(new AbilityModifier(support.id, support.name, "support"));
            }

            runtime.ApplySupportComposition(
                apDelta,
                rangeDelta,
                aoeDelta,
                durationDelta,
                extraCasts,
                damageMult,
                addedEffects,
                modifiers,
                supportNames);

            AbilityDef modified = runtime.ToAbilityDef();
            return new ModifiedAbility(definition, modified, supportIds, supportNames, compatibility);
        }
    }
}
