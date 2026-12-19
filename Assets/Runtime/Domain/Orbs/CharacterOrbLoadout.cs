using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Orbs
{
    public sealed class CharacterOrbLoadout
    {
        public string HeroDefId { get; }
        public List<EquippedAbilityOrb> AbilityOrbs { get; }

        public CharacterOrbLoadout(string heroDefId)
        {
            this.HeroDefId = heroDefId;
            this.AbilityOrbs = new List<EquippedAbilityOrb>();
        }

        public EquippedAbilityOrb FindAbility(string abilityOrbId)
        {
            foreach (var equipped in this.AbilityOrbs)
            {
                if (equipped.AbilityOrbId == abilityOrbId)
                {
                    return equipped;
                }
            }

            return null;
        }
    }
}
