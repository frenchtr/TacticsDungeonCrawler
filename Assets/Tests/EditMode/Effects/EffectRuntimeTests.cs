using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Tests.EditMode.Combat;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Effects
{
    public class EffectRuntimeTests
    {
        [Test]
        public void GivenAdjacentEnemy_WhenDamageEffectRuns_ThenHealthDropsAndHitIsLogged()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.PartyMember("brakka_s2");
            var bruiser = world.Enemy("bruiser");
            world.Place(warrior, new CellCoord(0, 0));
            world.Place(bruiser, new CellCoord(1, 0));
            world.Ready(warrior);
            int hpBefore = bruiser.Health;
            var resolver = CreateResolver(world);
            Ability ability = CatalogFind.Ability(world.Session.Catalog, "attack").Create();
            var result = new AbilityResult { isOk = true, uid = warrior.Uid, target = bruiser.Cell };

            // When
            resolver.Apply(warrior, ability, bruiser, result, 1f, null);

            // Then
            Assert.Less(bruiser.Health, hpBefore);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("hits") && line.Contains(bruiser.DisplayName)));
        }

        [Test]
        public void GivenWoundedAlly_WhenHealEffectRuns_ThenHealthIsRestoredAndHealIsLogged()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var cleric = world.PartyMember("iona_s2");
            var warrior = world.PartyMember("brakka_s2");
            world.Place(cleric, new CellCoord(0, 0));
            world.Place(warrior, new CellCoord(1, 0));
            world.Ready(cleric);
            warrior.SetHealth(10);
            var resolver = CreateResolver(world);
            Ability ability = CatalogFind.Ability(world.Session.Catalog, "s2_heal").Create();
            var result = new AbilityResult { isOk = true, uid = cleric.Uid, target = warrior.Cell };

            // When
            resolver.Apply(cleric, ability, warrior, result, 1f, null);

            // Then
            Assert.Greater(warrior.Health, 10);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("heals") && line.Contains(warrior.DisplayName)));
        }

        [Test]
        public void GivenConditionsEnabled_WhenApplyConditionEffectRuns_ThenTargetReceivesTheCondition()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.PartyMember("vex_s2");
            var skirmisher = world.Enemy("skirmisher");
            world.Place(rogue, new CellCoord(0, 0));
            world.Place(skirmisher, new CellCoord(1, 0));
            world.Ready(rogue);
            var resolver = CreateResolver(world);
            var effects = new List<IEffectTemplate> { CatalogEffectTemplate.ApplyCondition("hamstring:root", CatalogFind.Condition(world.Session.Catalog, "root"), 1) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForCharacter(
                rogue,
                skirmisher,
                CatalogFind.Ability(world.Session.Catalog, "s2_hamstring"),
                EffectTrigger.OnAbilityHit,
                1f,
                result,
                skirmisher.Cell,
                true,
                world.Session.Grid,
                0,
                "Hamstring",
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.IsTrue(world.Session.Encounter.Conditions);
            Assert.IsTrue(skirmisher.HasCondition(CatalogFind.Condition(world.Session.Catalog, "root")));
            Assert.IsTrue(result.logs.Exists(line => line.Contains("applies") && line.Contains("Rooted")));
        }

        [Test]
        public void GivenSlice1Encounter_WhenApplyConditionEffectRuns_ThenConditionsStayDisabled()
        {
            // Given
            var world = new CombatTestWorld("slice1");
            var partyMember = world.Session.Characters[world.Session.PartyMemberUids[0]];
            var enemy = world.Session.Characters[world.Session.EnemyUids[0]];
            var resolver = CreateResolver(world);
            var effects = new List<IEffectTemplate> { CatalogEffectTemplate.ApplyCondition("defend:guard", CatalogFind.Condition(world.Session.Catalog, "guard"), 1) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForCharacter(
                partyMember,
                partyMember,
                null,
                EffectTrigger.OnAbilityHit,
                1f,
                result,
                partyMember.Cell,
                true,
                world.Session.Grid,
                0,
                "Defend",
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.IsFalse(world.Session.Encounter.Conditions);
            Assert.IsFalse(partyMember.HasCondition(CatalogFind.Condition(world.Session.Catalog, "guard")));
            Assert.IsFalse(enemy.HasCondition(CatalogFind.Condition(world.Session.Catalog, "guard")));
        }

        [Test]
        public void GivenEmptyCell_WhenTeleportCastEffectsRun_ThenSourceOccupiesThatCell()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.PartyMember("vex_s2");
            world.Place(rogue, new CellCoord(-2, 0));
            world.Ready(rogue);
            var destination = new CellCoord(0, 0);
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
            var warrior = world.PartyMember("brakka_s2");
            world.Ready(warrior);
            warrior.SetActionPoints(1);
            var resolver = CreateResolver(world);
            var effects = new List<IEffectTemplate> { CatalogEffectTemplate.GainAp("bloodlust:ap", 2) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForCharacter(
                warrior,
                warrior,
                "bloodlust",
                EffectTrigger.OnEnemyDefeated,
                1f,
                result,
                warrior.Cell,
                false,
                world.Session.Grid,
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
            var warrior = world.PartyMember("brakka_s4");
            world.Ready(warrior);
            warrior.SetHealth(8);
            var resolver = CreateResolver(world);
            var itemHost = CatalogFind.Item(world.Session.Catalog, "health_potion");
            var effects = new List<IEffectTemplate>
            {
                CatalogEffectTemplate.Heal("health_potion:heal", 6, 6, StatKind.None)
            };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForCharacter(
                warrior,
                warrior,
                itemHost,
                EffectTrigger.OnItemUse,
                1f,
                result,
                warrior.Cell,
                false,
                world.Session.Grid,
                0,
                itemHost.Name,
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.Greater(warrior.Health, 8);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Health Potion") && line.Contains("heals")));
        }

        [Test]
        public void GivenConditionHost_WhenDamageEffectListRuns_ThenTickDamageCanUseTheSharedPath()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var bruiser = world.Enemy("bruiser");
            var warrior = world.PartyMember("brakka_s2");
            world.Place(bruiser, new CellCoord(1, 0));
            world.Place(warrior, new CellCoord(0, 0));
            int hpBefore = warrior.Health;
            var resolver = CreateResolver(world);
            var statusHost = CatalogFind.Condition(world.Session.Catalog, "burn");
            var effects = new List<IEffectTemplate> { CatalogEffectTemplate.Damage("burn:tick", 3, 3, StatKind.None) };
            var result = new AbilityResult { isOk = true };
            EffectContext context = EffectContext.ForCharacter(
                bruiser,
                warrior,
                statusHost,
                EffectTrigger.OnConditionTick,
                1f,
                result,
                warrior.Cell,
                false,
                world.Session.Grid,
                0,
                statusHost.Name,
                null);

            // When
            resolver.ApplyEffects(effects, context);

            // Then
            Assert.Less(warrior.Health, hpBefore);
            Assert.IsTrue(result.logs.Exists(line => line.Contains("Burn") && line.Contains("hits")));
        }

        [Test]
        public void GivenCharacterPair_WhenSharedEffectsRun_ThenCharacterStateUpdates()
        {
            // Given
            var catalog = new GameCatalog();
            Character source = CatalogFind.Character(catalog, "brakka_s2").Create(CreateSpawn(1, "party", catalog, new CellCoord(0, 0)));
            Character target = CatalogFind.Character(catalog, "bruiser").Create(CreateSpawn(2, "enemy", catalog, new CellCoord(1, 0)));
            target.SetHealth(20);
            source.SetActionPoints(1);
            var resolver = new EffectResolver(
                CatalogFind.Encounter(catalog, "slice2a"),
                catalog,
                new CombatRandom((min, max) => min));
            var result = new AbilityResult { isOk = true };
            IEffectTemplate damage = CatalogEffectTemplate.Damage("character:damage", 4, 4, StatKind.Power);
            IEffectTemplate heal = CatalogEffectTemplate.Heal("character:heal", 3, 3, StatKind.None);
            IEffectTemplate condition = CatalogEffectTemplate.ApplyCondition("character:condition", CatalogFind.Condition(catalog, "root"), 2);
            IEffectTemplate teleport = CatalogEffectTemplate.Teleport("character:teleport");
            IEffectTemplate gainAp = CatalogEffectTemplate.GainAp("character:gainap", 2);
            var destination = new CellCoord(2, 0);

            // When
            resolver.CreateEffect(damage).Apply(new EffectContext(source, target, "Strike", EffectTrigger.OnAbilityHit, 1f));
            int hpAfterDamage = target.Health;
            resolver.CreateEffect(heal).Apply(new EffectContext(source, target, "Mend", EffectTrigger.OnAbilityHit, 1f));
            resolver.CreateEffect(condition).Apply(new EffectContext(source, target, "Hamstring", EffectTrigger.OnAbilityHit, 1f));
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
            Assert.Greater(target.Health, hpAfterDamage);
            Assert.AreEqual(1, target.Conditions.Count);
            Assert.AreEqual("root", target.Conditions[0].TemplateId);
            Assert.AreEqual(destination, source.Cell);
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(3, source.Ap);
        }

        [Test]
        public void GivenShadowstepAbility_WhenPerformed_ThenActionSystemUsesTheTeleportStrategy()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var rogue = world.PartyMember("vex_s2");
            world.Place(rogue, new CellCoord(-2, 0));
            world.Ready(rogue);
            var destination = new CellCoord(0, 0);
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
                world.Session.Grid);
        }

        private static CharacterSpawn CreateSpawn(int uid, string team, GameCatalog catalog, CellCoord cell)
        {
            return new CharacterSpawn(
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
