using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Tests.EditMode.Party;
using UnityEditor;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Campsite
{
    public class CampsiteRestTests
    {
        [Test]
        public void GivenCharacterMissing10Health_WhenPartyRestsAtCampsite_ThenCharacterRecovers5Health()
        {
            this.AssertRestRecoveredHealth(10, 5);
        }

        [Test]
        public void GivenCharacterMissing1Health_WhenPartyRestsAtCampsite_ThenCharacterRecovers1Health()
        {
            this.AssertRestRecoveredHealth(1, 1);
        }

        [Test]
        public void GivenCharacterMissing3Health_WhenPartyRestsAtCampsite_ThenCharacterRecovers2Health()
        {
            this.AssertRestRecoveredHealth(3, 2);
        }

        [Test]
        public void GivenCharacterMissing2Health_WhenPartyRestsAtCampsite_ThenCharacterRecovers1Health()
        {
            this.AssertRestRecoveredHealth(2, 1);
        }

        [Test]
        public void GivenCharacterAtFullHealth_WhenPartyRestsAtCampsite_ThenCharacterStaysAtFullHealth()
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsite();
            int maxHealth = fixture.Party.Evaluate(fixture.PartyMember).MaxHealth;

            // When
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);

            // Then
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int restedHealth));
            Assert.AreEqual(maxHealth, restedHealth);
        }

        [Test]
        public void GivenKilledCharacter_WhenPartyRestsAtCampsite_ThenCharacterStaysKilled()
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsite();
            fixture.Party.RecordCarriedHealth(fixture.PartyMember, 0);

            // When
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);

            // Then
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int restedHealth));
            Assert.AreEqual(0, restedHealth);
        }

        [Test]
        public void GivenRemovedKilledCharacter_WhenPartyRests_ThenCharacterDoesNotReturnToTheParty()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            party.RecordCarriedHealth(rowan, 0);
            party.RemoveKilledMembers();
            int remaining = party.PartyMembers.Count;

            // When
            party.Rest();

            // Then
            Assert.AreEqual(remaining, party.PartyMembers.Count);
            CollectionAssert.DoesNotContain(party.PartyMembers, rowan);
        }

        [Test]
        public void GivenCampsiteDoor_WhenChosen_ThenRestStarts()
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsite();

            // When
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);

            // Then
            Assert.IsNotNull(fixture.Session.Adventure.CurrentCampsite);
            Assert.IsTrue(fixture.Session.IsAtCampsite);
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int restedHealth));
            Assert.AreEqual(fixture.Party.Evaluate(fixture.PartyMember).MaxHealth, restedHealth);
        }

        [Test]
        public void GivenRestIsFinished_WhenPlayerContinues_ThenTwoDoorsAppear()
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsite();
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);
            Assert.IsNotNull(fixture.Session.Adventure.CurrentCampsite);

            // When
            fixture.Session.ContinueAfterRest();

            // Then
            Assert.IsNull(fixture.Session.Adventure.CurrentCampsite);
            Assert.IsTrue(fixture.Session.Adventure.IsAtOutset);
            Assert.AreEqual(2, fixture.Session.Adventure.Doors.Count);
        }

        [Test]
        public void GivenRestLeftMissingHealth_WhenNextSkirmishStarts_ThenCharacterStartsAtPostRestHealth()
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsite();
            int maxHealth = fixture.Party.Evaluate(fixture.PartyMember).MaxHealth;
            Assert.Greater(maxHealth, 10);
            fixture.Party.RecordCarriedHealth(fixture.PartyMember, maxHealth - 10);
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int postRestHealth));
            Assert.AreEqual(maxHealth - 10 + 5, postRestHealth);
            fixture.Session.ContinueAfterRest();
            int skirmishDoor = CampsiteRestFixture.AdvanceUntilSkirmishDoor(fixture.Session);

            // When
            fixture.Session.ChooseDoor(skirmishDoor);

            // Then
            Assert.IsTrue(fixture.Session.IsCombatEncounterInProgress);
            CombatSession combat = fixture.Session.Adventure.CurrentCombat;
            CharacterSnapshot snapshot = CampsiteRestFixture.PartySnapshot(combat, fixture.PartyMember);
            Assert.AreEqual(postRestHealth, snapshot.Health);
            Assert.AreEqual(maxHealth, snapshot.MaxHealth);
        }

        [Test]
        public void GivenRestLeftMissingHealth_WhenAdventureEndsAndPartyReturnsToTown_ThenRemainingPartyMembersAreAtFullHealth()
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsite();
            int maxHealth = fixture.Party.Evaluate(fixture.PartyMember).MaxHealth;
            Assert.Greater(maxHealth, 10);
            fixture.Party.RecordCarriedHealth(fixture.PartyMember, maxHealth - 10);
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int postRestHealth));
            Assert.AreEqual(maxHealth - 10 + 5, postRestHealth);
            fixture.Session.ContinueAfterRest();
            CampsiteRestFixture.CompleteQuest(fixture.Session);
            Assert.IsTrue(fixture.Session.Adventure.IsOver);

            // When
            fixture.Session.ReturnToTown();

            // Then
            Assert.Greater(fixture.Party.PartyMembers.Count, 0);
            for (int i = 0; i < fixture.Party.PartyMembers.Count; i++)
            {
                ICharacterTemplate remaining = fixture.Party.PartyMembers[i];
                Assert.IsFalse(fixture.Party.TryGetCarriedHealth(remaining, out _));
                Assert.AreEqual(
                    fixture.Party.Evaluate(remaining).MaxHealth,
                    fixture.Session.OutfitHealth(remaining));
            }
        }

        [Test]
        public void GivenRestLeftMissingHealth_WhenPlayerUsesHealthConsumableAtCampsite_ThenHealthRisesFromPostRestAmount()
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsiteWithPotion();
            IItemTemplate potion = CatalogFind.Item(fixture.Session.Catalog, "health_potion");
            int maxHealth = fixture.Party.Evaluate(fixture.PartyMember).MaxHealth;
            Assert.Greater(maxHealth, 10);
            fixture.Party.RecordCarriedHealth(fixture.PartyMember, maxHealth - 10);
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int postRestHealth));
            Assert.AreEqual(maxHealth - 10 + 5, postRestHealth);
            Assert.Less(postRestHealth, maxHealth);

            // When
            CompatibilityResult useResult = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, potion);

            // Then
            Assert.IsTrue(useResult.IsCompatible, useResult.Reason);
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int healthAfterPotion));
            Assert.Greater(healthAfterPotion, postRestHealth);
            Assert.LessOrEqual(healthAfterPotion, maxHealth);
        }

        [Test]
        public void GivenRestLeftMissingHealth_WhenPartySetupOpensAtCampsite_ThenHealthBarShowsCurrentHealthAndMaximumHealth()
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsite();
            int maxHealth = fixture.Party.Evaluate(fixture.PartyMember).MaxHealth;
            Assert.Greater(maxHealth, 10);
            fixture.Party.RecordCarriedHealth(fixture.PartyMember, maxHealth - 10);
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);
            int postRestHealth = maxHealth - 10 + 5;

            VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
            Assert.IsNotNull(tree);
            TemplateContainer clone = tree.CloneTree();
            VisualElement partyBuild = clone.Q("party-build");
            Assert.IsNotNull(partyBuild);
            var view = new PartyLoadoutView(partyBuild, null, null, null);

            // When
            view.Show(fixture.Session.Catalog, fixture.Party, fixture.Session);
            view.Refresh();

            // Then
            Assert.IsTrue(fixture.Session.IsAtCampsite);
            VisualElement resourceBars = partyBuild.Q("build-resource-bars");
            Assert.IsNotNull(resourceBars);
            Assert.Greater(resourceBars.childCount, 0);
            Label healthCaption = resourceBars[0].Q<Label>(className: "build-resource-label");
            Label healthValue = resourceBars[0].Q<Label>(className: "build-resource-value");
            Assert.IsNotNull(healthCaption);
            Assert.AreEqual("Health", healthCaption.text);
            Assert.IsNotNull(healthValue);
            Assert.AreEqual(postRestHealth + " / " + maxHealth, healthValue.text);
        }

        private void AssertRestRecoveredHealth(int missingHealth, int recoveredHealth)
        {
            // Given
            CampsiteRestFixture fixture = CampsiteRestFixture.EmbarkOfferingCampsite();
            int maxHealth = fixture.Party.Evaluate(fixture.PartyMember).MaxHealth;
            Assert.Greater(maxHealth, missingHealth);
            int currentHealth = maxHealth - missingHealth;
            fixture.Party.RecordCarriedHealth(fixture.PartyMember, currentHealth);

            // When
            fixture.Session.ChooseDoor(fixture.CampsiteDoor);

            // Then
            Assert.IsNotNull(fixture.Session.Adventure.CurrentCampsite);
            Assert.IsTrue(fixture.Party.TryGetCarriedHealth(fixture.PartyMember, out int restedHealth));
            Assert.AreEqual(currentHealth + recoveredHealth, restedHealth);
        }

        private sealed class CampsiteRestFixture
        {
            private CampsiteRestFixture(GameSession session, ICharacterTemplate partyMember, int campsiteDoor)
            {
                this.Session = session;
                this.PartyMember = partyMember;
                this.CampsiteDoor = campsiteDoor;
            }

            public GameSession Session { get; }

            public ICharacterTemplate PartyMember { get; }

            public int CampsiteDoor { get; }

            public PartyModel Party => this.Session.Party;

            public static CampsiteRestFixture EmbarkOfferingCampsite()
            {
                return Embark(false);
            }

            public static CampsiteRestFixture EmbarkOfferingCampsiteWithPotion()
            {
                return Embark(true);
            }

            private static CampsiteRestFixture Embark(bool takePotion)
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                if (takePotion)
                {
                    IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
                    Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
                }

                session.Embark();
                int campsiteDoor = FirstCampsiteDoor(session);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                return new CampsiteRestFixture(session, partyMember, campsiteDoor);
            }

            public static int AdvanceUntilSkirmishDoor(GameSession session)
            {
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    if (session.IsAtCampsite)
                    {
                        session.ContinueAfterRest();
                    }

                    if (session.Adventure.IsAtOutset)
                    {
                        int door = FirstSkirmishDoorOrMissing(session);
                        if (door >= 0)
                        {
                            return door;
                        }

                        int campsiteDoor = FirstCampsiteDoorOrMissing(session);
                        Assert.GreaterOrEqual(campsiteDoor, 0, "The Outset offered neither a Skirmish nor a Campsite.");
                        session.ChooseDoor(campsiteDoor);
                    }
                }

                Assert.Fail("The Outset did not offer a Skirmish.");
                return 0;
            }

            public static CharacterSnapshot PartySnapshot(CombatSession combat, ICharacterTemplate partyMember)
            {
                Assert.IsNotNull(combat);
                for (int i = 0; i < combat.PartyMemberUids.Count; i++)
                {
                    Character character = combat.Characters[combat.PartyMemberUids[i]];
                    if (character != null && character.Template != null && character.Template.Id == partyMember.Id)
                    {
                        return combat.Snapshot(combat.PartyMemberUids[i]);
                    }
                }

                Assert.Fail("The Skirmish did not spawn " + partyMember.DisplayName + ".");
                return default;
            }

            public static void CompleteQuest(GameSession session)
            {
                for (int step = 0; step < 40 && !session.Adventure.IsOver; step++)
                {
                    if (session.IsAtCampsite)
                    {
                        session.ContinueAfterRest();
                        continue;
                    }

                    if (session.IsAwaitingOutfit)
                    {
                        session.ContinueAfterOutfit();
                        continue;
                    }

                    if (session.IsCombatEncounterInProgress)
                    {
                        session.CompleteCombatEncounter(true);
                        continue;
                    }

                    if (session.Adventure.IsAtOutset)
                    {
                        int skirmishDoor = FirstSkirmishDoorOrMissing(session);
                        if (skirmishDoor >= 0)
                        {
                            session.ChooseDoor(skirmishDoor);
                            continue;
                        }

                        int campsiteDoor = FirstCampsiteDoorOrMissing(session);
                        Assert.GreaterOrEqual(campsiteDoor, 0, "The Outset offered neither a Skirmish nor a Campsite.");
                        session.ChooseDoor(campsiteDoor);
                    }
                }

                Assert.IsTrue(session.Adventure.IsOver, "The Adventure did not end after the Quest Skirmishes.");
            }

            private static GameSession CreateSessionOfferingCampsite(GameCatalog catalog)
            {
                for (int seed = 1; seed <= 80; seed++)
                {
                    var random = new System.Random(seed);
                    var session = new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive)));
                    session.Embark();
                    if (FirstCampsiteDoorOrMissing(session) < 0)
                    {
                        continue;
                    }

                    var replay = new System.Random(seed);
                    return new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => replay.Next(minInclusive, maxExclusive)));
                }

                Assert.Fail("No seed offered a Campsite door.");
                return null;
            }

            private static int FirstCampsiteDoor(GameSession session)
            {
                int door = FirstCampsiteDoorOrMissing(session);
                Assert.GreaterOrEqual(door, 0, "The Outset did not offer a Campsite.");
                return door;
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

            private static int FirstSkirmishDoorOrMissing(GameSession session)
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
        }
    }
}
