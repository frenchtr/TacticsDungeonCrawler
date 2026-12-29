namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Deterministic Timeout caps for a Combat playtest finish loop.
    /// </summary>
    public sealed class CombatPlaytestCaps
    {
        public const int DefaultCommandCap = 512;
        public const int DefaultRoundCap = 24;

        public int CommandCap { get; }

        public int RoundCap { get; }

        public CombatPlaytestCaps(int commandCap, int roundCap)
        {
            this.CommandCap = commandCap < 0 ? 0 : commandCap;
            this.RoundCap = roundCap < 0 ? 0 : roundCap;
        }

        public static CombatPlaytestCaps Default()
        {
            return new CombatPlaytestCaps(DefaultCommandCap, DefaultRoundCap);
        }
    }
}
