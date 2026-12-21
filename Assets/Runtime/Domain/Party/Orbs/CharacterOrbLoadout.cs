using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    public sealed class CharacterOrbLoadout
    {
        public ICharacterTemplate PartyMember { get; }
        public List<EquippedAbilityOrb> AbilityOrbs { get; }

        public CharacterOrbLoadout(ICharacterTemplate partyMember)
        {
            this.PartyMember = partyMember;
            this.AbilityOrbs = new List<EquippedAbilityOrb>();
        }

        public EquippedAbilityOrb FindAbility(IItemTemplate abilityOrb)
        {
            foreach (EquippedAbilityOrb equipped in this.AbilityOrbs)
            {
                if (TemplateIdentity<IItemTemplate>.Same(equipped.AbilityOrb, abilityOrb))
                {
                    return equipped;
                }
            }

            return null;
        }
    }
}
