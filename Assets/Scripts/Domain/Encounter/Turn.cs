using System;
using TacticsDungeon.Domain.Party;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Encounter
{
    /// <summary>
    /// Initiative Turn for a single Unit. Downed Units skip Turns.
    /// </summary>
    public sealed class Turn
    {
        public Unit Actor { get; }
        public ActionPoints ActionPoints { get; private set; }
        public bool IsActive { get; private set; }
        public bool WasSkipped { get; private set; }

        public Turn(Unit actor)
        {
            Actor = actor ?? throw new ArgumentNullException(nameof(actor));
        }

        public void Begin()
        {
            if (Actor.IsDowned)
            {
                WasSkipped = true;
                IsActive = false;
                ActionPoints = new ActionPoints(0, Actor.MaxActionPoints);
                return;
            }

            WasSkipped = false;
            IsActive = true;
            ActionPoints = ActionPoints.Full(Actor.MaxActionPoints);
        }

        public void Spend(int cost)
        {
            if (!IsActive)
                throw new InvalidOperationException("Turn is not active.");
            ActionPoints = ActionPoints.Spend(cost);
        }

        public void End()
        {
            IsActive = false;
        }
    }
}
