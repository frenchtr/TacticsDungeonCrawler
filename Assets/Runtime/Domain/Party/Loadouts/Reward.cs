using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Post-combat Reward rolled from the Encounter Item and Passive Orb tables.
    /// </summary>
    public sealed class Reward
    {
        public string Title { get; }
        public List<IItemTemplate> Equipment { get; }
        public List<IItemTemplate> PassiveOrbs { get; }

        public Reward(string title, List<IItemTemplate> equipment, List<IItemTemplate> passiveOrbs)
        {
            this.Title = title;
            this.Equipment = equipment ?? new List<IItemTemplate>();
            this.PassiveOrbs = passiveOrbs ?? new List<IItemTemplate>();
        }

        public static Reward VictoryGrant(GameCatalog catalog)
        {
            return Roll(catalog, true, new CombatRandom((min, max) => min));
        }

        public static Reward DefeatGrant(GameCatalog catalog)
        {
            return new Reward("Defeat", new List<IItemTemplate>(), new List<IItemTemplate>());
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
            IReadOnlyList<IItemTemplate> victoryPassiveOrbs = ResolveItems(catalog, encounter != null ? encounter.VictoryPassiveIds : null);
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

            var passiveOrbs = new List<IItemTemplate>();
            IItemTemplate firstPassiveOrb = Pick(victoryPassiveOrbs, rng);
            if (firstPassiveOrb != null)
            {
                passiveOrbs.Add(firstPassiveOrb);
            }

            if (rng.Range(0, 100) < 35)
            {
                IItemTemplate extraPassiveOrb = Pick(victoryPassiveOrbs, rng);
                if (extraPassiveOrb != null)
                {
                    passiveOrbs.Add(extraPassiveOrb);
                }
            }

            return new Reward("Victory Reward", equipment, passiveOrbs);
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
