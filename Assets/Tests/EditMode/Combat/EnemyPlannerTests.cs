using NUnit.Framework;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class EnemyPlannerTests
    {
        [Test]
        public void GivenWoundedAndHealthyPartyMembers_WhenSkirmisherPlans_ThenItTargetsTheWoundedPartyMember()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var skirmisher = world.Enemy("skirmish_skirmisher");
            var warrior = world.PartyMember("rowan");
            var mage = world.PartyMember("alden");
            world.Place(skirmisher, new CellCoord(4, 4));
            world.Place(warrior, new CellCoord(5, 4));
            world.Place(mage, new CellCoord(3, 4));
            world.Place(world.PartyMember("sera"), new CellCoord(2, 6));
            world.Place(world.PartyMember("nyx"), new CellCoord(2, 2));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(7, 6));
            world.Place(world.Enemies("skirmish_skirmisher")[1], new CellCoord(7, 2));
            world.Ready(skirmisher);
            warrior.SetHealth(warrior.MaxHealth);
            mage.SetHealth(4);
            // When
            var plan = world.Session.PlanEnemy(skirmisher.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(mage.Cell, plan.target);
        }

        [Test]
        public void GivenClusteredPartyMembers_WhenCasterPlans_ThenItPrefersTheAreaBurst()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var caster = world.SpawnEnemy("caster", new CellCoord(8, 3));
            world.Place(world.PartyMember("rowan"), new CellCoord(5, 3));
            world.Place(world.PartyMember("sera"), new CellCoord(5, 4));
            world.Place(world.PartyMember("nyx"), new CellCoord(6, 3));
            world.Place(world.PartyMember("alden"), new CellCoord(1, 6));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(8, 1));
            world.Place(world.Enemy("skirmish_skirmisher"), new CellCoord(7, 6));
            world.Ready(caster);
            // When
            var plan = world.Session.PlanEnemy(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_cinder", world.AbilityTemplateId(caster.Uid, plan.abilityIndex));
        }

        [Test]
        public void GivenSeparatedPartyMembers_WhenCasterPlans_ThenItPrefersTheSingleTargetBolt()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var caster = world.SpawnEnemy("caster", new CellCoord(8, 8));
            world.Place(world.PartyMember("rowan"), new CellCoord(8, 4));
            world.Place(world.PartyMember("sera"), new CellCoord(1, 14));
            world.Place(world.PartyMember("nyx"), new CellCoord(14, 1));
            world.Place(world.PartyMember("alden"), new CellCoord(14, 14));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(7, 8));
            world.Place(world.Enemy("skirmish_skirmisher"), new CellCoord(9, 8));
            world.Ready(caster);
            // When
            var plan = world.Session.PlanEnemy(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_hexbolt", world.AbilityTemplateId(caster.Uid, plan.abilityIndex));
        }

        [Test]
        public void GivenTauntedBruiser_WhenPlanning_ThenOnlyTheTauntingPartyMemberIsTargeted()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var bruiser = world.Enemy("skirmish_bruiser");
            var warrior = world.PartyMember("rowan");
            var mage = world.PartyMember("alden");
            world.Place(bruiser, new CellCoord(4, 4));
            world.Place(warrior, new CellCoord(5, 4));
            world.Place(mage, new CellCoord(3, 4));
            world.Place(world.PartyMember("sera"), new CellCoord(2, 6));
            world.Place(world.PartyMember("nyx"), new CellCoord(2, 2));
            world.Place(world.Enemies("skirmish_skirmisher")[0], new CellCoord(7, 6));
            world.Place(world.Enemies("skirmish_skirmisher")[1], new CellCoord(7, 2));
            world.Ready(bruiser);
            mage.SetHealth(3);
            bruiser.AddCondition(CatalogFind.Condition(world.Session.Catalog, "taunt"), 1, 0, warrior.Uid);
            bruiser.BeginTurn(true);
            world.Ready(bruiser);
            // When
            var plan = world.Session.PlanEnemy(bruiser.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(warrior.Cell, plan.target);
        }

        [Test]
        public void GivenEnemyCasterWithEnoughMana_WhenPlanning_ThenItUsesALegalManaAbility()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var caster = world.SpawnEnemy("caster", new CellCoord(8, 8));
            world.Place(world.PartyMember("rowan"), new CellCoord(8, 4));
            world.Place(world.PartyMember("sera"), new CellCoord(1, 14));
            world.Place(world.PartyMember("nyx"), new CellCoord(14, 1));
            world.Place(world.PartyMember("alden"), new CellCoord(14, 14));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(7, 8));
            world.Place(world.Enemy("skirmish_skirmisher"), new CellCoord(9, 8));
            world.Ready(caster);
            Assert.GreaterOrEqual(caster.Mana, 5);

            // When
            var plan = world.Session.PlanEnemy(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_hexbolt", world.AbilityTemplateId(caster.Uid, plan.abilityIndex));
            Assert.AreEqual(5, caster.Abilities[plan.abilityIndex].ManaCost);
        }

        [Test]
        public void GivenEnemyCasterWithShortMana_WhenPlanning_ThenItUsesAZeroCostAbilityAttackOrDefend()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var caster = world.SpawnEnemy("caster", new CellCoord(8, 8));
            world.Place(world.PartyMember("rowan"), new CellCoord(8, 7));
            world.Place(world.PartyMember("sera"), new CellCoord(1, 14));
            world.Place(world.PartyMember("nyx"), new CellCoord(14, 1));
            world.Place(world.PartyMember("alden"), new CellCoord(14, 14));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(7, 8));
            world.Place(world.Enemy("skirmish_skirmisher"), new CellCoord(9, 8));
            world.Ready(caster);
            caster.SetMana(0);

            // When
            var plan = world.Session.PlanEnemy(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            string abilityId = world.AbilityTemplateId(caster.Uid, plan.abilityIndex);
            Assert.AreEqual(0, caster.Abilities[plan.abilityIndex].ManaCost);
            Assert.IsTrue(abilityId == "attack" || abilityId == "defend" || caster.Abilities[plan.abilityIndex].ManaCost == 0);
        }

        [Test]
        public void GivenRootedEnemyCasterWithShortMana_WhenPlanning_ThenItFallsBackToDefend()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var caster = world.SpawnEnemy("caster", new CellCoord(8, 8));
            world.Place(world.PartyMember("rowan"), new CellCoord(8, 4));
            world.Place(world.PartyMember("sera"), new CellCoord(1, 14));
            world.Place(world.PartyMember("nyx"), new CellCoord(14, 1));
            world.Place(world.PartyMember("alden"), new CellCoord(14, 14));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(7, 8));
            world.Place(world.Enemy("skirmish_skirmisher"), new CellCoord(9, 8));
            caster.AddCondition(CatalogFind.Condition(world.Session.Catalog, "root"), 1, 0, caster.Uid);
            caster.BeginTurn(true);
            world.Ready(caster);
            caster.SetMana(0);
            Assert.IsTrue(caster.IsRootedNow);

            // When
            var plan = world.Session.PlanEnemy(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("defend", world.AbilityTemplateId(caster.Uid, plan.abilityIndex));
        }

        [Test]
        public void GivenRootedEnemyWithoutShortMana_WhenPlanning_ThenItDoesNotFallBackToDefend()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var bruiser = world.Enemy("skirmish_bruiser");
            world.Place(bruiser, new CellCoord(8, 8));
            world.Place(world.PartyMember("rowan"), new CellCoord(1, 1));
            world.Place(world.PartyMember("sera"), new CellCoord(1, 14));
            world.Place(world.PartyMember("nyx"), new CellCoord(14, 1));
            world.Place(world.PartyMember("alden"), new CellCoord(14, 14));
            world.Place(world.Enemy("skirmish_skirmisher"), new CellCoord(9, 8));
            world.Place(world.Enemies("skirmish_skirmisher")[1], new CellCoord(7, 8));
            bruiser.AddCondition(CatalogFind.Condition(world.Session.Catalog, "root"), 1, 0, bruiser.Uid);
            bruiser.BeginTurn(true);
            world.Ready(bruiser);
            Assert.IsTrue(bruiser.IsRootedNow);

            // When
            var plan = world.Session.PlanEnemy(bruiser.Uid);

            // Then
            Assert.IsNull(plan);
        }

        [Test]
        public void GivenSkirmisher_WhenPlanning_ThenTheEnemyStillSelectsATarget()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            var skirmisher = world.Enemy("skirmish_skirmisher");
            world.Place(skirmisher, new CellCoord(4, 4));
            world.Place(world.PartyMember("rowan"), new CellCoord(5, 4));
            world.Place(world.PartyMember("alden"), new CellCoord(3, 4));
            world.Place(world.PartyMember("sera"), new CellCoord(2, 6));
            world.Place(world.PartyMember("nyx"), new CellCoord(2, 2));
            world.Place(world.Enemy("skirmish_bruiser"), new CellCoord(7, 6));
            world.Place(world.Enemies("skirmish_skirmisher")[1], new CellCoord(7, 2));
            world.Ready(skirmisher);
            // When
            var plan = world.Session.PlanEnemy(skirmisher.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("attack", world.AbilityTemplateId(skirmisher.Uid, plan.abilityIndex));
        }
    }
}
