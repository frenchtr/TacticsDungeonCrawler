using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Statuses
{
    /// <summary>
    /// Outcome of ticking every status on a combatant at turn start.
    /// </summary>
    public sealed class StatusTickResult
    {
        public int TickDamage { get; }
        public StatusControlFlags Flags { get; }
        public IReadOnlyList<string> ExpiredTemplateIds { get; }

        public StatusTickResult(int tickDamage, StatusControlFlags flags, IReadOnlyList<string> expiredTemplateIds)
        {
            this.TickDamage = tickDamage;
            this.Flags = flags ?? StatusControlFlags.None;
            this.ExpiredTemplateIds = expiredTemplateIds ?? new string[0];
        }
    }
}
