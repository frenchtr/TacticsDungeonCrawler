using System.Collections.Generic;
using Tactics.Data;
using Tactics.Input;
using Tactics.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tactics.Presentation
{
    public class CombatHud : MonoBehaviour
    {
        [System.NonSerialized] public CombatSession session;
        public Camera cam;
        [System.NonSerialized] public TacticsInput input;
        [System.NonSerialized] public Dictionary<int, UnitView> views;
        readonly List<Rect> rects = new List<Rect>();
        float scale = 1f;
        GUIStyle label, small, center, centerWrap, left, button, title, plate, box;

        public bool MouseOverUI
        {
            get
            {
                Vector2 screen = PointerScreen();
                var m = new Vector2(screen.x, Screen.height - screen.y) / scale;
                foreach (var r in rects) if (r.Contains(m)) return true;
                return false;
            }
        }

        Vector2 PointerScreen()
        {
            if (input != null) return input.Pointer;
            if (Event.current != null)
            {
                var e = Event.current.mousePosition;
                return new Vector2(e.x * scale, Screen.height - e.y * scale);
            }
            return Vector2.zero;
        }

        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 15, wordWrap = true };
            small = new GUIStyle(label) { fontSize = 13 };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            centerWrap = new GUIStyle(label) { alignment = TextAnchor.UpperCenter };
            title = new GUIStyle(label) { fontSize = 36, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            plate = new GUIStyle(label) { fontSize = 11, alignment = TextAnchor.LowerCenter, wordWrap = false };
            box = new GUIStyle(GUI.skin.box) { richText = true, fontSize = 14, alignment = TextAnchor.UpperLeft, wordWrap = true, padding = new RectOffset(10, 10, 8, 8) };
            button = new GUIStyle(GUI.skin.button) { richText = true, fontSize = 14, wordWrap = true };
            left = new GUIStyle(button) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(10, 10, 6, 6) };
        }

        Rect Panel(Rect r)
        {
            rects.Add(r);
            GUI.Box(r, GUIContent.none);
            GUI.Box(r, GUIContent.none);
            return r;
        }

        static Rect Inset(Rect r) => new Rect(r.x + 10, r.y + 6, r.width - 20, r.height - 12);

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (session == null || !session.Ready) return;
            Styles();
            scale = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float W = Screen.width / scale, H = Screen.height / scale;
            rects.Clear();
            var ev = Event.current;

            DrawPlates();

            var br = Panel(new Rect(W / 2 - 430, 8, 860, 40));
            GUI.Label(br, Time.time < session.FlashUntil ? $"<color=#FFD54A>{session.FlashText}</color>" : session.Banner, center);

            for (int i = 0; i < session.HeroUids.Count; i++)
            {
                var c = session.Units[session.HeroUids[i]];
                var r = new Rect(10, 60 + i * 74, 250, 68);
                rects.Add(r);
                string txt = (c.uid == session.Selected ? "> " : "") + $"<b>{c.Tag}</b> <size=12><color=#B8B0A0>{c.className}</color></size>\n";
                txt += c.alive
                    ? $"HP {c.hp}/{c.maxHp}   AP {c.ap}/{c.maxAp}" + (c.done ? "  <color=#888888>done</color>" : "") + $"\n<size=12>{c.StatusLine()}</size>"
                    : "<color=#FF6A5A>Fallen</color>";
                if (GUI.Button(r, txt, left)) session.PartyClicked(i);
            }

            int hov = -1;
            if (session.Selected > 0 && session.Turns.CanAct(session.Selected) && !session.Over)
            {
                int n = session.Actions.Count(session.Selected);
                float bw = 150, total = n * (bw + 6) + 130;
                float x0 = W / 2 - total / 2, y0 = H - 78;
                for (int i = 0; i < n; i++)
                {
                    var sp = session.Actions.Spec(session.Selected, i);
                    var r = new Rect(x0 + i * (bw + 6), y0, bw, 68);
                    rects.Add(r);
                    bool ok = session.Actions.Check(session.Selected, i) == "";
                    int cd = session.Units[session.Selected].cooldowns[i];
                    string t = $"<b>{i + 1}. {sp.name}</b>\n{session.Actions.Cost(session.Selected, i)} AP" + (cd > 0 ? $"  cd {cd}" : "");
                    if (session.Pending == i) t = $"<color=#FFD54A>{t}</color>";
                    else if (!ok) t = $"<color=#808080>{t}</color>";
                    if (GUI.Button(r, t, button)) session.ChooseAbility(i);
                    if (ev.type == EventType.Repaint && r.Contains(ev.mousePosition)) hov = i;
                }
                var er = new Rect(x0 + n * (bw + 6) + 10, y0, 120, 68);
                rects.Add(er);
                if (GUI.Button(er, "<b>End Turn</b>\n<size=12>Space</size>", button)) session.EndTurn();
                if (hov >= 0)
                {
                    var tr = Panel(new Rect(W / 2 - 230, y0 - 160, 460, 150));
                    GUI.Label(Inset(tr), session.Actions.Describe(session.Selected, hov), small);
                }
            }
            if (ev.type == EventType.Repaint) session.HoverAction = hov;

            var lr = Panel(new Rect(W - 380, 60, 370, 240));
            GUI.Label(Inset(lr), string.Join("\n", session.LogLines), small);

            GUI.Label(new Rect(10, H - 46, 520, 40),
                $"<color=#B8B0A0>Round {session.Turns.Round}   LMB move/target · 1-6 actions · Space end turn · Tab next hero · RMB/Esc cancel · WASD/QE/wheel camera</color>", small);

            int o = session.Board.InBounds(session.Hover) ? session.Board.Occupant(session.Hover) : 0;
            if (o > 0 && session.Units[o].alive && session.ResultTitle == null)
            {
                var c = session.Units[o];
                string txt = c.Describe();
                int prevAction = session.Pending >= 0 ? session.Pending : session.HoverAction;
                if (session.Selected > 0 && prevAction >= 0 && session.Actions.CheckTarget(session.Selected, prevAction, session.Hover) == "")
                {
                    var p = session.Actions.Predict(session.Selected, prevAction, o);
                    if (p.max > 0) txt += $"\n<color=#FFD54A>{session.Actions.Spec(session.Selected, prevAction).name}: {p.min}-{p.max} damage</color>";
                }
                var m = ev.mousePosition;
                float tipH = 200f;
                GUI.Box(new Rect(Mathf.Min(m.x + 18, W - 330), Mathf.Min(m.y + 18, H - tipH - 10), 320, tipH), txt, box);
            }

            if (session.ResultTitle != null)
            {
                var r = Panel(new Rect(W / 2 - 240, H / 2 - 120, 480, 240));
                GUI.Label(new Rect(r.x, r.y + 16, r.width, 50), session.ResultTitle == "Victory" ? "<color=#FFD54A>Victory</color>" : "<color=#FF6A5A>Defeat</color>", title);
                GUI.Label(new Rect(r.x + 20, r.y + 76, r.width - 40, 90), session.ResultBody, centerWrap);
                if (GUI.Button(new Rect(r.x + r.width / 2 - 80, r.y + r.height - 60, 160, 40), "<b>Play again</b>", button))
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        void DrawPlates()
        {
            if (cam == null || views == null) return;
            foreach (var kv in views)
            {
                var view = kv.Value;
                if (view == null || view.State == null || !view.State.alive) continue;
                var c = view.State;
                var sp = cam.WorldToScreenPoint(view.transform.position + Vector3.up * (1.45f * view.transform.localScale.y));
                if (sp.z < 0) continue;
                var p = new Vector2(sp.x / scale, (Screen.height - sp.y) / scale);
                var bg = new Rect(p.x - 26, p.y - 4, 52, 7);
                Fill(bg, new Color(0, 0, 0, 0.7f));
                Fill(new Rect(bg.x + 1, bg.y + 1, 50f * c.hp / c.maxHp, 5), c.IsHero ? GameCatalog.Hex("5CD27A") : GameCatalog.Hex("E0503C"));
                GUI.Label(new Rect(p.x - 60, p.y - 22, 120, 18), c.displayName, plate);

                int prevAction = session.Pending >= 0 ? session.Pending : session.HoverAction;
                if (session.Selected > 0 && prevAction >= 0 && session.Actions.CheckTarget(session.Selected, prevAction, c.cell) == "")
                {
                    var pr = session.Actions.Predict(session.Selected, prevAction, c.uid);
                    if (pr.max > 0)
                        GUI.Label(new Rect(p.x - 60, p.y + 4, 120, 18), $"<color=#FFD54A>{pr.min}-{pr.max}</color>", plate);
                }
            }
        }
    }
}
