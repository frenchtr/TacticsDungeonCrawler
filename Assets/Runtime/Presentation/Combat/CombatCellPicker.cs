using Tactics.Runtime.Domain.Combat;
using UnityEngine;
using Grid = Tactics.Runtime.Domain.Combat.Grid;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Picks the Combat Cell under a pointer. Environment hits use the nearest standable Cell.
    /// Empty space uses the ground-layer Cell in that column when it exists.
    /// </summary>
    public static class CombatCellPicker
    {
        private const float RayDistance = 200f;

        public static CellCoord Pick(Camera cam, Vector3 pointer, Grid grid)
        {
            if (cam == null || grid == null)
            {
                return CellCoord.None;
            }

            Ray ray = cam.ScreenPointToRay(pointer);
            if (TryHitEnvironment(ray, out Vector3 hitPoint))
            {
                return NearestStandableCell(grid, hitPoint);
            }

            return GroundLayerCellInColumn(grid, ray);
        }

        private static bool TryHitEnvironment(Ray ray, out Vector3 hitPoint)
        {
            hitPoint = default;
            RaycastHit[] hits = Physics.RaycastAll(ray, RayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0)
            {
                return false;
            }

            System.Array.Sort(hits, CompareHitDistance);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider collider = hits[i].collider;
                if (collider == null)
                {
                    continue;
                }

                if (collider.GetComponentInParent<CharacterView>() != null)
                {
                    continue;
                }

                hitPoint = hits[i].point;
                return true;
            }

            return false;
        }

        private static CellCoord NearestStandableCell(Grid grid, Vector3 hitPoint)
        {
            CellCoord nearest = CellCoord.None;
            float nearestDistance = float.MaxValue;
            foreach (CellCoord cell in grid.AllCells)
            {
                float distance = (GridWorld.ToWorld(cell) - hitPoint).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = cell;
                }
            }

            return nearest;
        }

        private static CellCoord GroundLayerCellInColumn(Grid grid, Ray ray)
        {
            if (!new Plane(Vector3.up, GridWorld.Origin).Raycast(ray, out float distance))
            {
                return CellCoord.None;
            }

            CellCoord column = GridWorld.FromWorld(ray.GetPoint(distance));
            var ground = new CellCoord(column.q, column.r, 0);
            return grid.InBounds(ground) ? ground : CellCoord.None;
        }

        private static int CompareHitDistance(RaycastHit left, RaycastHit right)
        {
            return left.distance.CompareTo(right.distance);
        }
    }
}
