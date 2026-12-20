using System.Collections.Generic;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Orbs
{
    public sealed class CharacterOrbLoadout
    {
        public IActorTemplate Hero { get; }
        public List<EquippedAbilityOrb> AbilityOrbs { get; }

        public CharacterOrbLoadout(IActorTemplate hero)
        {
            this.Hero = hero;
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
