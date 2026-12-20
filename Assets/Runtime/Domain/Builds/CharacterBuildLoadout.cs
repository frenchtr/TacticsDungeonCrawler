using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Builds
{
    public sealed class CharacterBuildLoadout
    {
        public string HeroDefId { get; }
        public CharacterEquipment Equipment { get; }
        public List<string> PassiveOrbIds { get; }

        public CharacterBuildLoadout(string heroDefId)
        {
            this.HeroDefId = heroDefId;
            this.Equipment = new CharacterEquipment();
            this.PassiveOrbIds = new List<string>();
        }
    }
}
