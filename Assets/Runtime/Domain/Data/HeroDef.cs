using System;

namespace Tactics.Runtime.Domain.Data
{
    [Serializable]
    public class HeroDef
    {
        public string name;
        public string cls;
        public string roles;
        public ColorRgba color;
        public int str;
        public int dex;
        public int intl;
        public int con;
        public int wis;
        public int armor;
        public int moveRange;
        public int initiative;
        public int attackRange = 1;
        public string[] equipment = Array.Empty<string>();
        public string[] passives = Array.Empty<string>();
        public string[] startingAbilityOrbs = Array.Empty<string>();
        public AbilityLoadout[] abilities = Array.Empty<AbilityLoadout>();
    }
}
