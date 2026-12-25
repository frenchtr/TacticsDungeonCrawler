using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Party.Orbs;

namespace Tactics.Tests.EditMode.Abilities
{
    public class AbilityManaCostTests
    {

        [Test]
        public void GivenAbilityWithNoAuthoredManaCost_WhenRead_ThenManaCostIsZero()
        {
            // Given
            var catalog = new GameCatalog();
            IAbilityTemplate template = CatalogFind.Ability(catalog, "attack");

            // When
            Ability ability = template.Create();
            AbilitySnapshot snapshot = ability.CreateSnapshot();

            // Then
            Assert.AreEqual(0, template.ManaCost);
            Assert.AreEqual(0, ability.ManaCost);
            Assert.AreEqual(0, snapshot.ManaCost);
            Assert.IsFalse(ability.HasTag("mana"));
        }

        [Test]
        public void GivenAttackDefendAndWeaponOrUtilityAbilities_WhenRead_ThenEachManaCostIsZero()
        {
            // Given
            var catalog = new GameCatalog();
            string[] zeroCostAbilityIds =
            {
                "attack",
                "defend",
                "taunt",
                "stab",
                "knives",
                "kidney_shot",
                "s2_challenge",
                "s2_hamstring",
                "s3_heavy_strike",
                "s3_shield_wall",
                "s3_shadowstep",
                "cleave",
                "shield_bash",
                "charge",
                "hide",
                "smoke_bomb",
                "hold_the_line",
                "rally",
                "poison_blade",
                "fan_of_knives",
                "evade",
                "blood_drain"
            };

            // When
            // Then
            for (int i = 0; i < zeroCostAbilityIds.Length; i++)
            {
                IAbilityTemplate template = CatalogFind.Ability(catalog, zeroCostAbilityIds[i]);
                Assert.IsNotNull(template, zeroCostAbilityIds[i]);
                Assert.AreEqual(0, template.ManaCost, template.Name);
                Assert.AreEqual(0, template.Create().ManaCost, template.Name);
                Assert.IsFalse(template.Create().HasTag("mana"), template.Name);
            }
        }

        [Test]
        public void GivenSpellLikeAbilities_WhenRead_ThenEachSpendsAuthoredManaAndCarriesTheManaTag()
        {
            // Given
            var catalog = new GameCatalog();
            (string Id, int ManaCost)[] manaAbilityCosts =
            {
                ("firebolt", 6),
                ("s3_fireball", 10),
                ("chill", 5),
                ("s3_frost_nova", 8),
                ("s2_hexbolt", 5),
                ("s2_cinder", 8),
                ("lightning_bolt", 6),
                ("smite", 6),
                ("s3_healing_light", 5),
                ("lay_on_hands", 8),
                ("prayer_of_healing", 8),
                ("blessing", 6),
                ("s2_ward", 4),
                ("mass_ward", 7),
                ("sanctuary", 5),
                ("ice_block", 6),
                ("arcane_barrier", 5),
                ("blink", 4)
            };

            // When
            // Then
            for (int i = 0; i < manaAbilityCosts.Length; i++)
            {
                IAbilityTemplate template = CatalogFind.Ability(catalog, manaAbilityCosts[i].Id);
                Ability ability = template.Create();
                Assert.IsNotNull(template, manaAbilityCosts[i].Id);
                Assert.AreEqual(manaAbilityCosts[i].ManaCost, template.ManaCost, template.Name);
                Assert.AreEqual(manaAbilityCosts[i].ManaCost, ability.ManaCost, template.Name);
                Assert.AreEqual(manaAbilityCosts[i].ManaCost, ability.CreateSnapshot().ManaCost, template.Name);
                Assert.IsTrue(template.HasTag("mana"), template.Name);
                Assert.IsTrue(ability.HasTag("mana"), template.Name);
            }
        }

        [Test]
        public void GivenFireballWithSupportOrbs_WhenComposed_ThenManaCostStaysAtTheAuthoredValue()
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
            Assert.AreEqual(10, fireball.ManaCost);
            Assert.AreEqual(10, modified.Runtime.ManaCost);
            Assert.IsTrue(modified.Runtime.HasTag("mana"));
        }
    }
}
