using NUnit.Framework;
using Tactics.Runtime.Domain.Combat.AI;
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
            var world = new CombatTestWorld("buildcraft_ambush");
            var skirmisher = world.Enemy("skirmisher");
            var warrior = world.PartyMember("brakka_s4");
            var mage = world.PartyMember("orin_s4");
            world.Place(skirmisher, new CellCoord(0, 0));
            world.Place(warrior, new CellCoord(1, 0));
            world.Place(mage, new CellCoord(-1, 0));
            world.Place(world.PartyMember("iona_s4"), new CellCoord(-2, 2));
            world.Place(world.PartyMember("vex_s4"), new CellCoord(-2, -2));
            world.Place(world.Enemy("bruiser"), new CellCoord(3, 2));
            world.Place(world.Enemies("skirmisher")[1], new CellCoord(3, -2));
            world.Ready(skirmisher);
            warrior.SetHealth(warrior.MaxHealth);
            mage.SetHealth(4);
            var planner = new EnemyPlanner(world.Session.Grid, world.Session.Actions, world.Session.Characters);

            // When
            var plan = planner.MakePlan(skirmisher.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(mage.Cell, plan.target);
        }

        [Test]
        public void GivenClusteredPartyMembers_WhenCasterPlans_ThenItPrefersTheAreaBurst()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            var caster = world.SpawnEnemy("caster", new CellCoord(4, -1));
            world.Place(world.PartyMember("brakka_s4"), new CellCoord(1, -1));
            world.Place(world.PartyMember("iona_s4"), new CellCoord(1, 0));
            world.Place(world.PartyMember("vex_s4"), new CellCoord(2, -1));
            world.Place(world.PartyMember("orin_s4"), new CellCoord(-3, 2));
            world.Place(world.Enemy("bruiser"), new CellCoord(4, -3));
            world.Place(world.Enemy("skirmisher"), new CellCoord(3, 2));
            world.Ready(caster);
            var planner = new EnemyPlanner(world.Session.Grid, world.Session.Actions, world.Session.Characters);

            // When
            var plan = planner.MakePlan(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_cinder", world.Session.Actions.Spec(caster.Uid, plan.abilityIndex).TemplateId);
        }

        [Test]
        public void GivenSeparatedPartyMembers_WhenCasterPlans_ThenItPrefersTheSingleTargetBolt()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            var caster = world.SpawnEnemy("caster", new CellCoord(4, -4));
            world.Place(world.PartyMember("brakka_s4"), new CellCoord(0, -4));
            world.Place(world.PartyMember("iona_s4"), new CellCoord(-4, 3));
            world.Place(world.PartyMember("vex_s4"), new CellCoord(-4, 1));
            world.Place(world.PartyMember("orin_s4"), new CellCoord(-2, 4));
            world.Place(world.Enemy("bruiser"), new CellCoord(3, 2));
            world.Place(world.Enemy("skirmisher"), new CellCoord(4, 2));
            world.Ready(caster);
            var planner = new EnemyPlanner(world.Session.Grid, world.Session.Actions, world.Session.Characters);

            // When
            var plan = planner.MakePlan(caster.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("s2_hexbolt", world.Session.Actions.Spec(caster.Uid, plan.abilityIndex).TemplateId);
        }

        [Test]
        public void GivenTauntedBruiser_WhenPlanning_ThenOnlyTheTauntingPartyMemberIsTargeted()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            var bruiser = world.Enemy("bruiser");
            var warrior = world.PartyMember("brakka_s4");
            var mage = world.PartyMember("orin_s4");
            world.Place(bruiser, new CellCoord(0, 0));
            world.Place(warrior, new CellCoord(1, 0));
            world.Place(mage, new CellCoord(-1, 0));
            world.Place(world.PartyMember("iona_s4"), new CellCoord(-2, 2));
            world.Place(world.PartyMember("vex_s4"), new CellCoord(-2, -2));
            world.Place(world.Enemies("skirmisher")[0], new CellCoord(3, 2));
            world.Place(world.Enemies("skirmisher")[1], new CellCoord(3, -2));
            world.Ready(bruiser);
            mage.SetHealth(3);
            bruiser.AddCondition(CatalogFind.Condition(world.Session.Catalog, "taunt"), 1, 0, warrior.Uid);
            bruiser.BeginTurn(true);
            world.Ready(bruiser);
            var planner = new EnemyPlanner(world.Session.Grid, world.Session.Actions, world.Session.Characters);

            // When
            var plan = planner.MakePlan(bruiser.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual(warrior.Cell, plan.target);
        }

        [Test]
        public void GivenSkirmisher_WhenPlanning_ThenTheEnemyStillSelectsATarget()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            var skirmisher = world.Enemy("skirmisher");
            world.Place(skirmisher, new CellCoord(0, 0));
            world.Place(world.PartyMember("brakka_s4"), new CellCoord(1, 0));
            world.Place(world.PartyMember("orin_s4"), new CellCoord(-1, 0));
            world.Place(world.PartyMember("iona_s4"), new CellCoord(-2, 2));
            world.Place(world.PartyMember("vex_s4"), new CellCoord(-2, -2));
            world.Place(world.Enemy("bruiser"), new CellCoord(3, 2));
            world.Place(world.Enemies("skirmisher")[1], new CellCoord(3, -2));
            world.Ready(skirmisher);
            var planner = new EnemyPlanner(world.Session.Grid, world.Session.Actions, world.Session.Characters);

            // When
            var plan = planner.MakePlan(skirmisher.Uid);

            // Then
            Assert.IsNotNull(plan);
            Assert.AreEqual("attack", world.Session.Actions.Spec(skirmisher.Uid, plan.abilityIndex).TemplateId);
        }
    }
}
