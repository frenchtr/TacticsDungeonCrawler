namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Aggregated control and utility flags from the conditions currently on a combatant.
    /// </summary>
    public sealed class ConditionControlFlags
    {
        public bool PreventsActions { get; }
        public bool PreventsMovement { get; }
        public bool ForcesTarget { get; }
        public int ForcedTargetSourceUid { get; }
        public bool GrantsHide { get; }
        public bool IsControlled { get; }

        public ConditionControlFlags(
            bool preventsActions,
            bool preventsMovement,
            bool forcesTarget,
            int forcedTargetSourceUid,
            bool grantsHide)
        {
            this.PreventsActions = preventsActions;
            this.PreventsMovement = preventsMovement;
            this.ForcesTarget = forcesTarget;
            this.ForcedTargetSourceUid = forcedTargetSourceUid;
            this.GrantsHide = grantsHide;
            this.IsControlled = preventsActions || preventsMovement || forcesTarget;
        }

        public static ConditionControlFlags None { get; } = new ConditionControlFlags(false, false, false, 0, false);
    }
}
