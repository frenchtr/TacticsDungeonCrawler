using System;

namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>Marker for domain events raised by Run / Party / Commerce aggregates.</summary>
    public abstract class DomainEvent
    {
        public DateTime OccurredAtUtc { get; }

        protected DomainEvent()
        {
            OccurredAtUtc = DateTime.UtcNow;
        }
    }
}
