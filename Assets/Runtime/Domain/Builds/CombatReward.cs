using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Post-combat loot rolled from the authored item and Passive Orb tables.
    /// </summary>
    public sealed class CombatReward
    {
        public string Title { get; }
        public List<IItemTemplate> Equipment { get; }
        public List<IPassiveTemplate> PassiveOrbs { get; }

        public CombatReward(string title, List<IItemTemplate> equipment, List<IPassiveTemplate> passiveOrbs)
        {
            this.Title = title;
            this.Equipment = equipment ?? new List<IItemTemplate>();
            this.PassiveOrbs = passiveOrbs ?? new List<IPassiveTemplate>();
        }

        public static CombatReward VictoryGrant(GameCatalog catalog)
        {
            return Roll(catalog, true, new CombatRandom((min, max) => min));
        }

        public static CombatReward DefeatGrant(GameCatalog catalog)
        {
            return Roll(catalog, false, new CombatRandom((min, max) => min));
        }

        public static CombatReward Roll(GameCatalog catalog, bool victory, CombatRandom random)
        {
            var rng = random ?? new CombatRandom((min, max) => min);
            IReadOnlyList<IItemTemplate> victoryEquipment = catalog != null ? catalog.VictoryEquipment : System.Array.Empty<IItemTemplate>();
            IReadOnlyList<IPassiveTemplate> victoryPassives = catalog != null ? catalog.VictoryPassives : System.Array.Empty<IPassiveTemplate>();
            IReadOnlyList<IItemTemplate> defeatEquipment = catalog != null ? catalog.DefeatEquipment : System.Array.Empty<IItemTemplate>();
            IReadOnlyList<IPassiveTemplate> defeatPassives = catalog != null ? catalog.DefeatPassives : System.Array.Empty<IPassiveTemplate>();

            if (victory)
            {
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

                return new CombatReward("Spoils of battle", equipment, passives);
            }

            var consolation = new List<IItemTemplate>();
            var consolationPassives = new List<IPassiveTemplate>();
            if (rng.Range(0, 2) == 0)
            {
                IItemTemplate picked = Pick(defeatEquipment, rng);
                if (picked != null)
                {
                    consolation.Add(picked);
                }
            }
            else
            {
                IPassiveTemplate picked = Pick(defeatPassives, rng);
                if (picked != null)
                {
                    consolationPassives.Add(picked);
                }
            }

            return new CombatReward("Recovered gear", consolation, consolationPassives);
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
