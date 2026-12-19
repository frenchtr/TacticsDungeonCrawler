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

        static Color Hex(string h) => GameCatalog.Hex(h);
        static readonly Color CheckA = Hex("77736B"), CheckB = Hex("6A665F"), C_REACH = Hex("3F8FA8"), C_PATH = Hex("7FE3FF"),
            C_RANGE = Hex("8A7458"), C_ENEMY = Hex("E0503C"), C_ALLY = Hex("4FC27A"), C_AOE = Hex("FFC24A"),
            C_TELE = Hex("A8222A"), C_ACTIVE = Hex("C9A642"), C_HOVER = Hex("9C978C");

        public void Build(CombatSession session)
        {
            var enc = session.Encounter;
            var root = new GameObject("Board").transform;
            for (int x = 0; x < enc.w; x++)
                for (int z = 0; z < enc.h; z++)
                {
                    var t = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    t.name = $"Tile {x},{z}";
                    t.transform.SetParent(root);
                    t.transform.position = new Vector3(x, -0.125f, z);
                    t.transform.localScale = new Vector3(0.96f, 0.25f, 0.96f);
                    Object.Destroy(t.GetComponent<Collider>());
                    var rend = t.GetComponent<Renderer>();
                    rend.sharedMaterial = UrpMaterials.Make(CheckA);
                    tiles[new Vector2Int(x, z)] = rend;
                }
            foreach (var r in enc.rocks)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "Rock";
                g.transform.SetParent(root);
                g.transform.position = new Vector3(r.x, 0.45f, r.y);
                g.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
                g.transform.rotation = Quaternion.Euler(0, Random.Range(0, 60), 0);
                Object.Destroy(g.GetComponent<Collider>());
                g.GetComponent<Renderer>().sharedMaterial = UrpMaterials.Make(Hex("5E5850"));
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
                    if (sp.aoe > 0 && valid.Contains(session.Hover)) Square(session.Hover, sp.aoe, aoe);
                }
                else if (reach.TryGetValue(session.Hover, out int st) && st > 0)
                    foreach (var p in session.Board.PathCells(selected, session.Hover)) path.Add(p);
            }
            else if (session.Units.TryGetValue(session.Turns.ActingUid, out var acting)) active = acting.cell;

            foreach (var t in session.Actions.telegraphs) Square(t.cell, t.radius, tele);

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

        static void Square(Vector2Int c, int r, HashSet<Vector2Int> into)
        {
            for (int x = c.x - r; x <= c.x + r; x++)
                for (int z = c.y - r; z <= c.y + r; z++)
                    into.Add(new Vector2Int(x, z));
        }
    }
}
