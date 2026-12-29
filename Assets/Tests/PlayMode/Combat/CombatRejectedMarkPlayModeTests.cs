using System.Collections;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Combat.Hud;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.PlayMode.Combat
{
    public class CombatRejectedMarkPlayModeTests
    {
        private CombatRejectedMarkPlayWorld world;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            this.world?.Dispose();
            this.world = null;
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator GivenRejectedCellConfirm_WhenFlashAppears_ThenCellMarkIsDrawnOnThatCellInTheSameFrame()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            CellCoord far = new CellCoord(15, 15);

            this.world.Confirm(far);
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.AreEqual("Out of reach (AP or move range)", this.world.Session.FlashText);
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(far, this.world.Grid.RejectedMark.MarkedCell);
            Assert.AreEqual(1, this.world.Grid.RejectedMark.DrawnMarkCount);
            Assert.IsNotNull(GameObject.Find(RejectedMarkView.BorderName));
            Assert.IsNotNull(GameObject.Find(RejectedMarkView.OctagonName));
        }

        [UnityTest]
        public IEnumerator GivenRejectedTelegraphOrEnemyTargetCell_WhenMarked_ThenUnderlyingFillIsUnchanged()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            Character enemy = this.world.Enemy("skirmish_bruiser");
            this.world.Select("rowan");
            int attack = this.world.AbilityIndex("attack");
            this.world.Session.Submit(CombatCommand.ChooseAbility(attack));
            this.world.Paint();
            Color before = this.world.CellColor(enemy.Cell);

            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.AreEqual(CombatRejectedMarkKind.Cell, this.world.Session.RejectedMark.Kind);
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(before, this.world.CellColor(this.world.Session.RejectedMark.Cell));
        }

        [UnityTest]
        public IEnumerator GivenRejectedSlotOrBar_WhenFlashAppears_ThenOverlayIsDrawnOnTheSameFrameAndContentsStayReadable()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Select("rowan");
            int defend = this.world.AbilityIndex("defend");
            int slot = this.world.SlotHoldingAbility("defend");
            this.world.SelectedCharacter().Abilities[defend].SetRemainingCooldown(2);

            this.world.Session.Submit(CombatCommand.ChooseAbility(defend, slot));
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.AreEqual(1, this.world.CountHudMarks());
            Assert.IsNotNull(this.world.SlotMark(slot));
            Assert.IsNotNull(this.world.SlotCost(slot));

            this.world.Confirm(this.world.Enemy("skirmish_bruiser").Cell);
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.AreEqual(CombatRejectedMarkKind.ActionBar, this.world.Session.RejectedMark.Kind);
            Assert.AreEqual(1, this.world.CountHudMarks());
            Assert.IsNotNull(this.world.Root.Q(RejectedActionBarMark.BarMarkName));
        }

        [UnityTest]
        public IEnumerator GivenARejectedConsumableUseFromTheActionBar_WhenTheFirstFrameIsDrawn_ThenOnlyTheUsedActionSlotShowsTheMarkAndTheFlashIsVisible()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Select("rowan");
            IItemTemplate potion = CatalogFind.Item(this.world.Catalog, "health_potion");
            int slot = this.world.SlotHoldingItem(potion);
            this.world.SelectedCharacter().SetActionPoints(0);

            this.world.Session.Submit(CombatCommand.UseItem(this.world.Session.Selected, potion, slot));
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.IsNotEmpty(this.world.Session.FlashText);
            Assert.AreEqual(slot, this.world.Session.RejectedMark.SlotIndex);
            Assert.AreEqual(1, this.world.CountHudMarks());
            Assert.IsNotNull(this.world.SlotMark(slot));
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenCameraMovesAndFramesAdvancePastFlash_ThenMarkStays()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            float expireAt = this.world.Session.FlashUntil;
            this.world.Camera.transform.position += new Vector3(1.5f, 0f, 0.5f);

            for (int i = 0; i < 8; i++)
            {
                this.world.Paint(expireAt + 0.5f + i);
                yield return null;
            }

            this.world.Paint(expireAt + 8f);
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(new CellCoord(15, 15), this.world.Grid.RejectedMark.MarkedCell);
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenTheFlashExpiresAndThePlayerHoversMovesTheCameraOrCancels_ThenTheMarkStays()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            CellCoord marked = new CellCoord(15, 15);
            this.world.Confirm(marked);
            this.world.Paint();
            float expireAt = this.world.Session.FlashUntil;

            this.world.Session.Submit(CombatCommand.Hover(new CellCoord(3, 6)));
            this.world.Camera.transform.position += Vector3.right;
            this.world.Session.Submit(CombatCommand.Cancel());
            this.world.Paint(expireAt + 0.2f);
            yield return null;
            this.world.Paint(expireAt + 0.2f);

            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(marked, this.world.Grid.RejectedMark.MarkedCell);
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenAcceptedActionHappens_ThenNoMarkIsDrawnOnItsFirstFrame()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);

            CellCoord destination = this.world.AdjacentFreeCell();
            this.world.Confirm(destination);
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.IsFalse(this.world.Session.RejectedMark.HasMark);
            Assert.IsFalse(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(0, this.world.CountHudMarks());
            this.world.Session.FinishWalk();
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenAnotherRejectionHappens_ThenOnlyOneMarkIsDrawn()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            yield return null;
            this.world.Paint();
            Assert.AreEqual(1, this.world.DrawnMarkCount());

            int defend = this.world.AbilityIndex("defend");
            int slot = this.world.SlotHoldingAbility("defend");
            this.world.SelectedCharacter().Abilities[defend].SetRemainingCooldown(2);
            this.world.Session.Submit(CombatCommand.ChooseAbility(defend, slot));
            this.world.Paint();
            yield return null;
            this.world.Paint();
            Assert.AreEqual(1, this.world.DrawnMarkCount());
            Assert.IsFalse(this.world.Grid.RejectedMark.IsVisible);

            this.world.Confirm(this.world.Enemy("skirmish_bruiser").Cell);
            this.world.Paint();
            yield return null;
            this.world.Paint();
            Assert.AreEqual(1, this.world.DrawnMarkCount());

            this.world.Confirm(new CellCoord(6, 7));
            this.world.Paint();
            yield return null;
            this.world.Paint();
            Assert.AreEqual(1, this.world.DrawnMarkCount());
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);
            Assert.IsNotNull(GameObject.Find(RejectedMarkView.OctagonName));
        }

        [UnityTest]
        public IEnumerator GivenOutOfReachMark_WhenRejectionRepeatsOnALaterFrame_ThenFlashUntilMovesForwardAndToastHidesAfterExpiry()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            float firstUntil = this.world.Session.FlashUntil;
            yield return null;
            this.world.Confirm(new CellCoord(15, 15));
            Assert.Greater(this.world.Session.FlashUntil, firstUntil);

            this.world.Paint(this.world.Session.FlashUntil - 0.1f);
            Assert.IsTrue(this.world.Root.Q("flash-toast").ClassListContains("visible"));
            this.world.Paint(this.world.Session.FlashUntil + 2f);
            Assert.IsFalse(this.world.Root.Q("flash-toast").ClassListContains("visible"));
            Assert.IsTrue(this.world.Session.RejectedMark.HasMark);
        }

        [UnityTest]
        public IEnumerator GivenDrawnCellMark_WhenASecondRejectedMarkObjectExists_ThenDrawnMarkCountDetectsTheDuplicate()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            yield return null;
            this.world.Paint();
            Assert.AreEqual(1, RejectedMarkView.CountDrawnMarks());

            var duplicate = new GameObject(RejectedMarkView.RootName);
            Assert.AreEqual(2, RejectedMarkView.CountDrawnMarks());
            Object.DestroyImmediate(duplicate);
            Assert.AreEqual(1, RejectedMarkView.CountDrawnMarks());
        }

        [UnityTest]
        public IEnumerator GivenDrawnCellMark_WhenPresentationObjectsAreDestroyedImmediately_ThenNoRejectedMarkRemains()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            Assert.AreEqual(1, RejectedMarkView.CountDrawnMarks());

            this.world.TearDownPresentation();
            yield return null;

            Assert.AreEqual(0, RejectedMarkView.CountDrawnMarks());
            Assert.IsNull(GameObject.Find(RejectedMarkView.RootName));
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenEncounterEndsAndPresentationStays_ThenNoMarkIsDrawn()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            this.world.KillAllEnemies();
            this.world.Session.CheckEnd();
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.IsTrue(this.world.Session.isOver);
            Assert.IsFalse(this.world.Session.RejectedMark.HasMark);
            Assert.IsFalse(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(0, this.world.CountHudMarks());
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenEncounterEndsInDefeatAndPresentationStays_ThenNoMarkIsDrawn()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            this.world.KillAllParty();
            this.world.Session.CheckEnd();
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.IsTrue(this.world.Session.isOver);
            Assert.AreEqual("Defeat", this.world.Session.Outcome().Title);
            Assert.IsFalse(this.world.Session.RejectedMark.HasMark);
            Assert.IsFalse(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(0, this.world.CountHudMarks());
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenCombatPresentationTearsDown_ThenNoMarkRemains()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);

            this.world.TearDownPresentation();
            yield return null;

            Assert.IsNull(GameObject.Find(RejectedMarkView.RootName));
            Assert.IsNull(GameObject.Find("Grid"));
        }

        [UnityTest]
        public IEnumerator GivenAMoveRejectedForABlockedCellRootedCharacterOrFullMoveRange_WhenTheFirstFrameAfterConfirmIsDrawn_ThenTheHoveredCellMarkAndTheFlashAreBothVisible()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            CellCoord rock = new CellCoord(6, 7);

            this.world.Confirm(rock);
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.AreEqual("That Cell is blocked", this.world.Session.FlashText);
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(rock, this.world.Grid.RejectedMark.MarkedCell);
        }

        [UnityTest]
        public IEnumerator GivenAPendingAbilityWithARejectedTarget_WhenTheFirstFrameAfterConfirmIsDrawn_ThenTheHoveredCellMarkAndTheFlashAreBothVisible()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Select("rowan");
            int attack = this.world.AbilityIndex("attack");
            this.world.Session.Submit(CombatCommand.ChooseAbility(attack));
            CellCoord far = new CellCoord(15, 15);

            this.world.Confirm(far);
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.IsNotEmpty(this.world.Session.FlashText);
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(far, this.world.Grid.RejectedMark.MarkedCell);
        }

        [UnityTest]
        public IEnumerator GivenABusyRejectionOrAnUnavailablePartyStripCharacter_WhenTheFirstFrameIsDrawn_ThenTheFlashAndOneCombatLogEntryAreVisibleAndNoRejectedMarkIsAdded()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            CellCoord destination = this.world.AdjacentFreeCell();
            this.world.Confirm(destination);
            int logs = this.world.Session.LogLines.Count;

            this.world.Session.Submit(CombatCommand.Confirm());
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.AreEqual(CombatSession.WaitForCurrentAction, this.world.Session.FlashText);
            Assert.AreEqual(logs + 1, this.world.Session.LogLines.Count);
            Assert.IsFalse(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(0, this.world.CountHudMarks());
            this.world.Session.FinishWalk();
        }

        [UnityTest]
        public IEnumerator GivenVisibleSlotMark_WhenActionBarTilesAreRebuilt_ThenOverlayStaysOnTheMarkedSlot()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Select("rowan");
            int defend = this.world.AbilityIndex("defend");
            int slot = this.world.SlotHoldingAbility("defend");
            this.world.SelectedCharacter().Abilities[defend].SetRemainingCooldown(2);
            this.world.Session.Submit(CombatCommand.ChooseAbility(defend, slot));
            this.world.Paint();
            yield return null;

            this.world.Chrome.InvalidateActionBar();
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.AreEqual(1, this.world.CountHudMarks());
            Assert.IsNotNull(this.world.SlotMark(slot));
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenPlayerClicksMarkedCellOrSlot_ThenInputReachesTheGame()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            CellCoord marked = new CellCoord(15, 15);
            this.world.Confirm(marked);
            this.world.Paint();
            yield return null;

            Assert.AreEqual(PickingMode.Ignore, this.world.SlotMarkOrBarPicking());
            this.world.Session.Submit(CombatCommand.Hover(marked));
            Assert.AreEqual(marked, this.world.Session.Hover);
            this.world.Confirm(marked);
            Assert.AreEqual(marked, this.world.Session.RejectedMark.Cell);

            this.world.Select("rowan");
            int defend = this.world.AbilityIndex("defend");
            int slot = this.world.SlotHoldingAbility("defend");
            this.world.SelectedCharacter().Abilities[defend].SetRemainingCooldown(2);
            this.world.Session.Submit(CombatCommand.ChooseAbility(defend, slot));
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.IsNotNull(this.world.SlotMark(slot));
            Assert.AreEqual(PickingMode.Ignore, this.world.SlotMark(slot).pickingMode);
        }

        [UnityTest]
        public IEnumerator GivenRejection_WhenItIsMarked_ThenBusyStateAndSettleTimingAreUnchanged()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            yield return null;

            Assert.IsFalse(this.world.Session.IsBusy);

            CellCoord destination = this.world.AdjacentFreeCell();
            this.world.Confirm(destination);
            Assert.IsTrue(this.world.Session.IsBusy);
            this.world.Session.FinishWalk();
            Assert.IsFalse(this.world.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenVisibleRejectedMark_WhenCombatIsPausedAndResumed_ThenMarkStays()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();

            Time.timeScale = 0f;
            this.world.Paint();
            yield return null;
            this.world.Paint();
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);

            Time.timeScale = 1f;
            this.world.Paint();
            yield return null;
            Assert.IsTrue(this.world.Grid.RejectedMark.IsVisible);
        }

        [UnityTest]
        public IEnumerator GivenNextCombatEncounter_WhenItStarts_ThenNoMarkFromPreviousEncounterIsShown()
        {
            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Confirm(new CellCoord(15, 15));
            this.world.Paint();
            this.world.TearDownPresentation();
            yield return null;

            this.world = CombatRejectedMarkPlayWorld.Open();
            yield return this.world.WaitUntilReady();
            this.world.Paint();
            yield return null;
            this.world.Paint();

            Assert.IsFalse(this.world.Session.RejectedMark.HasMark);
            Assert.IsFalse(this.world.Grid.RejectedMark.IsVisible);
            Assert.AreEqual(0, this.world.CountHudMarks());
            Assert.AreEqual(0, RejectedMarkView.CountDrawnMarks());
        }
    }

    internal sealed class CombatRejectedMarkPlayWorld
    {
        public CombatSession Session { get; private set; }
        public GameCatalog Catalog { get; private set; }
        public GridView Grid { get; private set; }
        public CombatHudChrome Chrome { get; private set; }
        public VisualElement Root { get; private set; }
        public Camera Camera { get; private set; }

        private GameObject hostObject;
        private GameObject cameraObject;
        private GameObject panelObject;
        private PanelSettings panelSettings;
        private CombatFeedbackVisuals visuals;

        public static CombatRejectedMarkPlayWorld Open()
        {
            var world = new CombatRejectedMarkPlayWorld();
            world.Build();
            return world;
        }

        public IEnumerator WaitUntilReady()
        {
            float timeout = Time.realtimeSinceStartup + 5f;
            while ((!this.Session.isReady || this.Session.Selected <= 0) && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.IsTrue(this.Session.isReady);
            Assert.Greater(this.Session.Selected, 0);
            this.Select("rowan");
        }

        public void Confirm(CellCoord cell)
        {
            this.Session.Submit(CombatCommand.Hover(cell));
            this.Session.Submit(CombatCommand.Confirm());
        }

        public void Paint()
        {
            this.Paint(Time.time);
        }

        public void Paint(float now)
        {
            this.Grid.Paint(this.Session.Board());
            this.Grid.RefreshRejectedMark(this.Session.EncounterSnapshot(), this.Camera);
            this.Chrome.Refresh(this.Session.EncounterSnapshot(), now, false, false);
        }

        public void Select(string templateId)
        {
            CharacterSnapshot snapshot = this.Find(templateId, "party");
            this.Session.Submit(CombatCommand.Select(snapshot.Uid));
        }

        public Character SelectedCharacter()
        {
            return this.Character(this.Session.Selected);
        }

        public Character Enemy(string templateId)
        {
            return this.Character(this.Find(templateId, "enemy").Uid);
        }

        public int AbilityIndex(string abilityId)
        {
            CharacterSnapshot snapshot = this.Session.Snapshot(this.Session.Selected);
            for (int i = 0; i < snapshot.Abilities.Count; i++)
            {
                if (snapshot.Abilities[i].TemplateId == abilityId)
                {
                    return i;
                }
            }

            return -1;
        }

        public int SlotHoldingAbility(string abilityId)
        {
            var slots = this.Session.EncounterSnapshot().ActionBarSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Ability != null && slots[i].Ability.Id == abilityId)
                {
                    return i;
                }
            }

            Assert.Fail("Missing ability slot " + abilityId);
            return -1;
        }

        public int SlotHoldingItem(IItemTemplate item)
        {
            var slots = this.Session.EncounterSnapshot().ActionBarSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Consumable != null && slots[i].Consumable.Id == item.Id)
                {
                    return i;
                }
            }

            Assert.Fail("Missing item slot " + item.Id);
            return -1;
        }

        public CellCoord AdjacentFreeCell()
        {
            CellCoord origin = this.SelectedCharacter().Cell;
            CellCoord[] candidates =
            {
                new CellCoord(origin.x + 1, origin.z),
                new CellCoord(origin.x, origin.z + 1),
                new CellCoord(origin.x - 1, origin.z),
                new CellCoord(origin.x, origin.z - 1)
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (this.Session.InBounds(candidates[i]) && this.Session.Occupant(candidates[i]) == 0)
                {
                    return candidates[i];
                }
            }

            return candidates[0];
        }

        public Color CellColor(CellCoord cell)
        {
            GameObject tile = GameObject.Find($"Cell {cell.x},{cell.z}");
            Assert.IsNotNull(tile);
            return tile.GetComponent<Renderer>().material.color;
        }

        public int DrawnMarkCount()
        {
            return RejectedMarkView.CountDrawnMarks() + this.CountHudMarks();
        }

        public int CountHudMarks()
        {
            return new RejectedActionBarMark(this.visuals).CountVisible(this.Root);
        }

        public VisualElement SlotMark(int slot)
        {
            VisualElement abilities = this.Root.Q("abilities");
            return abilities != null && slot < abilities.childCount ? abilities[slot].Q(RejectedActionBarMark.SlotMarkName) : null;
        }

        public Label SlotCost(int slot)
        {
            VisualElement abilities = this.Root.Q("abilities");
            return abilities != null && slot < abilities.childCount ? abilities[slot].Q<Label>("ability-cost") : null;
        }

        public PickingMode SlotMarkOrBarPicking()
        {
            VisualElement slotMark = this.Root.Q(RejectedActionBarMark.SlotMarkName);
            if (slotMark != null)
            {
                return slotMark.pickingMode;
            }

            GameObject mark = GameObject.Find(RejectedMarkView.RootName);
            Assert.IsNotNull(mark);
            Assert.IsNull(mark.GetComponent<Collider>());
            return PickingMode.Ignore;
        }

        public void KillAllParty()
        {
            for (int i = 0; i < this.Session.PartyMemberUids.Count; i++)
            {
                int uid = this.Session.PartyMemberUids[i];
                this.Character(uid).SetHealth(0);
                this.Session.OnDefeated(uid);
            }
        }

        public void KillAllEnemies()
        {
            var present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy")
                {
                    this.Character(snapshot.Uid).SetHealth(0);
                    this.Session.OnDefeated(snapshot.Uid);
                }
            }
        }

        public void TearDownPresentation()
        {
            this.Grid?.Clear();
            this.Grid = null;
            if (this.panelObject != null)
            {
                Object.Destroy(this.panelObject);
                this.panelObject = null;
            }
        }

        public void Dispose()
        {
            this.TearDownPresentation();
            if (this.hostObject != null)
            {
                Object.Destroy(this.hostObject);
            }

            if (this.cameraObject != null)
            {
                Object.Destroy(this.cameraObject);
            }
        }

        private void Build()
        {
            this.Catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(this.Catalog);
            IItemTemplate potion = CatalogFind.Item(this.Catalog, "health_potion");
            party.TryAddItem(potion);
            party.TryPlaceActionBarItem(CatalogFind.Character(this.Catalog, "rowan"), potion, -1);
            this.Session = new CombatSession(
                CatalogFind.Encounter(this.Catalog, "ridge_watch"),
                new CombatRules(),
                0f,
                this.Catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                party);
            this.Session.Build();
            this.Session.StartTurns();
            this.SkipToPartyPhase();

            this.hostObject = new GameObject("tac93-play-host");
            this.hostObject.AddComponent<Tac93PlayModeHost>();

            this.cameraObject = new GameObject("tac93-camera");
            this.Camera = this.cameraObject.AddComponent<Camera>();
            this.Camera.orthographic = true;
            this.Camera.orthographicSize = 8f;
            this.cameraObject.transform.position = new Vector3(8f, 12f, -8f);
            this.cameraObject.transform.LookAt(new Vector3(8f, 0f, 8f));

            this.visuals = AssetDatabase.LoadAssetAtPath<CombatFeedbackVisuals>("Assets/Runtime/Content/Combat/CombatFeedbackVisuals.asset");
            GameObject cellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Combat/Cell.prefab");
            GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Combat/Rock.prefab");
            this.Grid = new GridView(cellPrefab, rockPrefab, this.visuals);
            this.Grid.Build(this.Session);

            this.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Runtime/Presentation/Shell/PanelSettings.asset");
            VisualTreeAsset hudAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Runtime/Presentation/Shell/CombatHud.uxml");
            this.panelObject = new GameObject("tac93-hud");
            UIDocument document = this.panelObject.AddComponent<UIDocument>();
            document.panelSettings = this.panelSettings;
            this.Root = hudAsset.CloneTree();
            document.rootVisualElement.Add(this.Root);
            this.Chrome = new CombatHudChrome();
            this.Chrome.Bind(this.Root, new HudInteractionHost(this.Root), new PlayChromeHost(this.Session), null, this.visuals);
        }

        private CharacterSnapshot Find(string templateId, string side)
        {
            var present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == side && snapshot.TemplateId == templateId)
                {
                    return snapshot;
                }
            }

            Assert.Fail("Missing " + side + " " + templateId);
            return null;
        }

        private Character Character(int uid)
        {
            return this.Session.Characters[uid];
        }

        private void SkipToPartyPhase()
        {
            int guard = 0;
            while (!this.Session.isOver && this.Session.CurrentSide != "party" && guard < 16)
            {
                this.Session.AdvanceToNextGroup();
                guard++;
            }
        }
    }

    internal sealed class PlayChromeHost : ICombatHudChromeHost
    {
        private readonly CombatSession session;

        public PlayChromeHost(CombatSession session)
        {
            this.session = session;
        }

        public void NotifyUiClicked()
        {
        }

        public void Submit(CombatCommand command)
        {
            this.session.Submit(command);
        }

        public Texture2D PortraitFor(int uid)
        {
            return null;
        }

        public Sprite AbilitySprite(string templateId)
        {
            return null;
        }

        public Tactics.Runtime.Domain.Abilities.IAbilityTemplate AbilityTemplate(string templateId)
        {
            return null;
        }

        public Sprite ItemSprite(IItemTemplate item)
        {
            return null;
        }

        public ICharacterTemplate ActionBarCharacter()
        {
            return null;
        }
    }
}
