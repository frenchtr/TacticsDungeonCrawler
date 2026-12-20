using NUnit.Framework;
using Tactics.Runtime.Domain.AI;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Tests.EditMode.Combat
{
    public class EnemyPlannerTests
    {
        [Test]
        public void GivenWoundedAndHealthyHeroes_WhenSkirmisherPlans_ThenItTargetsTheWoundedHero()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var skirmisher = world.Enemy("skirmisher");
            var warrior = world.Hero("brakka_s2");
            var mage = world.Hero("orin_s2");
            world.Place(skirmisher, new HexCoord(0, 0));
            world.Place(warrior, new HexCoord(1, 0));
            world.Place(mage, new HexCoord(-1, 0));
            world.Place(world.Hero("iona_s2"), new HexCoord(-2, 2));
            world.Place(world.Hero("vex_s2"), new HexCoord(-2, -2));
            world.Place(world.Enemy("bruiser"), new HexCoord(3, 2));
            world.Place(world.Enemies("skirmisher")[1], new HexCoord(3, -2));
            world.Ready(skirmisher);
            warrior.hp = warrior.maxHp;
            mage.hp = 4;
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(skirmisher.uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(mage.cell, plan.target);
        }

        [Test]
        public void GivenClusteredHeroes_WhenCasterPlans_ThenItPrefersTheAreaBurst()
        {
            // Given
            var world = new CombatTestWorld("slice2b");
            var caster = world.Enemy("caster");
            world.Place(caster, new HexCoord(4, -1));
            world.Place(world.Hero("brakka_s2"), new HexCoord(1, -1));
            world.Place(world.Hero("iona_s2"), new HexCoord(1, 0));
            world.Place(world.Hero("vex_s2"), new HexCoord(2, -1));
            world.Place(world.Hero("orin_s2"), new HexCoord(-3, 2));
            world.Place(world.Enemy("bruiser"), new HexCoord(4, -3));
            world.Place(world.Enemy("skirmisher"), new HexCoord(3, 2));
            world.Ready(caster);
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(caster.uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_cinder", world.Session.Actions.Spec(caster.uid, plan.abilityIndex).id);
        }

        [Test]
        public void GivenSeparatedHeroes_WhenCasterPlans_ThenItPrefersTheSingleTargetBolt()
        {
            // Given
            var world = new CombatTestWorld("slice2b");
            var caster = world.Enemy("caster");
            world.Place(caster, new HexCoord(4, -4));
            world.Place(world.Hero("brakka_s2"), new HexCoord(0, -4));
            world.Place(world.Hero("iona_s2"), new HexCoord(-4, 3));
            world.Place(world.Hero("vex_s2"), new HexCoord(-4, 1));
            world.Place(world.Hero("orin_s2"), new HexCoord(-2, 4));
            world.Place(world.Enemy("bruiser"), new HexCoord(3, 2));
            world.Place(world.Enemy("skirmisher"), new HexCoord(4, 2));
            world.Ready(caster);
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(caster.uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_hexbolt", world.Session.Actions.Spec(caster.uid, plan.abilityIndex).id);
        }

        [Test]
        public void GivenTauntedBruiser_WhenPlanning_ThenOnlyTheTauntingHeroIsTargeted()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var bruiser = world.Enemy("bruiser");
            var warrior = world.Hero("brakka_s2");
            var mage = world.Hero("orin_s2");
            world.Place(bruiser, new HexCoord(0, 0));
            world.Place(warrior, new HexCoord(1, 0));
            world.Place(mage, new HexCoord(-1, 0));
            world.Place(world.Hero("iona_s2"), new HexCoord(-2, 2));
            world.Place(world.Hero("vex_s2"), new HexCoord(-2, -2));
            world.Place(world.Enemies("skirmisher")[0], new HexCoord(3, 2));
            world.Place(world.Enemies("skirmisher")[1], new HexCoord(3, -2));
            world.Ready(bruiser);
            mage.hp = 3;
            bruiser.tauntSourceUid = warrior.uid;
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(bruiser.uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(warrior.cell, plan.target);
        }

        [Test]
        public void GivenSlice1Archer_WhenPlanning_ThenLegacyRangedAiStillSelectsATarget()
        {
            // Given
            var world = new CombatTestWorld("slice1");
            var archer = world.Enemy("archer");
            world.Ready(archer);
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(archer.uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("attack", world.Session.Actions.Spec(archer.uid, plan.abilityIndex).id);
        }
    }
}
