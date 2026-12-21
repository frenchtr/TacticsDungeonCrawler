using System.Collections.Generic;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Domain.Combat
{
    public class MoveResult
    {
        public bool isOk;
        public string fail = "";
        public int uid;
        public List<CellCoord> path = new List<CellCoord>();
    }
}
