namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Explicit recording refusal and failure reasons.
    /// </summary>
    public static class CombatPlaytestRecordingReasons
    {
        public const string FramesNotAdvancing = "Frames are not advancing.";
        public const string PlayModeNotLive = "Play Mode is not live.";
        public const string Nographics = "A nographics player cannot record a Game View clip.";
        public const string BatchMode = "Batchmode cannot record a Game View clip.";
        public const string NoRecorder = "No recorder is available.";
        public const string CannotWriteClip = "The recorder cannot write the clip output.";
        public const string Overlapping = "A recording is already active.";
        public const string UnsupportedAction = "Only Attack and Move can be recorded.";
        public const string EnemyAction = "Enemy actions cannot be recorded.";
        public const string ConfirmRejected = "The recorded Confirm was rejected.";
        public const string RecorderFailedToStart = "The recorder failed to start.";
        public const string RecorderFailedDuringAction = "The recorder failed during the action.";
        public const string EmptyFinalization = "The recorder finalized no clip output.";
        public const string BundleWriteFailed = "A recording bundle file could not be written.";
        public const string SettleBudgetExpired = "The Encounter snapshot is still busy 15 seconds after Confirm.";
        public const string EncounterTornDown = "The Encounter was torn down during recording.";
        public const string PlayModeEnded = "Play Mode ended during recording.";
        public const string DomainReload = "A domain reload interrupted recording.";
        public const string SessionNotOpen = "Presented Combat playtest must open before recording.";
    }
}
