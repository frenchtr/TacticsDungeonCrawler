namespace Tactics.Runtime.Application.Adventure
{
    /// <summary>
    /// Temporary Quest that completes after one Combat Encounter Victory.
    /// </summary>
    public sealed class StubQuest
    {
        public bool IsCompleted { get; private set; }

        public void CompleteAfterVictory()
        {
            this.IsCompleted = true;
        }
    }
}
