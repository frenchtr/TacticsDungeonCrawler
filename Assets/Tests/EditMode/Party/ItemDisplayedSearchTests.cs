using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class ItemDisplayedSearchTests
    {
        [Test]
        public void GivenIronSword_WhenTheQueryIsSword_ThenTheItemMatches()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool matches = ItemDisplayedSearch.Matches(sword, "sword");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenIronSword_WhenTheQueryIsSwordWithDifferentCaseAndSpaces_ThenTheItemMatches()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool upper = ItemDisplayedSearch.Matches(sword, "SWORD");
            bool padded = ItemDisplayedSearch.Matches(sword, " sword ");

            // Then
            Assert.IsTrue(upper);
            Assert.IsTrue(padded);
        }

        [Test]
        public void GivenIronSword_WhenTheQueryIsTheWholeName_ThenTheItemMatches()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool matches = ItemDisplayedSearch.Matches(sword, "iron sword");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenIronSword_WhenTheQueryReversesTheNameWords_ThenTheItemDoesNotMatch()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool matches = ItemDisplayedSearch.Matches(sword, "sword iron");

            // Then
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenABlankOrWhitespaceQuery_WhenMatching_ThenTheSearchIsEmpty()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool blank = ItemDisplayedSearch.IsEmptyQuery("");
            bool spaces = ItemDisplayedSearch.IsEmptyQuery("   ");
            bool blankMatches = ItemDisplayedSearch.Matches(sword, "   ");

            // Then
            Assert.IsTrue(blank);
            Assert.IsTrue(spaces);
            Assert.IsTrue(blankMatches);
        }

        [Test]
        public void GivenOakBowWhoseTooltipShowsSpeed_WhenTheQueryIsSpeed_ThenTheItemMatches()
        {
            // Given
            IItemTemplate bow = CatalogFind.Item(new GameCatalog(), "oak_bow");

            // When
            bool matches = ItemDisplayedSearch.Matches(bow, "Speed");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenIronSwordWhoseTooltipShowsSlotWeapon_WhenTheQueryIsWeapon_ThenTheItemMatches()
        {
            // Given
            IItemTemplate sword = CatalogFind.Item(new GameCatalog(), "iron_sword");

            // When
            bool matches = ItemDisplayedSearch.Matches(sword, "weapon");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenSerratedBladeWhoseDescriptionContainsBleed_WhenTheQueryIsBleed_ThenTheItemMatches()
        {
            // Given
            IItemTemplate blade = CatalogFind.Item(new GameCatalog(), "serrated_blade");

            // When
            bool matches = ItemDisplayedSearch.Matches(blade, "Bleed");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenFireballOrbWhoseTooltipShowsGrantedAbilityFireball_WhenTheQueryIsFireball_ThenTheOrbMatches()
        {
            // Given
            IItemTemplate orb = CatalogFind.Item(new GameCatalog(), "orb_fireball");

            // When
            bool matches = ItemDisplayedSearch.Matches(orb, "Fireball");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenVitalityWhoseTooltipShowsATriggerOrEffectName_WhenTheQueryIsThatName_ThenTheOrbMatches()
        {
            // Given
            IItemTemplate vitality = CatalogFind.Item(new GameCatalog(), "passive_vitality");
            string trigger = vitality.GrantedCondition.GrantTrigger.ToString();
            string effect = vitality.GrantedCondition.GrantKind.ToString();

            // When
            bool triggerMatches = ItemDisplayedSearch.Matches(vitality, trigger);
            bool effectMatches = ItemDisplayedSearch.Matches(vitality, effect);

            // Then
            Assert.IsTrue(triggerMatches);
            Assert.IsTrue(effectMatches);
        }

        [Test]
        public void GivenWellspringCharmWhoseTooltipShowsMaxMana_WhenTheQueryIsMaxMana_ThenTheItemMatches()
        {
            // Given
            IItemTemplate charm = CatalogFind.Item(new GameCatalog(), "wellspring_charm");

            // When
            bool matches = ItemDisplayedSearch.Matches(charm, "Max Mana");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenEfficientCastingWhoseTooltipShowsRequiresMana_WhenTheQueryIsMana_ThenTheSupportMatches()
        {
            // Given
            IItemTemplate efficientCasting = CatalogFind.Item(new GameCatalog(), "support_efficient_casting");

            // When
            bool matches = ItemDisplayedSearch.Matches(efficientCasting, "mana");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenOakBowWhoseTooltipShowsRange_WhenTheQueryIsRange_ThenTheItemMatches()
        {
            // Given
            IItemTemplate bow = CatalogFind.Item(new GameCatalog(), "oak_bow");

            // When
            bool matches = ItemDisplayedSearch.Matches(bow, "Range");

            // Then
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenFireballOrbWhoseTooltipShowsRangeAoeAndCooldown_WhenThoseNamesAreQueried_ThenTheOrbMatches()
        {
            // Given
            IItemTemplate orb = CatalogFind.Item(new GameCatalog(), "orb_fireball");

            // When
            bool range = ItemDisplayedSearch.Matches(orb, "Range");
            bool aoe = ItemDisplayedSearch.Matches(orb, "AoE");
            bool cooldown = ItemDisplayedSearch.Matches(orb, "Cooldown");

            // Then
            Assert.IsTrue(range);
            Assert.IsTrue(aoe);
            Assert.IsTrue(cooldown);
        }

        [Test]
        public void GivenBlessedMaceWhoseTooltipShowsPowerTwo_WhenTheQueryIsTwo_ThenTheStatValueDoesNotMatchByItself()
        {
            // Given
            IItemTemplate mace = CatalogFind.Item(new GameCatalog(), "blessed_mace");

            // When
            var properties = ItemDisplayedSearch.SearchableProperties(mace);
            bool valueIsASearchableProperty = false;
            for (int i = 0; i < properties.Count; i++)
            {
                if (properties[i] == "2" || properties[i] == "+2")
                {
                    valueIsASearchableProperty = true;
                }
            }

            // Then
            Assert.IsFalse(valueIsASearchableProperty);
            Assert.IsTrue(ItemDisplayedSearch.Matches(mace, "Power"));
        }

        [Test]
        public void GivenFireballOrbWhoseTooltipShowsRangeFive_WhenTheQueryIsFive_ThenTheItemIsHiddenUnlessFiveIsInTheNameOrDescription()
        {
            // Given
            IItemTemplate orb = CatalogFind.Item(new GameCatalog(), "orb_fireball");

            // When
            bool matches = ItemDisplayedSearch.Matches(orb, "5");

            // Then
            Assert.IsFalse(orb.Name.Contains("5"));
            Assert.IsFalse(orb.Description.Contains("5"));
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenBlessedMaceWhoseDescriptionContainsTwo_WhenTheQueryIsTwo_ThenTheItemMatches()
        {
            // Given
            IItemTemplate mace = CatalogFind.Item(new GameCatalog(), "blessed_mace");

            // When
            bool matches = ItemDisplayedSearch.Matches(mace, "2");

            // Then
            Assert.IsTrue(mace.Description.Contains("2"));
            Assert.IsTrue(matches);
        }

        [Test]
        public void GivenFireballOrbWhoseTooltipShowsActionPointCostFour_WhenTheQueryIsFour_ThenTheCostDoesNotKeepTheOrbVisible()
        {
            // Given
            IItemTemplate orb = CatalogFind.Item(new GameCatalog(), "orb_fireball");

            // When
            bool matches = ItemDisplayedSearch.Matches(orb, "4");

            // Then
            Assert.AreEqual(4, orb.GrantedAbility.ActionPoints);
            Assert.IsFalse(orb.Name.Contains("4"));
            Assert.IsFalse(orb.Description.Contains("4"));
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenFireballOrbWhoseTooltipShowsSupportOrbLinkCount_WhenTheQueryIsThatCount_ThenTheCountDoesNotKeepTheOrbVisible()
        {
            // Given
            IItemTemplate orb = CatalogFind.Item(new GameCatalog(), "orb_fireball");
            string count = orb.MaxLinkedSupportOrbs.ToString();

            // When
            bool matches = ItemDisplayedSearch.Matches(orb, count);

            // Then
            Assert.AreEqual(4, orb.MaxLinkedSupportOrbs);
            Assert.IsFalse(orb.Name.Contains(count));
            Assert.IsFalse(orb.Description.Contains(count));
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenIronSwordComparedWithWarHammer_WhenTheQueryAppearsOnlyInComparisonText_ThenTheHoveredItemDoesNotMatch()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate hammer = CatalogFind.Item(catalog, "war_hammer");
            string tooltip = LoadoutInspector.DescribeItem(sword, hammer);

            // When
            bool matches = ItemDisplayedSearch.Matches(sword, "War Hammer");

            // Then
            Assert.IsTrue(tooltip.Contains("Compared with War Hammer"));
            Assert.IsFalse(sword.Name.Contains("War Hammer"));
            Assert.IsFalse(sword.Description.Contains("War Hammer"));
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenFireballOrbWhoseTooltipDoesNotShowSlot_WhenTheQueryIsAbility_ThenTheHiddenSlotDoesNotMatchByItself()
        {
            // Given
            GameCatalog catalog = new GameCatalog();
            IItemTemplate orb = CatalogFind.Item(catalog, "orb_heavy_strike");
            string tooltip = LoadoutInspector.DescribeAbilityOrb(catalog, orb);

            // When
            bool matches = ItemDisplayedSearch.Matches(orb, "ability");

            // Then
            Assert.AreEqual("ability", orb.Slot);
            Assert.IsFalse(tooltip.Contains("(ability)"));
            Assert.IsFalse(orb.Name.IndexOf("ability", System.StringComparison.OrdinalIgnoreCase) >= 0);
            Assert.IsFalse(orb.Description.IndexOf("ability", System.StringComparison.OrdinalIgnoreCase) >= 0);
            Assert.IsFalse(matches);
        }

        [Test]
        public void GivenCurrentAbilityOrbTooltip_WhenTagsAreNotShown_ThenSearchingATagDoesNotMatchFromHiddenTags()
        {
            // Given
            IItemTemplate orb = CatalogFind.Item(new GameCatalog(), "orb_fireball");
            string tooltip = LoadoutInspector.DescribeAbilityOrb(new GameCatalog(), orb);

            // When
            bool tooltipShowsProjectile = tooltip.Contains("Projectile") || tooltip.Contains("projectile");
            bool matches = ItemDisplayedSearch.Matches(orb, "projectile");

            // Then
            Assert.IsFalse(tooltipShowsProjectile);
            Assert.IsFalse(matches);
        }
    }
}
