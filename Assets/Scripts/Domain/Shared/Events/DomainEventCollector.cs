using System;
using System.Collections.Generic;

namespace TacticsDungeon.Domain.Shared.Events
{
    /// <summary>
    /// Lightweight in-memory event sink. Aggregates record events; application code drains them.
    /// Not a full CQRS bus.
    /// </summary>
    public sealed class DomainEventCollector
    {
        readonly List<IDomainEvent> _events = new List<IDomainEvent>();

        public IReadOnlyList<IDomainEvent> Events => _events;

        public void Raise(IDomainEvent domainEvent)
        {
            if (domainEvent == null) throw new ArgumentNullException(nameof(domainEvent));
            _events.Add(domainEvent);
        }

        public IReadOnlyList<IDomainEvent> Drain()
        {
            var copy = _events.ToArray();
            _events.Clear();
            return copy;
        }

        public void Clear() => _events.Clear();
    }
}
