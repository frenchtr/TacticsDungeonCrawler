using System;
using System.Collections;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Developer-facing session that opens a seeded Combat Encounter, submits HUD commands, and settles presentation.
    /// </summary>
    public sealed class CombatPlaytestSession
    {
        public const string RidgeWatchEncounterId = "ridge_watch";

        private const int ContinuationGuard = 64;
        private const int EnemyTurnPumpGuard = 256;

        private CombatSession session;
        private GameCatalog catalog;
        private CombatPlaytestTranscriptEntry pendingBusyEntry;

        public int Seed { get; private set; }

        public CombatPlaytestTranscript Transcript { get; private set; }

        public void Start(int seed)
        {
            if (this.session != null)
            {
                throw new InvalidOperationException("Combat playtest session has already started.");
            }

            this.Seed = seed;
            this.catalog = new GameCatalog();
            System.Random random = new System.Random(seed);
            CombatRandom combatRandom = new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive));
            IEncounterTemplate encounter = CatalogFind.Encounter(this.catalog, RidgeWatchEncounterId);
            this.session = new CombatSession(
                encounter,
                new CombatRules(),
                0f,
                this.catalog,
                combatRandom,
                CombatPlaytestParty.CreateOutfitted(this.catalog));
            this.session.Build();
            this.session.StartTurns();
            this.ContinueUntilPartyCanAct();
            CombatEncounterSnapshot opening = this.session.EncounterSnapshot();
            this.Transcript = new CombatPlaytestTranscript(seed, opening);
        }

        public CombatEncounterSnapshot Snapshot()
        {
            this.RequireStarted();
            return this.session.EncounterSnapshot();
        }

        public CombatCommandResult Select(int uid)
        {
            return this.Submit(CombatCommand.Select(uid), string.Empty);
        }

        public CombatCommandResult ChooseAbility(int index)
        {
            return this.Submit(CombatCommand.ChooseAbility(index), string.Empty);
        }

        public CombatCommandResult Hover(CellCoord cell)
        {
            return this.Submit(CombatCommand.Hover(cell), string.Empty);
        }

        public CombatCommandResult HoverAction(int index)
        {
            return this.Submit(CombatCommand.HoverAction(index), string.Empty);
        }

        public CombatCommandResult Confirm()
        {
            return this.Submit(CombatCommand.Confirm(), string.Empty);
        }

        public CombatCommandResult Cancel()
        {
            return this.Submit(CombatCommand.Cancel(), string.Empty);
        }

        public CombatCommandResult UseItem(string itemId)
        {
            this.RequireStarted();
            IItemTemplate item = string.IsNullOrEmpty(itemId) ? null : CatalogFind.Item(this.catalog, itemId);
            CombatCommand command = CombatCommand.UseItem(this.session.Selected, item);
            return this.Submit(command, itemId ?? string.Empty);
        }

        public CombatCommandResult EndTurn()
        {
            return this.Submit(CombatCommand.EndTurn(), string.Empty);
        }

        public void Settle()
        {
            this.RequireStarted();
            bool wasBusy = this.session.IsBusy;
            this.SettleBusyPresentation();
            if (this.pendingBusyEntry != null)
            {
                this.pendingBusyEntry.RecordSettledSnapshot(this.session.EncounterSnapshot(), wasBusy);
                this.pendingBusyEntry = null;
            }
        }

        private CombatCommandResult Submit(CombatCommand command, string itemId)
        {
            this.RequireStarted();
            CombatCommandResult result = this.session.Submit(command);
            bool leftBusy = this.session.IsBusy;
            CombatPlaytestTranscriptEntry entry = new CombatPlaytestTranscriptEntry(
                command.Kind,
                command.Uid,
                command.Index,
                command.Cell,
                itemId,
                result.IsOk,
                result.Reason,
                false,
                leftBusy ? this.session.EncounterSnapshot() : null);
            this.Transcript.Add(entry);
            if (leftBusy)
            {
                this.pendingBusyEntry = entry;
                return result;
            }

            if (command.Kind == CombatCommandKind.EndTurn && result.IsOk)
            {
                this.ContinueUntilPartyCanAct();
            }

            entry.RecordSettledSnapshot(this.session.EncounterSnapshot(), false);
            return result;
        }

        private void ContinueUntilPartyCanAct()
        {
            for (int step = 0; step < ContinuationGuard; step++)
            {
                if (this.session.isOver)
                {
                    return;
                }

                this.SettleBusyPresentation();
                CombatEncounterSnapshot snapshot = this.session.EncounterSnapshot();
                if (snapshot.CurrentSide == "party" && snapshot.ReadyUids.Count > 0)
                {
                    return;
                }

                if (snapshot.CurrentSide == "enemy")
                {
                    this.RunAndSettleCurrentEnemyGroup();
                    if (this.session.isOver)
                    {
                        return;
                    }
                }

                this.session.AdvanceToNextGroup();
            }

            throw new InvalidOperationException("Combat playtest session could not reach a playable Party Turn.");
        }

        private void RunAndSettleCurrentEnemyGroup()
        {
            IReadOnlyList<int> alive = this.session.AliveInCurrentGroup();
            for (int i = 0; i < alive.Count; i++)
            {
                int uid = alive[i];
                if (!this.session.Characters.TryGetValue(uid, out var character) || character == null || !character.IsAlive)
                {
                    continue;
                }

                this.session.Turns.ActingUid = uid;
                this.PumpEnemyTurnSettlingBusy(uid);
                if (this.session.CheckEnd())
                {
                    this.session.Turns.ActingUid = 0;
                    return;
                }
            }

            this.session.Turns.ActingUid = 0;
        }

        private void PumpEnemyTurnSettlingBusy(int uid)
        {
            List<IEnumerator> turn = new List<IEnumerator> { this.session.Ai.TakeTurn(uid) };
            for (int step = 0; step < EnemyTurnPumpGuard; step++)
            {
                if (this.session.IsBusy)
                {
                    this.SettleBusyPresentation();
                }

                if (!this.StepEnemyTurn(turn))
                {
                    this.SettleBusyPresentation();
                    return;
                }
            }

            throw new InvalidOperationException("Enemy Turn did not finish during Combat playtest.");
        }

        private bool StepEnemyTurn(List<IEnumerator> stack)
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

                if (yielded is UnityEngine.YieldInstruction)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void SettleBusyPresentation()
        {
            if (this.session.isWalking)
            {
                this.session.FinishWalk();
            }

            if (this.session.isResolving)
            {
                this.session.FinishResolve();
            }
        }

        private void RequireStarted()
        {
            if (this.session == null)
            {
                throw new InvalidOperationException("Combat playtest session must start before reading the Encounter snapshot.");
            }
        }
    }
}
