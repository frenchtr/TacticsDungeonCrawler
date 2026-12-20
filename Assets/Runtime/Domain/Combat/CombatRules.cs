using System;

namespace Tactics.Runtime.Domain.Combat
{
    [Serializable]
    public class CombatRules
    {
        public int startAp = 6;
        public int apPerRound = 6;
        public int maxAp = 6;
        public int moveApPerTile = 1;
        public float abilityCostScale = 1f;
        public float enemyStrength = 1f;
        public float heroHealthScale = 1f;
        public float heroDamageScale = 1f;
        public float armorScale = 1f;
        public bool rangedNeedsLineOfSight = true;

        public static int RoundHalfUp(float value)
        {
            return CombatMath.RoundHalfUp(value);
        }
    }
}
