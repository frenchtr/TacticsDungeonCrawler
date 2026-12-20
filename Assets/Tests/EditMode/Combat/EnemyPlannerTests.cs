using NUnit.Framework;
using Tactics.Runtime.Domain.AI;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Catalog;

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
            warrior.SetHp(warrior.MaxHp);
            mage.SetHp(4);
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(skirmisher.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(mage.Cell, plan.target);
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
            var plan = planner.MakePlan(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_cinder", world.Session.Actions.Spec(caster.Uid, plan.abilityIndex).TemplateId);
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
            var plan = planner.MakePlan(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_hexbolt", world.Session.Actions.Spec(caster.Uid, plan.abilityIndex).TemplateId);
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
            mage.SetHp(3);
            bruiser.AddStatus(CatalogFind.Status(world.Session.Catalog, "taunt"), 1, 0, warrior.Uid);
            bruiser.BeginTurn(true);
            world.Ready(bruiser);
            var planner = new EnemyPlanner(world.Session.Board, world.Session.Actions, world.Session.Units);

            // When
            var plan = planner.MakePlan(bruiser.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(warrior.Cell, plan.target);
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
            var plan = planner.MakePlan(archer.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("attack", world.Session.Actions.Spec(archer.Uid, plan.abilityIndex).TemplateId);
        }
    }
}
