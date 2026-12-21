using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Tests.EditMode.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Abilities
{
    public class AbilityRuntimeTests
    {
        [Test]
        public void GivenAbilityTemplate_WhenCreated_ThenRuntimeOwnsCopiedCombatValues()
        {
            // Given
            var catalog = new GameCatalog();
            IAbilityTemplate template = CatalogFind.Ability(catalog, "s3_fireball");

            // When
            Ability ability = AbilityComposition.Create(template);

            // Then
            Assert.AreEqual(template.ActionPoints, ability.ActionPoints);
            Assert.AreEqual(template.Range, ability.Range);
            Assert.AreEqual(template.AreaRadius, ability.AreaRadius);
            Assert.AreEqual(template.Cooldown, ability.Cooldown);
            Assert.AreEqual(0, ability.RemainingCooldown);
            Assert.AreEqual(template.Effects.Count, ability.Effects.Count);
            Assert.AreEqual(template.Effects[0].Kind, ability.Effects[0].Kind);
            Assert.AreEqual(0, ability.LinkedModifiers.Count);
        }

        [Test]
        public void GivenAbilityInstance_WhenLiveValuesChange_ThenTemplateStaysUnchanged()
        {
            // Given
            var catalog = new GameCatalog();
            IAbilityTemplate template = CatalogFind.Ability(catalog, "s3_fireball");
            int templateAp = template.ActionPoints;
            int templateRange = template.Range;
            int templateArea = template.AreaRadius;
            Ability ability = AbilityComposition.Create(template);

            // When
            ability.SetActionPoints(1);
            ability.SetRange(9);
            ability.SetAreaRadius(4);
            ability.StartCooldown();

            // Then
            Assert.AreEqual(1, ability.ActionPoints);
            Assert.AreEqual(9, ability.Range);
            Assert.AreEqual(4, ability.AreaRadius);
            Assert.AreEqual(template.Cooldown, ability.RemainingCooldown);
            Assert.AreEqual(templateAp, template.ActionPoints);
            Assert.AreEqual(templateRange, template.Range);
            Assert.AreEqual(templateArea, template.AreaRadius);
        }

        [Test]
        public void GivenAbilityInstance_WhenCloned_ThenTheCloneIsIndependent()
        {
            // Given
            var catalog = new GameCatalog();
            Ability original = AbilityComposition.Create(CatalogFind.Ability(catalog, "attack"));
            Ability clone = AbilityComposition.Clone(original);

            // When
            clone.SetRange(6);
            clone.SetRemainingCooldown(2);

            // Then
            Assert.AreNotSame(original, clone);
            Assert.AreEqual(1, original.Range);
            Assert.AreEqual(0, original.RemainingCooldown);
            Assert.AreEqual(6, clone.Range);
            Assert.AreEqual(2, clone.RemainingCooldown);
        }

        [Test]
        public void GivenRuntimeAbility_WhenModifierIsApplied_ThenLiveValuesAndLinkedModifiersChange()
        {
            // Given
            var catalog = new GameCatalog();
            IAbilityTemplate template = CatalogFind.Ability(catalog, "s3_fireball");
            Ability ability = AbilityComposition.Create(template);
            IAbilityModifierTemplate amplify = CatalogFind.Modifier(catalog, "amplify");
            int originalArea = ability.AreaRadius;
            int originalAp = ability.ActionPoints;

            // When
            AbilityComposition.ApplyModifier(ability, amplify);

            // Then
            Assert.AreEqual(originalArea + 1, ability.AreaRadius);
            Assert.AreEqual(originalAp + 1, ability.ActionPoints);
            Assert.AreEqual(1, ability.LinkedModifiers.Count);
            Assert.AreEqual("Amplify", ability.LinkedModifiers[0].Name);
            Assert.AreEqual(originalArea, template.AreaRadius);
            Assert.AreEqual(originalAp, template.ActionPoints);
            Assert.AreEqual(originalArea, CatalogFind.Ability(catalog, "s3_fireball").AreaRadius);
        }

        [Test]
        public void GivenAbilityOnCooldown_WhenTurnTicks_ThenRemainingCooldownDecreases()
        {
            // Given
            var catalog = new GameCatalog();
            Ability ability = AbilityComposition.Create(CatalogFind.Ability(catalog, "s3_fireball"));
            ability.StartCooldown();

            // When
            ability.TickCooldown();

            // Then
            Assert.AreEqual(ability.Cooldown - 1, ability.RemainingCooldown);
        }

        [Test]
        public void GivenFireballTemplate_WhenSupportsAreComposed_ThenComposerUsesTheTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            IAbilityTemplate definition = CatalogFind.Ability(catalog, "s3_fireball");
            int definitionArea = definition.AreaRadius;

            // When
            var compatible = SupportCompatibility.Evaluate(definition, CatalogFind.Item(catalog, "support_increased_area"));
            ModifiedAbility modified = composer.Compose(
                definition,
                new[] { CatalogFind.Item(catalog, "support_increased_area"), CatalogFind.Item(catalog, "support_burning") });
            Ability runtime = AbilityComposition.Clone(modified.Runtime);

            // Then
            Assert.IsTrue(compatible.IsCompatible, compatible.Reason);
            Assert.AreEqual(definitionArea + 1, modified.Runtime.AreaRadius);
            Assert.AreEqual(definitionArea, CatalogFind.Ability(catalog, "s3_fireball").AreaRadius);
            Assert.AreEqual(2, runtime.Effects.Count);
            Assert.AreEqual(EffectKind.Condition, runtime.Effects[1].Kind);
            Assert.AreEqual(2, runtime.LinkedModifiers.Count);
            CollectionAssert.AreEquivalent(new[] { "Increased Area", "Burning" }, runtime.SupportNames);
        }

        [Test]
        public void GivenInnateAttack_WhenWeaponRangeIsRanged_ThenAttackUsesThatRange()
        {
            // Given
            var catalog = new GameCatalog();
            int templateRange = CatalogFind.Ability(catalog, "attack").Range;

            // When
            Ability melee = InnateAbilities.CreateAttackAbility(catalog, 1);
            Ability ranged = InnateAbilities.CreateAttackAbility(catalog, 5);
            Ability defend = InnateAbilities.CreateDefendAbility(catalog);

            // Then
            Assert.AreEqual(1, melee.Range);
            Assert.IsTrue(melee.HasTag("melee"));
            Assert.AreEqual(StatKind.Power, melee.Effects[0].Stat);
            Assert.AreEqual(5, ranged.Range);
            Assert.IsTrue(ranged.HasTag("ranged"));
            Assert.AreEqual(StatKind.Power, ranged.Effects[0].Stat);
            Assert.AreEqual(templateRange, CatalogFind.Ability(catalog, "attack").Range);
            Assert.AreEqual("defend", defend.TemplateId);
            Assert.AreEqual(EffectKind.Condition, defend.Effects[0].Kind);
        }

        [Test]
        public void GivenAdjacentEnemy_WhenInnateAttackHits_ThenEffectResolverUsesTheRuntimeAbility()
        {
            // Given
            var world = new CombatTestWorld("buildcraft_ambush");
            var warrior = world.PartyMember("brakka_s4");
            var bruiser = world.Enemy("bruiser");
            world.Place(warrior, new CellCoord(0, 0));
            world.Place(bruiser, new CellCoord(1, 0));
            world.Ready(warrior);
            int hpBefore = bruiser.Health;
            Ability attack = warrior.Abilities[world.AbilityIndex(warrior, "attack")];
            var resolver = new EffectResolver(
                world.Session.Encounter,
                world.Session.Catalog,
                new CombatRandom((min, max) => min));
            var result = new AbilityResult { isOk = true, uid = warrior.Uid };

            // When
            resolver.Apply(warrior, attack, bruiser, result, 1f, null);

            // Then
            Assert.Less(bruiser.Health, hpBefore);
            Assert.IsTrue(result.logs.Count > 0);
        }

        [Test]
        public void GivenSlice4Party_WhenCombatStarts_ThenGrantedAbilitiesAndInnatesArePresent()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyModel.CreateSandbox(catalog);

            // When
            var world = new CombatTestWorld("buildcraft_ambush", catalog, loadout);
            var warrior = world.PartyMember("brakka_s4");
            var mage = world.PartyMember("orin_s4");

            // Then
            Assert.AreEqual("attack", warrior.Abilities[0].TemplateId);
            Assert.AreEqual("defend", warrior.Abilities[1].TemplateId);
            Assert.AreEqual(1, warrior.Abilities[0].Range);
            Assert.AreEqual(2, mage.Abilities[0].Range);
            Assert.Greater(world.AbilityIndex(warrior, "s2_challenge"), 1);
            Assert.Greater(loadout.LoadoutAbilities(CatalogFind.Character(catalog, "brakka_s4")).Count, 2);
        }

        [Test]
        public void GivenCatalogAbility_WhenRuntimeIsClonedAndModified_ThenTheTemplateIsNotMutated()
        {
            // Given
            var catalog = new GameCatalog();
            IAbilityTemplate original = CatalogFind.Ability(catalog, "firebolt");
            int originalProjectiles = original.Projectiles;
            Ability clone = AbilityComposition.Clone(original.Create());

            // When
            AbilityComposition.ApplyModifier(clone, CatalogFind.Modifier(catalog, "multishot"));

            // Then
            Assert.AreEqual(originalProjectiles, original.Projectiles);
            Assert.AreEqual(originalProjectiles + 2, clone.Projectiles);
            Assert.AreEqual(0, original.Create().SupportNames.Count);
        }
    }
}
