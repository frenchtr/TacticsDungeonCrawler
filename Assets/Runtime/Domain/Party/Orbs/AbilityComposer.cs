using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    /// <summary>
    /// Loadouts a modified ability from a base template and linked Support Orbs.
    /// Independent numeric modifiers are collected first so link order cannot change the result.
    /// </summary>
    public sealed class AbilityComposer
    {
        public const int MinimumApCost = 1;

        public ModifiedAbility Compose(IAbilityTemplate definition, IReadOnlyList<IItemTemplate> supports)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            var linked = supports ?? Array.Empty<IItemTemplate>();
            var compatibility = new List<CompatibilityResult>();
            var accepted = new List<IItemTemplate>();
            for (int i = 0; i < linked.Count; i++)
            {
                IItemTemplate support = linked[i];
                CompatibilityResult result = SupportCompatibility.Evaluate(definition, support);
                compatibility.Add(result);
                if (result.IsCompatible && support != null)
                {
                    accepted.Add(support);
                }
            }

            var ordered = accepted.OrderBy(s => s.Id, StringComparer.Ordinal).ToList();
            var supportTemplates = new List<IItemTemplate>();
            var supportNames = new List<string>();
            for (int i = 0; i < ordered.Count; i++)
            {
                supportTemplates.Add(ordered[i]);
                supportNames.Add(ordered[i].Name);
            }

            Ability runtime = this.ComposeRuntime(definition, supportTemplates);

            compatibility.Clear();
            for (int i = 0; i < supportTemplates.Count; i++)
            {
                Ability abilityWithoutThisSupport = this.ComposeRuntime(
                    definition,
                    this.SupportsExcept(supportTemplates, i));
                compatibility.Add(SupportCompatibility.Evaluate(
                    abilityWithoutThisSupport,
                    supportTemplates[i]));
            }

            return new ModifiedAbility(definition, runtime, supportTemplates, supportNames, compatibility);
        }

        private Ability ComposeRuntime(IAbilityTemplate definition, IReadOnlyList<IItemTemplate> supports)
        {
            Ability runtime = AbilityComposition.Create(definition);
            int apDelta = 0;
            int manaDelta = 0;
            int rangeDelta = 0;
            int aoeDelta = 0;
            int durationDelta = 0;
            int extraCasts = 0;
            float damageMult = 1f;
            var addedEffects = new List<IEffectTemplate>();
            var supportNames = new List<string>();
            var modifiers = new List<AbilityModifier>();

            for (int i = 0; i < supports.Count; i++)
            {
                IItemTemplate support = supports[i];
                apDelta += support.SupportActionPoints;
                manaDelta += support.SupportManaCost;
                if (definition.Range > 0)
                {
                    rangeDelta += support.SupportRange;
                }

                aoeDelta += support.SupportAreaRadius;
                durationDelta += support.SupportDuration;
                extraCasts += support.SupportExtraCasts;
                damageMult *= support.SupportDamageMultiplier;
                if (support.PerkEffect != null)
                {
                    addedEffects.Add(support.PerkEffect);
                }

                supportNames.Add(support.Name);
                modifiers.Add(new AbilityModifier(support.Id, support.Name, "support"));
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
                supportNames,
                manaDelta);
            return runtime;
        }

        private List<IItemTemplate> SupportsExcept(IReadOnlyList<IItemTemplate> supports, int excludedIndex)
        {
            var remaining = new List<IItemTemplate>();
            for (int i = 0; i < supports.Count; i++)
            {
                if (i != excludedIndex)
                {
                    remaining.Add(supports[i]);
                }
            }

            return remaining;
        }
    }
}
