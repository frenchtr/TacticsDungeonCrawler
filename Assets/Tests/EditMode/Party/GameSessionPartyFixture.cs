using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    /// <summary>
    /// GameSession starts with generated Recruits. These helpers keep Action Slot tests on those Party members.
    /// </summary>
    internal static class GameSessionPartyFixture
    {
        public static ICharacterTemplate MemberAt(PartyModel party, int index)
        {
            Assert.IsNotNull(party);
            Assert.Greater(party.PartyMembers.Count, index);
            return party.PartyMembers[index];
        }

        public static void ClearLoadoutsToStash(GameSession session)
        {
            Assert.IsNotNull(session);
            IReadOnlyList<ICharacterTemplate> members = session.Party.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                ClearLoadout(session.Party, members[i]);
            }

            ReturnInventoryToStash(session);
        }

        public static void ClearLoadout(PartyModel party, ICharacterTemplate partyMember)
        {
            Assert.IsNotNull(party);
            Assert.IsNotNull(partyMember);

            UnequipSlot(party, partyMember, EquipmentSlot.Weapon);
            UnequipSlot(party, partyMember, EquipmentSlot.Armor);
            UnequipSlot(party, partyMember, EquipmentSlot.Accessory);

            CharacterOrbLoadout orbs = party.CharacterOrbs(partyMember);
            var abilityOrbs = new List<IItemTemplate>();
            for (int i = 0; i < orbs.AbilityOrbs.Count; i++)
            {
                EquippedAbilityOrb equipped = orbs.AbilityOrbs[i];
                if (equipped != null && equipped.AbilityOrb != null)
                {
                    abilityOrbs.Add(equipped.AbilityOrb);
                }
            }

            for (int i = 0; i < abilityOrbs.Count; i++)
            {
                party.TryUnequipAbilityOrb(partyMember, abilityOrbs[i]);
            }

            CharacterLoadout loadout = party.EnsureCharacter(partyMember);
            var passiveOrbs = new List<IItemTemplate>();
            for (int i = 0; i < loadout.PassiveOrbs.Count; i++)
            {
                Item passive = loadout.PassiveOrbs[i];
                if (passive != null && passive.Template != null)
                {
                    passiveOrbs.Add(passive.Template);
                }
            }

            for (int i = 0; i < passiveOrbs.Count; i++)
            {
                party.TryUnequipPassiveOrb(partyMember, passiveOrbs[i]);
            }
        }

        private static void UnequipSlot(PartyModel party, ICharacterTemplate partyMember, EquipmentSlot slot)
        {
            if (party.EquippedItem(partyMember, slot) != null)
            {
                party.TryUnequip(partyMember, slot);
            }
        }

        private static void ReturnInventoryToStash(GameSession session)
        {
            ReturnPoolToStash(session, session.Party.Inventory.Items);
            ReturnPoolToStash(session, session.Party.AbilityOrbPool);
            ReturnPoolToStash(session, session.Party.SupportOrbPool);
        }

        private static void ReturnPoolToStash(GameSession session, IReadOnlyList<IItemTemplate> items)
        {
            var returning = new List<IItemTemplate>(items);
            for (int i = 0; i < returning.Count; i++)
            {
                IItemTemplate item = returning[i];
                int count = item != null && item.Kind == ItemKind.AbilityOrb
                    ? session.Party.AvailableCount(item)
                    : session.Party.InventoryCount(item);
                if (count <= 0)
                {
                    count = 1;
                }

                for (int copy = 0; copy < count; copy++)
                {
                    session.TryReturnToStash(item);
                }
            }
        }
    }
}
