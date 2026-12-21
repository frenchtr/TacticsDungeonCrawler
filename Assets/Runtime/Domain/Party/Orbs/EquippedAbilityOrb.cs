using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    public sealed class EquippedAbilityOrb
    {
        public IItemTemplate AbilityOrb { get; }
        public List<IItemTemplate> SupportOrbs { get; }

        public EquippedAbilityOrb(IItemTemplate abilityOrb)
        {
            this.AbilityOrb = abilityOrb ?? throw new ArgumentNullException(nameof(abilityOrb));
            this.SupportOrbs = new List<IItemTemplate>();
        }
    }
}
