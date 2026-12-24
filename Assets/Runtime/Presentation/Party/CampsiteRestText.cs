using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Campsite Rest readout. Rest restores full Health and full Mana.
    /// </summary>
    public static class CampsiteRestText
    {
        public static string Describe(PartyModel party)
        {
            var body = "Rest restored full Health and full Mana to remaining Party members.";
            if (party == null)
            {
                return body;
            }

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
                    body += "\n" + build.DisplayName + " stays Killed.";
                }
                else
                {
                    body += "\n" + build.DisplayName + " is at full Health and full Mana.";
                }
            }

            return body;
        }
    }
}
