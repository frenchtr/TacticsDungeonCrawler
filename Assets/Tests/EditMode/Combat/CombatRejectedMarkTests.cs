using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Presentation.Combat.Hud;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatRejectedMarkTests
    {
        [Test]
        public void GivenReachableCharacter_WhenOutOfReachMoveIsConfirmed_ThenHoveredCellIsMarkedAndFlashIsKept()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord far = world.OutOfReachCell();
            int ap = world.Selected.Ap;
            CellCoord start = world.Selected.Cell;

            world.Confirm(far);

            Assert.AreEqual("Out of reach (AP or move range)", world.Session.FlashText);
            AssertCellMark(world.Session, far);
            Assert.AreEqual(ap, world.Selected.Ap);
            Assert.AreEqual(start, world.Selected.Cell);
        }

        [Test]
        public void GivenBlockedHoveredCell_WhenMoveIsConfirmed_ThenHoveredCellIsMarkedAndFlashIsKept()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord rock = new CellCoord(6, 7);

            world.Confirm(rock);

            Assert.AreEqual("That Cell is blocked", world.Session.FlashText);
            AssertCellMark(world.Session, rock);
        }

        [Test]
        public void GivenRootedCharacter_WhenMoveIsConfirmed_ThenHoveredCellIsMarkedAndFlashIsKept()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.Selected.AddCondition(CatalogFind.Condition(world.Catalog, "root"), 2, 0, world.Selected.Uid);
            world.Selected.BeginTurn(true);
            world.World.Ready(world.Selected);
            CellCoord destination = world.AdjacentFreeCell();

            world.Confirm(destination);

            Assert.AreEqual(world.Selected.DisplayName + " is rooted", world.Session.FlashText);
            AssertCellMark(world.Session, destination);
        }

        [Test]
        public void GivenCharacterAtFullMoveRange_WhenMoveIsConfirmed_ThenHoveredCellIsMarkedAndFlashIsKept()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.World.SetMovedThisTurn(world.Selected.Uid, world.Selected.MoveRange);
            CellCoord destination = world.AdjacentFreeCell();

            world.Confirm(destination);

            Assert.AreEqual(
                world.Selected.DisplayName + " has moved its full " + world.Selected.MoveRange + " Cells this Turn",
                world.Session.FlashText);
            AssertCellMark(world.Session, destination);
        }

        [TestCase("out-of-range")]
        [TestCase("no-los")]
        [TestCase("pick-enemy")]
        [TestCase("blocked")]
        public void GivenPendingAbility_WhenInvalidTargetIsConfirmed_ThenHoveredCellIsMarkedAndFlashIsKept(string reasonKind)
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.OpenAlden();
            int ability = world.World.AbilityIndex(world.Selected, "attack");
            world.Session.Submit(CombatCommand.ChooseAbility(ability));
            CellCoord target = world.TargetFor(reasonKind);
            int pending = world.Session.Pending;

            world.Confirm(target);

            Assert.IsNotEmpty(world.Session.FlashText);
            AssertCellMark(world.Session, target);
            Assert.AreEqual(pending, world.Session.Pending);
        }

        [Test]
        public void GivenNoAbilityChosen_WhenEnemyCharacterIsClicked_ThenWholeActionBarIsMarkedAndFlashIsKept()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            Character enemy = world.World.Enemy("skirmish_bruiser");

            world.Confirm(enemy.Cell);

            StringAssert.StartsWith("Choose an attack first", world.Session.FlashText);
            Assert.AreEqual(CombatRejectedMarkKind.ActionBar, world.Session.RejectedMark.Kind);
        }

        [TestCase("cooldown")]
        [TestCase("ap")]
        [TestCase("mana")]
        public void GivenUnavailableAbility_WhenChosenFromItsActionSlot_ThenThatActionSlotIsMarked(string shortage)
        {
            CombatRejectedMarkWorld world = shortage == "mana"
                ? CombatRejectedMarkWorld.OpenAlden()
                : CombatRejectedMarkWorld.Open();
            int ability = world.World.AbilityIndex(world.Selected, shortage == "mana" ? "s3_fireball" : "defend");
            int slot = world.SlotHoldingAbility(world.Session.Actions.Spec(world.Selected.Uid, ability).TemplateId);
            world.MakeUnavailable(ability, shortage);

            world.Session.Submit(CombatCommand.ChooseAbility(ability, slot));

            Assert.IsNotEmpty(world.Session.FlashText);
            Assert.AreEqual(CombatRejectedMarkKind.ActionSlot, world.Session.RejectedMark.Kind);
            Assert.AreEqual(slot, world.Session.RejectedMark.SlotIndex);
        }

        [Test]
        public void GivenUnavailableAbilityOnActionBar_WhenChosenByKeyboard_ThenItsFirstMatchingActionSlotIsMarked()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            IAbilityTemplate defend = world.Catalog.DefendAbility;
            world.ClearAbilityFromBar(defend);
            Assert.IsTrue(world.Party.TryPlaceActionBarAbility(world.Selected.Template, defend, 4).IsCompatible);
            Assert.IsTrue(world.Party.TryPlaceActionBarAbility(world.Selected.Template, defend, 7).IsCompatible);
            int ability = world.World.AbilityIndex(world.Selected, "defend");
            world.MakeUnavailable(ability, "ap");

            world.Session.Submit(CombatCommand.ChooseAbility(ability));

            Assert.AreEqual(CombatRejectedMarkKind.ActionSlot, world.Session.RejectedMark.Kind);
            Assert.AreEqual(4, world.Session.RejectedMark.SlotIndex);
        }

        [Test]
        public void GivenUnavailableSelfTargetedAbility_WhenChosenFromItsActionSlot_ThenThatActionSlotIsMarked()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            int defend = world.World.AbilityIndex(world.Selected, "defend");
            int slot = world.SlotHoldingAbility("defend");
            world.MakeUnavailable(defend, "ap");

            world.Session.Submit(CombatCommand.ChooseAbility(defend, slot));

            Assert.IsNotEmpty(world.Session.FlashText);
            Assert.AreEqual(CombatRejectedMarkKind.ActionSlot, world.Session.RejectedMark.Kind);
            Assert.AreEqual(slot, world.Session.RejectedMark.SlotIndex);
        }

        [Test]
        public void GivenUnavailableAbility_WhenChosenFromTheAbilityLibrary_ThenTheKeyboardRuleMarksTheFirstMatchingSlot()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            IAbilityTemplate defend = world.Catalog.DefendAbility;
            world.ClearAbilityFromBar(defend);
            Assert.IsTrue(world.Party.TryPlaceActionBarAbility(world.Selected.Template, defend, 5).IsCompatible);
            int ability = world.World.AbilityIndex(world.Selected, "defend");
            world.MakeUnavailable(ability, "ap");

            world.Session.Submit(CombatCommand.ChooseAbility(ability, -1));

            Assert.AreEqual(CombatRejectedMarkKind.ActionSlot, world.Session.RejectedMark.Kind);
            Assert.AreEqual(5, world.Session.RejectedMark.SlotIndex);
        }

        [Test]
        public void GivenUnavailableAbilityWithNoShortcut_WhenChosenFromTheAbilityLibrary_ThenWholeActionBarIsMarked()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.ClearAbilityFromBar(world.Catalog.DefendAbility);
            int ability = world.World.AbilityIndex(world.Selected, "defend");
            world.MakeUnavailable(ability, "ap");

            world.Session.Submit(CombatCommand.ChooseAbility(ability, -1));

            Assert.AreEqual(CombatRejectedMarkKind.ActionBar, world.Session.RejectedMark.Kind);
        }

        [Test]
        public void GivenUnavailableAbilityWithNoShortcut_WhenChosenByKeyboard_ThenWholeActionBarIsMarked()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.ClearAbilityFromBar(world.Catalog.DefendAbility);
            int ability = world.World.AbilityIndex(world.Selected, "defend");
            world.MakeUnavailable(ability, "ap");

            world.Session.Submit(CombatCommand.ChooseAbility(ability));

            Assert.AreEqual(CombatRejectedMarkKind.ActionBar, world.Session.RejectedMark.Kind);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GivenRejectedConsumable_WhenUsedFromItsActionSlot_ThenThatActionSlotIsMarked(bool missingActionPoints)
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            IItemTemplate potion = CatalogFind.Item(world.Catalog, "health_potion");
            int slot = world.SlotHoldingItem(potion);
            int count = world.Party.AvailableCount(potion);
            int ap = world.Selected.Ap;
            int health = world.Selected.Health;
            if (missingActionPoints)
            {
                world.World.SetActionPoints(world.Selected.Uid, 0);
                ap = 0;
            }
            else
            {
                world.Party.TryUseItem(potion);
                world.Party.TryUseItem(potion);
                count = world.Party.AvailableCount(potion);
            }

            world.Session.Submit(CombatCommand.UseItem(world.Selected.Uid, potion, slot));

            Assert.IsNotEmpty(world.Session.FlashText);
            Assert.AreEqual(CombatRejectedMarkKind.ActionSlot, world.Session.RejectedMark.Kind);
            Assert.AreEqual(slot, world.Session.RejectedMark.SlotIndex);
            Assert.AreEqual(count, world.Party.AvailableCount(potion));
            Assert.AreEqual(ap, world.Selected.Ap);
            Assert.AreEqual(health, world.Selected.Health);
        }

        [Test]
        public void GivenSameConsumableOnTwoSlots_WhenUsedFromOneSlot_ThenOnlyTheUsedSlotIsMarked()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            IItemTemplate potion = CatalogFind.Item(world.Catalog, "health_potion");
            world.Party.TryPlaceActionBarItem(world.Selected.Template, potion, 8);
            world.World.SetActionPoints(world.Selected.Uid, 0);

            world.Session.Submit(CombatCommand.UseItem(world.Selected.Uid, potion, 8));

            Assert.AreEqual(8, world.Session.RejectedMark.SlotIndex);
        }

        [Test]
        public void GivenReadyPartyCharacter_WhenClickedWithNoAbilityPending_ThenItIsSelectedAndNoMarkIsAdded()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            Character other = world.OtherReadyPartyMember();
            int logs = world.Session.LogLines.Count;

            world.Confirm(other.Cell);

            Assert.AreEqual(other.Uid, world.Session.Selected);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
            Assert.AreEqual(logs, world.Session.LogLines.Count);
        }

        [Test]
        public void GivenVisibleCellMark_WhenAnotherReadyPartyCharacterIsClicked_ThenTheMarkClearsAndNoNewMarkIsAdded()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            Character other = world.OtherReadyPartyMember();
            int logs = world.Session.LogLines.Count;

            world.Confirm(other.Cell);

            Assert.AreEqual(other.Uid, world.Session.Selected);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
            Assert.AreEqual(logs, world.Session.LogLines.Count);
        }

        [TestCase("confirm")]
        [TestCase("ability")]
        [TestCase("end-turn")]
        public void GivenBusyEncounter_WhenPlayerInputIsRefused_ThenFlashAndOneLogEntryAppearAndNoMarkIsAdded(string input)
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MakeBusy();
            int logs = world.Session.LogLines.Count;

            world.SubmitBusy(input);

            Assert.AreEqual(CombatSession.WaitForCurrentAction, world.Session.FlashText);
            Assert.AreEqual(logs + 1, world.Session.LogLines.Count);
            StringAssert.Contains(CombatSession.WaitForCurrentAction, world.Session.LogLines[world.Session.LogLines.Count - 1]);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenPartyMemberThatCannotBeSelected_WhenClickedOnPartyStrip_ThenFlashAndOneLogEntryAppearAndNoMarkIsAdded()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            Character other = world.OtherReadyPartyMember();
            world.Session.Submit(CombatCommand.EndTurn());
            world.World.Ready(other);
            other.IsDone = true;
            int index = world.Session.PartyMemberUids.IndexOf(other.Uid);
            int logs = world.Session.LogLines.Count;

            world.Session.Submit(CombatCommand.PartyClicked(index));

            StringAssert.Contains("already ended the turn", world.Session.FlashText);
            Assert.AreEqual(logs + 1, world.Session.LogLines.Count);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenKilledPartyMember_WhenClickedOnPartyStrip_ThenFlashAndOneLogEntryAppearAndNoMarkIsAdded()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            Character other = world.OtherReadyPartyMember();
            world.World.SetHealth(other.Uid, 0);
            world.Session.OnDefeated(other.Uid);
            int index = world.Session.PartyMemberUids.IndexOf(other.Uid);
            int logs = world.Session.LogLines.Count;

            world.Session.Submit(CombatCommand.PartyClicked(index));

            StringAssert.Contains("is killed", world.Session.FlashText);
            Assert.AreEqual(logs + 1, world.Session.LogLines.Count);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenFlashOnlyRejectionHappens_ThenExistingMarkStays()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord marked = world.MarkOutOfReach();
            Character other = world.OtherReadyPartyMember();
            other.IsDone = true;
            int logs = world.Session.LogLines.Count;
            int index = world.Session.PartyMemberUids.IndexOf(other.Uid);

            world.Session.Submit(CombatCommand.PartyClicked(index));

            Assert.AreEqual(logs + 1, world.Session.LogLines.Count);
            AssertCellMark(world.Session, marked);
        }

        [Test]
        public void GivenSilentConfirmOrRefusedActionBarEdit_WhenItHappens_ThenNoMarkAndNoLogEntry()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            int selected = world.Session.Selected;
            int logs = world.Session.LogLines.Count;
            string flash = world.Session.FlashText;

            world.Confirm(world.Selected.Cell);

            Assert.AreEqual(selected, world.Session.Selected);
            Assert.AreEqual(flash, world.Session.FlashText);
            Assert.AreEqual(logs, world.Session.LogLines.Count);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);

            world.Session.Flash("That Action Slot cannot take this shortcut.");
            Assert.AreEqual(logs, world.Session.LogLines.Count);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);

            CellCoord marked = world.MarkOutOfReach();
            logs = world.Session.LogLines.Count;
            world.Session.Flash("That Action Slot cannot take this shortcut.");
            Assert.AreEqual(logs, world.Session.LogLines.Count);
            AssertCellMark(world.Session, marked);
        }

        [UnityTest]
        public IEnumerator GivenOutOfReachMark_WhenFlashExpiresAndPlayerHoversOrCancels_ThenMarkStays()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord marked = world.MarkOutOfReach();
            float firstUntil = world.Session.FlashUntil;

            world.Session.Submit(CombatCommand.Hover(world.AdjacentFreeCell()));
            world.Session.Submit(CombatCommand.Cancel());
            yield return null;
            world.Confirm(marked);
            CombatEncounterSnapshot repeated = world.Session.EncounterSnapshot();

            Assert.GreaterOrEqual(repeated.FlashUntil, firstUntil);
            Assert.AreEqual("Out of reach (AP or move range)", repeated.FlashText);
            AssertCellMark(world.Session, marked);
            world.CreateChrome();
            world.LastChrome.Refresh(repeated, repeated.FlashUntil - 0.1f, false, false);
            Assert.IsTrue(world.LastChromeRoot.Q("flash-toast").ClassListContains("visible"));
            world.LastChrome.Refresh(world.Session.EncounterSnapshot(), repeated.FlashUntil + 2f, false, false);
            Assert.IsFalse(world.LastChromeRoot.Q("flash-toast").ClassListContains("visible"));
            AssertCellMark(world.Session, marked);
        }

        [TestCase("cell")]
        [TestCase("slot")]
        [TestCase("bar")]
        public void GivenVisibleRejectedMark_WhenAcceptedMoveHappens_ThenMarkIsGone(string kind)
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.SeedMark(kind);

            world.AcceptMove();

            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenAcceptedAbilityHappens_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            int defend = world.World.AbilityIndex(world.Selected, "defend");

            world.Session.Submit(CombatCommand.ChooseAbility(defend));
            world.Session.SettlePresentation();

            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenAcceptedPendingAbilityTargetIsConfirmed_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            Character enemy = world.World.Enemy("skirmish_bruiser");
            world.World.Place(world.Selected, new CellCoord(enemy.Cell.x - 1, enemy.Cell.z));
            world.World.Ready(world.Selected);
            int attack = world.World.AbilityIndex(world.Selected, "attack");
            world.Session.Submit(CombatCommand.ChooseAbility(attack));
            world.Session.Submit(CombatCommand.Hover(enemy.Cell));

            world.Session.Submit(CombatCommand.Confirm());
            world.Session.SettlePresentation();

            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenAcceptedConsumableUseHappens_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            world.World.SetHealth(world.Selected.Uid, 1);
            IItemTemplate potion = CatalogFind.Item(world.Catalog, "health_potion");
            int slot = world.SlotHoldingItem(potion);

            CombatCommandResult result = world.Session.Submit(CombatCommand.UseItem(world.Selected.Uid, potion, slot));

            Assert.IsTrue(result.IsOk, result.Reason);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenEndTurnIsAccepted_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();

            world.Session.Submit(CombatCommand.EndTurn());

            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GivenWholeActionBarMark_WhenAbilityIsChosenSuccessfully_ThenMarkIsGone(bool fromSlot)
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.Confirm(world.World.Enemy("skirmish_bruiser").Cell);
            int attack = world.World.AbilityIndex(world.Selected, "attack");
            int slot = world.SlotHoldingAbility("attack");

            if (fromSlot)
            {
                world.Session.Submit(CombatCommand.ChooseAbility(attack, slot));
            }
            else
            {
                world.Session.Submit(CombatCommand.ChooseAbility(attack));
            }

            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenWholeActionBarMarkFromUnavailableAbilityWithNoShortcut_WhenAbilityIsChosenSuccessfully_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.ClearAbilityFromBar(world.Catalog.DefendAbility);
            int defend = world.World.AbilityIndex(world.Selected, "defend");
            world.MakeUnavailable(defend, "ap");
            world.Session.Submit(CombatCommand.ChooseAbility(defend));
            Assert.AreEqual(CombatRejectedMarkKind.ActionBar, world.Session.RejectedMark.Kind);
            world.World.Ready(world.Selected);
            int attack = world.World.AbilityIndex(world.Selected, "attack");

            world.Session.Submit(CombatCommand.ChooseAbility(attack));

            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenCellOrSlotMark_WhenAbilityIsChosenSuccessfully_ThenMarkStays()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord marked = world.MarkOutOfReach();
            int attack = world.World.AbilityIndex(world.Selected, "attack");

            world.Session.Submit(CombatCommand.ChooseAbility(attack));

            AssertCellMark(world.Session, marked);
            world.Session.Submit(CombatCommand.ChooseAbility(attack));
            AssertCellMark(world.Session, marked);

            world = CombatRejectedMarkWorld.Open();
            int defend = world.World.AbilityIndex(world.Selected, "defend");
            int slot = world.SlotHoldingAbility("defend");
            world.MakeUnavailable(defend, "cooldown");
            world.Session.Submit(CombatCommand.ChooseAbility(defend, slot));
            Assert.AreEqual(slot, world.Session.RejectedMark.SlotIndex);
            world.World.Ready(world.Selected);
            world.Selected.Abilities[defend].SetRemainingCooldown(2);

            world.Session.Submit(CombatCommand.ChooseAbility(attack));

            Assert.AreEqual(CombatRejectedMarkKind.ActionSlot, world.Session.RejectedMark.Kind);
            Assert.AreEqual(slot, world.Session.RejectedMark.SlotIndex);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenSelectedCharacterChangesByTab_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();

            world.Session.Submit(CombatCommand.NextPartyMember());

            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenSelectedCharacterChangesByPartyStrip_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            Character other = world.OtherReadyPartyMember();
            int index = world.Session.PartyMemberUids.IndexOf(other.Uid);

            world.Session.Submit(CombatCommand.PartyClicked(index));

            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenAnotherPartyCharacterIsClickedOnGrid_ThenMarkIsGoneAndNoNewMarkAppears()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            Character other = world.OtherReadyPartyMember();

            world.Confirm(other.Cell);

            Assert.AreEqual(other.Uid, world.Session.Selected);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenSameCharacterIsSelectedAgain_ThenMarkStays()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord marked = world.MarkOutOfReach();
            int selected = world.Session.Selected;
            int index = world.Session.PartyMemberUids.IndexOf(selected);

            world.Session.Submit(CombatCommand.PartyClicked(index));

            Assert.AreEqual(selected, world.Session.Selected);
            AssertCellMark(world.Session, marked);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenPartyStripClickIsRefused_ThenMarkStays()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord marked = world.MarkOutOfReach();
            Character other = world.OtherReadyPartyMember();
            other.IsDone = true;
            int selected = world.Session.Selected;
            int index = world.Session.PartyMemberUids.IndexOf(other.Uid);

            world.Session.Submit(CombatCommand.PartyClicked(index));

            Assert.AreEqual(selected, world.Session.Selected);
            AssertCellMark(world.Session, marked);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenSameRejectionRepeats_ThenExactlyOneMarkRemains()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord marked = world.MarkOutOfReach();

            world.Confirm(marked);

            AssertCellMark(world.Session, marked);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenDifferentRejectionHappens_ThenOnlyLatestTargetIsMarked()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            Character enemy = world.World.Enemy("skirmish_bruiser");

            world.Confirm(enemy.Cell);

            Assert.AreEqual(CombatRejectedMarkKind.ActionBar, world.Session.RejectedMark.Kind);
            world.Confirm(new CellCoord(6, 7));
            AssertCellMark(world.Session, new CellCoord(6, 7));
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenEncounterEndsInVictory_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            world.KillAllEnemies();

            world.Session.CheckEnd();

            Assert.IsTrue(world.Session.isOver);
            Assert.AreEqual("Victory", world.Session.Outcome().Title);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenVisibleRejectedMark_WhenEncounterEndsInDefeat_ThenMarkIsGone()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            world.KillAllParty();

            world.Session.CheckEnd();

            Assert.IsTrue(world.Session.isOver);
            Assert.AreEqual("Defeat", world.Session.Outcome().Title);
            Assert.IsFalse(world.Session.RejectedMark.HasMark);
        }

        [Test]
        public void GivenAnyMarkedRejection_WhenItIsFlashed_ThenLogGainsOneEntryWithItsReason()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            int logs = world.Session.LogLines.Count;

            world.MarkOutOfReach();

            Assert.AreEqual(logs + 1, world.Session.LogLines.Count);
            StringAssert.Contains("Out of reach", world.Session.LogLines[world.Session.LogLines.Count - 1]);
        }

        [Test]
        public void GivenRepeatedRejections_WhenLogged_ThenEachAddsOneEntryAndLogKeepsItsLimit()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            for (int i = 0; i < 16; i++)
            {
                world.Session.Log("seed-" + i);
            }

            world.MarkOutOfReach();
            world.Confirm(world.OutOfReachCell());
            world.Confirm(world.World.Enemy("skirmish_bruiser").Cell);

            Assert.AreEqual(16, world.Session.LogLines.Count);
            StringAssert.Contains("Choose an attack first", world.Session.LogLines[world.Session.LogLines.Count - 1]);
            world.AcceptMove();
            bool sawMove = false;
            for (int i = 0; i < world.Session.LogLines.Count; i++)
            {
                if (world.Session.LogLines[i].Contains("moves"))
                {
                    sawMove = true;
                }
            }

            Assert.IsTrue(sawMove);
        }

        [Test]
        public void GivenRejectedMark_WhenEncounterSnapshotIsRead_ThenItCarriesKindAndTarget()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            CellCoord marked = world.MarkOutOfReach();
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();

            Assert.AreEqual(CombatRejectedMarkKind.Cell, snapshot.RejectedMark.Kind);
            Assert.AreEqual(marked, snapshot.RejectedMark.Cell);
            Assert.AreEqual(world.Session.FlashText, snapshot.FlashText);

            world.AcceptMove();
            Assert.IsFalse(world.Session.EncounterSnapshot().RejectedMark.HasMark);
        }

        [Test]
        public void GivenEachRejection_WhenItHappens_ThenFlashTextResourcesAndCommandOutcomeMatchMain()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            int ap = world.Selected.Ap;
            CellCoord far = world.OutOfReachCell();

            CombatCommandResult result = world.Confirm(far);

            Assert.IsFalse(result.IsOk);
            Assert.AreEqual("Out of reach (AP or move range)", world.Session.FlashText);
            Assert.AreEqual(ap, world.Selected.Ap);
            world.AcceptMove();
            Assert.AreNotEqual(far, world.Selected.Cell);
        }

        [Test]
        public void GivenRejectionFlash_WhenChromeRefreshes_ThenFlashShowsForItsExistingDuration()
        {
            CombatRejectedMarkWorld world = CombatRejectedMarkWorld.Open();
            world.MarkOutOfReach();
            CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
            world.CreateChrome();
            CombatHudChrome chrome = world.LastChrome;
            VisualElement root = world.LastChromeRoot;

            chrome.Refresh(snapshot, snapshot.FlashUntil - 0.1f, false, false);
            Assert.IsTrue(root.Q("flash-toast").ClassListContains("visible"));
            Assert.IsTrue(snapshot.RejectedMark.HasMark);

            chrome.Refresh(world.Session.EncounterSnapshot(), snapshot.FlashUntil + 2f, false, false);
            Assert.IsFalse(root.Q("flash-toast").ClassListContains("visible"));
            Assert.IsTrue(world.Session.RejectedMark.HasMark);
        }

        private static void AssertCellMark(CombatSession session, CellCoord cell)
        {
            Assert.AreEqual(CombatRejectedMarkKind.Cell, session.RejectedMark.Kind);
            Assert.AreEqual(cell, session.RejectedMark.Cell);
        }
    }

    internal sealed class CombatRejectedMarkWorld
    {
        public VisualElement LastChromeRoot;
        public CombatHudChrome LastChrome;

        public CombatTestWorld World { get; }
        public CombatSession Session => this.World.Session;
        public GameCatalog Catalog => (GameCatalog)this.Session.Catalog;
        public PartyModel Party => this.Session.Party;
        public Character Selected => this.World.SelectedCharacter();

        private CombatRejectedMarkWorld(CombatTestWorld world)
        {
            this.World = world;
        }

        public static CombatRejectedMarkWorld Open()
        {
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            world.SelectActingPartyMember("rowan");
            return new CombatRejectedMarkWorld(world);
        }

        public static CombatRejectedMarkWorld OpenAlden()
        {
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            world.SelectActingPartyMember("alden");
            return new CombatRejectedMarkWorld(world);
        }

        public CombatHudChrome CreateChrome()
        {
            this.LastChromeRoot = MakeRoot();
            this.LastChrome = new CombatHudChrome();
            this.LastChrome.Bind(this.LastChromeRoot, new HudInteractionHost(this.LastChromeRoot), new SilentHost(), null);
            return this.LastChrome;
        }

        public CombatCommandResult Confirm(CellCoord cell)
        {
            this.Session.Submit(CombatCommand.Hover(cell));
            return this.Session.Submit(CombatCommand.Confirm());
        }

        public CellCoord MarkOutOfReach()
        {
            CellCoord far = this.OutOfReachCell();
            this.Confirm(far);
            return far;
        }

        public CellCoord OutOfReachCell()
        {
            return new CellCoord(15, 15);
        }

        public CellCoord AdjacentFreeCell()
        {
            CellCoord origin = this.Selected.Cell;
            CellCoord[] candidates =
            {
                new CellCoord(origin.x + 1, origin.z),
                new CellCoord(origin.x - 1, origin.z),
                new CellCoord(origin.x, origin.z + 1),
                new CellCoord(origin.x, origin.z - 1)
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (this.Session.InBounds(candidates[i]) && this.Session.Occupant(candidates[i]) == 0 && this.Session.Actions.CanMove(this.Selected.Uid, candidates[i]) == "")
                {
                    return candidates[i];
                }
            }

            return new CellCoord(origin.x + 1, origin.z);
        }

        public CellCoord TargetFor(string reasonKind)
        {
            if (reasonKind == "out-of-range")
            {
                return new CellCoord(15, 15);
            }

            if (reasonKind == "blocked")
            {
                return new CellCoord(6, 7);
            }

            if (reasonKind == "pick-enemy")
            {
                return this.Selected.Cell;
            }

            Character enemy = this.World.Enemy("skirmish_bruiser");
            this.World.Place(this.Selected, new CellCoord(4, 4));
            this.World.Place(enemy, new CellCoord(6, 4));
            this.World.Grid.AddRock(new CellCoord(5, 4));
            this.World.Ready(this.Selected);
            return enemy.Cell;
        }

        public Character OtherReadyPartyMember()
        {
            IReadOnlyList<int> ready = this.Session.EncounterSnapshot().ReadyUids;
            for (int i = 0; i < ready.Count; i++)
            {
                if (ready[i] != this.Session.Selected)
                {
                    return this.World.Session.Characters[ready[i]];
                }
            }

            throw new AssertionException("Need another ready Party Character.");
        }

        public int SlotHoldingAbility(string abilityId)
        {
            IReadOnlyList<ActionBarShortcut> slots = this.Session.EncounterSnapshot().ActionBarSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Ability != null && slots[i].Ability.Id == abilityId)
                {
                    return i;
                }
            }

            Assert.Fail("No Action Slot holds " + abilityId);
            return -1;
        }

        public int SlotHoldingItem(IItemTemplate item)
        {
            IReadOnlyList<ActionBarShortcut> slots = this.Session.EncounterSnapshot().ActionBarSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Consumable != null && slots[i].Consumable.Id == item.Id)
                {
                    return i;
                }
            }

            Assert.Fail("No Action Slot holds " + item.Id);
            return -1;
        }

        public void MakeUnavailable(int ability, string shortage)
        {
            if (shortage == "cooldown")
            {
                this.Selected.Abilities[ability].SetRemainingCooldown(2);
                return;
            }

            if (shortage == "mana")
            {
                this.World.SetMana(this.Selected.Uid, 0);
                return;
            }

            this.World.SetActionPoints(this.Selected.Uid, 0);
        }

        public void ClearAbilityFromBar(IAbilityTemplate ability)
        {
            IReadOnlyList<ActionBarShortcut> slots = this.Party.ActionBarSlots(this.Selected.Template);
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Ability != null && slots[i].Ability.Id == ability.Id)
                {
                    this.Party.TryClearActionBarSlot(this.Selected.Template, i);
                }
            }
        }

        public void MakeBusy()
        {
            CellCoord destination = this.AdjacentFreeCell();
            this.Confirm(destination);
        }

        public void AcceptMove()
        {
            CellCoord destination = this.AdjacentFreeCell();
            this.Confirm(destination);
            this.Session.SettlePresentation();
        }

        public void SubmitBusy(string input)
        {
            if (input == "ability")
            {
                this.Session.Submit(CombatCommand.ChooseAbility(0));
                return;
            }

            if (input == "end-turn")
            {
                this.Session.Submit(CombatCommand.EndTurn());
                return;
            }

            this.Session.Submit(CombatCommand.Hover(this.AdjacentFreeCell()));
            this.Session.Submit(CombatCommand.Confirm());
        }

        public void SeedMark(string kind)
        {
            if (kind == "slot")
            {
                int defend = this.World.AbilityIndex(this.Selected, "defend");
                this.MakeUnavailable(defend, "ap");
                this.Session.Submit(CombatCommand.ChooseAbility(defend, this.SlotHoldingAbility("defend")));
                this.World.Ready(this.Selected);
                return;
            }

            if (kind == "bar")
            {
                this.Confirm(this.World.Enemy("skirmish_bruiser").Cell);
                return;
            }

            this.MarkOutOfReach();
        }

        public void KillAllEnemies()
        {
            IReadOnlyList<int> present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy")
                {
                    this.World.SetHealth(snapshot.Uid, 0);
                    this.Session.OnDefeated(snapshot.Uid);
                }
            }
        }

        public void KillAllParty()
        {
            for (int i = 0; i < this.Session.PartyMemberUids.Count; i++)
            {
                int uid = this.Session.PartyMemberUids[i];
                this.World.SetHealth(uid, 0);
                this.Session.OnDefeated(uid);
            }
        }

        private static VisualElement MakeRoot()
        {
            var root = new VisualElement { name = "hud-root" };
            var flashToast = new VisualElement { name = "flash-toast" };
            flashToast.Add(new Label { name = "flash-text" });
            root.Add(flashToast);
            root.Add(new VisualElement { name = "party" });
            root.Add(new VisualElement { name = "initiative" });
            root.Add(new VisualElement { name = "plates" });
            root.Add(new VisualElement { name = "log-lines" });
            var inspect = new VisualElement { name = "inspect" };
            inspect.Add(new Label { name = "inspect-name" });
            inspect.Add(new Label { name = "inspect-body" });
            root.Add(inspect);
            var actionBar = new VisualElement { name = "action-bar" };
            actionBar.Add(new VisualElement { name = "character-portrait-icon" });
            actionBar.Add(new Label { name = "character-name" });
            actionBar.Add(new Label { name = "character-initial" });
            var healthRow = new VisualElement { name = "character-health-row" };
            healthRow.Add(new VisualElement { name = "character-hp-fill" });
            healthRow.Add(new Label { name = "character-hp" });
            actionBar.Add(healthRow);
            var manaRow = new VisualElement { name = "character-mana-row" };
            manaRow.Add(new VisualElement { name = "character-mana-fill" });
            manaRow.Add(new Label { name = "character-mana" });
            actionBar.Add(manaRow);
            actionBar.Add(new Label { name = "character-ap-text" });
            actionBar.Add(new VisualElement { name = "character-ap" });
            actionBar.Add(new VisualElement { name = "abilities" });
            root.Add(actionBar);
            var tooltip = new VisualElement { name = "tooltip" };
            tooltip.Add(new Label { name = "tooltip-body" });
            root.Add(tooltip);
            var result = new VisualElement { name = "result" };
            result.Add(new Label { name = "result-title" });
            result.Add(new Label { name = "result-body" });
            result.Add(new Button { name = "collect-rewards" });
            root.Add(result);
            return root;
        }

        private sealed class SilentHost : ICombatHudChromeHost
        {
            public void NotifyUiClicked()
            {
            }

            public void Submit(CombatCommand command)
            {
            }

            public UnityEngine.Texture2D PortraitFor(int uid)
            {
                return null;
            }

            public UnityEngine.Sprite AbilitySprite(string templateId)
            {
                return null;
            }

            public Tactics.Runtime.Domain.Abilities.IAbilityTemplate AbilityTemplate(string templateId)
            {
                return null;
            }

            public UnityEngine.Sprite ItemSprite(IItemTemplate item)
            {
                return null;
            }

            public ICharacterTemplate ActionBarCharacter()
            {
                return null;
            }
        }
    }
}
