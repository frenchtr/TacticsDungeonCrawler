using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Creates runtime abilities from templates and applies clone/mod composition.
    /// </summary>
    public static class AbilityComposition
    {
        public static Ability Create(IAbilityTemplate template)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            return template.Create();
        }

        public static Ability Clone(Ability ability)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            return ability.Clone();
        }

        public static Ability ApplyModifier(Ability ability, IAbilityModifierTemplate modifier)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            ability.ApplyModifier(modifier);
            return ability;
        }

        public static Ability ApplyMatchingModifiers(Ability ability, IEnumerable<IAbilityModifierTemplate> modifiers, string kind)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            if (modifiers == null)
            {
                return ability;
            }

            foreach (IAbilityModifierTemplate modifier in modifiers)
            {
                if (modifier == null || !ability.Matches(modifier.Requires))
                {
                    continue;
                }

                ability.ApplyModifier(modifier);
                if (kind == "perk")
                {
                    var perkNames = new List<string>(ability.PerkNames);
                    perkNames.Add(modifier.Name);
                    ability.SetPerkNames(perkNames);
                }
                else if (kind == "support")
                {
                    var supportNames = new List<string>(ability.SupportNames);
                    supportNames.Add(modifier.Name);
                    ability.SetSupportNames(supportNames);
                }
            }

            return ability;
        }

        public static Ability CreateInnateAttack(GameCatalog catalog, int range)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            Ability attack = Create(catalog.AbilityTemplates[Combat.InnateAbilities.AttackId]);
            attack.ConfigureInnateAttack(range);
            return attack;
        }

        public static Ability CreateInnateDefend(GameCatalog catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            return Create(catalog.AbilityTemplates[Combat.InnateAbilities.DefendId]);
        }
    }
}
