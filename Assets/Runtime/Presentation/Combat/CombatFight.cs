using System.Collections;
using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Audio;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Presentation.Cameras;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Runtime.Presentation.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Binds Combat Encounter views, input, pause, and fight timing to the Adventure-owned coordinator.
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
        private readonly ICombatPresentationClock clock;
        private readonly CombatFeedbackVisuals feedbackVisuals;
        private readonly IAudioService audioService;
        private readonly Dictionary<int, CharacterView> views = new Dictionary<int, CharacterView>();
        private readonly Dictionary<int, ViewAudioBinding> viewAudio = new Dictionary<int, ViewAudioBinding>();
        private int audioGeneration;
        private int turnSequence;

        private CombatSession session;
        private GridView gridView;
        private TacticsCamera tacticsCamera;
        private Fx fx;
        private bool isPaused;
        private bool playtestOwnsCommands;
        private int lastObservedFrameCount = -1;
        private float lastFrameChangeRealtime;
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
            TacticsInput tacticsInput,
            ICombatPresentationClock clock = null,
            CombatFeedbackVisuals feedbackVisuals = null,
            IAudioService audioService = null)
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
            this.clock = clock ?? new UnityCombatPresentationClock();
            this.feedbackVisuals = feedbackVisuals;
            this.audioService = audioService;
        }

        public CombatSession Session => this.session;

        public CharacterView CharacterViewFor(int uid)
        {
            if (this.views.TryGetValue(uid, out CharacterView view) && view != null)
            {
                return view;
            }

            return null;
        }

        public bool IsOver => this.session != null && this.session.isOver;

        public bool IsVictory => this.session != null && this.session.Outcome().IsVictory;

        public void Start(CombatSession combat, PartyModel party)
        {
            this.fx = new Fx(this.floatingTextPrefab, this.cam);
            this.session = combat ?? throw new System.ArgumentNullException(nameof(combat));
            this.session.Moved += this.OnMoved;
            this.session.AbilityUsed += this.OnAbilityUsed;
            this.session.Floated += this.OnFloated;
            this.session.CharacterDefeated += this.OnCharacterDefeated;
            this.BindAudio();

            this.hud.SetCatalog(this.catalog);
            this.hud.Bind(this.session, this.tacticsInput);
            this.hud.SetRunParty(this.catalog, party);
            this.hud.HideAllShellScreens();

            this.gridView = new GridView(this.cellPrefab, this.rockPrefab, this.feedbackVisuals);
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
                    this.hud.HandlePartyPanelEscape();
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

            if (this.audioService != null && this.session != null)
            {
                this.audioService.SetCombatBusy(this.session.IsBusy);
            }

            if (this.isPaused || this.session == null || !this.session.isReady || this.session.isOver)
            {
                return;
            }

            this.ObservePlaytestFrames();
            if (!this.playtestOwnsCommands)
            {
                this.UpdateHover();
            }

            this.SyncAllViews();

            if (this.session.IsPlayerLocked || !this.session.CanAct(this.session.Selected))
            {
                return;
            }

            bool searchOwnsKeyboard = this.hud != null && this.hud.HasFocusedPartySearch;
            if (!searchOwnsKeyboard)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (this.tacticsInput.WasAbilityPressed(i))
                    {
                        this.session.Submit(CombatCommand.ChooseAbility(i));
                    }
                }

                if (this.tacticsInput.WasEndTurnPressed)
                {
                    this.session.Submit(CombatCommand.EndTurn());
                    return;
                }

                if (this.tacticsInput.WasNextPartyMemberPressed)
                {
                    this.session.Submit(CombatCommand.NextPartyMember());
                }
            }

            if (this.session.Pending >= 0 && this.tacticsInput.WasCancelPressed && (this.hud == null || !this.hud.IsPartyOpen))
            {
                this.session.Submit(CombatCommand.Cancel());
            }

            if (this.tacticsInput.WasClickPressed && !this.hud.IsMouseOverUI && !this.hud.ConsumedUiClick && !this.hud.IsPartyOpen)
            {
                this.session.Submit(CombatCommand.Confirm());
            }
        }

        public void LateTick()
        {
            if (this.session == null || !this.session.isReady)
            {
                return;
            }

            CombatBoardSnapshot board = this.session.Board();
            this.gridView.Paint(board);
            this.gridView.RefreshRejectedMark(this.session.EncounterSnapshot(), this.cam);
            foreach (KeyValuePair<int, CharacterView> kv in this.views)
            {
                CharacterSnapshot snapshot = kv.Value.Snapshot;
                if (snapshot == null || !snapshot.IsAlive)
                {
                    continue;
                }

                Color ring;
                bool emphasis = snapshot.Uid == this.session.Selected || snapshot.Uid == this.session.ActingUid;
                if (snapshot.Uid == this.session.Selected)
                {
                    ring = ColorUtil.Hex("E0C070");
                }
                else if (snapshot.Uid == this.session.ActingUid)
                {
                    ring = ColorUtil.Hex("E09040");
                }
                else if (snapshot.Side == "party")
                {
                    ring = this.session.CurrentSide == "party" && !this.session.CanAct(snapshot.Uid)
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

        public void SetPlaytestOwnsCommands(bool ownsCommands)
        {
            this.playtestOwnsCommands = ownsCommands;
        }

        public void ObservePlaytestFrames()
        {
            if (this.lastObservedFrameCount < 0 || Time.frameCount != this.lastObservedFrameCount)
            {
                this.lastFrameChangeRealtime = Time.realtimeSinceStartup;
            }

            this.lastObservedFrameCount = Time.frameCount;
        }

        public bool FramesAreAdvancing(float staleSeconds)
        {
            if (this.lastObservedFrameCount < 0)
            {
                return false;
            }

            if (Time.frameCount != this.lastObservedFrameCount)
            {
                return true;
            }

            return Time.realtimeSinceStartup - this.lastFrameChangeRealtime <= staleSeconds;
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
            if (this.audioService != null)
            {
                this.audioService.PauseCombat();
                this.audioService.Play("ui_combat_pause");
            }
        }

        public void Resume()
        {
            this.isPaused = false;
            Time.timeScale = 1f;
            this.hud.HidePause();
            if (this.audioService != null)
            {
                this.audioService.ResumeCombat();
                this.audioService.Play("ui_combat_pause");
            }
        }

        public void TearDown()
        {
            Time.timeScale = 1f;
            this.isPaused = false;
            if (this.audioService != null && this.audioGeneration != 0)
            {
                this.audioService.EndCombat(this.audioGeneration);
            }

            this.host.StopAllCoroutines();
            this.UnbindAudio();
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
            foreach (int uid in this.session.PresentUids)
            {
                CharacterSnapshot snapshot = this.session.Snapshot(uid);
                if (snapshot == null)
                {
                    continue;
                }

                GameObject instance = Object.Instantiate(this.characterPrefab);
                instance.name = $"{snapshot.Side}_{snapshot.TemplateId}_{snapshot.Uid}";
                CharacterView view = instance.GetComponent<CharacterView>();
                if (view == null)
                {
                    throw new System.InvalidOperationException("Character prefab is missing CharacterView.");
                }

                int characterId = snapshot.Uid;
                view.Bind(characterId, snapshot.BodyScale, () => this.session.Snapshot(characterId));
                view.SetClock(this.clock);
                this.BindViewAudio(view);
                this.views[snapshot.Uid] = view;
            }
        }

        private void SetupCamera()
        {
            this.cameraOriginalParent = this.cam.transform.parent;
            this.cameraOriginalLocalPosition = this.cam.transform.localPosition;
            this.cameraOriginalLocalRotation = this.cam.transform.localRotation;

            IEncounterTemplate encounter = this.session.Encounter;
            Vector3 center = ArenaFraming.LookCenter(encounter.Width, encounter.Height);
            this.cameraRig = Object.Instantiate(this.cameraRigPrefab);
            this.cameraRig.name = "CameraRig";
            this.cameraRig.transform.position = center;
            this.cameraRig.transform.rotation = Quaternion.Euler(0f, ArenaFraming.DefaultYaw, 0f);
            this.cam.transform.SetParent(this.cameraRig.transform, false);
            this.cam.transform.localPosition = ArenaFraming.CameraLocalPosition(encounter.Width, encounter.Height);
            this.cam.transform.localRotation = Quaternion.Euler(ArenaFraming.DefaultPitch, 0f, 0f);
            this.cam.orthographic = true;
            float aspect = this.cam.aspect;
            if (aspect <= 0f)
            {
                aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 4f / 3f;
            }

            float ortho = ArenaFraming.StartOrthographicSize(encounter.Width, encounter.Height, aspect);
            this.cam.orthographicSize = ortho;
            this.cam.clearFlags = CameraClearFlags.SolidColor;
            this.cam.backgroundColor = ColorUtil.Hex("23201C");
            this.tacticsCamera = this.cameraRig.GetComponent<TacticsCamera>();
            if (this.tacticsCamera == null)
            {
                throw new System.InvalidOperationException("Camera rig prefab is missing TacticsCamera.");
            }

            this.tacticsCamera.Configure(
                this.cam,
                this.tacticsInput,
                center,
                ArenaFraming.MinZoom,
                ArenaFraming.MaxZoom(ortho),
                ArenaFraming.PanLimit(encounter.Width, encounter.Height),
                () => this.hud != null && this.hud.IsMouseOverUI);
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
        }

        private void OnAbilityUsed(AbilityResult result)
        {
            this.host.StartCoroutine(this.ResolveThenIdle(result));
        }

        private IEnumerator ResolveThenIdle(AbilityResult result)
        {
            if (result.hasTeleported && this.views.TryGetValue(result.uid, out CharacterView mover) && mover != null)
            {
                mover.SnapToCell();
            }

            foreach (int uid in result.hits)
            {
                if (this.views.TryGetValue(uid, out CharacterView view) && view != null)
                {
                    view.SyncFromState();
                }

                if (result.hits.Count > 1)
                {
                    yield return this.clock.WaitForSeconds(0.1f);
                }
            }

            this.SyncAllViews();
            if (this.HasHitOrKillMotionPlaying())
            {
                while (this.HasHitOrKillMotionPlaying())
                {
                    yield return this.clock.WaitForStep();
                    this.SyncAllViews();
                }
            }
            else
            {
                yield return this.clock.WaitForSeconds(result.isTelegraph ? 0.05f : 0.15f);
            }

            if (this.session != null)
            {
                this.session.FinishResolve();
            }
        }

        private void SyncAllViews()
        {
            foreach (CharacterView view in this.views.Values)
            {
                if (view != null)
                {
                    view.SyncFromState();
                }
            }
        }

        private bool HasHitOrKillMotionPlaying()
        {
            foreach (CharacterView view in this.views.Values)
            {
                if (view != null && view.IsHitOrKillMotionPlaying)
                {
                    return true;
                }
            }

            return false;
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
            if (this.views.TryGetValue(uid, out CharacterView view) && view != null)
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
                if (this.session.InBounds(cell))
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

                if (hoveredView != null && !(hover != None && this.session.Occupant(hover) > 0))
                {
                    bool useGround = hover != None && this.session.CanHoverGround(hover);
                    if (!useGround)
                    {
                        hover = hoveredView.Snapshot.Cell;
                    }
                }
            }

            this.session.Submit(CombatCommand.Hover(hover));
        }

        public int AudioGeneration => this.audioGeneration;

        private void BindAudio()
        {
            if (this.audioService == null || this.session == null)
            {
                return;
            }

            this.audioGeneration = this.audioService.BeginCombat();
            this.turnSequence = 0;
            this.session.PlayerTurnStarted += this.OnPlayerTurnStarted;
            this.session.EnemyTurnStarted += this.OnEnemyTurnStarted;
            this.session.BusyRejected += this.OnBusyRejected;
            this.session.PresentationSettled += this.OnPresentationSettled;
            this.audioService.PlayMusic("mus_combat_loop");
            this.audioService.PlayAmbience("amb_combat_loop");
        }

        private void UnbindAudio()
        {
            if (this.session == null)
            {
                return;
            }

            this.session.PlayerTurnStarted -= this.OnPlayerTurnStarted;
            this.session.EnemyTurnStarted -= this.OnEnemyTurnStarted;
            this.session.BusyRejected -= this.OnBusyRejected;
            this.session.PresentationSettled -= this.OnPresentationSettled;
            foreach (ViewAudioBinding binding in this.viewAudio.Values)
            {
                binding.Unbind();
            }

            this.viewAudio.Clear();
        }

        private void BindViewAudio(CharacterView view)
        {
            if (view == null)
            {
                return;
            }

            ViewAudioBinding binding = new ViewAudioBinding(this, view);
            binding.Bind();
            this.viewAudio[view.CharacterId] = binding;
        }

        private void PlayOwnedCue(string cueId, CharacterView view)
        {
            if (this.audioService == null || view == null)
            {
                return;
            }

            this.audioService.Play(cueId, view.CharacterId);
        }

        private void OnPlayerTurnStarted()
        {
            this.QueueTurnCue("sfx_combat_turn_party");
        }

        private void OnEnemyTurnStarted()
        {
            this.QueueTurnCue("sfx_combat_turn_enemy");
        }

        private void QueueTurnCue(string cueId)
        {
            if (this.audioService == null)
            {
                return;
            }

            this.turnSequence++;
            this.audioService.SetCombatBusy(this.session != null && this.session.IsBusy);
            this.audioService.PlayAfterSettle(cueId, this.audioGeneration, "turn:" + this.audioGeneration + ":" + this.turnSequence);
        }

        private void OnBusyRejected()
        {
            if (this.audioService != null)
            {
                this.audioService.Play("sfx_combat_rejected");
            }
        }

        private void OnPresentationSettled()
        {
            if (this.audioService != null)
            {
                this.audioService.NotifyPresentationSettled();
            }
        }

        private sealed class ViewAudioBinding
        {
            private readonly CombatFight fight;
            private readonly CharacterView view;

            public ViewAudioBinding(CombatFight fight, CharacterView view)
            {
                this.fight = fight;
                this.view = view;
            }

            public void Bind()
            {
                this.view.WalkStepStarted += this.OnWalkStepStarted;
                this.view.PunchStarted += this.OnPunchStarted;
                this.view.ShrinkStarted += this.OnShrinkStarted;
                this.view.TeleportArrived += this.OnTeleportArrived;
            }

            public void Unbind()
            {
                this.view.WalkStepStarted -= this.OnWalkStepStarted;
                this.view.PunchStarted -= this.OnPunchStarted;
                this.view.ShrinkStarted -= this.OnShrinkStarted;
                this.view.TeleportArrived -= this.OnTeleportArrived;
            }

            private void OnWalkStepStarted(CharacterWalkStep step)
            {
                this.fight.PlayOwnedCue("sfx_combat_footstep", this.view);
            }

            private void OnPunchStarted()
            {
                this.fight.PlayOwnedCue("sfx_combat_hit", this.view);
            }

            private void OnShrinkStarted()
            {
                this.fight.PlayOwnedCue("sfx_combat_killed", this.view);
            }

            private void OnTeleportArrived()
            {
                this.fight.PlayOwnedCue("sfx_combat_teleport_arrive", this.view);
            }
        }
    }
}
