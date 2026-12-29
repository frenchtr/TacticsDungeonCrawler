using System;
using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Unity Recorder adapter that captures the Game View as a VP8 WebM clip.
    /// </summary>
    [InitializeOnLoad]
    public sealed class RecorderGameViewVideoRecorder : ICombatPlaytestVideoRecorder
    {
        private RecorderController controller;
        private string clipPath;
        private bool started;
        private bool stopped;
        private int lastCapturedFrames;

        static RecorderGameViewVideoRecorder()
        {
            CombatPlaytestVideoRecorderRegistry.Register(new RecorderGameViewVideoRecorder());
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
        }

        public bool IsRecording
        {
            get
            {
                return this.controller != null && this.controller.IsRecording();
            }
        }

        public bool IsFinalized
        {
            get
            {
                if (!this.stopped)
                {
                    return false;
                }

                return !string.IsNullOrEmpty(this.clipPath) && File.Exists(this.clipPath) && new FileInfo(this.clipPath).Length > 0;
            }
        }

        public string CaptureSource => CombatPlaytestFrameProof.CompositedGameViewSource;

        public int LastEncodedFrames => this.lastCapturedFrames;

        public int CapturedFrameCount => this.ReadCapturedFrameCount();

        public bool IsAvailable(out string reason)
        {
            if (!EditorApplication.isPlaying)
            {
                reason = CombatPlaytestRecordingReasons.PlayModeNotLive;
                return false;
            }

            if (Application.isBatchMode)
            {
                reason = CombatPlaytestRecordingReasons.BatchMode;
                return false;
            }

            if (CombatPlaytestCapture.IsNographics())
            {
                reason = CombatPlaytestRecordingReasons.Nographics;
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool CanWriteClip(string path, out string reason)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(folder))
                {
                    reason = CombatPlaytestRecordingReasons.CannotWriteClip;
                    return false;
                }

                Directory.CreateDirectory(folder);
                string probe = Path.Combine(folder, ".write-probe");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                reason = string.Empty;
                return true;
            }
            catch (Exception)
            {
                reason = CombatPlaytestRecordingReasons.CannotWriteClip;
                return false;
            }
        }

        public void Start(string path)
        {
            this.clipPath = path;
            this.started = false;
            this.stopped = false;

            RecorderControllerSettings controllerSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            MovieRecorderSettings movieSettings = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movieSettings.Enabled = true;
            movieSettings.CaptureAudio = false;
            movieSettings.ImageInputSettings = new GameViewInputSettings
            {
                OutputWidth = Screen.width > 0 ? Screen.width : 1280,
                OutputHeight = Screen.height > 0 ? Screen.height : 720
            };
            movieSettings.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.WEBM,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };

            string outputWithoutExtension = path;
            if (outputWithoutExtension.EndsWith(CombatPlaytestRecordingBundle.ClipExtension, StringComparison.OrdinalIgnoreCase))
            {
                outputWithoutExtension = outputWithoutExtension.Substring(
                    0,
                    outputWithoutExtension.Length - CombatPlaytestRecordingBundle.ClipExtension.Length);
            }

            movieSettings.OutputFile = outputWithoutExtension;
            controllerSettings.AddRecorderSettings(movieSettings);
            controllerSettings.SetRecordModeToManual();
            controllerSettings.FrameRate = CombatPlaytestRecordingBundle.StubFrameRate;
            controllerSettings.CapFrameRate = true;

            this.controller = new RecorderController(controllerSettings);
            this.controller.PrepareRecording();
            this.started = this.controller.StartRecording();
            if (!this.started)
            {
                throw new InvalidOperationException(CombatPlaytestRecordingReasons.RecorderFailedToStart);
            }
        }

        public void Stop()
        {
            this.lastCapturedFrames = this.ReadCapturedFrameCount();
            if (this.controller != null)
            {
                this.controller.StopRecording();
            }

            this.stopped = true;
        }

        private int ReadCapturedFrameCount()
        {
            if (this.controller == null)
            {
                return this.lastCapturedFrames;
            }

            System.Reflection.FieldInfo sessionsField = typeof(RecorderController).GetField(
                "m_RecordingSessions",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            RequireRecorderMember(sessionsField, "m_RecordingSessions");

            System.Collections.IEnumerable sessions = sessionsField.GetValue(this.controller) as System.Collections.IEnumerable;
            if (sessions == null)
            {
                return this.lastCapturedFrames;
            }

            int frames = 0;
            foreach (object sessionObject in sessions)
            {
                RecordingSession session = sessionObject as RecordingSession;
                if (session != null && session.recorder != null)
                {
                    System.Reflection.PropertyInfo framesProperty = session.recorder.GetType().GetProperty(
                        "RecordedFramesCount",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    RequireRecorderMember(framesProperty, "RecordedFramesCount");
                    frames += (int)framesProperty.GetValue(session.recorder);
                }
            }

            return frames;
        }

        public static void RequireRecorderMember(object member, string memberName)
        {
            if (member != null)
            {
                return;
            }

            string message = "Unity Recorder member '" + memberName + "' was not found.";
            Debug.LogError(message);
            throw new InvalidOperationException(message);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                CombatPlaytestRecording.InterruptActive(CombatPlaytestRecordingReasons.PlayModeEnded);
            }
        }

        private static void OnBeforeAssemblyReload()
        {
            CombatPlaytestRecording.InterruptActive(CombatPlaytestRecordingReasons.DomainReload);
        }
    }
}
