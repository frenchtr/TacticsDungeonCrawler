using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Tests.EditMode.Combat;
using Tactics.Tests.EditMode.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Items
{
    public class ManaPotionTests
    {
        [Test]
        public void GivenCharacterMoreThanEightBelowMaximumMana_WhenManaPotionIsUsed_ThenManaRestoresByEightAndDoesNotRefillToFull()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);
            Assert.Greater(fixture.Character.MaxMana, 8);

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(8, fixture.Character.Mana);
            Assert.Less(fixture.Character.Mana, fixture.Character.MaxMana);
        }

        [Test]
        public void GivenCharacterLessThanEightBelowMaximumMana_WhenManaPotionIsUsed_ThenManaClampsToMaximumMana()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberBelowMaximumBy(3);

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(fixture.Character.MaxMana, fixture.Character.Mana);
        }

        [Test]
        public void GivenActingCharacterInCombatWithEnoughActionPointsAndManaBelowMaximum_WhenManaPotionIsUsed_ThenManaRestoresAndOneActionPointIsSpent()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);
            int actionPointsBefore = fixture.Character.Ap;
            Assert.GreaterOrEqual(actionPointsBefore, 1);

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(8, fixture.Character.Mana);
            Assert.AreEqual(actionPointsBefore - 1, fixture.Character.Ap);
        }

        [Test]
        public void GivenSelectedPartyMemberOnOutfitBeatWithCarriedManaBelowMaximum_WhenManaPotionIsUsed_ThenCarriedManaRestoresAndNoActionPointIsSpent()
        {
            // Given
            OutfitUseFixture fixture = OutfitUseFixture.AdventureOutfitWithShortMana();
            int carriedBefore = fixture.Session.OutfitMana(fixture.PartyMember);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.ManaPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(carriedBefore + 8, fixture.Session.OutfitMana(fixture.PartyMember));
            Assert.IsFalse(fixture.Session.IsCombatEncounterInProgress);
        }

        [Test]
        public void GivenCharacterUsingManaPotion_WhenManaRestores_ThenCurrentManaDoesNotFall()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);
            int manaBefore = fixture.Character.Mana;

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.GreaterOrEqual(fixture.Character.Mana, manaBefore);
        }

        [Test]
        public void GivenCharacterAlreadyAtMaximumMana_WhenManaPotionIsUsed_ThenUseIsLegalAndOverflowIsLost()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberAtMaximumMana();
            int potionsBefore = fixture.Party.AvailableCount(fixture.ManaPotion);

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(fixture.Character.MaxMana, fixture.Character.Mana);
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(fixture.ManaPotion));
        }

        [Test]
        public void GivenCharacterBelowMaximumManaInCombat_WhenManaPotionRestoresMana_ThenAFloatingNumberShowsTheRestoredAmount()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);
            fixture.Character.DrainFloats();
            var floated = new List<string>();
            fixture.World.Session.Floated += cue => floated.Add(cue.text);

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            CollectionAssert.Contains(floated, "+8 Mana");
        }

        [Test]
        public void GivenCharacterAlreadyAtMaximumManaInCombat_WhenManaPotionIsUsed_ThenAFloatingNumberShowsZeroManaRestored()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberAtMaximumMana();
            fixture.Character.DrainFloats();
            var floated = new List<string>();
            fixture.World.Session.Floated += cue => floated.Add(cue.text);

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            CollectionAssert.Contains(floated, "+0 Mana");
        }

        [Test]
        public void GivenCharacterBelowMaximumManaInCombat_WhenManaPotionRestoresMana_ThenTheCombatLogNamesMana()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.IsTrue(LogNamesMana(fixture.World.Session.LogLines));
        }

        [Test]
        public void GivenCharacterAlreadyAtMaximumManaInCombat_WhenManaPotionIsUsed_ThenTheCombatLogDoesNotNameAManaChange()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberAtMaximumMana();

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.IsFalse(LogNamesManaRestore(fixture.World.Session.LogLines));
        }

        [Test]
        public void GivenHealthPotionGreaterHealthPotionAndBandage_WhenThoseItemsAreRead_ThenRestoreAmountsAndActionPointCostsStayUnchanged()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IItemTemplate healthPotion = CatalogFind.Item(catalog, "health_potion");
            IItemTemplate greaterHealthPotion = CatalogFind.Item(catalog, "greater_health_potion");
            IItemTemplate bandage = CatalogFind.Item(catalog, "bandage");

            // Then
            AssertRestoreConsumable(healthPotion, 6);
            AssertRestoreConsumable(greaterHealthPotion, 12);
            AssertRestoreConsumable(bandage, 4);
        }

        [Test]
        public void GivenManaPotionInInventoryDuringCombat_WhenItIsUsed_ThenOneCopyLeavesTheInventory()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);
            int potionsBefore = fixture.Party.AvailableCount(fixture.ManaPotion);
            Assert.Greater(potionsBefore, 0);

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(fixture.ManaPotion));
        }

        [Test]
        public void GivenActingCharacterInCombatWithZeroActionPoints_WhenManaPotionIsUsed_ThenUseIsRejectedAndTheItemStays()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);
            fixture.Character.SetActionPoints(0);
            int potionsBefore = fixture.Party.AvailableCount(fixture.ManaPotion);
            int manaBefore = fixture.Character.Mana;

            // When
            CompatibilityResult result = fixture.UseManaPotion();

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.AreEqual(potionsBefore, fixture.Party.AvailableCount(fixture.ManaPotion));
            Assert.AreEqual(manaBefore, fixture.Character.Mana);
        }

        [Test]
        public void GivenManaPotionShortcutOnActingCharacterActionBar_WhenThatShortcutIsUsedInCombat_ThenManaRestoresAndOneActionPointIsSpent()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);
            Assert.IsTrue(fixture.Party.TryPlaceActionBarItem(fixture.Character.Template, fixture.ManaPotion, 0).IsCompatible);
            int actionPointsBefore = fixture.Character.Ap;

            // When
            CombatCommandResult used = fixture.World.Session.UseItem(fixture.Character.Uid, fixture.ManaPotion);

            // Then
            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.AreEqual(8, fixture.Character.Mana);
            Assert.AreEqual(actionPointsBefore - 1, fixture.Character.Ap);
        }

        [Test]
        public void GivenAdventureOutfitBeat_WhenManaPotionIsUsedOnSelectedPartyMember_ThenOneCopyLeavesTheInventory()
        {
            // Given
            OutfitUseFixture fixture = OutfitUseFixture.AdventureOutfitWithShortMana();
            int potionsBefore = fixture.Session.Party.AvailableCount(fixture.ManaPotion);
            Assert.Greater(potionsBefore, 0);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.ManaPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(potionsBefore - 1, fixture.Session.Party.AvailableCount(fixture.ManaPotion));
        }

        [Test]
        public void GivenOutfitManaRestoreBelowMaximum_WhenNextSkirmishStarts_ThenPartyMemberStartsCombatAtRestoredCarriedMana()
        {
            // Given
            OutfitUseFixture fixture = OutfitUseFixture.AdventureOutfitWithShortMana();
            Assert.IsTrue(fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.ManaPotion).IsCompatible);
            int restoredMana = fixture.Session.OutfitMana(fixture.PartyMember);
            Assert.Less(restoredMana, fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana);

            // When
            fixture.StartNextSkirmish();
            Character partyMember = fixture.CombatPartyMember();

            // Then
            Assert.AreEqual(restoredMana, partyMember.Mana);
        }

        [Test]
        public void GivenCampsiteAndSelectedPartyMemberBelowMaximumMana_WhenManaPotionIsUsed_ThenCarriedManaRestoresWithNoActionPointCost()
        {
            // Given
            OutfitUseFixture fixture = OutfitUseFixture.CampsiteWithShortMana();
            int carriedBefore = fixture.Session.OutfitMana(fixture.PartyMember);

            // When
            CompatibilityResult result = fixture.Session.TryUseOutfitConsumable(fixture.PartyMember, fixture.ManaPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(carriedBefore + 8, fixture.Session.OutfitMana(fixture.PartyMember));
            Assert.IsTrue(fixture.Session.IsAtCampsite);
        }

        [Test]
        public void GivenHealthPotionInCombat_WhenUsedOnCharacterBelowMaximumHealth_ThenHealthStillRestoresBySixAndOneActionPointIsSpent()
        {
            // Given
            CombatUseFixture fixture = CombatUseFixture.ActingPartyMemberWithMana(0);
            fixture.Character.SetHealth(fixture.Character.MaxHealth - 8);
            int healthBefore = fixture.Character.Health;
            int actionPointsBefore = fixture.Character.Ap;
            IItemTemplate healthPotion = CatalogFind.Item(fixture.Catalog, "health_potion");

            // When
            CompatibilityResult result = fixture.World.Session.TryUseConsumable(fixture.Character.Uid, healthPotion);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(healthBefore + 6, fixture.Character.Health);
            Assert.AreEqual(actionPointsBefore - 1, fixture.Character.Ap);
        }

        private static void AssertRestoreConsumable(IItemTemplate item, int amount)
        {
            Assert.IsNotNull(item);
            Assert.AreEqual(1, item.UseActionPoints);
            Assert.AreEqual(1, item.UseEffects.Count);
            Assert.AreEqual(EffectKind.Heal, item.UseEffects[0].Kind);
            Assert.AreEqual(amount, item.UseEffects[0].Min);
            Assert.AreEqual(amount, item.UseEffects[0].Max);
        }

        private static bool LogNamesMana(IReadOnlyList<string> logLines)
        {
            for (int i = 0; i < logLines.Count; i++)
            {
                if (logLines[i] != null && logLines[i].Contains("Mana") && logLines[i].Contains("8"))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool LogNamesManaRestore(IReadOnlyList<string> logLines)
        {
            for (int i = 0; i < logLines.Count; i++)
            {
                if (logLines[i] != null && logLines[i].Contains("restores") && logLines[i].Contains("Mana"))
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class CombatUseFixture
        {
            private CombatUseFixture(GameCatalog catalog, PartyModel party, CombatTestWorld world, Character character, IItemTemplate manaPotion)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.World = world;
                this.Character = character;
                this.ManaPotion = manaPotion;
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public CombatTestWorld World { get; }

            public Character Character { get; }

            public IItemTemplate ManaPotion { get; }

            public static CombatUseFixture ActingPartyMemberWithMana(int mana)
            {
                CombatUseFixture fixture = CreateActingPartyMember();
                fixture.Character.SetMana(mana);
                return fixture;
            }

            public static CombatUseFixture ActingPartyMemberBelowMaximumBy(int shortage)
            {
                CombatUseFixture fixture = CreateActingPartyMember();
                Assert.Greater(fixture.Character.MaxMana, shortage);
                fixture.Character.SetMana(fixture.Character.MaxMana - shortage);
                return fixture;
            }

            public static CombatUseFixture ActingPartyMemberAtMaximumMana()
            {
                CombatUseFixture fixture = CreateActingPartyMember();
                fixture.Character.SetMana(fixture.Character.MaxMana);
                return fixture;
            }

            public CompatibilityResult UseManaPotion()
            {
                Assert.IsNotNull(this.ManaPotion, "Catalog is missing Mana Potion.");
                return this.World.Session.TryUseConsumable(this.Character.Uid, this.ManaPotion);
            }

            private static CombatUseFixture CreateActingPartyMember()
            {
                var catalog = new GameCatalog();
                PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
                var world = new CombatTestWorld("ridge_watch", catalog, party);
                Character character = BeginPartyTurn(world);
                world.Ready(character);
                world.Session.Select(character.Uid);
                IItemTemplate manaPotion = CatalogFind.Item(catalog, "mana_potion");
                return new CombatUseFixture(catalog, party, world, character, manaPotion);
            }

            private static Character BeginPartyTurn(CombatTestWorld world)
            {
                world.BeginTurns();
                TurnEntry entry = world.AdvanceTurn();
                while (entry != null && entry.side != "party")
                {
                    entry = world.AdvanceTurn();
                }

                Assert.IsNotNull(entry);
                foreach (int uid in world.AliveIn(entry))
                {
                    world.BeginTurnOf(uid);
                }

                world.Session.OnPlayerTurn();
                Character character = world.SelectedCharacter();
                character.SetActionPoints(character.MaxAp);
                return character;
            }
        }

        private sealed class OutfitUseFixture
        {
            private OutfitUseFixture(GameSession session, ICharacterTemplate partyMember, IItemTemplate manaPotion)
            {
                this.Session = session;
                this.PartyMember = partyMember;
                this.ManaPotion = manaPotion;
            }

            public GameSession Session { get; }

            public ICharacterTemplate PartyMember { get; }

            public IItemTemplate ManaPotion { get; }

            public static OutfitUseFixture AdventureOutfitWithShortMana()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                TakeManaPotions(session, catalog);
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                Assert.Greater(combatMember.MaxMana, 8);
                combatMember.SetMana(1);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                Assert.AreEqual(1, session.OutfitMana(partyMember));
                return new OutfitUseFixture(session, partyMember, CatalogFind.Item(catalog, "mana_potion"));
            }

            public static OutfitUseFixture CampsiteWithShortMana()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                TakeManaPotions(session, catalog);
                session.Embark();
                session.ChooseDoor(FirstCampsiteDoor(session));
                Assert.IsNotNull(session.Adventure.CurrentCampsite);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                session.Party.RecordCarriedMana(partyMember, 1);
                Assert.AreEqual(1, session.OutfitMana(partyMember));
                return new OutfitUseFixture(session, partyMember, CatalogFind.Item(catalog, "mana_potion"));
            }

            public void StartNextSkirmish()
            {
                this.Session.ContinueAfterOutfit();
                this.Session.ChooseDoor(FirstSkirmishDoor(this.Session));
                Assert.IsTrue(this.Session.IsCombatEncounterInProgress);
            }

            public Character CombatPartyMember()
            {
                return FindPartyMember(this.Session.Adventure.CurrentCombat, this.PartyMember);
            }

            private static void TakeManaPotions(GameSession session, GameCatalog catalog)
            {
                IItemTemplate manaPotion = CatalogFind.Item(catalog, "mana_potion");
                Assert.IsNotNull(manaPotion, "Catalog is missing Mana Potion.");
                Assert.IsTrue(session.TryTakeFromStash(manaPotion).IsCompatible);
                Assert.IsTrue(session.TryTakeFromStash(manaPotion).IsCompatible);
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
