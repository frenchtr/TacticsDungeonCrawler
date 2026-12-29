namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Outcome of one named Combat beat capture.
    /// </summary>
    public sealed class CombatPlaytestCaptureResult
    {
        public bool IsTrusted { get; }
        public string Reason { get; }
        public string BeatName { get; }
        public string StillPath { get; }
        public string SnapshotPath { get; }
        public string CaptureSource { get; }

        private CombatPlaytestCaptureResult(
            bool isTrusted,
            string reason,
            string beatName,
            string stillPath,
            string snapshotPath,
            string captureSource)
        {
            this.IsTrusted = isTrusted;
            this.Reason = reason ?? string.Empty;
            this.BeatName = beatName ?? string.Empty;
            this.StillPath = stillPath ?? string.Empty;
            this.SnapshotPath = snapshotPath ?? string.Empty;
            this.CaptureSource = captureSource ?? string.Empty;
        }

        public static CombatPlaytestCaptureResult Trusted(string beatName, string stillPath, string snapshotPath)
        {
            return new CombatPlaytestCaptureResult(
                true,
                string.Empty,
                beatName,
                stillPath,
                snapshotPath,
                CombatPlaytestFrameProof.CompositedGameViewSource);
        }

        public static CombatPlaytestCaptureResult Rejected(string beatName, string reason)
        {
            return new CombatPlaytestCaptureResult(false, reason, beatName, string.Empty, string.Empty, string.Empty);
        }
    }
}
