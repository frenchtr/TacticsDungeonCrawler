using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class LoadoutManaItemTests
    {
        [Test]
        public void GivenCharacterWithNoMaximumManaEquipment_WhenWellspringCharmIsEquipped_ThenEvaluatedMaximumManaRisesBySix()
        {
            // Given
            LoadoutManaFixture fixture = LoadoutManaFixture.PrepareParty();
            int maximumBefore = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;

            // When
            CompatibilityResult equipped = fixture.EquipCharm();

            // Then
            Assert.IsTrue(equipped.IsCompatible, equipped.Reason);
            Assert.AreEqual(maximumBefore + 6, fixture.Party.Evaluate(fixture.PartyMember).MaxMana);
        }

        [Test]
        public void GivenCharacterWithNoMaximumManaPassiveOrb_WhenWellspringIsEquipped_ThenEvaluatedMaximumManaRisesBySix()
        {
            // Given
            LoadoutManaFixture fixture = LoadoutManaFixture.PrepareParty();
            int maximumBefore = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;

            // When
            CompatibilityResult equipped = fixture.EquipWellspring();

            // Then
            Assert.IsTrue(equipped.IsCompatible, equipped.Reason);
            Assert.AreEqual(maximumBefore + 6, fixture.Party.Evaluate(fixture.PartyMember).MaxMana);
        }

        [Test]
        public void GivenWellspringCharmAndWellspringEquipped_WhenLoadoutIsEvaluated_ThenMaximumManaRisesByTwelve()
        {
            // Given
            LoadoutManaFixture fixture = LoadoutManaFixture.PrepareParty();
            int maximumBefore = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;
            Assert.IsTrue(fixture.EquipCharm().IsCompatible);
            Assert.IsTrue(fixture.EquipWellspring().IsCompatible);

            // When
            int maximumMana = fixture.Party.Evaluate(fixture.PartyMember).MaxMana;

            // Then
            Assert.AreEqual(maximumBefore + 12, maximumMana);
        }

        [Test]
        public void GivenWellspringCharmEquippedAndCurrentManaAboveUnequippedMaximum_WhenWellspringCharmIsUnequipped_ThenCurrentManaClampsToTheNewMaximum()
        {
            // Given
            AdventureManaFixture fixture = AdventureManaFixture.OutfitAfterShortMana();
            int unequippedMaximum = fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana;
            Assert.IsTrue(fixture.EquipCharm().IsCompatible);
            int raisedCurrent = unequippedMaximum + 3;
            fixture.Session.Party.RecordCarriedMana(fixture.PartyMember, raisedCurrent);
            Assert.Less(raisedCurrent, fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana);

            // When
            CompatibilityResult unequipped = fixture.Session.Party.TryUnequip(fixture.PartyMember, EquipmentSlot.Accessory);

            // Then
            Assert.IsTrue(unequipped.IsCompatible, unequipped.Reason);
            Assert.IsTrue(fixture.Session.Party.TryGetCarriedMana(fixture.PartyMember, out int carriedMana));
            Assert.AreEqual(unequippedMaximum, carriedMana);
            Assert.AreEqual(unequippedMaximum, fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana);
        }

        [Test]
        public void GivenCurrentManaBelowMaximum_WhenWellspringCharmOrWellspringIsEquipped_ThenCurrentManaStaysWhereItIs()
        {
            // Given
            AdventureManaFixture charmFixture = AdventureManaFixture.OutfitAfterShortMana();
            AdventureManaFixture wellspringFixture = AdventureManaFixture.OutfitAfterShortMana();

            // When
            Assert.IsTrue(charmFixture.EquipCharm().IsCompatible);
            Assert.IsTrue(wellspringFixture.EquipWellspring().IsCompatible);

            // Then
            Assert.IsTrue(charmFixture.Session.Party.TryGetCarriedMana(charmFixture.PartyMember, out int charmMana));
            Assert.AreEqual(charmFixture.CarriedMana, charmMana);
            Assert.Greater(charmFixture.Session.Party.Evaluate(charmFixture.PartyMember).MaxMana, charmMana);
            Assert.IsTrue(wellspringFixture.Session.Party.TryGetCarriedMana(wellspringFixture.PartyMember, out int wellspringMana));
            Assert.AreEqual(wellspringFixture.CarriedMana, wellspringMana);
            Assert.Greater(wellspringFixture.Session.Party.Evaluate(wellspringFixture.PartyMember).MaxMana, wellspringMana);
        }

        [Test]
        public void GivenCharacterWhoUnequipsWellspringAfterCurrentManaSitsAboveUnequippedMaximum_WhenNextSkirmishStarts_ThenCharacterStartsAtClampedCarriedManaAndLowerMaximumMana()
        {
            // Given
            AdventureManaFixture fixture = AdventureManaFixture.OutfitAfterShortMana();
            int unequippedMaximum = fixture.Session.Party.Evaluate(fixture.PartyMember).MaxMana;
            Assert.IsTrue(fixture.EquipWellspring().IsCompatible);
            fixture.Session.Party.RecordCarriedMana(fixture.PartyMember, unequippedMaximum + 3);
            Assert.IsTrue(fixture.Session.Party.TryUnequipPassiveOrb(fixture.PartyMember, fixture.Wellspring).IsCompatible);

            // When
            fixture.StartNextSkirmish();
            Character partyMember = fixture.CombatPartyMember();

            // Then
            Assert.AreEqual(unequippedMaximum, partyMember.Mana);
            Assert.AreEqual(unequippedMaximum, partyMember.MaxMana);
        }

        [Test]
        public void GivenExistingEquipmentPassiveOrbsSupportOrbsAndAbilities_WhenThoseItemsAndAbilitiesAreRead_ThenTheirCurrentStatsGrantsCostsAndRequiresStayUnchanged()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IItemTemplate sageCirclet = CatalogFind.Item(catalog, "sage_circlet");
            IItemTemplate vitality = CatalogFind.Item(catalog, "passive_vitality");
            IItemTemplate reducedCost = CatalogFind.Item(catalog, "support_reduced_cost");
            IItemTemplate manaPotion = CatalogFind.Item(catalog, "mana_potion");
            IAbilityTemplate fireball = CatalogFind.Ability(catalog, "s3_fireball");
            IAbilityTemplate blink = CatalogFind.Ability(catalog, "blink");
            IAbilityTemplate ward = CatalogFind.Ability(catalog, "s2_ward");

            // Then
            Assert.AreEqual(2, sageCirclet.Power);
            Assert.AreEqual(0, sageCirclet.MaxHealth);
            Assert.AreEqual(0, sageCirclet.MaxMana);
            Assert.AreEqual(8, vitality.GrantedCondition.Amount);
            Assert.AreEqual(ConditionGrantKind.MaxHealth, vitality.GrantedCondition.GrantKind);
            Assert.AreEqual(-1, reducedCost.SupportActionPoints);
            Assert.AreEqual(0, reducedCost.SupportManaCost);
            Assert.AreEqual(8, manaPotion.UseEffects[0].Min);
            Assert.AreEqual(10, fireball.ManaCost);
            Assert.AreEqual(4, blink.ManaCost);
            Assert.AreEqual(4, ward.ManaCost);
        }

        [Test]
        public void GivenPrepareInTown_WhenStartingStashIsRead_ThenItHoldsWellspringCharmWellspringAndEfficientCasting()
        {
            // Given
            var session = new GameSession(new GameCatalog(), new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            IItemTemplate charm = CatalogFind.Item(session.Catalog, "wellspring_charm");
            IItemTemplate wellspring = CatalogFind.Item(session.Catalog, "passive_wellspring");
            IItemTemplate efficientCasting = CatalogFind.Item(session.Catalog, "support_efficient_casting");
            IItemTemplate manaPotion = CatalogFind.Item(session.Catalog, "mana_potion");

            // When
            int charmCount = session.Town.Stash.Count(charm);
            int wellspringCount = session.Town.Stash.Count(wellspring);
            int efficientCastingCount = session.Town.Stash.Count(efficientCasting);
            int manaPotionCount = session.Town.Stash.Count(manaPotion);

            // Then
            Assert.AreEqual(1, charmCount);
            Assert.AreEqual(1, wellspringCount);
            Assert.AreEqual(1, efficientCastingCount);
            Assert.AreEqual(2, manaPotionCount);
        }

        private sealed class LoadoutManaFixture
        {
            private LoadoutManaFixture(GameCatalog catalog, PartyModel party, ICharacterTemplate partyMember)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.PartyMember = partyMember;
                this.Charm = CatalogFind.Item(catalog, "wellspring_charm");
                this.Wellspring = CatalogFind.Item(catalog, "passive_wellspring");
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public ICharacterTemplate PartyMember { get; }

            public IItemTemplate Charm { get; }

            public IItemTemplate Wellspring { get; }

            public static LoadoutManaFixture PrepareParty()
            {
                var catalog = new GameCatalog();
                PartyModel party = PartyModel.CreateStartingParty(catalog);
                ICharacterTemplate partyMember = CatalogFind.Character(catalog, "alden");
                var fixture = new LoadoutManaFixture(catalog, party, partyMember);
                Assert.IsTrue(party.TryAddItem(fixture.Charm).IsCompatible);
                Assert.IsTrue(party.TryAddItem(fixture.Wellspring).IsCompatible);
                return fixture;
            }

            public CompatibilityResult EquipCharm()
            {
                return this.Party.TryEquip(this.PartyMember, this.Charm);
            }

            public CompatibilityResult EquipWellspring()
            {
                return this.Party.TryEquipPassiveOrb(this.PartyMember, this.Wellspring);
            }
        }

        private sealed class AdventureManaFixture
        {
            private AdventureManaFixture(
                GameSession session,
                ICharacterTemplate partyMember,
                int carriedMana,
                IItemTemplate charm,
                IItemTemplate wellspring)
            {
                this.Session = session;
                this.PartyMember = partyMember;
                this.CarriedMana = carriedMana;
                this.Charm = charm;
                this.Wellspring = wellspring;
            }

            public GameSession Session { get; }

            public ICharacterTemplate PartyMember { get; }

            public int CarriedMana { get; }

            public IItemTemplate Charm { get; }

            public IItemTemplate Wellspring { get; }

            public static AdventureManaFixture OutfitAfterShortMana()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                session.Embark();
                session.ChooseDoor(FirstSkirmishDoor(session));
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                Character combatMember = FindPartyMember(session.Adventure.CurrentCombat, partyMember);
                Assert.Greater(combatMember.MaxMana, 4);
                combatMember.SetMana(4);
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
                IItemTemplate charm = CatalogFind.Item(catalog, "wellspring_charm");
                IItemTemplate wellspring = CatalogFind.Item(catalog, "passive_wellspring");
                Assert.IsTrue(session.Party.TryAddItem(charm).IsCompatible);
                Assert.IsTrue(session.Party.TryAddItem(wellspring).IsCompatible);
                return new AdventureManaFixture(session, partyMember, 4, charm, wellspring);
            }

            public CompatibilityResult EquipCharm()
            {
                return this.Session.Party.TryEquip(this.PartyMember, this.Charm);
            }

            public CompatibilityResult EquipWellspring()
            {
                return this.Session.Party.TryEquipPassiveOrb(this.PartyMember, this.Wellspring);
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
        }
    }
}
