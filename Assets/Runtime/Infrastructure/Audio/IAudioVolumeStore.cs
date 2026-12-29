namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Device-local volume persistence. Separate from Adventure saves.
    /// </summary>
    public interface IAudioVolumeStore
    {
        float Load(string key, float defaultValue);

        void Save(string key, float value);

        void Flush();
    }
}
