namespace TacticsDungeonCrawler.Domain.Run
{
    public sealed class RunStarted : DomainEvent
    {
        public string RunId { get; }
        public RoomId StartRoomId { get; }

        public RunStarted(string runId, RoomId startRoomId)
        {
            RunId = runId;
            StartRoomId = startRoomId;
        }
    }

    public sealed class RoomEntered : DomainEvent
    {
        public string RunId { get; }
        public RoomId RoomId { get; }
        public RoomKind Kind { get; }
        public string DisplayName { get; }

        public RoomEntered(string runId, RoomId roomId, RoomKind kind, string displayName)
        {
            RunId = runId;
            RoomId = roomId;
            Kind = kind;
            DisplayName = displayName;
        }
    }

    public sealed class RoomResolved : DomainEvent
    {
        public string RunId { get; }
        public RoomId RoomId { get; }
        public RoomKind Kind { get; }
        public bool Success { get; }

        public RoomResolved(string runId, RoomId roomId, RoomKind kind, bool success)
        {
            RunId = runId;
            RoomId = roomId;
            Kind = kind;
            Success = success;
        }
    }

    public sealed class RunWon : DomainEvent
    {
        public string RunId { get; }

        public RunWon(string runId) => RunId = runId;
    }

    public sealed class RunFailed : DomainEvent
    {
        public string RunId { get; }
        public string Reason { get; }

        public RunFailed(string runId, string reason)
        {
            RunId = runId;
            Reason = reason;
        }
    }

    public sealed class ReturnedHome : DomainEvent
    {
        public string RunId { get; }
        public RunState FinalState { get; }

        public ReturnedHome(string runId, RunState finalState)
        {
            RunId = runId;
            FinalState = finalState;
        }
    }
}
