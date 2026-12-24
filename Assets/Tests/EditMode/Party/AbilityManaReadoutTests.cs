using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class AbilityManaReadoutTests
    {
        [Test]
        public void GivenManaAbilityInTheAbilityLibrary_WhenTheLibraryReadoutIsShown_ThenItShowsManaCostBesideActionPointCost()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = StartingParty(catalog);
            var build = party.Evaluate(CatalogFind.Character(catalog, "alden"));
            ModifiedAbility fireball = build.Abilities.Find(ability => ability.Runtime.TemplateId == "s3_fireball");

            // When
            string readout = LoadoutInspector.DescribeAbility(fireball);

            // Then
            Assert.IsNotNull(fireball);
            StringAssert.Contains("AP", readout);
            StringAssert.Contains("10 Mana", readout);
        }

        [Test]
        public void GivenHoveredManaAbility_WhenTheAbilityTooltipOrInspectIsShown_ThenItShowsManaCostWhenThatCostIsAboveZero()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = StartingParty(catalog);
            var modified = party.Compose(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"));
            var attack = CatalogFind.Ability(catalog, "attack");

            // When
            string fireballTooltip = LoadoutInspector.DescribeAbility(modified);
            string fireballInspect = AbilityInspector.Describe(catalog, modified.BaseTemplate, modified);
            string attackTooltip = LoadoutInspector.DescribeAbility(attack);

            // Then
            StringAssert.Contains("10 Mana", fireballTooltip);
            StringAssert.Contains("10 Mana", fireballInspect);
            StringAssert.Contains("AP", attackTooltip);
            Assert.IsFalse(attackTooltip.Contains("Mana"));
        }

        [Test]
        public void GivenManaAbilityOrbInTheWorkshopPool_WhenThePoolReadoutIsShown_ThenItShowsManaCostBesideActionPointCost()
        {
            // Given
            var catalog = new GameCatalog();
            IAbilityTemplate fireball = CatalogFind.Item(catalog, "orb_fireball").GrantedAbility;
            IAbilityTemplate attack = CatalogFind.Ability(catalog, "attack");

            // When
            string fireballPool = LoadoutInspector.DescribeAbilityPoolCost(fireball);
            string attackPool = LoadoutInspector.DescribeAbilityPoolCost(attack);

            // Then
            StringAssert.Contains("AP", fireballPool);
            StringAssert.Contains("10 Mana", fireballPool);
            StringAssert.Contains("AP", attackPool);
            Assert.IsFalse(attackPool.Contains("Mana"));
        }

        private static PartyModel StartingParty(GameCatalog catalog)
        {
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            party.TryAddItem(CatalogFind.Item(catalog, "orb_fireball"));
            party.TryEquipAbilityOrb(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"));
            return party;
        }
    }
}
