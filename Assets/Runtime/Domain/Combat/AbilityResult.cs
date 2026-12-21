using System.Collections.Generic;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Domain.Combat
{
    public class AbilityResult
    {
        public bool isOk;
        public string fail = "";
        public int uid;
        public int index;
        public CellCoord target;
        public bool isTelegraph;
        public bool hasTeleported;
        public List<int> hits = new List<int>();
        public List<string> logs = new List<string>();
        public string banner;
    }
}
