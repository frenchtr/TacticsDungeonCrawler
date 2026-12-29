using Tactics.Runtime.Application.Adventure.Combat;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Product and test availability checks for a recording request.
    /// </summary>
    public sealed class CombatPlaytestRecordingAvailability
    {
        public bool IsPlayModeLive { get; set; } = true;

        public bool IsNographics { get; set; }

        public bool IsBatchMode { get; set; }

        public bool BypassGraphicsAndBatchMode { get; set; }

        public bool FramesProven { get; set; }

        public int LastObservedFrameCount { get; set; } = -1;

        public float LastFrameChangeTime { get; set; }

        public void ResetFrameProof()
        {
            this.FramesProven = false;
            this.LastObservedFrameCount = -1;
            this.LastFrameChangeTime = 0f;
        }

        public void MarkFramesProven(ICombatPlaytestRecordingClock clock)
        {
            this.FramesProven = true;
            if (clock != null)
            {
                this.LastObservedFrameCount = clock.FrameCount;
                this.LastFrameChangeTime = clock.Now;
            }
        }

        public void Observe(ICombatPlaytestRecordingClock clock)
        {
            if (clock == null)
            {
                return;
            }

            if (this.LastObservedFrameCount < 0 || clock.FrameCount != this.LastObservedFrameCount)
            {
                this.LastFrameChangeTime = clock.Now;
                if (this.LastObservedFrameCount >= 0 && clock.FrameCount != this.LastObservedFrameCount)
                {
                    this.FramesProven = true;
                }
            }

            this.LastObservedFrameCount = clock.FrameCount;
        }

        public bool FramesAreAdvancing(ICombatPlaytestRecordingClock clock)
        {
            if (!this.FramesProven || clock == null)
            {
                return false;
            }

            if (clock.FrameCount != this.LastObservedFrameCount)
            {
                return true;
            }

            return clock.Now - this.LastFrameChangeTime <= CombatPlaytestCapture.FrameStaleSeconds;
        }

        public bool TryRefuse(ICombatPlaytestRecordingClock clock, ICombatPlaytestVideoRecorder recorder, string clipPath, out string reason)
        {
            if (!this.IsPlayModeLive)
            {
                reason = CombatPlaytestRecordingReasons.PlayModeNotLive;
                return true;
            }

            if (!this.BypassGraphicsAndBatchMode && this.IsNographics)
            {
                reason = CombatPlaytestRecordingReasons.Nographics;
                return true;
            }

            if (!this.BypassGraphicsAndBatchMode && this.IsBatchMode)
            {
                reason = CombatPlaytestRecordingReasons.BatchMode;
                return true;
            }

            this.Observe(clock);
            if (!this.FramesAreAdvancing(clock))
            {
                reason = CombatPlaytestFrameProof.FramesNotAdvancingReason;
                return true;
            }

            if (recorder == null)
            {
                reason = CombatPlaytestRecordingReasons.NoRecorder;
                return true;
            }

            string recorderReason;
            if (!recorder.IsAvailable(out recorderReason))
            {
                reason = string.IsNullOrEmpty(recorderReason) ? CombatPlaytestRecordingReasons.NoRecorder : recorderReason;
                return true;
            }

            if (!string.IsNullOrEmpty(clipPath) && !recorder.CanWriteClip(clipPath, out recorderReason))
            {
                reason = string.IsNullOrEmpty(recorderReason) ? CombatPlaytestRecordingReasons.CannotWriteClip : recorderReason;
                return true;
            }

            reason = string.Empty;
            return false;
        }
    }
}
