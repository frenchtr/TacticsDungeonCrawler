using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Templates;
using Tactics.Tests.EditMode.Combat;

namespace Tactics.Tests.EditMode.Effects
{
    public class EffectRuntimeTests
    {
        [Test]
        public void GivenAdjacentEnemy_WhenDamageEffectRuns_ThenHealthDropsAndHitIsLogged()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.Hero("brakka_s2");
            var bruiser = world.Enemy("bruiser");
            world.Place(warrior, new HexCoord(0, 0));
            world.Place(bruiser, new HexCoord(1, 0));
            world.Ready(warrior);
            int hpBefore = bruiser.hp;
            var resolver = CreateResolver(world);
            var ability = world.Session.Catalog.Abilities["attack"];
            var result = new AbilityResult { isOk = true, uid = warrior.uid, target = bruiser.cell };

            // When
            resolver.Apply(warrior, ability, bruiser, result, 1f, null);

            // Then
            Assert.Less(bruiser.hp, hpBefore);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("hits") && line.Contains(bruiser.displayName)));
        }

        [Test]
        public void GivenWoundedAlly_WhenHealEffectRuns_ThenHealthIsRestoredAndHealIsLogged()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var cleric = world.Hero("iona_s2");
            var warrior = world.Hero("brakka_s2");
            world.Place(cleric, new HexCoord(0, 0));
            world.Place(warrior, new HexCoord(1, 0));
            world.Ready(cleric);
            warrior.hp = 10;
            var resolver = CreateResolver(world);
            var ability = world.Session.Catalog.Abilities["s2_heal"];
            var result = new AbilityResult { isOk = true, uid = cleric.uid, target = warrior.cell };

            // When
            resolver.Apply(cleric, ability, warrior, result, 1f, null);

            // Then
            Assert.Greater(warrior.hp, 10);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("heals") && line.Contains(warrior.displayName)));
        }

        [Test]
        public void GivenStatusesEnabled_WhenApplyStatusEffectRuns_ThenTargetReceivesTheStatus()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.Hero("vex_s2");
            var skirmisher = world.Enemy("skirmisher");
            world.Place(rogue, new HexCoord(0, 0));
            world.Place(skirmisher, new HexCoord(1, 0));
            world.Ready(rogue);
            var resolver = CreateResolver(world);
            var effects = new List<EffectDef> { EffectDef.Status("root", 1) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForUnits(
                rogue,
                skirmisher,
                world.Session.Catalog.Abilities["s2_hamstring"],
                EffectTrigger.OnAbilityHit,
                1f,
                result,
                skirmisher.cell,
                true,
                world.Session.Board,
                0,
                "Hamstring",
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.IsTrue(world.Session.Encounter.statuses);
            Assert.IsTrue(skirmisher.HasStatus("root"));
            Assert.IsTrue(result.logs.Exists(line => line.Contains("applies") && line.Contains("Rooted")));
        }

        [Test]
        public void GivenSlice1Encounter_WhenApplyStatusEffectRuns_ThenStatusesStayDisabled()
        {
            // Given
            var world = new CombatTestWorld("slice1");
            var hero = world.Session.Units[world.Session.HeroUids[0]];
            var enemy = world.Session.Units[world.Session.EnemyUids[0]];
            var resolver = CreateResolver(world);
            var effects = new List<EffectDef> { EffectDef.Status("guard", 1) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForUnits(
                hero,
                hero,
                null,
                EffectTrigger.OnAbilityHit,
                1f,
                result,
                hero.cell,
                true,
                world.Session.Board,
                0,
                "Defend",
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.IsFalse(world.Session.Encounter.statuses);
            Assert.IsFalse(hero.HasStatus("guard"));
            Assert.IsFalse(enemy.HasStatus("guard"));
        }

        [Test]
        public void GivenEmptyTile_WhenTeleportCastEffectsRun_ThenSourceOccupiesThatTile()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.Hero("vex_s2");
            world.Place(rogue, new HexCoord(-2, 0));
            world.Ready(rogue);
            var destination = new HexCoord(0, 0);
            var resolver = CreateResolver(world);
            var ability = world.Session.Catalog.Abilities["s2_step"];
            var result = new AbilityResult { isOk = true, uid = rogue.uid, target = destination };

            // When
            resolver.ApplyCastEffects(rogue, ability, destination, result, null);

            // Then
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(destination, rogue.cell);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("uses") && line.Contains("Shadowstep")));
        }

        [Test]
        public void GivenSpentActionPoints_WhenGainApEffectRuns_ThenSourceGainsThosePoints()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.Hero("brakka_s2");
            world.Ready(warrior);
            warrior.ap = 1;
            var resolver = CreateResolver(world);
            var effects = new List<EffectDef> { EffectDef.GainAP(2) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForUnits(
                warrior,
                warrior,
                "bloodlust",
                EffectTrigger.OnEnemyDefeated,
                1f,
                result,
                warrior.cell,
                false,
                world.Session.Board,
                0,
                "Bloodlust",
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.AreEqual(3, warrior.ap);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("gains 2 AP")));
        }

        [Test]
        public void GivenItemHost_WhenHealEffectListRuns_ThenAnyHostCanRestoreHealth()
        {
            // Given
            var world = new CombatTestWorld("slice4");
            var warrior = world.Hero("brakka_s4");
            world.Ready(warrior);
            warrior.hp = 8;
            var resolver = CreateResolver(world);
            var itemHost = world.Session.Catalog.Items["health_potion"];
            var effects = new List<EffectDefinition>
            {
                new EffectDefinition("health_potion:heal", EffectKind.Heal, 6, 6, 0, 0, StatKind.None, string.Empty)
            };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForUnits(
                warrior,
                warrior,
                itemHost,
                EffectTrigger.OnItemUse,
                1f,
                result,
                warrior.cell,
                false,
                world.Session.Board,
                0,
                itemHost.name,
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.Greater(warrior.hp, 8);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Health Potion") && line.Contains("heals")));
        }

        [Test]
        public void GivenStatusHost_WhenDamageEffectListRuns_ThenTickDamageCanUseTheSharedPath()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var bruiser = world.Enemy("bruiser");
            var warrior = world.Hero("brakka_s2");
            world.Place(bruiser, new HexCoord(1, 0));
            world.Place(warrior, new HexCoord(0, 0));
            int hpBefore = warrior.hp;
            var resolver = CreateResolver(world);
            var statusHost = world.Session.Catalog.Statuses["burn"];
            var effects = new List<EffectDef> { EffectDef.Dmg(3, 3, StatKind.None) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForUnits(
                bruiser,
                warrior,
                statusHost,
                EffectTrigger.OnStatusTick,
                1f,
                result,
                warrior.cell,
                false,
                world.Session.Board,
                0,
                statusHost.name,
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.Less(warrior.hp, hpBefore);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Burn") && line.Contains("hits")));
        }

        [Test]
        public void GivenActorPair_WhenSharedEffectsRun_ThenActorStateUpdatesWithoutUnitState()
        {
            // Given
            var catalog = new GameCatalog();
            Actor source = catalog.ActorTemplates["brakka_s2"].Create(CreateSpawn(1, "hero", catalog, new HexCoord(0, 0)));
            Actor target = catalog.ActorTemplates["bruiser"].Create(CreateSpawn(2, "enemy", catalog, new HexCoord(1, 0)));
            target.SetHp(20);
            source.SetActionPoints(1);
            var resolver = new EffectResolver(
                catalog.Encounters["slice2a"],
                catalog,
                new CombatRandom((min, max) => min));
            var result = new AbilityResult { isOk = true };
            var damage = new EffectDefinition("actor:damage", EffectKind.Damage, 4, 4, 0, 0, StatKind.Str, string.Empty);
            var heal = new EffectDefinition("actor:heal", EffectKind.Heal, 3, 3, 0, 0, StatKind.None, string.Empty);
            var status = new EffectDefinition("actor:status", EffectKind.Status, 0, 0, 2, 0, StatKind.None, "root");
            var teleport = new EffectDefinition("actor:teleport", EffectKind.Teleport, 0, 0, 0, 0, StatKind.None, string.Empty);
            var gainAp = new EffectDefinition("actor:gainap", EffectKind.GainAP, 0, 0, 0, 2, StatKind.None, string.Empty);
            var destination = new HexCoord(2, 0);

            // When
            resolver.CreateEffect(damage).Apply(new EffectContext(source, target, "Strike", EffectTrigger.OnAbilityHit, 1f));
            int hpAfterDamage = target.Hp;
            resolver.CreateEffect(heal).Apply(new EffectContext(source, target, "Mend", EffectTrigger.OnAbilityHit, 1f));
            resolver.CreateEffect(status).Apply(new EffectContext(source, target, "Hamstring", EffectTrigger.OnAbilityHit, 1f));
            resolver.CreateEffect(teleport).Apply(new EffectContext(
                source,
                null,
                "Shadowstep",
                EffectTrigger.OnAbilityHit,
                1f,
                null,
                null,
                result,
                destination,
                true,
                null,
                0,
                "Shadowstep",
                null));
            resolver.CreateEffect(gainAp).Apply(new EffectContext(source, null, "Bloodlust", EffectTrigger.OnEnemyDefeated, 1f));

            // Then
            Assert.Less(hpAfterDamage, 20);
            Assert.Greater(target.Hp, hpAfterDamage);
            Assert.AreEqual(1, target.Statuses.Count);
            Assert.AreEqual("root", target.Statuses[0].TemplateId);
            Assert.AreEqual(destination, source.Cell);
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(3, source.Ap);
        }

        [Test]
        public void GivenShadowstepAbility_WhenPerformed_ThenActionSystemUsesTheTeleportStrategy()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.Hero("vex_s2");
            world.Place(rogue, new HexCoord(-2, 0));
            world.Ready(rogue);
            var destination = new HexCoord(0, 0);
            int step = world.AbilityIndex(rogue, "s2_step");

            // When
            var result = world.Session.Actions.Perform(rogue.uid, step, destination);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(destination, rogue.cell);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("uses") && line.Contains("Shadowstep")));
        }

        private static EffectResolver CreateResolver(CombatTestWorld world)
        {
            return new EffectResolver(
                world.Session.Encounter,
                world.Session.Catalog,
                new CombatRandom((min, max) => min),
                new PassiveResolver(),
                world.Session.Board);
        }

        private static ActorSpawn CreateSpawn(int uid, string team, GameCatalog catalog, HexCoord cell)
        {
            return new ActorSpawn(
                uid,
                team,
                cell,
                new CombatRules(),
                catalog.EncounterTemplates["slice2a"].Definition,
                new CombatRandom((min, max) => min),
                catalog);
        }
    }
}
