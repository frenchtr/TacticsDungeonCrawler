using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Tactics.Tests.PlayMode.Combat
{
    public class CombatResolveSettlePlayModeTests
    {
        private CombatResolvePlayModeFixture fixture;
        private Character actingMage;
        private Character hitTarget;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            this.fixture?.TearDown();
            this.fixture = null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator GivenLivingCharacterHit_WhenOldResolveBeatElapses_ThenEncounterStaysBusyUntilPunchFinishes()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            CharacterView view = this.fixture.CharacterViewFor(target.Uid);
            Vector3 baseScale = Vector3.one * target.BodyScale;

            yield return this.fixture.Advance(0.16f);

            Assert.IsTrue(view.IsHitOrKillMotionPlaying);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            Assert.IsTrue(this.fixture.Session.IsPlayerLocked);
            this.AssertPlayerCommandsRejected(mage);

            yield return this.fixture.AdvanceUntilIdle();

            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.AreEqual(baseScale.x, view.transform.localScale.x, 0.001f);
            Assert.IsTrue(this.fixture.Session.CanAct(mage.Uid));
        }

        [UnityTest]
        public IEnumerator GivenKillableCharacter_WhenOldResolveBeatElapses_ThenEncounterStaysBusyUntilDeathViewHides()
        {
            yield return this.OpenKill();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            CharacterView view = this.fixture.CharacterViewFor(target.Uid);

            yield return this.fixture.Advance(0.16f);
            Assert.IsFalse(target.IsAlive);
            Assert.IsTrue(view.gameObject.activeSelf);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            this.AssertPlayerCommandsRejected(mage);

            yield return this.fixture.Advance(0.14f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            Assert.IsTrue(view.gameObject.activeSelf);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(view.gameObject.activeSelf);
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenLivingCharacterHit_WhenPunchIsStillPlaying_ThenEncounterStaysBusy()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            CharacterView view = this.fixture.CharacterViewFor(target.Uid);
            Vector3 original = view.transform.localScale;
            Assert.Less(target.Health, target.MaxHealth);
            Assert.IsTrue(this.fixture.Session.IsBusy);

            yield return this.fixture.Advance(0.10f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            Assert.IsTrue(view.IsHitOrKillMotionPlaying);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(original.x, view.transform.localScale.x, 0.05f);
            Assert.IsTrue(this.fixture.Session.CanAct(mage.Uid));
        }

        [UnityTest]
        public IEnumerator GivenLivingCharacterHit_WhenBodyScaleIsNotOne_ThenPunchRestoresAuthoredScale()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            Character bruiser = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(mage, new CellCoord(2, 4));
            this.fixture.Place(bruiser, new CellCoord(5, 4));
            bruiser.SetHealth(bruiser.MaxHealth);
            CharacterView view = this.fixture.CharacterViewFor(bruiser.Uid);
            Assert.AreNotEqual(1f, bruiser.BodyScale);
            this.fixture.UseAbility(mage, "s3_fireball", bruiser.Cell);

            yield return this.fixture.AdvanceUntilIdle();

            Assert.AreEqual(bruiser.BodyScale, view.transform.localScale.x, 0.001f);
        }

        [UnityTest]
        public IEnumerator GivenCharacterLeftWithOneHealth_WhenAbilityHits_ThenPunchPlaysWithoutDeathShrink()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            Character target = this.fixture.Enemies("skirmish_skirmisher")[0];
            this.fixture.Place(mage, new CellCoord(2, 4));
            this.fixture.Place(target, new CellCoord(5, 4));
            int dealt = ExpectedFireballDamage(mage, target);
            target.SetHealth(dealt + 1);
            CharacterView view = this.fixture.CharacterViewFor(target.Uid);

            this.fixture.UseAbility(mage, "s3_fireball", target.Cell);
            Assert.AreEqual(1, target.Health);
            Assert.IsTrue(target.IsAlive);

            yield return this.fixture.Advance(0.10f);
            Assert.IsTrue(view.IsHitOrKillMotionPlaying);
            Assert.IsTrue(view.gameObject.activeSelf);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsTrue(view.gameObject.activeSelf);
            Assert.AreEqual(target.BodyScale, view.transform.localScale.x, 0.001f);
        }

        [UnityTest]
        public IEnumerator GivenEmptyAreaTarget_WhenAbilityMisses_ThenEncounterSettlesAfterShortBeat()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            this.fixture.Place(mage, new CellCoord(2, 4));
            this.fixture.Place(this.fixture.Enemy("skirmish_bruiser"), new CellCoord(12, 12));
            this.fixture.Place(this.fixture.Enemies("skirmish_skirmisher")[0], new CellCoord(12, 11));
            this.fixture.Place(this.fixture.Enemies("skirmish_skirmisher")[1], new CellCoord(12, 13));
            AbilityResult result = this.fixture.UseAbility(mage, "s3_fireball", new CellCoord(5, 4));
            Assert.AreEqual(0, result.hits.Count);
            Assert.IsTrue(this.fixture.Session.IsBusy);

            yield return this.fixture.Advance(0.14f);
            Assert.IsTrue(this.fixture.Session.IsBusy);

            yield return this.fixture.Advance(0.02f);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenDefend_WhenAbilityResolves_ThenEncounterSettlesAfterShortBeat()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.SelectActing("alden");
            CharacterView view = this.fixture.CharacterViewFor(mage.Uid);
            this.fixture.UseAbility(mage, "defend", mage.Cell);
            Assert.IsFalse(view.IsHitOrKillMotionPlaying);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenHealingLight_WhenAbilityResolves_ThenEncounterSettlesAfterShortBeat()
        {
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
            Character sera = this.fixture.SelectActing("sera");
            Character rowan = this.fixture.PartyMember("rowan");
            rowan.SetHealth(rowan.MaxHealth - 4);
            this.fixture.Place(sera, new CellCoord(2, 8));
            this.fixture.Place(rowan, new CellCoord(2, 6));
            this.fixture.UseAbility(sera, "s3_healing_light", rowan.Cell);
            Assert.IsFalse(this.fixture.CharacterViewFor(rowan.Uid).IsHitOrKillMotionPlaying);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenFinishedShrinkScale_WhenDeathViewHasNotHidden_ThenEncounterStaysBusy()
        {
            yield return this.OpenKill();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            CharacterView view = this.fixture.CharacterViewFor(target.Uid);

            yield return this.fixture.Advance(0.36f);
            Assert.IsTrue(view.gameObject.activeSelf);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            this.AssertPlayerCommandsRejected(mage);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(view.gameObject.activeSelf);
            Assert.IsFalse(this.fixture.Session.IsBusy);
            this.fixture.Fight.Tick();
            Assert.IsFalse(view.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator GivenHitOrDeathMotion_WhenViewsSyncRepeatedly_ThenMotionFinishesOnce()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            CharacterView view = this.fixture.CharacterViewFor(target.Uid);
            for (int i = 0; i < 5; i++)
            {
                this.fixture.Fight.Tick();
                view.SyncFromState();
            }

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.IsTrue(view.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator GivenLastEnemy_WhenKilled_ThenVictoryWaitsForDeathMotion()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            Character bruiser = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(mage, new CellCoord(2, 4));
            this.fixture.Place(bruiser, new CellCoord(5, 4));
            this.DefeatOtherEnemies(bruiser.Uid);
            bruiser.SetHealth(1);
            this.fixture.UseAbility(mage, "s3_fireball", bruiser.Cell);

            yield return this.fixture.Advance(0.20f);
            Assert.IsFalse(this.fixture.Session.isOver);
            Assert.IsTrue(this.fixture.Session.IsBusy);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsTrue(this.fixture.Session.isOver);
            Assert.IsTrue(this.fixture.Session.Outcome().IsVictory);
        }

        [UnityTest]
        public IEnumerator GivenPartyCharacter_WhenEnemyAbilityKillsIt_ThenEncounterWaitsForItsDeathMotion()
        {
            yield return this.OpenReadyMage();
            yield return this.BeginEnemyTurnNearParty();
            Character enemy = this.fixture.Session.Characters[this.fixture.Session.ActingUid];
            Character victim = this.fixture.PartyMember("rowan");
            Character survivor = this.fixture.PartyMember("sera");
            Assert.IsTrue(survivor.IsAlive);
            victim.SetHealth(1);
            this.fixture.Place(enemy, new CellCoord(6, 6));
            this.fixture.Place(victim, new CellCoord(7, 6));
            this.fixture.Ready(enemy);
            int attack = this.fixture.AbilityIndex(enemy, "attack");
            AbilityResult result = this.fixture.Session.TryAbility(enemy.Uid, attack, victim.Cell);
            Assert.IsTrue(result.isOk, result.fail);
            CharacterView view = this.fixture.CharacterViewFor(victim.Uid);

            yield return this.fixture.Advance(0.16f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            Assert.IsTrue(view.gameObject.activeSelf);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(view.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator GivenAreaAbilityHitsSeveralCharacters_WhenAnyPunchIsStillPlaying_ThenEncounterStaysBusy()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            this.fixture.Place(mage, new CellCoord(6, 8));
            List<Character> enemies = this.PlaceThreeEnemiesAround(new CellCoord(8, 8));
            this.fixture.UseAbility(mage, "s3_fireball", new CellCoord(8, 8));

            yield return this.fixture.Advance(0.16f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            bool anyPunch = false;
            for (int i = 0; i < enemies.Count; i++)
            {
                anyPunch |= this.fixture.CharacterViewFor(enemies[i].Uid).IsHitOrKillMotionPlaying;
            }

            Assert.IsTrue(anyPunch);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenMixedAreaAbility_WhenPunchesAndShrinksOverlap_ThenEncounterWaitsForEveryMotion()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            this.fixture.Place(mage, new CellCoord(6, 8));
            List<Character> enemies = this.PlaceThreeEnemiesAround(new CellCoord(8, 8));
            enemies[0].SetHealth(1);
            enemies[1].SetHealth(enemies[1].MaxHealth);
            this.fixture.UseAbility(mage, "s3_fireball", new CellCoord(8, 8));

            yield return this.fixture.Advance(0.16f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.CharacterViewFor(enemies[0].Uid).gameObject.activeSelf);
            Assert.IsTrue(this.fixture.CharacterViewFor(enemies[1].Uid).gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator GivenSeveralActiveMotions_WhenMotionsFinishInEitherOrder_ThenOnlyLastCompletionSettles()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            this.fixture.Place(mage, new CellCoord(6, 8));
            List<Character> enemies = this.PlaceThreeEnemiesAround(new CellCoord(8, 8));
            FakeCombatPresentationClock first = this.fixture.HoldView(enemies[0].Uid);
            FakeCombatPresentationClock second = this.fixture.HoldView(enemies[1].Uid);
            FakeCombatPresentationClock third = this.fixture.HoldView(enemies[2].Uid);
            this.fixture.UseAbility(mage, "s3_fireball", new CellCoord(8, 8));
            yield return this.fixture.Advance(0.25f);
            Assert.IsTrue(this.fixture.Session.IsBusy);

            first.Release();
            yield return this.fixture.Advance(0.25f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            second.Release();
            yield return this.fixture.Advance(0.25f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            third.Release();
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenRetaliationHealthDrop_WhenAttackerPunchIsStillPlaying_ThenEncounterStaysBusy()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            Character bruiser = this.fixture.Enemy("skirmish_bruiser");
            this.EquipRetaliation(bruiser);
            bruiser.SetHealth(bruiser.MaxHealth);
            this.fixture.Place(mage, new CellCoord(4, 4));
            this.fixture.Place(bruiser, new CellCoord(5, 4));
            mage.SetHealth(mage.MaxHealth);
            FakeCombatPresentationClock attackerClock = this.fixture.HoldView(mage.Uid);
            AbilityResult result = this.fixture.UseAbility(mage, "s3_fireball", bruiser.Cell);
            Assert.IsFalse(result.hits.Contains(mage.Uid));
            this.fixture.Fight.Tick();

            yield return this.fixture.Advance(0.25f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            attackerClock.Release();
            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(mage.BodyScale, this.fixture.CharacterViewFor(mage.Uid).transform.localScale.x, 0.001f);
        }

        [UnityTest]
        public IEnumerator GivenLethalRetaliation_WhenAttackerIsKilled_ThenEncounterWaitsForAttackerDeathMotion()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            Character bruiser = this.fixture.Enemy("skirmish_bruiser");
            this.EquipRetaliation(bruiser);
            this.fixture.Place(mage, new CellCoord(4, 4));
            this.fixture.Place(bruiser, new CellCoord(5, 4));
            mage.SetHealth(1);
            this.fixture.UseAbility(mage, "attack", bruiser.Cell);
            this.fixture.Fight.Tick();
            CharacterView view = this.fixture.CharacterViewFor(mage.Uid);

            yield return this.fixture.Advance(0.16f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(view.gameObject.activeSelf);
            Assert.IsTrue(this.fixture.PartyMember("sera").IsAlive);
        }

        [UnityTest]
        public IEnumerator GivenAbilityWithoutAvailableTargetView_WhenResolveRuns_ThenEncounterSettlesWithoutHanging()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            Character target = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(mage, new CellCoord(2, 4));
            this.fixture.Place(target, new CellCoord(5, 4));
            target.SetHealth(target.MaxHealth);
            this.fixture.DestroyView(target.Uid);
            yield return null;
            this.fixture.UseAbility(mage, "s3_fireball", target.Cell);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.IsTrue(this.fixture.Session.CanAct(mage.Uid) || this.fixture.Session.isOver);
        }

        [UnityTest]
        public IEnumerator GivenHitMotionFinished_WhenFloatingNumbersRemain_ThenEncounterStillSettles()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.IsTrue(this.fixture.Session.CanAct(mage.Uid));
            Assert.IsNotNull(GameObject.Find("FloatText"));
        }

        [UnityTest]
        public IEnumerator GivenTeleportAbility_WhenAbilityResolves_ThenCharacterSnapsAndSettlesAfterShortBeat()
        {
            yield return this.OpenReadyMage();
            Character alden = this.fixture.SelectActing("alden");
            this.fixture.Place(alden, new CellCoord(3, 9));
            CellCoord destination = new CellCoord(4, 9);
            AbilityResult result = this.fixture.UseAbility(alden, "blink", destination);
            Assert.IsTrue(result.hasTeleported);
            CharacterView view = this.fixture.CharacterViewFor(alden.Uid);
            Assert.AreEqual(GridWorld.ToWorld(destination), view.transform.position);
            Assert.IsFalse(view.IsHitOrKillMotionPlaying);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(GridWorld.ToWorld(destination), view.transform.position);
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenWalkingCharacter_WhenWalkSettlesAndAbilityFollows_ThenEachActionWaitsForItsOwnMotion()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            this.fixture.Ready(mage);
            CellCoord destination = this.fixture.FirstReachableCell(mage.Uid);
            MoveResult moved = this.fixture.Session.TryMove(mage.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            CombatCommandResult blocked = this.fixture.Session.Submit(CombatCommand.EndTurn());
            Assert.IsFalse(blocked.IsOk);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);

            Character bruiser = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(mage, new CellCoord(2, 4));
            this.fixture.Place(bruiser, new CellCoord(5, 4));
            this.fixture.Ready(mage);
            this.fixture.Session.Select(mage.Uid);
            this.fixture.UseAbility(mage, "s3_fireball", bruiser.Cell);
            yield return this.fixture.Advance(0.16f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.AdvanceUntilIdle();
        }

        [UnityTest]
        public IEnumerator GivenBusyHitOrDeathMotion_WhenPlayerSubmitsAction_ThenCommandIsRejectedWithoutStateChange()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            int ap = mage.Ap;
            int mana = mage.Mana;
            int health = target.Health;
            CellCoord cell = mage.Cell;
            int selected = this.fixture.Session.Selected;
            int pending = this.fixture.Session.Pending;
            string side = this.fixture.Session.CurrentSide;
            CellCoord reachable = this.fixture.FirstReachableCell(mage.Uid);

            CombatCommandResult hover = this.fixture.Session.Submit(CombatCommand.Hover(reachable));
            CombatCommandResult confirm = this.fixture.Session.Submit(CombatCommand.Confirm());
            CombatCommandResult confirmAgain = this.fixture.Session.Submit(CombatCommand.Confirm());
            CombatCommandResult endTurn = this.fixture.Session.Submit(CombatCommand.EndTurn());
            CombatCommandResult choose = this.fixture.Session.Submit(CombatCommand.ChooseAbility(this.fixture.AbilityIndex(mage, "s3_fireball")));
            CombatCommandResult defend = this.fixture.Session.Submit(CombatCommand.ChooseAbility(this.fixture.AbilityIndex(mage, "defend")));

            Assert.IsTrue(hover.IsOk);
            Assert.IsFalse(confirm.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, confirm.Reason);
            Assert.IsFalse(confirmAgain.IsOk);
            Assert.IsFalse(endTurn.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, endTurn.Reason);
            Assert.IsFalse(choose.IsOk);
            Assert.IsFalse(defend.IsOk);
            Assert.AreEqual(ap, mage.Ap);
            Assert.AreEqual(mana, mage.Mana);
            Assert.AreEqual(health, target.Health);
            Assert.AreEqual(cell, mage.Cell);
            Assert.AreEqual(selected, this.fixture.Session.Selected);
            Assert.AreEqual(pending, this.fixture.Session.Pending);
            Assert.AreEqual(side, this.fixture.Session.CurrentSide);

            yield return this.fixture.AdvanceUntilIdle();
            yield return this.OpenKill();
            mage = this.actingMage;
            target = this.hitTarget;
            CombatCommandResult killConfirm = this.fixture.Session.Submit(CombatCommand.Confirm());
            CombatCommandResult killEnd = this.fixture.Session.Submit(CombatCommand.EndTurn());
            Assert.IsFalse(killConfirm.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, killConfirm.Reason);
            Assert.IsFalse(killEnd.IsOk);
        }

        [UnityTest]
        public IEnumerator GivenBusyHitOrDeathMotion_WhenKeyboardOrGridInputOccurs_ThenNoActionStarts()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            int pending = this.fixture.Session.Pending;
            int selected = this.fixture.Session.Selected;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit1));
                InputSystem.Update();
                this.fixture.Fight.Tick();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.Update();
                this.fixture.Fight.Tick();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                InputSystem.Update();
                this.fixture.Fight.Tick();
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }

            Assert.AreEqual(pending, this.fixture.Session.Pending);
            Assert.AreEqual(selected, this.fixture.Session.Selected);
            Assert.IsTrue(this.fixture.Session.CanAct(mage.Uid));
            Assert.IsTrue(target.IsAlive);
        }

        [UnityTest]
        public IEnumerator GivenSettledHitAbility_WhenPlayerConfirmsLegalMoveOrAbility_ThenActionSucceeds()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            yield return this.fixture.AdvanceUntilIdle();
            this.fixture.Ready(mage);
            this.fixture.Session.Select(mage.Uid);
            CellCoord destination = this.fixture.FirstReachableCell(mage.Uid);
            CombatCommandResult moved = this.fixture.SubmitConfirmHover(destination);
            Assert.IsTrue(moved.IsOk, moved.Reason);
            yield return this.fixture.AdvanceUntilIdle();
            this.fixture.Ready(mage);
            this.fixture.Session.Select(mage.Uid);
            CombatCommandResult ended = this.fixture.Session.Submit(CombatCommand.EndTurn());
            Assert.IsTrue(ended.IsOk, ended.Reason);
        }

        [UnityTest]
        public IEnumerator GivenFinishedHitOrDeathMotion_WhenResolveSettles_ThenTurnContinuesOnce()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            int health = target.Health;
            int ap = mage.Ap;
            yield return this.fixture.Advance(0.10f);
            Assert.AreEqual(mage.Uid, this.fixture.Session.Selected);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(mage.Uid, this.fixture.Session.Selected);
            yield return this.fixture.Advance(0.20f);
            Assert.AreEqual(health, target.Health);
            Assert.AreEqual(ap, mage.Ap);
        }

        [UnityTest]
        public IEnumerator GivenEnemyAbilityHit_WhenPunchOrShrinkIsStillPlaying_ThenEnemyTurnStaysWaiting()
        {
            yield return this.OpenReadyMage();
            yield return this.BeginEnemyTurnNearParty();
            Character enemy = this.fixture.Session.Characters[this.fixture.Session.ActingUid];
            Character victim = this.fixture.PartyMember("rowan");
            this.fixture.Place(enemy, new CellCoord(6, 6));
            this.fixture.Place(victim, new CellCoord(7, 6));
            this.fixture.Ready(enemy);
            victim.SetHealth(victim.MaxHealth);
            AbilityResult result = this.fixture.Session.TryAbility(enemy.Uid, this.fixture.AbilityIndex(enemy, "attack"), victim.Cell);
            Assert.IsTrue(result.isOk, result.fail);
            int ap = enemy.Ap;

            yield return this.fixture.Advance(0.10f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            Assert.AreEqual(ap, enemy.Ap);
            Assert.AreEqual("enemy", this.fixture.Session.CurrentSide);
            yield return this.fixture.AdvanceUntilIdle();
        }

        [UnityTest]
        public IEnumerator GivenEnemyAbilityKill_WhenDeathMotionIsStillPlaying_ThenEnemyTurnStaysWaiting()
        {
            yield return this.OpenReadyMage();
            yield return this.BeginEnemyTurnNearParty();
            Character enemy = this.fixture.Session.Characters[this.fixture.Session.ActingUid];
            Character victim = this.fixture.PartyMember("rowan");
            this.fixture.Place(enemy, new CellCoord(6, 6));
            this.fixture.Place(victim, new CellCoord(7, 6));
            this.fixture.Ready(enemy);
            victim.SetHealth(1);
            AbilityResult result = this.fixture.Session.TryAbility(enemy.Uid, this.fixture.AbilityIndex(enemy, "attack"), victim.Cell);
            Assert.IsTrue(result.isOk, result.fail);
            yield return this.fixture.Advance(0.16f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.CharacterViewFor(victim.Uid).gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator GivenEnemyTelegraph_WhenSmashHitsOrKills_ThenEncounterWaitsForMotion()
        {
            yield return this.OpenReadyMage();
            yield return this.BeginEnemyTurnNearParty();
            Character enemy = this.fixture.Session.Characters[this.fixture.Session.ActingUid];
            Character victim = this.fixture.PartyMember("rowan");
            this.fixture.Place(enemy, new CellCoord(6, 6));
            this.fixture.Place(victim, new CellCoord(7, 6));
            this.fixture.Ready(enemy);
            this.GrantTelegraphedAttack(enemy);
            int index = this.TelegraphedAbilityIndex(enemy);
            AbilityResult windup = this.fixture.Session.TryAbility(enemy.Uid, index, victim.Cell);
            Assert.IsTrue(windup.isOk, windup.fail);
            Assert.IsTrue(windup.isTelegraph);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);

            victim.SetHealth(victim.MaxHealth);
            AbilityResult smash = this.fixture.Session.ResolveTelegraph(enemy.Uid);
            Assert.IsTrue(smash.isOk, smash.fail);
            yield return this.fixture.Advance(0.10f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.AdvanceUntilIdle();
        }

        [UnityTest]
        public IEnumerator GivenEnemyMovesThenUsesAbility_WhenEitherMotionPlays_ThenEnemyTurnWaits()
        {
            yield return this.OpenReadyMage();
            yield return this.BeginEnemyTurnNearParty();
            Character enemy = this.fixture.Session.Characters[this.fixture.Session.ActingUid];
            Character victim = this.fixture.PartyMember("rowan");
            this.fixture.Place(victim, new CellCoord(10, 10));
            this.fixture.Place(enemy, new CellCoord(6, 6));
            this.fixture.Ready(enemy);
            CellCoord step = this.fixture.FirstReachableCell(enemy.Uid);
            MoveResult moved = this.fixture.Session.TryMove(enemy.Uid, step);
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.IsTrue(this.fixture.Session.isWalking);
            AbilityResult early = this.fixture.Session.TryAbility(enemy.Uid, this.fixture.AbilityIndex(enemy, "attack"), victim.Cell);
            Assert.IsFalse(early.isOk);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);

            this.fixture.Place(victim, new CellCoord(enemy.Cell.x + 1, enemy.Cell.z));
            this.fixture.Ready(enemy);
            AbilityResult hit = this.fixture.Session.TryAbility(enemy.Uid, this.fixture.AbilityIndex(enemy, "attack"), victim.Cell);
            Assert.IsTrue(hit.isOk, hit.fail);
            yield return this.fixture.Advance(0.10f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.AdvanceUntilIdle();
        }

        [UnityTest]
        public IEnumerator GivenPausedHitOrDeathMotion_WhenCombatResumes_ThenEncounterRemainsBusyUntilMotionFinishes()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            CharacterView view = this.fixture.CharacterViewFor(target.Uid);
            yield return this.fixture.Advance(0.08f);
            Vector3 mid = view.transform.localScale;
            this.fixture.Fight.Pause();
            yield return null;
            yield return null;
            Assert.AreEqual(mid, view.transform.localScale);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            this.fixture.Fight.Resume();
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);

            float previous = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                yield return null;
                Assert.AreEqual(0f, new UnityCombatPresentationClock().DeltaTime);
            }
            finally
            {
                Time.timeScale = previous;
            }
        }

        [UnityTest]
        public IEnumerator GivenPunchPlaying_WhenEncounterTearsDown_ThenNoLateResolveContinuesTurn()
        {
            yield return this.OpenHit();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            yield return this.fixture.Advance(0.08f);
            this.fixture.Fight.TearDown();
            yield return null;
            yield return this.fixture.Advance(0.30f);
            Assert.IsNull(this.fixture.Fight.Session);
        }

        [UnityTest]
        public IEnumerator GivenDeathOrMultiHitResolve_WhenNewEncounterBegins_ThenOldMotionDoesNotAffectNewEncounter()
        {
            yield return this.OpenKill();
            Character mage = this.actingMage;
            Character target = this.hitTarget;
            yield return this.fixture.Advance(0.10f);
            this.fixture.TearDown();
            yield return null;
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.AreEqual("party", this.fixture.Session.CurrentSide);
        }

        [UnityTest]
        public IEnumerator GivenShadowstep_WhenAbilityResolves_ThenCharacterSnapsAndSettlesAfterShortBeat()
        {
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
            Character nyx = this.fixture.SelectActing("nyx");
            this.fixture.Place(nyx, new CellCoord(3, 5));
            AbilityResult result = this.fixture.UseAbility(nyx, "s3_shadowstep", new CellCoord(4, 5));
            Assert.IsTrue(result.hasTeleported);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(GridWorld.ToWorld(new CellCoord(4, 5)), this.fixture.CharacterViewFor(nyx.Uid).transform.position);
        }

        [UnityTest]
        public IEnumerator GivenCharge_WhenAbilityResolves_ThenCharacterSnapsAndSettlesAfterShortBeat()
        {
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
            Character rowan = this.fixture.SelectActing("rowan");
            this.fixture.Place(rowan, new CellCoord(2, 6));
            AbilityResult result = this.fixture.UseAbility(rowan, "charge", new CellCoord(3, 6));
            Assert.IsTrue(result.hasTeleported);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(GridWorld.ToWorld(new CellCoord(3, 6)), this.fixture.CharacterViewFor(rowan.Uid).transform.position);
        }

        [UnityTest]
        public IEnumerator GivenIceBlockAbsorb_WhenAbilityResolves_ThenEncounterSettlesAfterShortBeat()
        {
            yield return this.OpenReadyMage();
            Character mage = this.fixture.PartyMember("alden");
            this.fixture.UseAbility(mage, "ice_block", mage.Cell);
            yield return this.fixture.AdvanceUntilIdle();
            Character bruiser = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(mage, new CellCoord(4, 4));
            this.fixture.Place(bruiser, new CellCoord(5, 4));
            this.fixture.Ready(bruiser);
            int health = mage.Health;
            AbilityResult hit = this.fixture.Session.TryAbility(bruiser.Uid, this.fixture.AbilityIndex(bruiser, "attack"), mage.Cell);
            Assert.IsTrue(hit.isOk, hit.fail);
            Assert.AreEqual(health, mage.Health);
            Assert.IsFalse(this.fixture.CharacterViewFor(mage.Uid).IsHitOrKillMotionPlaying);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        private IEnumerator OpenReadyMage()
        {
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
            this.fixture.SelectActing("alden");
        }

        private IEnumerator OpenHit()
        {
            yield return this.OpenReadyMage();
            this.actingMage = this.fixture.PartyMember("alden");
            this.hitTarget = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(this.actingMage, new CellCoord(2, 4));
            this.fixture.Place(this.hitTarget, new CellCoord(5, 4));
            this.hitTarget.SetHealth(this.hitTarget.MaxHealth);
            int before = this.hitTarget.Health;
            this.fixture.UseAbility(this.actingMage, "s3_fireball", this.hitTarget.Cell);
            Assert.Less(this.hitTarget.Health, before);
            Assert.IsTrue(this.hitTarget.IsAlive);
        }

        private IEnumerator OpenKill()
        {
            yield return this.OpenReadyMage();
            this.actingMage = this.fixture.PartyMember("alden");
            this.hitTarget = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(this.actingMage, new CellCoord(2, 4));
            this.fixture.Place(this.hitTarget, new CellCoord(5, 4));
            this.hitTarget.SetHealth(1);
            this.fixture.UseAbility(this.actingMage, "s3_fireball", this.hitTarget.Cell);
            Assert.IsFalse(this.hitTarget.IsAlive);
        }

        private void AssertPlayerCommandsRejected(Character actor)
        {
            CombatCommandResult confirm = this.fixture.Session.Submit(CombatCommand.Confirm());
            CombatCommandResult endTurn = this.fixture.Session.Submit(CombatCommand.EndTurn());
            CombatCommandResult choose = this.fixture.Session.Submit(
                CombatCommand.ChooseAbility(this.fixture.AbilityIndex(actor, "defend")));
            Assert.IsFalse(confirm.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, confirm.Reason);
            Assert.IsFalse(endTurn.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, endTurn.Reason);
            Assert.IsFalse(choose.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, choose.Reason);
        }

        private IEnumerator BeginEnemyTurnNearParty()
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (this.fixture.Session.IsBusy)
                {
                    yield return this.fixture.AdvanceUntilIdle();
                }

                if (this.fixture.Session.CurrentSide == "enemy"
                    && this.fixture.Session.ActingUid > 0
                    && this.fixture.Session.Characters.ContainsKey(this.fixture.Session.ActingUid))
                {
                    yield break;
                }

                if (this.fixture.Session.CurrentSide == "party"
                    && this.fixture.Session.Selected > 0
                    && this.fixture.Session.CanAct(this.fixture.Session.Selected))
                {
                    this.fixture.Session.Submit(CombatCommand.EndTurn());
                }

                yield return null;
            }

            Assert.AreEqual("enemy", this.fixture.Session.CurrentSide);
            Assert.Greater(this.fixture.Session.ActingUid, 0);
        }

        private List<Character> PlaceThreeEnemiesAround(CellCoord center)
        {
            var enemies = new List<Character>();
            enemies.Add(this.fixture.Enemy("skirmish_bruiser"));
            enemies.AddRange(this.fixture.Enemies("skirmish_skirmisher"));
            Assert.GreaterOrEqual(enemies.Count, 3);
            this.fixture.Place(enemies[0], center);
            this.fixture.Place(enemies[1], new CellCoord(center.x + 1, center.z));
            this.fixture.Place(enemies[2], new CellCoord(center.x, center.z + 1));
            for (int i = 0; i < 3; i++)
            {
                enemies[i].SetHealth(enemies[i].MaxHealth);
            }

            return enemies;
        }

        private void DefeatOtherEnemies(int keepUid)
        {
            IReadOnlyList<int> present = this.fixture.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.fixture.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy" && present[i] != keepUid)
                {
                    this.fixture.Character(present[i]).SetHealth(0);
                    this.fixture.Session.OnDefeated(present[i]);
                }
            }
        }

        private void EquipRetaliation(Character enemy)
        {
            var evaluated = new Tactics.Runtime.Domain.Party.Loadouts.EvaluatedLoadout
            {
                Power = enemy.Power,
                Toughness = enemy.Toughness,
                Speed = enemy.Speed,
                MaxHealth = enemy.MaxHealth,
                MaxMana = enemy.MaxMana,
                Armor = enemy.MaxArmor,
                CritChance = enemy.CritChance,
                DamageBonus = enemy.DamageBonus,
                MoveRange = enemy.MoveRange,
                Initiative = enemy.Initiative,
                AttackRange = enemy.AttackRange,
                RetaliationDamage = 3
            };
            enemy.ApplyLoadout(evaluated, this.fixture.Session.Rules);
        }

        private int TelegraphedAbilityIndex(Character character)
        {
            for (int i = 0; i < character.Abilities.Count; i++)
            {
                if (character.Abilities[i].IsTelegraphed)
                {
                    return i;
                }
            }

            Assert.Fail("No telegraphed Ability.");
            return -1;
        }

        private void GrantTelegraphedAttack(Character enemy)
        {
            IAbilityTemplate attack = CatalogFind.Ability(this.fixture.Catalog, "attack");
            Ability telegraphed = new CatalogAbilityTemplate(
                "test_telegraph_attack",
                attack.Name,
                attack.Icon,
                attack.Description,
                attack.ActionPoints,
                attack.Range,
                attack.AreaRadius,
                attack.Cooldown,
                attack.Target,
                attack.Affects,
                attack.AreaShape,
                true,
                attack.Tags,
                attack.Effects,
                attack.Projectiles,
                attack.Casts,
                attack.DurationBonus,
                attack.DamageMultiplier,
                attack.ManaCost).Create();
            enemy.AppendAbilities(new[] { telegraphed });
        }

        private static int ExpectedFireballDamage(Character mage, Character target)
        {
            int raw = 4 + mage.Power / 2 + mage.DamageBonus;
            if (mage.CritChance > 0)
            {
                raw = CombatRules.RoundHalfUp(raw * 1.5f);
            }

            int remaining = raw - target.Armor;
            return remaining < 0 ? 0 : remaining;
        }
    }
}
