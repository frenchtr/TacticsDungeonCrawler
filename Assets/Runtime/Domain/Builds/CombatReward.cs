using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Post-combat loot rolled from the authored item and Passive Orb tables.
    /// </summary>
    public sealed class CombatReward
    {
        private static readonly string[] VictoryEquipment =
        {
            "hunter_edge", "aegis_mail", "focus_band", "serrated_blade", "executioner_axe",
            "oak_bow", "war_hammer", "bulwark_plate", "scout_cloak", "luck_charm", "silk_robe"
        };

        private static readonly string[] VictoryPassives =
        {
            "passive_executioner", "passive_opportunist", "passive_momentum", "passive_retaliation",
            "passive_ironhide", "passive_focus", "passive_precision"
        };

        private static readonly string[] DefeatEquipment =
        {
            "leather_coat", "scout_cloak", "iron_ring", "luck_charm"
        };

        private static readonly string[] DefeatPassives =
        {
            "passive_renewal", "passive_vitality", "passive_ironhide"
        };

        public string Title { get; }
        public List<string> EquipmentIds { get; }
        public List<string> PassiveOrbIds { get; }

        public CombatReward(string title, List<string> equipmentIds, List<string> passiveOrbIds)
        {
            this.Title = title;
            this.EquipmentIds = equipmentIds ?? new List<string>();
            this.PassiveOrbIds = passiveOrbIds ?? new List<string>();
        }

        public static CombatReward VictoryGrant()
        {
            return Roll(null, true, new CombatRandom((min, max) => min));
        }

        public static CombatReward DefeatGrant()
        {
            return Roll(null, false, new CombatRandom((min, max) => min));
        }

        public static CombatReward Roll(GameCatalog catalog, bool victory, CombatRandom random)
        {
            var rng = random ?? new CombatRandom((min, max) => min);
            if (victory)
            {
                var equipment = new List<string>();
                int equipmentCount = 2 + (rng.Range(0, 100) < 40 ? 1 : 0);
                for (int i = 0; i < equipmentCount; i++)
                {
                    equipment.Add(Pick(VictoryEquipment, rng));
                }

                var passives = new List<string> { Pick(VictoryPassives, rng) };
                if (rng.Range(0, 100) < 35)
                {
                    passives.Add(Pick(VictoryPassives, rng));
                }

                return new CombatReward("Spoils of battle", equipment, passives);
            }

            var consolation = new List<string>();
            var consolationPassives = new List<string>();
            if (rng.Range(0, 2) == 0)
            {
                consolation.Add(Pick(DefeatEquipment, rng));
            }
            else
            {
                consolationPassives.Add(Pick(DefeatPassives, rng));
            }

            return new CombatReward("Recovered gear", consolation, consolationPassives);
        }

        private static string Pick(string[] table, CombatRandom random)
        {
            return table[random.Range(0, table.Length)];
        }
    }
}
