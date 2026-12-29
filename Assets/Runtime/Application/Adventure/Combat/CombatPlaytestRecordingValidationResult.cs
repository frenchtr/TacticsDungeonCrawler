namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Outcome of checking one recording bundle or a current-run pair.
    /// </summary>
    public sealed class CombatPlaytestRecordingValidationResult
    {
        public bool IsValid { get; }

        public string Reason { get; }

        public int DecodedFrames { get; }

        private CombatPlaytestRecordingValidationResult(bool isValid, string reason, int decodedFrames)
        {
            this.IsValid = isValid;
            this.Reason = reason ?? string.Empty;
            this.DecodedFrames = decodedFrames;
        }

        public static CombatPlaytestRecordingValidationResult Passed(int decodedFrames)
        {
            return new CombatPlaytestRecordingValidationResult(true, string.Empty, decodedFrames);
        }

        public static CombatPlaytestRecordingValidationResult Failed(string reason)
        {
            return new CombatPlaytestRecordingValidationResult(false, reason, 0);
        }
    }
}
