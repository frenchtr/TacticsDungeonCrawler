using Tactics.Runtime.Presentation.Combat;

namespace Tactics.Tests.EditMode.Combat
{
    /// <summary>
    /// Test clock for recording budgets and the stale-frame rule.
    /// </summary>
    public sealed class ControllableCombatPlaytestRecordingClock : ICombatPlaytestRecordingClock
    {
        public float Now { get; private set; }

        public int FrameCount { get; private set; }

        public void Advance(float seconds, int frames)
        {
            this.Now += seconds;
            this.FrameCount += frames;
        }
    }
}
