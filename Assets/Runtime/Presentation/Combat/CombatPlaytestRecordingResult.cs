namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Outcome of one Combat playtest recording request.
    /// </summary>
    public sealed class CombatPlaytestRecordingResult
    {
        public bool IsComplete { get; }

        public string Reason { get; }

        public string BundlePath { get; }

        public string BeatName { get; }

        private CombatPlaytestRecordingResult(bool isComplete, string reason, string bundlePath, string beatName)
        {
            this.IsComplete = isComplete;
            this.Reason = reason ?? string.Empty;
            this.BundlePath = bundlePath ?? string.Empty;
            this.BeatName = beatName ?? string.Empty;
        }

        public static CombatPlaytestRecordingResult Completed(string beatName, string bundlePath)
        {
            return new CombatPlaytestRecordingResult(true, string.Empty, bundlePath, beatName);
        }

        public static CombatPlaytestRecordingResult Failed(string reason)
        {
            return new CombatPlaytestRecordingResult(false, reason, string.Empty, string.Empty);
        }
    }
}
