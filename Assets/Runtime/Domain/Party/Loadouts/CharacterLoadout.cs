using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    public sealed class CharacterLoadout
    {
        public ICharacterTemplate PartyMember { get; }
        public CharacterEquipment Equipment { get; }
        public List<Item> PassiveOrbs { get; }

        public CharacterLoadout(ICharacterTemplate partyMember)
        {
            this.PartyMember = partyMember;
            this.Equipment = new CharacterEquipment();
            this.PassiveOrbs = new List<Item>();
        }
    }
}
