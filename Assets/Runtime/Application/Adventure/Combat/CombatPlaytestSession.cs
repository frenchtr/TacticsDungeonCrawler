using System;
using Tactics.Runtime.Domain.Catalog;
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

        private CombatSession session;
        private GameCatalog catalog;
        private CombatPlaytestTranscriptEntry pendingBusyEntry;
        private bool presented;

        public int Seed { get; private set; }

        public CombatPlaytestTranscript Transcript { get; private set; }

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
            this.session.ContinueSettledUntilPartyCanAct();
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
                this.pendingBusyEntry.RecordSettledSnapshot(this.session.EncounterSnapshot(), wasBusy);
                this.pendingBusyEntry = null;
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

        private CombatCommandResult Submit(CombatCommand command, string itemId)
        {
            this.RequireStarted();
            if (this.Transcript == null)
            {
                this.RecordPresentedOpening();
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
                this.session.ContinueSettledUntilPartyCanAct();
            }

            entry.RecordSettledSnapshot(this.session.EncounterSnapshot(), false);
            return result;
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
