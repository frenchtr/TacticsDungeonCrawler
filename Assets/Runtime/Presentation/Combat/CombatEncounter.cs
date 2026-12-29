using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Audio;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Runtime.Presentation.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using Tactics.Runtime.Domain.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Composition root for one Combat Encounter.
    /// </summary>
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
        [SerializeField] private CombatFeedbackVisuals feedbackVisuals;

        [Header("Encounter")]
        [SerializeField] private CombatRules rules = new CombatRules();
        [SerializeField] private float enemyStepDelay = 0.35f;

        private GameCatalog catalog;
        private TacticsInput tacticsInput;
        private CombatFight fight;
        private bool outcomeReported;
        private IAudioService audioService;
        private int lastAudioGeneration;

        public event System.Action<bool> CombatEnded;

        public GameCatalogAsset CatalogAsset => this.catalogAsset;

        public CombatHud Hud => this.hud;

        public int LastAudioGeneration => this.lastAudioGeneration;

        public void InitializeAudio(IAudioService audio)
        {
            this.audioService = audio;
        }

        public void SetPlaytestOwnsCommands(bool ownsCommands)
        {
            if (this.fight == null)
            {
                throw new System.InvalidOperationException("Combat Encounter must begin before playtest command ownership can change.");
            }

            this.fight.SetPlaytestOwnsCommands(ownsCommands);
        }

        public void ObservePlaytestFrames()
        {
            this.RequireFight();
            this.fight.ObservePlaytestFrames();
        }

        public bool FramesAreAdvancing(float staleSeconds)
        {
            this.RequireFight();
            return this.fight.FramesAreAdvancing(staleSeconds);
        }

        private void RequireFight()
        {
            if (this.fight == null)
            {
                throw new System.InvalidOperationException("Combat Encounter must begin before playtest frames can be observed.");
            }
        }

        private void Awake()
        {
            this.ValidateDependencies();
        }

        public void Begin(GameCatalog gameCatalog, PartyModel party, CombatSession combat)
        {
            this.ValidateDependencies();
            this.catalog = gameCatalog ?? this.catalogAsset.Create();
            if (this.tacticsInput == null)
            {
                this.tacticsInput = new TacticsInput(this.inputActions);
                this.tacticsInput.Enable();
            }

            this.TearDownFight();
            this.outcomeReported = false;
            this.fight = new CombatFight(
                this,
                this.cam,
                this.hud,
                this.characterPrefab,
                this.cellPrefab,
                this.rockPrefab,
                this.cameraRigPrefab,
                this.floatingTextPrefab,
                this.rules,
                this.enemyStepDelay,
                this.catalog,
                this.tacticsInput,
                new UnityCombatPresentationClock(),
                this.feedbackVisuals,
                this.audioService);
            this.fight.Start(combat, party);
            this.lastAudioGeneration = this.fight.AudioGeneration;
        }

        public void Pause()
        {
            this.fight?.Pause();
        }

        public void Resume()
        {
            this.fight?.Resume();
        }

        public void TearDownFight()
        {
            if (this.fight == null)
            {
                return;
            }

            this.fight.TearDown();
            this.lastAudioGeneration = this.fight.AudioGeneration;
            this.fight = null;
            if (this.audioService != null && this.lastAudioGeneration != 0)
            {
                this.audioService.NotifyCombatEnded(this.lastAudioGeneration);
            }
        }

        private void Update()
        {
            if (this.fight == null)
            {
                return;
            }

            this.fight.ObservePlaytestFrames();
            this.fight.Tick();
            if (!this.outcomeReported && this.fight.IsOver)
            {
                this.outcomeReported = true;
                this.CombatEnded?.Invoke(this.fight.IsVictory);
            }
        }

        private void LateUpdate()
        {
            this.fight?.LateTick();
        }

        private void OnDestroy()
        {
            this.TearDownFight();
            this.tacticsInput?.Disable();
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
                throw new System.InvalidOperationException("CombatEncounter requires authored prefabs for Characters, Cells, rocks, camera, and floating text.");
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
    }
}
