namespace TacticsDungeonCrawler.Domain.Run
{
    public enum RoomKind
    {
        Combat,
        Rest,
        Shop,
        Boss
    }

    public enum RunStatus
    {
        NotStarted,
        InProgress,
        Won,
        Failed
    }

    public enum RoomState
    {
        Pending,
        Entered,
        Resolved
    }
}
