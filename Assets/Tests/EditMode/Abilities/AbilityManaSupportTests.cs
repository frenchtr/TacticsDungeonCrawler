using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using Tactics.Tests.EditMode.Combat;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Abilities
{
    public class AbilityManaSupportTests
    {
        [Test]
        public void GivenManaCostingAbility_WhenEfficientCastingIsLinked_ThenComposedManaCostFallsByTwo()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            IAbilityTemplate fireball = CatalogFind.Ability(catalog, "s3_fireball");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");

            // When
            ModifiedAbility modified = composer.Compose(fireball, new[] { efficientCasting });

            // Then
            Assert.AreEqual(10, fireball.ManaCost);
            Assert.AreEqual(8, modified.Runtime.ManaCost);
            Assert.IsTrue(modified.Runtime.HasTag("mana"));
        }

        [Test]
        public void GivenEfficientCasting_WhenALinkIsAttempted_ThenTheSupportRequiresTheManaTag()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            IAbilityTemplate fireball = CatalogFind.Ability(catalog, "s3_fireball");

            // When
            CompatibilityResult compatible = SupportCompatibility.Evaluate(fireball, efficientCasting);

            // Then
            CollectionAssert.Contains(efficientCasting.SupportRequiresAllTags, "mana");
            Assert.IsTrue(compatible.IsCompatible, compatible.Reason);
        }

        [Test]
        public void GivenFixtureAbilityWhoseManaCostIsTwo_WhenEfficientCastingIsLinked_ThenComposedManaCostIsZeroAndTheManaTagIsRemoved()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            IAbilityTemplate fixture = ManaCostTwoAbility();
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");

            // When
            ModifiedAbility modified = composer.Compose(fixture, new[] { efficientCasting });

            // Then
            Assert.AreEqual(2, fixture.ManaCost);
            Assert.AreEqual(0, modified.Runtime.ManaCost);
            Assert.IsFalse(modified.Runtime.HasTag("mana"));
        }

        [Test]
        public void GivenFixtureAbilityWhoseManaCostIsTwo_WhenEfficientCastingIsLinked_ThenInspectShowsThatSupportAsCompatible()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            IAbilityTemplate fixture = ManaCostTwoAbility();
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            ModifiedAbility modified = composer.Compose(fixture, new[] { efficientCasting });
            Assert.AreEqual(0, modified.Runtime.ManaCost);
            Assert.IsFalse(modified.Runtime.HasTag("mana"));

            // When
            string inspect = AbilityInspector.Describe(catalog, fixture, modified);

            // Then
            Assert.IsTrue(modified.Compatibility[0].IsCompatible);
            StringAssert.Contains("Efficient Casting: compatible", inspect);
            Assert.IsFalse(inspect.Contains("requires the mana tag"));
        }

        [Test]
        public void GivenZeroCostAbility_WhenEfficientCastingIsLinked_ThenTheLinkIsRejectedAndTheRejectionNamesTheMissingManaTag()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate shieldWall = CatalogFind.Item(catalog, "orb_shield_wall");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            Assert.AreEqual(0, shieldWall.GrantedAbility.ManaCost);
            Assert.IsTrue(party.TryAddItem(shieldWall).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, shieldWall).IsCompatible);

            // When
            CompatibilityResult linked = party.TryLinkSupport(alden, shieldWall, efficientCasting);

            // Then
            Assert.IsFalse(linked.IsCompatible);
            StringAssert.Contains("mana", linked.Reason);
            StringAssert.Contains("Efficient Casting", linked.Reason);
        }

        [Test]
        public void GivenFireballComposedWithIncreasedAreaAndNoEfficientCasting_WhenCompositionFinishes_ThenManaCostStaysTen()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            IAbilityTemplate fireball = CatalogFind.Ability(catalog, "s3_fireball");

            // When
            ModifiedAbility modified = composer.Compose(
                fireball,
                new[] { CatalogFind.Item(catalog, "support_increased_area") });

            // Then
            Assert.AreEqual(10, modified.Runtime.ManaCost);
            Assert.IsTrue(modified.Runtime.HasTag("mana"));
        }

        [Test]
        public void GivenEfficientCastingDropsComposedManaCostToZero_WhenASecondEfficientCastingIsLinked_ThenTheLinkIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            IAbilityTemplate fixture = ManaCostTwoAbility();
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            ModifiedAbility composed = composer.Compose(fixture, new[] { efficientCasting });
            Assert.AreEqual(0, composed.Runtime.ManaCost);
            Assert.IsFalse(composed.Runtime.HasTag("mana"));

            // When
            CompatibilityResult second = SupportCompatibility.Evaluate(composed.Runtime, efficientCasting);

            // Then
            Assert.IsFalse(second.IsCompatible);
            StringAssert.Contains("mana", second.Reason);
        }

        [Test]
        public void GivenBlinkLinkedWithEfficientCasting_WhenASecondEfficientCastingIsLinked_ThenTheLinkIsRejectedBecauseTheFirstSupportWouldLoseTheManaTag()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate blink = CatalogFind.Item(catalog, "orb_blink");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            Assert.AreEqual(4, blink.GrantedAbility.ManaCost);
            Assert.IsTrue(party.TryAddItem(blink).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, blink).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, blink, efficientCasting).IsCompatible);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);

            // When
            CompatibilityResult second = party.TryLinkSupport(alden, blink, efficientCasting);

            // Then
            Assert.IsFalse(second.IsCompatible);
            StringAssert.Contains("mana", second.Reason);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);
            Assert.IsTrue(party.Compose(alden, blink).Runtime.HasTag("mana"));
        }

        [Test]
        public void GivenBlinkLinkedWithEfficientCasting_WhenPreviewingASecondEfficientCastingOnThatCharacter_ThenPreviewIsRejectedAndNamesTheMissingManaTag()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate blink = CatalogFind.Item(catalog, "orb_blink");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            Assert.IsTrue(party.TryAddItem(blink).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, blink).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, blink, efficientCasting).IsCompatible);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);

            // When
            CompatibilityResult preview = party.PreviewLink(alden, blink, efficientCasting);

            // Then
            Assert.IsFalse(preview.IsCompatible);
            StringAssert.Contains("mana", preview.Reason);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);
        }

        [Test]
        public void GivenBlinkLinkedWithEfficientCasting_WhenDefaultActionTriesASecondEfficientCasting_ThenTheLinkIsRejectedAndBlinkKeepsComposedCostTwo()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate blink = CatalogFind.Item(catalog, "orb_blink");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            Assert.IsTrue(party.TryAddItem(blink).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, blink).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, blink, efficientCasting).IsCompatible);

            // When
            CompatibilityResult result = party.TryPerformDefaultAction(alden, efficientCasting, true);

            // Then
            Assert.IsFalse(result.IsCompatible);
            StringAssert.Contains("mana", result.Reason);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);
            Assert.IsTrue(party.ContainsInInventory(efficientCasting));
        }

        [Test]
        public void GivenBlinkLinkedWithEfficientCastingAndReducedCost_WhenReducedCostIsSwappedForASecondEfficientCasting_ThenTheSwapIsRejectedAndBlinkKeepsComposedCostTwo()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate blink = CatalogFind.Item(catalog, "orb_blink");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            IItemTemplate reducedCost = CatalogFind.Item(catalog, "support_reduced_cost");
            Assert.IsTrue(party.TryAddItem(blink).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryAddItem(reducedCost).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, blink).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, blink, efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, blink, reducedCost).IsCompatible);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);

            // When
            CompatibilityResult swapped = party.TrySwapOccupiedSupportOrb(
                alden,
                blink,
                reducedCost,
                efficientCasting,
                null,
                null,
                true);

            // Then
            Assert.IsFalse(swapped.IsCompatible);
            StringAssert.Contains("mana", swapped.Reason);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);
            Assert.IsTrue(party.Compose(alden, blink).Runtime.HasTag("mana"));
            Assert.AreEqual(reducedCost.Id, party.CharacterOrbs(alden).FindAbility(blink).SupportOrbAt(1).Id);
        }

        [Test]
        public void GivenBlinkAndFireballEachLinkedWithEfficientCasting_WhenFireballsEfficientCastingMovesOntoBlink_ThenTheMoveIsRejectedAndBlinkKeepsComposedCostTwo()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate blink = CatalogFind.Item(catalog, "orb_blink");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            Assert.IsTrue(party.TryAddItem(blink).IsCompatible);
            Assert.IsTrue(party.TryAddItem(fireball).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, blink).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, fireball).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, blink, efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, fireball, efficientCasting).IsCompatible);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);

            // When
            CompatibilityResult moved = party.TryMoveSupportOrbToCharacterActionSlot(
                alden,
                fireball,
                alden,
                blink,
                efficientCasting,
                1);

            // Then
            Assert.IsFalse(moved.IsCompatible);
            StringAssert.Contains("mana", moved.Reason);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);
            Assert.AreEqual(efficientCasting.Id, party.CharacterOrbs(alden).FindAbility(fireball).SupportOrbAt(0).Id);
        }

        [Test]
        public void GivenBlinkLinkedWithEfficientCastingAndReducedCost_WhenThoseSupportsSwapSlots_ThenTheSwapSucceedsAndComposedCostStaysTwo()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate blink = CatalogFind.Item(catalog, "orb_blink");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            IItemTemplate reducedCost = CatalogFind.Item(catalog, "support_reduced_cost");
            Assert.IsTrue(party.TryAddItem(blink).IsCompatible);
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryAddItem(reducedCost).IsCompatible);
            Assert.IsTrue(party.TryEquipAbilityOrb(alden, blink).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, blink, efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(alden, blink, reducedCost).IsCompatible);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);

            // When
            CompatibilityResult swapped = party.TrySwapOccupiedSupportOrb(
                alden,
                blink,
                reducedCost,
                efficientCasting,
                alden,
                blink,
                false);

            // Then
            Assert.IsTrue(swapped.IsCompatible);
            Assert.AreEqual(2, party.Compose(alden, blink).Runtime.ManaCost);
            Assert.IsTrue(party.Compose(alden, blink).Runtime.HasTag("mana"));
            Assert.AreEqual(reducedCost.Id, party.CharacterOrbs(alden).FindAbility(blink).SupportOrbAt(0).Id);
            Assert.AreEqual(efficientCasting.Id, party.CharacterOrbs(alden).FindAbility(blink).SupportOrbAt(1).Id);
        }

        [Test]
        public void GivenCharacterWithEfficientCastingLinkedToAManaAbility_WhenThatCharacterConfirmsTheAbilityInCombat_ThenCurrentManaFallsByTheComposedCost()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
            ICharacterTemplate aldenTemplate = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireballOrb = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate efficientCasting = CatalogFind.Item(catalog, "support_efficient_casting");
            Assert.IsTrue(party.TryAddItem(efficientCasting).IsCompatible);
            Assert.IsTrue(party.TryLinkSupport(aldenTemplate, fireballOrb, efficientCasting).IsCompatible);
            var world = new CombatTestWorld("ridge_watch", catalog, party);
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;
            Assert.AreEqual(8, mage.Abilities[fireball].ManaCost);

            // When
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.AreEqual(manaBefore - 8, mage.Mana);
        }

        private static IAbilityTemplate ManaCostTwoAbility()
        {
            IEffectTemplate damage = CatalogEffectTemplate.Damage("fixture_mana_two:damage", 4, 4, StatKind.Power);
            return new CatalogAbilityTemplate(
                "fixture_mana_two",
                "Fixture Spark",
                string.Empty,
                "A fixture Ability that spends 2 Mana.",
                2,
                3,
                0,
                0,
                TargetKind.Enemy,
                AffectsKind.Enemy,
                AreaShape.Area,
                false,
                new[] { "spell" },
                new List<IEffectTemplate> { damage },
                manaCost: 2);
        }
    }
}
