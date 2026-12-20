using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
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
            int hpBefore = bruiser.Hp;
            var resolver = CreateResolver(world);
            Ability ability = CatalogFind.Ability(world.Session.Catalog, "attack").Create();
            var result = new AbilityResult { isOk = true, uid = warrior.Uid, target = bruiser.Cell };

            // When
            resolver.Apply(warrior, ability, bruiser, result, 1f, null);

            // Then
            Assert.Less(bruiser.Hp, hpBefore);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("hits") && line.Contains(bruiser.DisplayName)));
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
            warrior.SetHp(10);
            var resolver = CreateResolver(world);
            Ability ability = CatalogFind.Ability(world.Session.Catalog, "s2_heal").Create();
            var result = new AbilityResult { isOk = true, uid = cleric.Uid, target = warrior.Cell };

            // When
            resolver.Apply(cleric, ability, warrior, result, 1f, null);

            // Then
            Assert.Greater(warrior.Hp, 10);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("heals") && line.Contains(warrior.DisplayName)));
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
            var effects = new List<IEffectTemplate> { CatalogEffectTemplate.ApplyStatus("hamstring:root", CatalogFind.Status(world.Session.Catalog, "root"), 1) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForActor(
                rogue,
                skirmisher,
                CatalogFind.Ability(world.Session.Catalog, "s2_hamstring"),
                EffectTrigger.OnAbilityHit,
                1f,
                result,
                skirmisher.Cell,
                true,
                world.Session.Board,
                0,
                "Hamstring",
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.IsTrue(world.Session.Encounter.Statuses);
            Assert.IsTrue(skirmisher.HasStatus(CatalogFind.Status(world.Session.Catalog, "root")));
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
            var effects = new List<IEffectTemplate> { CatalogEffectTemplate.ApplyStatus("defend:guard", CatalogFind.Status(world.Session.Catalog, "guard"), 1) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForActor(
                hero,
                hero,
                null,
                EffectTrigger.OnAbilityHit,
                1f,
                result,
                hero.Cell,
                true,
                world.Session.Board,
                0,
                "Defend",
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.IsFalse(world.Session.Encounter.Statuses);
            Assert.IsFalse(hero.HasStatus(CatalogFind.Status(world.Session.Catalog, "guard")));
            Assert.IsFalse(enemy.HasStatus(CatalogFind.Status(world.Session.Catalog, "guard")));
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
            Ability ability = CatalogFind.Ability(world.Session.Catalog, "s2_step").Create();
            var result = new AbilityResult { isOk = true, uid = rogue.Uid, target = destination };

            // When
            resolver.ApplyCastEffects(rogue, ability, destination, result, null);

            // Then
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(destination, rogue.Cell);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("uses") && line.Contains("Shadowstep")));
        }

        [Test]
        public void GivenSpentActionPoints_WhenGainApEffectRuns_ThenSourceGainsThosePoints()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.Hero("brakka_s2");
            world.Ready(warrior);
            warrior.SetActionPoints(1);
            var resolver = CreateResolver(world);
            var effects = new List<IEffectTemplate> { CatalogEffectTemplate.GainAp("bloodlust:ap", 2) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForActor(
                warrior,
                warrior,
                "bloodlust",
                EffectTrigger.OnEnemyDefeated,
                1f,
                result,
                warrior.Cell,
                false,
                world.Session.Board,
                0,
                "Bloodlust",
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.AreEqual(3, warrior.Ap);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("gains 2 AP")));
        }

        [Test]
        public void GivenItemHost_WhenHealEffectListRuns_ThenAnyHostCanRestoreHealth()
        {
            // Given
            var world = new CombatTestWorld("slice4");
            var warrior = world.Hero("brakka_s4");
            world.Ready(warrior);
            warrior.SetHp(8);
            var resolver = CreateResolver(world);
            var itemHost = CatalogFind.Item(world.Session.Catalog, "health_potion");
            var effects = new List<IEffectTemplate>
            {
                CatalogEffectTemplate.Heal("health_potion:heal", 6, 6, StatKind.None)
            };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForActor(
                warrior,
                warrior,
                itemHost,
                EffectTrigger.OnItemUse,
                1f,
                result,
                warrior.Cell,
                false,
                world.Session.Board,
                0,
                itemHost.Name,
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.Greater(warrior.Hp, 8);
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
            int hpBefore = warrior.Hp;
            var resolver = CreateResolver(world);
            var statusHost = CatalogFind.Status(world.Session.Catalog, "burn");
            var effects = new List<IEffectTemplate> { CatalogEffectTemplate.Damage("burn:tick", 3, 3, StatKind.None) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForActor(
                bruiser,
                warrior,
                statusHost,
                EffectTrigger.OnStatusTick,
                1f,
                result,
                warrior.Cell,
                false,
                world.Session.Board,
                0,
                statusHost.Name,
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.Less(warrior.Hp, hpBefore);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Burn") && line.Contains("hits")));
        }

        [Test]
        public void GivenActorPair_WhenSharedEffectsRun_ThenActorStateUpdatesWithoutUnitState()
        {
            // Given
            var catalog = new GameCatalog();
            Actor source = CatalogFind.Actor(catalog, "brakka_s2").Create(CreateSpawn(1, "hero", catalog, new HexCoord(0, 0)));
            Actor target = CatalogFind.Actor(catalog, "bruiser").Create(CreateSpawn(2, "enemy", catalog, new HexCoord(1, 0)));
            target.SetHp(20);
            source.SetActionPoints(1);
            var resolver = new EffectResolver(
                CatalogFind.Encounter(catalog, "slice2a"),
                catalog,
                new CombatRandom((min, max) => min));
            var result = new AbilityResult { isOk = true };
            IEffectTemplate damage = CatalogEffectTemplate.Damage("actor:damage", 4, 4, StatKind.Str);
            IEffectTemplate heal = CatalogEffectTemplate.Heal("actor:heal", 3, 3, StatKind.None);
            IEffectTemplate status = CatalogEffectTemplate.ApplyStatus("actor:status", CatalogFind.Status(catalog, "root"), 2);
            IEffectTemplate teleport = CatalogEffectTemplate.Teleport("actor:teleport");
            IEffectTemplate gainAp = CatalogEffectTemplate.GainAp("actor:gainap", 2);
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
            var result = world.Session.Actions.Perform(rogue.Uid, step, destination);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(destination, rogue.Cell);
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
                CatalogFind.Encounter(catalog, "slice2a"),
                new CombatRandom((min, max) => min),
                catalog);
        }
    }
}
