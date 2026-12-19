using System.Collections;
using System.Collections.Generic;
using Tactics.Runtime.Application.Combat;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Presentation.Cameras;
using Tactics.Runtime.Presentation.Hud;
using Tactics.Runtime.Presentation.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Tactics.Runtime.Presentation.Combat
{
    public class CombatEncounter : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UnityEngine.Camera cam;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private CombatHud hud;
        [SerializeField] private GameObject unitPrefab;
        [SerializeField] private GameObject tilePrefab;
        [SerializeField] private GameObject rockPrefab;
        [SerializeField] private GameObject cameraRigPrefab;
        [SerializeField] private GameObject floatingTextPrefab;
        [SerializeField] private Light sun;

        [Header("Encounter")]
        [SerializeField] private string encounterId = "slice1";
        [SerializeField] private bool showEncounterSelect = true;
        [SerializeField] private CombatRules rules = new CombatRules();
        [SerializeField] private float enemyStepDelay = 0.35f;

        private static string replayEncounterId;
        private static bool openPickerOnLoad;
        private static bool replayPending;
        private static PartyOrbLoadout replayOrbLoadout;
        private GameCatalog catalog;
        private PartyOrbLoadout pendingOrbLoadout;

        private CombatSession session;
        private TacticsInput tacticsInput;
        private BoardView boardView;
        private TacticsCamera tacticsCamera;
        private Fx fx;
        private readonly Dictionary<int, UnitView> views = new Dictionary<int, UnitView>();
        private Dictionary<HexCoord, int> reach = new Dictionary<HexCoord, int>();
        private static readonly HexCoord None = HexCoord.None;
        private int pendingAfterUid;

        private void Start()
        {
            this.ValidateDependencies();
            this.catalog = new GameCatalog();
            this.fx = new Fx(this.floatingTextPrefab, this.cam);
            this.tacticsInput = new TacticsInput(this.inputActions);
            this.tacticsInput.Enable();
            this.hud.Bind(null, this.tacticsInput);
            this.hud.ChooseEncounterRequested -= this.ReturnToEncounterSelect;
            this.hud.ChooseEncounterRequested += this.ReturnToEncounterSelect;
            this.hud.ReplayRequested -= this.MarkReplayPending;
            this.hud.ReplayRequested += this.MarkReplayPending;

            if (openPickerOnLoad)
            {
                openPickerOnLoad = false;
                replayPending = false;
                replayEncounterId = null;
                this.hud.ShowEncounterSelect(this.BeginEncounter);
                return;
            }

            if (replayPending && !string.IsNullOrEmpty(replayEncounterId))
            {
                replayPending = false;
                this.pendingOrbLoadout = replayOrbLoadout;
                this.StartCombat(replayEncounterId);
                return;
            }

            replayPending = false;
            if (this.showEncounterSelect)
            {
                this.hud.ShowEncounterSelect(this.BeginEncounter);
                return;
            }

            this.BeginEncounter(this.encounterId);
        }

        private void BeginEncounter(string selectedEncounterId)
        {
            this.hud.HideEncounterSelect();
            replayEncounterId = selectedEncounterId;
            this.encounterId = selectedEncounterId;
            if (this.catalog.Encounters.TryGetValue(selectedEncounterId, out var encounter) && encounter.orbs)
            {
                this.pendingOrbLoadout = PartyOrbLoadout.CreateSandbox(this.catalog);
                this.hud.ShowOrbWorkshop(this.catalog, this.pendingOrbLoadout, this.StartPendingCombat, this.ReturnToEncounterSelect);
                return;
            }

            this.pendingOrbLoadout = null;
            this.StartCombat(selectedEncounterId);
        }

        private void StartPendingCombat()
        {
            this.hud.HideOrbWorkshop();
            replayOrbLoadout = this.pendingOrbLoadout;
            this.StartCombat(this.encounterId);
        }

        private void StartCombat(string selectedEncounterId)
        {
            replayEncounterId = selectedEncounterId;
            this.encounterId = selectedEncounterId;
            this.session = new CombatSession(selectedEncounterId, this.rules, this.enemyStepDelay, this.catalog, new CombatRandom(UnityEngine.Random.Range), this.pendingOrbLoadout);
            this.session.Build();
            this.session.Moved += this.OnMoved;
            this.session.AbilityUsed += this.OnAbilityUsed;
            this.session.Floated += this.OnFloated;
            this.session.UnitDefeated += this.OnUnitDefeated;

            this.hud.Bind(this.session, this.tacticsInput);

            this.boardView = new BoardView(this.tilePrefab, this.rockPrefab);
            this.boardView.Build(this.session);
            this.SpawnViews();
            this.SetupCamera();
            this.hud.SetWorld(this.cam, this.views);
            this.StartCoroutine(this.session.RunFight());
        }

        private void ReturnToEncounterSelect()
        {
            replayEncounterId = null;
            replayOrbLoadout = null;
            replayPending = false;
            openPickerOnLoad = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void MarkReplayPending()
        {
            replayPending = true;
        }

        private void ValidateDependencies()
        {
            if (this.hud == null)
            {
                throw new System.InvalidOperationException("CombatEncounter requires a CombatHud reference.");
            }

            if (this.cam == null)
            {
                throw new System.InvalidOperationException("CombatEncounter requires a camera.");
            }

            if (this.inputActions == null)
            {
                throw new System.InvalidOperationException("CombatEncounter requires an InputActionAsset.");
            }

            if (this.unitPrefab == null || this.tilePrefab == null || this.rockPrefab == null || this.cameraRigPrefab == null || this.floatingTextPrefab == null)
            {
                throw new System.InvalidOperationException("CombatEncounter requires authored prefabs for units, tiles, rocks, camera, and floating text.");
            }

            if (this.sun == null)
            {
                throw new System.InvalidOperationException("CombatEncounter requires a directional light.");
            }
        }

        private void OnDestroy()
        {
            if (this.hud != null)
            {
                this.hud.ChooseEncounterRequested -= this.ReturnToEncounterSelect;
                this.hud.ReplayRequested -= this.MarkReplayPending;
            }

            this.tacticsInput?.Disable();
        }

        private void SpawnViews()
        {
            foreach (var unit in this.session.Units.Values)
            {
                var instance = Instantiate(this.unitPrefab);
                instance.name = $"{unit.team}_{unit.defId}_{unit.uid}";
                var view = instance.GetComponent<UnitView>();
                if (view == null)
                {
                    throw new System.InvalidOperationException("Unit prefab is missing UnitView.");
                }

                view.Bind(unit);
                this.views[unit.uid] = view;
            }
        }

        private void SetupCamera()
        {
            var enc = this.session.Encounter;
            var center = Vector3.zero;
            var rig = Instantiate(this.cameraRigPrefab);
            rig.name = "CameraRig";
            rig.transform.position = center;
            rig.transform.rotation = Quaternion.Euler(0, 45, 0);
            this.cam.transform.SetParent(rig.transform, false);
            this.cam.transform.localPosition = new Vector3(0, 11.47f, -16.38f);
            this.cam.transform.localRotation = Quaternion.Euler(35, 0, 0);
            this.cam.orthographic = true;
            float ortho = 5f + enc.radius * 0.9f;
            this.cam.orthographicSize = ortho;
            this.cam.clearFlags = CameraClearFlags.SolidColor;
            this.cam.backgroundColor = ColorUtil.Hex("23201C");
            this.tacticsCamera = rig.GetComponent<TacticsCamera>();
            if (this.tacticsCamera == null)
            {
                throw new System.InvalidOperationException("Camera rig prefab is missing TacticsCamera.");
            }

            this.tacticsCamera.Configure(this.cam, this.tacticsInput, center, 4.5f, ortho + 3.5f, 3.5f + enc.radius * 0.9f, () => this.hud != null && this.hud.IsMouseOverUI);
        }

        private void OnMoved(MoveResult result)
        {
            this.StartCoroutine(this.WalkThenIdle(result));
        }

        private IEnumerator WalkThenIdle(MoveResult result)
        {
            if (this.views.TryGetValue(result.uid, out var view))
            {
                yield return view.Walk(result.path);
            }

            this.session.FinishWalk();
            if (this.pendingAfterUid == result.uid)
            {
                int uid = this.pendingAfterUid;
                this.pendingAfterUid = 0;
                this.session.AfterPlayerAction(uid);
            }
        }

        private void OnAbilityUsed(AbilityResult result)
        {
            this.StartCoroutine(this.ResolveThenIdle(result));
        }

        private IEnumerator ResolveThenIdle(AbilityResult result)
        {
            if (result.hasTeleported && this.views.TryGetValue(result.uid, out var mover))
            {
                mover.SnapToCell();
            }

            foreach (var uid in result.hits)
            {
                if (this.views.TryGetValue(uid, out var view))
                {
                    view.SyncFromState();
                }

                if (result.hits.Count > 1)
                {
                    yield return new WaitForSeconds(0.1f);
                }
            }

            yield return new WaitForSeconds(result.isTelegraph ? 0.05f : 0.15f);
            this.session.FinishResolve();
            int selfUid = this.session.ConsumePendingPlayerUid();
            int uidAfter = this.pendingAfterUid != 0 ? this.pendingAfterUid : selfUid;
            this.pendingAfterUid = 0;
            if (uidAfter != 0)
            {
                this.session.AfterPlayerAction(uidAfter);
            }
        }

        private void OnFloated(FloatCue cue)
        {
            if (!this.views.TryGetValue(cue.uid, out var view) || view == null)
            {
                return;
            }

            var pos = view.transform.position + Vector3.up * 1.7f * view.transform.localScale.y
                      + new Vector3(Random.Range(-0.15f, 0.15f), 0, 0);
            this.fx.FloatText(pos, cue.text, ColorUtil.ToUnity(cue.color));
        }

        private void OnUnitDefeated(int uid)
        {
            if (this.views.TryGetValue(uid, out var view))
            {
                view.SyncFromState();
            }
        }

        private HexCoord GroundTile(Vector3 mp)
        {
            var ray = this.cam.ScreenPointToRay(mp);
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d))
            {
                var p = ray.GetPoint(d);
                var c = HexWorld.FromWorld(p);
                if (this.session.Board.InBounds(c))
                {
                    return c;
                }
            }

            return None;
        }

        private void UpdateHover()
        {
            var n = None;
            if (!this.hud.IsMouseOverUI)
            {
                var mp = (Vector3)this.tacticsInput.Pointer;
                n = this.GroundTile(mp);
                UnitView hu = null;
                if (Physics.Raycast(this.cam.ScreenPointToRay(mp), out var hit, 200f))
                {
                    var view = hit.collider.GetComponentInParent<UnitView>();
                    if (view != null && view.State != null && view.State.isAlive)
                    {
                        hu = view;
                    }
                }

                if (hu != null && !(n != None && this.session.Board.Occupant(n) > 0))
                {
                    bool useGround = false;
                    if (n != None && this.session.Selected > 0)
                    {
                        if (this.session.Pending >= 0)
                        {
                            var sp = this.session.Actions.Spec(this.session.Selected, this.session.Pending);
                            useGround = (sp.target == TargetKind.Tile || sp.target == TargetKind.Area)
                                        && this.session.Board.ReasonFrom(this.session.Units[this.session.Selected], sp, this.session.Units[this.session.Selected].cell, n) == "";
                        }
                        else
                        {
                            useGround = this.reach.TryGetValue(n, out int st) && st > 0;
                        }
                    }

                    if (!useGround)
                    {
                        n = hu.State.cell;
                    }
                }
            }

            this.session.Hover = n;
        }

        private void Update()
        {
            if (this.session == null || !this.session.isReady || this.session.isOver)
            {
                return;
            }

            this.UpdateHover();
            foreach (var view in this.views.Values)
            {
                view.SyncFromState();
            }

            if (this.session.IsPlayerLocked || !this.session.Turns.CanAct(this.session.Selected))
            {
                return;
            }

            for (int i = 0; i < 6; i++)
            {
                if (this.tacticsInput.WasAbilityPressed(i))
                {
                    this.session.ChooseAbility(i);
                }
            }

            if (this.tacticsInput.WasEndTurnPressed)
            {
                this.session.EndTurn();
                return;
            }

            if (this.tacticsInput.WasNextHeroPressed)
            {
                this.session.NextHero();
            }

            if (this.session.Pending >= 0 && this.tacticsInput.WasCancelPressed)
            {
                this.session.Cancel();
            }

            if (this.tacticsInput.WasClickPressed && !this.hud.IsMouseOverUI)
            {
                int uid = this.session.ConfirmWorld();
                if (uid != 0)
                {
                    this.pendingAfterUid = uid;
                }
            }
        }

        private void LateUpdate()
        {
            if (this.session == null || !this.session.isReady)
            {
                return;
            }

            this.reach = this.session.Selected > 0 && !this.session.IsPlayerLocked && this.session.Turns.CanAct(this.session.Selected)
                ? this.session.Board.Reachable(this.session.Selected)
                : new Dictionary<HexCoord, int>();
            this.boardView.Paint(this.session, this.reach);
            foreach (var kv in this.views)
            {
                var c = kv.Value.State;
                if (c == null || !c.isAlive)
                {
                    continue;
                }

                Color ring;
                bool emphasis = c.uid == this.session.Selected || c.uid == this.session.Turns.ActingUid;
                if (c.uid == this.session.Selected)
                {
                    ring = ColorUtil.Hex("E0C070");
                }
                else if (c.uid == this.session.Turns.ActingUid)
                {
                    ring = ColorUtil.Hex("E09040");
                }
                else if (c.IsHero)
                {
                    ring = this.session.Turns.CurrentSide == "hero" && !this.session.Turns.CanAct(c.uid) ? ColorUtil.Hex("3E5A70") : ColorUtil.Hex("4AA3E0");
                }
                else
                {
                    ring = ColorUtil.Hex("C84A3A");
                }

                kv.Value.SetRing(ring, emphasis);
            }
        }
    }
}
