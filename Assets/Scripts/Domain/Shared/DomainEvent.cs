using System;
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Shared
{
    public abstract class DomainEvent
    {
        public DateTime OccurredAtUtc { get; } = DateTime.UtcNow;
    }

    /// <summary>Minimal in-process bus — not full CQRS.</summary>
    public sealed class EventBus
    {
        readonly List<DomainEvent> _history = new List<DomainEvent>();
        readonly List<Action<DomainEvent>> _subscribers = new List<Action<DomainEvent>>();

        public IReadOnlyList<DomainEvent> History => _history;

        public void Publish(DomainEvent domainEvent)
        {
            if (domainEvent == null) throw new ArgumentNullException(nameof(domainEvent));
            _history.Add(domainEvent);
            for (var i = 0; i < _subscribers.Count; i++)
                _subscribers[i](domainEvent);
        }

        public void PublishAll(IEnumerable<DomainEvent> events)
        {
            foreach (var e in events)
                Publish(e);
        }

        public void Subscribe(Action<DomainEvent> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            _subscribers.Add(handler);
        }

        public void ClearHistory() => _history.Clear();
    }
}
