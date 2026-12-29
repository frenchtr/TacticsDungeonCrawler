using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Infrastructure.Rendering;
using UnityEngine;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Presentation.Combat
{
    public class GridView
    {
        private readonly Dictionary<CellCoord, Renderer> tiles = new Dictionary<CellCoord, Renderer>();
        private static readonly CellCoord None = CellCoord.None;
        private readonly GameObject cellPrefab;
        private readonly GameObject rockPrefab;
        private readonly CombatFeedbackVisuals feedbackVisuals;
        private Transform root;
        private RejectedMarkView rejectedMarkView;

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
            : this(cellPrefab, rockPrefab, null)
        {
        }

        public GridView(GameObject cellPrefab, GameObject rockPrefab, CombatFeedbackVisuals feedbackVisuals)
        {
            this.cellPrefab = cellPrefab;
            this.rockPrefab = rockPrefab;
            this.feedbackVisuals = feedbackVisuals;
        }

        public RejectedMarkView RejectedMark => this.rejectedMarkView;

        public void Build(CombatSession session)
        {
            if (this.cellPrefab == null || this.rockPrefab == null)
            {
                throw new System.InvalidOperationException("GridView requires Cell and rock prefabs.");
            }

            this.Clear();
            CombatBoardSnapshot board = session.Board();
            this.root = new GameObject("Grid").transform;
            this.rejectedMarkView = new RejectedMarkView(this.root, this.feedbackVisuals);
            foreach (CellCoord cell in Square.MapCells(board.Width, board.Height))
            {
                GameObject tile = Object.Instantiate(this.cellPrefab, this.root);
                tile.name = $"Cell {cell.x},{cell.z}";
                tile.transform.position = GridWorld.ToWorld(cell, -0.125f);
                Renderer rend = tile.GetComponent<Renderer>();
                if (rend == null)
                {
                    throw new System.InvalidOperationException("Cell prefab is missing a Renderer.");
                }

                rend.sharedMaterial = UrpMaterials.Make(CheckA);
                this.tiles[cell] = rend;
            }

            foreach (CellCoord rockCell in board.Rocks)
            {
                GameObject rock = Object.Instantiate(this.rockPrefab, this.root);
                rock.name = "Rock";
                Vector3 world = GridWorld.ToWorld(rockCell);
                rock.transform.position = new Vector3(world.x, 0.45f, world.z);
                rock.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
                rock.transform.rotation = Quaternion.Euler(0, Random.Range(0, 60), 0);
                Renderer renderer = rock.GetComponent<Renderer>();
                if (renderer == null)
                {
                    throw new System.InvalidOperationException("Rock prefab is missing a Renderer.");
                }

                renderer.sharedMaterial = UrpMaterials.Make(ColorUtil.Hex("3F3A34"));
            }
        }

        public void Paint(CombatBoardSnapshot board)
        {
            foreach (KeyValuePair<CellCoord, Renderer> kv in this.tiles)
            {
                CellCoord cell = kv.Key;
                Color col = (cell.x + cell.z) % 2 == 0 ? CheckA : CheckB;
                if (board.IsAbilityPaint)
                {
                    if (Contains(board.Range, cell))
                    {
                        col = Range;
                    }

                    if (Contains(board.Valid, cell))
                    {
                        col = board.IsValidAlly ? Ally : Enemy;
                    }

                    if (Contains(board.Area, cell))
                    {
                        col = Aoe;
                    }
                }
                else
                {
                    if (board.Reachable.TryGetValue(cell, out int steps) && steps > 0)
                    {
                        col = Contains(board.Path, cell) ? Path : Reach;
                    }
                    else if (cell == board.Hover)
                    {
                        col = Hover;
                    }
                }

                if (cell == board.ActiveCell)
                {
                    col = Active;
                }

                if (Contains(board.Telegraphs, cell))
                {
                    col = (Contains(board.Area, cell) || Contains(board.Path, cell)) ? new Color(1f, 0.45f, 0.3f) : Telegraph;
                }

                UrpMaterials.Tint(kv.Value, col);
            }
        }

        public void RefreshRejectedMark(CombatEncounterSnapshot snapshot, Camera camera)
        {
            if (this.rejectedMarkView == null)
            {
                return;
            }

            CombatRejectedMark mark = snapshot != null ? snapshot.RejectedMark : CombatRejectedMark.None;
            this.rejectedMarkView.Refresh(mark, camera);
        }

        public void Clear()
        {
            this.tiles.Clear();
            this.rejectedMarkView?.Destroy();
            this.rejectedMarkView = null;
            if (this.root == null)
            {
                return;
            }

            Object.Destroy(this.root.gameObject);
            this.root = null;
        }

        private static bool Contains(System.Collections.Generic.IReadOnlyCollection<CellCoord> cells, CellCoord cell)
        {
            if (cells == null)
            {
                return false;
            }

            foreach (CellCoord candidate in cells)
            {
                if (candidate == cell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
