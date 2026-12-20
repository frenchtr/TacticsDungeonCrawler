using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Attack and Defend are available to every combatant and do not require an Ability Orb.
    /// </summary>
    public static class InnateAbilities
    {
        public const string AttackId = "attack";
        public const string DefendId = "defend";

        public static bool IsInnate(string abilityId)
        {
            return abilityId == AttackId || abilityId == DefendId;
        }

        public static Ability CreateAttackAbility(GameCatalog catalog, int range)
        {
            return AbilityComposition.CreateInnateAttack(catalog, range);
        }

        public static Ability CreateDefendAbility(GameCatalog catalog)
        {
            return AbilityComposition.CreateInnateDefend(catalog);
        }

        public static List<Ability> WithInnates(GameCatalog catalog, int attackRange, IEnumerable<Ability> granted)
        {
            var abilities = new List<Ability>
            {
                CreateAttackAbility(catalog, attackRange),
                CreateDefendAbility(catalog)
            };

            if (granted == null)
            {
                return abilities;
            }

            foreach (Ability ability in granted)
            {
                if (ability == null || IsInnate(ability.TemplateId))
                {
                    continue;
                }

                abilities.Add(ability);
            }

            return abilities;
        }
    }
}
