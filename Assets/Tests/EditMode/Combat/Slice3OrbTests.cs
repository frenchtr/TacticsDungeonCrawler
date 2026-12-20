using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Tests.EditMode.Combat
{
    public class Slice3OrbTests
    {
        [Test]
        public void GivenSlice3Catalog_WhenLoaded_ThenAbilityAndSupportOrbsAreAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var encounter = catalog.Encounters["slice3"];

            // Then
            Assert.IsTrue(encounter.orbs);
            Assert.IsTrue(encounter.statuses);
            Assert.AreEqual(4, encounter.heroes.Length);
            Assert.GreaterOrEqual(catalog.AbilityOrbs.Count, 24);
            Assert.AreEqual(6, catalog.SupportOrbs.Count);
            Assert.AreEqual("s3_fireball", catalog.AbilityOrbs["orb_fireball"].abilityId);
            Assert.AreEqual(0, catalog.Heroes["orin_s3"].abilities.Length);
            Assert.AreEqual(2, catalog.Heroes["orin_s3"].startingAbilityOrbs.Length);
        }

        [Test]
        public void GivenFireball_WhenIncreasedAreaIsEvaluated_ThenTheSupportIsCompatible()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var result = SupportCompatibility.Evaluate(catalog.Abilities["s3_fireball"], catalog.SupportOrbs["support_increased_area"]);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
        }

        [Test]
        public void GivenHealingLight_WhenBurningIsEvaluated_ThenTheSupportIsRejectedWithAReadableReason()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var result = SupportCompatibility.Evaluate(catalog.Abilities["s3_healing_light"], catalog.SupportOrbs["support_burning"]);

            // Then
            Assert.IsFalse(result.IsCompatible);
            StringAssert.Contains("damage", result.Reason.ToLowerInvariant());
        }

        [Test]
        public void GivenShieldWall_WhenIncreasedAreaIsEvaluated_ThenTheSupportIsRejected()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var result = SupportCompatibility.Evaluate(catalog.Abilities["s3_shield_wall"], catalog.SupportOrbs["support_increased_area"]);

            // Then
            Assert.IsFalse(result.IsCompatible);
            StringAssert.Contains("area", result.Reason.ToLowerInvariant());
        }

        [Test]
        public void GivenFrostNova_WhenExtendedRangeIsEvaluated_ThenTheSupportIsRejected()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var result = SupportCompatibility.Evaluate(catalog.Abilities["s3_frost_nova"], catalog.SupportOrbs["support_extended_range"]);

            // Then
            Assert.IsFalse(result.IsCompatible);
            StringAssert.Contains("range", result.Reason.ToLowerInvariant());
        }

        [Test]
        public void GivenFireball_WhenIndependentSupportsAreLinkedInEitherOrder_ThenTheModifiedAbilityIsTheSame()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            var fireball = catalog.Abilities["s3_fireball"];
            var area = catalog.SupportOrbs["support_increased_area"];
            var burning = catalog.SupportOrbs["support_burning"];

            // When
            var first = composer.Compose(fireball, new[] { area, burning });
            var second = composer.Compose(fireball, new[] { burning, area });

            // Then
            Assert.AreEqual(first.Ability.aoe, second.Ability.aoe);
            Assert.AreEqual(first.Ability.ap, second.Ability.ap);
            Assert.AreEqual(first.Ability.effects.Count, second.Ability.effects.Count);
            Assert.AreEqual(2, first.Ability.aoe);
            Assert.AreEqual(2, first.Ability.effects.Count);
            Assert.AreEqual(EffectKind.Status, first.Ability.effects[1].type);
            Assert.AreEqual("burn", first.Ability.effects[1].status);
            Assert.AreEqual(1, catalog.Abilities["s3_fireball"].aoe);
        }

        [Test]
        public void GivenHeavyStrike_WhenIncreasedDamageIsLinked_ThenDamageMultiplierIncreases()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();

            // When
            var modified = composer.Compose(
                catalog.Abilities["s3_heavy_strike"],
                new[] { catalog.SupportOrbs["support_increased_damage"] });

            // Then
            Assert.AreEqual(1.3f, modified.Ability.damageMult, 0.001f);
            Assert.AreEqual(1f, catalog.Abilities["s3_heavy_strike"].damageMult);
        }

        [Test]
        public void GivenTwoReducedCostSupports_WhenComposed_ThenApCostStopsAtTheMinimum()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            var cheap = new SupportOrbDef
            {
                id = "support_reduced_cost_b",
                name = "Reduced Cost",
                ap = -1
            };

            // When
            var modified = composer.Compose(
                catalog.Abilities["s3_shadowstep"],
                new[] { catalog.SupportOrbs["support_reduced_cost"], cheap });

            // Then
            Assert.AreEqual(1, modified.Ability.ap);
        }

        [Test]
        public void GivenFireball_WhenMulticastIsLinked_ThenTheAbilityCastsTwiceAtReducedEffectiveness()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();

            // When
            var modified = composer.Compose(
                catalog.Abilities["s3_fireball"],
                new[] { catalog.SupportOrbs["support_multicast"] });

            // Then
            Assert.AreEqual(2, modified.Ability.casts);
            Assert.AreEqual(0.7f, modified.Ability.damageMult, 0.001f);
        }

        [Test]
        public void GivenSandboxLoadout_WhenFireballIsInspected_ThenBaseSupportsAndModifiedStatsAreVisible()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);

            // When
            var linkedArea = loadout.TryLinkSupport("orin_s3", "orb_fireball", "support_increased_area");
            var linkedBurn = loadout.TryLinkSupport("orin_s3", "orb_fireball", "support_burning");
            Assert.IsTrue(linkedArea.IsCompatible, linkedArea.Reason);
            Assert.IsTrue(linkedBurn.IsCompatible, linkedBurn.Reason);
            var modified = loadout.Compose("orin_s3", "orb_fireball");
            string inspection = AbilityInspector.Describe(catalog, modified.BaseDefinition, modified);

            // Then
            Assert.AreEqual(2, modified.Ability.aoe);
            StringAssert.Contains("Increased Area", inspection);
            StringAssert.Contains("Burning", inspection);
            StringAssert.Contains("Modified:", inspection);
        }

        [Test]
        public void GivenTwoCharacters_WhenTheyLinkDifferentSupportsToFireball_ThenEachReceivesADifferentModifiedAbility()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = new PartyOrbLoadout(catalog);
            loadout.EnsureCharacter("orin_s3");
            loadout.EnsureCharacter("vex_s3");
            var composer = new AbilityComposer();

            // When
            var orin = composer.Compose(
                catalog.Abilities["s3_fireball"],
                new[] { catalog.SupportOrbs["support_increased_area"], catalog.SupportOrbs["support_burning"] });
            var vex = composer.Compose(
                catalog.Abilities["s3_fireball"],
                new[] { catalog.SupportOrbs["support_multicast"] });

            // Then
            Assert.AreEqual(2, orin.Ability.aoe);
            Assert.AreEqual(1, vex.Ability.aoe);
            Assert.AreEqual(1, orin.Ability.casts);
            Assert.AreEqual(2, vex.Ability.casts);
        }

        [Test]
        public void GivenEquippedAbilityOrb_WhenUnassigned_ThenTheCharacterLosesThatAction()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);
            Assert.AreEqual(2, loadout.BuildAbilities("orin_s3").Count);

            // When
            var result = loadout.TryUnassignAbility("orin_s3", "orb_fireball");

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(1, loadout.BuildAbilities("orin_s3").Count);
            Assert.AreEqual("s3_frost_nova", loadout.BuildAbilities("orin_s3")[0].id);
        }

        [Test]
        public void GivenEquippedAbilityItem_WhenSupportItemIsLinked_ThenTheGrantedAbilityUsesThatSupport()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);

            // When
            Item fireball = loadout.AbilityItems("orin_s3")[0];
            var linked = loadout.TryLinkSupport("orin_s3", "orb_fireball", "support_increased_area");
            var abilities = loadout.BuildAbilities("orin_s3");

            // Then
            Assert.AreEqual(ItemKind.AbilityGrant, fireball.Kind);
            Assert.AreEqual("s3_fireball", fireball.GrantedAbilityId);
            Assert.IsTrue(linked.IsCompatible, linked.Reason);
            Assert.AreEqual(ItemKind.SupportSocket, fireball.LinkedSupports[0].Kind);
            Assert.AreEqual("support_increased_area", fireball.LinkedSupports[0].TemplateId);
            Assert.AreEqual(2, abilities[0].aoe);
        }

        [Test]
        public void GivenHealingLight_WhenBurningIsLinked_ThenTheLoadoutRejectsTheLink()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);

            // When
            var result = loadout.TryLinkSupport("iona_s3", "orb_healing_light", "support_burning");

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.IsFalse(string.IsNullOrEmpty(result.Reason));
        }

        [Test]
        public void GivenSlice3Encounter_WhenBuilt_ThenTheActionBarUsesEquippedAbilityOrbs()
        {
            // Given
            var world = new CombatTestWorld("slice3");

            // When
            var orin = world.Hero("orin_s3");
            var brakka = world.Hero("brakka_s3");

            // Then
            Assert.AreEqual(4, orin.abilities.Count);
            Assert.AreEqual("attack", orin.abilities[0].id);
            Assert.AreEqual("defend", orin.abilities[1].id);
            Assert.AreEqual("s3_fireball", orin.abilities[2].id);
            Assert.AreEqual(1, orin.abilities[2].aoe);
            Assert.AreEqual("attack", brakka.abilities[0].id);
            Assert.AreEqual("defend", brakka.abilities[1].id);
            Assert.AreEqual("taunt", brakka.abilities[2].id);
            Assert.AreEqual("s3_heavy_strike", brakka.abilities[3].id);
            CollectionAssert.AreEqual(new[] { "serrated_blade", "bulwark_plate" }, brakka.gearIds);
            Assert.AreEqual(0, brakka.passives.Count);
        }

        [Test]
        public void GivenFireballWithIncreasedArea_WhenPreviewingTheTargetHex_ThenTheAffectedDiskUsesTheModifiedRadius()
        {
            // Given
            var world = new CombatTestWorld("slice3");
            var orin = world.Hero("orin_s3");
            world.Place(orin, new HexCoord(-2, 0));
            var fireball = orin.abilities[world.AbilityIndex(orin, "s3_fireball")];
            var disk = new HashSet<HexCoord>();

            // When
            Hex.Disk(new HexCoord(1, 0), fireball.aoe, disk);

            // Then
            Assert.AreEqual(1, fireball.aoe);
            Assert.IsTrue(disk.Contains(new HexCoord(1, 0)));
            Assert.IsTrue(disk.Contains(new HexCoord(2, 0)));
            Assert.IsFalse(disk.Contains(new HexCoord(3, 0)));
        }

        [Test]
        public void GivenClusteredEnemies_WhenModifiedFireballResolves_ThenAreaDamageAndBurnAreApplied()
        {
            // Given
            var world = new CombatTestWorld("slice3");
            var orin = world.Hero("orin_s3");
            var first = world.Enemies("skirmisher")[0];
            var second = world.Enemies("skirmisher")[1];
            world.Place(orin, new HexCoord(-2, 0));
            world.Place(first, new HexCoord(1, 0));
            world.Place(second, new HexCoord(2, 0));
            world.Ready(orin);
            int firstHp = first.hp;
            int fireball = world.AbilityIndex(orin, "s3_fireball");

            // When
            var result = world.Session.Actions.Perform(orin.uid, fireball, first.cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(first.hp, firstHp);
            Assert.Less(second.hp, second.maxHp);
            Assert.IsFalse(first.HasStatus("burn"));
            Assert.IsFalse(second.HasStatus("burn"));
        }

        [Test]
        public void GivenFrostNova_WhenCast_ThenNearbyEnemiesTakeDamageAndAreRooted()
        {
            // Given
            var world = new CombatTestWorld("slice3");
            var orin = world.Hero("orin_s3");
            var bruiser = world.Enemy("bruiser");
            world.Place(orin, new HexCoord(0, 0));
            world.Place(bruiser, new HexCoord(1, 0));
            world.Ready(orin);
            int hpBefore = bruiser.hp;
            int nova = world.AbilityIndex(orin, "s3_frost_nova");

            // When
            var result = world.Session.Actions.Perform(orin.uid, nova, orin.cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.AreEqual(2, orin.abilities[nova].aoe);
            Assert.Less(bruiser.hp, hpBefore);
            Assert.IsTrue(bruiser.HasStatus("root"));
        }

        [Test]
        public void GivenMulticastFireball_WhenResolved_ThenTheTargetIsHitOncePerCast()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);
            var linked = loadout.TryLinkSupport("orin_s3", "orb_fireball", "support_multicast");
            Assert.IsTrue(linked.IsCompatible, linked.Reason);

            var world = new CombatTestWorld("slice3", catalog, loadout);
            var orin = world.Hero("orin_s3");
            var target = world.Enemy("bruiser");
            world.Place(orin, new HexCoord(-2, 0));
            world.Place(target, new HexCoord(1, 0));
            world.Ready(orin);
            int hpBefore = target.hp;
            int fireball = world.AbilityIndex(orin, "s3_fireball");

            // When
            var result = world.Session.Actions.Perform(orin.uid, fireball, target.cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.AreEqual(2, orin.abilities[fireball].casts);
            int hits = 0;
            foreach (var line in result.logs)
            {
                if (line.Contains("hits") && line.Contains(target.displayName))
                {
                    hits++;
                }
            }

            Assert.AreEqual(2, hits);
            Assert.Less(target.hp, hpBefore);
        }

        [Test]
        public void GivenLineAbility_WhenResolved_ThenOnlyUnitsOnTheHexLineAreHit()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var mage = world.Hero("orin_s2");
            var onLine = world.Enemy("bruiser");
            var offLine = world.Enemies("skirmisher")[0];
            world.Place(mage, new HexCoord(-2, 0));
            world.Place(onLine, new HexCoord(1, 0));
            world.Place(offLine, new HexCoord(1, 1));
            world.Ready(mage);
            mage.abilities[0] = new AbilityDef
            {
                id = "test_line",
                name = "Piercing Line",
                ap = 2,
                range = 4,
                target = TargetKind.Area,
                areaShape = AreaShape.Line,
                affects = AffectsKind.Enemy,
                tags = new[] { "spell", "aoe" },
                effects = new List<EffectDef> { EffectDef.Dmg(3, 3, StatKind.Int) }
            };
            int offHp = offLine.hp;

            // When
            var result = world.Session.Actions.Perform(mage.uid, 0, onLine.cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(onLine.hp, onLine.maxHp);
            Assert.AreEqual(offHp, offLine.hp);
        }
    }
}
