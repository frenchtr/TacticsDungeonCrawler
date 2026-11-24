// STUB: Domain/Encounter — prefer Domain branch types on merge; keep ubiquitous language identical.
namespace TacticsDungeonCrawler.Domain.Encounter
{
    public enum TurnPhase
    {
        Waiting = 0,
        Active = 1,
        Resolved = 2
    }

    public sealed class Turn
    {
        public Unit ActiveUnit { get; private set; }
        public TurnPhase Phase { get; private set; } = TurnPhase.Waiting;
        public int Round { get; private set; } = 1;

        public void Begin(Unit unit)
        {
            ActiveUnit = unit;
            Phase = TurnPhase.Active;
            unit?.RefreshAp();
        }

        public void End()
        {
            Phase = TurnPhase.Resolved;
        }

        public void AdvanceRound() => Round++;
    }
}
