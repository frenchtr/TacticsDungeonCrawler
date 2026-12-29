using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatPlaytestCaptureTests
    {
        [Test]
        public void GivenANamedCombatBeatAndAnEncounterSnapshot_WhenCapturePairingIsRecorded_ThenTheStillNameAndSnapshotBelongToThatBeat()
        {
            // Given
            CombatPlaytestSession session = new CombatPlaytestSession();
            session.Start(7);
            CombatEncounterSnapshot snapshot = session.Snapshot();

            // When
            CombatPlaytestCapturePair pair = CombatPlaytestCapturePair.Record(CombatNamedBeat.CombatStart, snapshot);

            // Then
            Assert.AreEqual(CombatNamedBeat.CombatStart, pair.BeatName);
            Assert.AreEqual("combat-start.png", pair.StillFileName);
            Assert.AreEqual("combat-start.snapshot.json", pair.SnapshotFileName);
            Assert.AreSame(snapshot, pair.Snapshot);
        }

        [Test]
        public void GivenFramesHaveNotAdvanced_WhenCaptureIsEvaluated_ThenTheCaptureIsRejected()
        {
            // Given
            int startFrame = 12;

            // When
            CombatPlaytestCaptureResult result = CombatPlaytestFrameProof.Evaluate(startFrame, startFrame);

            // Then
            Assert.IsFalse(result.IsTrusted);
            Assert.AreEqual(CombatPlaytestFrameProof.FramesNotAdvancingReason, result.Reason);
            Assert.AreEqual(string.Empty, result.StillPath);
        }

        [Test]
        public void GivenAChosenAttackAndAHoveredLegalCell_WhenTheSnapshotFileIsWritten_ThenPendingAbilityNamesAttack()
        {
            // Given
            CombatPlaytestSession session = new CombatPlaytestSession();
            session.Start(7);
            CharacterSnapshot target = ReachLegalAttackTarget(session);
            CombatLegalAction attack = FindLegalAttack(session.Snapshot());
            Assert.IsNotNull(attack);
            session.ChooseAbility(attack.Index);
            session.Hover(target.Cell);
            CombatEncounterSnapshot targeting = session.Snapshot();

            // When
            string json = CombatPlaytestSnapshotFile.ToJson(CombatNamedBeat.CombatTargeting, 7, targeting);

            // Then
            Assert.AreEqual(attack.Index, targeting.Pending);
            StringAssert.Contains("\"pendingAbility\":\"" + InnateAbilities.AttackId + "\"", json);
            StringAssert.Contains("\"beat\":\"combat-targeting\"", json);
        }

        private static CombatLegalAction FindLegalAttack(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                CombatLegalAction action = snapshot.LegalActions[i];
                if (action != null && action.IsLegal && action.TemplateId == InnateAbilities.AttackId)
                {
                    return action;
                }
            }

            return null;
        }

        private static CharacterSnapshot ReachLegalAttackTarget(CombatPlaytestSession session)
        {
            for (int step = 0; step < 24; step++)
            {
                CombatEncounterSnapshot snapshot = session.Snapshot();
                CombatLegalAction attack = FindLegalAttack(snapshot);
                CharacterSnapshot target = attack == null ? null : FirstLegalEnemy(session, snapshot, attack);
                if (target != null)
                {
                    return target;
                }

                CharacterSnapshot enemy = FirstEnemy(snapshot);
                if (enemy == null)
                {
                    break;
                }

                CellCoord stepCell = ReachableCellToward(session, snapshot, enemy.Cell);
                if (stepCell == CellCoord.None)
                {
                    break;
                }

                session.Hover(stepCell);
                CombatCommandResult moved = session.Confirm();
                Assert.IsTrue(moved.IsOk, moved.Reason);
                session.Settle();
            }

            Assert.Fail("Seed 7 ridge_watch never reached a legal Attack Cell.");
            return null;
        }

        private static CharacterSnapshot FirstLegalEnemy(
            CombatPlaytestSession session,
            CombatEncounterSnapshot snapshot,
            CombatLegalAction attack)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character == null || character.Side != "enemy" || !character.IsAlive)
                {
                    continue;
                }

                session.ChooseAbility(attack.Index);
                session.Hover(character.Cell);
                CombatForecast forecast = session.Snapshot().ForecastFor(character.Uid);
                session.Cancel();
                if (forecast.DamageMax > 0)
                {
                    return character;
                }
            }

            return null;
        }

        private static CharacterSnapshot FirstEnemy(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null && character.Side == "enemy" && character.IsAlive)
                {
                    return character;
                }
            }

            return null;
        }

        private static CellCoord ReachableCellToward(
            CombatPlaytestSession session,
            CombatEncounterSnapshot snapshot,
            CellCoord target)
        {
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            if (selected == null)
            {
                return CellCoord.None;
            }

            CellCoord best = CellCoord.None;
            int bestDistance = Distance(selected.Cell, target);
            for (int x = 0; x < 16; x++)
            {
                for (int z = 0; z < 16; z++)
                {
                    CellCoord cell = new CellCoord(x, z);
                    if (cell == selected.Cell)
                    {
                        continue;
                    }

                    session.Hover(cell);
                    CombatEncounterSnapshot hovered = session.Snapshot();
                    if (hovered.PreviewSpend <= 0 || hovered.Pending >= 0)
                    {
                        continue;
                    }

                    int distance = Distance(cell, target);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }

            return best;
        }

        private static int Distance(CellCoord from, CellCoord to)
        {
            int dx = from.x - to.x;
            int dz = from.z - to.z;
            if (dx < 0)
            {
                dx = -dx;
            }

            if (dz < 0)
            {
                dz = -dz;
            }

            return dx + dz;
        }
    }
}
