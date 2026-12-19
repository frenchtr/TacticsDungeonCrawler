using System;

namespace Tactics.Runtime.Domain.Data
{
    [Serializable]
    public class AbilityLoadout
    {
        public string id;
        public string[] supports = Array.Empty<string>();
    }
}
