using NUnit.Framework;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using Tactics.Tests.EditMode.Combat;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class Slice3LoadoutTests
    {
        [Test]
        public void GivenSlice3Party_WhenLoaded_ThenEachPartyMemberStartsWithWeaponArmorInnatesAndRoleOrbs()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var loadout = party;

            // When
            var encounter = CatalogFind.Encounter(catalog, "ridge_watch");

            // Then
            Assert.AreEqual("ridge_watch", encounter.Id);
            AssertStartingKit(catalog, party, "rowan", "war_hammer", "chain_vest", "orb_shield_wall", "orb_challenge");
            AssertStartingKit(catalog, party, "sera", "blessed_mace", "silk_robe", "orb_healing_light", "orb_ward");
            AssertStartingKit(catalog, party, "nyx", "viper_fang", "leather_coat", "orb_shadowstep", "orb_hamstring");
            AssertStartingKit(catalog, party, "alden", "emberwood_staff", "silk_robe", "orb_fireball", "orb_frost_nova");

            var world = new CombatTestWorld("ridge_watch", catalog, party);
            foreach (var heroId in new[] { "rowan", "sera", "nyx", "alden" })
            {
                var partyMember = world.PartyMember(heroId);
                Assert.AreEqual("attack", partyMember.Abilities[0].TemplateId);
                Assert.AreEqual("defend", partyMember.Abilities[1].TemplateId);
            }
        }

        [Test]
        public void GivenStartingLoadout_WhenInspected_ThenNoSupportOrPassiveOrbsAreEquipped()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var loadout = party;

            // When
            foreach (var heroId in new[] { "rowan", "sera", "nyx", "alden" })
            {
                ICharacterTemplate partyMember = CatalogFind.Character(catalog, heroId);
                var character = loadout.CharacterOrbs(partyMember);

                // Then
                Assert.AreEqual(0, partyMember.Conditions.Length);
                Assert.AreEqual(0, partyMember.Equipment.Length);
                Assert.AreEqual(2, character.AbilityOrbs.Count);
            }
        }

        [Test]
        public void GivenObtainableAbilityOrbs_WhenCatalogIsLoaded_ThenRoleUtilityAndDefenseAbilitiesExist()
        {
            // Given
            var catalog = new GameCatalog();

            // Then
            AssertObtainable(catalog, "orb_cleave", "cleave");
            AssertObtainable(catalog, "orb_shield_bash", "shield_bash");
            AssertObtainable(catalog, "orb_charge", "charge");
            AssertObtainable(catalog, "orb_shield_wall", "s3_shield_wall");
            AssertObtainable(catalog, "orb_prayer_of_healing", "prayer_of_healing");
            AssertObtainable(catalog, "orb_mass_ward", "mass_ward");
            AssertObtainable(catalog, "orb_sanctuary", "sanctuary");
            AssertObtainable(catalog, "orb_throwing_knives", "knives");
            AssertObtainable(catalog, "orb_hamstring", "s2_hamstring");
            AssertObtainable(catalog, "orb_shadowstep", "s3_shadowstep");
            AssertObtainable(catalog, "orb_hide", "hide");
            AssertObtainable(catalog, "orb_smoke_bomb", "smoke_bomb");
            AssertObtainable(catalog, "orb_firebolt", "firebolt");
            AssertObtainable(catalog, "orb_frost_snare", "chill");
            AssertObtainable(catalog, "orb_blink", "blink");
            AssertObtainable(catalog, "orb_ice_block", "ice_block");
        }

        [Test]
        public void GivenSlice3Combat_WhenPartyMemberDefends_ThenGuardArmorIsApplied()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var warrior = world.PartyMember("rowan");
            world.Ready(warrior);
            int armorBefore = warrior.ArmorValue();
            int defend = world.AbilityIndex(warrior, "defend");

            // When
            var result = world.Session.TryAbility(warrior.Uid, defend, warrior.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(warrior.HasCondition(CatalogFind.Condition(world.Session.Catalog, "guard")));
            Assert.AreEqual(armorBefore + 4, warrior.ArmorValue());
        }

        [Test]
        public void GivenIceBlockOrb_WhenAssignedAndCast_ThenTheMageGainsALargeShield()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var loadout = party;
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_ice_block"));
            var assigned = loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_ice_block"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            var mage = world.PartyMember("alden");
            world.Ready(mage);
            int iceBlock = world.AbilityIndex(mage, "ice_block");

            // When
            var result = world.Session.TryAbility(mage.Uid, iceBlock, mage.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(mage.HasCondition(CatalogFind.Condition(catalog, "shield")));
            Assert.AreEqual(12, FindCondition(mage, "shield").Amount);
        }

        [Test]
        public void GivenHiddenRogue_WhenEnemyPlans_ThenVisibleAlliesArePreferredUntilTheRogueAttacks()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var loadout = party;
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_hide"));
            var assigned = loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "nyx"), CatalogFind.Item(catalog, "orb_hide"));
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            var rogue = world.PartyMember("nyx");
            var warrior = world.PartyMember("rowan");
            var skirmisher = world.Enemy("skirmish_skirmisher");
            world.Place(rogue, new CellCoord(4, 4));
            world.Place(warrior, new CellCoord(5, 4));
            world.Place(world.PartyMember("sera"), new CellCoord(2, 6));
            world.Place(world.PartyMember("alden"), new CellCoord(2, 2));
            world.Place(skirmisher, new CellCoord(4, 5));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(7, 6));
            world.Place(world.Enemies("skirmish_skirmisher")[1], new CellCoord(7, 2));
            world.Ready(rogue);
            world.Ready(skirmisher);
            int stealth = world.AbilityIndex(rogue, "hide");
            // When
            var stealthed = world.Session.TryAbility(rogue.Uid, stealth, rogue.Cell);
            world.Session.FinishResolve();
            var hiddenFoes = world.Session.PlannedFoeUids(skirmisher.Uid);
            var hiddenPlan = world.Session.PlanEnemy(skirmisher.Uid);

            // Then
            Assert.IsTrue(stealthed.isOk, stealthed.fail);
            Assert.IsTrue(rogue.HasCondition(CatalogFind.Condition(catalog, "hide")));
            CollectionAssert.DoesNotContain(hiddenFoes, rogue.Uid);
            Assert.IsNotNull(hiddenPlan);
            Assert.AreNotEqual(rogue.Cell, hiddenPlan.target);

            // When
            world.Ready(rogue);
            int attack = world.AbilityIndex(rogue, "attack");
            var revealed = world.Session.TryAbility(rogue.Uid, attack, skirmisher.Cell);
            world.Session.FinishResolve();
            var revealedFoes = world.Session.PlannedFoeUids(skirmisher.Uid);

            // Then
            Assert.IsTrue(revealed.isOk, revealed.fail);
            Assert.IsFalse(rogue.HasCondition(CatalogFind.Condition(catalog, "hide")));
            CollectionAssert.Contains(revealedFoes, rogue.Uid);
        }

        private static void AssertStartingKit(
            GameCatalog catalog,
            PartyModel party,
            string heroId,
            string weaponId,
            string armorId,
            string firstOrbId,
            string secondOrbId)
        {
            ICharacterTemplate partyMember = CatalogFind.Character(catalog, heroId);
            Assert.AreEqual(weaponId, party.EquippedItem(partyMember, EquipmentSlot.Weapon).Id);
            Assert.AreEqual(armorId, party.EquippedItem(partyMember, EquipmentSlot.Armor).Id);
            Assert.AreEqual(0, partyMember.Abilities.Length);
            Assert.AreEqual(2, party.CharacterOrbs(partyMember).AbilityOrbs.Count);
            Assert.AreEqual(firstOrbId, party.CharacterOrbs(partyMember).AbilityOrbs[0].AbilityOrb.Id);
            Assert.AreEqual(secondOrbId, party.CharacterOrbs(partyMember).AbilityOrbs[1].AbilityOrb.Id);
        }

        private static void AssertObtainable(GameCatalog catalog, string orbId, string abilityId)
        {
            Assert.IsTrue(CatalogFind.Item(catalog, orbId) != null, orbId);
            Assert.AreEqual(abilityId, CatalogFind.Item(catalog, orbId).GrantedAbility.Id);
            Assert.IsTrue(CatalogFind.Ability(catalog, abilityId) != null, abilityId);
        }

        private static Condition FindCondition(Tactics.Runtime.Domain.Characters.Character character, string templateId)
        {
            for (int i = 0; i < character.Conditions.Count; i++)
            {
                if (character.Conditions[i].TemplateId == templateId)
                {
                    return character.Conditions[i];
                }
            }

            return null;
        }
    }
}
