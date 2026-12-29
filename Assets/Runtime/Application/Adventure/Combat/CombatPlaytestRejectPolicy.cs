using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Scripted policy that only Confirms an illegal Cell and never Ends Turn.
    /// </summary>
    public sealed class CombatPlaytestRejectPolicy : ICombatPlaytestPolicy
    {
        public void SubmitNextAction(CombatPlaytestSession session)
        {
            for (int i = 0; i < 8; i++)
            {
                session.Hover(CellCoord.None);
                session.Confirm();
            }
        }
    }
}
