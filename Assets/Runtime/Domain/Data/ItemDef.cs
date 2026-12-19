using System;

namespace Tactics.Runtime.Domain.Data
{
    [Serializable]
    public class ItemDef
    {
        public string name;
        public string slot;
        public string desc;
        public int str;
        public int dex;
        public int intl;
        public int con;
        public int armor;
        public ModDef perk;
    }
}
