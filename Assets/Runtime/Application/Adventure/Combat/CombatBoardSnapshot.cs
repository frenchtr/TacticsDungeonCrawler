using System.Collections.Generic;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Read-only Grid paint data for Combat presentation.
    /// </summary>
    public sealed class CombatBoardSnapshot
    {
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<CellCoord> Rocks { get; }
        public int Selected { get; }
        public int Pending { get; }
        public int HoverAction { get; }
        public CellCoord Hover { get; }
        public int ActingUid { get; }
        public string CurrentSide { get; }
        public int Round { get; }
        public bool IsPlayerLocked { get; }
        public CellCoord ActiveCell { get; }
        public bool IsAbilityPaint { get; }
        public bool IsValidAlly { get; }
        public IReadOnlyDictionary<CellCoord, int> Reachable { get; }
        public IReadOnlyCollection<CellCoord> Path { get; }
        public IReadOnlyCollection<CellCoord> Range { get; }
        public IReadOnlyCollection<CellCoord> Valid { get; }
        public IReadOnlyCollection<CellCoord> Area { get; }
        public IReadOnlyCollection<CellCoord> Telegraphs { get; }

        public CombatBoardSnapshot(
            int width,
            int height,
            IReadOnlyList<CellCoord> rocks,
            int selected,
            int pending,
            int hoverAction,
            CellCoord hover,
            int actingUid,
            string currentSide,
            int round,
            bool isPlayerLocked,
            CellCoord activeCell,
            bool isAbilityPaint,
            bool isValidAlly,
            IReadOnlyDictionary<CellCoord, int> reachable,
            IReadOnlyCollection<CellCoord> path,
            IReadOnlyCollection<CellCoord> range,
            IReadOnlyCollection<CellCoord> valid,
            IReadOnlyCollection<CellCoord> area,
            IReadOnlyCollection<CellCoord> telegraphs)
        {
            this.Width = width;
            this.Height = height;
            this.Rocks = rocks;
            this.Selected = selected;
            this.Pending = pending;
            this.HoverAction = hoverAction;
            this.Hover = hover;
            this.ActingUid = actingUid;
            this.CurrentSide = currentSide ?? string.Empty;
            this.Round = round;
            this.IsPlayerLocked = isPlayerLocked;
            this.ActiveCell = activeCell;
            this.IsAbilityPaint = isAbilityPaint;
            this.IsValidAlly = isValidAlly;
            this.Reachable = reachable;
            this.Path = path;
            this.Range = range;
            this.Valid = valid;
            this.Area = area;
            this.Telegraphs = telegraphs;
        }
    }
}
