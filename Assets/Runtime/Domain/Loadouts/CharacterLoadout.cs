using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Loadouts
{
    public sealed class CharacterLoadout
    {
        public ICharacterTemplate PartyMember { get; }
        public CharacterEquipment Equipment { get; }
        public List<IPassiveTemplate> PassiveOrbs { get; }

        public CharacterLoadout(ICharacterTemplate partyMember)
        {
            this.PartyMember = partyMember;
            this.Equipment = new CharacterEquipment();
            this.PassiveOrbs = new List<IPassiveTemplate>();
        }
    }
}
