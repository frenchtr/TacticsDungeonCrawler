namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Outcome of one Combat Encounter command, including rejection reasons.
    /// </summary>
    public sealed class CombatCommandResult
    {
        public bool IsOk { get; }
        public string Reason { get; }
        public int Uid { get; }

        public CombatCommandResult(bool isOk, string reason, int uid)
        {
            this.IsOk = isOk;
            this.Reason = reason ?? string.Empty;
            this.Uid = uid;
        }

        public static CombatCommandResult Ok(int uid = 0)
        {
            return new CombatCommandResult(true, string.Empty, uid);
        }

        public static CombatCommandResult Rejected(string reason)
        {
            return new CombatCommandResult(false, reason, 0);
        }
    }
}
