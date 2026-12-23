using System.Collections.Generic;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Town;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Combat
{
    /// <summary>
    /// Outfits the fresh starting Party from the starting Stash so existing Combat tests can run.
    /// </summary>
    internal static class StartingPartyFixture
    {
        public static PartyModel CreateOutfitted(GameCatalog catalog)
        {
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            TakeStartingStash(session);
            Outfit(session.Party, catalog);
            return session.Party;
        }

        public static PartyOrbLoadout CreateOrbLoadout(GameCatalog catalog)
        {
            PartyModel party = CreateOutfitted(catalog);
            PartyOrbLoadout loadout = PartyOrbLoadout.CreateWithPools(catalog);
            IReadOnlyList<ICharacterTemplate> members = party.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                ICharacterTemplate member = members[i];
                CharacterLoadout character = party.CharacterOrbs(member);
                for (int a = 0; a < character.AbilityOrbs.Count; a++)
                {
                    EquippedAbilityOrb equipped = character.AbilityOrbs[a];
                    loadout.TryEquipAbilityOrb(member, equipped.AbilityOrb);
                    for (int s = 0; s < equipped.SupportOrbs.Count; s++)
                    {
                        loadout.TryLinkSupport(member, equipped.AbilityOrb, equipped.SupportOrbs[s]);
                    }
                }
            }

            return loadout;
        }

        private static void TakeStartingStash(GameSession session)
        {
            IReadOnlyList<StartingStashItem> startingStash = session.Catalog.StartingStash;
            for (int i = 0; i < startingStash.Count; i++)
            {
                StartingStashItem entry = startingStash[i];
                if (entry == null || entry.Item == null)
                {
                    continue;
                }

                for (int copy = 0; copy < entry.Count; copy++)
                {
                    session.TryTakeFromStash(entry.Item);
                }
            }
        }

        private static void Outfit(PartyModel party, GameCatalog catalog)
        {
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            ICharacterTemplate sera = CatalogFind.Character(catalog, "sera");
            ICharacterTemplate nyx = CatalogFind.Character(catalog, "nyx");
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");

            party.TryEquipAbilityOrb(rowan, CatalogFind.Item(catalog, "orb_shield_wall"));
            party.TryEquipAbilityOrb(rowan, CatalogFind.Item(catalog, "orb_challenge"));
            party.TryLinkSupport(rowan, CatalogFind.Item(catalog, "orb_shield_wall"), CatalogFind.Item(catalog, "support_reduced_cost"));
            party.TryEquipAbilityOrb(sera, CatalogFind.Item(catalog, "orb_healing_light"));
            party.TryEquipAbilityOrb(sera, CatalogFind.Item(catalog, "orb_ward"));
            party.TryLinkSupport(sera, CatalogFind.Item(catalog, "orb_healing_light"), CatalogFind.Item(catalog, "support_extended_range"));
            party.TryEquipAbilityOrb(nyx, CatalogFind.Item(catalog, "orb_shadowstep"));
            party.TryEquipAbilityOrb(nyx, CatalogFind.Item(catalog, "orb_hamstring"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_fireball"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_frost_nova"));
            party.TryLinkSupport(alden, CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_area"));
            party.TryLinkSupport(alden, CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_burning"));

            party.TryEquip(rowan, CatalogFind.Item(catalog, "war_hammer"));
            party.TryEquip(rowan, CatalogFind.Item(catalog, "chain_vest"));
            party.TryEquip(rowan, CatalogFind.Item(catalog, "iron_ring"));
            party.TryEquipPassiveOrb(rowan, CatalogFind.Item(catalog, "passive_vitality"));
            party.TryEquipPassiveOrb(rowan, CatalogFind.Item(catalog, "passive_bulwark"));
            party.TryEquip(sera, CatalogFind.Item(catalog, "blessed_mace"));
            party.TryEquip(sera, CatalogFind.Item(catalog, "silk_robe"));
            party.TryEquip(sera, CatalogFind.Item(catalog, "pendant_mercy"));
            party.TryEquipPassiveOrb(sera, CatalogFind.Item(catalog, "passive_renewal"));
            party.TryEquip(nyx, CatalogFind.Item(catalog, "viper_fang"));
            party.TryEquip(nyx, CatalogFind.Item(catalog, "leather_coat"));
            party.TryEquip(nyx, CatalogFind.Item(catalog, "luck_charm"));
            party.TryEquipPassiveOrb(nyx, CatalogFind.Item(catalog, "passive_precision"));
            party.TryEquip(alden, CatalogFind.Item(catalog, "emberwood_staff"));
            party.TryEquip(alden, CatalogFind.Item(catalog, "silk_robe"));
            party.TryEquip(alden, CatalogFind.Item(catalog, "focus_band"));
            party.TryEquipPassiveOrb(alden, CatalogFind.Item(catalog, "passive_focus"));
            party.TryPlaceActionBarItem(CatalogFind.Item(catalog, "health_potion"));
        }
    }
}
