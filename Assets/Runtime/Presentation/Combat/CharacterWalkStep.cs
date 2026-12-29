using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// One walked Cell, raised when that step starts.
    /// </summary>
    public readonly struct CharacterWalkStep
    {
        public CharacterWalkStep(int characterId, int stepIndex, int stepCount, CellCoord from, CellCoord to)
        {
            this.CharacterId = characterId;
            this.StepIndex = stepIndex;
            this.StepCount = stepCount;
            this.From = from;
            this.To = to;
        }

        public int CharacterId { get; }

        public int StepIndex { get; }

        public int StepCount { get; }

        public CellCoord From { get; }

        public CellCoord To { get; }
    }
}
