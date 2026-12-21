using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Post-combat Reward rolled from the authored item and Passive Orb tables.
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
            IReadOnlyList<IItemTemplate> victoryEquipment = catalog != null ? catalog.VictoryEquipment : System.Array.Empty<IItemTemplate>();
            IReadOnlyList<IPassiveTemplate> victoryPassives = catalog != null ? catalog.VictoryPassives : System.Array.Empty<IPassiveTemplate>();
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
