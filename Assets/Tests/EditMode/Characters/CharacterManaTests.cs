using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Town;
using Tactics.Tests.EditMode.Combat;

namespace Tactics.Tests.EditMode.Characters
{
    public class CharacterManaTests
    {
        [Test]
        public void GivenSpawnedPartyCharacter_WhenCombatSessionStarts_ThenCharacterHasCurrentAndMaximumMana()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            Character partyMember = world.PartyMember("rowan");
            CharacterSnapshot snapshot = world.Session.Snapshot(partyMember.Uid);

            // Then
            Assert.Greater(partyMember.MaxMana, 0);
            Assert.AreEqual(partyMember.MaxMana, partyMember.Mana);
            Assert.AreEqual(partyMember.Mana, snapshot.Mana);
            Assert.AreEqual(partyMember.MaxMana, snapshot.MaxMana);
        }

        [Test]
        public void GivenSpawnedEnemy_WhenCombatSessionStarts_ThenEnemyHasCurrentAndMaximumMana()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            Character enemy = world.Enemy("skirmish_bruiser");
            CharacterSnapshot snapshot = world.Session.Snapshot(enemy.Uid);

            // Then
            Assert.Greater(enemy.MaxMana, 0);
            Assert.AreEqual(enemy.MaxMana, enemy.Mana);
            Assert.AreEqual(enemy.Mana, snapshot.Mana);
            Assert.AreEqual(enemy.MaxMana, snapshot.MaxMana);
        }

        [Test]
        public void GivenCharacterAuthoredWithZeroMaximumMana_WhenCombatSessionStarts_ThenCurrentAndMaximumManaAreZero()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character original = world.PartyMember("rowan");
            var template = new CatalogCharacterTemplate(
                original.Template.Id,
                original.Template.DisplayName,
                original.Template.PresetName,
                original.Template.Roles,
                original.Template.Ai,
                original.Template.Color,
                original.Template.BodyScale,
                original.Template.BaseHealth,
                0,
                original.Template.Power,
                original.Template.Toughness,
                original.Template.Speed,
                original.Template.Armor,
                original.Template.MoveRange,
                original.Template.Initiative,
                original.Template.AttackRange,
                original.Template.Equipment,
                original.Template.Conditions,
                original.Template.StartingAbilityOrbs,
                original.Template.Abilities);

            // When
            Character spawned = template.Create(new CharacterSpawn(
                original.Uid,
                original.Side,
                original.Cell,
                world.Session.Rules,
                world.Session.Encounter,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                world.Session.Catalog));
            world.Session.Characters[original.Uid] = spawned;
            CharacterSnapshot snapshot = world.Session.Snapshot(spawned.Uid);

            // Then
            Assert.AreEqual(0, spawned.MaxMana);
            Assert.AreEqual(0, spawned.Mana);
            Assert.AreEqual(0, snapshot.MaxMana);
            Assert.AreEqual(0, snapshot.Mana);
        }

        [Test]
        public void GivenCasterAndMartialPresets_WhenMaximumManaIsRead_ThenCastersAreHigherAndEveryPresetIsAboveZero()
        {
            // Given
            string[] casters = { "Mage", "Cleric", "Hexer", "Bard" };
            string[] martials = { "Guardian", "Monk", "Bloodreaver", "Rogue", "Ranger", "Warden" };

            // When
            int lowestCaster = LowestMaxMana(casters);
            int highestMartial = HighestMaxMana(martials);

            // Then
            Assert.Greater(lowestCaster, 0);
            Assert.Greater(HighestMaxMana(martials), 0);
            Assert.Greater(lowestCaster, highestMartial);
        }

        [Test]
        public void GivenGeneratedRecruitFromEachPreset_WhenRecruitTemplateIsRead_ThenMaximumManaMatchesThatPreset()
        {
            // Given
            var session = new GameSession(new GameCatalog(), new CombatRandom((minInclusive, maxExclusive) => minInclusive));

            // When
            IReadOnlyList<ICharacterTemplate> partyMembers = session.Party.PartyMembers;

            // Then
            var seenPresets = new HashSet<string>();
            Assert.Greater(partyMembers.Count, 0);
            for (int i = 0; i < partyMembers.Count; i++)
            {
                ICharacterTemplate recruit = partyMembers[i];
                RecruitPreset preset = FindPreset(recruit.PresetName);
                Assert.AreEqual(preset.MaxMana, recruit.MaxMana);
                Assert.Greater(recruit.MaxMana, 0);
                seenPresets.Add(preset.Name);
            }

            IReadOnlyList<RecruitOffer> offers = session.ListRecruits();
            for (int i = 0; i < offers.Count; i++)
            {
                ICharacterTemplate recruit = offers[i].Character;
                RecruitPreset preset = FindPreset(recruit.PresetName);
                Assert.AreEqual(preset.MaxMana, recruit.MaxMana);
                seenPresets.Add(preset.Name);
            }

            Assert.AreEqual(RecruitPresets.All.Length, seenPresets.Count);
        }

        [Test]
        public void GivenEnemyTemplate_WhenEnemyStartsCombat_ThenCurrentManaEqualsTemplateMaximumMana()
        {
            // Given
            var catalog = new GameCatalog();
            ICharacterTemplate template = CatalogFind.Character(catalog, "skirmish_bruiser");
            var world = new CombatTestWorld("ridge_watch", catalog, StartingPartyFixture.CreateOutfitted(catalog));

            // When
            Character enemy = world.Enemy("skirmish_bruiser");

            // Then
            Assert.AreEqual(8, template.MaxMana);
            Assert.AreEqual(template.MaxMana, enemy.MaxMana);
            Assert.AreEqual(enemy.MaxMana, enemy.Mana);
        }

        [Test]
        public void GivenPartyReadyToEmbark_WhenEmbarkStartsAdventure_ThenEveryPartyMemberIsAtFullMana()
        {
            // Given
            var session = new GameSession(new GameCatalog(), new CombatRandom((minInclusive, maxExclusive) => minInclusive));

            // When
            session.Embark();
            session.ChooseDoor(FirstSkirmishDoor(session));
            CombatSession combat = session.Adventure.CurrentCombat;

            // Then
            Assert.IsTrue(session.IsCombatEncounterInProgress);
            Assert.Greater(combat.PartyMemberUids.Count, 0);
            for (int i = 0; i < combat.PartyMemberUids.Count; i++)
            {
                CharacterSnapshot partyMember = combat.Snapshot(combat.PartyMemberUids[i]);
                Assert.Greater(partyMember.MaxMana, 0);
                Assert.AreEqual(partyMember.MaxMana, partyMember.Mana);
            }
        }

        [Test]
        public void GivenCharacterBelowMaximumMana_WhenTurnStarts_ThenManaRestoresByAuthoredAmountClampedToMaximum()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character partyMember = world.PartyMember("alden");
            int restore = world.Session.Rules.manaTurnRestore;
            partyMember.SetMana(partyMember.MaxMana - 1);

            // When
            bool began = partyMember.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(3, restore);
            Assert.AreEqual(partyMember.MaxMana, partyMember.Mana);
        }

        [Test]
        public void GivenFirstTurnOfCombat_WhenCharacterTurnStarts_ThenManaRestoresByAuthoredAmountBeforeActing()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.BeginTurns();
            TurnEntry entry = world.AdvanceTurn();
            Character first = world.Session.Characters[world.AliveIn(entry)[0]];
            int restore = world.Session.Rules.manaTurnRestore;
            first.SetMana(4);

            // When
            foreach (int uid in world.AliveIn(entry))
            {
                world.BeginTurnOf(uid);
            }

            CharacterSnapshot snapshot = world.Session.Snapshot(first.Uid);

            // Then
            Assert.AreEqual(3, restore);
            Assert.AreEqual(7, first.Mana);
            Assert.AreEqual(first.Mana, snapshot.Mana);
            Assert.IsFalse(first.IsDone);
        }

        [Test]
        public void GivenStunnedCharacterBelowMaximumMana_WhenTurnStarts_ThenManaStillRestoresByAuthoredAmount()
        {
            // Given
            var catalog = new GameCatalog();
            var world = new CombatTestWorld("ridge_watch", catalog, StartingPartyFixture.CreateOutfitted(catalog));
            Character partyMember = world.PartyMember("alden");
            int restore = world.Session.Rules.manaTurnRestore;
            partyMember.SetMana(5);
            partyMember.AddCondition(CatalogFind.Condition(catalog, "stun"), 1, 0, 2);

            // When
            bool began = partyMember.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.IsTrue(partyMember.IsStunnedNow);
            Assert.AreEqual(5 + restore, partyMember.Mana);
        }

        [Test]
        public void GivenCharacterAlreadyAtMaximumMana_WhenTurnStarts_ThenCurrentManaStaysAtMaximum()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character partyMember = world.PartyMember("nyx");
            Assert.AreEqual(partyMember.MaxMana, partyMember.Mana);

            // When
            partyMember.BeginTurn(true);

            // Then
            Assert.AreEqual(partyMember.MaxMana, partyMember.Mana);
        }

        [Test]
        public void GivenCharacterBelowMaximumMana_WhenTurnStartRestoresMana_ThenFloatingNumberShowsRestoredAmount()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character partyMember = world.PartyMember("rowan");
            partyMember.DrainFloats();
            partyMember.SetMana(2);

            // When
            partyMember.BeginTurn(true);
            List<FloatCue> floats = partyMember.DrainFloats();

            // Then
            Assert.AreEqual(5, partyMember.Mana);
            Assert.IsTrue(floats.Exists(cue => cue.text == "+3 Mana"));
        }

        private static int LowestMaxMana(string[] presetNames)
        {
            int lowest = int.MaxValue;
            for (int i = 0; i < presetNames.Length; i++)
            {
                int maxMana = FindPreset(presetNames[i]).MaxMana;
                if (maxMana < lowest)
                {
                    lowest = maxMana;
                }
            }

            return lowest;
        }

        private static int HighestMaxMana(string[] presetNames)
        {
            int highest = 0;
            for (int i = 0; i < presetNames.Length; i++)
            {
                int maxMana = FindPreset(presetNames[i]).MaxMana;
                if (maxMana > highest)
                {
                    highest = maxMana;
                }
            }

            return highest;
        }

        private static RecruitPreset FindPreset(string presetName)
        {
            for (int i = 0; i < RecruitPresets.All.Length; i++)
            {
                if (RecruitPresets.All[i].Name == presetName)
                {
                    return RecruitPresets.All[i];
                }
            }

            Assert.Fail("No Preset named " + presetName + ".");
            return null;
        }

        private static int FirstSkirmishDoor(GameSession session)
        {
            for (int i = 0; i < session.Adventure.Doors.Count; i++)
            {
                if (session.Adventure.Doors[i].Kind == AdventureStopKind.Skirmish)
                {
                    return i;
                }
            }

            Assert.Fail("The Outset did not offer a Skirmish.");
            return 0;
        }
    }
}
