using System.Collections;
using System.Collections.Generic;
using Tactics.Combat;
using Tactics.Data;
using Tactics.Input;
using Tactics.Presentation;
using Tactics.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tactics.Bootstrap
{
    public class CombatController : MonoBehaviour
    {
        public string encounterId = "slice1";
        public CombatRules rules = new CombatRules();
        public float enemyStepDelay = 0.35f;
        public Camera cam;
        public InputActionAsset inputActions;

        CombatSession session;
        TacticsInput tacticsInput;
        CombatHud hud;
        BoardView boardView;
        TacticsCamera tacticsCamera;
        readonly Dictionary<int, UnitView> views = new Dictionary<int, UnitView>();
        Dictionary<Vector2Int, int> reach = new Dictionary<Vector2Int, int>();
        static readonly Vector2Int None = new Vector2Int(-1, -1);
        int pendingAfterUid;

        static Color Hex(string h) => GameCatalog.Hex(h);

        void Start()
        {
            session = new CombatSession(encounterId, rules, enemyStepDelay);
            session.Build();
            session.Moved += OnMoved;
            session.AbilityUsed += OnAbilityUsed;
            session.Floated += OnFloated;
            session.UnitDefeated += OnUnitDefeated;

            tacticsInput = new TacticsInput(inputActions);
            tacticsInput.Enable();

            hud = GetComponent<CombatHud>();
            if (!hud) hud = FindAnyObjectByType<CombatHud>();
            if (!hud) hud = gameObject.AddComponent<CombatHud>();
            hud.session = session;
            hud.input = tacticsInput;

            boardView = new BoardView();
            boardView.Build(session);
            SpawnViews();
            SetupCamera();
            hud.cam = cam;
            hud.views = views;
            StartCoroutine(session.RunFight());
        }

        void OnDestroy()
        {
            tacticsInput?.Disable();
        }

        void SpawnViews()
        {
            foreach (var unit in session.Units.Values)
            {
                var g = new GameObject($"{unit.team}_{unit.defId}_{unit.uid}");
                var view = g.AddComponent<UnitView>();
                view.Bind(unit);
                views[unit.uid] = view;
            }
        }

        void SetupCamera()
        {
            var enc = session.Encounter;
            var center = Vector3.zero;
            var rig = new GameObject("CameraRig");
            rig.transform.position = center;
            rig.transform.rotation = Quaternion.Euler(0, 45, 0);
            if (cam == null) cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.gameObject.AddComponent<AudioListener>();
            }
            cam.transform.SetParent(rig.transform, false);
            cam.transform.localPosition = new Vector3(0, 11.47f, -16.38f);
            cam.transform.localRotation = Quaternion.Euler(35, 0, 0);
            cam.orthographic = true;
            float ortho = 5f + enc.radius * 0.9f;
            cam.orthographicSize = ortho;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("23201C");
            tacticsCamera = rig.AddComponent<TacticsCamera>();
            tacticsCamera.cam = cam;
            tacticsCamera.input = tacticsInput;
            tacticsCamera.center = center;
            tacticsCamera.minZoom = 4.5f;
            tacticsCamera.maxZoom = ortho + 3.5f;
            tacticsCamera.panLimit = 3.5f + enc.radius * 0.9f;
            tacticsCamera.isPointerOverUI = () => hud != null && hud.MouseOverUI;
            if (FindAnyObjectByType<Light>() == null)
            {
                var l = new GameObject("Sun").AddComponent<Light>();
                l.type = LightType.Directional;
                l.transform.rotation = Quaternion.Euler(50, -30, 0);
            }
        }

        void OnMoved(MoveResult result)
        {
            StartCoroutine(WalkThenIdle(result));
        }

        IEnumerator WalkThenIdle(MoveResult result)
        {
            if (views.TryGetValue(result.uid, out var view))
                yield return view.Walk(result.path);
            session.FinishWalk();
            if (pendingAfterUid == result.uid)
            {
                int uid = pendingAfterUid;
                pendingAfterUid = 0;
                session.AfterPlayerAction(uid);
            }
        }

        void OnAbilityUsed(AbilityResult result)
        {
            StartCoroutine(ResolveThenIdle(result));
        }

        IEnumerator ResolveThenIdle(AbilityResult result)
        {
            if (result.teleported && views.TryGetValue(result.uid, out var mover))
                mover.SnapToCell();
            foreach (var uid in result.hits)
            {
                if (views.TryGetValue(uid, out var view)) view.SyncFromState();
                if (result.hits.Count > 1) yield return new WaitForSeconds(0.1f);
            }
            yield return new WaitForSeconds(result.telegraph ? 0.05f : 0.15f);
            session.FinishResolve();
            int selfUid = session.ConsumePendingPlayerUid();
            int uidAfter = pendingAfterUid != 0 ? pendingAfterUid : selfUid;
            pendingAfterUid = 0;
            if (uidAfter != 0) session.AfterPlayerAction(uidAfter);
        }

        void OnFloated(FloatCue cue)
        {
            if (!views.TryGetValue(cue.uid, out var view) || view == null) return;
            var pos = view.transform.position + Vector3.up * 1.7f * view.transform.localScale.y
                      + new Vector3(Random.Range(-0.15f, 0.15f), 0, 0);
            Fx.FloatText(pos, cue.text, cue.color);
        }

        void OnUnitDefeated(int uid)
        {
            if (views.TryGetValue(uid, out var view)) view.SyncFromState();
        }

        Vector2Int GroundTile(Vector3 mp)
        {
            var ray = cam.ScreenPointToRay(mp);
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d))
            {
                var p = ray.GetPoint(d);
                var c = Tactics.Combat.Hex.FromWorld(p);
                if (session.Board.InBounds(c)) return c;
            }
            return None;
        }

        void UpdateHover()
        {
            var n = None;
            if (!hud.MouseOverUI)
            {
                var mp = (Vector3)tacticsInput.Pointer;
                n = GroundTile(mp);
                UnitView hu = null;
                if (Physics.Raycast(cam.ScreenPointToRay(mp), out var hit, 200f))
                {
                    var view = hit.collider.GetComponentInParent<UnitView>();
                    if (view != null && view.State != null && view.State.alive) hu = view;
                }
                if (hu != null && !(n != None && session.Board.Occupant(n) > 0))
                {
                    bool useGround = false;
                    if (n != None && session.Selected > 0)
                    {
                        if (session.Pending >= 0)
                        {
                            var sp = session.Actions.Spec(session.Selected, session.Pending);
                            useGround = (sp.target == TargetKind.Tile || sp.target == TargetKind.Area)
                                        && session.Board.ReasonFrom(session.Units[session.Selected], sp, session.Units[session.Selected].cell, n) == "";
                        }
                        else useGround = reach.TryGetValue(n, out int st) && st > 0;
                    }
                    if (!useGround) n = hu.State.cell;
                }
            }
            session.Hover = n;
        }

        void Update()
        {
            if (session == null || !session.Ready || session.Over) return;
            UpdateHover();
            foreach (var view in views.Values) view.SyncFromState();

            if (session.PlayerLocked || !session.Turns.CanAct(session.Selected)) return;
            for (int i = 0; i < 6; i++)
                if (tacticsInput.AbilityPressed(i)) session.ChooseAbility(i);
            if (tacticsInput.EndTurnPressed)
            {
                session.EndTurn();
                return;
            }
            if (tacticsInput.NextHeroPressed) session.NextHero();
            if (session.Pending >= 0 && tacticsInput.CancelPressed) session.Cancel();
            if (tacticsInput.ClickPressed && !hud.MouseOverUI)
            {
                int uid = session.ConfirmWorld();
                if (uid != 0) pendingAfterUid = uid;
            }
        }

        void LateUpdate()
        {
            if (session == null || !session.Ready) return;
            reach = session.Selected > 0 && !session.PlayerLocked && session.Turns.CanAct(session.Selected)
                ? session.Board.Reachable(session.Selected)
                : new Dictionary<Vector2Int, int>();
            boardView.Paint(session, reach);
            foreach (var kv in views)
            {
                var c = kv.Value.State;
                if (c == null || !c.alive) continue;
                Color ring;
                bool emphasis = c.uid == session.Selected || c.uid == session.Turns.ActingUid;
                if (c.uid == session.Selected) ring = Hex("E0C070");
                else if (c.uid == session.Turns.ActingUid) ring = Hex("E09040");
                else if (c.IsHero) ring = session.Turns.CurrentSide == "hero" && !session.Turns.CanAct(c.uid) ? Hex("3E5A70") : Hex("4AA3E0");
                else ring = Hex("C84A3A");
                kv.Value.SetRing(ring, emphasis);
            }
        }
    }
}
