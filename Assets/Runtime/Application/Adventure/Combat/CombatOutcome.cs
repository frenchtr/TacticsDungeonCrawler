namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Combat Encounter result shown after Victory or Defeat.
    /// </summary>
    public sealed class CombatOutcome
    {
        public bool IsOver { get; }
        public bool IsVictory { get; }
        public string Title { get; }
        public string Body { get; }

        public CombatOutcome(bool isOver, bool isVictory, string title, string body)
        {
            this.IsOver = isOver;
            this.IsVictory = isVictory;
            this.Title = title ?? string.Empty;
            this.Body = body ?? string.Empty;
        }
    }
}
