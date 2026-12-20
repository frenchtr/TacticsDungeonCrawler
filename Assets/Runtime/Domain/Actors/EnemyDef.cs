using System;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Actors
{
    [Serializable]
    public class EnemyDef
    {
        public string name;
        public string shortName;
        public string ai;
        public ColorRgba color;
        public float scale = 1f;
        public int hp;
        public int armor;
        public int moveRange;
        public int initiative;
        public int attackRange = 1;
        public int str;
        public int dex;
        public int intl;
        public int con;
        public int wis;
        public string[] abilities = Array.Empty<string>();
    }
}
