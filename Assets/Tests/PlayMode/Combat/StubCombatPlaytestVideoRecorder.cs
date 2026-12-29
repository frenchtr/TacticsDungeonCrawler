using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Presentation.Combat;

namespace Tactics.Tests.PlayMode.Combat
{
    /// <summary>
    /// PlayMode recorder that encodes a synthetic VP8 WebM with ffmpeg.
    /// </summary>
    public sealed class StubCombatPlaytestVideoRecorder : ICombatPlaytestVideoRecorder
    {
        private string clipPath;
        private bool recording;
        private bool finalized;
        private int startDelayFrames;
        private int framesUntilActive;
        private float startedAt;
        private int startedFrame;

        public bool FailToStart { get; set; }

        public bool FailDuringAction { get; set; }

        public bool FinalizeEmpty { get; set; }

        public bool CanWrite { get; set; } = true;

        public bool HoldFinalization { get; set; }

        public int StartCount { get; private set; }

        public int StopCount { get; private set; }

        public string LastClipPath { get; private set; }

        public string LastCaptureSource { get; private set; }

        public float LastDurationSeconds { get; private set; }

        public int ForcedFrames { get; set; }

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

        public int LastEncodedFrames { get; private set; }

        public int CapturedFrameCount
        {
            get
            {
                this.RefreshCapturedFrames();
                return this.capturedFrameCount;
            }
        }

        public int CapturedFrameCountAtConfirm { get; private set; } = -1;

        public int CapturedFrameCountAtStop { get; private set; } = -1;

        private int capturedFrameCount;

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
            this.startedAt = UnityEngine.Time.realtimeSinceStartup;
            this.startedFrame = UnityEngine.Time.frameCount;
            if (this.FailToStart)
            {
                this.recording = false;
                throw new InvalidOperationException(CombatPlaytestRecordingReasons.RecorderFailedToStart);
            }

            this.recording = this.framesUntilActive <= 0;
            this.capturedFrameCount = 0;
            this.CapturedFrameCountAtConfirm = -1;
            this.CapturedFrameCountAtStop = -1;
        }

        public void NoteConfirmSubmitted()
        {
            this.CapturedFrameCountAtConfirm = this.CapturedFrameCount;
        }

        public void Tick()
        {
            if (this.FailDuringAction && this.recording && UnityEngine.Time.frameCount - this.startedFrame >= 3)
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

            this.RefreshCapturedFrames();
        }

        private void RefreshCapturedFrames()
        {
            if (!this.recording)
            {
                return;
            }

            int elapsedFrames = UnityEngine.Time.frameCount - this.startedFrame;
            if (elapsedFrames > this.capturedFrameCount)
            {
                this.capturedFrameCount = elapsedFrames;
            }
        }

        public void ReleaseFinalization()
        {
            this.HoldFinalization = false;
            if (this.StopCount > 0)
            {
                this.FinalizeClip();
            }
        }

        public void Stop()
        {
            this.StopCount++;
            this.RefreshCapturedFrames();
            this.CapturedFrameCountAtStop = this.capturedFrameCount;
            this.recording = false;
            if (this.HoldFinalization)
            {
                return;
            }

            this.FinalizeClip();
        }

        private void FinalizeClip()
        {
            this.finalized = true;
            if (this.FinalizeEmpty || string.IsNullOrEmpty(this.clipPath))
            {
                return;
            }

            int frames = UnityEngine.Time.frameCount - this.startedFrame;
            if (this.ForcedFrames > frames)
            {
                frames = this.ForcedFrames;
            }
            if (frames < 1)
            {
                frames = 1;
            }

            this.LastDurationSeconds = frames / (float)CombatPlaytestRecordingBundle.StubFrameRate;
            this.LastEncodedFrames = frames;
            EncodeVp8Webm(this.clipPath, frames);
        }

        public static void EncodeVp8Webm(string clipPath, int frames)
        {
            string folder = Path.GetDirectoryName(clipPath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            if (frames < 1)
            {
                frames = 1;
            }

            string duration = (frames / (float)CombatPlaytestRecordingBundle.StubFrameRate).ToString("0.###", CultureInfo.InvariantCulture);
            ProcessStartInfo start = new ProcessStartInfo
            {
                FileName = "ffmpeg",
                Arguments = "-y -f lavfi -i testsrc=size=64x64:rate=30:duration=" + duration
                    + " -frames:v " + frames.ToString(CultureInfo.InvariantCulture)
                    + " -c:v libvpx -b:v 200k -an \"" + clipPath + "\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process process = Process.Start(start))
            {
                if (process == null)
                {
                    throw new InvalidOperationException("ffmpeg is required to stub-encode a VP8 WebM clip.");
                }

                process.StandardOutput.ReadToEnd();
                process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0 || !File.Exists(clipPath) || new FileInfo(clipPath).Length <= 0)
                {
                    throw new InvalidOperationException("Stub encoder failed to write a VP8 WebM clip.");
                }
            }
        }
    }
}
