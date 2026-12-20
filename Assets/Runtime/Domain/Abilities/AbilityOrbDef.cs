using System;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Authored Ability Orb. Grants access to an ability definition; it does not execute combat logic.
    /// </summary>
    [Serializable]
    public sealed class AbilityOrbDef
    {
        public string id;
        public string name;
        public string desc;
        public string abilityId;
        public int maxSupports = 4;
    }
}
