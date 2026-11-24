using System;
using TacticsDungeonCrawler.Domain.Encounter;
using UnityEngine;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    public sealed class CellView : MonoBehaviour
    {
        public CellCoord Coord { get; private set; }

        MeshRenderer _renderer;
        Color _baseColor;
        bool _highlighted;
        Color _highlightColor;

        public event Action<CellView> Clicked;

        public void Initialize(CellCoord coord, float cellSize, Color baseColor)
        {
            Coord = coord;
            _baseColor = baseColor;

            transform.localPosition = new Vector3(coord.X * cellSize, 0f, coord.Y * cellSize);
            transform.localScale = new Vector3(cellSize * 0.95f, 0.12f, cellSize * 0.95f);

            _renderer = GetComponent<MeshRenderer>();
            if (_renderer != null)
            {
                _renderer.material = new Material(Shader.Find("Universal Render Pipeline/Lit")
                                                  ?? Shader.Find("Standard"));
                ApplyColor();
            }

            var col = gameObject.GetComponent<BoxCollider>();
            if (col == null)
                col = gameObject.AddComponent<BoxCollider>();
            col.size = Vector3.one;
            col.center = Vector3.zero;
        }

        public void SetHighlight(bool on, Color color)
        {
            _highlighted = on;
            _highlightColor = color;
            ApplyColor();
        }

        public void ClearHighlight()
        {
            _highlighted = false;
            ApplyColor();
        }

        void ApplyColor()
        {
            if (_renderer == null)
                return;
            _renderer.material.color = _highlighted ? _highlightColor : _baseColor;
        }

        void OnMouseDown()
        {
            Clicked?.Invoke(this);
        }
    }
}
