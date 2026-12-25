using System;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Campsite Rest readout. Rest restores half of missing Health and full Mana.
    /// </summary>
    public static class CampsiteRestText
    {
        /// <summary>
        /// Names each remaining Party member's current Health, maximum Health, and Mana.
        /// </summary>
        public static string Describe(PartyModel party)
        {
            if (party == null)
            {
                throw new ArgumentNullException(nameof(party));
            }

            var body = "Rest recovered half of missing Health and restored full Mana to remaining Party members.";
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

                int mana = party.TryGetCarriedMana(partyMember, out int carriedMana)
                    ? carriedMana
                    : build.MaxMana;
                body += "\n" + build.DisplayName + " has " + health + "/" + build.MaxHealth + " Health and " + mana + "/" + build.MaxMana + " Mana.";
            }

            return body;
        }
    }
}
