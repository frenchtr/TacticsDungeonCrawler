using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Encounters;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Orders catalog encounter templates for the encounter picker.
    /// </summary>
    public static class EncounterPickerCatalog
    {
        private static readonly string[] PreferredOrder =
        {
            "slice1",
            "slice2a",
            "slice2b",
            "slice3",
            "slice4",
            "prototype"
        };

        public static List<IEncounterTemplate> Ordered(GameCatalog catalog)
        {
            var encounters = new List<IEncounterTemplate>();
            if (catalog == null)
            {
                return encounters;
            }

            for (int i = 0; i < PreferredOrder.Length; i++)
            {
                IEncounterTemplate preferred = CatalogFind.Encounter(catalog, PreferredOrder[i]);
                if (preferred != null)
                {
                    encounters.Add(preferred);
                }
            }

            for (int i = 0; i < catalog.EncounterTemplates.Count; i++)
            {
                IEncounterTemplate encounter = catalog.EncounterTemplates[i];
                if (encounter != null && !Contains(encounters, encounter))
                {
                    encounters.Add(encounter);
                }
            }

            return encounters;
        }

        public static string ButtonLabel(IEncounterTemplate encounter)
        {
            if (encounter == null)
            {
                return string.Empty;
            }

            return encounter.Id + ": " + encounter.Name;
        }

        private static bool Contains(List<IEncounterTemplate> encounters, IEncounterTemplate encounter)
        {
            for (int i = 0; i < encounters.Count; i++)
            {
                if (TemplateIdentity<IEncounterTemplate>.Same(encounters[i], encounter))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
