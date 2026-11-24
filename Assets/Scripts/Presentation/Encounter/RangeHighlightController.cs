using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Encounter;
using UnityEngine;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    public enum InputMode
    {
        None = 0,
        Move = 1,
        BasicAttack = 2,
        Ability = 3
    }

    /// <summary>Range ghost / legal Cell highlighter for Move, BasicAttack, UseAbility.</summary>
    public sealed class RangeHighlightController
    {
        readonly BoardView _board;
        readonly Domain.Encounter.Encounter _encounter;

        public InputMode Mode { get; private set; }
        public AbilityDefinition PendingAbility { get; private set; }
        public IReadOnlyList<CellCoord> LegalCells { get; private set; } = System.Array.Empty<CellCoord>();

        public RangeHighlightController(BoardView board, Domain.Encounter.Encounter encounter)
        {
            _board = board;
            _encounter = encounter;
        }

        public void Clear()
        {
            Mode = InputMode.None;
            PendingAbility = null;
            LegalCells = System.Array.Empty<CellCoord>();
            _board.ClearHighlights();
            RefreshActiveUnitMarker();
        }

        public void ShowMove()
        {
            var unit = _encounter.ActiveUnit;
            Mode = InputMode.Move;
            PendingAbility = null;
            LegalCells = _encounter.GetLegalMoveCells(unit);
            _board.ClearHighlights();
            _board.Highlight(LegalCells, EncounterColors.MoveGhost);
            RefreshActiveUnitMarker();
        }

        public void ShowBasicAttack()
        {
            var unit = _encounter.ActiveUnit;
            var ability = unit?.BasicAttack;
            Mode = InputMode.BasicAttack;
            PendingAbility = ability;
            LegalCells = ability == null
                ? System.Array.Empty<CellCoord>()
                : _encounter.GetLegalAbilityCells(unit, ability);
            _board.ClearHighlights();
            _board.Highlight(LegalCells, EncounterColors.AttackGhost);
            RefreshActiveUnitMarker();
        }

        public void ShowAbility(AbilityDefinition ability)
        {
            var unit = _encounter.ActiveUnit;
            Mode = InputMode.Ability;
            PendingAbility = ability;
            LegalCells = ability == null
                ? System.Array.Empty<CellCoord>()
                : _encounter.GetLegalAbilityCells(unit, ability);
            _board.ClearHighlights();
            _board.Highlight(LegalCells, EncounterColors.AbilityGhost);
            RefreshActiveUnitMarker();
        }

        public bool IsLegal(CellCoord coord)
        {
            foreach (var c in LegalCells)
            {
                if (c == coord)
                    return true;
            }

            return false;
        }

        void RefreshActiveUnitMarker()
        {
            var active = _encounter.ActiveUnit;
            if (active != null && !active.IsDowned)
                _board.HighlightSingle(active.Position, EncounterColors.ActiveCell);
        }
    }
}
