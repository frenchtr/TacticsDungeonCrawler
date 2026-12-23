using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Party.Orbs;

namespace Tactics.Runtime.Domain.Party
{
    /// <summary>
    /// Per-Character Action Bar Ability shortcuts. The Ability Library remains the source of truth.
    /// </summary>
    public sealed class CharacterActionBar
    {
        private readonly List<IAbilityTemplate> abilityShortcuts = new List<IAbilityTemplate>();
        private readonly List<IAbilityTemplate> knownAbilities = new List<IAbilityTemplate>();

        public IReadOnlyList<IAbilityTemplate> AbilityShortcuts => this.abilityShortcuts;

        /// <summary>
        /// Drops shortcuts for lost Abilities and places newly gained Abilities on the bar.
        /// </summary>
        public void Sync(IReadOnlyList<IAbilityTemplate> currentAbilities)
        {
            this.RemoveLostShortcuts(currentAbilities);
            this.PlaceGainedAbilities(currentAbilities);
            this.ReplaceKnownAbilities(currentAbilities);
        }

        public CompatibilityResult TryPlaceAbility(
            IAbilityTemplate ability,
            IReadOnlyList<IAbilityTemplate> currentAbilities)
        {
            this.Sync(currentAbilities);
            if (ability == null)
            {
                return CompatibilityResult.Incompatible("Unknown Ability.");
            }

            if (!this.ContainsAbility(currentAbilities, ability))
            {
                return CompatibilityResult.Incompatible(ability.Name + " is not in the Ability Library.");
            }

            if (this.ContainsAbility(this.abilityShortcuts, ability))
            {
                return CompatibilityResult.Compatible();
            }

            this.abilityShortcuts.Add(ability);
            return CompatibilityResult.Compatible();
        }

        private void RemoveLostShortcuts(IReadOnlyList<IAbilityTemplate> currentAbilities)
        {
            for (int i = this.abilityShortcuts.Count - 1; i >= 0; i--)
            {
                if (!this.ContainsAbility(currentAbilities, this.abilityShortcuts[i]))
                {
                    this.abilityShortcuts.RemoveAt(i);
                }
            }
        }

        private void PlaceGainedAbilities(IReadOnlyList<IAbilityTemplate> currentAbilities)
        {
            if (currentAbilities == null)
            {
                return;
            }

            for (int i = 0; i < currentAbilities.Count; i++)
            {
                IAbilityTemplate ability = currentAbilities[i];
                if (ability == null || this.ContainsAbility(this.knownAbilities, ability))
                {
                    continue;
                }

                if (!this.ContainsAbility(this.abilityShortcuts, ability))
                {
                    this.abilityShortcuts.Add(ability);
                }
            }
        }

        private void ReplaceKnownAbilities(IReadOnlyList<IAbilityTemplate> currentAbilities)
        {
            this.knownAbilities.Clear();
            if (currentAbilities == null)
            {
                return;
            }

            for (int i = 0; i < currentAbilities.Count; i++)
            {
                IAbilityTemplate ability = currentAbilities[i];
                if (ability != null && !this.ContainsAbility(this.knownAbilities, ability))
                {
                    this.knownAbilities.Add(ability);
                }
            }
        }

        private bool ContainsAbility(IReadOnlyList<IAbilityTemplate> abilities, IAbilityTemplate ability)
        {
            if (abilities == null || ability == null)
            {
                return false;
            }

            for (int i = 0; i < abilities.Count; i++)
            {
                if (this.SameAbility(abilities[i], ability))
                {
                    return true;
                }
            }

            return false;
        }

        private bool SameAbility(IAbilityTemplate left, IAbilityTemplate right)
        {
            if (TemplateIdentity<IAbilityTemplate>.Same(left, right))
            {
                return true;
            }

            return left != null
                && right != null
                && string.Equals(left.Id, right.Id, System.StringComparison.Ordinal);
        }
    }
}
