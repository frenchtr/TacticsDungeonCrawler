using NUnit.Framework;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Tests.EditMode.Combat
{
    public class Slice4BuildTests
    {
        [Test]
        public void GivenSlice4Catalog_WhenLoaded_ThenEquipmentPassivesAndWisdomAreAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var encounter = catalog.Encounters["slice4"];

            // Then
            Assert.IsTrue(encounter.builds);
            Assert.IsTrue(encounter.orbs);
            Assert.AreEqual(4, encounter.heroes.Length);
            Assert.GreaterOrEqual(catalog.Items.Count, 12);
            Assert.IsTrue(catalog.Passives.ContainsKey("passive_vitality"));
            Assert.IsTrue(catalog.Passives.ContainsKey("passive_renewal"));
            Assert.AreEqual(2, catalog.Heroes["brakka_s4"].wis);
            Assert.AreEqual(StatKind.Wis, catalog.Abilities["s3_healing_light"].effects[0].stat);
        }

        [Test]
        public void GivenEquippedVitalityWarrior_WhenBuildIsEvaluated_ThenMaxHealthIncludesBaseAndSources()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);

            // When
            var build = loadout.Evaluate("brakka_s4");

            // Then
            Assert.AreEqual(6, build.BaseStr);
            Assert.Greater(build.Str, build.BaseStr);
            Assert.Greater(build.MaxHp, 12 + build.BaseCon * 4);
            Assert.IsTrue(build.Contributions.Exists(c => c.Source == "Vitality" && c.Stat == "Max HP"));
            Assert.IsTrue(build.Contributions.Exists(c => c.Source == "Iron Sword" && c.Stat == "STR"));
        }

        [Test]
        public void GivenPartyInventory_WhenWeaponIsTransferred_ThenTheOtherCharacterReceivesIt()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);
            string original = loadout.EquippedItemId("vex_s4", EquipmentSlot.Weapon);

            // When
            var result = loadout.TryTransferEquipment("vex_s4", "brakka_s4", EquipmentSlot.Weapon);

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            Assert.AreEqual(original, loadout.EquippedItemId("brakka_s4", EquipmentSlot.Weapon));
            Assert.IsTrue(string.IsNullOrEmpty(loadout.EquippedItemId("vex_s4", EquipmentSlot.Weapon)));
        }

        [Test]
        public void GivenInventoryPassive_WhenAssigned_ThenTheCharacterBuildListsTheOrb()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);

            // When
            var assigned = loadout.TryAssignPassive("iona_s4", "passive_bulwark");
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var result = assigned;
            var build = loadout.Evaluate("iona_s4");

            // Then
            Assert.IsTrue(result.IsCompatible, result.Reason);
            CollectionAssert.Contains(build.PassiveOrbIds, "passive_bulwark");
            Assert.AreEqual(0.75f, build.BulwarkMult, 0.001f);
        }

        [Test]
        public void GivenHunterEdge_WhenComparedAgainstIronSword_ThenTheControlledDamagePerkIsVisible()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            string comparison = BuildInspector.Compare(catalog, catalog.Items["hunter_edge"], catalog.Items["iron_sword"]);

            // Then
            StringAssert.Contains("Hunter's Edge", comparison);
            StringAssert.Contains("controlled", comparison.ToLowerInvariant());
        }

        [Test]
        public void GivenChangedEquipment_WhenSlice4CombatStarts_ThenTheHeroUsesTheEvaluatedBuild()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);
            loadout.TryUnequip("brakka_s4", EquipmentSlot.Weapon);
            loadout.TryEquip("brakka_s4", "executioner_axe");
            var expected = loadout.Evaluate("brakka_s4");

            // When
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var warrior = world.Hero("brakka_s4");

            // Then
            Assert.AreEqual(expected.Str, warrior.str);
            Assert.AreEqual(expected.MaxHp, warrior.maxHp);
            Assert.AreEqual(expected.LowHealthDamageMult, warrior.lowHealthWeaponMult, 0.001f);
            Assert.Greater(warrior.abilities.Count, 0);
        }

        [Test]
        public void GivenRetaliationOrb_WhenTheHeroIsStruck_ThenTheAttackerTakesRetaliationThroughCombatResolution()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);
            var assigned = loadout.TryAssignPassive("iona_s4", "passive_retaliation");
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var cleric = world.Hero("iona_s4");
            var attackers = world.Enemies("skirmisher");
            var skirmisher = attackers[0];
            world.Place(cleric, new HexCoord(0, 0));
            world.Place(skirmisher, new HexCoord(1, 0));
            world.Ready(skirmisher);
            int attackerHp = skirmisher.hp;
            int lunge = world.AbilityIndex(skirmisher, "s2_lunge");

            // When
            var result = world.Session.Actions.Perform(skirmisher.uid, lunge, cleric.cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(cleric.isAlive);
            Assert.Less(skirmisher.hp, attackerHp);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Retaliation")));
        }

        [Test]
        public void GivenOpportunistOrb_WhenAttackingARootedEnemy_ThenOutgoingDamageUsesThePassiveMultiplier()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);
            var assigned = loadout.TryAssignPassive("orin_s4", "passive_opportunist");
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var mage = world.Hero("orin_s4");
            var bruiser = world.Enemy("bruiser");
            world.Place(mage, new HexCoord(0, 0));
            world.Place(bruiser, new HexCoord(2, 0));
            world.Ready(mage);
            bruiser.AddStatus("root", 2, 0, mage.uid);
            var resolver = new PassiveResolver();

            // When
            float multiplier = resolver.OutgoingDamageMultiplier(mage, bruiser, mage.abilities[0]);

            // Then
            Assert.Greater(mage.opportunistMult, 1f);
            Assert.AreEqual(mage.opportunistMult, multiplier, 0.001f);
        }

        [Test]
        public void GivenRenewalOrb_WhenTheEncounterEnds_ThenTheHeroRegainsHealth()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);
            var assigned = loadout.TryAssignPassive("brakka_s4", "passive_renewal");
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            var world = new CombatTestWorld("slice4", catalog, loadout.Orbs, loadout);
            var warrior = world.Hero("brakka_s4");
            warrior.hp = warrior.maxHp - 10;
            int before = warrior.hp;

            // When
            foreach (int uid in world.Session.EnemyUids)
            {
                world.Session.Units[uid].TrueDamage(999);
            }

            world.Session.CheckEnd();

            // Then
            Assert.IsTrue(world.Session.isOver);
            Assert.Greater(warrior.hp, before);
        }

        [Test]
        public void GivenSlice3Sandbox_WhenAbilityOrbsAreAssigned_ThenSupportCompositionStillWorks()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyOrbLoadout.CreateSandbox(catalog);

            // When
            var fireball = loadout.Compose("orin_s3", "orb_fireball");

            // Then
            Assert.AreEqual(2, fireball.Ability.aoe);
            Assert.AreEqual(2, fireball.LinkedSupportIds.Count);
        }
    }
}
