using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Encounters;

namespace Tactics.Runtime.Application.Combat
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

        public static List<string> OrderedIds(GameCatalog catalog)
        {
            var ids = new List<string>();
            if (catalog == null)
            {
                return ids;
            }

            for (int i = 0; i < PreferredOrder.Length; i++)
            {
                if (catalog.EncounterTemplates.ContainsKey(PreferredOrder[i]))
                {
                    ids.Add(PreferredOrder[i]);
                }
            }

            foreach (var pair in catalog.EncounterTemplates)
            {
                if (!ids.Contains(pair.Key))
                {
                    ids.Add(pair.Key);
                }
            }

            return ids;
        }

        public static string ButtonLabel(GameCatalog catalog, string encounterId)
        {
            if (catalog == null || string.IsNullOrEmpty(encounterId))
            {
                return encounterId ?? string.Empty;
            }

            if (catalog.EncounterTemplates.TryGetValue(encounterId, out IEncounterTemplate template))
            {
                return encounterId + ": " + template.Definition.Name;
            }

            if (catalog.Encounters.TryGetValue(encounterId, out var encounter))
            {
                return encounterId + ": " + encounter.name;
            }

            return encounterId;
        }
    }
}
