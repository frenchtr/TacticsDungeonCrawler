using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Statuses;
using Tactics.Tests.EditMode.Combat;

namespace Tactics.Tests.EditMode.Abilities
{
    public class AbilityRuntimeTests
    {
        [Test]
        public void GivenAbilityTemplate_WhenCreated_ThenRuntimeOwnsCopiedCombatValues()
        {
            // Given
            var catalog = new GameCatalog();
            AbilityDefinition template = catalog.AbilityTemplates["s3_fireball"].Definition;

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
            AbilityDefinition template = catalog.AbilityTemplates["s3_fireball"].Definition;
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
            Ability original = AbilityComposition.Create(catalog.AbilityTemplates["attack"]);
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
            AbilityDefinition template = catalog.AbilityTemplates["fireball"].Definition;
            Ability ability = AbilityComposition.Create(template);
            ModDef amplify = catalog.Supports["amplify"];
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
            Assert.AreEqual(originalArea, catalog.Abilities["fireball"].aoe);
        }

        [Test]
        public void GivenAbilityOnCooldown_WhenTurnTicks_ThenRemainingCooldownDecreases()
        {
            // Given
            var catalog = new GameCatalog();
            Ability ability = AbilityComposition.Create(catalog.AbilityTemplates["fireball"]);
            ability.StartCooldown();

            // When
            ability.TickCooldown();

            // Then
            Assert.AreEqual(ability.Cooldown - 1, ability.RemainingCooldown);
        }

        [Test]
        public void GivenFireballDefinition_WhenSupportsAreComposed_ThenComposerStillUsesTheDefinition()
        {
            // Given
            var catalog = new GameCatalog();
            var composer = new AbilityComposer();
            AbilityDef definition = catalog.Abilities["s3_fireball"];
            int definitionArea = definition.aoe;

            // When
            var compatible = SupportCompatibility.Evaluate(definition, catalog.SupportOrbs["support_increased_area"]);
            ModifiedAbility modified = composer.Compose(
                definition,
                new[] { catalog.SupportOrbs["support_increased_area"], catalog.SupportOrbs["support_burning"] });
            Ability runtime = AbilityComposition.Create(modified.Ability);

            // Then
            Assert.IsTrue(compatible.IsCompatible, compatible.Reason);
            Assert.AreEqual(definitionArea + 1, modified.Ability.aoe);
            Assert.AreEqual(definitionArea, catalog.Abilities["s3_fireball"].aoe);
            Assert.AreEqual(2, runtime.Effects.Count);
            Assert.AreEqual(EffectKind.Status, runtime.Effects[1].Kind);
            Assert.AreEqual(2, runtime.LinkedModifiers.Count);
            CollectionAssert.AreEquivalent(new[] { "Increased Area", "Burning" }, runtime.SupportNames);
        }

        [Test]
        public void GivenInnateAttack_WhenWeaponRangeIsRanged_ThenAttackUsesThatRange()
        {
            // Given
            var catalog = new GameCatalog();
            int templateRange = catalog.AbilityTemplates["attack"].Definition.Range;

            // When
            Ability melee = InnateAbilities.CreateAttackAbility(catalog, 1);
            Ability ranged = InnateAbilities.CreateAttackAbility(catalog, 5);
            Ability defend = InnateAbilities.CreateDefendAbility(catalog);

            // Then
            Assert.AreEqual(1, melee.Range);
            Assert.IsTrue(melee.HasTag("melee"));
            Assert.AreEqual(StatKind.Str, melee.Effects[0].Stat);
            Assert.AreEqual(5, ranged.Range);
            Assert.IsTrue(ranged.HasTag("ranged"));
            Assert.AreEqual(StatKind.Dex, ranged.Effects[0].Stat);
            Assert.AreEqual(templateRange, catalog.AbilityTemplates["attack"].Definition.Range);
            Assert.AreEqual("defend", defend.TemplateId);
            Assert.AreEqual(EffectKind.Status, defend.Effects[0].Kind);
        }

        [Test]
        public void GivenAdjacentEnemy_WhenInnateAttackHits_ThenEffectResolverUsesTheRuntimeAbility()
        {
            // Given
            var world = new CombatTestWorld("slice2a");
            var warrior = world.Hero("brakka_s2");
            var bruiser = world.Enemy("bruiser");
            world.Place(warrior, new HexCoord(0, 0));
            world.Place(bruiser, new HexCoord(1, 0));
            world.Ready(warrior);
            int hpBefore = bruiser.hp;
            Ability attack = AbilityComposition.Create(warrior.abilities[world.AbilityIndex(warrior, "attack")]);
            var resolver = new EffectResolver(
                world.Session.Encounter,
                world.Session.Catalog,
                new CombatRandom((min, max) => min));
            var result = new AbilityResult { isOk = true, uid = warrior.uid };

            // When
            resolver.Apply(warrior, attack, bruiser, result, 1f, null);

            // Then
            Assert.Less(bruiser.hp, hpBefore);
            Assert.IsTrue(result.logs.Count > 0);
        }

        [Test]
        public void GivenSlice4PartyLoadout_WhenCombatStarts_ThenGrantedAbilitiesAndInnatesArePresent()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = PartyLoadout.CreateSandbox(catalog);

            // When
            var world = new CombatTestWorld("slice4", catalog, null, loadout);
            var warrior = world.Hero("brakka_s4");
            var mage = world.Hero("orin_s4");

            // Then
            Assert.AreEqual("attack", warrior.abilities[0].id);
            Assert.AreEqual("defend", warrior.abilities[1].id);
            Assert.AreEqual(1, warrior.abilities[0].range);
            Assert.AreEqual(2, mage.abilities[0].range);
            Assert.Greater(world.AbilityIndex(warrior, "s2_challenge"), 1);
            Assert.Greater(loadout.BuildAbilities("brakka_s4").Count, 2);
        }

        [Test]
        public void GivenCatalogAbility_WhenDefinitionIsCloned_ThenTheCatalogEntryIsNotMutated()
        {
            // Given
            var catalog = new GameCatalog();
            AbilityDef original = catalog.Abilities["firebolt"];
            int originalProjectiles = original.projectiles;

            // When
            AbilityDef clone = original.Clone();
            clone.Apply(catalog.Supports["multishot"]);

            // Then
            Assert.AreEqual(originalProjectiles, original.projectiles);
            Assert.AreEqual(originalProjectiles + 2, clone.projectiles);
            Assert.AreEqual(0, original.supportNames.Count);
        }
    }
}
