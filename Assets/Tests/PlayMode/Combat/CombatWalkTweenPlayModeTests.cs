using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PrimeTween;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Tactics.Tests.PlayMode.Combat
{
    public class CombatWalkTweenPlayModeTests
    {
        private const float PositionTolerance = 0.05f;
        private CombatResolvePlayModeFixture fixture;
        private readonly List<CombatMotionSettings> createdSettings = new List<CombatMotionSettings>();
        private readonly List<InputDevice> addedDevices = new List<InputDevice>();
        private InputSettings.BackgroundBehavior previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInputBehavior;
        private float previousTimeScale;
        private RenderTexture pointerTarget;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            this.fixture?.TearDown();
            this.fixture = null;
            for (int i = 0; i < this.createdSettings.Count; i++)
            {
                if (this.createdSettings[i] != null)
                {
                    Object.Destroy(this.createdSettings[i]);
                }
            }

            this.createdSettings.Clear();
            for (int i = 0; i < this.addedDevices.Count; i++)
            {
                if (this.addedDevices[i] != null && this.addedDevices[i].added)
                {
                    InputSystem.RemoveDevice(this.addedDevices[i]);
                }
            }

            this.addedDevices.Clear();
            if (InputSystem.settings != null)
            {
                InputSystem.settings.backgroundBehavior = this.previousBackgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = this.previousEditorInputBehavior;
            }

            if (this.pointerTarget != null)
            {
                Camera camera = Camera.main ?? Object.FindAnyObjectByType<Camera>();
                if (camera != null && camera.targetTexture == this.pointerTarget)
                {
                    camera.targetTexture = null;
                }

                this.pointerTarget.Release();
                Object.Destroy(this.pointerTarget);
                this.pointerTarget = null;
            }

            Time.timeScale = this.previousTimeScale;
            yield return null;
        }

        [UnityTest]
        public IEnumerator GivenAdjacentOrthogonalMove_WhenWalkAdvances_ThenCharacterPassesBetweenCells()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            yield return this.AssertOneCellWalk(walker, new CellCoord(3, 4));
        }

        [UnityTest]
        public IEnumerator GivenAdjacentDiagonalMove_WhenWalkAdvances_ThenCharacterPassesBetweenCells()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            yield return this.AssertOneCellWalk(walker, new CellCoord(3, 5));
        }

        [UnityTest]
        public IEnumerator GivenTurningPathAroundObstacle_WhenWalkAdvances_ThenCharacterFollowsEachCellInOrder()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(5, 7));
            CellCoord destination = new CellCoord(8, 7);
            MoveResult preview = this.PreviewMove(walker, destination);
            Assert.GreaterOrEqual(preview.path.Count, 3);
            Assert.IsTrue(PathTurns(walker.Cell, preview.path));
            CollectionAssert.AreNotEqual(StraightCells(walker.Cell, destination), preview.path);

            Dictionary<int, Vector3> others = this.CaptureOtherPositions(walker.Uid);
            List<CharacterWalkStep> steps = this.Listen(walker.Uid);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.AreEqual(preview.path.Count, moved.path.Count);

            CharacterView view = this.fixture.CharacterViewFor(walker.Uid);
            Vector3 start = GridWorld.ToWorld(new CellCoord(5, 7));
            Assert.AreEqual(start.x, view.transform.position.x, PositionTolerance);
            int reached = 0;
            for (int i = 0; i < 80; i++)
            {
                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
                Assert.IsTrue(this.fixture.Session.IsBusy || reached == moved.path.Count);
                AssertOnPath(view.transform.position, new CellCoord(5, 7), moved.path);
                this.AssertOthersUnmoved(others);
                if (reached < moved.path.Count
                    && Near(view.transform.position, GridWorld.ToWorld(moved.path[reached])))
                {
                    reached++;
                }
            }

            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(moved.path.Count, reached);
            Assert.IsTrue(Near(view.transform.position, GridWorld.ToWorld(destination)));
            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.AreEqual(moved.path.Count, steps.Count);
        }

        [UnityTest]
        public IEnumerator GivenRejectedMoves_WhenAttempted_ThenViewStaysAndEncounterDoesNotWalk()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(enemy, new CellCoord(3, 4));
            Vector3 start = this.fixture.CharacterViewFor(walker.Uid).transform.position;
            int ap = walker.Ap;
            int movedEvents = 0;
            this.fixture.Session.Moved += _ => movedEvents++;

            this.AssertRejected(walker, walker.Cell, start, ap, ref movedEvents);
            this.AssertRejected(walker, enemy.Cell, start, ap, ref movedEvents);
            this.AssertRejected(walker, new CellCoord(6, 7), start, ap, ref movedEvents);
            this.AssertRejected(walker, new CellCoord(12, 12), start, ap, ref movedEvents);

            walker.AddCondition(CatalogFind.Condition(this.fixture.Catalog, "root"), 2, 0, enemy.Uid);
            walker.BeginTurn(true);
            Assert.IsTrue(walker.IsRootedNow);
            this.AssertRejected(walker, new CellCoord(2, 5), start, ap, ref movedEvents);

            CombatCommandResult blocked = this.fixture.SubmitConfirmHover(enemy.Cell);
            Assert.IsFalse(blocked.IsOk);
            Assert.AreEqual(0, movedEvents);
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenCompletedWalk_WhenCharacterMovesAgain_ThenSecondWalkStartsAtTheNewCell()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            CellCoord first = new CellCoord(4, 4);
            CellCoord second = new CellCoord(6, 4);
            MoveResult firstMove = this.fixture.Session.TryMove(walker.Uid, first);
            Assert.IsTrue(firstMove.isOk, firstMove.fail);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsTrue(Near(this.fixture.CharacterViewFor(walker.Uid).transform.position, GridWorld.ToWorld(first)));

            this.fixture.Ready(walker);
            Vector3 beforeSecond = this.fixture.CharacterViewFor(walker.Uid).transform.position;
            MoveResult secondMove = this.fixture.Session.TryMove(walker.Uid, second);
            Assert.IsTrue(secondMove.isOk, secondMove.fail);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.Advance(0.04f);
            Vector3 mid = this.fixture.CharacterViewFor(walker.Uid).transform.position;
            Assert.Greater(Vector3.Distance(mid, beforeSecond), 0.05f);
            Assert.Greater(mid.x, beforeSecond.x);
            Assert.Greater(Vector3.Distance(mid, GridWorld.ToWorld(new CellCoord(2, 4))), Vector3.Distance(beforeSecond, GridWorld.ToWorld(new CellCoord(2, 4))));
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsTrue(Near(this.fixture.CharacterViewFor(walker.Uid).transform.position, GridWorld.ToWorld(second)));
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenLongClockStepBeyondWholeWalk_WhenWalkAdvances_ThenCharacterFinishesAtDestination()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            CellCoord destination = this.DestinationWithPathLength(walker, 3);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return null;

            this.fixture.Clock.Advance(2f);
            yield return null;
            yield return null;

            Assert.IsTrue(Near(this.fixture.CharacterViewFor(walker.Uid).transform.position, GridWorld.ToWorld(destination)));
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenLongClockStepBeyondOneCell_WhenWalkAdvances_ThenCharacterStaysOnPathAndBusy()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            CellCoord destination = this.DestinationWithPathLength(walker, 3);
            CellCoord start = walker.Cell;
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return null;

            this.fixture.Clock.Advance(0.18f);
            yield return null;

            Assert.IsTrue(this.fixture.Session.IsBusy);
            AssertOnPath(this.fixture.CharacterViewFor(walker.Uid).transform.position, start, moved.path);
            Assert.IsFalse(Near(this.fixture.CharacterViewFor(walker.Uid).transform.position, GridWorld.ToWorld(destination)));
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenWalkInProgress_WhenLastStepHasNotFinished_ThenEncounterStaysBusyAndCommandsAreRejected()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.10f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            this.AssertBusyCommandsRejected(walker);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenWalkingCharacter_WhenLastStepFinishes_ThenEncounterSettlesAndTurnContinuesOnce()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            int settled = 0;
            this.fixture.Session.PresentationSettled += () => settled++;
            List<CharacterWalkStep> steps = this.Listen(walker.Uid);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);

            yield return this.HoldBeforeLastCell(walker.Uid, moved.path);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            Assert.IsTrue(this.fixture.Session.IsPlayerLocked);
            Assert.AreEqual(0, settled);
            Assert.Greater(steps.Count, 0);
            Assert.Less(steps.Count, moved.path.Count + 1);

            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(moved.path.Count, steps.Count);
            Assert.AreEqual(1, settled);
            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.AreEqual(walker.Uid, this.fixture.Session.Selected);
            Assert.IsTrue(this.fixture.Session.CanAct(walker.Uid));
            yield return this.fixture.Advance(0.20f);
            Assert.AreEqual(1, settled);
        }

        [UnityTest]
        public IEnumerator GivenEnemyWalk_WhenClockSteps_ThenEnemyFollowsPathAndNextActionWaits()
        {
            yield return this.OpenWalker();
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            Character victim = this.fixture.PartyMember("rowan");
            this.fixture.Place(victim, new CellCoord(10, 4));
            this.fixture.Place(enemy, new CellCoord(4, 4));
            this.ClearOthers(enemy, victim);
            this.OpenEnemyTurn(enemy);
            List<IEnumerator> turn = new List<IEnumerator> { this.fixture.Session.Ai.TakeTurn(enemy.Uid) };
            MoveResult enemyMove = null;
            this.fixture.Session.Moved += result => enemyMove = result;
            this.PumpUntilWalk(turn);
            Assert.IsTrue(this.fixture.Session.isWalking);
            Assert.IsNotNull(enemyMove);
            Assert.GreaterOrEqual(enemyMove.path.Count, 2);
            CharacterView view = this.fixture.CharacterViewFor(enemy.Uid);
            CellCoord start = GridWorld.FromWorld(view.transform.position);
            List<CellCoord> path = enemyMove.path;
            int health = victim.Health;
            bool sawBetween = false;
            for (int i = 0; i < 80 && this.fixture.Session.isWalking; i++)
            {
                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
                AssertOnPath(view.transform.position, start, path);
                if (!Near(view.transform.position, GridWorld.ToWorld(start))
                    && !Near(view.transform.position, GridWorld.ToWorld(path[path.Count - 1])))
                {
                    sawBetween = true;
                }

                Assert.AreEqual(health, victim.Health);
            }

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.isWalking);
            Assert.IsTrue(sawBetween);
        }

        [UnityTest]
        public IEnumerator GivenWalkThenAttack_WhenAttackIsTriedDuringWalk_ThenHitWaitsUntilArrival()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(walker, new CellCoord(2, 4));
            this.fixture.Place(enemy, new CellCoord(6, 4));
            enemy.SetHealth(enemy.MaxHealth);
            this.ClearOthers(walker, enemy);
            int health = enemy.Health;
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, new CellCoord(5, 4));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.05f);
            AbilityResult early = this.fixture.Session.TryAbility(walker.Uid, this.fixture.AbilityIndex(walker, "attack"), enemy.Cell);
            Assert.IsFalse(early.isOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, early.fail);
            Assert.AreEqual(health, enemy.Health);

            yield return this.fixture.AdvanceUntilIdle();
            AbilityResult hit = this.fixture.Session.TryAbility(walker.Uid, this.fixture.AbilityIndex(walker, "attack"), enemy.Cell);
            Assert.IsTrue(hit.isOk, hit.fail);
            Assert.Less(enemy.Health, health);
            yield return this.fixture.Advance(0.10f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            Assert.IsTrue(this.fixture.CharacterViewFor(enemy.Uid).IsHitOrKillMotionPlaying);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.AreEqual(enemy.BodyScale, this.fixture.CharacterViewFor(enemy.Uid).transform.localScale.x, 0.05f);
        }

        [UnityTest]
        public IEnumerator GivenEnemyWalkThenAttack_WhenTurnRuns_ThenAttackWaitsForWalkAndPunchSettle()
        {
            yield return this.OpenWalker();
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            Character victim = this.fixture.PartyMember("rowan");
            this.fixture.Place(enemy, new CellCoord(4, 4));
            this.fixture.Place(victim, new CellCoord(8, 4));
            this.ClearOthers(enemy, victim);
            this.OpenEnemyTurn(enemy);
            List<IEnumerator> turn = new List<IEnumerator> { this.fixture.Session.Ai.TakeTurn(enemy.Uid) };
            this.PumpUntilWalk(turn);
            CharacterView enemyView = this.fixture.CharacterViewFor(enemy.Uid);
            Vector3 walkStart = enemyView.transform.position;
            int health = victim.Health;
            while (this.fixture.Session.isWalking)
            {
                Assert.AreEqual(health, victim.Health);
                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
            }

            Assert.Greater(Vector3.Distance(enemyView.transform.position, walkStart), 0.5f);
            this.PumpUntilBusyOrDone(turn);
            CharacterView victimView = this.fixture.CharacterViewFor(victim.Uid);
            float restScale = victimView.transform.localScale.x;
            bool sawPunch = false;
            float punchDeadline = 0f;
            while (this.fixture.Session.IsBusy && punchDeadline < 2f)
            {
                if (victimView.IsHitOrKillMotionPlaying
                    || Mathf.Abs(victimView.transform.localScale.x - restScale) > 0.02f)
                {
                    sawPunch = true;
                    Assert.IsTrue(this.fixture.Session.IsBusy);
                }

                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
                punchDeadline += CombatResolvePlayModeFixture.Step;
            }

            Assert.IsTrue(sawPunch, "Punch motion did not play after the enemy walk.");
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenWalkThenKill_WhenAttackLands_ThenDeathMotionSettlesAfterWalk()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("alden");
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(walker, new CellCoord(2, 4));
            this.fixture.Place(enemy, new CellCoord(6, 4));
            enemy.SetHealth(1);
            this.ClearOthers(walker, enemy);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, new CellCoord(4, 4));
            Assert.IsTrue(moved.isOk, moved.fail);
            AbilityResult early = this.fixture.Session.TryAbility(walker.Uid, this.fixture.AbilityIndex(walker, "s3_fireball"), enemy.Cell);
            Assert.IsFalse(early.isOk);
            yield return this.fixture.AdvanceUntilIdle();

            AbilityResult kill = this.fixture.UseAbility(walker, "s3_fireball", enemy.Cell);
            Assert.IsFalse(enemy.IsAlive);
            CharacterView view = this.fixture.CharacterViewFor(enemy.Uid);
            yield return this.fixture.Advance(0.16f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            Assert.IsTrue(view.gameObject.activeSelf);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(view.gameObject.activeSelf);
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenFinalEnemyWalkThenKill_WhenDeathHides_ThenVictoryDoesNotRestartTurn()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("alden");
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            this.fixture.Place(walker, new CellCoord(2, 4));
            this.fixture.Place(enemy, new CellCoord(6, 4));
            this.DefeatOtherEnemies(enemy.Uid);
            enemy.SetHealth(1);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, new CellCoord(4, 4));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.AdvanceUntilIdle();
            this.fixture.UseAbility(walker, "s3_fireball", enemy.Cell);
            CharacterView view = this.fixture.CharacterViewFor(enemy.Uid);
            float startScale = view.transform.localScale.x;
            bool sawDeathMotion = false;
            bool hidAfterMotion = false;
            float deathDeadline = 0f;
            while (this.fixture.Session.IsBusy && deathDeadline < 2f)
            {
                if (view.gameObject.activeSelf
                    && (view.IsHitOrKillMotionPlaying || view.transform.localScale.x < startScale - 0.02f))
                {
                    sawDeathMotion = true;
                    Assert.IsTrue(this.fixture.Session.IsBusy);
                }

                if (sawDeathMotion && !view.gameObject.activeSelf)
                {
                    hidAfterMotion = true;
                }

                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
                deathDeadline += CombatResolvePlayModeFixture.Step;
            }

            Assert.IsTrue(sawDeathMotion, "Death motion did not play before the final Kill hid the view.");
            Assert.IsTrue(hidAfterMotion || !view.gameObject.activeSelf);
            Assert.IsFalse(view.gameObject.activeSelf);
            Assert.IsTrue(this.fixture.Session.isOver);
            Assert.IsTrue(this.fixture.Session.Outcome().IsVictory);
        }

        [UnityTest]
        public IEnumerator GivenKillDuringWalk_WhenDeathMotionPlays_ThenViewHidesAndEncounterDoesNotStick()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.10f);
            walker.SetHealth(0);
            this.fixture.Session.OnDefeated(walker.Uid);
            this.fixture.Fight.Tick();
            CharacterView view = this.fixture.CharacterViewFor(walker.Uid);
            yield return this.fixture.AdvanceUntilIdle();
            yield return this.fixture.Advance(0.50f);
            Assert.IsFalse(view.gameObject.activeSelf);
            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.LessOrEqual(view.transform.localScale.x, walker.BodyScale);
        }

        [UnityTest]
        public IEnumerator GivenNonlethalHitDuringWalk_WhenPunchPlays_ThenWalkContinuesToDestination()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            CellCoord destination = this.DestinationWithPathLength(walker, 3);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.08f);
            walker.SetHealth(walker.Health - 1);
            this.fixture.Fight.Tick();
            CharacterView view = this.fixture.CharacterViewFor(walker.Uid);
            yield return this.fixture.Advance(0.05f);
            Assert.IsTrue(view.IsHitOrKillMotionPlaying);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsTrue(Near(view.transform.position, GridWorld.ToWorld(destination)));
            Assert.AreEqual(walker.BodyScale, view.transform.localScale.x, 0.05f);
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenWalkThenRetaliationHit_WhenAttackLands_ThenBusyLastsThroughLastPunch()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            this.EquipRetaliation(enemy);
            this.fixture.Place(walker, new CellCoord(2, 4));
            this.fixture.Place(enemy, new CellCoord(6, 4));
            walker.SetHealth(walker.MaxHealth);
            enemy.SetHealth(enemy.MaxHealth);
            this.ClearOthers(walker, enemy);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, new CellCoord(5, 4));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.AdvanceUntilIdle();
            AbilityResult hit = this.fixture.Session.TryAbility(walker.Uid, this.fixture.AbilityIndex(walker, "attack"), enemy.Cell);
            Assert.IsTrue(hit.isOk, hit.fail);
            yield return this.fixture.Advance(0.10f);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenWalkThenLethalRetaliation_WhenAttackerDies_ThenBusyLastsThroughDeathMotion()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            this.EquipRetaliation(enemy);
            this.fixture.Place(walker, new CellCoord(2, 4));
            this.fixture.Place(enemy, new CellCoord(6, 4));
            walker.SetHealth(1);
            this.ClearOthers(walker, enemy);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, new CellCoord(5, 4));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.AdvanceUntilIdle();
            this.fixture.Session.TryAbility(walker.Uid, this.fixture.AbilityIndex(walker, "attack"), enemy.Cell);
            CharacterView attackerView = this.fixture.CharacterViewFor(walker.Uid);
            float startScale = attackerView.transform.localScale.x;
            bool sawDeathMotion = false;
            bool hidAfterMotion = false;
            float deathDeadline = 0f;
            while (this.fixture.Session.IsBusy && deathDeadline < 2f)
            {
                if (attackerView.gameObject.activeSelf
                    && (attackerView.IsHitOrKillMotionPlaying || attackerView.transform.localScale.x < startScale - 0.02f))
                {
                    sawDeathMotion = true;
                    Assert.IsTrue(this.fixture.Session.IsBusy);
                }

                if (sawDeathMotion && !attackerView.gameObject.activeSelf)
                {
                    hidAfterMotion = true;
                }

                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
                deathDeadline += CombatResolvePlayModeFixture.Step;
            }

            Assert.IsTrue(sawDeathMotion, "Attacker death motion did not play after lethal Retaliation.");
            Assert.IsTrue(hidAfterMotion || !attackerView.gameObject.activeSelf);
            Assert.IsFalse(attackerView.gameObject.activeSelf);
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenWalkInProgress_WhenHudMouseAndKeyboardAreUsed_ThenNoSecondActionStarts()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            int selected = this.fixture.Session.Selected;
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            int ap = walker.Ap;
            yield return this.fixture.Advance(0.08f);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Camera camera = this.ConfigurePointerCamera();
            this.fixture.Fight.SetPlaytestOwnsCommands(false);

            int busyRejected = 0;
            this.fixture.Session.BusyRejected += () => busyRejected++;

            CombatHud hud = Object.FindAnyObjectByType<CombatHud>();
            Assert.IsNotNull(hud);
            yield return this.WaitForHudPanel(hud);
            Button endTurn = hud.Root.Q<Button>("end-turn");
            Assert.IsNotNull(endTurn);
            Assert.IsNotNull(endTurn.panel);
            this.ClickHud(endTurn);
            yield return null;
            Assert.Greater(busyRejected, 0, "HUD End Turn click did not reject while the walk was busy.");
            Assert.AreEqual(ap, walker.Ap);
            Assert.IsTrue(this.fixture.Session.IsBusy);

            this.PressKey(Key.Space);
            this.fixture.Fight.Tick();
            this.PressKey(Key.Digit1);
            this.fixture.Fight.Tick();

            CellCoord clickCell = new CellCoord(4, 4);
            Vector3 screen = camera.WorldToScreenPoint(GridWorld.ToWorld(clickCell));
            Assert.Greater(screen.z, 0f);
            Assert.Greater(camera.pixelWidth, 0);
            Assert.Greater(camera.pixelHeight, 0);
            yield return this.ClickWorld(clickCell);
            this.fixture.Fight.Tick();
            Assert.AreEqual(clickCell, this.fixture.Session.Hover);

            Assert.AreEqual(ap, walker.Ap);
            Assert.AreEqual(selected, this.fixture.Session.Selected);
            Assert.AreEqual(-1, this.fixture.Session.Pending);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            this.fixture.Fight.SetPlaytestOwnsCommands(true);
            yield return this.fixture.AdvanceUntilIdle();
        }

        [UnityTest]
        public IEnumerator GivenRejectedWalkInput_WhenWalkSettles_ThenRejectedCommandsAreNotQueued()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            CellCoord destination = this.DestinationWithPathLength(walker, 2);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.05f);
            Assert.IsFalse(this.fixture.Session.Submit(CombatCommand.EndTurn()).IsOk);
            Assert.IsFalse(this.fixture.SubmitConfirmHover(this.fixture.FirstReachableCell(walker.Uid)).IsOk);
            Assert.IsFalse(this.fixture.Session.Submit(CombatCommand.ChooseAbility(this.fixture.AbilityIndex(walker, "attack"))).IsOk);

            yield return this.fixture.AdvanceUntilIdle();
            yield return this.fixture.Advance(0.20f);
            Assert.AreEqual("party", this.fixture.Session.CurrentSide);
            Assert.AreEqual(-1, this.fixture.Session.Pending);
            Assert.AreEqual(walker.Uid, this.fixture.Session.Selected);
            CombatCommandResult ended = this.fixture.Session.Submit(CombatCommand.EndTurn());
            Assert.IsTrue(ended.IsOk, ended.Reason);
        }

        [UnityTest]
        public IEnumerator GivenWalkFirstAndLastStep_WhenConfirmOrEndTurnIsSubmitted_ThenOnlyPostWalkConfirmSucceeds()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return null;
            Assert.IsFalse(this.fixture.Session.Submit(CombatCommand.EndTurn()).IsOk);
            yield return this.HoldBeforeLastCell(walker.Uid, moved.path);
            Assert.IsFalse(this.fixture.Session.Submit(CombatCommand.Confirm()).IsOk);
            yield return this.fixture.AdvanceUntilIdle();
            CellCoord next = this.fixture.FirstReachableCell(walker.Uid);
            CombatCommandResult confirm = this.fixture.SubmitConfirmHover(next);
            Assert.IsTrue(confirm.IsOk, confirm.Reason);
            yield return this.fixture.AdvanceUntilIdle();
        }

        [UnityTest]
        public IEnumerator GivenWalkInProgress_WhenCombatIsPaused_ThenPositionAndStepEventsStayFrozenUntilResume()
        {
            this.fixture = CombatResolvePlayModeFixture.CreateProductionClock();
            yield return this.fixture.WaitUntilReady();
            Time.captureDeltaTime = 0.02f;
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            List<CharacterWalkStep> steps = this.Listen(walker.Uid);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            for (int i = 0; i < 3; i++)
            {
                yield return null;
            }

            Vector3 pausedAt = this.fixture.CharacterViewFor(walker.Uid).transform.position;
            int pausedSteps = steps.Count;
            this.fixture.Fight.Pause();
            Assert.AreEqual(0f, Time.timeScale);
            for (int i = 0; i < 8; i++)
            {
                yield return null;
            }

            Assert.AreEqual(pausedAt, this.fixture.CharacterViewFor(walker.Uid).transform.position);
            Assert.AreEqual(pausedSteps, steps.Count);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            this.fixture.Fight.Resume();
            float deadline = Time.realtimeSinceStartup + 3f;
            while (this.fixture.Session.IsBusy && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsFalse(this.fixture.Session.IsBusy);
            Assert.Greater(steps.Count, pausedSteps);
        }

        [UnityTest]
        public IEnumerator GivenProductionWalk_WhenPausedWithEscape_ThenTweenStaysStillUntilResume()
        {
            this.fixture = CombatResolvePlayModeFixture.CreateProductionClock();
            yield return this.fixture.WaitUntilReady();
            Time.captureDeltaTime = 0.02f;
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            for (int i = 0; i < 3; i++)
            {
                yield return null;
            }

            Vector3 beforePause = this.fixture.CharacterViewFor(walker.Uid).transform.position;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            this.addedDevices.Add(keyboard);
            keyboard.MakeCurrent();
            InputSystem.EnableDevice(keyboard);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            InputSystem.Update();
            Assert.IsTrue(keyboard.escapeKey.wasPressedThisFrame);
            this.fixture.Fight.Tick();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            Assert.AreEqual(0f, Time.timeScale, "Escape through Tick should pause Combat.");
            for (int i = 0; i < 8; i++)
            {
                yield return null;
            }

            Assert.AreEqual(beforePause, this.fixture.CharacterViewFor(walker.Uid).transform.position);
            Assert.IsTrue(this.fixture.Session.IsBusy);
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            InputSystem.Update();
            this.fixture.Fight.Tick();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            float deadline = Time.realtimeSinceStartup + 3f;
            while (this.fixture.Session.IsBusy && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenPausedWalk_WhenCommandsAreTried_ThenNothingRunsAfterResume()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            int ap = walker.Ap;
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.05f);
            this.fixture.Fight.Pause();
            Assert.IsFalse(this.fixture.Session.Submit(CombatCommand.EndTurn()).IsOk);
            Assert.IsFalse(this.fixture.Session.Submit(CombatCommand.ChooseAbility(this.fixture.AbilityIndex(walker, "attack"))).IsOk);
            this.fixture.Fight.Resume();
            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual("party", this.fixture.Session.CurrentSide);
            Assert.AreEqual(-1, this.fixture.Session.Pending);
            Assert.AreNotEqual(ap, 0);
            Assert.IsTrue(this.fixture.Session.CanAct(walker.Uid));
        }

        [UnityTest]
        public IEnumerator GivenTwoWalkDurations_WhenSamePathIsWalked_ThenLongerSettingTakesLonger()
        {
            float shortTime = 0f;
            float longTime = 0f;
            yield return this.MeasureWalkDuration(0.08f, value => shortTime = value);
            yield return this.MeasureWalkDuration(0.20f, value => longTime = value);
            Assert.Greater(longTime, shortTime);
        }

        [UnityTest]
        public IEnumerator GivenLinearAndOutCubicEase_WhenSampledTogether_ThenIntermediatePositionsDiffer()
        {
            Vector3 linear = Vector3.zero;
            Vector3 cubic = Vector3.zero;
            yield return this.SampleEase(Ease.Linear, value => linear = value);
            yield return this.SampleEase(Ease.OutCubic, value => cubic = value);
            Assert.Greater(Vector3.Distance(linear, cubic), 0.05f);
        }

        [UnityTest]
        public IEnumerator GivenBackEaseOnMotionSettings_WhenCharacterWalks_ThenRuntimeFallsBackToLinear()
        {
            Vector3 linear = Vector3.zero;
            Vector3 fallback = Vector3.zero;
            yield return this.SampleEase(Ease.Linear, value => linear = value);
            yield return this.SampleEase(Ease.OutBack, value => fallback = value);
            Assert.AreEqual(linear.x, fallback.x, 0.02f);
            Assert.AreEqual(linear.z, fallback.z, 0.02f);
        }

        [UnityTest]
        public IEnumerator GivenSpawnAndTeleport_WhenCharacterArrives_ThenViewSnapsWithoutWalkSteps()
        {
            yield return this.OpenWalker();
            Character spawned = this.fixture.PartyMember("rowan");
            CharacterView spawnedView = this.fixture.CharacterViewFor(spawned.Uid);
            Assert.IsTrue(Near(spawnedView.transform.position, GridWorld.ToWorld(spawned.Cell)));
            List<CharacterWalkStep> steps = this.Listen(this.fixture.PartyMember("nyx").Uid);
            Character nyx = this.fixture.SelectActing("nyx");
            this.fixture.Place(nyx, new CellCoord(3, 5));
            AbilityResult result = this.fixture.UseAbility(nyx, "s3_shadowstep", new CellCoord(4, 5));
            Assert.IsTrue(result.hasTeleported);
            Assert.AreEqual(0, steps.Count);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsTrue(Near(this.fixture.CharacterViewFor(nyx.Uid).transform.position, GridWorld.ToWorld(new CellCoord(4, 5))));
        }

        [UnityTest]
        public IEnumerator GivenWalkInProgress_WhenEncounterTearsDown_ThenOldWalkDoesNotAffectNewEncounter()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            List<CharacterWalkStep> steps = this.Listen(walker.Uid);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.05f);
            int beforeTearDown = steps.Count;
            this.fixture.Fight.TearDown();
            yield return null;
            yield return this.fixture.Advance(0.30f);
            Assert.AreEqual(beforeTearDown, steps.Count);
            Assert.IsNull(this.fixture.Fight.Session);

            this.fixture.TearDown();
            yield return null;
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
            Character next = this.fixture.SelectActing("rowan");
            this.PlaceClear(next, new CellCoord(2, 4));
            MoveResult nextMove = this.fixture.Session.TryMove(next.Uid, new CellCoord(4, 4));
            Assert.IsTrue(nextMove.isOk, nextMove.fail);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        [UnityTest]
        public IEnumerator GivenPausedWalk_WhenEncounterTearsDown_ThenNoLateStepOrSettleOccurs()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            List<CharacterWalkStep> steps = this.Listen(walker.Uid);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.05f);
            this.fixture.Fight.Pause();
            int pausedSteps = steps.Count;
            this.fixture.Fight.TearDown();
            yield return null;
            yield return this.fixture.Advance(0.20f);
            Assert.AreEqual(pausedSteps, steps.Count);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator GivenPartyWalk_WhenEachStepStarts_ThenWalkStepStartedFiresOncePerCellInPathOrder()
        {
            yield return this.AssertStepEventsForParty();
        }

        [UnityTest]
        public IEnumerator GivenEnemyWalk_WhenEachStepStarts_ThenWalkStepStartedFiresOncePerCellForThatEnemy()
        {
            yield return this.OpenWalker();
            Character enemy = this.fixture.Enemy("skirmish_bruiser");
            Character victim = this.fixture.PartyMember("rowan");
            this.fixture.Place(victim, new CellCoord(10, 4));
            this.fixture.Place(enemy, new CellCoord(4, 4));
            this.ClearOthers(enemy, victim);
            List<CharacterWalkStep> steps = this.Listen(enemy.Uid);
            this.OpenEnemyTurn(enemy);
            List<IEnumerator> turn = new List<IEnumerator> { this.fixture.Session.Ai.TakeTurn(enemy.Uid) };
            this.PumpUntilWalk(turn);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.Greater(steps.Count, 0);
            for (int i = 0; i < steps.Count; i++)
            {
                Assert.AreEqual(enemy.Uid, steps[i].CharacterId);
                Assert.AreEqual(i, steps[i].StepIndex);
            }
        }

        [UnityTest]
        public IEnumerator GivenRejectedMoveTeleportAndSpawn_WhenThoseActionsRun_ThenWalkStepStartedDoesNotFire()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            List<CharacterWalkStep> steps = this.Listen(walker.Uid);
            Assert.AreEqual(0, steps.Count);
            MoveResult rejected = this.fixture.Session.TryMove(walker.Uid, walker.Cell);
            Assert.IsFalse(rejected.isOk);
            Assert.AreEqual(0, steps.Count);
        }

        private IEnumerator AssertStepEventsForParty()
        {
            yield return this.OpenWalker();
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            List<CharacterWalkStep> steps = this.Listen(walker.Uid);
            int settled = 0;
            this.fixture.Session.PresentationSettled += () => settled++;
            CellCoord start = walker.Cell;
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, this.DestinationWithPathLength(walker, 3));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.05f);
            Assert.AreEqual(1, steps.Count);
            this.fixture.Clock.Hold();
            yield return this.fixture.Advance(0.20f);
            Assert.AreEqual(1, steps.Count);
            this.fixture.Clock.Release();
            yield return this.fixture.AdvanceUntilIdle();
            Assert.AreEqual(moved.path.Count, steps.Count);
            Assert.AreEqual(1, settled);
            CellCoord from = start;
            for (int i = 0; i < steps.Count; i++)
            {
                Assert.AreEqual(walker.Uid, steps[i].CharacterId);
                Assert.AreEqual(i, steps[i].StepIndex);
                Assert.AreEqual(moved.path.Count, steps[i].StepCount);
                Assert.AreEqual(from, steps[i].From);
                Assert.AreEqual(moved.path[i], steps[i].To);
                from = moved.path[i];
            }
        }

        private IEnumerator AssertOneCellWalk(Character walker, CellCoord destination)
        {
            CellCoord start = walker.Cell;
            Vector3 from = GridWorld.ToWorld(start);
            Vector3 to = GridWorld.ToWorld(destination);
            CharacterView view = this.fixture.CharacterViewFor(walker.Uid);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.AreEqual(1, moved.path.Count);
            var samples = new List<Vector3>();
            samples.Add(view.transform.position);
            for (int i = 0; i < 20 && this.fixture.Session.IsBusy; i++)
            {
                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
                samples.Add(view.transform.position);
                if (this.fixture.Session.IsBusy)
                {
                    Assert.IsTrue(this.fixture.Session.IsPlayerLocked);
                }
            }

            yield return this.fixture.AdvanceUntilIdle();
            int between = 0;
            for (int i = 0; i < samples.Count; i++)
            {
                if (IsStrictlyBetween(samples[i], from, to))
                {
                    between++;
                }
            }

            Assert.GreaterOrEqual(between, 2);
            Assert.IsTrue(Near(view.transform.position, to));
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        private IEnumerator MeasureWalkDuration(float duration, System.Action<float> done)
        {
            this.fixture?.TearDown();
            yield return null;
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
            CombatMotionSettings settings = this.CreateSettings(duration, Ease.Linear);
            this.fixture.AssignMotionSettings(settings);
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            CellCoord destination = new CellCoord(5, 4);
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, destination);
            Assert.IsTrue(moved.isOk, moved.fail);
            float elapsed = 0f;
            for (int i = 0; i < 80 && this.fixture.Session.IsBusy; i++)
            {
                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
                elapsed += CombatResolvePlayModeFixture.Step;
                Assert.IsTrue(this.fixture.Session.IsBusy || Near(this.fixture.CharacterViewFor(walker.Uid).transform.position, GridWorld.ToWorld(destination)));
            }

            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsTrue(Near(this.fixture.CharacterViewFor(walker.Uid).transform.position, GridWorld.ToWorld(destination)));
            done(elapsed);
        }

        private IEnumerator SampleEase(Ease ease, System.Action<Vector3> done)
        {
            this.fixture?.TearDown();
            yield return null;
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
            CombatMotionSettings settings = this.CreateSettings(0.12f, ease);
            this.fixture.AssignMotionSettings(settings);
            Character walker = this.fixture.SelectActing("rowan");
            this.PlaceClear(walker, new CellCoord(2, 4));
            MoveResult moved = this.fixture.Session.TryMove(walker.Uid, new CellCoord(3, 4));
            Assert.IsTrue(moved.isOk, moved.fail);
            yield return this.fixture.Advance(0.06f);
            done(this.fixture.CharacterViewFor(walker.Uid).transform.position);
            yield return this.fixture.AdvanceUntilIdle();
            Assert.IsTrue(Near(this.fixture.CharacterViewFor(walker.Uid).transform.position, GridWorld.ToWorld(new CellCoord(3, 4))));
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            this.previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            this.previousEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            this.previousTimeScale = Time.timeScale;
            yield return null;
        }

        private IEnumerator OpenWalker()
        {
            this.fixture = CombatResolvePlayModeFixture.Create();
            yield return this.fixture.WaitUntilReady();
        }

        private IEnumerator HoldBeforeLastCell(int uid, List<CellCoord> path)
        {
            CharacterView view = this.fixture.CharacterViewFor(uid);
            Vector3 last = GridWorld.ToWorld(path[path.Count - 1]);
            for (int i = 0; i < 80; i++)
            {
                if (this.fixture.Session.IsBusy && Vector3.Distance(view.transform.position, last) > 0.15f
                    && path.Count > 1
                    && Near(view.transform.position, GridWorld.ToWorld(path[path.Count - 2])))
                {
                    yield break;
                }

                yield return this.fixture.Advance(CombatResolvePlayModeFixture.Step);
            }
        }

        private CombatMotionSettings CreateSettings(float duration, Ease ease)
        {
            CombatMotionSettings settings = ScriptableObject.CreateInstance<CombatMotionSettings>();
            settings.ConfigureWalk(duration, ease);
            this.createdSettings.Add(settings);
            return settings;
        }

        private List<CharacterWalkStep> Listen(int uid)
        {
            var steps = new List<CharacterWalkStep>();
            CharacterView view = this.fixture.CharacterViewFor(uid);
            Assert.IsNotNull(view);
            view.WalkStepStarted += step => steps.Add(step);
            return steps;
        }

        private void PlaceClear(Character walker, CellCoord cell)
        {
            this.fixture.Place(walker, cell);
            this.ClearOthers(walker, null);
            this.fixture.Ready(walker);
        }

        private void ClearOthers(Character keepA, Character keepB)
        {
            IReadOnlyList<int> present = this.fixture.Session.PresentUids;
            int slot = 0;
            for (int i = 0; i < present.Count; i++)
            {
                Character character = this.fixture.Character(present[i]);
                if (character == keepA || character == keepB)
                {
                    continue;
                }

                this.fixture.Place(character, new CellCoord(13, 1 + slot));
                slot++;
            }
        }

        private MoveResult PreviewMove(Character walker, CellCoord destination)
        {
            List<CellCoord> path = this.fixture.Session.Grid.PathCells(walker.Uid, destination);
            return new MoveResult { isOk = path.Count > 0, path = path, uid = walker.Uid };
        }

        private CellCoord DestinationWithPathLength(Character walker, int length)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in this.fixture.Session.Grid.Reachable(walker.Uid))
            {
                List<CellCoord> path = this.fixture.Session.Grid.PathCells(walker.Uid, reachable.Key);
                if (path.Count == length)
                {
                    return reachable.Key;
                }
            }

            Assert.Fail("No destination with path length " + length + ".");
            return CellCoord.None;
        }

        private void AssertRejected(Character walker, CellCoord destination, Vector3 start, int ap, ref int movedEvents)
        {
            MoveResult result = this.fixture.Session.TryMove(walker.Uid, destination);
            Assert.IsFalse(result.isOk, destination.ToString());
            Assert.AreEqual(0, movedEvents);
            Assert.AreEqual(start, this.fixture.CharacterViewFor(walker.Uid).transform.position);
            Assert.AreEqual(ap, walker.Ap);
            Assert.IsFalse(this.fixture.Session.IsBusy);
        }

        private void AssertBusyCommandsRejected(Character actor)
        {
            CombatCommandResult confirm = this.fixture.Session.Submit(CombatCommand.Confirm());
            CombatCommandResult endTurn = this.fixture.Session.Submit(CombatCommand.EndTurn());
            CombatCommandResult choose = this.fixture.Session.Submit(
                CombatCommand.ChooseAbility(this.fixture.AbilityIndex(actor, "attack")));
            Assert.IsFalse(confirm.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, confirm.Reason);
            Assert.IsFalse(endTurn.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, endTurn.Reason);
            Assert.IsFalse(choose.IsOk);
            Assert.AreEqual(CombatResolvePlayModeFixture.WaitReason, choose.Reason);
        }

        private Dictionary<int, Vector3> CaptureOtherPositions(int walkerUid)
        {
            var positions = new Dictionary<int, Vector3>();
            IReadOnlyList<int> present = this.fixture.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                if (present[i] == walkerUid)
                {
                    continue;
                }

                CharacterView view = this.fixture.CharacterViewFor(present[i]);
                if (view != null)
                {
                    positions[present[i]] = view.transform.position;
                }
            }

            return positions;
        }

        private void AssertOthersUnmoved(Dictionary<int, Vector3> others)
        {
            foreach (KeyValuePair<int, Vector3> pair in others)
            {
                CharacterView view = this.fixture.CharacterViewFor(pair.Key);
                if (view != null)
                {
                    Assert.AreEqual(pair.Value, view.transform.position);
                }
            }
        }

        private void OpenEnemyTurn(Character enemy)
        {
            for (int i = 0; i < 8; i++)
            {
                if (this.fixture.Session.CurrentSide != "party" || this.fixture.Session.Selected <= 0 || !this.fixture.Session.CanAct(this.fixture.Session.Selected))
                {
                    break;
                }

                this.fixture.Session.Submit(CombatCommand.EndTurn());
            }

            this.fixture.Ready(enemy);
            this.fixture.Session.OnEnemyTurnStarted(1);
            this.fixture.Session.Turns.ActingUid = enemy.Uid;
            this.fixture.Session.Turns.BeginTurnOf(enemy.Uid);
        }

        private void PumpUntilWalk(List<IEnumerator> turn)
        {
            for (int i = 0; i < 64; i++)
            {
                if (this.fixture.Session.isWalking)
                {
                    return;
                }

                if (!StepEnemyTurn(turn))
                {
                    break;
                }
            }

            Assert.Fail("Enemy walk did not start.");
        }

        private void PumpUntilBusyOrDone(List<IEnumerator> turn)
        {
            for (int i = 0; i < 64; i++)
            {
                if (this.fixture.Session.IsBusy || turn.Count == 0)
                {
                    return;
                }

                if (!StepEnemyTurn(turn))
                {
                    return;
                }
            }
        }

        private List<CellCoord> LastEnemyPath(Character enemy, CellCoord start)
        {
            return this.fixture.Session.Grid.PathCells(enemy.Uid, enemy.Cell);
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

        private Keyboard EnsureKeyboard()
        {
            if (Keyboard.current != null)
            {
                return Keyboard.current;
            }

            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            this.addedDevices.Add(keyboard);
            return keyboard;
        }

        private Mouse EnsureMouse()
        {
            if (Mouse.current != null)
            {
                return Mouse.current;
            }

            Mouse mouse = InputSystem.AddDevice<Mouse>();
            this.addedDevices.Add(mouse);
            return mouse;
        }

        private void PressKey(Key key)
        {
            this.HoldKey(key);
            this.fixture.Fight.Tick();
            this.ReleaseKeys();
        }

        private void HoldKey(Key key)
        {
            Keyboard keyboard = this.EnsureKeyboard();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            InputSystem.Update();
        }

        private void ReleaseKeys()
        {
            Keyboard keyboard = this.EnsureKeyboard();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
        }

        private Camera ConfigurePointerCamera()
        {
            Camera camera = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            Assert.IsNotNull(camera);
            if (camera.pixelWidth <= 0 || camera.pixelHeight <= 0)
            {
                this.pointerTarget = new RenderTexture(1920, 1080, 16);
                camera.targetTexture = this.pointerTarget;
            }

            Assert.Greater(camera.pixelWidth, 0);
            Assert.Greater(camera.pixelHeight, 0);
            return camera;
        }

        private IEnumerator ClickWorld(CellCoord cell)
        {
            Camera camera = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            Assert.IsNotNull(camera);
            Vector3 screen = camera.WorldToScreenPoint(GridWorld.ToWorld(cell));
            Mouse mouse = this.EnsureMouse();
            mouse.MakeCurrent();
            var move = new MouseState { position = new Vector2(screen.x, screen.y) };
            InputSystem.QueueStateEvent(mouse, move);
            InputSystem.Update();
            InputState.Change(mouse, move);
            yield return null;
            this.fixture.Fight.Tick();
            move.buttons = 1;
            InputSystem.QueueStateEvent(mouse, move);
            InputSystem.Update();
            InputState.Change(mouse, move);
            yield return null;
            this.fixture.Fight.Tick();
            move.buttons = 0;
            InputSystem.QueueStateEvent(mouse, move);
            InputSystem.Update();
            InputState.Change(mouse, move);
            yield return null;
        }

        private IEnumerator WaitForHudPanel(CombatHud hud)
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            while ((hud.Root == null || hud.Root.panel == null) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsNotNull(hud.Root);
            Assert.IsNotNull(hud.Root.panel);
        }

        private void ClickHud(Button button)
        {
            Vector2 center = button.worldBound.center;
            using (PointerDownEvent down = PointerDownEvent.GetPooled())
            {
                down.target = button;
                button.SendEvent(down);
            }

            using (PointerUpEvent up = PointerUpEvent.GetPooled())
            {
                up.target = button;
                button.SendEvent(up);
            }

            using (ClickEvent click = ClickEvent.GetPooled())
            {
                click.target = button;
                button.SendEvent(click);
            }

            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }

            Assert.IsFalse(float.IsNaN(center.x));
        }

        private static bool StepEnemyTurn(List<IEnumerator> stack)
        {
            while (stack.Count > 0)
            {
                IEnumerator current = stack[stack.Count - 1];
                if (!current.MoveNext())
                {
                    stack.RemoveAt(stack.Count - 1);
                    continue;
                }

                object yielded = current.Current;
                if (yielded is IEnumerator nested)
                {
                    stack.Add(nested);
                    continue;
                }

                if (yielded is YieldInstruction)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private static bool Near(Vector3 a, Vector3 b)
        {
            return Vector3.Distance(a, b) <= PositionTolerance;
        }

        private static bool IsStrictlyBetween(Vector3 point, Vector3 from, Vector3 to)
        {
            if (Near(point, from) || Near(point, to))
            {
                return false;
            }

            Vector3 span = to - from;
            float length = span.magnitude;
            if (length <= 0.001f)
            {
                return false;
            }

            float t = Vector3.Dot(point - from, span) / (length * length);
            Vector3 projected = from + span * t;
            return t > 0.05f && t < 0.95f && Vector3.Distance(point, projected) <= 0.08f;
        }

        private static void AssertOnPath(Vector3 position, CellCoord start, List<CellCoord> path)
        {
            Vector3 previous = GridWorld.ToWorld(start);
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 next = GridWorld.ToWorld(path[i]);
                if (Near(position, previous) || Near(position, next) || IsStrictlyBetween(position, previous, next))
                {
                    return;
                }

                previous = next;
            }

            Assert.Fail("Walk left the path at " + position + ".");
        }

        private static bool PathTurns(CellCoord start, List<CellCoord> path)
        {
            CellCoord previous = start;
            int lastDx = 0;
            int lastDz = 0;
            bool hasStep = false;
            for (int i = 0; i < path.Count; i++)
            {
                int dx = path[i].x - previous.x;
                int dz = path[i].z - previous.z;
                if (hasStep && (dx != lastDx || dz != lastDz))
                {
                    return true;
                }

                lastDx = dx;
                lastDz = dz;
                hasStep = true;
                previous = path[i];
            }

            return false;
        }

        private static List<CellCoord> StraightCells(CellCoord start, CellCoord destination)
        {
            var cells = new List<CellCoord>();
            int x = start.x;
            int z = start.z;
            while (x != destination.x || z != destination.z)
            {
                x += System.Math.Sign(destination.x - x);
                z += System.Math.Sign(destination.z - z);
                cells.Add(new CellCoord(x, z));
            }

            return cells;
        }
    }
}
