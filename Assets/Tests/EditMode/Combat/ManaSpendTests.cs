using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class ManaSpendTests
    {
        [Test]
        public void GivenCharacterWithEnoughActionPointsAndMana_WhenManaAbilityIsConfirmed_ThenBothPoolsFallByThatAbilityCost()
        {
            // Given
            CombatTestWorld world = OpenMageFireball(out Character mage, out CharacterSnapshot bruiser, out int fireball);
            CharacterSnapshot mageBefore = world.Session.Snapshot(mage.Uid);

            // When
            CombatCommandResult result = ConfirmTargeted(world, fireball, bruiser.Cell);
            CharacterSnapshot mageAfter = world.Session.Snapshot(mage.Uid);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(mageBefore.Mana - 10, mageAfter.Mana);
            Assert.AreEqual(mageBefore.Ap - 4, mageAfter.Ap);
        }

        [Test]
        public void GivenCharacterTargetingAManaAbility_WhenTargetingIsCancelled_ThenManaAndActionPointsStayUnchanged()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            Character mage = world.SelectActingPartyMember("alden");
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            CharacterSnapshot before = world.Session.Snapshot(mage.Uid);
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            Assert.AreEqual(fireball, world.Session.EncounterSnapshot().Pending);

            // When
            world.Session.Submit(CombatCommand.Cancel());
            CharacterSnapshot after = world.Session.Snapshot(mage.Uid);

            // Then
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().Pending);
            Assert.AreEqual(before.Mana, after.Mana);
            Assert.AreEqual(before.Ap, after.Ap);
        }

        [Test]
        public void GivenTelegraphedManaAbility_WhenWindupCommits_ThenManaIsSpentOnTheWindup()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            mage.AddAbility(TelegraphedFireball());
            int telegraph = world.AbilityIndex(mage, "test_telegraph_fireball");
            int manaBefore = mage.Mana;

            // When
            AbilityResult result = world.Session.TryAbility(mage.Uid, telegraph, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(result.isTelegraph);
            Assert.AreEqual(manaBefore - 10, mage.Mana);
        }

        [Test]
        public void GivenTelegraphedManaAbility_WhenTelegraphResolves_ThenManaIsNotSpentAgain()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            mage.AddAbility(TelegraphedFireball());
            int telegraph = world.AbilityIndex(mage, "test_telegraph_fireball");
            AbilityResult windup = world.Session.TryAbility(mage.Uid, telegraph, bruiser.Cell);
            Assert.IsTrue(windup.isOk, windup.fail);
            int manaAfterWindup = mage.Mana;

            // When
            AbilityResult resolved = world.Session.ResolveTelegraph(mage.Uid);

            // Then
            Assert.IsTrue(resolved.isOk, resolved.fail);
            Assert.AreEqual(manaAfterWindup, mage.Mana);
        }

        [Test]
        public void GivenCharacterWithEnoughActionPointsAndShortMana_WhenManaAbilityIsTried_ThenTheAbilityIsIllegalAndTheRejectionNamesMana()
        {
            // Given
            CombatTestWorld world = OpenMageFireball(out Character mage, out CharacterSnapshot bruiser, out int fireball);
            world.SetMana(mage.Uid, 9);

            // When
            CombatLegalAction legal = world.Session.EncounterSnapshot().LegalActions[fireball];
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiser.Cell));
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());

            // Then
            StringAssert.Contains("Mana", legal.RejectionReason);
            Assert.IsFalse(legal.RejectionReason.Contains("AP"));
            Assert.IsFalse(result.IsOk);
            Assert.AreEqual(9, world.Session.Snapshot(mage.Uid).Mana);
        }

        [Test]
        public void GivenCharacterWithEnoughManaAndShortActionPoints_WhenManaAbilityIsTried_ThenTheAbilityIsIllegalAndTheRejectionNamesActionPoints()
        {
            // Given
            CombatTestWorld world = OpenMageFireball(out Character mage, out CharacterSnapshot bruiser, out int fireball);
            world.SetActionPoints(mage.Uid, 1);
            int manaBefore = world.Session.Snapshot(mage.Uid).Mana;

            // When
            CombatLegalAction legal = world.Session.EncounterSnapshot().LegalActions[fireball];
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiser.Cell));
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());

            // Then
            StringAssert.Contains("AP", legal.RejectionReason);
            Assert.IsFalse(legal.RejectionReason.Contains("Mana"));
            Assert.IsFalse(result.IsOk);
            Assert.AreEqual(manaBefore, world.Session.Snapshot(mage.Uid).Mana);
        }

        [Test]
        public void GivenCharacterWithShortActionPointsAndShortMana_WhenManaAbilityIsTried_ThenTheRejectionNamesBothResources()
        {
            // Given
            CombatTestWorld world = OpenMageFireball(out Character mage, out CharacterSnapshot bruiser, out int fireball);
            world.SetActionPoints(mage.Uid, 1);
            world.SetMana(mage.Uid, 9);

            // When
            CombatLegalAction legal = world.Session.EncounterSnapshot().LegalActions[fireball];
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            world.Session.Submit(CombatCommand.Hover(bruiser.Cell));
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());
            CharacterSnapshot after = world.Session.Snapshot(mage.Uid);

            // Then
            StringAssert.Contains("AP", legal.RejectionReason);
            StringAssert.Contains("Mana", legal.RejectionReason);
            Assert.IsFalse(result.IsOk);
            Assert.AreEqual(9, after.Mana);
            Assert.AreEqual(1, after.Ap);
        }

        [Test]
        public void GivenCharacterWithZeroMaximumMana_WhenAttackOrDefendIsTried_ThenThoseStayLegalAndAManaAbilityIsIllegal()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character original = world.PartyMember("alden");
            Character mage = ReplaceWithZeroMana(world, original);
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(3, 4));
            world.Ready(mage);
            int attack = world.AbilityIndex(mage, "attack");
            int defend = world.AbilityIndex(mage, "defend");
            int fireball = world.AbilityIndex(mage, "s3_fireball");

            // When
            string attackReason = world.Session.CheckAbility(mage.Uid, attack);
            string defendReason = world.Session.CheckAbility(mage.Uid, defend);
            string fireballReason = world.Session.CheckAbility(mage.Uid, fireball);

            // Then
            Assert.AreEqual(0, mage.MaxMana);
            Assert.AreEqual(string.Empty, attackReason);
            Assert.AreEqual(string.Empty, defendReason);
            StringAssert.Contains("Mana", fireballReason);
        }

        [Test]
        public void GivenCharacterWhoConfirmsAManaAbility_WhenManaIsSpent_ThenAFloatingNumberShowsTheSpentAmount()
        {
            // Given
            CombatTestWorld world = OpenMageFireball(out Character mage, out CharacterSnapshot bruiser, out int fireball);
            mage.DrainFloats();
            var floated = new List<string>();
            world.Session.Floated += cue => floated.Add(cue.text);

            // When
            CombatCommandResult result = ConfirmTargeted(world, fireball, bruiser.Cell);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            CollectionAssert.Contains(floated, "-10 Mana");
        }

        [Test]
        public void GivenCharacterWhoConfirmsAManaAbility_WhenTheCombatLogRecordsTheAbility_ThenTheLogNamesMana()
        {
            // Given
            CombatTestWorld world = OpenMageFireball(out Character mage, out CharacterSnapshot bruiser, out int fireball);

            // When
            CombatCommandResult result = ConfirmTargeted(world, fireball, bruiser.Cell);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            bool namedMana = false;
            for (int i = 0; i < world.Session.LogLines.Count; i++)
            {
                if (world.Session.LogLines[i].Contains("Mana"))
                {
                    namedMana = true;
                    break;
                }
            }

            Assert.IsTrue(namedMana);
        }

        [Test]
        public void GivenPlaceholderManaCostsAndMagePool_WhenMageCastsFireballTwice_ThenManaFallsShortOfAnotherFireball()
        {
            // Given
            CombatTestWorld world = OpenMageFireball(out Character mage, out CharacterSnapshot bruiser, out int fireball);
            Assert.AreEqual(24, world.Session.Snapshot(mage.Uid).MaxMana);

            // When
            CombatCommandResult first = ConfirmTargeted(world, fireball, bruiser.Cell);
            world.Ready(mage.Uid);
            CombatCommandResult second = ConfirmTargeted(world, fireball, bruiser.Cell);
            world.Ready(mage.Uid);
            CombatLegalAction third = world.Session.EncounterSnapshot().LegalActions[fireball];

            // Then
            Assert.IsTrue(first.IsOk, first.Reason);
            Assert.IsTrue(second.IsOk, second.Reason);
            Assert.AreEqual(4, world.Session.Snapshot(mage.Uid).Mana);
            StringAssert.Contains("Mana", third.RejectionReason);
        }

        [Test]
        public void GivenManaAbility_WhenActionPointCostIsScaled_ThenManaCostStaysUnchanged()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.Session.Rules.abilityCostScale = 2f;
            world.OpenCombat();
            Character mage = world.SelectActingPartyMember("alden");
            CharacterSnapshot bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(mage.Uid, new CellCoord(2, 4));
            world.Place(bruiser.Uid, new CellCoord(5, 4));
            world.Ready(mage.Uid);
            int fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            CharacterSnapshot before = world.Session.Snapshot(mage.Uid);

            // When
            CombatCommandResult result = ConfirmTargeted(world, fireball, world.Session.Snapshot(bruiser.Uid).Cell);
            CharacterSnapshot after = world.Session.Snapshot(mage.Uid);

            // Then
            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.AreEqual(before.Ap - 8, after.Ap);
            Assert.AreEqual(before.Mana - 10, after.Mana);
        }

        private static CombatTestWorld OpenMageFireball(out Character mage, out CharacterSnapshot bruiser, out int fireball)
        {
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            mage = world.SelectActingPartyMember("alden");
            bruiser = world.EnemySnapshot("skirmish_bruiser");
            world.Place(mage.Uid, new CellCoord(2, 4));
            world.Place(bruiser.Uid, new CellCoord(5, 4));
            world.Ready(mage.Uid);
            fireball = world.AbilityIndex(mage.Uid, "s3_fireball");
            bruiser = world.Session.Snapshot(bruiser.Uid);
            return world;
        }

        private static CombatCommandResult ConfirmTargeted(CombatTestWorld world, int abilityIndex, CellCoord cell)
        {
            world.Session.Submit(CombatCommand.ChooseAbility(abilityIndex));
            world.Session.Submit(CombatCommand.Hover(cell));
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());
            world.Session.FinishResolve();
            return result;
        }

        private static Ability TelegraphedFireball()
        {
            return new CatalogAbilityTemplate(
                "test_telegraph_fireball",
                "Telegraphed Fireball",
                "bomb",
                "Explode a fireball after a windup.",
                4,
                5,
                1,
                0,
                TargetKind.Area,
                AffectsKind.Enemy,
                AreaShape.Area,
                true,
                new[] { "ability", "aoe", "fire" },
                new IEffectTemplate[] { CatalogEffectTemplate.Damage("test_telegraph_fireball:damage", 4, 6, StatKind.Power) },
                manaCost: 10).Create();
        }

        private static Character ReplaceWithZeroMana(CombatTestWorld world, Character original)
        {
            ICharacterTemplate source = original.Template;
            var template = new CatalogCharacterTemplate(
                source.Id,
                source.DisplayName,
                source.PresetName,
                source.Roles,
                source.Ai,
                source.Color,
                source.BodyScale,
                source.BaseHealth,
                0,
                source.Power,
                source.Toughness,
                source.Speed,
                source.Armor,
                source.MoveRange,
                source.Initiative,
                source.AttackRange,
                source.Equipment,
                source.Conditions,
                source.StartingAbilityOrbs,
                source.Abilities);
            Character replacement = template.Create(new CharacterSpawn(
                original.Uid,
                original.Side,
                original.Cell,
                world.Session.Rules,
                world.Session.Encounter,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                world.Session.Catalog));
            world.Session.Characters[original.Uid] = replacement;
            world.Session.Grid.Remove(original.Uid);
            world.Session.Grid.Register(replacement);
            replacement.EnsureInnateAbilities();
            replacement.ReplaceAbilities(original.Abilities);
            return replacement;
        }
    }
}
