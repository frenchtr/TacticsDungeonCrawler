using System.Collections;
using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Presentation.Cameras;
using Tactics.Runtime.Presentation.Hud;
using Tactics.Runtime.Presentation.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using Grid = Tactics.Runtime.Domain.Grid.Grid;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Temporary Combat Encounter collaborator for views, input, pause, and fight timing.
    /// </summary>
    public sealed class CombatFight
    {
        private static readonly CellCoord None = CellCoord.None;

        private readonly MonoBehaviour host;
        private readonly Camera cam;
        private readonly CombatHud hud;
        private readonly GameObject characterPrefab;
        private readonly GameObject cellPrefab;
        private readonly GameObject rockPrefab;
        private readonly GameObject cameraRigPrefab;
        private readonly GameObject floatingTextPrefab;
        private readonly CombatRules rules;
        private readonly float enemyStepDelay;
        private readonly GameCatalog catalog;
        private readonly TacticsInput tacticsInput;
        private readonly Dictionary<int, CharacterView> views = new Dictionary<int, CharacterView>();

        private CombatSession session;
        private GridView gridView;
        private TacticsCamera tacticsCamera;
        private Fx fx;
        private Dictionary<CellCoord, int> reach = new Dictionary<CellCoord, int>();
        private int pendingAfterUid;
        private bool isPaused;
        private GameObject cameraRig;
        private Transform cameraOriginalParent;
        private Vector3 cameraOriginalLocalPosition;
        private Quaternion cameraOriginalLocalRotation;

        public CombatFight(
            MonoBehaviour host,
            Camera cam,
            CombatHud hud,
            GameObject characterPrefab,
            GameObject cellPrefab,
            GameObject rockPrefab,
            GameObject cameraRigPrefab,
            GameObject floatingTextPrefab,
            CombatRules rules,
            float enemyStepDelay,
            GameCatalog catalog,
            TacticsInput tacticsInput)
        {
            this.host = host;
            this.cam = cam;
            this.hud = hud;
            this.characterPrefab = characterPrefab;
            this.cellPrefab = cellPrefab;
            this.rockPrefab = rockPrefab;
            this.cameraRigPrefab = cameraRigPrefab;
            this.floatingTextPrefab = floatingTextPrefab;
            this.rules = rules;
            this.enemyStepDelay = enemyStepDelay;
            this.catalog = catalog;
            this.tacticsInput = tacticsInput;
        }

        public CombatSession Session => this.session;

        public bool IsOver => this.session != null && this.session.isOver;

        public bool IsVictory => this.session != null && this.session.ResultTitle == "Victory";

        public void Start(IEncounterTemplate encounter, Party party)
        {
            this.fx = new Fx(this.floatingTextPrefab, this.cam);
            this.session = new CombatSession(
                encounter,
                this.rules,
                this.enemyStepDelay,
                this.catalog,
                new CombatRandom(UnityEngine.Random.Range),
                party != null ? party.Orbs : null,
                party);
            this.session.Build();
            this.session.Moved += this.OnMoved;
            this.session.AbilityUsed += this.OnAbilityUsed;
            this.session.Floated += this.OnFloated;
            this.session.CharacterDefeated += this.OnCharacterDefeated;

            this.hud.SetCatalog(this.catalog);
            this.hud.Bind(this.session, this.tacticsInput);
            this.hud.SetRunParty(this.catalog, party);
            this.hud.HideAllShellScreens();

            this.gridView = new GridView(this.cellPrefab, this.rockPrefab);
            this.gridView.Build(this.session);
            this.SpawnViews();
            this.SetupCamera();
            this.hud.SetWorld(this.cam, this.views);
            this.host.StartCoroutine(this.session.RunFight());
        }

        public void Tick()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (this.hud != null && this.hud.IsPartyOpen)
                {
                    this.hud.ClosePartyBuild();
                }
                else if (this.isPaused)
                {
                    this.Resume();
                }
                else
                {
                    this.Pause();
                }
            }

            if (this.isPaused || this.session == null || !this.session.isReady || this.session.isOver)
            {
                return;
            }

            this.UpdateHover();
            foreach (CharacterView view in this.views.Values)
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

            if (this.tacticsInput.WasNextPartyMemberPressed)
            {
                this.session.NextPartyMember();
            }

            if (this.session.Pending >= 0 && this.tacticsInput.WasCancelPressed)
            {
                this.session.Cancel();
            }

            if (this.tacticsInput.WasClickPressed && !this.hud.IsMouseOverUI && !this.hud.ConsumedUiClick && !this.hud.IsPartyOpen)
            {
                int uid = this.session.ConfirmWorld();
                if (uid != 0)
                {
                    this.pendingAfterUid = uid;
                }
            }
        }

        public void LateTick()
        {
            if (this.session == null || !this.session.isReady)
            {
                return;
            }

            this.reach = this.session.Selected > 0 && !this.session.IsPlayerLocked && this.session.Turns.CanAct(this.session.Selected)
                ? this.session.Grid.Reachable(this.session.Selected)
                : new Dictionary<CellCoord, int>();
            this.gridView.Paint(this.session, this.reach);
            foreach (KeyValuePair<int, CharacterView> kv in this.views)
            {
                CharacterSnapshot snapshot = kv.Value.Snapshot;
                if (snapshot == null || !snapshot.IsAlive)
                {
                    continue;
                }

                Color ring;
                bool emphasis = snapshot.Uid == this.session.Selected || snapshot.Uid == this.session.Turns.ActingUid;
                if (snapshot.Uid == this.session.Selected)
                {
                    ring = ColorUtil.Hex("E0C070");
                }
                else if (snapshot.Uid == this.session.Turns.ActingUid)
                {
                    ring = ColorUtil.Hex("E09040");
                }
                else if (snapshot.IsPartyMember)
                {
                    ring = this.session.Turns.CurrentSide == "party" && !this.session.Turns.CanAct(snapshot.Uid)
                        ? ColorUtil.Hex("3E5A70")
                        : ColorUtil.Hex("4AA3E0");
                }
                else
                {
                    ring = ColorUtil.Hex("C84A3A");
                }

                kv.Value.SetRing(ring, emphasis);
            }
        }

        public void Pause()
        {
            if (this.session == null || !this.session.isReady || this.session.isOver || this.isPaused)
            {
                return;
            }

            this.isPaused = true;
            Time.timeScale = 0f;
            this.hud.ShowPause();
        }

        public void Resume()
        {
            this.isPaused = false;
            Time.timeScale = 1f;
            this.hud.HidePause();
        }

        public void TearDown()
        {
            Time.timeScale = 1f;
            this.isPaused = false;
            this.host.StopAllCoroutines();
            if (this.session != null)
            {
                this.session.Moved -= this.OnMoved;
                this.session.AbilityUsed -= this.OnAbilityUsed;
                this.session.Floated -= this.OnFloated;
                this.session.CharacterDefeated -= this.OnCharacterDefeated;
            }

            foreach (CharacterView view in this.views.Values)
            {
                if (view != null)
                {
                    Object.Destroy(view.gameObject);
                }
            }

            this.views.Clear();
            this.gridView?.Clear();
            if (this.cameraRig != null)
            {
                if (this.cam != null)
                {
                    this.cam.transform.SetParent(this.cameraOriginalParent, false);
                    this.cam.transform.localPosition = this.cameraOriginalLocalPosition;
                    this.cam.transform.localRotation = this.cameraOriginalLocalRotation;
                }

                Object.Destroy(this.cameraRig);
                this.cameraRig = null;
            }

            this.session = null;
            this.gridView = null;
            this.hud.HideResult();
            this.hud.Bind(null, this.tacticsInput);
        }

        private void SpawnViews()
        {
            foreach (var character in this.session.Characters.Values)
            {
                GameObject instance = Object.Instantiate(this.characterPrefab);
                instance.name = $"{character.Side}_{character.TemplateId}_{character.Uid}";
                CharacterView view = instance.GetComponent<CharacterView>();
                if (view == null)
                {
                    throw new System.InvalidOperationException("Character prefab is missing CharacterView.");
                }

                int characterId = character.Uid;
                view.Bind(characterId, character.BodyScale, () => this.session.Snapshot(characterId));
                this.views[character.Uid] = view;
            }
        }

        private void SetupCamera()
        {
            this.cameraOriginalParent = this.cam.transform.parent;
            this.cameraOriginalLocalPosition = this.cam.transform.localPosition;
            this.cameraOriginalLocalRotation = this.cam.transform.localRotation;

            IEncounterTemplate encounter = this.session.Encounter;
            Vector3 center = Vector3.zero;
            this.cameraRig = Object.Instantiate(this.cameraRigPrefab);
            this.cameraRig.name = "CameraRig";
            this.cameraRig.transform.position = center;
            this.cameraRig.transform.rotation = Quaternion.Euler(0, 45, 0);
            this.cam.transform.SetParent(this.cameraRig.transform, false);
            this.cam.transform.localPosition = new Vector3(0, 11.47f, -16.38f);
            this.cam.transform.localRotation = Quaternion.Euler(35, 0, 0);
            this.cam.orthographic = true;
            float ortho = 5f + encounter.Radius * 0.9f;
            this.cam.orthographicSize = ortho;
            this.cam.clearFlags = CameraClearFlags.SolidColor;
            this.cam.backgroundColor = ColorUtil.Hex("23201C");
            this.tacticsCamera = this.cameraRig.GetComponent<TacticsCamera>();
            if (this.tacticsCamera == null)
            {
                throw new System.InvalidOperationException("Camera rig prefab is missing TacticsCamera.");
            }

            this.tacticsCamera.Configure(this.cam, this.tacticsInput, center, 4.5f, ortho + 3.5f, 3.5f + encounter.Radius * 0.9f, () => this.hud != null && this.hud.IsMouseOverUI);
        }

        private void OnMoved(MoveResult result)
        {
            this.host.StartCoroutine(this.WalkThenIdle(result));
        }

        private IEnumerator WalkThenIdle(MoveResult result)
        {
            if (this.views.TryGetValue(result.uid, out CharacterView view))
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
            this.host.StartCoroutine(this.ResolveThenIdle(result));
        }

        private IEnumerator ResolveThenIdle(AbilityResult result)
        {
            if (result.hasTeleported && this.views.TryGetValue(result.uid, out CharacterView mover))
            {
                mover.SnapToCell();
            }

            foreach (int uid in result.hits)
            {
                if (this.views.TryGetValue(uid, out CharacterView view))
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
            if (!this.views.TryGetValue(cue.uid, out CharacterView view) || view == null)
            {
                return;
            }

            Vector3 pos = view.transform.position + Vector3.up * 1.7f * view.transform.localScale.y
                      + new Vector3(Random.Range(-0.15f, 0.15f), 0, 0);
            this.fx.FloatText(pos, cue.text, ColorUtil.ToUnity(cue.color));
        }

        private void OnCharacterDefeated(int uid)
        {
            if (this.views.TryGetValue(uid, out CharacterView view))
            {
                view.SyncFromState();
            }
        }

        private CellCoord GroundCell(Vector3 pointer)
        {
            Ray ray = this.cam.ScreenPointToRay(pointer);
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance))
            {
                Vector3 point = ray.GetPoint(distance);
                CellCoord cell = GridWorld.FromWorld(point);
                if (this.session.Grid.InBounds(cell))
                {
                    return cell;
                }
            }

            return None;
        }

        private void UpdateHover()
        {
            CellCoord hover = None;
            if (!this.hud.IsMouseOverUI)
            {
                Vector3 pointer = this.tacticsInput.Pointer;
                hover = this.GroundCell(pointer);
                CharacterView hoveredView = null;
                if (Physics.Raycast(this.cam.ScreenPointToRay(pointer), out RaycastHit hit, 200f))
                {
                    CharacterView view = hit.collider.GetComponentInParent<CharacterView>();
                    if (view != null && view.Snapshot != null && view.Snapshot.IsAlive)
                    {
                        hoveredView = view;
                    }
                }

                if (hoveredView != null && !(hover != None && this.session.Grid.Occupant(hover) > 0))
                {
                    bool useGround = false;
                    if (hover != None && this.session.Selected > 0)
                    {
                        if (this.session.Pending >= 0)
                        {
                            var spec = this.session.Actions.Spec(this.session.Selected, this.session.Pending);
                            useGround = (spec.Target == TargetKind.Cell || spec.Target == TargetKind.Area)
                                        && this.session.Grid.ReasonFrom(this.session.Characters[this.session.Selected], spec, this.session.Characters[this.session.Selected].Cell, hover) == "";
                        }
                        else
                        {
                            useGround = this.reach.TryGetValue(hover, out int steps) && steps > 0;
                        }
                    }

                    if (!useGround)
                    {
                        hover = hoveredView.Snapshot.Cell;
                    }
                }
            }

            this.session.Hover = hover;
        }
    }
}
