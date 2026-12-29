namespace Tactics.Runtime.Application.Adventure
{
    /// <summary>
    /// Quest to complete three Skirmishes. The tracker shows this progress on Prepare and from the Outset onward.
    /// </summary>
    public sealed class Quest
    {
        public const int RequiredSkirmishCount = 3;

        public int CompletedSkirmishCount { get; private set; }

        public int RequiredSkirmishes => RequiredSkirmishCount;

        public bool IsCompleted => this.CompletedSkirmishCount >= RequiredSkirmishCount;

        public void RecordSkirmishVictory()
        {
            if (this.IsCompleted)
            {
                return;
            }

            this.CompletedSkirmishCount++;
        }
    }
}
