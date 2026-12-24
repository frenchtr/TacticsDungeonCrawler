using System;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation
{
    /// <summary>
    /// Builds the Campsite screen Rest readout after Rest finishes.
    /// </summary>
    public static class CampsiteRestBody
    {
        /// <summary>
        /// Names each remaining Party member's current Health and maximum Health.
        /// </summary>
        public static string Build(PartyModel party)
        {
            if (party == null)
            {
                throw new ArgumentNullException(nameof(party));
            }

            var body = "Rest recovered half of missing Health for remaining Party members.";
            for (int i = 0; i < party.PartyMembers.Count; i++)
            {
                ICharacterTemplate partyMember = party.PartyMembers[i];
                if (partyMember == null)
                {
                    continue;
                }

                EvaluatedLoadout build = party.Evaluate(partyMember);
                int health = party.TryGetCarriedHealth(partyMember, out int carriedHealth)
                    ? carriedHealth
                    : build.MaxHealth;
                if (health <= 0)
                {
                    body += "\n" + build.DisplayName + " stays Killed at " + health + "/" + build.MaxHealth + " Health.";
                    continue;
                }

                body += "\n" + build.DisplayName + " has " + health + "/" + build.MaxHealth + " Health.";
            }

            return body;
        }
    }
}
