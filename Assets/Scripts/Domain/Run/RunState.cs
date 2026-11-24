namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>Lifecycle state of a Run aggregate.</summary>
    public enum RunState
    {
        InProgress = 0,
        Won = 1,
        Failed = 2
    }
}
