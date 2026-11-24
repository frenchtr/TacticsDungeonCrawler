namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>Lightweight event sink — not a full CQRS bus.</summary>
    public interface IDomainEventSink
    {
        void Publish(DomainEvent domainEvent);
    }

    public sealed class CollectingEventSink : IDomainEventSink
    {
        readonly System.Collections.Generic.List<DomainEvent> _events =
            new System.Collections.Generic.List<DomainEvent>();

        public System.Collections.Generic.IReadOnlyList<DomainEvent> Events => _events;

        public void Publish(DomainEvent domainEvent)
        {
            if (domainEvent != null)
                _events.Add(domainEvent);
        }

        public void Clear() => _events.Clear();
    }
}
