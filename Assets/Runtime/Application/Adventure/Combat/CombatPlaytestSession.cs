using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Developer-facing session that opens a seeded Combat Encounter, submits HUD commands, and settles presentation.
    /// </summary>
    public sealed class CombatPlaytestSession
    {
        public const string RidgeWatchEncounterId = "ridge_watch";
        private const int StuckUnchangedCommandLimit = 8;
        private const string ContinuationStuckDetail = "Combat Encounter could not reach a playable Party Turn.";
        private const string NoLegalProgressDetail = "No legal progress remained.";

        private CombatSession session;
        private GameCatalog catalog;
        private CombatPlaytestTranscriptEntry pendingBusyEntry;
        private bool continuationStuck;
        private CombatPlaytestCaps finishCaps;
        private bool isFinishing;
        private string progressFingerprint;
        private int unchangedProgress;
        private bool presented;

        public int Seed { get; private set; }

        public CombatPlaytestTranscript Transcript { get; private set; }

        public bool ContinuationStuck => this.continuationStuck;

        public CombatPlaytestFinishResult LastFinish { get; private set; }

        public CombatSession PresentedSession
        {
            get
            {
                this.RequireStarted();
                return this.session;
            }
        }

        public GameCatalog Catalog
        {
            get
            {
                this.RequireStarted();
                return this.catalog;
            }
        }

        public PartyModel Party
        {
            get
            {
                this.RequireStarted();
                return this.session.Party;
            }
        }

        public void Start(int seed)
        {
            this.BuildSession(seed, false);
            this.session.StartTurns();
            this.ContinueUntilPartyCanAct();
            this.RecordPresentedOpening();
        }

        /// <summary>
        /// Builds a seeded ridge_watch CombatSession without starting Turns.
        /// Play Mode presentation starts Turns through RunFight.
        /// </summary>
        public void PreparePresented(int seed)
        {
            this.BuildSession(seed, true);
        }

        public void RecordPresentedOpening()
        {
            this.RequireStarted();
            CombatEncounterSnapshot opening = this.session.EncounterSnapshot();
            this.Transcript = new CombatPlaytestTranscript(this.Seed, opening);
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
            if (this.presented)
            {
                throw new InvalidOperationException("Presented Combat playtest waits for play presentation to settle.");
            }

            bool wasBusy = this.session.IsBusy;
            this.session.SettlePresentation();
            if (this.pendingBusyEntry != null)
            {
                CombatCommandKind kind = this.pendingBusyEntry.Kind;
                this.pendingBusyEntry.RecordSettledSnapshot(this.session.EncounterSnapshot(), wasBusy);
                this.pendingBusyEntry = null;
                this.RecordProgress(kind);
            }
        }

        public void RecordPlaySettle()
        {
            this.RequireStarted();
            if (this.pendingBusyEntry == null)
            {
                return;
            }

            this.pendingBusyEntry.RecordSettledSnapshot(this.session.EncounterSnapshot(), true);
            this.pendingBusyEntry = null;
        }

        /// <summary>
        /// Plays a scripted policy until Victory, Defeat, Timeout, or Stuck.
        /// </summary>
        public CombatPlaytestFinishResult Play(ICombatPlaytestPolicy policy)
        {
            return this.Play(policy, CombatPlaytestCaps.Default());
        }

        /// <summary>
        /// Plays a scripted policy until Victory, Defeat, Timeout, or Stuck.
        /// </summary>
        public CombatPlaytestFinishResult Play(ICombatPlaytestPolicy policy, CombatPlaytestCaps caps)
        {
            this.RequireStarted();
            if (policy == null)
            {
                throw new InvalidOperationException("Combat playtest Play requires a policy.");
            }

            CombatPlaytestCaps playCaps = caps ?? CombatPlaytestCaps.Default();
            this.BeginFinish(playCaps);

            try
            {
                while (true)
                {
                    this.SettleIfBusy();
                    CombatPlaytestFinishResult stopped = this.EvaluateStop();
                    if (stopped != null)
                    {
                        this.LastFinish = stopped;
                        this.Transcript.RecordFinish(stopped);
                        return stopped;
                    }

                    this.unchangedProgress = 0;
                    policy.SubmitNextAction(this);
                    this.SettleIfBusy();
                }
            }
            finally
            {
                this.EndFinish();
            }
        }

        /// <summary>
        /// Starts a new session from the recorded seed and submits the Command log.
        /// </summary>
        public static CombatPlaytestSession Replay(int seed, CombatPlaytestCommandLog commandLog)
        {
            return Replay(seed, commandLog, CombatPlaytestCaps.Default());
        }

        /// <summary>
        /// Starts a new session from the recorded seed and submits the Command log.
        /// </summary>
        public static CombatPlaytestSession Replay(int seed, CombatPlaytestCommandLog commandLog, CombatPlaytestCaps caps)
        {
            CombatPlaytestSession session = new CombatPlaytestSession();
            session.Start(seed);
            session.LastFinish = session.ReplayCommands(commandLog, caps ?? CombatPlaytestCaps.Default());
            session.Transcript.RecordFinish(session.LastFinish);
            return session;
        }

        public CombatPlaytestFinishResult FinishResult()
        {
            this.RequireStarted();
            CombatEncounterSnapshot snapshot = this.Snapshot();
            if (snapshot.IsOver)
            {
                return this.BuildFinishResult(this.OutcomeStopReason(snapshot), string.Empty);
            }

            if (this.continuationStuck)
            {
                return this.BuildFinishResult(CombatPlaytestStopReason.Stuck, ContinuationStuckDetail);
            }

            if (this.LastFinish != null)
            {
                return this.LastFinish;
            }

            return this.BuildFinishResult(CombatPlaytestStopReason.Stuck, "The Command log ended before the Encounter finished.");
        }

        public CombatPlaytestCommandLog CommandLog()
        {
            this.RequireStarted();
            return CombatPlaytestCommandLog.FromTranscript(this.Transcript);
        }

        private CombatPlaytestFinishResult ReplayCommands(CombatPlaytestCommandLog commandLog, CombatPlaytestCaps caps)
        {
            if (commandLog == null)
            {
                throw new InvalidOperationException("Combat playtest Replay requires a Command log.");
            }

            this.BeginFinish(caps);
            try
            {
                IReadOnlyList<CombatPlaytestLoggedCommand> commands = commandLog.Commands;
                for (int i = 0; i < commands.Count; i++)
                {
                    this.SettleIfBusy();
                    CombatPlaytestFinishResult stopped = this.EvaluateStop();
                    if (stopped != null)
                    {
                        return stopped;
                    }

                    this.SubmitLogged(commands[i]);
                    this.SettleIfBusy();
                    stopped = this.EvaluateStop();
                    if (stopped != null)
                    {
                        return stopped;
                    }
                }

                this.SettleIfBusy();
                CombatPlaytestFinishResult finished = this.EvaluateStop();
                if (finished != null)
                {
                    return finished;
                }

                return this.FinishResult();
            }
            finally
            {
                this.EndFinish();
            }
        }

        private CombatCommandResult SubmitLogged(CombatPlaytestLoggedCommand command)
        {
            switch (command.Kind)
            {
                case CombatCommandKind.Select:
                    return this.Select(command.Uid);
                case CombatCommandKind.ChooseAbility:
                    return this.ChooseAbility(command.Index);
                case CombatCommandKind.Hover:
                    return this.Hover(command.Cell);
                case CombatCommandKind.HoverAction:
                    return this.HoverAction(command.Index);
                case CombatCommandKind.Confirm:
                    return this.Confirm();
                case CombatCommandKind.Cancel:
                    return this.Cancel();
                case CombatCommandKind.UseItem:
                    return this.UseItem(command.ItemId);
                case CombatCommandKind.EndTurn:
                    return this.EndTurn();
                default:
                    throw new InvalidOperationException("Combat playtest Replay cannot submit " + command.Kind + ".");
            }
        }

        private CombatCommandResult Submit(CombatCommand command, string itemId)
        {
            this.RequireStarted();
            if (this.Transcript == null)
            {
                this.RecordPresentedOpening();
            }

            if (this.HasReachedCommandCap())
            {
                return CombatCommandResult.Rejected("Timeout");
            }

            bool wasBusy = this.session.IsBusy;
            CombatCommandResult result = this.session.Submit(command);
            bool isBusyAfterCommand = this.session.IsBusy;
            CombatPlaytestTranscriptEntry entry = new CombatPlaytestTranscriptEntry(
                command.Kind,
                command.Uid,
                command.Index,
                command.Cell,
                itemId,
                result.IsOk,
                result.Reason,
                false,
                isBusyAfterCommand ? this.session.EncounterSnapshot() : null);
            this.Transcript.Add(entry);
            if (!wasBusy && isBusyAfterCommand)
            {
                this.pendingBusyEntry = entry;
                return result;
            }

            if (isBusyAfterCommand)
            {
                return result;
            }

            if (!this.presented && command.Kind == CombatCommandKind.EndTurn && result.IsOk)
            {
                this.ContinueUntilPartyCanAct();
            }

            entry.RecordSettledSnapshot(this.session.EncounterSnapshot(), false);
            this.RecordProgress(command.Kind);
            return result;
        }

        private void ContinueUntilPartyCanAct()
        {
            try
            {
                this.session.ContinueSettledUntilPartyCanAct();
            }
            catch (InvalidOperationException)
            {
                this.continuationStuck = true;
            }
        }

        private void SettleIfBusy()
        {
            if (this.session.IsBusy)
            {
                this.Settle();
            }
        }

        private void BeginFinish(CombatPlaytestCaps caps)
        {
            this.finishCaps = caps;
            this.isFinishing = true;
            this.progressFingerprint = this.ProgressFingerprint();
            this.unchangedProgress = 0;
        }

        private void EndFinish()
        {
            this.isFinishing = false;
            this.finishCaps = null;
        }

        private bool HasReachedCommandCap()
        {
            return this.isFinishing
                && this.finishCaps != null
                && this.Transcript.Entries.Count >= this.finishCaps.CommandCap;
        }

        private void RecordProgress(CombatCommandKind kind)
        {
            if (!this.isFinishing)
            {
                return;
            }

            if (kind == CombatCommandKind.Hover || kind == CombatCommandKind.HoverAction)
            {
                return;
            }

            if (this.session.IsBusy)
            {
                return;
            }

            string currentFingerprint = this.ProgressFingerprint();
            if (currentFingerprint == this.progressFingerprint)
            {
                this.unchangedProgress++;
            }
            else
            {
                this.progressFingerprint = currentFingerprint;
                this.unchangedProgress = 0;
            }
        }

        private CombatPlaytestFinishResult EvaluateStop()
        {
            CombatEncounterSnapshot snapshot = this.Snapshot();
            if (snapshot.IsOver)
            {
                return this.BuildFinishResult(this.OutcomeStopReason(snapshot), string.Empty);
            }

            if (this.continuationStuck)
            {
                return this.BuildFinishResult(CombatPlaytestStopReason.Stuck, ContinuationStuckDetail);
            }

            if (this.unchangedProgress >= StuckUnchangedCommandLimit)
            {
                return this.BuildFinishResult(CombatPlaytestStopReason.Stuck, NoLegalProgressDetail);
            }

            CombatPlaytestCaps caps = this.finishCaps ?? CombatPlaytestCaps.Default();
            if (this.Transcript.Entries.Count >= caps.CommandCap || snapshot.Round >= caps.RoundCap)
            {
                return this.BuildFinishResult(CombatPlaytestStopReason.Timeout, "Timeout");
            }

            return null;
        }

        private CombatPlaytestStopReason OutcomeStopReason(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.Outcome != null && snapshot.Outcome.IsVictory)
            {
                return CombatPlaytestStopReason.Victory;
            }

            return CombatPlaytestStopReason.Defeat;
        }

        private CombatPlaytestFinishResult BuildFinishResult(CombatPlaytestStopReason stopReason, string stopDetail)
        {
            CombatEncounterSnapshot snapshot = this.Snapshot();
            return new CombatPlaytestFinishResult(
                stopReason,
                snapshot.Outcome,
                this.PartyRecords(snapshot),
                this.Transcript.Entries.Count,
                snapshot.Round,
                stopDetail);
        }

        private List<CombatPlaytestPartyRecord> PartyRecords(CombatEncounterSnapshot snapshot)
        {
            List<CombatPlaytestPartyRecord> records = new List<CombatPlaytestPartyRecord>();
            IReadOnlyList<int> partyUids = snapshot.PartyMemberUids;
            if (partyUids == null)
            {
                return records;
            }

            for (int i = 0; i < partyUids.Count; i++)
            {
                CharacterSnapshot character = snapshot.Character(partyUids[i]);
                if (character == null)
                {
                    continue;
                }

                records.Add(new CombatPlaytestPartyRecord(
                    character.Uid,
                    character.Health,
                    character.Mana,
                    character.IsKilled));
            }

            return records;
        }

        private string ProgressFingerprint()
        {
            CombatEncounterSnapshot snapshot = this.Snapshot();
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            builder.Append(snapshot.Round).Append('|');
            builder.Append(snapshot.Pending).Append('|');
            builder.Append(snapshot.IsOver).Append('|');
            if (snapshot.ReadyUids != null)
            {
                for (int i = 0; i < snapshot.ReadyUids.Count; i++)
                {
                    builder.Append(snapshot.ReadyUids[i]).Append(',');
                }
            }

            builder.Append('|');
            if (snapshot.Characters != null)
            {
                for (int i = 0; i < snapshot.Characters.Count; i++)
                {
                    CharacterSnapshot character = snapshot.Characters[i];
                    if (character == null)
                    {
                        continue;
                    }

                    builder.Append(character.Uid).Append(':');
                    builder.Append(character.Health).Append(':');
                    builder.Append(character.Mana).Append(':');
                    builder.Append(character.Ap).Append(':');
                    builder.Append(character.Cell.x).Append(':');
                    builder.Append(character.Cell.z).Append(':');
                    builder.Append(character.IsKilled).Append(';');
                }
            }

            return builder.ToString();
        }

        private void BuildSession(int seed, bool presentedSession)
        {
            if (this.session != null)
            {
                throw new InvalidOperationException("Combat playtest session has already started.");
            }

            this.Seed = seed;
            this.presented = presentedSession;
            this.catalog = new GameCatalog();
            System.Random random = new System.Random(seed);
            CombatRandom combatRandom = new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive));
            IEncounterTemplate encounter = CatalogFind.Encounter(this.catalog, RidgeWatchEncounterId);
            if (encounter == null)
            {
                throw new InvalidOperationException("Combat playtest could not find Encounter " + RidgeWatchEncounterId + ".");
            }

            this.session = new CombatSession(
                encounter,
                new CombatRules(),
                0f,
                this.catalog,
                combatRandom,
                CombatPlaytestParty.CreateOutfitted(this.catalog));
            this.session.Build();
        }

        private void RequireStarted()
        {
            if (this.session == null)
            {
                throw new InvalidOperationException("Combat playtest session must start before submitting a command or reading the Encounter snapshot.");
            }
        }
    }
}
