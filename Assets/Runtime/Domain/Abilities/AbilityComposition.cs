using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Creates runtime abilities from templates and applies clone/mod composition.
    /// Ability definitions stay immutable catalog data.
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

        public static Ability Create(AbilityDefinition definition)
        {
            return Ability.FromTemplate(definition);
        }

        public static Ability Create(AbilityDef definition)
        {
            return Ability.FromAbilityDef(definition);
        }

        public static Ability Clone(Ability ability)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            return ability.Clone();
        }

        public static Ability ApplyModifier(Ability ability, ModDef modifier)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            ability.ApplyModifier(modifier);
            return ability;
        }

        public static Ability ApplyMatchingModifiers(Ability ability, IEnumerable<ModDef> modifiers, string kind)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            if (modifiers == null)
            {
                return ability;
            }

            foreach (ModDef modifier in modifiers)
            {
                if (modifier == null || !ability.Matches(modifier.requires))
                {
                    continue;
                }

                ability.ApplyModifier(modifier);
                if (kind == "perk")
                {
                    var perkNames = new List<string>(ability.PerkNames);
                    perkNames.Add(modifier.name);
                    ability.SetPerkNames(perkNames);
                }
                else if (kind == "support")
                {
                    var supportNames = new List<string>(ability.SupportNames);
                    supportNames.Add(modifier.name);
                    ability.SetSupportNames(supportNames);
                }
            }

            return ability;
        }

        /// <summary>
        /// Catalog clone used by current combat adapters. Support and perk names start empty, matching previous AbilityDef.Clone behavior.
        /// </summary>
        public static AbilityDef CloneDefinition(AbilityDef definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            Ability ability = Ability.FromAbilityDef(definition);
            AbilityDef clone = ability.ToAbilityDef();
            clone.supportNames = new List<string>();
            clone.perkNames = new List<string>();
            return clone;
        }

        public static void ApplyModifier(AbilityDef liveDefinition, ModDef modifier)
        {
            if (liveDefinition == null)
            {
                throw new ArgumentNullException(nameof(liveDefinition));
            }

            Ability ability = Ability.FromAbilityDef(liveDefinition);
            ability.ApplyModifier(modifier);
            CopyOnto(ability, liveDefinition);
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

        public static void CopyOnto(Ability ability, AbilityDef destination)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            AbilityDef converted = ability.ToAbilityDef();
            destination.id = converted.id;
            destination.name = converted.name;
            destination.icon = converted.icon;
            destination.desc = converted.desc;
            destination.ap = converted.ap;
            destination.range = converted.range;
            destination.aoe = converted.aoe;
            destination.cooldown = converted.cooldown;
            destination.target = converted.target;
            destination.affects = converted.affects;
            destination.areaShape = converted.areaShape;
            destination.telegraph = converted.telegraph;
            destination.tags = converted.tags;
            destination.effects = converted.effects;
            destination.projectiles = converted.projectiles;
            destination.casts = converted.casts;
            destination.durationBonus = converted.durationBonus;
            destination.damageMult = converted.damageMult;
            destination.supportNames = converted.supportNames;
            destination.perkNames = converted.perkNames;
        }
    }
}
