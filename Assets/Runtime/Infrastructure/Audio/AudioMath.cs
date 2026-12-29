using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Mix helpers. Pause duck and rank-1 duck take the larger attenuation rather than stacking.
    /// </summary>
    public static class AudioMath
    {
        public static float DbToLinear(float attenuationDb)
        {
            if (attenuationDb <= 0f)
            {
                return 1f;
            }

            return Mathf.Pow(10f, -attenuationDb / 20f);
        }

        public static float CombinedDuckDb(float pauseDuckDb, float rankDuckDb)
        {
            return Mathf.Max(pauseDuckDb, rankDuckDb);
        }

        public static float ClampVolume(float volume)
        {
            return Mathf.Clamp01(volume);
        }
    }
}
