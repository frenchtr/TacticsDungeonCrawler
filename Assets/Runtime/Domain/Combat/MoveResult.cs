using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Combat
{
    public class MoveResult
    {
        public bool isOk;
        public string fail = "";
        public int uid;
        public List<HexCoord> path = new List<HexCoord>();
    }
}
