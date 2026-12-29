using System;
using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Presentation.Combat;

namespace Tactics.Tests.EditMode.Combat
{
    /// <summary>
    /// EditMode recorder that copies committed VP8 WebM fixture bytes.
    /// </summary>
    public sealed class StubCombatPlaytestVideoRecorder : ICombatPlaytestVideoRecorder
    {
        private readonly byte[] fixtureBytes;
        private string clipPath;
        private bool recording;
        private bool finalized;
        private int startDelayFrames;
        private int framesUntilActive;

        public StubCombatPlaytestVideoRecorder(byte[] fixtureBytes)
        {
            this.fixtureBytes = fixtureBytes ?? throw new ArgumentNullException(nameof(fixtureBytes));
        }

        public bool FailToStart { get; set; }

        public bool FailDuringAction { get; set; }

        public bool FinalizeEmpty { get; set; }

        public bool CanWrite { get; set; } = true;

        public int StartCount { get; private set; }

        public int StopCount { get; private set; }

        public string LastClipPath { get; private set; }

        public string LastCaptureSource { get; private set; }

        public bool IsRecording
        {
            get
            {
                this.Tick();
                return this.recording;
            }
        }

        public bool IsFinalized => this.finalized;

        public string CaptureSource => CombatPlaytestFrameProof.CompositedGameViewSource;

        public int LastEncodedFrames => 6;

        public int CapturedFrameCount { get; private set; }

        public void DelayStart(int frames)
        {
            this.startDelayFrames = frames;
        }

        public bool IsAvailable(out string reason)
        {
            reason = string.Empty;
            return true;
        }

        public bool CanWriteClip(string path, out string reason)
        {
            if (!this.CanWrite)
            {
                reason = CombatPlaytestRecordingReasons.CannotWriteClip;
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public void Start(string path)
        {
            this.StartCount++;
            this.LastClipPath = path;
            this.LastCaptureSource = this.CaptureSource;
            this.clipPath = path;
            this.finalized = false;
            this.framesUntilActive = this.startDelayFrames;
            if (this.FailToStart)
            {
                this.recording = false;
                throw new InvalidOperationException(CombatPlaytestRecordingReasons.RecorderFailedToStart);
            }

            this.recording = this.framesUntilActive <= 0;
            this.CapturedFrameCount = this.recording ? 1 : 0;
        }

        public void Tick()
        {
            if (this.FailDuringAction && this.recording)
            {
                this.recording = false;
                return;
            }

            if (!this.recording && this.framesUntilActive > 0)
            {
                this.framesUntilActive--;
                if (this.framesUntilActive <= 0)
                {
                    this.recording = true;
                }
            }

            if (this.recording)
            {
                this.CapturedFrameCount++;
            }
        }

        public void Stop()
        {
            this.StopCount++;
            this.recording = false;
            this.finalized = true;
            if (this.FinalizeEmpty || string.IsNullOrEmpty(this.clipPath))
            {
                return;
            }

            string folder = Path.GetDirectoryName(this.clipPath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllBytes(this.clipPath, this.fixtureBytes);
        }
    }
}
