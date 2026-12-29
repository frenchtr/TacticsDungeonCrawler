using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Conditions
{
    public class ConditionRuntimeTests
    {
        [Test]
        public void GivenFreshBleed_WhenAppliedTwice_ThenStacksIncreaseWithoutChangingTheTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IConditionTemplate bleed = CatalogFind.Condition(catalog, "bleed");
            var runtime = new ConditionRuntime();
            var conditions = new Dictionary<IConditionTemplate, Condition>(TemplateIdentity<IConditionTemplate>.Instance);

            // When
            Condition first = runtime.Apply(conditions, bleed, 3, 0, 4);
            runtime.Apply(conditions, bleed, 2, 0, 5);

            // Then
            Assert.AreEqual(1, conditions.Count);
            Assert.AreEqual(2, first.Stacks);
            Assert.AreEqual(3, first.Duration);
            Assert.AreEqual(5, first.SourceUid);
            Assert.IsTrue(bleed.CanStack);
            Assert.AreEqual(2, bleed.TickDamage);
        }

        [Test]
        public void GivenStackedBleed_WhenAppliedPastTheCap_ThenStacksStayAtThree()
        {
            // Given
            var catalog = new GameCatalog();
            IConditionTemplate bleed = CatalogFind.Condition(catalog, "bleed");
            var runtime = new ConditionRuntime();
            var conditions = new List<Condition>();
            runtime.Apply(conditions, bleed, 3, 0, 1);

            // When
            runtime.Apply(conditions, bleed, 3, 0, 1);
            runtime.Apply(conditions, bleed, 3, 0, 1);
            runtime.Apply(conditions, bleed, 3, 0, 1);

            // Then
            Assert.AreEqual(1, conditions.Count);
            Assert.AreEqual(ConditionRuntime.MaxStacks, conditions[0].Stacks);
        }

        [Test]
        public void GivenBurn_WhenTicked_ThenCompatibilityDotDamageUsesDefinitionAndDurationFalls()
        {
            // Given
            var catalog = new GameCatalog();
            IConditionTemplate burn = CatalogFind.Condition(catalog, "burn");
            var runtime = new ConditionRuntime();
            var conditions = new List<Condition> { burn.Create(2, 0, 9) };
            int damageTaken = 0;

            // When
            ConditionTickResult result = runtime.Tick(conditions, null, null, null, (condition, damage) => damageTaken += damage);

            // Then
            Assert.AreEqual(3, damageTaken);
            Assert.AreEqual(3, result.TickDamage);
            Assert.AreEqual(1, conditions.Count);
            Assert.AreEqual(1, conditions[0].Duration);
        }

        [Test]
        public void GivenOneTurnBurn_WhenTicked_ThenTheConditionExpiresAfterTheTick()
        {
            // Given
            var catalog = new GameCatalog();
            IConditionTemplate burn = CatalogFind.Condition(catalog, "burn");
            var runtime = new ConditionRuntime();
            var conditions = new Dictionary<IConditionTemplate, Condition>(TemplateIdentity<IConditionTemplate>.Instance);
            runtime.Apply(conditions, burn, 1, 0, 2);

            // When
            ConditionTickResult result = runtime.Tick(conditions, null, null, null, null);

            // Then
            Assert.AreEqual(0, conditions.Count);
            Assert.AreEqual(1, result.ExpiredTemplateIds.Count);
            Assert.AreEqual("burn", result.ExpiredTemplateIds[0]);
        }

        [Test]
        public void GivenStunRootAndTaunt_WhenFlagsAreRead_ThenControlComesFromDefinitionFields()
        {
            // Given
            var catalog = new GameCatalog();
            var runtime = new ConditionRuntime();
            var conditions = new List<Condition>
            {
                CatalogFind.Condition(catalog, "stun").Create(1, 0, 0),
                CatalogFind.Condition(catalog, "root").Create(1, 0, 0),
                CatalogFind.Condition(catalog, "taunt").Create(1, 0, 17)
            };

            // When
            ConditionControlFlags flags = runtime.ReadFlags(conditions);

            // Then
            Assert.IsTrue(flags.PreventsActions);
            Assert.IsTrue(flags.PreventsMovement);
            Assert.IsTrue(flags.ForcesTarget);
            Assert.AreEqual(17, flags.ForcedTargetSourceUid);
            Assert.IsTrue(flags.IsControlled);
        }

        [Test]
        public void GivenGuardWeakenShieldAndHide_WhenQueried_ThenDefinitionFieldsDriveTheRules()
        {
            // Given
            var catalog = new GameCatalog();
            var runtime = new ConditionRuntime();
            var conditions = new List<Condition>
            {
                CatalogFind.Condition(catalog, "guard").Create(1, 0, 1),
                CatalogFind.Condition(catalog, "weaken").Create(2, 0, 1),
                CatalogFind.Condition(catalog, "shield").Create(2, 12, 1),
                CatalogFind.Condition(catalog, "hide").Create(2, 0, 1)
            };

            // When
            int armor = runtime.ArmorBonus(conditions);
            bool defensive = runtime.AppliesDefensiveArmorBonus(conditions);
            float outgoing = runtime.OutgoingDamageMultiplier(conditions);
            Condition absorbing = runtime.FindAbsorbingCondition(conditions);
            int absorbed = runtime.AbsorbDamage(absorbing, 5);
            ConditionControlFlags flags = runtime.ReadFlags(conditions);

            // Then
            Assert.AreEqual(4, armor);
            Assert.IsTrue(defensive);
            Assert.AreEqual(0.75f, outgoing);
            Assert.AreEqual(5, absorbed);
            Assert.AreEqual(7, absorbing.Amount);
            Assert.IsTrue(flags.GrantsHide);
        }

        [Test]
        public void GivenConditionWithTickEffect_WhenCharacterTicks_ThenEffectResolverRunsTheSharedEffect()
        {
            // Given
            var catalog = new GameCatalog();
            Character character = CreateCharacter(catalog, 3);
            Condition burn = CatalogFind.Condition(catalog, "burn").Create(2, 0, 1);
            var recorder = new RecordingEffect();
            burn.BindTickEffects(new IEffect[] { recorder });
            character.AddCondition(burn);
            var encounter = CatalogFind.Encounter(catalog, "ridge_watch");
            var resolver = new EffectResolver(encounter, catalog, new CombatRandom((min, max) => min));
            var turns = new TurnFlow(encounter, new Dictionary<int, Character>());

            // When
            ConditionTickResult result = turns.BeginCharacterTurn(character, character, resolver, null);

            // Then
            Assert.AreEqual(1, recorder.ApplyCount);
            Assert.AreEqual(EffectTrigger.OnConditionTick, recorder.LastTrigger);
            Assert.AreSame(burn, recorder.LastHost);
            Assert.AreEqual(0, result.TickDamage);
            Assert.AreEqual(1, character.Conditions[0].Duration);
        }

        [Test]
        public void GivenConditionWithApplyEffect_WhenCharacterAppliesIt_ThenEffectResolverRunsOnConditionApply()
        {
            // Given
            var catalog = new GameCatalog();
            Character character = CreateCharacter(catalog, 4);
            IConditionTemplate shield = CatalogFind.Condition(catalog, "shield");
            var recorder = new RecordingEffect();
            var resolver = new EffectResolver(CatalogFind.Encounter(catalog, "ridge_watch"), catalog, new CombatRandom((min, max) => min));
            var runtime = new ConditionRuntime();

            // When
            Condition applied = character.ApplyCondition(shield, 2, 8, 4);
            applied.BindApplyEffects(new IEffect[] { recorder });
            runtime.InvokeApplyEffects(applied, character, character, resolver);

            // Then
            Assert.AreEqual(1, recorder.ApplyCount);
            Assert.AreEqual(EffectTrigger.OnConditionApply, recorder.LastTrigger);
            Assert.AreEqual(8, applied.Amount);
            Assert.IsTrue(character.HasCondition(CatalogFind.Condition(catalog, "shield")));
        }

        [Test]
        public void GivenCharacterWithBurn_WhenTurnBegins_ThenPlayPathStillAppliesDotThroughConditionEntities()
        {
            // Given
            var catalog = new GameCatalog();
            Character bruiser = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "ridge_watch"));
            int hpBefore = bruiser.Health;
            bruiser.AddCondition(CatalogFind.Condition(catalog, "burn"), 2, 0, 1);

            // When
            bool began = bruiser.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(hpBefore - 3, bruiser.Health);
            Assert.IsTrue(bruiser.HasCondition(CatalogFind.Condition(catalog, "burn")));
            Assert.AreEqual(1, FindCondition(bruiser, "burn").Duration);
        }

        [Test]
        public void GivenCharacterWithStunAndRoot_WhenTurnBegins_ThenControlFlagsAreSetFromConditionEntities()
        {
            // Given
            var catalog = new GameCatalog();
            Character bruiser = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "ridge_watch"));
            bruiser.AddCondition(CatalogFind.Condition(catalog, "stun"), 1, 0, 2);
            bruiser.AddCondition(CatalogFind.Condition(catalog, "root"), 1, 0, 2);

            // When
            bruiser.BeginTurn(true);

            // Then
            Assert.IsTrue(bruiser.IsStunnedNow);
            Assert.IsTrue(bruiser.IsRootedNow);
            Assert.IsFalse(bruiser.HasCondition(CatalogFind.Condition(catalog, "stun")));
            Assert.IsFalse(bruiser.HasCondition(CatalogFind.Condition(catalog, "root")));
        }

        [Test]
        public void GivenHiddenCharacter_WhenHideIsRemoved_ThenDefinitionHideFlagClears()
        {
            // Given
            var catalog = new GameCatalog();
            Character rogue = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "ridge_watch"));
            rogue.AddCondition(CatalogFind.Condition(catalog, "hide"), 2, 0, rogue.Uid);

            // When
            bool hadStealth = rogue.HasHide();
            rogue.RemoveHide();

            // Then
            Assert.IsTrue(hadStealth);
            Assert.IsFalse(rogue.HasHide());
            Assert.IsFalse(rogue.HasCondition(CatalogFind.Condition(catalog, "hide")));
        }

        [Test]
        public void GivenBurnWithBoundDamage_WhenCharacterTurnBegins_ThenDotAppliesOnceThroughTheDamageStrategy()
        {
            // Given
            var catalog = new GameCatalog();
            Character bruiser = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "ridge_watch"));
            int hpBefore = bruiser.Health;
            bruiser.AddCondition(CatalogFind.Condition(catalog, "burn"), 2, 0, 1);

            // When
            bool began = bruiser.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(hpBefore - 3, bruiser.Health);
            Assert.AreEqual(1, FindCondition(bruiser, "burn").TickEffects.Count);
            Assert.IsInstanceOf<DamageEffect>(FindCondition(bruiser, "burn").TickEffects[0]);
            Assert.AreEqual(1, FindCondition(bruiser, "burn").Duration);
        }

        [Test]
        public void GivenStackedBleed_WhenCharacterTurnBegins_ThenDamageStrategyUsesStackCountOnce()
        {
            // Given
            var catalog = new GameCatalog();
            Character bruiser = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "ridge_watch"));
            int hpBefore = bruiser.Health;
            bruiser.AddCondition(CatalogFind.Condition(catalog, "bleed"), 3, 0, 1);
            bruiser.AddCondition(CatalogFind.Condition(catalog, "bleed"), 3, 0, 1);

            // When
            bruiser.BeginTurn(true);

            // Then
            Assert.AreEqual(2, FindCondition(bruiser, "bleed").Stacks);
            Assert.AreEqual(hpBefore - 4, bruiser.Health);
        }

        [Test]
        public void GivenTurnFlowCharacterWithBurn_WhenTurnStarts_ThenConditionEntitiesTickOnThePlayPath()
        {
            // Given
            var catalog = new GameCatalog();
            IEncounterTemplate encounter = CatalogFind.Encounter(catalog, "ridge_watch");
            Character bruiser = CreateEnemy(catalog, encounter);
            int hpBefore = bruiser.Health;
            bruiser.AddCondition(CatalogFind.Condition(catalog, "burn"), 2, 0, 1);
            var characters = new Dictionary<int, Character> { [bruiser.Uid] = bruiser };
            var turns = new TurnFlow(encounter, characters);
            turns.Register(bruiser);
            turns.Begin();

            // When
            bool began = turns.BeginTurnOf(bruiser.Uid);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(hpBefore - 3, bruiser.Health);
            Assert.AreEqual(1, FindCondition(bruiser, "burn").Duration);
        }

        private static Character CreateEnemy()
        {
            var catalog = new GameCatalog();
            return CreateEnemy(catalog, CatalogFind.Encounter(catalog, "ridge_watch"));
        }

        private static Character CreateEnemy(GameCatalog catalog, IEncounterTemplate encounter)
        {
            Character character = CatalogFind.Character(catalog, "bruiser").Create(new CharacterSpawn(
                11,
                "enemy",
                new CellCoord(0, 0),
                new CombatRules(),
                encounter,
                new CombatRandom((min, max) => min),
                catalog));
            BindEncounterEffects(character, catalog, encounter);
            return character;
        }

        private static Character CreateCharacter(GameCatalog catalog, int uid)
        {
            ICharacterTemplate template = CatalogFind.Character(catalog, "bruiser");
            var spawn = new CharacterSpawn(
                uid,
                "enemy",
                new CellCoord(0, 0),
                new CombatRules(),
                CatalogFind.Encounter(catalog, "ridge_watch"),
                new CombatRandom((min, max) => min),
                catalog);
            Character character = template.Create(spawn);
            BindEncounterEffects(character, catalog, CatalogFind.Encounter(catalog, "ridge_watch"));
            return character;
        }

        private static void BindEncounterEffects(Character character, GameCatalog catalog, IEncounterTemplate encounter)
        {
            CombatRules rules = new CombatRules();
            var grid = new Grid(encounter.Width, encounter.Height, rules);
            grid.Register(character);
            character.BindEncounterEffects(new EffectResolver(
                encounter,
                catalog,
                new CombatRandom((min, max) => min),
                new GrantedConditionResolver(),
                grid));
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

        private sealed class RecordingEffect : IEffect
        {
            public int ApplyCount { get; private set; }
            public EffectTrigger LastTrigger { get; private set; }
            public object LastHost { get; private set; }

            public void Apply(EffectContext context)
            {
                this.ApplyCount++;
                this.LastTrigger = context.Trigger;
                this.LastHost = context.Host;
            }
        }
    }
}
