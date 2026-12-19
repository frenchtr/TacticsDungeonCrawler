using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Data;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Builds a modified ability from a base definition and linked Support Orbs.
    /// Independent numeric modifiers are collected first so link order cannot change the result.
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
            var modified = definition.Clone();
            int apDelta = 0;
            int rangeDelta = 0;
            int aoeDelta = 0;
            int durationDelta = 0;
            int extraCasts = 0;
            float damageMult = 1f;
            var addedEffects = new List<EffectDef>();
            var supportIds = new List<string>();
            var supportNames = new List<string>();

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
            }

            modified.ap = CombatMath.Max(MinimumApCost, definition.ap + apDelta);
            if (definition.range > 0)
            {
                modified.range = definition.range + rangeDelta;
            }

            modified.aoe = definition.aoe + aoeDelta;
            modified.durationBonus = definition.durationBonus + durationDelta;
            modified.casts = CombatMath.Max(1, definition.casts + extraCasts);
            modified.damageMult = definition.damageMult * damageMult;
            foreach (var effect in addedEffects)
            {
                modified.effects.Add(effect);
            }

            modified.supportNames = supportNames;
            return new ModifiedAbility(definition, modified, supportIds, supportNames, compatibility);
        }
    }
}
