using System.Collections.Generic;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// In-memory volume store for tests and silent fallbacks.
    /// </summary>
    public sealed class MemoryAudioVolumeStore : IAudioVolumeStore
    {
        private readonly Dictionary<string, float> values = new Dictionary<string, float>();

        public float Load(string key, float defaultValue)
        {
            float stored;
            return this.values.TryGetValue(key, out stored) ? stored : defaultValue;
        }

        public void Save(string key, float value)
        {
            this.values[key] = value;
        }

        public void Flush()
        {
        }
    }
}
