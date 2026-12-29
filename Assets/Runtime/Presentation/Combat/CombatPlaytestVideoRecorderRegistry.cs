namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Holds the current Game View recorder. A missing recorder means recording is unavailable.
    /// </summary>
    public static class CombatPlaytestVideoRecorderRegistry
    {
        private static ICombatPlaytestVideoRecorder current;

        public static ICombatPlaytestVideoRecorder Current => current;

        public static void Register(ICombatPlaytestVideoRecorder recorder)
        {
            current = recorder;
        }

        public static void Clear()
        {
            current = null;
        }
    }
}
