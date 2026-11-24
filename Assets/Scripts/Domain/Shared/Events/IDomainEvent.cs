using System;

namespace TacticsDungeon.Domain.Shared.Events
{
    public interface IDomainEvent
    {
        DateTime OccurredAtUtc { get; }
    }

    public abstract class DomainEventBase : IDomainEvent
    {
        public DateTime OccurredAtUtc { get; } = DateTime.UtcNow;
    }
}
