using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Catalog
{
    /// <summary>
    /// Finds authored templates on catalog lists. Runtime combat uses template references, not these lookups.
    /// </summary>
    public static class CatalogFind
    {
        public static ICharacterTemplate Character(IGameCatalog catalog, string id)
        {
            return Find(catalog != null ? catalog.CharacterTemplates : null, id, template => template.Id);
        }

        public static IAbilityTemplate Ability(IGameCatalog catalog, string id)
        {
            return Find(catalog != null ? catalog.AbilityTemplates : null, id, template => template.Id);
        }

        public static IItemTemplate Item(IGameCatalog catalog, string id)
        {
            return Find(catalog != null ? catalog.ItemTemplates : null, id, template => template.Id);
        }

        public static IConditionTemplate Condition(IGameCatalog catalog, string id)
        {
            return Find(catalog != null ? catalog.ConditionTemplates : null, id, template => template.Id);
        }

        public static IEncounterTemplate Encounter(IGameCatalog catalog, string id)
        {
            return Find(catalog != null ? catalog.EncounterTemplates : null, id, template => template.Id);
        }

        public static ICampsiteTemplate Campsite(IGameCatalog catalog, string id)
        {
            return Find(catalog != null ? catalog.CampsiteTemplates : null, id, template => template.Id);
        }

        public static IEffectTemplate Effect(IGameCatalog catalog, string id)
        {
            return Find(catalog != null ? catalog.EffectTemplates : null, id, template => template.Id);
        }

        public static IAbilityModifierTemplate Modifier(IGameCatalog catalog, string id)
        {
            return Find(catalog != null ? catalog.ModifierTemplates : null, id, template => template.Id);
        }

        public static IItemTemplate ItemForCondition(IGameCatalog catalog, IConditionTemplate condition)
        {
            if (catalog == null || condition == null)
            {
                return null;
            }

            for (int i = 0; i < catalog.ItemTemplates.Count; i++)
            {
                IItemTemplate item = catalog.ItemTemplates[i];
                if (item != null && TemplateIdentity<IConditionTemplate>.Same(item.GrantedCondition, condition))
                {
                    return item;
                }
            }

            return null;
        }

        private static TTemplate Find<TTemplate>(
            IReadOnlyList<TTemplate> templates,
            string id,
            System.Func<TTemplate, string> readId)
            where TTemplate : class
        {
            if (templates == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < templates.Count; i++)
            {
                TTemplate template = templates[i];
                if (template != null && readId(template) == id)
                {
                    return template;
                }
            }

            return null;
        }
    }
}
