using System;
using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Orbs
{
    public sealed class EquippedAbilityOrb
    {
        public string AbilityOrbId { get; }
        public List<string> SupportOrbIds { get; }

        public EquippedAbilityOrb(string abilityOrbId)
        {
            this.AbilityOrbId = abilityOrbId ?? throw new ArgumentNullException(nameof(abilityOrbId));
            this.SupportOrbIds = new List<string>();
        }
    }
}
