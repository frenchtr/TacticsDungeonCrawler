using System.Collections.Generic;
using Tactics.Runtime.Application.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Infrastructure.Rendering;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    public class GridView
    {
        private readonly Dictionary<CellCoord, Renderer> tiles = new Dictionary<CellCoord, Renderer>();
        private static readonly CellCoord None = CellCoord.None;
        private readonly GameObject cellPrefab;
        private readonly GameObject rockPrefab;

        private const float OverlayAlpha = 0.38f;
        private static readonly Color CheckA = Overlay(ColorUtil.Hex("6E6A62"));
        private static readonly Color CheckB = Overlay(ColorUtil.Hex("68645C"));
        private static readonly Color Reach = Overlay(ColorUtil.Hex("3A8EAE"));
        private static readonly Color Path = Overlay(ColorUtil.Hex("8BE7FF"));
        private static readonly Color Range = Overlay(ColorUtil.Hex("8A6A3A"));
        private static readonly Color Enemy = Overlay(ColorUtil.Hex("D24A3A"));
        private static readonly Color Ally = Overlay(ColorUtil.Hex("3EAE68"));
        private static readonly Color Aoe = Overlay(ColorUtil.Hex("E0B04A"));
        private static readonly Color Telegraph = Overlay(ColorUtil.Hex("A8222A"));
        private static readonly Color Active = Overlay(ColorUtil.Hex("D4B06A"), 0.62f);
        private static readonly Color Hover = Overlay(ColorUtil.Hex("B0AAA0"));
        private static readonly Color Difficult = Overlay(ColorUtil.Hex("7A6238"));
        private static readonly Color DifficultAlt = Overlay(ColorUtil.Hex("6E582F"));
        private static readonly Color DifficultReach = Overlay(ColorUtil.Hex("6A8A4A"));
        private static readonly Color DifficultPath = Overlay(ColorUtil.Hex("C4D46A"));

        public GridView(GameObject cellPrefab, GameObject rockPrefab)
        {
            this.cellPrefab = cellPrefab;
            this.rockPrefab = rockPrefab;
        }

        public void Build(CombatSession session)
        {
            this.Build(session, true);
        }

        public void Build(CombatSession session, bool spawnObstacleVisuals)
        {
            if (this.cellPrefab == null || this.rockPrefab == null)
            {
                throw new System.InvalidOperationException("GridView requires Cell and Obstacle prefabs.");
            }

            var root = new GameObject("Grid").transform;
            foreach (var cell in session.Grid.AllCells)
            {
                var tile = Object.Instantiate(this.cellPrefab, root);
                tile.name = $"Cell {cell.q},{cell.r},{cell.layer}";
                tile.transform.SetPositionAndRotation(GridWorld.ToWorld(cell, 0.03f), GridWorld.YawRotation);
                var rend = tile.GetComponent<Renderer>();
                if (rend == null)
                {
                    throw new System.InvalidOperationException("Cell prefab is missing a Renderer.");
                }

                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.sharedMaterial = UrpMaterials.MakeOverlay(CheckA);
                this.tiles[cell] = rend;
            }

            if (!spawnObstacleVisuals)
            {
                return;
            }

            foreach (var obstacleCell in session.Grid.AllObstacles)
            {
                var obstacle = Object.Instantiate(this.rockPrefab, root);
                obstacle.name = "Obstacle";
                var world = GridWorld.ToWorld(obstacleCell);
                obstacle.transform.position = new Vector3(world.x, world.y + 0.45f, world.z);
                obstacle.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
                obstacle.transform.rotation = Quaternion.Euler(0, Random.Range(0, 60), 0);
                var renderer = obstacle.GetComponent<Renderer>();
                if (renderer == null)
                {
                    throw new System.InvalidOperationException("Obstacle prefab is missing a Renderer.");
                }

                renderer.sharedMaterial = UrpMaterials.Make(ColorUtil.Hex("3F3A34"));
            }
        }

        public void Paint(CombatSession session, Dictionary<CellCoord, int> reach)
        {
            var range = new HashSet<CellCoord>();
            var valid = new HashSet<CellCoord>();
            var aoe = new HashSet<CellCoord>();
            var path = new HashSet<CellCoord>();
            var tele = new HashSet<CellCoord>();
            bool isAbility = false;
            bool isValidAlly = false;
            var active = None;
            int selected = session.Selected;
            Character sel = selected > 0 && session.Characters.TryGetValue(selected, out var s0) ? s0 : null;
            var selectedSnapshot = selected > 0 ? session.Snapshot(selected) : null;
            if (sel != null && selectedSnapshot != null && !session.IsPlayerLocked)
            {
                active = selectedSnapshot.Cell;
                var sp = session.Actions.Spec(selected, session.Pending >= 0 ? session.Pending : session.HoverAction);
                if (sp != null)
                {
                    isAbility = true;
                    session.Grid.Cells(sel, sp, range, valid);
                    isValidAlly = sp.Target == TargetKind.Ally || sp.Target == TargetKind.Cell;
                    if (sp.Target == TargetKind.Self && sp.AreaRadius > 0)
                    {
                        Hex.Disk(selectedSnapshot.Cell, sp.AreaRadius, aoe);
                    }
                    else if (sp.AreaShape == AreaShape.Line && valid.Contains(session.Hover))
                    {
                        foreach (var cell in Hex.Line(selectedSnapshot.Cell, session.Hover))
                        {
                            aoe.Add(cell);
                        }
                    }
                    else if (sp.AreaRadius > 0 && valid.Contains(session.Hover))
                    {
                        Hex.Disk(session.Hover, sp.AreaRadius, aoe);
                    }
                }
                else if (reach.TryGetValue(session.Hover, out int st) && st > 0)
                {
                    foreach (var p in session.Grid.PathCells(selected, session.Hover))
                    {
                        path.Add(p);
                    }
                }
            }
            else
            {
                var actingSnapshot = session.Snapshot(session.Turns.ActingUid);
                if (actingSnapshot != null)
                {
                    active = actingSnapshot.Cell;
                }
            }

            foreach (var t in session.Actions.telegraphs)
            {
                Hex.Disk(t.cell, t.radius, tele);
            }

            foreach (var kv in this.tiles)
            {
                var k = kv.Key;
                bool isDifficultTerrain = session.Grid.IsDifficultTerrain(k);
                Color col = isDifficultTerrain
                    ? ((k.q + k.r) % 2 == 0 ? Difficult : DifficultAlt)
                    : ((k.q + k.r) % 2 == 0 ? CheckA : CheckB);
                if (isAbility)
                {
                    if (range.Contains(k))
                    {
                        col = Range;
                    }

                    if (valid.Contains(k))
                    {
                        col = isValidAlly ? Ally : Enemy;
                    }

                    if (aoe.Contains(k))
                    {
                        col = Aoe;
                    }
                }
                else
                {
                    if (reach.TryGetValue(k, out int st) && st > 0)
                    {
                        if (path.Contains(k))
                        {
                            col = isDifficultTerrain ? DifficultPath : Path;
                        }
                        else
                        {
                            col = isDifficultTerrain ? DifficultReach : Reach;
                        }
                    }
                    else if (k == session.Hover)
                    {
                        col = Hover;
                    }
                }

                if (k == active)
                {
                    col = Active;
                }

                if (tele.Contains(k))
                {
                    col = (aoe.Contains(k) || path.Contains(k)) ? Overlay(new Color(1f, 0.45f, 0.3f)) : Telegraph;
                }

                UrpMaterials.Tint(kv.Value, col);
            }
        }

        private static Color Overlay(Color color, float alpha = OverlayAlpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
