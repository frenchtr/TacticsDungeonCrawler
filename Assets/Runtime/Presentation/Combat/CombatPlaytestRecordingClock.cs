using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Production clock that reads Unity realtime and frame count.
    /// </summary>
    public sealed class CombatPlaytestRecordingClock : ICombatPlaytestRecordingClock
    {
        public float Now => Time.realtimeSinceStartup;

        public int FrameCount => Time.frameCount;
    }
}
