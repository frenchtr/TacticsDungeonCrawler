using System.Collections.Generic;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Builds
{
    public sealed class CharacterBuildLoadout
    {
        public IActorTemplate Hero { get; }
        public CharacterEquipment Equipment { get; }
        public List<IPassiveTemplate> PassiveOrbs { get; }

        public CharacterBuildLoadout(IActorTemplate hero)
        {
            this.Hero = hero;
            this.Equipment = new CharacterEquipment();
            this.PassiveOrbs = new List<IPassiveTemplate>();
        }
    }
}
