using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Infrastructure.Rendering;
using UnityEngine;
using Tactics.Runtime.Domain.Grid;
using Grid = Tactics.Runtime.Domain.Grid.Grid;

namespace Tactics.Runtime.Presentation.Combat
{
    public class GridView
    {
        private readonly Dictionary<CellCoord, Renderer> tiles = new Dictionary<CellCoord, Renderer>();
        private static readonly CellCoord None = CellCoord.None;
        private readonly GameObject cellPrefab;
        private readonly GameObject rockPrefab;
        private Transform root;

        private static readonly Color CheckA = ColorUtil.Hex("6E6A62");
        private static readonly Color CheckB = ColorUtil.Hex("68645C");
        private static readonly Color Reach = ColorUtil.Hex("3A8EAE");
        private static readonly Color Path = ColorUtil.Hex("8BE7FF");
        private static readonly Color Range = ColorUtil.Hex("8A6A3A");
        private static readonly Color Enemy = ColorUtil.Hex("D24A3A");
        private static readonly Color Ally = ColorUtil.Hex("3EAE68");
        private static readonly Color Aoe = ColorUtil.Hex("E0B04A");
        private static readonly Color Telegraph = ColorUtil.Hex("A8222A");
        private static readonly Color Active = ColorUtil.Hex("D4B06A");
        private static readonly Color Hover = ColorUtil.Hex("B0AAA0");

        public GridView(GameObject cellPrefab, GameObject rockPrefab)
        {
            this.cellPrefab = cellPrefab;
            this.rockPrefab = rockPrefab;
        }

        public void Build(CombatSession session)
        {
            if (this.cellPrefab == null || this.rockPrefab == null)
            {
                throw new System.InvalidOperationException("GridView requires Cell and rock prefabs.");
            }

            this.Clear();
            var enc = session.Encounter;
            this.root = new GameObject("Grid").transform;
            foreach (var cell in Hex.MapCells(enc.Radius))
            {
                var tile = Object.Instantiate(this.cellPrefab, this.root);
                tile.name = $"Cell {cell.q},{cell.r}";
                tile.transform.position = GridWorld.ToWorld(cell, -0.125f);
                var rend = tile.GetComponent<Renderer>();
                if (rend == null)
                {
                    throw new System.InvalidOperationException("Cell prefab is missing a Renderer.");
                }

                rend.sharedMaterial = UrpMaterials.Make(CheckA);
                this.tiles[cell] = rend;
            }

            foreach (var r in enc.Rocks)
            {
                var rock = Object.Instantiate(this.rockPrefab, this.root);
                rock.name = "Rock";
                var world = GridWorld.ToWorld(r);
                rock.transform.position = new Vector3(world.x, 0.45f, world.z);
                rock.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
                rock.transform.rotation = Quaternion.Euler(0, Random.Range(0, 60), 0);
                var renderer = rock.GetComponent<Renderer>();
                if (renderer == null)
                {
                    throw new System.InvalidOperationException("Rock prefab is missing a Renderer.");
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
                Color col = (k.q + k.r) % 2 == 0 ? CheckA : CheckB;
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
                        col = path.Contains(k) ? Path : Reach;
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
                    col = (aoe.Contains(k) || path.Contains(k)) ? new Color(1f, 0.45f, 0.3f) : Telegraph;
                }

                UrpMaterials.Tint(kv.Value, col);
            }
        }

        public void Clear()
        {
            this.tiles.Clear();
            if (this.root == null)
            {
                return;
            }

            Object.Destroy(this.root.gameObject);
            this.root = null;
        }
    }
}
