namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>
    /// Command name constants matching the event-storm vocabulary.
    /// Handled by <see cref="RunSession"/> / <see cref="RunAggregate"/>.
    /// </summary>
    public static class RunCommands
    {
        public const string StartRun = nameof(StartRun);
        public const string SelectRoom = nameof(SelectRoom);
        public const string ReturnHome = nameof(ReturnHome);
        public const string ResolveRoom = nameof(ResolveRoom);
    }
}
