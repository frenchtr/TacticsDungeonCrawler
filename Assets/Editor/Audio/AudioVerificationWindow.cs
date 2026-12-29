using Tactics.Runtime.Application.Audio;
using Tactics.Runtime.Infrastructure.Audio;
using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Audio
{
    /// <summary>
    /// Editor-only volume sliders and catalog cue playback. No player options screen.
    /// </summary>
    public sealed class AudioVerificationWindow : EditorWindow
    {
        private Vector2 scroll;

        [MenuItem("Tactics/Audio Verification")]
        public static void Open()
        {
            GetWindow<AudioVerificationWindow>("Audio Verification");
        }

        private void OnGUI()
        {
            AudioServiceHost host = Object.FindFirstObjectByType<AudioServiceHost>();
            IAudioService audio = host != null ? host.Audio : null;
            if (audio == null)
            {
                EditorGUILayout.HelpBox("Enter Play mode with the Audio service running to change volumes and play cues.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Volumes", EditorStyles.boldLabel);
            this.DrawVolumeSlider(audio, "Master", null);
            this.DrawVolumeSlider(audio, "Music", AudioChannel.Music);
            this.DrawVolumeSlider(audio, "Ambience", AudioChannel.Ambience);
            this.DrawVolumeSlider(audio, "SFX", AudioChannel.Sfx);
            this.DrawVolumeSlider(audio, "UI", AudioChannel.Ui);

            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>("Assets/Runtime/Content/Audio/AudioCatalog.asset");
            if (catalog == null || catalog.Cues == null)
            {
                EditorGUILayout.HelpBox("AudioCatalog.asset is missing.", MessageType.Warning);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Catalog cues", EditorStyles.boldLabel);
            this.scroll = EditorGUILayout.BeginScrollView(this.scroll);
            for (int i = 0; i < catalog.Cues.Length; i++)
            {
                AudioCueDefinition cue = catalog.Cues[i];
                if (cue == null)
                {
                    continue;
                }

                if (GUILayout.Button(cue.CueId))
                {
                    if (cue.Channel == AudioChannel.Music)
                    {
                        audio.PlayMusic(cue.CueId);
                    }
                    else if (cue.Channel == AudioChannel.Ambience)
                    {
                        audio.PlayAmbience(cue.CueId);
                    }
                    else
                    {
                        audio.Play(cue.CueId);
                    }
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawVolumeSlider(IAudioService audio, string label, AudioChannel? channel)
        {
            float current = channel.HasValue ? audio.GetChannelVolume(channel.Value) : audio.MasterVolume;
            float next = EditorGUILayout.Slider(label, current, 0f, 1f);
            if (!Mathf.Approximately(next, current))
            {
                if (channel.HasValue)
                {
                    audio.SetChannelVolume(channel.Value, next);
                }
                else
                {
                    audio.MasterVolume = next;
                }
            }
        }
    }
}
