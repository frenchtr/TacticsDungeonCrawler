using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Tests.EditMode.Party;

namespace Tactics.Tests.EditMode.CarryOver
{
    public class ManaCarryOverTests
    {
        [Test]
        public void GivenPartyMemberBelowMaximumManaAtSkirmishEnd_WhenNextSkirmishStarts_ThenCharacterStartsAtCarriedMana()
        {
            // Given
            ManaCarryOverFixture fixture = ManaCarryOverFixture.FinishFirstSkirmishWithShortMana();

            // When
            fixture.StartNextSkirmish();
            Character partyMember = fixture.CombatPartyMember();

            // Then
            Assert.AreEqual(fixture.CarriedMana, partyMember.Mana);
            Assert.Less(partyMember.Mana, partyMember.MaxMana);
        }

        [Test]
        public void GivenCarriedPartyManaBelowMaximum_WhenNextCombatStarts_ThenCombatStartDoesNotRefillPartyMana()
        {
            // Given
            ManaCarryOverFixture fixture = ManaCarryOverFixture.FinishFirstSkirmishWithShortMana();

            // When
            fixture.StartNextSkirmish();
            CharacterSnapshot snapshot = fixture.CombatPartySnapshot();

            // Then
            Assert.AreEqual(fixture.CarriedMana, snapshot.Mana);
            Assert.AreNotEqual(snapshot.MaxMana, snapshot.Mana);
        }

        [Test]
        public void GivenCarriedPartyManaBelowMaximum_WhenPlayerWalksToNextStop_ThenCarriedManaStays()
        {
            // Given
            ManaCarryOverFixture fixture = ManaCarryOverFixture.FinishFirstSkirmishWithShortMana();
            fixture.Session.ContinueAfterOutfit();

            // When
            fixture.Session.ChooseDoor(ManaCarryOverFixture.FirstSkirmishDoor(fixture.Session));

            // Then
            Assert.IsTrue(fixture.Session.Party.TryGetCarriedMana(fixture.PartyMember, out int carriedMana));
            Assert.AreEqual(fixture.CarriedMana, carriedMana);
        }

        [Test]
        public void GivenRemainingPartyMembersBelowMaximumMana_WhenRestHappensAtCampsite_ThenThoseMembersAreAtFullMana()
        {
            // Given
            ManaCarryOverFixture fixture = ManaCarryOverFixture.FinishFirstSkirmishWithShortManaAndCampsiteAhead();
            Assert.IsTrue(fixture.Session.Party.TryGetCarriedMana(fixture.PartyMember, out int shortMana));
            Assert.AreEqual(fixture.CarriedMana, shortMana);
            fixture.WalkToCampsite();

            // When
            Assert.IsNotNull(fixture.Session.Adventure.CurrentCampsite);

            // Then
            Assert.IsTrue(fixture.Session.Party.TryGetCarriedMana(fixture.PartyMember, out int restedMana));
            Assert.AreEqual(fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana, restedMana);
        }

        [Test]
        public void GivenRemainingPartyMembersBelowMaximumMana_WhenPartyReturnsToTown_ThenThoseMembersAreAtFullMana()
        {
            // Given
            var session = new GameSession(new GameCatalog(), new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            session.Embark();
            session.ChooseDoor(ManaCarryOverFixture.FirstSkirmishDoor(session));
            ICharacterTemplate partyMemberTemplate = GameSessionPartyFixture.MemberAt(session.Party, 0);
            Character firstCombatMember = ManaCarryOverFixture.FindPartyMember(session.Adventure.CurrentCombat, partyMemberTemplate);
            firstCombatMember.SetMana(4);
            session.CompleteCombatEncounter(false);
            Assert.IsTrue(session.Adventure.IsOver);
            // When
            session.ReturnToTown();
            session.Embark();
            session.ChooseDoor(ManaCarryOverFixture.FirstSkirmishDoor(session));
            Character partyMember = ManaCarryOverFixture.FindPartyMember(session.Adventure.CurrentCombat, partyMemberTemplate);

            // Then
            Assert.AreEqual(partyMember.MaxMana, partyMember.Mana);
        }

        [Test]
        public void GivenLoadoutChangeThatLowersMaximumManaBelowCurrent_WhenLoadoutChangeIsApplied_ThenCurrentManaClampsToNewMaximum()
        {
            // Given
            ManaCarryOverFixture fixture = ManaCarryOverFixture.FinishFirstSkirmishWithShortMana();
            int loweredMaximum = fixture.CarriedMana - 1;
            Assert.Greater(loweredMaximum, 0);

            // When
            fixture.Session.Party.ApplyMaximumManaChange(fixture.PartyMember, loweredMaximum);

            // Then
            Assert.IsTrue(fixture.Session.Party.TryGetCarriedMana(fixture.PartyMember, out int carriedMana));
            Assert.AreEqual(loweredMaximum, carriedMana);
            Assert.AreEqual(loweredMaximum, fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana);
        }

        [Test]
        public void GivenLoadoutChangeThatRaisesMaximumMana_WhenLoadoutChangeIsApplied_ThenCurrentManaStays()
        {
            // Given
            ManaCarryOverFixture fixture = ManaCarryOverFixture.FinishFirstSkirmishWithShortMana();
            int raisedMaximum = fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana + 4;

            // When
            fixture.Session.Party.ApplyMaximumManaChange(fixture.PartyMember, raisedMaximum);

            // Then
            Assert.IsTrue(fixture.Session.Party.TryGetCarriedMana(fixture.PartyMember, out int carriedMana));
            Assert.AreEqual(fixture.CarriedMana, carriedMana);
            Assert.AreEqual(raisedMaximum, fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana);
        }

        [Test]
        public void GivenPartyReadyToEmbark_WhenFirstSkirmishStarts_ThenEveryPartyMemberStartsAtFullMana()
        {
            // Given
            var session = new GameSession(new GameCatalog(), new CombatRandom((minInclusive, maxExclusive) => minInclusive));

            // When
            session.Embark();
            session.ChooseDoor(ManaCarryOverFixture.FirstSkirmishDoor(session));
            CombatSession combat = session.Adventure.CurrentCombat;

            // Then
            Assert.Greater(combat.PartyMemberUids.Count, 0);
            for (int i = 0; i < combat.PartyMemberUids.Count; i++)
            {
                CharacterSnapshot partyMember = combat.Snapshot(combat.PartyMemberUids[i]);
                Assert.AreEqual(partyMember.MaxMana, partyMember.Mana);
            }
        }

        [Test]
        public void GivenEnemyTemplate_WhenLaterCombatOnSameAdventureStarts_ThenEnemyStartsAtFullMana()
        {
            // Given
            ManaCarryOverFixture fixture = ManaCarryOverFixture.FinishFirstSkirmishWithShortMana();

            // When
            fixture.StartNextSkirmish();
            Character enemy = fixture.FirstEnemy();

            // Then
            Assert.Greater(enemy.MaxMana, 0);
            Assert.AreEqual(enemy.MaxMana, enemy.Mana);
        }

        [Test]
        public void GivenCarriedPartyManaBelowMaximum_WhenFirstTurnOfNextCombatStarts_ThenManaRestoresFromCarriedValue()
        {
            // Given
            ManaCarryOverFixture fixture = ManaCarryOverFixture.FinishFirstSkirmishWithShortMana();
            fixture.StartNextSkirmish();
            Character partyMember = fixture.CombatPartyMember();
            int restore = fixture.Session.Adventure.CurrentCombat.Rules.manaTurnRestore;
            int expected = fixture.CarriedMana + restore;
            if (expected > partyMember.MaxMana)
            {
                expected = partyMember.MaxMana;
            }

            // When
            bool began = partyMember.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(3, restore);
            Assert.AreEqual(expected, partyMember.Mana);
            Assert.AreNotEqual(partyMember.MaxMana, fixture.CarriedMana);
        }

        private sealed class ManaCarryOverFixture
        {
            public ManaCarryOverFixture(GameSession session, ICharacterTemplate partyMember, int carriedMana)
            {
                this.Session = session;
                this.PartyMember = partyMember;
                this.CarriedMana = carriedMana;
            }

            public GameSession Session { get; }

            public ICharacterTemplate PartyMember { get; }

            public int CarriedMana { get; }

            public static ManaCarryOverFixture FinishFirstSkirmishWithShortMana()
            {
                var session = new GameSession(new GameCatalog(), new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                Assert.Greater(combatMember.MaxMana, 4);
                int shortMana = 4;
                combatMember.SetMana(shortMana);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                Assert.IsTrue(session.Party.TryGetCarriedMana(partyMember, out int carriedMana));
                Assert.AreEqual(shortMana, carriedMana);
                return new ManaCarryOverFixture(session, partyMember, shortMana);
            }

            public static ManaCarryOverFixture FinishFirstSkirmishWithShortManaAndCampsiteAhead()
            {
                for (int seed = 1; seed <= 80; seed++)
                {
                    GameSession session = CreateSeededSession(seed);
                    session.Embark();
                    int skirmishDoor = FirstSkirmishDoorOrMissing(session);
                    if (skirmishDoor < 0)
                    {
                        continue;
                    }

                    session.ChooseDoor(skirmishDoor);
                    ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                    Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                    if (combatMember.MaxMana <= 4)
                    {
                        continue;
                    }

                    combatMember.SetMana(4);
                    session.CompleteCombatEncounter(true);
                    if (!session.IsAwaitingOutfit)
                    {
                        continue;
                    }

                    session.ContinueAfterOutfit();
                    if (FirstCampsiteDoorOrMissing(session) < 0)
                    {
                        continue;
                    }

                    GameSession replay = CreateSeededSession(seed);
                    replay.Embark();
                    replay.ChooseDoor(FirstSkirmishDoor(replay));
                    ICharacterTemplate replayMember = GameSessionPartyFixture.MemberAt(replay.Party, 0);
                    Character replayCombatMember = FindPartyMember(replay.Adventure.CurrentCombat, replayMember);
                    replayCombatMember.SetMana(4);
                    replay.CompleteCombatEncounter(true);
                    Assert.IsTrue(replay.IsAwaitingOutfit);
                    Assert.IsTrue(replay.Party.TryGetCarriedMana(replayMember, out int carriedMana));
                    Assert.AreEqual(4, carriedMana);
                    return new ManaCarryOverFixture(replay, replayMember, 4);
                }

                Assert.Fail("No seed offered a Campsite after the first Skirmish.");
                return null;
            }

            private static GameSession CreateSeededSession(int seed)
            {
                var random = new System.Random(seed);
                return new GameSession(
                    new GameCatalog(),
                    new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive)));
            }

            public void StartNextSkirmish()
            {
                this.Session.ContinueAfterOutfit();
                this.ChooseSkirmishAvoidingRest();
                Assert.IsTrue(this.Session.IsCombatEncounterInProgress);
            }

            public void WalkToCampsite()
            {
                this.Session.ContinueAfterOutfit();
                for (int step = 0; step < 8; step++)
                {
                    int campsiteDoor = FirstCampsiteDoorOrMissing(this.Session);
                    if (campsiteDoor >= 0)
                    {
                        this.Session.ChooseDoor(campsiteDoor);
                        return;
                    }

                    this.Session.ChooseDoor(FirstSkirmishDoor(this.Session));
                    this.Session.CompleteCombatEncounter(true);
                    if (this.Session.Adventure.IsOver)
                    {
                        break;
                    }

                    this.Session.ContinueAfterOutfit();
                }

                Assert.Fail("The Adventure did not reach a Campsite.");
            }

            public Character CombatPartyMember()
            {
                return FindPartyMember(this.Session.Adventure.CurrentCombat, this.PartyMember);
            }

            public CharacterSnapshot CombatPartySnapshot()
            {
                Character partyMember = this.CombatPartyMember();
                return this.Session.Adventure.CurrentCombat.Snapshot(partyMember.Uid);
            }

            public Character FirstEnemy()
            {
                CombatSession combat = this.Session.Adventure.CurrentCombat;
                Assert.Greater(combat.EnemyUids.Count, 0);
                return combat.Characters[combat.EnemyUids[0]];
            }

            public static int FirstSkirmishDoor(GameSession session)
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

            private void ChooseSkirmishAvoidingRest()
            {
                for (int step = 0; step < 8; step++)
                {
                    int skirmishDoor = FirstSkirmishDoorOrMissing(this.Session);
                    if (skirmishDoor >= 0)
                    {
                        this.Session.ChooseDoor(skirmishDoor);
                        return;
                    }

                    int campsiteDoor = FirstCampsiteDoorOrMissing(this.Session);
                    Assert.GreaterOrEqual(campsiteDoor, 0, "The Outset offered neither a Skirmish nor a Campsite.");
                    this.Session.ChooseDoor(campsiteDoor);
                    this.Session.Party.RecordCarriedMana(this.PartyMember, this.CarriedMana);
                    this.Session.ContinueAfterRest();
                }

                Assert.Fail("The Adventure did not offer a later Skirmish.");
            }

            public static Character FindPartyMember(CombatSession combat, ICharacterTemplate partyMember)
            {
                Assert.IsNotNull(combat);
                for (int i = 0; i < combat.PartyMemberUids.Count; i++)
                {
                    Character character = combat.Characters[combat.PartyMemberUids[i]];
                    if (character != null && character.Template == partyMember)
                    {
                        return character;
                    }
                }

                Assert.Fail("The Combat Encounter is missing that Party member.");
                return null;
            }

            public static int FirstSkirmishDoorOrMissing(GameSession session)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == AdventureStopKind.Skirmish)
                    {
                        return i;
                    }
                }

                return -1;
            }

            private static int FirstCampsiteDoorOrMissing(GameSession session)
            {
                for (int i = 0; i < session.Adventure.Doors.Count; i++)
                {
                    if (session.Adventure.Doors[i].Kind == AdventureStopKind.Campsite)
                    {
                        return i;
                    }
                }

                return -1;
            }
        }
    }
}
