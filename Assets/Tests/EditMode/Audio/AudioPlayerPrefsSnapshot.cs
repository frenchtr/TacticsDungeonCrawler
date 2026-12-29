using System.Collections.Generic;
using Tactics.Runtime.Infrastructure.Audio;
using UnityEngine;

namespace Tactics.Tests.EditMode.Audio
{
    internal sealed class AudioPlayerPrefsSnapshot
    {
        private readonly Dictionary<string, float> values = new Dictionary<string, float>();
        private readonly HashSet<string> missing = new HashSet<string>();

        public static AudioPlayerPrefsSnapshot Capture()
        {
            AudioPlayerPrefsSnapshot snapshot = new AudioPlayerPrefsSnapshot();
            string[] keys =
            {
                Key(AudioService.MasterKey),
                Key(AudioService.MusicKey),
                Key(AudioService.AmbienceKey),
                Key(AudioService.SfxKey),
                Key(AudioService.UiKey)
            };
            for (int i = 0; i < keys.Length; i++)
            {
                if (!PlayerPrefs.HasKey(keys[i]))
                {
                    snapshot.missing.Add(keys[i]);
                }
                else
                {
                    snapshot.values[keys[i]] = PlayerPrefs.GetFloat(keys[i], 1f);
                }
            }

            return snapshot;
        }

        public void Restore()
        {
            foreach (string key in this.missing)
            {
                PlayerPrefs.DeleteKey(key);
            }

            foreach (KeyValuePair<string, float> pair in this.values)
            {
                PlayerPrefs.SetFloat(pair.Key, pair.Value);
            }

            PlayerPrefs.Save();
        }

        private static string Key(string name)
        {
            return PlayerPrefsVolumeStore.KeyPrefix + name + PlayerPrefsVolumeStore.VersionSuffix;
        }
    }
}
