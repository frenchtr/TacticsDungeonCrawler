using System.Collections.Generic;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Result of playing or replaying a Combat playtest session to a stop.
    /// </summary>
    public sealed class CombatPlaytestFinishResult
    {
        public CombatPlaytestStopReason StopReason { get; }

        public CombatOutcome Outcome { get; }

        public IReadOnlyList<CombatPlaytestPartyRecord> Party { get; }

        public int CommandCount { get; }

        public int Round { get; }

        public bool NoLegalProgressRemained => this.StopReason == CombatPlaytestStopReason.Stuck;

        public string StopDetail { get; }

        public CombatPlaytestFinishResult(
            CombatPlaytestStopReason stopReason,
            CombatOutcome outcome,
            IReadOnlyList<CombatPlaytestPartyRecord> party,
            int commandCount,
            int round,
            string stopDetail)
        {
            this.StopReason = stopReason;
            this.Outcome = outcome;
            this.Party = party ?? System.Array.Empty<CombatPlaytestPartyRecord>();
            this.CommandCount = commandCount;
            this.Round = round;
            this.StopDetail = stopDetail ?? string.Empty;
        }
    }
}
