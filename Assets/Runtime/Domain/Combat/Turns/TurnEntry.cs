using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Combat.Turns
{
    public class TurnEntry
    {
        public string side;
        public List<int> characters = new List<int>();
    }
}
