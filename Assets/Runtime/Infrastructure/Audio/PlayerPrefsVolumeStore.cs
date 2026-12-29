using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Stores master and channel volumes under versioned PlayerPrefs keys.
    /// </summary>
    public sealed class PlayerPrefsVolumeStore : IAudioVolumeStore
    {
        public const string KeyPrefix = "Audio.Volume.";
        public const string VersionSuffix = ".v1";

        public float Load(string key, float defaultValue)
        {
            string prefsKey = KeyPrefix + key + VersionSuffix;
            if (!PlayerPrefs.HasKey(prefsKey))
            {
                return defaultValue;
            }

            float stored = PlayerPrefs.GetFloat(prefsKey, defaultValue);
            return AudioMath.ClampVolume(stored);
        }

        public void Save(string key, float value)
        {
            PlayerPrefs.SetFloat(KeyPrefix + key + VersionSuffix, Mathf.Clamp01(value));
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
