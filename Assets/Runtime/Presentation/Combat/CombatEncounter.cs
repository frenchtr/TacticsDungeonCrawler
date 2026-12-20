using System.Collections;
using System.Collections.Generic;
using Tactics.Runtime.Application.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Infrastructure.Rendering;
using Tactics.Runtime.Presentation.Cameras;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Hud;
using Tactics.Runtime.Presentation.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace Tactics.Runtime.Presentation.Combat
{
    public class CombatEncounter : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private UnityEngine.Camera cam;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private CombatHud hud;
        [FormerlySerializedAs("unitPrefab")]
        [SerializeField] private GameObject characterPrefab;
        [FormerlySerializedAs("tilePrefab")]
        [SerializeField] private GameObject cellPrefab;
        [SerializeField] private GameObject rockPrefab;
        [SerializeField] private GameObject cameraRigPrefab;
        [SerializeField] private GameObject floatingTextPrefab;
        [SerializeField] private Light sun;
        [SerializeField] private GameCatalogAsset catalogAsset;
        [SerializeField] private BakedGrid bakedGrid;

        [Header("Encounter")]
        [SerializeField] private EncounterTemplate encounter;
        [SerializeField] private bool showEncounterSelect = true;
        [SerializeField] private CombatRules rules = new CombatRules();
        [SerializeField] private float enemyStepDelay = 0.35f;

        private static string pendingScreen;
        private static IEncounterTemplate replayEncounter;
        private static bool replayPending;
        private static PartyOrbLoadout replayOrbLoadout;
        private static Party partyLoadout;
        private static bool runStarted;
        private GameCatalog catalog;
        private PartyOrbLoadout pendingOrbLoadout;
        private bool isPaused;
        private bool rewardsGranted;
        private Reward pendingReward;

        private CombatSession session;
        private TacticsInput tacticsInput;
        private GridView gridView;
        private TacticsCamera tacticsCamera;
        private Fx fx;
        private readonly Dictionary<int, CharacterView> views = new Dictionary<int, CharacterView>();
        private Dictionary<CellCoord, int> reach = new Dictionary<CellCoord, int>();
        private static readonly CellCoord None = CellCoord.None;
        private int pendingAfterUid;
        private GameObject fallbackGround;
        private CellCoord[] bakedDifficultTerrainCells;

        private void Start()
        {
            this.ValidateDependencies();
            this.catalog = this.catalogAsset.Create();
            this.fx = new Fx(this.floatingTextPrefab, this.cam);
            this.tacticsInput = new TacticsInput(this.inputActions);
            this.tacticsInput.Enable();
            this.hud.SetCatalog(this.catalog);
            this.hud.Bind(null, this.tacticsInput);
            this.BindHud();
            this.cam.clearFlags = CameraClearFlags.SolidColor;
            this.cam.backgroundColor = ColorUtil.Hex("23201C");

            if (replayPending && replayEncounter != null)
            {
                replayPending = false;
                this.pendingOrbLoadout = replayOrbLoadout;
                this.StartCombat(replayEncounter);
                return;
            }

            replayPending = false;
            if (pendingScreen == "party")
            {
                pendingScreen = null;
                this.ShowPrepare(true);
                return;
            }

            if (pendingScreen == "rewards")
            {
                pendingScreen = null;
                this.ShowRewards();
                return;
            }

            pendingScreen = null;
            this.ShowTitle();
        }

        private void BindHud()
        {
            this.hud.ChooseEncounterRequested -= this.ReturnToTitle;
            this.hud.ChooseEncounterRequested += this.ReturnToTitle;
            this.hud.ReplayRequested -= this.MarkReplayPending;
            this.hud.ReplayRequested += this.MarkReplayPending;
            this.hud.StartRequested -= this.StartRun;
            this.hud.StartRequested += this.StartRun;
            this.hud.ContinueRequested -= this.ContinueRun;
            this.hud.ContinueRequested += this.ContinueRun;
            this.hud.PartyTitleRequested -= this.ReturnToTitle;
            this.hud.PartyTitleRequested += this.ReturnToTitle;
            this.hud.PartyOrbsRequested -= this.ShowPartyOrbs;
            this.hud.PartyOrbsRequested += this.ShowPartyOrbs;
            this.hud.PartyEncountersRequested -= this.ShowEncounterSelectFromParty;
            this.hud.PartyEncountersRequested += this.ShowEncounterSelectFromParty;
            this.hud.PartyFightRequested -= this.StartSlice4Fight;
            this.hud.PartyFightRequested += this.StartSlice4Fight;
            this.hud.EncounterBackRequested -= this.ReturnToPrepare;
            this.hud.EncounterBackRequested += this.ReturnToPrepare;
            this.hud.CollectRewardsRequested -= this.ShowRewards;
            this.hud.CollectRewardsRequested += this.ShowRewards;
            this.hud.ReturnPartyRequested -= this.ReloadToParty;
            this.hud.ReturnPartyRequested += this.ReloadToParty;
            this.hud.PauseResumeRequested -= this.ResumeCombat;
            this.hud.PauseResumeRequested += this.ResumeCombat;
            this.hud.PauseTitleRequested -= this.ReturnToTitle;
            this.hud.PauseTitleRequested += this.ReturnToTitle;
            this.hud.RewardsInspectRequested -= this.ReloadToParty;
            this.hud.RewardsInspectRequested += this.ReloadToParty;
            this.hud.RewardsTitleRequested -= this.ReturnToTitle;
            this.hud.RewardsTitleRequested += this.ReturnToTitle;
        }

        private void ShowTitle()
        {
            this.hud.HideAllShellScreens();
            this.hud.ShowTitle(runStarted && partyLoadout != null);
        }

        private void StartRun()
        {
            partyLoadout = Party.CreateSandbox(this.catalog);
            runStarted = true;
            this.ShowPrepare(false);
        }

        private void ContinueRun()
        {
            if (partyLoadout == null)
            {
                this.StartRun();
                return;
            }

            this.ShowPrepare(false);
        }

        private void ShowPrepare(bool openParty)
        {
            if (partyLoadout == null)
            {
                partyLoadout = Party.CreateSandbox(this.catalog);
                runStarted = true;
            }

            this.hud.HideAllShellScreens();
            this.hud.ShowPrepare(this.catalog, partyLoadout, openParty);
        }

        private void ReturnToPrepare()
        {
            this.ShowPrepare(false);
        }

        private void ShowParty()
        {
            this.ShowPrepare(true);
        }

        private void ShowPartyOrbs()
        {
            this.ShowPrepare(true);
        }

        private void ReturnFromOrbsToParty()
        {
            this.ShowPrepare(true);
        }

        private void ShowEncounterSelectFromParty()
        {
            this.hud.HidePartyBuild();
            this.hud.HidePrepare();
            this.hud.ShowEncounterSelect(this.BeginEncounter);
        }

        private void StartSlice4Fight()
        {
            this.BeginEncounter(CatalogFind.Encounter(this.catalog, "slice4"));
        }

        private void BeginEncounter(IEncounterTemplate selectedEncounter)
        {
            this.hud.HideEncounterSelect();
            this.hud.HidePartyBuild();
            this.hud.HidePrepare();
            replayEncounter = selectedEncounter;
            this.encounter = selectedEncounter as EncounterTemplate;
            if (selectedEncounter != null && selectedEncounter.Loadouts)
            {
                if (partyLoadout == null)
                {
                    partyLoadout = Party.CreateSandbox(this.catalog);
                    runStarted = true;
                }

                this.pendingOrbLoadout = partyLoadout.Orbs;
                this.StartCombat(selectedEncounter);
                return;
            }

            if (selectedEncounter != null && selectedEncounter.Orbs)
            {
                this.pendingOrbLoadout = partyLoadout != null ? partyLoadout.Orbs : PartyOrbLoadout.CreateSandbox(this.catalog);
                this.StartCombat(selectedEncounter);
                return;
            }

            this.pendingOrbLoadout = null;
            this.StartCombat(selectedEncounter);
        }

        private void StartPendingCombat()
        {
            this.hud.HideOrbWorkshop();
            replayOrbLoadout = this.pendingOrbLoadout;
            this.StartCombat(this.encounter);
        }

        private void StartCombat(IEncounterTemplate selectedEncounter)
        {
            replayEncounter = selectedEncounter;
            this.encounter = selectedEncounter as EncounterTemplate;
            this.rewardsGranted = false;
            this.pendingReward = null;
            this.hud.HideAllShellScreens();
            Party loadouts = null;
            if (selectedEncounter != null && selectedEncounter.Loadouts)
            {
                loadouts = partyLoadout ?? Party.CreateSandbox(this.catalog);
                partyLoadout = loadouts;
            }

            CellCoord[] bakedCells = this.LoadBakedGrid();
            CellCoord[] bakedObstacles = this.LoadBakedObstacles();
            this.session = new CombatSession(selectedEncounter, this.rules, this.enemyStepDelay, this.catalog, new CombatRandom(UnityEngine.Random.Range), this.pendingOrbLoadout, loadouts, bakedCells, bakedObstacles, this.bakedDifficultTerrainCells);
            this.session.Build();
            this.session.Moved += this.OnMoved;
            this.session.AbilityUsed += this.OnAbilityUsed;
            this.session.Floated += this.OnFloated;
            this.session.CharacterDefeated += this.OnCharacterDefeated;

            this.hud.SetCatalog(this.catalog);
            this.hud.Bind(this.session, this.tacticsInput);
            this.hud.SetRunParty(this.catalog, partyLoadout);

            this.gridView = new GridView(this.cellPrefab, this.rockPrefab);
            bool spawnObstacleVisuals = this.bakedGrid == null || !this.bakedGrid.HasCells;
            this.gridView.Build(this.session, spawnObstacleVisuals);
            this.EnsureFallbackGround();
            this.SpawnViews();
            this.SetupCamera();
            this.hud.SetWorld(this.cam, this.views);
            this.StartCoroutine(this.session.RunFight());
        }

        private void ShowRewards()
        {
            if (partyLoadout == null)
            {
                partyLoadout = Party.CreateSandbox(this.catalog);
            }

            bool victory = this.session != null && this.session.ResultTitle == "Victory";
            if (!victory)
            {
                if (!this.rewardsGranted)
                {
                    partyLoadout.ClearInventory();
                    this.rewardsGranted = true;
                }

                this.pendingReward = Reward.DefeatGrant(this.catalog);
                this.hud.HidePause();
                this.hud.ShowRewards("Defeat\nThe Inventory is empty. Return to Prepare or the title screen.", this.pendingReward, this.catalog);
                return;
            }

            if (this.pendingReward == null)
            {
                var random = new CombatRandom((min, max) => UnityEngine.Random.Range(min, max));
                this.pendingReward = Reward.Roll(this.catalog, true, random);
            }

            var reward = this.pendingReward;
            if (!this.rewardsGranted)
            {
                partyLoadout.Grant(reward);
                this.rewardsGranted = true;
            }

            string body = reward.Title + "\nThis Reward was added to the Inventory.";
            this.hud.HidePause();
            this.hud.ShowRewards(body, reward, this.catalog);
        }

        private void ReloadToParty()
        {
            if (this.session != null && this.session.isOver)
            {
                this.ShowRewards();
                this.hud.HideRewards();
            }

            pendingScreen = "party";
            replayPending = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void ReturnToTitle()
        {
            pendingScreen = null;
            replayEncounter = null;
            replayOrbLoadout = null;
            replayPending = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void MarkReplayPending()
        {
            replayPending = true;
        }

        private void PauseCombat()
        {
            if (this.session == null || !this.session.isReady || this.session.isOver || this.isPaused)
            {
                return;
            }

            this.isPaused = true;
            Time.timeScale = 0f;
            this.hud.ShowPause();
        }

        private void ResumeCombat()
        {
            this.isPaused = false;
            Time.timeScale = 1f;
            this.hud.HidePause();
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

            if (this.characterPrefab == null || this.cellPrefab == null || this.rockPrefab == null || this.cameraRigPrefab == null || this.floatingTextPrefab == null)
            {
                throw new System.InvalidOperationException("CombatEncounter requires authored prefabs for Characters, Cells, Obstacles, camera, and floating text.");
            }

            if (this.sun == null)
            {
                throw new System.InvalidOperationException("CombatEncounter requires a directional light.");
            }

            if (this.catalogAsset == null)
            {
                throw new System.InvalidOperationException("CombatEncounter requires a GameCatalogAsset.");
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (this.hud != null)
            {
                this.hud.ChooseEncounterRequested -= this.ReturnToTitle;
                this.hud.ReplayRequested -= this.MarkReplayPending;
                this.hud.StartRequested -= this.StartRun;
                this.hud.ContinueRequested -= this.ContinueRun;
                this.hud.PartyTitleRequested -= this.ReturnToTitle;
                this.hud.PartyOrbsRequested -= this.ShowPartyOrbs;
                this.hud.PartyEncountersRequested -= this.ShowEncounterSelectFromParty;
                this.hud.PartyFightRequested -= this.StartSlice4Fight;
                this.hud.EncounterBackRequested -= this.ShowParty;
                this.hud.CollectRewardsRequested -= this.ShowRewards;
                this.hud.ReturnPartyRequested -= this.ReloadToParty;
                this.hud.PauseResumeRequested -= this.ResumeCombat;
                this.hud.PauseTitleRequested -= this.ReturnToTitle;
                this.hud.RewardsInspectRequested -= this.ReloadToParty;
                this.hud.RewardsTitleRequested -= this.ReturnToTitle;
            }

            this.tacticsInput?.Disable();
        }

        private void SpawnViews()
        {
            foreach (var character in this.session.Characters.Values)
            {
                var instance = Instantiate(this.characterPrefab);
                instance.name = $"{character.Side}_{character.TemplateId}_{character.Uid}";
                var view = instance.GetComponent<CharacterView>();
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
            var enc = this.session.Encounter;
            var center = GridWorld.Origin;
            var rig = Instantiate(this.cameraRigPrefab);
            rig.name = "CameraRig";
            rig.transform.position = center;
            rig.transform.rotation = Quaternion.Euler(0, 45, 0);
            this.cam.transform.SetParent(rig.transform, false);
            this.cam.transform.localPosition = new Vector3(0, 11.47f, -16.38f);
            this.cam.transform.localRotation = Quaternion.Euler(35, 0, 0);
            this.cam.orthographic = true;
            float ortho = 5f + enc.Radius * 0.9f;
            this.cam.orthographicSize = ortho;
            this.cam.clearFlags = CameraClearFlags.SolidColor;
            this.cam.backgroundColor = ColorUtil.Hex("23201C");
            this.tacticsCamera = rig.GetComponent<TacticsCamera>();
            if (this.tacticsCamera == null)
            {
                throw new System.InvalidOperationException("Camera rig prefab is missing TacticsCamera.");
            }

            this.tacticsCamera.Configure(this.cam, this.tacticsInput, center, 4.5f, ortho + 3.5f, 3.5f + enc.Radius * 0.9f, () => this.hud != null && this.hud.IsMouseOverUI);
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

        private void OnCharacterDefeated(int uid)
        {
            if (this.views.TryGetValue(uid, out var view))
            {
                view.SyncFromState();
            }
        }

        private CellCoord[] LoadBakedGrid()
        {
            if (this.bakedGrid != null && this.bakedGrid.HasCells)
            {
                GridWorld.Configure(this.bakedGrid.Origin, this.bakedGrid.Yaw);
                this.bakedDifficultTerrainCells = this.bakedGrid.CopyDifficultTerrainCells();
                return this.bakedGrid.CopyCells();
            }

            GridWorld.Reset();
            this.bakedDifficultTerrainCells = null;
            return null;
        }

        private CellCoord[] LoadBakedObstacles()
        {
            if (this.bakedGrid != null && this.bakedGrid.HasCells)
            {
                return this.bakedGrid.CopyObstacles();
            }

            return null;
        }

        private void EnsureFallbackGround()
        {
            if (this.bakedGrid != null && this.bakedGrid.HasCells)
            {
                return;
            }

            if (this.fallbackGround != null)
            {
                return;
            }

            this.fallbackGround = GameObject.CreatePrimitive(PrimitiveType.Cube);
            this.fallbackGround.name = "CombatGround";
            float extent = 4f + this.session.Encounter.Radius * 3.5f;
            this.fallbackGround.transform.position = new Vector3(GridWorld.Origin.x, GridWorld.Origin.y - 0.05f, GridWorld.Origin.z);
            this.fallbackGround.transform.localScale = new Vector3(extent, 0.1f, extent);
            var renderer = this.fallbackGround.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = UrpMaterials.Make(ColorUtil.Hex("3A3631"));
            }
        }

        private CellCoord GroundCell(Vector3 mp)
        {
            var ray = this.cam.ScreenPointToRay(mp);
            if (new Plane(Vector3.up, GridWorld.Origin).Raycast(ray, out float d))
            {
                var p = ray.GetPoint(d);
                var c = GridWorld.FromWorld(p);
                if (this.session.Grid.InBounds(c))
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
                n = this.GroundCell(mp);
                CharacterView hu = null;
                if (Physics.Raycast(this.cam.ScreenPointToRay(mp), out var hit, 200f))
                {
                    var view = hit.collider.GetComponentInParent<CharacterView>();
                    if (view != null && view.Snapshot != null && view.Snapshot.IsAlive)
                    {
                        hu = view;
                    }
                }

                if (hu != null && !(n != None && this.session.Grid.Occupant(n) > 0))
                {
                    bool useGround = false;
                    if (n != None && this.session.Selected > 0)
                    {
                        if (this.session.Pending >= 0)
                        {
                            var sp = this.session.Actions.Spec(this.session.Selected, this.session.Pending);
                            useGround = (sp.Target == TargetKind.Cell || sp.Target == TargetKind.Area)
                                        && this.session.Grid.ReasonFrom(this.session.Characters[this.session.Selected], sp, this.session.Characters[this.session.Selected].Cell, n) == "";
                        }
                        else
                        {
                            useGround = this.reach.TryGetValue(n, out int st) && st > 0;
                        }
                    }

                    if (!useGround)
                    {
                        n = hu.Snapshot.Cell;
                    }
                }
            }

            this.session.Hover = n;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (this.hud != null && this.hud.IsPartyOpen)
                {
                    this.hud.ClosePartyBuild();
                }
                else if (this.isPaused)
                {
                    this.ResumeCombat();
                }
                else
                {
                    this.PauseCombat();
                }
            }

            if (this.isPaused || this.session == null || !this.session.isReady || this.session.isOver)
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

        private void LateUpdate()
        {
            if (this.session == null || !this.session.isReady)
            {
                return;
            }

            this.reach = this.session.Selected > 0 && !this.session.IsPlayerLocked && this.session.Turns.CanAct(this.session.Selected)
                ? this.session.Grid.Reachable(this.session.Selected)
                : new Dictionary<CellCoord, int>();
            this.gridView.Paint(this.session, this.reach);
            foreach (var kv in this.views)
            {
                var c = kv.Value.Snapshot;
                if (c == null || !c.IsAlive)
                {
                    continue;
                }

                Color ring;
                bool emphasis = c.Uid == this.session.Selected || c.Uid == this.session.Turns.ActingUid;
                if (c.Uid == this.session.Selected)
                {
                    ring = ColorUtil.Hex("E0C070");
                }
                else if (c.Uid == this.session.Turns.ActingUid)
                {
                    ring = ColorUtil.Hex("E09040");
                }
                else if (c.IsPartyMember)
                {
                    ring = this.session.Turns.CurrentSide == "party" && !this.session.Turns.CanAct(c.Uid) ? ColorUtil.Hex("3E5A70") : ColorUtil.Hex("4AA3E0");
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
