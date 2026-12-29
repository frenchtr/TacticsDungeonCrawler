using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Tests.EditMode.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Combat
{
    public class ConditionTickEncounterRunnerTests
    {
        [Test]
        public void GivenCombatEncounterAndRegenerationBelowMaximumHealth_WhenTurnStarts_ThenHealthRestoresByTwo()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.PartyMember("sera");
            GrantRegeneration(world, character);
            character.SetHealth(character.MaxHealth - 5);
            int healthBefore = character.Health;

            bool began = character.BeginTurn(true);

            Assert.IsTrue(began);
            Assert.AreEqual(healthBefore + 2, character.Health);
        }

        [Test]
        public void GivenCombatEncounterAndCharacterWithBurn_WhenTurnStarts_ThenTickDamageReducesHealthByThree()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.Enemy("skirmish_bruiser");
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "burn"), 2, 0, 1);
            int healthBefore = character.Health;

            bool began = character.BeginTurn(true);

            Assert.IsTrue(began);
            Assert.AreEqual(healthBefore - 3, character.Health);
        }

        [Test]
        public void GivenCombatEncounter_WhenTickEffectReadsGridOccupancy_ThenTickCanSeeWhoOccupiesTheCell()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.Enemy("skirmish_bruiser");
            CellCoord cell = new CellCoord(4, 4);
            world.Place(character, cell);
            GridOccupancyTickEffect tickEffect = new GridOccupancyTickEffect();
            Condition condition = CatalogFind.Condition(world.Session.Catalog, "burn").Create(2, 0, 1);
            condition.BindTickEffects(new IEffect[] { tickEffect });
            character.AddCondition(condition);

            character.BeginTurn(true);

            Assert.AreSame(world.Grid, tickEffect.ObservedGrid);
            Assert.AreEqual(character.Uid, tickEffect.ObservedOccupant);
        }

        [Test]
        public void GivenCombatEncounterAndGrantedCritChance_WhenTickEffectReadsGrantedConditionState_ThenTickCanSeeThatState()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.PartyMember("nyx");
            Assert.Greater(character.CritChance, 0);
            if (character.Armor > 0)
            {
                character.TakeDamage(character.Armor);
            }

            Assert.AreEqual(0, character.Armor);
            GrantedConditionTickEffect tickEffect = new GrantedConditionTickEffect(world.Session.Effects);
            Condition condition = CatalogFind.Condition(world.Session.Catalog, "burn").Create(2, 0, 1);
            condition.BindTickEffects(new IEffect[] { tickEffect });
            character.AddCondition(condition);
            int healthBefore = character.Health;
            int rawDamage = GrantedConditionTickEffect.DamageAmount + character.DamageBonus;
            int criticalDamage = CombatRules.RoundHalfUp(rawDamage * 1.5f);

            character.BeginTurn(true);

            Assert.AreEqual(character.CritChance, tickEffect.ObservedCritChance);
            Assert.AreEqual(healthBefore - criticalDamage, character.Health);
        }

        [Test]
        public void GivenCharacterWithoutEncounterRunner_WhenTurnStarts_ThenTurnStartFailsClearly()
        {
            GameCatalog catalog = new GameCatalog();
            Character character = CatalogFind.Character(catalog, "bruiser").Create(new CharacterSpawn(
                11,
                "enemy",
                new CellCoord(0, 0),
                new CombatRules(),
                CatalogFind.Encounter(catalog, "ridge_watch"),
                new CombatRandom((min, max) => min),
                catalog));

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => character.BeginTurn(true));

            Assert.AreEqual("Character turn start requires the Combat Encounter Effect runner.", error.Message);
        }

        [Test]
        public void GivenCharacterHealthAtBurnTickDamage_WhenTurnStarts_ThenCharacterIsKilledAtZeroHealth()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.Enemy("skirmish_bruiser");
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "burn"), 2, 0, 1);
            character.SetHealth(3);

            bool began = character.BeginTurn(true);

            Assert.IsFalse(began);
            Assert.IsTrue(character.IsKilled);
            Assert.AreEqual(0, character.Health);
        }

        [Test]
        public void GivenRegenerationAtMaximumHealth_WhenTurnStarts_ThenHealthStaysAtMaximum()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.PartyMember("sera");
            GrantRegeneration(world, character);
            character.SetHealth(character.MaxHealth);

            character.BeginTurn(true);

            Assert.AreEqual(character.MaxHealth, character.Health);
        }

        [Test]
        public void GivenRegenerationBelowMaximumHealth_WhenTurnStarts_ThenHealthRestoresByTwoClampedToMaximum()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.PartyMember("sera");
            GrantRegeneration(world, character);
            character.SetHealth(character.MaxHealth - 1);

            character.BeginTurn(true);

            Assert.AreEqual(character.MaxHealth, character.Health);
        }

        [Test]
        public void GivenBurnAndRemainingArmor_WhenTurnStarts_ThenHealthFallsByThreeAndArmorStays()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.Enemy("skirmish_bruiser");
            Assert.Greater(character.Armor, 0);
            int armorBefore = character.Armor;
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "burn"), 2, 0, 1);
            int healthBefore = character.Health;

            character.BeginTurn(true);

            Assert.AreEqual(healthBefore - 3, character.Health);
            Assert.AreEqual(armorBefore, character.Armor);
        }

        [Test]
        public void GivenTwoBleedStacks_WhenTurnStarts_ThenHealthFallsByFour()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.Enemy("skirmish_bruiser");
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "bleed"), 3, 0, 1);
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "bleed"), 3, 0, 1);
            int healthBefore = character.Health;

            character.BeginTurn(true);

            Assert.AreEqual(2, FindCondition(character, "bleed").Stacks);
            Assert.AreEqual(healthBefore - 4, character.Health);
        }

        [Test]
        public void GivenBurn_WhenTurnStarts_ThenBurnDurationFallsByOne()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.Enemy("skirmish_bruiser");
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "burn"), 2, 0, 1);

            character.BeginTurn(true);

            Assert.AreEqual(1, FindCondition(character, "burn").Duration);
        }

        [Test]
        public void GivenRegenerationAndBurn_WhenTurnStarts_ThenHealAppliesBeforeTickDamage()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.PartyMember("sera");
            GrantRegeneration(world, character);
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "burn"), 2, 0, 1);
            character.SetHealth(character.MaxHealth - 5);
            int healthBefore = character.Health;

            character.BeginTurn(true);

            Assert.AreEqual(healthBefore + 2 - 3, character.Health);
        }

        [Test]
        public void GivenStunnedCharacterWithBurn_WhenTurnStarts_ThenTickDamageAppliesAndTurnIsLost()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.Enemy("skirmish_bruiser");
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "stun"), 1, 0, 2);
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "burn"), 2, 0, 1);
            int healthBefore = character.Health;

            bool began = world.Session.Turns.BeginTurnOf(character.Uid);

            Assert.IsTrue(began);
            Assert.AreEqual(healthBefore - 3, character.Health);
            Assert.IsTrue(character.IsStunnedNow);
        }

        [Test]
        public void GivenLastLivingEnemyKilledByBurnTick_WhenEncounterChecksEnd_ThenResultIsVictory()
        {
            CombatTestWorld world = StartWorld();
            Character lastEnemy = LeaveOneLivingEnemy(world);
            lastEnemy.AddCondition(CatalogFind.Condition(world.Session.Catalog, "burn"), 2, 0, 1);
            lastEnemy.SetHealth(3);

            bool began = world.Session.Turns.BeginTurnOf(lastEnemy.Uid);
            bool ended = world.Session.CheckEnd();

            Assert.IsFalse(began);
            Assert.IsTrue(lastEnemy.IsKilled);
            Assert.IsTrue(ended);
            Assert.AreEqual("Victory", world.Session.ResultTitle);
        }

        [Test]
        public void GivenLastLivingPartyMemberKilledByBurnTick_WhenEncounterChecksEnd_ThenResultIsDefeat()
        {
            CombatTestWorld world = StartWorld();
            Character lastPartyMember = LeaveOneLivingPartyMember(world);
            lastPartyMember.AddCondition(CatalogFind.Condition(world.Session.Catalog, "burn"), 2, 0, 1);
            lastPartyMember.SetHealth(3);

            bool began = world.Session.Turns.BeginTurnOf(lastPartyMember.Uid);
            bool ended = world.Session.CheckEnd();

            Assert.IsFalse(began);
            Assert.IsTrue(lastPartyMember.IsKilled);
            Assert.IsTrue(ended);
            Assert.AreEqual("Defeat", world.Session.ResultTitle);
        }

        [Test]
        public void GivenCombatEncounter_WhenAbilityIsUsed_ThenAbilityEffectsStillApply()
        {
            CombatTestWorld world = StartWorld();
            Character actor = BeginPartyTurn(world);
            Character enemy = world.Enemy("skirmish_bruiser");
            world.Place(actor, new CellCoord(4, 4));
            world.Place(enemy, new CellCoord(5, 4));
            world.Ready(actor);
            int healthBefore = enemy.Health;
            int attackIndex = world.AbilityIndex(actor, "attack");

            AbilityResult result = world.Session.TryAbility(actor.Uid, attackIndex, enemy.Cell);

            Assert.IsTrue(result.isOk, result.fail);
            Assert.Less(enemy.Health, healthBefore);
        }

        [Test]
        public void GivenActingCharacterWithActionPoints_WhenHealthPotionIsUsed_ThenItemAndActionPointAreSpent()
        {
            CombatTestWorld world = StartWorld();
            Character character = BeginPartyTurn(world);
            character.SetHealth(character.MaxHealth - 8);
            IItemTemplate potion = CatalogFind.Item(world.Session.Catalog, "health_potion");
            int potionsBefore = world.Session.Party.AvailableCount(potion);
            int actionPointsBefore = character.Ap;

            CompatibilityResult used = world.Session.TryUseConsumable(character.Uid, potion);

            Assert.IsTrue(used.IsCompatible, used.Reason);
            Assert.AreEqual(potionsBefore - 1, world.Session.Party.AvailableCount(potion));
            Assert.AreEqual(actionPointsBefore - 1, character.Ap);
        }

        [Test]
        public void GivenAdventureOutfitBeat_WhenConsumableIsUsed_ThenCarriedHealthStillUpdates()
        {
            GameCatalog catalog = new GameCatalog();
            GameSession session = StartOutfitBeat(catalog);
            ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            if (session.Party.AvailableCount(potion) <= 0)
            {
                Assert.IsTrue(session.Party.TryAddItem(potion).IsCompatible);
            }

            session.Party.RecordCarriedHealth(partyMember, 1);
            int potionsBefore = session.Party.AvailableCount(potion);

            CompatibilityResult used = session.TryUseOutfitConsumable(partyMember, potion);

            Assert.IsTrue(used.IsCompatible, used.Reason);
            Assert.AreEqual(potionsBefore - 1, session.Party.AvailableCount(potion));
            Assert.IsTrue(session.Party.TryGetCarriedHealth(partyMember, out int health));
            Assert.Greater(health, 1);
        }

        [Test]
        public void GivenStunAndRoot_WhenTurnStarts_ThenControlFlagsComeFromThoseConditions()
        {
            CombatTestWorld world = StartWorld();
            Character character = world.Enemy("skirmish_bruiser");
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "stun"), 1, 0, 2);
            character.AddCondition(CatalogFind.Condition(world.Session.Catalog, "root"), 1, 0, 2);

            character.BeginTurn(true);

            Assert.IsTrue(character.IsStunnedNow);
            Assert.IsTrue(character.IsRootedNow);
        }

        private static CombatTestWorld StartWorld()
        {
            GameCatalog catalog = new GameCatalog();
            PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
            return new CombatTestWorld("ridge_watch", catalog, party);
        }

        private static void GrantRegeneration(CombatTestWorld world, Character character)
        {
            var build = world.Session.Party.Evaluate(character.Template);
            build.GrantedConditions.Add(CatalogFind.Condition(world.Session.Catalog, "regen"));
            character.ApplyLoadout(build, world.Session.Rules);
        }

        private static Character BeginPartyTurn(CombatTestWorld world)
        {
            world.BeginTurns();
            TurnEntry entry = world.AdvanceTurn();
            while (entry != null && entry.side != "party")
            {
                entry = world.AdvanceTurn();
            }

            Assert.IsNotNull(entry);
            IReadOnlyList<int> alive = world.AliveIn(entry);
            for (int i = 0; i < alive.Count; i++)
            {
                world.BeginTurnOf(alive[i]);
            }

            world.Session.OnPlayerTurn();
            Character character = world.SelectedCharacter();
            character.SetActionPoints(character.MaxAp);
            return character;
        }

        private static Character LeaveOneLivingEnemy(CombatTestWorld world)
        {
            Character remaining = world.Enemy("skirmish_bruiser");
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                Character character = world.Session.Characters[present[i]];
                if (character.Side == "enemy" && character.Uid != remaining.Uid)
                {
                    character.SetHealth(0);
                }
            }

            return remaining;
        }

        private static Character LeaveOneLivingPartyMember(CombatTestWorld world)
        {
            Character remaining = world.PartyMember("rowan");
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                Character character = world.Session.Characters[present[i]];
                if (character.Side == "party" && character.Uid != remaining.Uid)
                {
                    character.SetHealth(0);
                }
            }

            return remaining;
        }

        private static GameSession StartOutfitBeat(GameCatalog catalog)
        {
            GameSession session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            session.TryTakeFromStash(potion);
            session.Embark();
            session.ChooseDoor(FirstSkirmishDoor(session));
            session.CompleteCombatEncounter(true);
            Assert.IsTrue(session.IsAwaitingOutfit);
            return session;
        }

        private static int FirstSkirmishDoor(GameSession session)
        {
            for (int i = 0; i < session.Adventure.Doors.Count; i++)
            {
                if (session.Adventure.Doors[i].Kind == AdventureStopKind.Skirmish)
                {
                    return i;
                }
            }

            Assert.Fail("The Outset did not offer a Skirmish.");
            return 0;
        }

        private static Condition FindCondition(Character character, string templateId)
        {
            for (int i = 0; i < character.Conditions.Count; i++)
            {
                if (character.Conditions[i].TemplateId == templateId)
                {
                    return character.Conditions[i];
                }
            }

            return null;
        }

        private sealed class GridOccupancyTickEffect : IEffect
        {
            public Tactics.Runtime.Domain.Grid.Grid ObservedGrid { get; private set; }

            public int ObservedOccupant { get; private set; }

            public void Apply(EffectContext context)
            {
                this.ObservedGrid = context.Grid;
                if (context.Grid != null && context.Target != null)
                {
                    this.ObservedOccupant = context.Grid.Occupant(context.Target.Cell);
                }
            }
        }

        private sealed class GrantedConditionTickEffect : IEffect
        {
            public const int DamageAmount = 8;

            private readonly EffectResolver effects;

            public GrantedConditionTickEffect(EffectResolver effects)
            {
                this.effects = effects ?? throw new ArgumentNullException(nameof(effects));
            }

            public int ObservedCritChance { get; private set; }

            public void Apply(EffectContext context)
            {
                if (context.Target != null)
                {
                    this.ObservedCritChance = context.Target.CritChance;
                }

                IEffectTemplate damage = CatalogEffectTemplate.Damage("test_tick_granted_crit", DamageAmount, DamageAmount, StatKind.None);
                EffectContext damageContext = EffectContext.ForCharacter(
                    context.Source,
                    context.Target,
                    context.Host,
                    EffectTrigger.OnAbilityHit,
                    1f,
                    null,
                    CellCoord.None,
                    false,
                    context.Grid,
                    0,
                    "tick",
                    null);
                this.effects.ApplyDamage(damage, damageContext);
            }
        }
    }
}
