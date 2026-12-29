using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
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
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;
            int apBefore = mage.Ap;

            // When
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.AreEqual(manaBefore - 10, mage.Mana);
            Assert.AreEqual(apBefore - 4, mage.Ap);
        }

        [Test]
        public void GivenCharacterTargetingAManaAbility_WhenTargetingIsCancelled_ThenManaAndActionPointsStayUnchanged()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.BeginTurns();
            TurnEntry entry = world.AdvanceTurn();
            foreach (int uid in world.AliveIn(entry))
            {
                world.BeginTurnOf(uid);
            }

            world.Session.OnPlayerTurn();
            Character mage = world.PartyMember("alden");
            world.Ready(mage);
            world.Session.Select(mage.Uid);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;
            int apBefore = mage.Ap;
            world.Session.ChooseAbility(fireball);
            Assert.AreEqual(fireball, world.Session.Pending);

            // When
            world.Session.Cancel();

            // Then
            Assert.AreEqual(-1, world.Session.Pending);
            Assert.AreEqual(manaBefore, mage.Mana);
            Assert.AreEqual(apBefore, mage.Ap);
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
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            mage.SetMana(9);
            int fireball = world.AbilityIndex(mage, "s3_fireball");

            // When
            string reason = world.Session.CheckAbility(mage.Uid, fireball);
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            StringAssert.Contains("Mana", reason);
            Assert.IsFalse(reason.Contains("AP"));
            Assert.IsFalse(result.isOk);
            Assert.AreEqual(9, mage.Mana);
        }

        [Test]
        public void GivenCharacterWithEnoughManaAndShortActionPoints_WhenManaAbilityIsTried_ThenTheAbilityIsIllegalAndTheRejectionNamesActionPoints()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            mage.SetActionPoints(1);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;

            // When
            string reason = world.Session.CheckAbility(mage.Uid, fireball);
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            StringAssert.Contains("AP", reason);
            Assert.IsFalse(reason.Contains("Mana"));
            Assert.IsFalse(result.isOk);
            Assert.AreEqual(manaBefore, mage.Mana);
        }

        [Test]
        public void GivenCharacterWithShortActionPointsAndShortMana_WhenManaAbilityIsTried_ThenTheRejectionNamesBothResources()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            mage.SetActionPoints(1);
            mage.SetMana(9);
            int fireball = world.AbilityIndex(mage, "s3_fireball");

            // When
            string reason = world.Session.CheckAbility(mage.Uid, fireball);
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            StringAssert.Contains("AP", reason);
            StringAssert.Contains("Mana", reason);
            Assert.IsFalse(result.isOk);
            Assert.AreEqual(9, mage.Mana);
            Assert.AreEqual(1, mage.Ap);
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
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            mage.DrainFloats();
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            var floated = new List<string>();
            world.Session.Floated += cue => floated.Add(cue.text);

            // When
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            CollectionAssert.Contains(floated, "-10 Mana");
        }

        [Test]
        public void GivenCharacterWhoConfirmsAManaAbility_WhenTheCombatLogRecordsTheAbility_ThenTheLogNamesMana()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");

            // When
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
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
            var world = new CombatTestWorld("ridge_watch");
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            Assert.AreEqual(24, mage.MaxMana);

            // When
            AbilityResult first = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);
            world.Session.FinishResolve();
            world.Ready(mage);
            AbilityResult second = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);
            world.Session.FinishResolve();
            world.Ready(mage);
            string third = world.Session.CheckAbility(mage.Uid, fireball);

            // Then
            Assert.IsTrue(first.isOk, first.fail);
            Assert.IsTrue(second.isOk, second.fail);
            Assert.AreEqual(4, mage.Mana);
            StringAssert.Contains("Mana", third);
        }

        [Test]
        public void GivenManaAbility_WhenActionPointCostIsScaled_ThenManaCostStaysUnchanged()
        {
            // Given
            var world = new CombatTestWorld("ridge_watch");
            world.Session.Rules.abilityCostScale = 2f;
            Character mage = world.PartyMember("alden");
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            world.Ready(mage);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;
            int apBefore = mage.Ap;

            // When
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            // Then
            Assert.IsTrue(result.isOk, result.fail);
            Assert.AreEqual(apBefore - 8, mage.Ap);
            Assert.AreEqual(manaBefore - 10, mage.Mana);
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
            replacement.BindEncounterEffects(world.Session.Effects);
            world.Session.Characters[original.Uid] = replacement;
            world.Session.Grid.Remove(original.Uid);
            world.Session.Grid.Register(replacement);
            replacement.EnsureInnateAbilities();
            replacement.ReplaceAbilities(original.Abilities);
            return replacement;
        }
    }
}
