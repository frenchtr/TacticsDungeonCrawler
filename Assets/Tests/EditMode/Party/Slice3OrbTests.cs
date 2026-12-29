using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;

using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Combat;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    public class Slice3OrbTests
    {
        [Test]
        public void GivenSlice3Catalog_WhenLoaded_ThenAbilityAndSupportOrbsAreAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var encounter = CatalogFind.Encounter(catalog, "ridge_watch");

            // Then
            Assert.AreEqual("ridge_watch", encounter.Id);
            Assert.AreEqual(4, encounter.PartyMembers.Length);
            Assert.GreaterOrEqual(CountKind(catalog, ItemKind.AbilityOrb), 24);
            Assert.GreaterOrEqual(CountSliceSupportOrbs(catalog), 6);
            Assert.AreEqual("s3_fireball", CatalogFind.Item(catalog, "orb_fireball").GrantedAbility.Id);
            Assert.AreEqual(0, CatalogFind.Character(catalog, "alden").Abilities.Length);
            Assert.AreEqual(0, CatalogFind.Character(catalog, "alden").StartingAbilityOrbs.Length);
        }

        [Test]
        public void GivenFireball_WhenIncreasedAreaIsEvaluated_ThenTheSupportIsCompatible()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var result = SupportCompatibility.Evaluate(CatalogFind.Ability(catalog, "s3_fireball"), CatalogFind.Item(catalog, "support_increased_area"));

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
        }

        [Test]
        public void GivenHealingLight_WhenBurningIsEvaluated_ThenTheSupportIsRejectedWithAReadableReason()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var result = SupportCompatibility.Evaluate(CatalogFind.Ability(catalog, "s3_healing_light"), CatalogFind.Item(catalog, "support_burning"));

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
            var result = SupportCompatibility.Evaluate(CatalogFind.Ability(catalog, "s3_shield_wall"), CatalogFind.Item(catalog, "support_increased_area"));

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
            var result = SupportCompatibility.Evaluate(CatalogFind.Ability(catalog, "s3_frost_nova"), CatalogFind.Item(catalog, "support_extended_range"));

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
            var fireball = CatalogFind.Ability(catalog, "s3_fireball");
            var area = CatalogFind.Item(catalog, "support_increased_area");
            var burning = CatalogFind.Item(catalog, "support_burning");

            // When
            var first = composer.Compose(fireball, new[] { area, burning });
            var second = composer.Compose(fireball, new[] { burning, area });

            // Then
            Assert.AreEqual(first.Runtime.AreaRadius, second.Runtime.AreaRadius);
            Assert.AreEqual(first.Runtime.ActionPoints, second.Runtime.ActionPoints);
            Assert.AreEqual(first.Runtime.Effects.Count, second.Runtime.Effects.Count);
            Assert.AreEqual(2, first.Runtime.AreaRadius);
            Assert.AreEqual(2, first.Runtime.Effects.Count);
            Assert.AreEqual(EffectKind.Condition, first.Runtime.Effects[1].Kind);
            Assert.AreEqual("burn", first.Runtime.Effects[1].Condition.Id);
            Assert.AreEqual(1, CatalogFind.Ability(catalog, "s3_fireball").AreaRadius);
        }

        [Test]
        public void GivenHeavyStrike_WhenIncreasedDamageIsLinked_ThenDamageMultiplierIncreases()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();

            // When
            var modified = composer.Compose(
                CatalogFind.Ability(catalog, "s3_heavy_strike"),
                new[] { CatalogFind.Item(catalog, "support_increased_damage") });

            // Then
            Assert.AreEqual(1.3f, modified.Runtime.DamageMultiplier, 0.001f);
            Assert.AreEqual(1f, CatalogFind.Ability(catalog, "s3_heavy_strike").DamageMultiplier);
        }

        [Test]
        public void GivenTwoReducedCostSupports_WhenComposed_ThenApCostStopsAtTheMinimum()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            IItemTemplate cheap = CreateReducedCostSupport("support_reduced_cost_b");

            // When
            var modified = composer.Compose(
                CatalogFind.Ability(catalog, "s3_shadowstep"),
                new[] { CatalogFind.Item(catalog, "support_reduced_cost"), cheap });

            // Then
            Assert.AreEqual(1, modified.Runtime.ActionPoints);
        }

        [Test]
        public void GivenFireball_WhenMulticastIsLinked_ThenTheAbilityCastsTwiceAtReducedEffectiveness()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();

            // When
            var modified = composer.Compose(
                CatalogFind.Ability(catalog, "s3_fireball"),
                new[] { CatalogFind.Item(catalog, "support_multicast") });

            // Then
            Assert.AreEqual(2, modified.Runtime.Casts);
            Assert.AreEqual(0.7f, modified.Runtime.DamageMultiplier, 0.001f);
        }

        [Test]
        public void GivenSandboxLoadout_WhenFireballIsInspected_ThenBaseSupportsAndModifiedStatsAreVisible()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);

            // When
            var modified = loadout.Compose(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"));
            string inspection = AbilityInspector.Describe(catalog, modified.BaseTemplate, modified);

            // Then
            Assert.AreEqual(2, modified.Runtime.AreaRadius);
            StringAssert.Contains("Increased Area", inspection);
            StringAssert.Contains("Burning", inspection);
            StringAssert.Contains("Modified:", inspection);
        }

        [Test]
        public void GivenTwoCharacters_WhenTheyLinkDifferentSupportsToFireball_ThenEachReceivesADifferentModifiedAbility()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();

            // When
            var orin = composer.Compose(
                CatalogFind.Ability(catalog, "s3_fireball"),
                new[] { CatalogFind.Item(catalog, "support_increased_area"), CatalogFind.Item(catalog, "support_burning") });
            var vex = composer.Compose(
                CatalogFind.Ability(catalog, "s3_fireball"),
                new[] { CatalogFind.Item(catalog, "support_multicast") });

            // Then
            Assert.AreEqual(2, orin.Runtime.AreaRadius);
            Assert.AreEqual(1, vex.Runtime.AreaRadius);
            Assert.AreEqual(1, orin.Runtime.Casts);
            Assert.AreEqual(2, vex.Runtime.Casts);
        }

        [Test]
        public void GivenEquippedAbilityOrb_WhenUnassigned_ThenTheCharacterLosesThatAction()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireball = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate frostNova = CatalogFind.Item(catalog, "orb_frost_nova");
            Assert.IsNotNull(loadout.CharacterOrbs(alden).FindAbility(fireball));
            Assert.IsNotNull(loadout.CharacterOrbs(alden).FindAbility(frostNova));

            // When
            var result = loadout.TryUnequipAbilityOrb(alden, fireball);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.IsNull(loadout.CharacterOrbs(alden).FindAbility(fireball));
            Assert.IsNotNull(loadout.CharacterOrbs(alden).FindAbility(frostNova));
            Assert.IsTrue(loadout.ContainsInInventory(fireball));
            CollectionAssert.DoesNotContain(AbilityTemplateIds(loadout.LoadoutAbilities(alden)), "s3_fireball");
            CollectionAssert.Contains(AbilityTemplateIds(loadout.LoadoutAbilities(alden)), "s3_frost_nova");
        }

        [Test]
        public void GivenEquippedAbilityItem_WhenSupportItemIsLinked_ThenTheGrantedAbilityUsesThatSupport()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyModel.CreateStartingParty(catalog);
            loadout.TryAddItem(CatalogFind.Item(catalog, "orb_fireball"));
            loadout.TryAddItem(CatalogFind.Item(catalog, "support_increased_area"));
            var equipped = loadout.TryEquipAbilityOrb(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"));
            Assert.IsTrue(equipped.IsCompatible, equipped.Reason);

            // When
            Item fireball = loadout.AbilityItems(CatalogFind.Character(catalog, "alden"))[0];
            var linked = loadout.TryLinkSupport(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_increased_area"));
            var abilities = loadout.LoadoutAbilities(CatalogFind.Character(catalog, "alden"));

            // Then
            Assert.AreEqual(ItemKind.AbilityOrb, fireball.Kind);
            Assert.AreEqual("s3_fireball", fireball.GrantedAbility.Id);
            Assert.IsTrue(linked.IsCompatible, linked.Reason);
            Assert.AreEqual(ItemKind.SupportOrb, fireball.LinkedSupports[0].Kind);
            Assert.AreEqual("support_increased_area", fireball.LinkedSupports[0].TemplateId);
            Assert.AreEqual(2, FindAbility(abilities, "s3_fireball").AreaRadius);
        }

        [Test]
        public void GivenHealingLight_WhenBurningIsLinked_ThenTheLoadoutRejectsTheLink()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            loadout.TryAddItem(CatalogFind.Item(catalog, "support_burning"));

            // When
            var result = loadout.TryLinkSupport(CatalogFind.Character(catalog, "sera"), CatalogFind.Item(catalog, "orb_healing_light"), CatalogFind.Item(catalog, "support_burning"));

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.IsFalse(string.IsNullOrEmpty(result.Reason));
        }

        [Test]
        public void GivenSlice3Encounter_WhenBuilt_ThenTheActionBarUsesEquippedAbilityOrbs()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");

            // When
            var orin = world.PartyMember("alden");
            var brakka = world.PartyMember("rowan");

            // Then
            Assert.AreEqual(4, orin.Abilities.Count);
            Assert.AreEqual("attack", orin.Abilities[0].TemplateId);
            Assert.AreEqual("defend", orin.Abilities[1].TemplateId);
            Assert.AreEqual("s3_fireball", orin.Abilities[2].TemplateId);
            Assert.AreEqual(2, orin.Abilities[2].AreaRadius);
            Assert.AreEqual("attack", brakka.Abilities[0].TemplateId);
            Assert.AreEqual("defend", brakka.Abilities[1].TemplateId);
            Assert.AreEqual("s3_shield_wall", brakka.Abilities[2].TemplateId);
            Assert.AreEqual("s2_challenge", brakka.Abilities[3].TemplateId);
            CollectionAssert.AreEqual(new[] { "war_hammer", "chain_vest" }, new[] { brakka.Equipment[0].Id, brakka.Equipment[1].Id });
            Assert.Greater(brakka.GrantedConditions.Count, 0);
        }

        [Test]
        public void GivenFireballWithIncreasedArea_WhenPreviewingTheTargetHex_ThenTheAffectedDiskUsesTheModifiedRadius()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var orin = world.PartyMember("alden");
            world.Place(orin, new CellCoord(2, 4));
            var fireball = orin.Abilities[world.AbilityIndex(orin, "s3_fireball")];
            var disk = new HashSet<CellCoord>();

            // When
            Square.Area(new CellCoord(5, 4), fireball.AreaRadius, disk);

            // Then
            Assert.AreEqual(2, fireball.AreaRadius);
            Assert.IsTrue(disk.Contains(new CellCoord(5, 4)));
            Assert.IsTrue(disk.Contains(new CellCoord(6, 4)));
            Assert.IsTrue(disk.Contains(new CellCoord(7, 4)));
            Assert.IsFalse(disk.Contains(new CellCoord(8, 4)));
        }

        [Test]
        public void GivenClusteredEnemies_WhenModifiedFireballResolves_ThenAreaDamageAndBurnAreApplied()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var orin = world.PartyMember("alden");
            var first = world.Enemy("skirmish_bruiser");
            var second = world.SpawnEnemy("bruiser", new CellCoord(6, 4));
            world.Place(orin, new CellCoord(2, 4));
            world.Place(first, new CellCoord(5, 4));
            world.Place(world.Enemies("skirmish_skirmisher")[0], new CellCoord(8, 6));
            world.Place(world.Enemies("skirmish_skirmisher")[1], new CellCoord(8, 2));
            world.Ready(orin);
            int firstHp = first.Health;
            int secondHp = second.Health;
            int fireball = world.AbilityIndex(orin, "s3_fireball");

            // When
            var result = world.Session.TryAbility(orin.Uid, fireball, first.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(first.IsAlive);
            Assert.IsTrue(second.IsAlive);
            Assert.Less(first.Health, firstHp);
            Assert.Less(second.Health, secondHp);
            Assert.IsTrue(first.HasCondition(CatalogFind.Condition(world.Session.Catalog, "burn")));
            Assert.IsTrue(second.HasCondition(CatalogFind.Condition(world.Session.Catalog, "burn")));
        }

        [Test]
        public void GivenFrostNova_WhenCast_ThenNearbyEnemiesTakeDamageAndAreRooted()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var orin = world.PartyMember("alden");
            var bruiser = world.Enemy("skirmish_bruiser");
            world.Place(orin, new CellCoord(4, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(orin);
            int hpBefore = bruiser.Health;
            int nova = world.AbilityIndex(orin, "s3_frost_nova");

            // When
            var result = world.Session.TryAbility(orin.Uid, nova, orin.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.AreEqual(2, orin.Abilities[nova].AreaRadius);
            Assert.Less(bruiser.Health, hpBefore);
            Assert.IsTrue(bruiser.HasCondition(CatalogFind.Condition(world.Session.Catalog, "root")));
        }

        [Test]
        public void GivenMulticastFireball_WhenResolved_ThenTheTargetIsHitOncePerCast()
        {
            // Given
            var catalog = new GameCatalog();
            var party = StartingPartyFixture.CreateOutfitted(catalog);
            var loadout = party;
            party.TryAddItem(CatalogFind.Item(catalog, "support_multicast"));
            var linked = party.TryLinkSupport(CatalogFind.Character(catalog, "alden"), CatalogFind.Item(catalog, "orb_fireball"), CatalogFind.Item(catalog, "support_multicast"));
            Assert.IsTrue(linked.IsCompatible, linked.Reason);

            var world = new CombatTestWorld("ridge_watch", catalog, party);
            var orin = world.PartyMember("alden");
            var target = world.Enemy("skirmish_bruiser");
            world.Place(orin, new CellCoord(2, 4));
            world.Place(target, new CellCoord(5, 4));
            world.Ready(orin);
            int hpBefore = target.Health;
            int fireball = world.AbilityIndex(orin, "s3_fireball");

            // When
            var result = world.Session.TryAbility(orin.Uid, fireball, target.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.AreEqual(2, orin.Abilities[fireball].Casts);
            int hits = 0;
            foreach (var line in result.logs)
            {
                if (line.Contains("hits") && line.Contains(target.DisplayName))
                {
                    hits++;
                }
            }

            Assert.AreEqual(2, hits);
            Assert.Less(target.Health, hpBefore);
        }

        [Test]
        public void GivenLineAbility_WhenResolved_ThenOnlyCharactersOnTheHexLineAreHit()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var mage = world.PartyMember("alden");
            var onLine = world.Enemy("skirmish_bruiser");
            var offLine = world.Enemies("skirmish_skirmisher")[0];
            world.Place(mage, new CellCoord(2, 4));
            world.Place(onLine, new CellCoord(5, 4));
            world.Place(offLine, new CellCoord(5, 5));
            world.Ready(mage);
            mage.AddAbility(new CatalogAbilityTemplate(
                "test_line",
                "Piercing Line",
                string.Empty,
                string.Empty,
                2,
                4,
                0,
                0,
                TargetKind.Area,
                AffectsKind.Enemy,
                AreaShape.Line,
                false,
                new[] { "ability", "aoe" },
                new IEffectTemplate[] { CatalogEffectTemplate.Damage("test_line:damage", 3, 3, StatKind.Power) }).Create());
            int line = world.AbilityIndex(mage, "test_line");
            int offHp = offLine.Health;

            // When
            var result = world.Session.TryAbility(mage.Uid, line, onLine.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(onLine.Health, onLine.MaxHealth);
            Assert.AreEqual(offHp, offLine.Health);
        }

        private static string[] AbilityTemplateIds(System.Collections.Generic.List<Ability> abilities)
        {
            var ids = new string[abilities.Count];
            for (int i = 0; i < abilities.Count; i++)
            {
                ids[i] = abilities[i].TemplateId;
            }

            return ids;
        }

        private static Ability FindAbility(System.Collections.Generic.List<Ability> abilities, string templateId)
        {
            for (int i = 0; i < abilities.Count; i++)
            {
                if (abilities[i].TemplateId == templateId)
                {
                    return abilities[i];
                }
            }

            Assert.Fail("Missing Ability " + templateId + ".");
            return null;
        }

        private static int CountKind(GameCatalog catalog, ItemKind kind)
        {
            int count = 0;
            for (int i = 0; i < catalog.ItemTemplates.Count; i++)
            {
                IItemTemplate item = catalog.ItemTemplates[i];
                if (item != null && item.Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountSliceSupportOrbs(GameCatalog catalog)
        {
            int count = 0;
            for (int i = 0; i < catalog.ItemTemplates.Count; i++)
            {
                IItemTemplate item = catalog.ItemTemplates[i];
                if (item != null && item.Kind == ItemKind.SupportOrb && item.Id.StartsWith("support_"))
                {
                    count++;
                }
            }

            return count;
        }

        private static IItemTemplate CreateReducedCostSupport(string id)
        {
            return new CatalogItemTemplate(
                id,
                "Reduced Cost",
                "support",
                "Reduces AP cost by 1, to a minimum of 1.",
                0, 0, 0, 0, 0, 0, 0, 0,
                false,
                false,
                EquipmentSlot.Accessory,
                EquipmentPerkKind.None,
                0,
                0,
                1f,
                "Reduced Cost",
                null,
                null,
                ItemKind.SupportOrb,
                ItemSlot.Support,
                "Reduces AP cost by 1, to a minimum of 1.",
                -1,
                0,
                0,
                0,
                0,
                1f,
                null,
                null,
                null,
                0,
                null,
                null,
                null,
                null,
                false,
                false,
                false,
                false,
                false,
                false,
                -1,
                0,
                0,
                0,
                0,
                1f);
        }
    }
}
