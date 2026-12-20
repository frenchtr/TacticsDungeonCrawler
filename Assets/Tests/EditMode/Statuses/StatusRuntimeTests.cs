using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Statuses;
using Tactics.Runtime.Domain.Turns;

namespace Tactics.Tests.EditMode.Statuses
{
    public class StatusRuntimeTests
    {
        [Test]
        public void GivenFreshBleed_WhenAppliedTwice_ThenStacksIncreaseWithoutChangingTheTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IStatusTemplate bleed = CatalogFind.Status(catalog, "bleed");
            var runtime = new StatusRuntime();
            var statuses = new Dictionary<IStatusTemplate, Status>(TemplateIdentity<IStatusTemplate>.Instance);

            // When
            Status first = runtime.Apply(statuses, bleed, 3, 0, 4);
            runtime.Apply(statuses, bleed, 2, 0, 5);

            // Then
            Assert.AreEqual(1, statuses.Count);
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
            IStatusTemplate bleed = CatalogFind.Status(catalog, "bleed");
            var runtime = new StatusRuntime();
            var statuses = new List<Status>();
            runtime.Apply(statuses, bleed, 3, 0, 1);

            // When
            runtime.Apply(statuses, bleed, 3, 0, 1);
            runtime.Apply(statuses, bleed, 3, 0, 1);
            runtime.Apply(statuses, bleed, 3, 0, 1);

            // Then
            Assert.AreEqual(1, statuses.Count);
            Assert.AreEqual(StatusRuntime.MaxStacks, statuses[0].Stacks);
        }

        [Test]
        public void GivenBurn_WhenTicked_ThenCompatibilityDotDamageUsesDefinitionAndDurationFalls()
        {
            // Given
            var catalog = new GameCatalog();
            IStatusTemplate burn = CatalogFind.Status(catalog, "burn");
            var runtime = new StatusRuntime();
            var statuses = new List<Status> { burn.Create(2, 0, 9) };
            int damageTaken = 0;

            // When
            StatusTickResult result = runtime.Tick(statuses, null, null, null, (status, damage) => damageTaken += damage);

            // Then
            Assert.AreEqual(3, damageTaken);
            Assert.AreEqual(3, result.TickDamage);
            Assert.AreEqual(1, statuses.Count);
            Assert.AreEqual(1, statuses[0].Duration);
        }

        [Test]
        public void GivenOneTurnBurn_WhenTicked_ThenTheStatusExpiresAfterTheTick()
        {
            // Given
            var catalog = new GameCatalog();
            IStatusTemplate burn = CatalogFind.Status(catalog, "burn");
            var runtime = new StatusRuntime();
            var statuses = new Dictionary<IStatusTemplate, Status>(TemplateIdentity<IStatusTemplate>.Instance);
            runtime.Apply(statuses, burn, 1, 0, 2);

            // When
            StatusTickResult result = runtime.Tick(statuses, null, null, null, null);

            // Then
            Assert.AreEqual(0, statuses.Count);
            Assert.AreEqual(1, result.ExpiredTemplateIds.Count);
            Assert.AreEqual("burn", result.ExpiredTemplateIds[0]);
        }

        [Test]
        public void GivenStunRootAndTaunt_WhenFlagsAreRead_ThenControlComesFromDefinitionFields()
        {
            // Given
            var catalog = new GameCatalog();
            var runtime = new StatusRuntime();
            var statuses = new List<Status>
            {
                CatalogFind.Status(catalog, "stun").Create(1, 0, 0),
                CatalogFind.Status(catalog, "root").Create(1, 0, 0),
                CatalogFind.Status(catalog, "taunt").Create(1, 0, 17)
            };

            // When
            StatusControlFlags flags = runtime.ReadFlags(statuses);

            // Then
            Assert.IsTrue(flags.PreventsActions);
            Assert.IsTrue(flags.PreventsMovement);
            Assert.IsTrue(flags.ForcesTarget);
            Assert.AreEqual(17, flags.ForcedTargetSourceUid);
            Assert.IsTrue(flags.IsControlled);
        }

        [Test]
        public void GivenGuardWeakenShieldAndStealth_WhenQueried_ThenDefinitionFieldsDriveTheRules()
        {
            // Given
            var catalog = new GameCatalog();
            var runtime = new StatusRuntime();
            var statuses = new List<Status>
            {
                CatalogFind.Status(catalog, "guard").Create(1, 0, 1),
                CatalogFind.Status(catalog, "weaken").Create(2, 0, 1),
                CatalogFind.Status(catalog, "shield").Create(2, 12, 1),
                CatalogFind.Status(catalog, "stealth").Create(2, 0, 1)
            };

            // When
            int armor = runtime.ArmorBonus(statuses);
            bool defensive = runtime.AppliesDefensiveArmorBonus(statuses);
            float outgoing = runtime.OutgoingDamageMultiplier(statuses);
            Status absorbing = runtime.FindAbsorbingStatus(statuses);
            int absorbed = runtime.AbsorbDamage(absorbing, 5);
            StatusControlFlags flags = runtime.ReadFlags(statuses);

            // Then
            Assert.AreEqual(4, armor);
            Assert.IsTrue(defensive);
            Assert.AreEqual(0.75f, outgoing);
            Assert.AreEqual(5, absorbed);
            Assert.AreEqual(7, absorbing.Amount);
            Assert.IsTrue(flags.GrantsStealth);
        }

        [Test]
        public void GivenStatusWithTickEffect_WhenActorTicks_ThenEffectResolverRunsTheSharedEffect()
        {
            // Given
            var catalog = new GameCatalog();
            Actor actor = CreateActor(catalog, 3);
            Status burn = CatalogFind.Status(catalog, "burn").Create(2, 0, 1);
            var recorder = new RecordingEffect();
            burn.BindTickEffects(new IEffect[] { recorder });
            actor.AddStatus(burn);
            var encounter = CatalogFind.Encounter(catalog, "slice1");
            var resolver = new EffectResolver(encounter, catalog, new CombatRandom((min, max) => min));
            var turns = new TurnFlow(encounter, new Dictionary<int, Actor>());

            // When
            StatusTickResult result = turns.BeginActorTurn(actor, actor, resolver, null);

            // Then
            Assert.AreEqual(1, recorder.ApplyCount);
            Assert.AreEqual(EffectTrigger.OnStatusTick, recorder.LastTrigger);
            Assert.AreSame(burn, recorder.LastHost);
            Assert.AreEqual(0, result.TickDamage);
            Assert.AreEqual(1, actor.Statuses[0].Duration);
        }

        [Test]
        public void GivenStatusWithApplyEffect_WhenActorAppliesIt_ThenEffectResolverRunsOnStatusApply()
        {
            // Given
            var catalog = new GameCatalog();
            Actor actor = CreateActor(catalog, 4);
            IStatusTemplate shield = CatalogFind.Status(catalog, "shield");
            var recorder = new RecordingEffect();
            var resolver = new EffectResolver(CatalogFind.Encounter(catalog, "slice1"), catalog, new CombatRandom((min, max) => min));
            var runtime = new StatusRuntime();

            // When
            Status applied = actor.ApplyStatus(shield, 2, 8, 4);
            applied.BindApplyEffects(new IEffect[] { recorder });
            runtime.InvokeApplyEffects(applied, actor, actor, resolver);

            // Then
            Assert.AreEqual(1, recorder.ApplyCount);
            Assert.AreEqual(EffectTrigger.OnStatusApply, recorder.LastTrigger);
            Assert.AreEqual(8, applied.Amount);
            Assert.IsTrue(actor.HasStatus(CatalogFind.Status(catalog, "shield")));
        }

        [Test]
        public void GivenUnitWithBurn_WhenTurnBegins_ThenPlayPathStillAppliesDotThroughStatusEntities()
        {
            // Given
            var catalog = new GameCatalog();
            Actor bruiser = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "slice2a"));
            int hpBefore = bruiser.Hp;
            bruiser.AddStatus(CatalogFind.Status(catalog, "burn"), 2, 0, 1);

            // When
            bool began = bruiser.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(hpBefore - 3, bruiser.Hp);
            Assert.IsTrue(bruiser.HasStatus(CatalogFind.Status(catalog, "burn")));
            Assert.AreEqual(1, FindStatus(bruiser, "burn").Duration);
        }

        [Test]
        public void GivenUnitWithStunAndRoot_WhenTurnBegins_ThenControlFlagsAreSetFromStatusEntities()
        {
            // Given
            var catalog = new GameCatalog();
            Actor bruiser = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "slice2a"));
            bruiser.AddStatus(CatalogFind.Status(catalog, "stun"), 1, 0, 2);
            bruiser.AddStatus(CatalogFind.Status(catalog, "root"), 1, 0, 2);

            // When
            bruiser.BeginTurn(true);

            // Then
            Assert.IsTrue(bruiser.IsStunnedNow);
            Assert.IsTrue(bruiser.IsRootedNow);
            Assert.IsFalse(bruiser.HasStatus(CatalogFind.Status(catalog, "stun")));
            Assert.IsFalse(bruiser.HasStatus(CatalogFind.Status(catalog, "root")));
        }

        [Test]
        public void GivenStealthedUnit_WhenStealthIsRemoved_ThenDefinitionStealthFlagClears()
        {
            // Given
            var catalog = new GameCatalog();
            Actor rogue = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "slice2a"));
            rogue.AddStatus(CatalogFind.Status(catalog, "stealth"), 2, 0, rogue.Uid);

            // When
            bool hadStealth = rogue.HasStealth();
            rogue.RemoveStealth();

            // Then
            Assert.IsTrue(hadStealth);
            Assert.IsFalse(rogue.HasStealth());
            Assert.IsFalse(rogue.HasStatus(CatalogFind.Status(catalog, "stealth")));
        }

        [Test]
        public void GivenBurnWithBoundDamage_WhenUnitTurnBegins_ThenDotAppliesOnceThroughTheDamageStrategy()
        {
            // Given
            var catalog = new GameCatalog();
            Actor bruiser = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "slice2a"));
            int hpBefore = bruiser.Hp;
            bruiser.AddStatus(CatalogFind.Status(catalog, "burn"), 2, 0, 1);

            // When
            bool began = bruiser.BeginTurn(true);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(hpBefore - 3, bruiser.Hp);
            Assert.AreEqual(1, FindStatus(bruiser, "burn").TickEffects.Count);
            Assert.IsInstanceOf<DamageEffect>(FindStatus(bruiser, "burn").TickEffects[0]);
            Assert.AreEqual(1, FindStatus(bruiser, "burn").Duration);
        }

        [Test]
        public void GivenStackedBleed_WhenUnitTurnBegins_ThenDamageStrategyUsesStackCountOnce()
        {
            // Given
            var catalog = new GameCatalog();
            Actor bruiser = CreateEnemy(catalog, CatalogFind.Encounter(catalog, "slice2a"));
            int hpBefore = bruiser.Hp;
            bruiser.AddStatus(CatalogFind.Status(catalog, "bleed"), 3, 0, 1);
            bruiser.AddStatus(CatalogFind.Status(catalog, "bleed"), 3, 0, 1);

            // When
            bruiser.BeginTurn(true);

            // Then
            Assert.AreEqual(2, FindStatus(bruiser, "bleed").Stacks);
            Assert.AreEqual(hpBefore - 4, bruiser.Hp);
        }

        [Test]
        public void GivenTurnFlowUnitWithBurn_WhenTurnStarts_ThenStatusEntitiesTickOnThePlayPath()
        {
            // Given
            var catalog = new GameCatalog();
            IEncounterTemplate encounter = CatalogFind.Encounter(catalog, "slice2a");
            Actor bruiser = CreateEnemy(catalog, encounter);
            int hpBefore = bruiser.Hp;
            bruiser.AddStatus(CatalogFind.Status(catalog, "burn"), 2, 0, 1);
            var units = new Dictionary<int, Actor> { [bruiser.Uid] = bruiser };
            var turns = new TurnFlow(encounter, units);
            turns.Register(bruiser);
            turns.Begin();

            // When
            bool began = turns.BeginTurnOf(bruiser.Uid);

            // Then
            Assert.IsTrue(began);
            Assert.AreEqual(hpBefore - 3, bruiser.Hp);
            Assert.AreEqual(1, FindStatus(bruiser, "burn").Duration);
        }

        private static Actor CreateEnemy()
        {
            var catalog = new GameCatalog();
            return CreateEnemy(catalog, CatalogFind.Encounter(catalog, "slice2a"));
        }

        private static Actor CreateEnemy(GameCatalog catalog, IEncounterTemplate encounter)
        {
            return CatalogFind.Actor(catalog, "bruiser").Create(new ActorSpawn(
                11,
                "enemy",
                new HexCoord(0, 0),
                new CombatRules(),
                encounter,
                new CombatRandom((min, max) => min),
                catalog));
        }

        private static Actor CreateActor(GameCatalog catalog, int uid)
        {
            IActorTemplate template = CatalogFind.Actor(catalog, "grunt");
            var spawn = new ActorSpawn(
                uid,
                "enemy",
                new HexCoord(0, 0),
                new CombatRules(),
                CatalogFind.Encounter(catalog, "slice1"),
                new CombatRandom((min, max) => min),
                catalog);
            return template.Create(spawn);
        }

        private static Status FindStatus(Actor actor, string templateId)
        {
            for (int i = 0; i < actor.Statuses.Count; i++)
            {
                if (actor.Statuses[i].TemplateId == templateId)
                {
                    return actor.Statuses[i];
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
