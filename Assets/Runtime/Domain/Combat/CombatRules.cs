using System;

namespace Tactics.Runtime.Domain.Combat
{
    [Serializable]
    public class CombatRules
    {
        public int startAp = 6;
        public int apPerRound = 6;
        public int maxAp = 6;
        public int moveApPerCell = 1;
        /// <summary>
        /// Movement units spent to enter a Difficult Terrain Cell. Must be greater than 1.
        /// Action Point cost is this value times <see cref="moveApPerCell"/>.
        /// </summary>
        public int difficultTerrainMoveCost = 2;
        public float abilityCostScale = 1f;
        public float enemyStrength = 1f;
        public float partyMemberHealthScale = 1f;
        public float partyMemberDamageScale = 1f;
        public float armorScale = 1f;
        public bool rangedNeedsLineOfSight = true;

        public static int RoundHalfUp(float value)
        {
            return CombatMath.RoundHalfUp(value);
        }
    }
}
