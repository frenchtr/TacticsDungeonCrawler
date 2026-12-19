using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Authored post-combat grant. This slice uses fixed rewards rather than procedural loot.
    /// </summary>
    public sealed class CombatReward
    {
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
            return new CombatReward(
                "Spoils of battle",
                new List<string> { "hunter_edge", "aegis_mail", "focus_band" },
                new List<string> { "passive_executioner", "passive_opportunist" });
        }

        public static CombatReward DefeatGrant()
        {
            return new CombatReward(
                "Recovered gear",
                new List<string> { "leather_coat" },
                new List<string> { "passive_renewal" });
        }
    }
}
