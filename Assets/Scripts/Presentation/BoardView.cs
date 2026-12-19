using System.Collections.Generic;
using Tactics.Combat;
using Tactics.Data;
using Tactics.Session;
using UnityEngine;

namespace Tactics.Presentation
{
    public class BoardView
    {
        readonly Dictionary<Vector2Int, Renderer> tiles = new Dictionary<Vector2Int, Renderer>();
        static readonly Vector2Int None = new Vector2Int(-1, -1);
        static Mesh hexMesh;

        static Color HexColor(string h) => GameCatalog.Hex(h);
        static readonly Color CheckA = HexColor("6E6A62"), CheckB = HexColor("68645C"), C_REACH = HexColor("3A8EAE"), C_PATH = HexColor("8BE7FF"),
            C_RANGE = HexColor("8A6A3A"), C_ENEMY = HexColor("D24A3A"), C_ALLY = HexColor("3EAE68"), C_AOE = HexColor("E0B04A"),
            C_TELE = HexColor("A8222A"), C_ACTIVE = HexColor("D4B06A"), C_HOVER = HexColor("B0AAA0");

        public void Build(CombatSession session)
        {
            var enc = session.Encounter;
            var root = new GameObject("Board").transform;
            var mesh = HexMesh();
            foreach (var cell in Hex.MapCells(enc.radius))
            {
                var t = new GameObject($"Tile {cell.x},{cell.y}");
                t.transform.SetParent(root);
                t.transform.position = Hex.ToWorld(cell, -0.125f);
                t.AddComponent<MeshFilter>().sharedMesh = mesh;
                var rend = t.AddComponent<MeshRenderer>();
                rend.sharedMaterial = UrpMaterials.Make(CheckA);
                tiles[cell] = rend;
            }
            foreach (var r in enc.rocks)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "Rock";
                g.transform.SetParent(root);
                var world = Hex.ToWorld(r);
                g.transform.position = new Vector3(world.x, 0.45f, world.z);
                g.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
                g.transform.rotation = Quaternion.Euler(0, Random.Range(0, 60), 0);
                Object.Destroy(g.GetComponent<Collider>());
                g.GetComponent<Renderer>().sharedMaterial = UrpMaterials.Make(HexColor("3F3A34"));
            }
        }

        public void Paint(CombatSession session, Dictionary<Vector2Int, int> reach)
        {
            var range = new HashSet<Vector2Int>();
            var valid = new HashSet<Vector2Int>();
            var aoe = new HashSet<Vector2Int>();
            var path = new HashSet<Vector2Int>();
            var tele = new HashSet<Vector2Int>();
            bool ability = false, validAlly = false;
            var active = None;
            int selected = session.Selected;
            UnitState sel = selected > 0 && session.Units.TryGetValue(selected, out var s0) ? s0 : null;
            if (sel != null && !session.PlayerLocked)
            {
                active = sel.cell;
                var sp = session.Actions.Spec(selected, session.Pending >= 0 ? session.Pending : session.HoverAction);
                if (sp != null)
                {
                    ability = true;
                    session.Board.Cells(sel, sp, range, valid);
                    validAlly = sp.target == TargetKind.Ally || sp.target == TargetKind.Tile;
                    if (sp.aoe > 0 && valid.Contains(session.Hover)) Hex.Disk(session.Hover, sp.aoe, aoe);
                }
                else if (reach.TryGetValue(session.Hover, out int st) && st > 0)
                    foreach (var p in session.Board.PathCells(selected, session.Hover)) path.Add(p);
            }
            else if (session.Units.TryGetValue(session.Turns.ActingUid, out var acting)) active = acting.cell;

            foreach (var t in session.Actions.telegraphs) Hex.Disk(t.cell, t.radius, tele);

            foreach (var kv in tiles)
            {
                var k = kv.Key;
                Color col = (k.x + k.y) % 2 == 0 ? CheckA : CheckB;
                if (ability)
                {
                    if (range.Contains(k)) col = C_RANGE;
                    if (valid.Contains(k)) col = validAlly ? C_ALLY : C_ENEMY;
                    if (aoe.Contains(k)) col = C_AOE;
                }
                else
                {
                    if (reach.TryGetValue(k, out int st) && st > 0) col = path.Contains(k) ? C_PATH : C_REACH;
                    else if (k == session.Hover) col = C_HOVER;
                }
                if (k == active) col = C_ACTIVE;
                if (tele.Contains(k)) col = (aoe.Contains(k) || path.Contains(k)) ? new Color(1f, 0.45f, 0.3f) : C_TELE;
                UrpMaterials.Tint(kv.Value, col);
            }
        }

        static Mesh HexMesh()
        {
            if (hexMesh != null) return hexMesh;
            const float inset = 0.96f;
            float size = Hex.Size * inset;
            const float halfH = 0.125f;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            Vector3 Corner(int i, float y)
            {
                float angle = Mathf.Deg2Rad * (60f * i - 30f);
                return new Vector3(size * Mathf.Cos(angle), y, size * Mathf.Sin(angle));
            }

            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, halfH, 0f));
            int topStart = verts.Count;
            for (int i = 0; i < 6; i++) verts.Add(Corner(i, halfH));
            for (int i = 0; i < 6; i++)
            {
                tris.Add(topCenter);
                tris.Add(topStart + (i + 1) % 6);
                tris.Add(topStart + i);
            }

            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -halfH, 0f));
            int botStart = verts.Count;
            for (int i = 0; i < 6; i++) verts.Add(Corner(i, -halfH));
            for (int i = 0; i < 6; i++)
            {
                tris.Add(botCenter);
                tris.Add(botStart + i);
                tris.Add(botStart + (i + 1) % 6);
            }

            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                int v = verts.Count;
                verts.Add(Corner(i, halfH));
                verts.Add(Corner(next, halfH));
                verts.Add(Corner(next, -halfH));
                verts.Add(Corner(i, -halfH));
                tris.Add(v);
                tris.Add(v + 1);
                tris.Add(v + 2);
                tris.Add(v);
                tris.Add(v + 2);
                tris.Add(v + 3);
            }

            hexMesh = new Mesh { name = "HexTile" };
            hexMesh.SetVertices(verts);
            hexMesh.SetTriangles(tris, 0);
            hexMesh.RecalculateNormals();
            hexMesh.RecalculateBounds();
            return hexMesh;
        }
    }
}
