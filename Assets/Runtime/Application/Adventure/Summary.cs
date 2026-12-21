using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Application.Adventure
{
    /// <summary>
    /// Adventure-only outcome shown before the Party returns to Town.
    /// </summary>
    public sealed class Summary
    {
        public Summary(bool isDefeat, string body, Reward encounterReward, Reward adventureReward)
        {
            this.IsDefeat = isDefeat;
            this.Body = body ?? string.Empty;
            this.EncounterReward = encounterReward;
            this.AdventureReward = adventureReward;
        }

        public bool IsDefeat { get; }

        public string Body { get; }

        public Reward EncounterReward { get; }

        public Reward AdventureReward { get; }
    }
}
