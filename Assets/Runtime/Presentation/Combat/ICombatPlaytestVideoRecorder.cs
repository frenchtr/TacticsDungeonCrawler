namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Seam for Game View movie recording used by Combat playtest.
    /// </summary>
    public interface ICombatPlaytestVideoRecorder
    {
        bool IsAvailable(out string reason);

        bool CanWriteClip(string clipPath, out string reason);

        void Start(string clipPath);

        bool IsRecording { get; }

        void Stop();

        bool IsFinalized { get; }

        string CaptureSource { get; }

        int LastEncodedFrames { get; }

        int CapturedFrameCount { get; }
    }
}
