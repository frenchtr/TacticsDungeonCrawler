using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;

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

        public static AbilityDef CreateAttack(GameCatalog catalog, int range)
        {
            var attack = catalog.Abilities[AttackId].Clone();
            int resolvedRange = range > 0 ? range : 1;
            attack.range = resolvedRange;
            if (resolvedRange > 1)
            {
                attack.tags = new[] { "attack", "ranged" };
                attack.desc = "Basic attack at weapon range. Rocks block line of sight.";
                if (attack.effects != null && attack.effects.Count > 0)
                {
                    attack.effects[0].stat = StatKind.Dex;
                }
            }
            else
            {
                attack.tags = new[] { "attack", "melee" };
                attack.desc = "Basic attack at weapon range.";
                if (attack.effects != null && attack.effects.Count > 0)
                {
                    attack.effects[0].stat = StatKind.Str;
                }
            }

            return attack;
        }

        public static AbilityDef CreateDefend(GameCatalog catalog)
        {
            return catalog.Abilities[DefendId].Clone();
        }

        public static List<AbilityDef> WithInnates(GameCatalog catalog, int attackRange, IEnumerable<AbilityDef> granted)
        {
            var abilities = new List<AbilityDef>
            {
                CreateAttack(catalog, attackRange),
                CreateDefend(catalog)
            };

            if (granted == null)
            {
                return abilities;
            }

            foreach (var ability in granted)
            {
                if (ability == null || IsInnate(ability.id))
                {
                    continue;
                }

                abilities.Add(ability);
            }

            return abilities;
        }
    }
}
