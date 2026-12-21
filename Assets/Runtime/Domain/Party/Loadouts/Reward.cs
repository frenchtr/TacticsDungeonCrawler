using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Post-combat Reward rolled from the Encounter item and Passive Orb tables.
    /// </summary>
    public sealed class Reward
    {
        public string Title { get; }
        public List<IItemTemplate> Equipment { get; }
        public List<IPassiveTemplate> PassiveOrbs { get; }

        public Reward(string title, List<IItemTemplate> equipment, List<IPassiveTemplate> passiveOrbs)
        {
            this.Title = title;
            this.Equipment = equipment ?? new List<IItemTemplate>();
            this.PassiveOrbs = passiveOrbs ?? new List<IPassiveTemplate>();
        }

        public static Reward VictoryGrant(GameCatalog catalog)
        {
            return Roll(catalog, true, new CombatRandom((min, max) => min));
        }

        public static Reward DefeatGrant(GameCatalog catalog)
        {
            return new Reward("Defeat", new List<IItemTemplate>(), new List<IPassiveTemplate>());
        }

        public static Reward Roll(GameCatalog catalog, bool victory, CombatRandom random)
        {
            if (!victory)
            {
                return DefeatGrant(catalog);
            }

            var rng = random ?? new CombatRandom((min, max) => min);
            IEncounterTemplate encounter = GrantingEncounter(catalog);
            IReadOnlyList<IItemTemplate> victoryEquipment = ResolveItems(catalog, encounter != null ? encounter.VictoryEquipmentIds : null);
            IReadOnlyList<IPassiveTemplate> victoryPassives = ResolvePassives(catalog, encounter != null ? encounter.VictoryPassiveIds : null);
            var equipment = new List<IItemTemplate>();
            int equipmentCount = 2 + (rng.Range(0, 100) < 40 ? 1 : 0);
            for (int i = 0; i < equipmentCount; i++)
            {
                IItemTemplate picked = Pick(victoryEquipment, rng);
                if (picked != null)
                {
                    equipment.Add(picked);
                }
            }

            var passives = new List<IPassiveTemplate>();
            IPassiveTemplate firstPassive = Pick(victoryPassives, rng);
            if (firstPassive != null)
            {
                passives.Add(firstPassive);
            }

            if (rng.Range(0, 100) < 35)
            {
                IPassiveTemplate extraPassive = Pick(victoryPassives, rng);
                if (extraPassive != null)
                {
                    passives.Add(extraPassive);
                }
            }

            return new Reward("Victory Reward", equipment, passives);
        }

        private static IEncounterTemplate GrantingEncounter(GameCatalog catalog)
        {
            if (catalog == null || catalog.EncounterTemplates == null || catalog.EncounterTemplates.Count == 0)
            {
                return null;
            }

            return catalog.EncounterTemplates[0];
        }

        private static IReadOnlyList<IItemTemplate> ResolveItems(GameCatalog catalog, IReadOnlyList<string> ids)
        {
            var items = new List<IItemTemplate>();
            if (catalog == null || ids == null)
            {
                return items;
            }

            for (int i = 0; i < ids.Count; i++)
            {
                IItemTemplate item = CatalogFind.Item(catalog, ids[i]);
                if (item != null)
                {
                    items.Add(item);
                }
            }

            return items;
        }

        private static IReadOnlyList<IPassiveTemplate> ResolvePassives(GameCatalog catalog, IReadOnlyList<string> ids)
        {
            var passives = new List<IPassiveTemplate>();
            if (catalog == null || ids == null)
            {
                return passives;
            }

            for (int i = 0; i < ids.Count; i++)
            {
                IPassiveTemplate passive = CatalogFind.Passive(catalog, ids[i]);
                if (passive != null)
                {
                    passives.Add(passive);
                }
            }

            return passives;
        }

        private static TTemplate Pick<TTemplate>(IReadOnlyList<TTemplate> table, CombatRandom random)
            where TTemplate : class
        {
            if (table == null || table.Count == 0)
            {
                return null;
            }

            return table[random.Range(0, table.Count)];
        }
    }
}
