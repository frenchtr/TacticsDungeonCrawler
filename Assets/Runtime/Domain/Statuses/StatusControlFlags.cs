namespace Tactics.Runtime.Domain.Statuses
{
    /// <summary>
    /// Aggregated control and utility flags from the statuses currently on a combatant.
    /// </summary>
    public sealed class StatusControlFlags
    {
        public bool PreventsActions { get; }
        public bool PreventsMovement { get; }
        public bool ForcesTarget { get; }
        public int ForcedTargetSourceUid { get; }
        public bool GrantsStealth { get; }
        public bool IsControlled { get; }

        public StatusControlFlags(
            bool preventsActions,
            bool preventsMovement,
            bool forcesTarget,
            int forcedTargetSourceUid,
            bool grantsStealth)
        {
            this.PreventsActions = preventsActions;
            this.PreventsMovement = preventsMovement;
            this.ForcesTarget = forcesTarget;
            this.ForcedTargetSourceUid = forcedTargetSourceUid;
            this.GrantsStealth = grantsStealth;
            this.IsControlled = preventsActions || preventsMovement || forcesTarget;
        }

        public static StatusControlFlags None { get; } = new StatusControlFlags(false, false, false, 0, false);
    }
}
