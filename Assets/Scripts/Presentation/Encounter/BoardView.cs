using System;
using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Encounter;
using UnityEngine;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    public sealed class BoardView : MonoBehaviour
    {
        public float CellSize { get; private set; } = 1.1f;

        readonly Dictionary<CellCoord, CellView> _cells = new();

        public event Action<CellCoord> CellClicked;

        public void Build(Board board, float cellSize = 1.1f)
        {
            CellSize = cellSize;
            foreach (Transform child in transform)
                Destroy(child.gameObject);
            _cells.Clear();

            foreach (var cell in board.AllCells())
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"Cell_{cell.Coord.X}_{cell.Coord.Y}";
                go.transform.SetParent(transform, false);

                var view = go.AddComponent<CellView>();
                var checker = ((cell.Coord.X + cell.Coord.Y) & 1) == 0
                    ? EncounterColors.BoardLight
                    : EncounterColors.BoardDark;
                view.Initialize(cell.Coord, cellSize, checker);
                view.Clicked += OnCellClicked;
                _cells[cell.Coord] = view;
            }

            // Center board around origin for camera framing.
            var offset = new Vector3(
                -(board.Width - 1) * cellSize * 0.5f,
                0f,
                -(board.Height - 1) * cellSize * 0.5f);
            transform.position = offset;
        }

        public Vector3 WorldCenterOf(CellCoord coord)
        {
            if (_cells.TryGetValue(coord, out var view))
                return view.transform.position + Vector3.up * 0.4f;
            return Vector3.zero;
        }

        public void ClearHighlights()
        {
            foreach (var view in _cells.Values)
                view.ClearHighlight();
        }

        public void Highlight(IEnumerable<CellCoord> coords, Color color)
        {
            foreach (var c in coords)
            {
                if (_cells.TryGetValue(c, out var view))
                    view.SetHighlight(true, color);
            }
        }

        public void HighlightSingle(CellCoord coord, Color color)
        {
            if (_cells.TryGetValue(coord, out var view))
                view.SetHighlight(true, color);
        }

        public void NotifyCellClicked(CellCoord coord) => CellClicked?.Invoke(coord);

        void OnCellClicked(CellView view) => CellClicked?.Invoke(view.Coord);
    }
}
