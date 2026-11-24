using System.Linq;
using TacticsDungeonCrawler.Domain.Encounter;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    /// <summary>Crude enemy Turn resolver for the sandbox (move toward nearest Hero, then BasicAttack).</summary>
    public static class SimpleEnemyAi
    {
        public static void TakeTurn(Domain.Encounter.Encounter encounter)
        {
            var unit = encounter.ActiveUnit;
            if (unit == null || unit.Team != Team.Enemy || unit.IsDowned)
                return;

            var heroes = encounter.Units
                .Where(u => u.Team == Team.Hero && !u.IsDowned)
                .OrderBy(h => h.Position.ManhattanTo(unit.Position))
                .ToList();

            if (heroes.Count == 0)
                return;

            var target = heroes[0];
            var basic = unit.BasicAttack;

            // Attack if already in range.
            if (basic != null)
            {
                var attackCells = encounter.GetLegalAbilityCells(unit, basic);
                if (attackCells.Contains(target.Position))
                {
                    encounter.TryBasicAttack(unit, target.Position);
                    return;
                }
            }

            // Move closer.
            var moves = encounter.GetLegalMoveCells(unit);
            if (moves.Count > 0)
            {
                var best = moves
                    .OrderBy(c => c.ManhattanTo(target.Position))
                    .ThenBy(c => c.ManhattanTo(unit.Position))
                    .First();
                encounter.TryMove(unit, best);
            }

            // Attack after move if possible.
            if (basic != null && !unit.IsDowned && unit.Ap >= basic.ApCost)
            {
                var attackCells = encounter.GetLegalAbilityCells(unit, basic);
                foreach (var h in heroes)
                {
                    if (attackCells.Contains(h.Position))
                    {
                        encounter.TryBasicAttack(unit, h.Position);
                        break;
                    }
                }
            }
        }
    }
}
