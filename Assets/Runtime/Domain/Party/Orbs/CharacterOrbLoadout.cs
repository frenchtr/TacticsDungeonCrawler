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
            int index = this.IndexOfAbility(abilityOrb);
            return index < 0 ? null : this.AbilityOrbs[index];
        }

        public int IndexOfAbility(IItemTemplate abilityOrb)
        {
            for (int i = 0; i < this.AbilityOrbs.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(this.AbilityOrbs[i].AbilityOrb, abilityOrb))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
