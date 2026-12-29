using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Town;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Outfits the catalog starting Party from the starting Stash for Combat playtest.
    /// </summary>
    internal static class CombatPlaytestParty
    {
        public static PartyModel CreateOutfitted(GameCatalog catalog)
        {
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            TakeStartingStash(party, catalog);
            Outfit(party, catalog);
            return party;
        }

        private static void TakeStartingStash(PartyModel party, GameCatalog catalog)
        {
            IReadOnlyList<StartingStashItem> startingStash = catalog.StartingStash;
            for (int i = 0; i < startingStash.Count; i++)
            {
                StartingStashItem entry = startingStash[i];
                if (entry == null || entry.Item == null)
                {
                    continue;
                }

                for (int copy = 0; copy < entry.Count; copy++)
                {
                    RequireCompatible(party.TryAddItem(entry.Item), "add starting Stash Item " + entry.Item.Id);
                }
            }
        }

        private static void Outfit(PartyModel party, GameCatalog catalog)
        {
            ICharacterTemplate rowan = RequireCharacter(catalog, "rowan");
            ICharacterTemplate sera = RequireCharacter(catalog, "sera");
            ICharacterTemplate nyx = RequireCharacter(catalog, "nyx");
            ICharacterTemplate alden = RequireCharacter(catalog, "alden");

            RequireCompatible(party.TryEquipAbilityOrb(rowan, RequireItem(catalog, "orb_shield_wall")), "equip orb_shield_wall");
            RequireCompatible(party.TryEquipAbilityOrb(rowan, RequireItem(catalog, "orb_challenge")), "equip orb_challenge");
            RequireCompatible(party.TryLinkSupport(rowan, RequireItem(catalog, "orb_shield_wall"), RequireItem(catalog, "support_reduced_cost")), "link support_reduced_cost");
            RequireCompatible(party.TryEquipAbilityOrb(sera, RequireItem(catalog, "orb_healing_light")), "equip orb_healing_light");
            RequireCompatible(party.TryEquipAbilityOrb(sera, RequireItem(catalog, "orb_ward")), "equip orb_ward");
            RequireCompatible(party.TryLinkSupport(sera, RequireItem(catalog, "orb_healing_light"), RequireItem(catalog, "support_extended_range")), "link support_extended_range");
            RequireCompatible(party.TryEquipAbilityOrb(nyx, RequireItem(catalog, "orb_shadowstep")), "equip orb_shadowstep");
            RequireCompatible(party.TryEquipAbilityOrb(nyx, RequireItem(catalog, "orb_hamstring")), "equip orb_hamstring");
            RequireCompatible(party.TryEquipAbilityOrb(alden, RequireItem(catalog, "orb_fireball")), "equip orb_fireball");
            RequireCompatible(party.TryEquipAbilityOrb(alden, RequireItem(catalog, "orb_frost_nova")), "equip orb_frost_nova");
            RequireCompatible(party.TryLinkSupport(alden, RequireItem(catalog, "orb_fireball"), RequireItem(catalog, "support_increased_area")), "link support_increased_area");
            RequireCompatible(party.TryLinkSupport(alden, RequireItem(catalog, "orb_fireball"), RequireItem(catalog, "support_burning")), "link support_burning");

            RequireCompatible(party.TryEquip(rowan, RequireItem(catalog, "war_hammer")), "equip war_hammer");
            RequireCompatible(party.TryEquip(rowan, RequireItem(catalog, "chain_vest")), "equip chain_vest");
            RequireCompatible(party.TryEquip(rowan, RequireItem(catalog, "iron_ring")), "equip iron_ring");
            RequireCompatible(party.TryEquipPassiveOrb(rowan, RequireItem(catalog, "passive_vitality")), "equip passive_vitality");
            RequireCompatible(party.TryEquipPassiveOrb(rowan, RequireItem(catalog, "passive_bulwark")), "equip passive_bulwark");
            RequireCompatible(party.TryEquip(sera, RequireItem(catalog, "blessed_mace")), "equip blessed_mace");
            RequireCompatible(party.TryEquip(sera, RequireItem(catalog, "silk_robe")), "equip silk_robe");
            RequireCompatible(party.TryEquip(sera, RequireItem(catalog, "pendant_mercy")), "equip pendant_mercy");
            RequireCompatible(party.TryEquipPassiveOrb(sera, RequireItem(catalog, "passive_renewal")), "equip passive_renewal");
            RequireCompatible(party.TryEquip(nyx, RequireItem(catalog, "viper_fang")), "equip viper_fang");
            RequireCompatible(party.TryEquip(nyx, RequireItem(catalog, "leather_coat")), "equip leather_coat");
            RequireCompatible(party.TryEquip(nyx, RequireItem(catalog, "luck_charm")), "equip luck_charm");
            RequireCompatible(party.TryEquipPassiveOrb(nyx, RequireItem(catalog, "passive_precision")), "equip passive_precision");
            RequireCompatible(party.TryEquip(alden, RequireItem(catalog, "emberwood_staff")), "equip emberwood_staff");
            RequireCompatible(party.TryEquip(alden, RequireItem(catalog, "silk_robe")), "equip silk_robe");
            RequireCompatible(party.TryEquip(alden, RequireItem(catalog, "focus_band")), "equip focus_band");
            RequireCompatible(party.TryEquipPassiveOrb(alden, RequireItem(catalog, "passive_focus")), "equip passive_focus");
            RequireCompatible(party.TryPlaceActionBarItem(rowan, RequireItem(catalog, "health_potion"), -1), "place health_potion");
        }

        private static ICharacterTemplate RequireCharacter(GameCatalog catalog, string id)
        {
            ICharacterTemplate character = CatalogFind.Character(catalog, id);
            if (character == null)
            {
                throw new InvalidOperationException("Combat playtest could not find Character " + id + ".");
            }

            return character;
        }

        private static IItemTemplate RequireItem(GameCatalog catalog, string id)
        {
            IItemTemplate item = CatalogFind.Item(catalog, id);
            if (item == null)
            {
                throw new InvalidOperationException("Combat playtest could not find Item " + id + ".");
            }

            return item;
        }

        private static void RequireCompatible(CompatibilityResult result, string action)
        {
            if (result == null || !result.IsCompatible)
            {
                string reason = result != null ? result.Reason : "no result";
                throw new InvalidOperationException("Combat playtest could not " + action + ": " + reason);
            }
        }
    }
}
