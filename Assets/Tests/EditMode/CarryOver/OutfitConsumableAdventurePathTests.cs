using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Tests.EditMode.Party;

namespace Tactics.Tests.EditMode.CarryOver
{
    public class OutfitConsumableAdventurePathTests
    {
        [Test]
        public void GivenOutfitBeatAndSelectedPartyMemberBelowMaximumHealth_WhenHealthPotionIsUsed_ThenItemIsSpentAndCarriedHealthRises()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            int potionsBefore = fixture.Session.Party.AvailableCount(fixture.HealthPotion);
            int carriedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);
            Assert.Greater(potionsBefore, 0);
            Assert.Less(carriedBefore, fixture.Session.Party.Evaluate(fixture.PartyMember).MaxHealth);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(potionsBefore - 1, fixture.Session.Party.AvailableCount(fixture.HealthPotion));
            Assert.Greater(fixture.Session.OutfitHealth(fixture.PartyMember), carriedBefore);
        }

        [Test]
        public void GivenOutfitBeat_WhenHealthPotionIsUsed_ThenAdventureOwnsTheConsumableUse()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            IEncounterTemplate leftoverEncounter = fixture.Session.Adventure.CurrentEncounter;
            int potionsBefore = fixture.Session.Party.AvailableCount(fixture.HealthPotion);
            int carriedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);
            Assert.IsNotNull(leftoverEncounter);
            Assert.IsNull(fixture.Session.Adventure.CurrentCombat);

            // When
            CompatibilityResult result = fixture.Session.Adventure.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(potionsBefore - 1, fixture.Session.Party.AvailableCount(fixture.HealthPotion));
            Assert.AreEqual(carriedBefore + 6, fixture.Session.OutfitHealth(fixture.PartyMember));
            Assert.AreSame(leftoverEncounter, fixture.Session.Adventure.CurrentEncounter);
            Assert.IsNull(fixture.Session.Adventure.CurrentCombat);
        }

        [Test]
        public void GivenOutfitBeatAndNoLiveCombatEncounterGrid_WhenHealthPotionIsUsed_ThenItemIsSpentAndCarriedHealthUpdates()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            int potionsBefore = fixture.Session.Party.AvailableCount(fixture.HealthPotion);
            int carriedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);
            Assert.IsNull(fixture.Session.Adventure.CurrentCombat);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(potionsBefore - 1, fixture.Session.Party.AvailableCount(fixture.HealthPotion));
            Assert.AreEqual(carriedBefore + 6, fixture.Session.OutfitHealth(fixture.PartyMember));
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);
        }

        [Test]
        public void GivenOutfitBeatAndCarriedHealthThatWouldOverflowMaximum_WhenHealthPotionIsUsed_ThenCarriedHealthClampsToMaximumHealth()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithHealthShortage(2);
            int maxHealth = fixture.Session.Party.Evaluate(fixture.PartyMember).MaxHealth;
            Assert.AreEqual(maxHealth - 2, fixture.Session.OutfitHealth(fixture.PartyMember));

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(maxHealth, fixture.Session.OutfitHealth(fixture.PartyMember));
        }

        [Test]
        public void GivenOutfitBeatAndSelectedPartyMemberAtMaximumHealth_WhenHealthPotionIsUsed_ThenUseIsLegalHealthStaysAtMaximumAndItemIsSpent()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitAtFullHealth();
            int maxHealth = fixture.Session.Party.Evaluate(fixture.PartyMember).MaxHealth;
            int potionsBefore = fixture.Session.Party.AvailableCount(fixture.HealthPotion);
            Assert.AreEqual(maxHealth, fixture.Session.OutfitHealth(fixture.PartyMember));

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(maxHealth, fixture.Session.OutfitHealth(fixture.PartyMember));
            Assert.AreEqual(potionsBefore - 1, fixture.Session.Party.AvailableCount(fixture.HealthPotion));
        }

        [Test]
        public void GivenOutfitBeat_WhenHealthPotionIsUsed_ThenNoActionPointIsSpent()
        {
            // Given
            OutfitHealthUseFixture unused = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            unused.StartNextSkirmish();
            int expectedActionPoints = unused.CombatPartyMember().Ap;
            Assert.Greater(expectedActionPoints, 0);

            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            Assert.AreEqual(1, fixture.HealthPotion.UseActionPoints);
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);
            Assert.IsNull(fixture.Session.Adventure.CurrentCombat);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            fixture.StartNextSkirmish();
            Assert.AreEqual(expectedActionPoints, fixture.CombatPartyMember().Ap);
        }

        [Test]
        public void GivenOutfitBeat_WhenHealthPotionIsUsedOnSelectedPartyMember_ThenAnotherPartyMemberCarriedHealthStaysUnchanged()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            ICharacterTemplate otherMember = GameSessionPartyFixture.MemberAt(fixture.Session.Party, 1);
            fixture.Session.Party.RecordCarriedHealth(otherMember, 3);
            int selectedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.Greater(fixture.Session.OutfitHealth(fixture.PartyMember), selectedBefore);
            Assert.AreEqual(3, fixture.Session.OutfitHealth(otherMember));
        }

        [Test]
        public void GivenOutfitBeatAndRestoredCarriedHealth_WhenNextSkirmishStarts_ThenPartyMemberStartsCombatAtRestoredCarriedHealth()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            Assert.IsTrue(fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion).IsCompatible);
            int restoredHealth = fixture.Session.OutfitHealth(fixture.PartyMember);
            Assert.Less(restoredHealth, fixture.Session.Party.Evaluate(fixture.PartyMember).MaxHealth);

            // When
            fixture.StartNextSkirmish();
            Character partyMember = fixture.CombatPartyMember();

            // Then
            Assert.AreEqual(restoredHealth, partyMember.Health);
        }

        [Test]
        public void GivenCampsiteAndSelectedPartyMemberBelowMaximumHealth_WhenHealthPotionIsUsed_ThenCarriedHealthRisesItemIsSpentAndNoActionPointIsSpent()
        {
            // Given
            OutfitHealthUseFixture unused = OutfitHealthUseFixture.CampsiteWithShortHealth();
            unused.StartNextSkirmishFromCampsite();
            int expectedActionPoints = unused.CombatPartyMember().Ap;
            Assert.Greater(expectedActionPoints, 0);

            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.CampsiteWithShortHealth();
            int potionsBefore = fixture.Session.Party.AvailableCount(fixture.HealthPotion);
            int carriedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);
            Assert.AreEqual(1, fixture.HealthPotion.UseActionPoints);
            Assert.IsTrue(fixture.Session.IsAtCampsite);
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);
            Assert.IsNull(fixture.Session.Adventure.CurrentCombat);
            Assert.Less(carriedBefore, fixture.Session.Party.Evaluate(fixture.PartyMember).MaxHealth);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(carriedBefore + 6, fixture.Session.OutfitHealth(fixture.PartyMember));
            Assert.AreEqual(potionsBefore - 1, fixture.Session.Party.AvailableCount(fixture.HealthPotion));
            fixture.StartNextSkirmishFromCampsite();
            Assert.AreEqual(expectedActionPoints, fixture.CombatPartyMember().Ap);
        }

        [Test]
        public void GivenKilledCharacter_WhenOutfitConsumableUseIsAttempted_ThenUseIsRejectedAndCharacterStaysKilled()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            fixture.Session.Party.RecordCarriedHealth(fixture.PartyMember, 0);
            int potionsBefore = fixture.Session.Party.AvailableCount(fixture.HealthPotion);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.AreEqual("A Killed Character stays Killed.", result.Reason);
            Assert.AreEqual(0, fixture.Session.OutfitHealth(fixture.PartyMember));
            Assert.AreEqual(potionsBefore, fixture.Session.Party.AvailableCount(fixture.HealthPotion));
        }

        [Test]
        public void GivenOutfitBeatAndNoRemainingConsumableCopy_WhenUseIsAttempted_ThenUseIsRejectedAndCarriedHealthStaysUnchanged()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            while (fixture.Session.Party.AvailableCount(fixture.HealthPotion) > 0)
            {
                Assert.IsTrue(fixture.Session.Party.TryUseItem(fixture.HealthPotion).IsCompatible);
            }

            int carriedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.AreEqual(fixture.HealthPotion.Name + " is not in the Inventory.", result.Reason);
            Assert.AreEqual(carriedBefore, fixture.Session.OutfitHealth(fixture.PartyMember));
        }

        [Test]
        public void GivenOutfitBeatAfterVictory_WhenHealthPotionIsUsed_ThenUseDoesNotStartACombatEncounter()
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealth();
            Assert.IsTrue(fixture.Session.IsAwaitingOutfit);
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.HealthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.IsTrue(fixture.Session.IsAwaitingOutfit);
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);
            Assert.IsNull(fixture.Session.Adventure.CurrentCombat);
        }

        [Test]
        public void GivenGreaterHealthPotionOnOutfitBeat_WhenUsed_ThenCarriedHealthRestoresByTwelveClampedToMaximumHealth()
        {
            this.AssertOutfitRestoreAmount("greater_health_potion", 12);
        }

        [Test]
        public void GivenBandageOnOutfitBeat_WhenUsed_ThenCarriedHealthRestoresByFourClampedToMaximumHealth()
        {
            this.AssertOutfitRestoreAmount("bandage", 4);
        }

        private void AssertOutfitRestoreAmount(string itemId, int amount)
        {
            // Given
            OutfitHealthUseFixture fixture = OutfitHealthUseFixture.AdventureOutfitWithShortHealthAndItem(itemId);
            IItemTemplate item = CatalogFind.Item(fixture.Session.Catalog, itemId);
            int maxHealth = fixture.Session.Party.Evaluate(fixture.PartyMember).MaxHealth;
            int carriedBefore = fixture.Session.OutfitHealth(fixture.PartyMember);
            int expected = carriedBefore + amount;
            if (expected > maxHealth)
            {
                expected = maxHealth;
            }

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, item);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(expected, fixture.Session.OutfitHealth(fixture.PartyMember));
        }

        private sealed class OutfitHealthUseFixture
        {
            private OutfitHealthUseFixture(GameSession session, ICharacterTemplate partyMember, IItemTemplate healthPotion)
            {
                this.Session = session;
                this.PartyMember = partyMember;
                this.HealthPotion = healthPotion;
            }

            public GameSession Session { get; }

            public ICharacterTemplate PartyMember { get; }

            public IItemTemplate HealthPotion { get; }

            public static OutfitHealthUseFixture AdventureOutfitWithShortHealth()
            {
                return AdventureOutfitWithHealthShortage(null, "health_potion");
            }

            public static OutfitHealthUseFixture AdventureOutfitWithHealthShortage(int shortage)
            {
                return AdventureOutfitWithHealthShortage(shortage, "health_potion");
            }

            public static OutfitHealthUseFixture AdventureOutfitAtFullHealth()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                TakeItem(session, catalog, "health_potion", 2);
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                Assert.AreEqual(session.Party.Evaluate(partyMember).MaxHealth, session.OutfitHealth(partyMember));
                return new OutfitHealthUseFixture(session, partyMember, CatalogFind.Item(catalog, "health_potion"));
            }

            public static OutfitHealthUseFixture AdventureOutfitWithShortHealthAndItem(string itemId)
            {
                return AdventureOutfitWithHealthShortage(null, itemId);
            }

            public static OutfitHealthUseFixture CampsiteWithShortHealth()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                TakeItem(session, catalog, "health_potion", 2);
                session.Embark();
                session.ChooseDoor(FirstCampsiteDoor(session));
                Assert.IsNotNull(session.Adventure.CurrentCampsite);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                session.Party.RecordCarriedHealth(partyMember, 1);
                Assert.AreEqual(1, session.OutfitHealth(partyMember));
                return new OutfitHealthUseFixture(session, partyMember, CatalogFind.Item(catalog, "health_potion"));
            }

            public void StartNextSkirmish()
            {
                this.Session.ContinueAfterOutfit();
                this.Session.ChooseDoor(FirstSkirmishDoor(this.Session));
                Assert.IsTrue(this.Session.IsCombatEncounterInProgress);
            }

            public void StartNextSkirmishFromCampsite()
            {
                this.Session.ContinueAfterRest();
                this.Session.ChooseDoor(FirstSkirmishDoor(this.Session));
                Assert.IsTrue(this.Session.IsCombatEncounterInProgress);
            }

            public Character CombatPartyMember()
            {
                return FindPartyMember(this.Session.Adventure.CurrentCombat, this.PartyMember);
            }

            private static OutfitHealthUseFixture AdventureOutfitWithHealthShortage(int? shortage, string itemId)
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                TakeItem(session, catalog, itemId, itemId == "health_potion" ? 2 : 1);
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                int targetHealth = shortage.HasValue ? combatMember.MaxHealth - shortage.Value : 1;
                Assert.Greater(combatMember.MaxHealth, 8);
                Assert.Greater(targetHealth, 0);
                combatMember.SetHealth(targetHealth);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                Assert.AreEqual(targetHealth, session.OutfitHealth(partyMember));
                return new OutfitHealthUseFixture(session, partyMember, CatalogFind.Item(catalog, "health_potion"));
            }

            private static void TakeItem(GameSession session, GameCatalog catalog, string itemId, int copies)
            {
                IItemTemplate item = CatalogFind.Item(catalog, itemId);
                Assert.IsNotNull(item, "Catalog is missing " + itemId + ".");
                for (int i = 0; i < copies; i++)
                {
                    Assert.IsTrue(session.TryTakeFromStash(item).IsCompatible);
                }
            }

            private static Character FindPartyMember(CombatSession combat, ICharacterTemplate partyMember)
            {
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

            private static GameSession CreateSessionOfferingCampsite(GameCatalog catalog)
            {
                for (int seed = 1; seed <= 80; seed++)
                {
                    var random = new System.Random(seed);
                    var session = new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive)));
                    session.Embark();
                    if (FirstCampsiteDoorOrMissing(session) >= 0)
                    {
                        var replay = new System.Random(seed);
                        return new GameSession(
                            catalog,
                            new CombatRandom((minInclusive, maxExclusive) => replay.Next(minInclusive, maxExclusive)));
                    }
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
        }
    }
}
