using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Outcome of ticking every condition on a combatant at turn start.
    /// </summary>
    public sealed class ConditionTickResult
    {
        public int TickDamage { get; }
        public ConditionControlFlags Flags { get; }
        public IReadOnlyList<string> ExpiredTemplateIds { get; }

        public ConditionTickResult(int tickDamage, ConditionControlFlags flags, IReadOnlyList<string> expiredTemplateIds)
        {
            this.TickDamage = tickDamage;
            this.Flags = flags ?? ConditionControlFlags.None;
            this.ExpiredTemplateIds = expiredTemplateIds ?? new string[0];
        }
    }
}
