using UnityEngine;
using UnityEngine.InputSystem;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    /// <summary>Raycasts Cell clicks so selection works with the Input System package.</summary>
    public sealed class BoardInput : MonoBehaviour
    {
        BoardView _board;
        Camera _camera;

        public void Bind(BoardView board)
        {
            _board = board;
            _camera = Camera.main;
        }

        void Update()
        {
            if (_board == null)
                return;

            var pressed = false;
            Vector2 screenPos = default;

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                pressed = true;
                screenPos = Mouse.current.position.ReadValue();
            }
            else if (Touchscreen.current != null
                     && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                pressed = true;
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
            }

            if (!pressed)
                return;

            if (_camera == null)
                _camera = Camera.main;
            if (_camera == null)
                return;

            var ray = _camera.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out var hit, 500f))
                return;

            var cell = hit.collider.GetComponentInParent<CellView>();
            if (cell != null)
                _board.NotifyCellClicked(cell.Coord);
        }
    }
}
