using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatResolveSettleEditModeTests
    {
        private const string WaitReason = "Wait for the current action";

        [Test]
        public void GivenInvalidAbility_WhenPlayerUsesIt_ThenEncounterStaysIdleAndNothingIsSpent()
        {
            CombatTestWorld world = OpenReadyMageTurn();
            Character mage = world.SelectedCharacter();
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(12, 12));
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;
            int apBefore = mage.Ap;
            int healthBefore = bruiser.Health;
            int abilityUsed = 0;
            world.Session.AbilityUsed += _ => abilityUsed++;

            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);

            Assert.IsFalse(result.isOk);
            Assert.AreEqual(0, abilityUsed);
            Assert.IsFalse(world.Session.IsBusy);
            Assert.AreEqual(manaBefore, mage.Mana);
            Assert.AreEqual(apBefore, mage.Ap);
            Assert.AreEqual(healthBefore, bruiser.Health);
        }

        [Test]
        public void GivenChosenAbilityDuringTargeting_WhenPlayerCancels_ThenControlReturnsAndActionIsNotSpent()
        {
            CombatTestWorld world = OpenReadyMageTurn();
            Character mage = world.SelectedCharacter();
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            int manaBefore = mage.Mana;
            int apBefore = mage.Ap;
            world.Session.Submit(CombatCommand.ChooseAbility(fireball));
            Assert.AreEqual(fireball, world.Session.Pending);

            CombatCommandResult cancelled = world.Session.Submit(CombatCommand.Cancel());

            Assert.IsTrue(cancelled.IsOk, cancelled.Reason);
            Assert.AreEqual(-1, world.Session.Pending);
            Assert.AreEqual(manaBefore, mage.Mana);
            Assert.AreEqual(apBefore, mage.Ap);
            Assert.IsFalse(world.Session.IsBusy);
        }

        [Test]
        public void GivenUnresolvedAbility_WhenAnotherAbilityOrMoveIsAttempted_ThenActionIsRejected()
        {
            CombatTestWorld world = OpenBusyAfterPlayerAbility();
            Character mage = world.SelectedCharacter();
            Character bruiser = world.Enemy("skirmish_bruiser");
            int healthBefore = bruiser.Health;
            int apBefore = mage.Ap;
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            CellCoord destination = FirstReachableCell(world, mage.Uid);

            AbilityResult second = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);
            MoveResult moved = world.Session.TryMove(mage.Uid, destination);

            Assert.IsFalse(second.isOk);
            Assert.AreEqual(WaitReason, second.fail);
            Assert.IsFalse(moved.isOk);
            Assert.AreEqual(WaitReason, moved.fail);
            Assert.AreEqual(healthBefore, bruiser.Health);
            Assert.AreEqual(apBefore, mage.Ap);
            Assert.IsTrue(world.Session.IsBusy);
        }

        [Test]
        public void GivenBusyResolve_WhenAnotherPartyMemberTriesToAct_ThenEncounterRejectsTheAction()
        {
            CombatTestWorld world = OpenPartyTurnWithTwoReadyMembers();
            Character acting = world.SelectedCharacter();
            Character other = OtherReadyPartyMember(world, acting.Uid);
            Assert.IsNotNull(other);
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(acting, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(4, 4));
            world.Ready(acting);
            int attack = world.AbilityIndex(acting, "attack");
            AbilityResult hit = world.Session.TryAbility(acting.Uid, attack, bruiser.Cell);
            Assert.IsTrue(hit.isOk, hit.fail);
            int selectedBefore = world.Session.Selected;
            int otherAp = other.Ap;
            int otherIndex = world.Session.PartyMemberUids.IndexOf(other.Uid);

            world.Session.Submit(CombatCommand.PartyClicked(otherIndex));
            CombatCommandResult choose = world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex(other, "attack")));
            MoveResult moved = world.Session.TryMove(other.Uid, FirstReachableCell(world, other.Uid));

            Assert.AreEqual(selectedBefore, world.Session.Selected);
            Assert.IsFalse(choose.IsOk);
            Assert.AreEqual(WaitReason, choose.Reason);
            Assert.IsFalse(moved.isOk);
            Assert.AreEqual(otherAp, other.Ap);
        }

        [Test]
        public void GivenSettledAbility_WhenNextMoveBegins_ThenDuplicateFinishResolveDoesNotClearWalk()
        {
            CombatTestWorld world = OpenBusyAfterPlayerAbility();
            Character mage = world.SelectedCharacter();
            world.Session.FinishResolve();
            Assert.IsFalse(world.Session.IsBusy);
            MoveResult moved = world.Session.TryMove(mage.Uid, FirstReachableCell(world, mage.Uid));
            Assert.IsTrue(moved.isOk, moved.fail);
            Assert.IsTrue(world.Session.isWalking);

            world.Session.FinishResolve();

            Assert.IsTrue(world.Session.isWalking);
            Assert.IsTrue(world.Session.IsBusy);
            world.Session.FinishWalk();
            Assert.IsFalse(world.Session.IsBusy);
        }

        [Test]
        public void GivenEditModeAbilityResolve_WhenTestSettlesResolve_ThenContinuationCompletesWithoutCoroutine()
        {
            AssertEditModeSettle("hit", false);
            AssertEditModeSettle("kill", false);
            AssertEditModeSettle("final", false);
            AssertEditModeSettle("area", false);
            AssertEditModeSettle("miss", false);
            AssertEditModeSettle("teleport", false);
            AssertEditModeSettle("hit", true);
            AssertEditModeSettle("kill", true);
            AssertEditModeSettle("final", true);
            AssertEditModeSettle("area", true);
            AssertEditModeSettle("miss", true);
            AssertEditModeSettle("teleport", true);
        }

        [Test]
        public void GivenPlaytestSessionAbility_WhenTheSessionSettles_ThenBusyIsClearWithoutAUnityCoroutine()
        {
            var session = new CombatPlaytestSession();
            session.Start(7);
            CharacterSnapshot target = PrepareLegalTargetedAbility(session);
            CombatLegalAction ability = FirstLegalTargetedAbility(session.Snapshot());
            session.ChooseAbility(ability.Index);
            session.Hover(target.Cell);
            CombatCommandResult confirmed = session.Confirm();
            Assert.IsTrue(confirmed.IsOk, confirmed.Reason);
            Assert.IsTrue(session.Snapshot().IsBusy);

            session.Settle();

            Assert.IsFalse(session.Snapshot().IsBusy);
            Assert.Greater(session.Transcript.Entries.Count, 0);
            CombatPlaytestTranscriptEntry last = session.Transcript.Entries[session.Transcript.Entries.Count - 1];
            Assert.IsTrue(last.DidSettle);
            Assert.IsNotNull(last.Snapshot);
            Assert.IsFalse(last.Snapshot.IsBusy);
            CellCoord destination = FirstReachableSnapshotCell(session.Snapshot());
            session.Hover(destination);
            CombatCommandResult moved = session.Confirm();
            Assert.IsTrue(moved.IsOk, moved.Reason);
        }

        private static void AssertEditModeSettle(string variant, bool useSettlePresentation)
        {
            CombatTestWorld world = OpenReadyMageTurn();
            Character mage = world.SelectedCharacter();
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            AbilityResult result;
            if (variant == "miss")
            {
                world.Place(bruiser, new CellCoord(12, 12));
                int fireball = world.AbilityIndex(mage, "s3_fireball");
                result = world.Session.TryAbility(mage.Uid, fireball, new CellCoord(5, 4));
            }
            else if (variant == "teleport")
            {
                Character nyx = world.SelectActingPartyMember("nyx");
                world.Place(nyx, new CellCoord(3, 5));
                int shadowstep = world.AbilityIndex(nyx, "s3_shadowstep");
                result = world.Session.TryAbility(nyx.Uid, shadowstep, new CellCoord(4, 5));
            }
            else if (variant == "area")
            {
                int fireball = world.AbilityIndex(mage, "s3_fireball");
                result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);
            }
            else
            {
                if (variant == "kill" || variant == "final")
                {
                    bruiser.SetHealth(1);
                }

                if (variant == "final")
                {
                    DefeatOtherEnemies(world, bruiser.Uid);
                }

                int fireball = world.AbilityIndex(mage, "s3_fireball");
                result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);
            }

            Assert.IsTrue(result.isOk, result.fail);
            Assert.IsTrue(world.Session.IsBusy);

            if (useSettlePresentation)
            {
                world.Session.SettlePresentation();
            }
            else
            {
                world.Session.FinishResolve();
            }

            Assert.IsFalse(world.Session.IsBusy);
            Assert.IsFalse(world.Session.IsPlayerLocked);
            if (variant == "final")
            {
                Assert.IsTrue(world.Session.isOver);
                Assert.IsTrue(world.Session.Outcome().IsVictory);
            }
        }

        private static CombatTestWorld OpenReadyMageTurn()
        {
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            world.SelectActingPartyMember("alden");
            return world;
        }

        private static CombatTestWorld OpenBusyAfterPlayerAbility()
        {
            CombatTestWorld world = OpenReadyMageTurn();
            Character mage = world.SelectedCharacter();
            Character bruiser = world.Enemy("skirmish_bruiser");
            world.Place(mage, new CellCoord(2, 4));
            world.Place(bruiser, new CellCoord(5, 4));
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            AbilityResult result = world.Session.TryAbility(mage.Uid, fireball, bruiser.Cell);
            Assert.IsTrue(result.isOk, result.fail);
            return world;
        }

        private static CombatTestWorld OpenPartyTurnWithTwoReadyMembers()
        {
            var world = new CombatTestWorld("ridge_watch");
            world.OpenCombat();
            for (int step = 0; step < 16; step++)
            {
                int readyCount = 0;
                for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
                {
                    int uid = world.Session.PartyMemberUids[i];
                    if (world.Session.CanAct(uid))
                    {
                        world.Ready(world.Session.Characters[uid]);
                        readyCount++;
                    }
                }

                if (readyCount >= 2 && world.Session.Selected > 0)
                {
                    return world;
                }

                if (world.Session.Selected > 0 && world.Session.CanAct(world.Session.Selected))
                {
                    world.Session.EndTurn();
                }

                world.Session.AdvanceToNextGroup();
            }

            Assert.Fail("Two Party members could not act.");
            return world;
        }

        private static Character OtherReadyPartyMember(CombatTestWorld world, int actingUid)
        {
            for (int i = 0; i < world.Session.PartyMemberUids.Count; i++)
            {
                int uid = world.Session.PartyMemberUids[i];
                if (uid != actingUid && world.Session.CanAct(uid))
                {
                    return world.Session.Characters[uid];
                }
            }

            return null;
        }

        private static CellCoord FirstReachableCell(CombatTestWorld world, int uid)
        {
            foreach (System.Collections.Generic.KeyValuePair<CellCoord, int> reachable in world.Grid.Reachable(uid))
            {
                if (reachable.Value > 0)
                {
                    return reachable.Key;
                }
            }

            Assert.Fail("No reachable Cell.");
            return CellCoord.None;
        }

        private static void DefeatOtherEnemies(CombatTestWorld world, int keepUid)
        {
            var present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy" && present[i] != keepUid)
                {
                    world.Session.Characters[present[i]].SetHealth(0);
                    world.Session.OnDefeated(present[i]);
                }
            }
        }

        private static CharacterSnapshot PrepareLegalTargetedAbility(CombatPlaytestSession session)
        {
            for (int step = 0; step < 24; step++)
            {
                CombatEncounterSnapshot snapshot = session.Snapshot();
                CombatLegalAction ability = FirstLegalTargetedAbility(snapshot);
                if (ability != null)
                {
                    CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
                    for (int i = 0; i < snapshot.Characters.Count; i++)
                    {
                        CharacterSnapshot enemy = snapshot.Characters[i];
                        if (enemy == null || enemy.Side != "enemy" || !enemy.IsAlive || selected == null)
                        {
                            continue;
                        }

                        int distance = System.Math.Abs(enemy.Cell.x - selected.Cell.x) + System.Math.Abs(enemy.Cell.z - selected.Cell.z);
                        if (distance <= 6)
                        {
                            return enemy;
                        }
                    }
                }

                CharacterSnapshot firstEnemy = null;
                for (int i = 0; i < snapshot.Characters.Count; i++)
                {
                    CharacterSnapshot enemy = snapshot.Characters[i];
                    if (enemy != null && enemy.Side == "enemy" && enemy.IsAlive)
                    {
                        firstEnemy = enemy;
                        break;
                    }
                }

                if (firstEnemy == null)
                {
                    break;
                }

                CharacterSnapshot actor = snapshot.Character(snapshot.Selected);
                CellCoord stepCell = CellCoord.None;
                if (actor != null)
                {
                    int best = int.MaxValue;
                    for (int x = 0; x < 16; x++)
                    {
                        for (int z = 0; z < 16; z++)
                        {
                            var cell = new CellCoord(x, z);
                            int walk = System.Math.Abs(cell.x - actor.Cell.x) + System.Math.Abs(cell.z - actor.Cell.z);
                            int toward = System.Math.Abs(cell.x - firstEnemy.Cell.x) + System.Math.Abs(cell.z - firstEnemy.Cell.z);
                            if (walk == 1 && toward < best)
                            {
                                best = toward;
                                stepCell = cell;
                            }
                        }
                    }
                }

                if (stepCell == CellCoord.None)
                {
                    session.EndTurn();
                    session.Settle();
                    continue;
                }

                session.Hover(stepCell);
                CombatCommandResult moved = session.Confirm();
                if (moved.IsOk)
                {
                    session.Settle();
                }
                else
                {
                    session.EndTurn();
                    session.Settle();
                }
            }

            Assert.Fail("Playtest session could not reach a legal targeted Ability.");
            return null;
        }

        private static CombatLegalAction FirstLegalTargetedAbility(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                CombatLegalAction action = snapshot.LegalActions[i];
                if (action.IsLegal && action.Target != TargetKind.Self)
                {
                    return action;
                }
            }

            Assert.Fail("No legal targeted Ability.");
            return default;
        }

        private static CellCoord FirstReachableSnapshotCell(CombatEncounterSnapshot snapshot)
        {
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            Assert.IsNotNull(selected);
            return new CellCoord(selected.Cell.x + 1, selected.Cell.z);
        }
    }
}
