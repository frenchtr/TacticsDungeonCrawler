using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Encounters;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Lists catalog Encounter templates for the encounter picker.
    /// </summary>
    public static class EncounterPickerCatalog
    {
        public static List<IEncounterTemplate> Ordered(GameCatalog catalog)
        {
            var encounters = new List<IEncounterTemplate>();
            if (catalog == null)
            {
                return encounters;
            }

            for (int i = 0; i < catalog.EncounterTemplates.Count; i++)
            {
                IEncounterTemplate encounter = catalog.EncounterTemplates[i];
                if (encounter != null)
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
    }
}
