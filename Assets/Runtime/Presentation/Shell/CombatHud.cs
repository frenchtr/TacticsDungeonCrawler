using System;
using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Application.Adventure;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Combat.Hud;
using Tactics.Runtime.Presentation.Input;
using Tactics.Runtime.Presentation.Party;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Shell
{
    public class CombatHud : MonoBehaviour, IHudIconSurface, ICombatHudChromeHost
    {
        [Header("Dependencies")]
        [SerializeField] private Camera cam;
        [SerializeField] private PanelSettings panelSettings;
        [SerializeField] private VisualTreeAsset hudAsset;
        [SerializeField] private HudArtCatalog art;
        [SerializeField] private PanelRenderer panelRenderer;
        [SerializeField] private CombatFeedbackVisuals feedbackVisuals;
        private CombatSession session;
        private TacticsInput input;
        private Dictionary<int, CharacterView> views;
        private CombatHudChrome chrome;
        public System.Action UiClicked;
        private int uiClickFrame = -1;

        public bool ConsumedUiClick => this.uiClickFrame == Time.frameCount;

        public Camera Cam => this.cam;

        public void Bind(CombatSession combatSession, TacticsInput tacticsInput)
        {
            this.session = combatSession;
            this.input = tacticsInput;
            this.BindChrome();
        }

        public void SetCatalog(GameCatalog catalog)
        {
            this.encounterCatalog = catalog;
            this.RebuildEncounterPicks();
        }

        public void SetWorld(Camera camera, Dictionary<int, CharacterView> unitViews)
        {
            this.cam = camera;
            this.views = unitViews;
        }

        public VisualElement Root { get; private set; }

        /// <summary>
        /// Binds a cloned Combat HUD tree so Adventure chrome can be driven without a live panel.
        /// </summary>
        public void AttachHudRoot(VisualElement root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            this.Root = root;
            this.BindTree();
        }

        /// <summary>
        /// PartyLoadoutView bound to the current HUD tree. EditMode tests read seats through this view.
        /// </summary>
        public PartyLoadoutView PartyLoadout => this.partyBuildView;

        private int uiVersion = -1;
        private VisualElement party;
        private VisualElement initiative;
        private VisualElement abilities;
        private VisualElement plates;
        private VisualElement characterAp;
        private VisualElement tooltip;
        private VisualElement result;
        private VisualElement logLines;
        private VisualElement flashToast;
        private VisualElement inspect;
        private VisualElement combatLog;
        private VisualElement encounterSelect;
        private VisualElement orbWorkshop;
        private VisualElement titleScreen;
        private VisualElement townScreen;
        private VisualElement recruitScreen;
        private VisualElement summaryScreen;
        private VisualElement outsetScreen;
        private VisualElement campsiteScreen;
        private VisualElement prepareScreen;
        private VisualElement partyBuild;
        private VisualElement pauseOverlay;
        private VisualElement rewardsOverlay;
        private OrbWorkshopView orbWorkshopView;
        private PartyLoadoutView partyBuildView;
        private HudInteractionHost iconHost;
        private Reward shownReward;
        private Summary shownSummary;
        private GameCatalog shownRewardCatalog;
        private Label flashText;
        private Label characterName;
        private Label characterApText;
        private Label characterInitial;
        private Label tooltipBody;
        private Label resultTitle;
        private Label resultBody;
        private Label inspectName;
        private Label inspectBody;
        private Label logCaret;
        private VisualElement characterPortraitIcon;
        private Button endTurn;
        private Button playAgain;
        private Button chooseEncounter;
        private Button logToggle;
        private VisualElement encounterPicks;
        private Button encounterBack;
        private GameCatalog encounterCatalog;
        private Button orbStartCombat;
        private Button orbBack;
        private Button titleStart;
        private Button titleContinue;
        private Button townRecruit;
        private Button townPrepare;
        private Button townParty;
        private Button townEmbark;
        private Button townTitle;
        private Button recruitTown;
        private VisualElement recruitList;
        private Label recruitCopy;
        private Label recruitFeedback;
        private Button summaryTown;
        private Label summaryTitle;
        private Label summaryBody;
        private VisualElement outsetDoor0;
        private VisualElement outsetDoor1;
        private Button outsetTitle;
        private Label outsetQuest;
        private Label combatQuest;
        private Label prepareQuest;
        private Label rewardsQuest;
        private Button campsiteParty;
        private Button campsiteContinue;
        private Button campsiteTitle;
        private Label campsiteName;
        private Label campsiteRest;
        private Label campsiteQuest;
        private string shownCampsiteRest;
        private AdventureDoor[] shownDoors;
        private Quest shownQuest;
        private string shownCampsiteName;
        private Button hudParty;
        private Button prepareStartCombat;
        private Button prepareReturnTown;
        private Button prepareTitle;
        private VisualElement prepareShortPartyWarning;
        private Button buildClose;
        private Label partyBuildTitle;
        private Button buildCampsiteContinue;
        private Button buildTitle;
        private Button buildOrbs;
        private Button buildEncounters;
        private Button buildStartCombat;
        private Button collectRewards;
        private Button returnParty;
        private Button pauseResume;
        private Button pauseTitle;
        private Button rewardsInspect;
        private Button rewardsContinue;
        private Button rewardsTitle;
        private Label rewardsTitleLabel;
        private Label rewardsBody;
        private VisualElement rewardsIcons;
        private System.Action<IEncounterTemplate> encounterChosen;
        private bool wantsEncounterSelect;
        private bool wantsOrbWorkshop;
        private bool wantsTitle;
        private bool wantsTown;
        private bool wantsRecruit;
        private bool wantsSummary;
        private bool wantsOutset;
        private bool wantsCampsite;
        private bool wantsPrepare;
        private bool wantsOutfit;
        private bool wantsParty;
        private bool wantsPause;
        private bool wantsRewards;
        private bool continueEnabled;
        private GameCatalog partyCatalog;
        private PartyModel partyLoadout;
        private GameSession partyGame;
        private string rewardsText;
        private GameCatalog workshopCatalog;
        private PartyModel workshopLoadout;
        private System.Action orbWorkshopStarted;
        private System.Action orbWorkshopCancelled;
        public System.Action ChooseEncounterRequested;
        public System.Action ReplayRequested;
        public System.Action StartRequested;
        public System.Action ContinueRequested;
        public System.Action TownPrepareRequested;
        public System.Action TownRecruitRequested;
        public System.Action TownPartyRequested;
        public System.Action TownEmbarkRequested;
        public System.Action TownTitleRequested;
        public System.Action RecruitTownRequested;
        public System.Action<ICharacterTemplate> RecruitRequested;
        public System.Action SummaryTownRequested;
        public System.Action OutsetTitleRequested;
        public System.Action CampsiteContinueRequested;
        public System.Action CampsiteTitleRequested;
        public System.Action<int> DoorChosen;
        public System.Action PartyTitleRequested;
        public System.Action PrepareTownRequested;
        public System.Action PartyOrbsRequested;
        public System.Action PartyEncountersRequested;
        public System.Action PartyFightRequested;
        public System.Action EncounterBackRequested;
        public System.Action CollectRewardsRequested;
        public System.Action ReturnPartyRequested;
        public System.Action PauseResumeRequested;
        public System.Action PauseTitleRequested;
        public System.Action RewardsInspectRequested;
        public System.Action RewardsContinueRequested;
        public System.Action RewardsTitleRequested;
        private readonly Dictionary<int, Texture2D> portraits = new Dictionary<int, Texture2D>();
        private readonly List<Button> abilityButtons = new List<Button>();
        private CombatSession boundSession;
        private ICharacterTemplate builtPreparePartyMember;
        private int builtPrepareAbilityCount = -1;
        private int builtPrepareItemCount = -1;
        private string builtPrepareAbilityKey = "";
        private bool logCollapsed;

        public bool IsMouseOverUI
        {
            get
            {
                if (this.Root == null || this.Root.panel == null)
                {
                    return false;
                }

                Vector2 screen = this.PointerScreen();
                Vector2 panelPos = this.ScreenToHud(screen);
                var picked = this.Root.panel.Pick(panelPos);
                if (picked == null)
                {
                    return false;
                }

                if (picked == this.Root || picked.name == "hud-root" || picked.name == "plates" || picked.name == "top-row")
                {
                    return false;
                }

                return picked.pickingMode == PickingMode.Position;
            }
        }

        private Vector2 PointerScreen()
        {
            if (this.input != null)
            {
                return this.input.Pointer;
            }

            return Vector2.zero;
        }

        public void SetPortrait(int uid, Texture2D portrait)
        {
            if (portrait == null)
            {
                this.portraits.Remove(uid);
            }
            else
            {
                this.portraits[uid] = portrait;
            }
        }

        private void OnEnable()
        {
            if (this.panelRenderer == null)
            {
                throw new System.InvalidOperationException("CombatHud requires a PanelRenderer.");
            }

            if (this.panelSettings != null)
            {
                this.panelRenderer.panelSettings = this.panelSettings;
            }

            if (this.hudAsset != null)
            {
                this.panelRenderer.visualTreeAsset = this.hudAsset;
            }

            this.panelRenderer.RegisterUIReloadCallback(this.OnUIReload);
        }

        private void OnDisable()
        {
            if (this.panelRenderer)
            {
                this.panelRenderer.UnregisterUIReloadCallback(this.OnUIReload);
            }
        }

        /// <summary>
        /// Binds a cloned CombatHud tree. Runtime uses OnUIReload; EditMode tests use this seam.
        /// </summary>
        public void BindHudTree(VisualElement root)
        {
            if (root == null)
            {
                throw new System.ArgumentNullException(nameof(root));
            }

            this.Root = root;
            this.BindTree();
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == this.uiVersion && this.Root == rootElement)
            {
                return;
            }

            this.uiVersion = version;
            this.Root = rootElement;
            this.BindTree();
            if (this.wantsEncounterSelect)
            {
                this.ShowEncounterSelect(this.encounterChosen);
            }

            if (this.wantsOrbWorkshop)
            {
                this.ShowOrbWorkshop(this.workshopCatalog, this.workshopLoadout, this.orbWorkshopStarted, this.orbWorkshopCancelled);
            }

            if (this.wantsTitle)
            {
                this.ShowTitle(this.continueEnabled);
            }

            if (this.wantsTown)
            {
                this.ShowTown();
            }

            if (this.wantsRecruit)
            {
                this.ShowRecruit(this.partyGame);
            }

            if (this.wantsSummary)
            {
                this.ShowSummary(this.shownSummary, this.partyCatalog);
            }

            if (this.wantsOutset)
            {
                this.ShowOutset(this.shownDoors, this.shownQuest);
            }

            if (this.wantsCampsite)
            {
                this.ShowCampsite(this.shownCampsiteName, this.shownQuest, this.shownCampsiteRest);
            }

            if (this.wantsPrepare)
            {
                this.ShowPrepare(this.partyCatalog, this.partyLoadout, this.partyGame, this.wantsParty);
            }
            else if (this.wantsParty)
            {
                this.ShowParty(this.partyCatalog, this.partyLoadout);
            }

            if (this.wantsPause)
            {
                this.ApplyPauseOverlay();
            }

            if (this.wantsRewards)
            {
                this.ShowRewards(this.rewardsText, this.shownReward, this.shownRewardCatalog);
            }

            this.BindChrome();
            this.chrome?.ResetBuild();
            this.ApplyAdventureQuestProgress();
            this.Refresh();
        }

        private void BindTree()
        {
            this.party = this.Root.Q("party");
            this.initiative = this.Root.Q("initiative");
            this.abilities = this.Root.Q("abilities");
            this.plates = this.Root.Q("plates");
            this.characterAp = this.Root.Q("character-ap");
            this.tooltip = this.Root.Q("tooltip");
            this.result = this.Root.Q("result");
            this.logLines = this.Root.Q("log-lines");
            this.flashToast = this.Root.Q("flash-toast");
            this.flashText = this.Root.Q<Label>("flash-text");
            this.inspect = this.Root.Q("inspect");
            this.inspectName = this.Root.Q<Label>("inspect-name");
            this.inspectBody = this.Root.Q<Label>("inspect-body");
            this.combatLog = this.Root.Q("combat-log");
            this.encounterSelect = this.Root.Q("encounter-select");
            this.orbWorkshop = this.Root.Q("orb-workshop");
            this.titleScreen = this.Root.Q("title-screen");
            this.townScreen = this.Root.Q("town-screen");
            this.recruitScreen = this.Root.Q("recruit-screen");
            this.summaryScreen = this.Root.Q("summary-screen");
            this.outsetScreen = this.Root.Q("outset-screen");
            this.campsiteScreen = this.Root.Q("campsite-screen");
            this.prepareScreen = this.Root.Q("prepare-screen");
            this.partyBuild = this.Root.Q("party-build");
            this.pauseOverlay = this.Root.Q("pause-overlay");
            this.rewardsOverlay = this.Root.Q("rewards-overlay");
            this.iconHost = this.Root != null ? new HudInteractionHost(this.Root) : null;
            this.orbWorkshopView = this.orbWorkshop != null
                ? new OrbWorkshopView(this.orbWorkshop, this.art, this.iconHost, this.NotifyUiClicked)
                : null;
            this.partyBuildView = this.partyBuild != null
                ? new PartyLoadoutView(this.partyBuild, this.art, this.iconHost, this.NotifyUiClicked)
                : null;
            if (this.partyBuildView != null)
            {
                this.partyBuildView.PartyMemberChanged += this.OnPartyMemberChanged;
                this.partyBuildView.LoadoutChanged += this.OnPartyChanged;
                this.partyBuildView.CombatActionBarUsed = this.PerformDefault;
            }
            this.logCaret = this.Root.Q<Label>("log-caret");
            this.characterName = this.Root.Q<Label>("character-name");
            this.characterApText = this.Root.Q<Label>("character-ap-text");
            this.characterInitial = this.Root.Q<Label>("character-initial");
            this.tooltipBody = this.Root.Q<Label>("tooltip-body");
            this.resultTitle = this.Root.Q<Label>("result-title");
            this.resultBody = this.Root.Q<Label>("result-body");
            this.characterPortraitIcon = this.Root.Q("character-portrait-icon");
            this.endTurn = this.Root.Q<Button>("end-turn");
            this.playAgain = this.Root.Q<Button>("play-again");
            this.chooseEncounter = this.Root.Q<Button>("choose-encounter");
            this.logToggle = this.Root.Q<Button>("log-toggle");
            this.encounterPicks = this.Root.Q("encounter-picks");
            this.encounterBack = this.Root.Q<Button>("encounter-back");
            this.RebuildEncounterPicks();
            this.orbStartCombat = this.Root.Q<Button>("orb-start-combat");
            this.orbBack = this.Root.Q<Button>("orb-back");
            this.titleStart = this.Root.Q<Button>("title-start");
            this.titleContinue = this.Root.Q<Button>("title-continue");
            this.townRecruit = this.Root.Q<Button>("town-recruit");
            this.townPrepare = this.Root.Q<Button>("town-prepare");
            this.townParty = this.Root.Q<Button>("town-party");
            this.townEmbark = this.Root.Q<Button>("town-embark");
            this.townTitle = this.Root.Q<Button>("town-title");
            this.recruitTown = this.Root.Q<Button>("recruit-town");
            this.recruitList = this.Root.Q("recruit-list");
            this.recruitCopy = this.Root.Q<Label>("recruit-copy");
            this.recruitFeedback = this.Root.Q<Label>("recruit-feedback");
            this.summaryTown = this.Root.Q<Button>("summary-town");
            this.summaryTitle = this.Root.Q<Label>("summary-title");
            this.summaryBody = this.Root.Q<Label>("summary-body");
            this.outsetDoor0 = this.Root.Q("outset-door-0");
            this.outsetDoor1 = this.Root.Q("outset-door-1");
            this.outsetTitle = this.Root.Q<Button>("outset-title");
            this.outsetQuest = this.Root.Q<Label>("outset-quest");
            this.combatQuest = this.Root.Q<Label>("combat-quest");
            this.prepareQuest = this.Root.Q<Label>("prepare-quest");
            this.rewardsQuest = this.Root.Q<Label>("rewards-quest");
            this.campsiteParty = this.Root.Q<Button>("campsite-party");
            this.campsiteContinue = this.Root.Q<Button>("campsite-continue");
            this.campsiteTitle = this.Root.Q<Button>("campsite-title");
            this.campsiteName = this.Root.Q<Label>("campsite-name");
            this.campsiteRest = this.Root.Q<Label>("campsite-rest");
            this.campsiteQuest = this.Root.Q<Label>("campsite-quest");
            this.hudParty = this.Root.Q<Button>("hud-party");
            this.prepareStartCombat = this.Root.Q<Button>("prepare-start-combat");
            this.prepareReturnTown = this.Root.Q<Button>("prepare-return-town");
            this.prepareTitle = this.Root.Q<Button>("prepare-title");
            this.prepareShortPartyWarning = this.Root.Q("prepare-short-party-warning");
            this.buildClose = this.Root.Q<Button>("build-close");
            this.partyBuildTitle = this.Root.Q<Label>("party-build-title");
            this.buildCampsiteContinue = this.Root.Q<Button>("build-campsite-continue");
            this.buildTitle = this.Root.Q<Button>("build-title");
            this.buildOrbs = this.Root.Q<Button>("build-orbs");
            this.buildEncounters = this.Root.Q<Button>("build-encounters");
            this.buildStartCombat = this.Root.Q<Button>("build-start-combat");
            this.collectRewards = this.Root.Q<Button>("collect-rewards");
            this.returnParty = this.Root.Q<Button>("return-party");
            this.pauseResume = this.Root.Q<Button>("pause-resume");
            this.pauseTitle = this.Root.Q<Button>("pause-title");
            this.rewardsInspect = this.Root.Q<Button>("rewards-inspect");
            this.rewardsContinue = this.Root.Q<Button>("rewards-continue");
            this.rewardsTitle = this.Root.Q<Button>("rewards-title-btn");
            this.rewardsTitleLabel = this.Root.Q<Label>("rewards-title");
            this.rewardsBody = this.Root.Q<Label>("rewards-body");
            this.rewardsIcons = this.Root.Q("rewards-icons");
            if (this.tooltipBody != null)
            {
                this.tooltipBody.enableRichText = true;
            }

            if (this.resultBody != null)
            {
                this.resultBody.enableRichText = true;
            }

            if (this.inspectBody != null)
            {
                this.inspectBody.enableRichText = true;
            }

            if (this.endTurn != null)
            {
                this.endTurn.text = "";
                this.endTurn.style.backgroundImage = StyleKeyword.None;
                this.endTurn.clicked -= this.OnEndTurn;
                this.endTurn.clicked += this.OnEndTurn;
            }

            if (this.playAgain != null)
            {
                this.playAgain.style.backgroundImage = StyleKeyword.None;
                this.playAgain.clicked -= this.OnPlayAgain;
                this.playAgain.clicked += this.OnPlayAgain;
            }

            if (this.chooseEncounter != null)
            {
                this.chooseEncounter.style.backgroundImage = StyleKeyword.None;
                this.chooseEncounter.clicked -= this.OnChooseEncounter;
                this.chooseEncounter.clicked += this.OnChooseEncounter;
            }

            this.BindEncounterPick(this.encounterBack, this.OnEncounterBack);
            this.BindEncounterPick(this.orbStartCombat, this.OnOrbStartCombat);
            this.BindEncounterPick(this.orbBack, this.OnOrbBack);
            this.BindEncounterPick(this.titleStart, this.OnTitleStart);
            this.BindEncounterPick(this.titleContinue, this.OnTitleContinue);
            this.BindEncounterPick(this.townRecruit, this.OnTownRecruit);
            this.BindEncounterPick(this.townPrepare, this.OnTownPrepare);
            this.BindEncounterPick(this.townParty, this.OnTownParty);
            this.BindEncounterPick(this.townEmbark, this.OnTownEmbark);
            this.BindEncounterPick(this.townTitle, this.OnTownTitle);
            this.BindEncounterPick(this.recruitTown, this.OnRecruitTown);
            this.BindEncounterPick(this.summaryTown, this.OnSummaryTown);
            this.BindDoor(this.outsetDoor0, this.OnOutsetDoor0Clicked);
            this.BindDoor(this.outsetDoor1, this.OnOutsetDoor1Clicked);
            this.BindEncounterPick(this.outsetTitle, this.OnOutsetTitle);
            this.BindEncounterPick(this.campsiteParty, this.OnCampsiteParty);
            this.BindEncounterPick(this.campsiteContinue, this.OnCampsiteContinue);
            this.BindEncounterPick(this.campsiteTitle, this.OnCampsiteTitle);
            this.BindEncounterPick(this.hudParty, this.OnHudParty);
            this.BindEncounterPick(this.prepareStartCombat, this.OnBuildStartCombat);
            this.BindEncounterPick(this.prepareReturnTown, this.OnPrepareTown);
            this.BindEncounterPick(this.prepareTitle, this.OnBuildTitle);
            this.BindEncounterPick(this.buildClose, this.OnPartyClose);
            this.BindEncounterPick(this.buildCampsiteContinue, this.OnCampsiteContinue);
            this.BindEncounterPick(this.buildTitle, this.OnBuildTitle);
            this.BindEncounterPick(this.buildOrbs, this.OnBuildOrbs);
            this.BindEncounterPick(this.buildEncounters, this.OnBuildEncounters);
            this.BindEncounterPick(this.buildStartCombat, this.OnBuildStartCombat);
            this.BindEncounterPick(this.collectRewards, this.OnCollectRewards);
            this.BindEncounterPick(this.returnParty, this.OnReturnParty);
            this.BindEncounterPick(this.pauseResume, this.OnPauseResume);
            this.BindEncounterPick(this.pauseTitle, this.OnPauseTitle);
            this.BindEncounterPick(this.rewardsInspect, this.OnRewardsInspect);
            this.BindEncounterPick(this.rewardsContinue, this.OnRewardsContinue);
            this.BindEncounterPick(this.rewardsTitle, this.OnRewardsTitle);

            if (this.logToggle != null)
            {
                this.logToggle.text = "";
                this.logToggle.style.backgroundImage = StyleKeyword.None;
                this.logToggle.clicked -= this.OnLogToggle;
                this.logToggle.clicked += this.OnLogToggle;
            }
        }

        private void OnEndTurn()
        {
            this.NotifyUiClicked();
            this.session?.Submit(CombatCommand.EndTurn());
        }

        private void OnPlayAgain()
        {
            this.NotifyUiClicked();
            this.ReplayRequested?.Invoke();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void OnChooseEncounter()
        {
            this.NotifyUiClicked();
            this.ChooseEncounterRequested?.Invoke();
        }

        private void BindEncounterPick(Button button, System.Action handler)
        {
            if (button == null)
            {
                return;
            }

            button.style.backgroundImage = StyleKeyword.None;
            button.clicked -= handler;
            button.clicked += handler;
        }

        private void BindDoor(VisualElement door, EventCallback<ClickEvent> handler)
        {
            if (door == null)
            {
                return;
            }

            door.UnregisterCallback(handler);
            door.RegisterCallback(handler);
        }

        private void RebuildEncounterPicks()
        {
            if (this.encounterPicks == null)
            {
                return;
            }

            this.encounterPicks.Clear();
            GameCatalog catalog = this.encounterCatalog ?? this.partyCatalog ?? this.workshopCatalog;
            foreach (IEncounterTemplate encounter in EncounterPickerCatalog.Ordered(catalog))
            {
                IEncounterTemplate captured = encounter;
                var button = new Button(() => this.ChooseEncounter(captured))
                {
                    name = "pick-" + captured.Id,
                    text = EncounterPickerCatalog.ButtonLabel(captured)
                };
                button.AddToClassList("encounter-pick");
                button.style.backgroundImage = StyleKeyword.None;
                this.encounterPicks.Add(button);
            }
        }

        private void OnEncounterBack()
        {
            this.NotifyUiClicked();
            this.EncounterBackRequested?.Invoke();
        }

        private void OnTitleStart()
        {
            this.NotifyUiClicked();
            this.StartRequested?.Invoke();
        }

        private void OnTitleContinue()
        {
            this.NotifyUiClicked();
            this.ContinueRequested?.Invoke();
        }

        private void OnTownRecruit()
        {
            this.NotifyUiClicked();
            this.TownRecruitRequested?.Invoke();
        }

        private void OnTownPrepare()
        {
            this.NotifyUiClicked();
            this.TownPrepareRequested?.Invoke();
        }

        private void OnTownParty()
        {
            this.NotifyUiClicked();
            this.TownPartyRequested?.Invoke();
            this.ShowParty(this.partyCatalog, this.partyLoadout);
        }

        private void OnTownEmbark()
        {
            this.NotifyUiClicked();
            if (this.PartyMemberCount() == 0)
            {
                return;
            }

            this.TownEmbarkRequested?.Invoke();
            this.PartyFightRequested?.Invoke();
        }

        private void OnRecruitTown()
        {
            this.NotifyUiClicked();
            this.RecruitTownRequested?.Invoke();
        }

        private void OnTownTitle()
        {
            this.NotifyUiClicked();
            this.TownTitleRequested?.Invoke();
        }

        private void OnSummaryTown()
        {
            this.NotifyUiClicked();
            this.SummaryTownRequested?.Invoke();
        }

        private void OnOutsetDoor0Clicked(ClickEvent evt)
        {
            this.OnOutsetDoor0();
        }

        private void OnOutsetDoor1Clicked(ClickEvent evt)
        {
            this.OnOutsetDoor1();
        }

        private void OnOutsetDoor0()
        {
            this.NotifyUiClicked();
            this.DoorChosen?.Invoke(0);
        }

        private void OnOutsetDoor1()
        {
            this.NotifyUiClicked();
            this.DoorChosen?.Invoke(1);
        }

        private void OnOutsetTitle()
        {
            this.NotifyUiClicked();
            this.OutsetTitleRequested?.Invoke();
        }

        private void OnCampsiteParty()
        {
            this.NotifyUiClicked();
            this.TogglePartyBuild();
        }

        private void OnCampsiteContinue()
        {
            this.NotifyUiClicked();
            this.CampsiteContinueRequested?.Invoke();
        }

        private void OnCampsiteTitle()
        {
            this.NotifyUiClicked();
            this.CampsiteTitleRequested?.Invoke();
        }

        private void OnBuildTitle()
        {
            this.NotifyUiClicked();
            this.PartyTitleRequested?.Invoke();
        }

        private void OnPrepareTown()
        {
            this.NotifyUiClicked();
            this.PrepareTownRequested?.Invoke();
        }

        private void OnBuildOrbs()
        {
            this.NotifyUiClicked();
            this.PartyOrbsRequested?.Invoke();
        }

        private void OnBuildEncounters()
        {
            this.NotifyUiClicked();
            this.PartyEncountersRequested?.Invoke();
        }

        private void OnBuildStartCombat()
        {
            this.NotifyUiClicked();
            if (this.IsTownPrepare() && this.PartyMemberCount() == 0)
            {
                return;
            }

            this.PartyFightRequested?.Invoke();
        }

        private void OnHudParty()
        {
            this.NotifyUiClicked();
            this.TogglePartyBuild();
        }

        private void OnPartyClose()
        {
            this.NotifyUiClicked();
            this.ClosePartyBuild();
        }

        private void OnPartyMemberChanged()
        {
            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
        }

        private void OnPartyChanged()
        {
            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
        }

        private void OnCollectRewards()
        {
            this.NotifyUiClicked();
            this.CollectRewardsRequested?.Invoke();
        }

        private void OnReturnParty()
        {
            this.NotifyUiClicked();
            this.ReturnPartyRequested?.Invoke();
        }

        private void OnPauseResume()
        {
            this.NotifyUiClicked();
            this.PauseResumeRequested?.Invoke();
        }

        private void OnPauseTitle()
        {
            this.NotifyUiClicked();
            this.PauseTitleRequested?.Invoke();
        }

        private void OnRewardsInspect()
        {
            this.NotifyUiClicked();
            this.RewardsInspectRequested?.Invoke();
        }

        private void OnRewardsContinue()
        {
            this.NotifyUiClicked();
            this.RewardsContinueRequested?.Invoke();
        }

        private void OnRewardsTitle()
        {
            this.NotifyUiClicked();
            this.RewardsTitleRequested?.Invoke();
        }

        private void OnOrbStartCombat()
        {
            this.NotifyUiClicked();
            this.orbWorkshopStarted?.Invoke();
        }

        private void OnOrbBack()
        {
            this.NotifyUiClicked();
            this.orbWorkshopCancelled?.Invoke();
        }

        private void ChooseEncounter(IEncounterTemplate encounter)
        {
            this.NotifyUiClicked();
            this.encounterChosen?.Invoke(encounter);
        }

        public void ShowEncounterSelect(System.Action<IEncounterTemplate> onChosen)
        {
            this.encounterChosen = onChosen;
            this.wantsEncounterSelect = true;
            if (this.Root != null)
            {
                this.Root.style.display = DisplayStyle.Flex;
            }

            if (this.encounterSelect != null)
            {
                this.encounterSelect.AddToClassList("visible");
            }

            this.RebuildEncounterPicks();
        }

        public void HideEncounterSelect()
        {
            this.encounterChosen = null;
            this.wantsEncounterSelect = false;
            if (this.encounterSelect != null)
            {
                this.encounterSelect.RemoveFromClassList("visible");
            }

            this.SetCombatChromeVisible(true);
        }

        public void ShowOrbWorkshop(GameCatalog catalog, PartyModel loadout, System.Action onStarted, System.Action onCancelled)
        {
            this.workshopCatalog = catalog;
            this.workshopLoadout = loadout;
            this.orbWorkshopStarted = onStarted;
            this.orbWorkshopCancelled = onCancelled;
            this.wantsOrbWorkshop = true;
            if (this.Root != null)
            {
                this.Root.style.display = DisplayStyle.Flex;
            }

            if (this.orbWorkshop != null)
            {
                this.orbWorkshop.AddToClassList("visible");
            }

            this.SetCombatChromeVisible(false);
            if (this.orbWorkshopView != null)
            {
                this.orbWorkshopView.Show(this.workshopCatalog, this.workshopLoadout);
            }
        }

        public void HideOrbWorkshop()
        {
            this.wantsOrbWorkshop = false;
            this.orbWorkshopStarted = null;
            this.orbWorkshopCancelled = null;
            if (this.orbWorkshop != null)
            {
                this.orbWorkshop.RemoveFromClassList("visible");
            }
        }

        public void ShowTitle(bool canContinue)
        {
            this.continueEnabled = canContinue;
            this.wantsTitle = true;
            this.ShowShellRoot();
            this.SetVisible(this.titleScreen, true);
            this.SetCombatChromeVisible(false);
            this.SetPartyToggleVisible(false);
            if (this.titleContinue != null)
            {
                this.titleContinue.style.display = canContinue ? DisplayStyle.Flex : DisplayStyle.None;
                this.titleContinue.SetEnabled(canContinue);
            }
        }

        public void HideTitle()
        {
            this.wantsTitle = false;
            this.SetVisible(this.titleScreen, false);
        }

        public void ShowTown()
        {
            this.wantsTown = true;
            this.wantsPrepare = false;
            this.ShowShellRoot();
            this.SetVisible(this.prepareScreen, false);
            this.SetVisible(this.townScreen, !this.wantsParty);
            this.SetVisible(this.partyBuild, this.wantsParty);
            this.SetCombatChromeVisible(false);
            this.SetPartyToggleVisible(false);
            this.ApplyTownPartySurface();
        }

        public void HideTown()
        {
            this.wantsTown = false;
            this.SetVisible(this.townScreen, false);
        }

        public void ShowRecruit(GameSession game)
        {
            this.partyGame = game;
            this.wantsRecruit = true;
            this.ShowShellRoot();
            this.SetVisible(this.recruitScreen, true);
            this.SetCombatChromeVisible(false);
            this.SetPartyToggleVisible(false);
            this.SetRecruitFeedback("");
            this.RebuildRecruitList();
        }

        public void HideRecruit()
        {
            this.wantsRecruit = false;
            this.SetVisible(this.recruitScreen, false);
        }

        public void SetRecruitFeedback(string message)
        {
            if (this.recruitFeedback != null)
            {
                this.recruitFeedback.text = message ?? "";
            }
        }

        private void RebuildRecruitList()
        {
            if (this.recruitList == null)
            {
                return;
            }

            this.recruitList.Clear();
            if (this.partyGame == null)
            {
                return;
            }

            IReadOnlyList<Tactics.Runtime.Domain.Town.RecruitOffer> recruits = this.partyGame.ListRecruits();
            if (this.recruitCopy != null)
            {
                this.recruitCopy.text = recruits.Count == 0
                    ? "No Characters are available to recruit."
                    : "Add a Character to the Party. Each offer stays for a few Adventures.";
            }

            for (int i = 0; i < recruits.Count; i++)
            {
                Tactics.Runtime.Domain.Town.RecruitOffer offer = recruits[i];
                ICharacterTemplate recruit = offer.Character;
                var row = new VisualElement();
                row.AddToClassList("recruit-row");
                var portrait = new VisualElement();
                portrait.AddToClassList("recruit-portrait");
                portrait.pickingMode = PickingMode.Ignore;
                Texture2D portraitTexture = CharacterPortraits.Resolve(recruit, this.art);
                if (portraitTexture != null)
                {
                    portrait.style.backgroundImage = new StyleBackground(portraitTexture);
                }

                var copy = new VisualElement();
                copy.AddToClassList("recruit-copy");
                copy.pickingMode = PickingMode.Ignore;
                var name = new Label(recruit.DisplayName + " — " + recruit.PresetName + ", " + recruit.Roles);
                name.AddToClassList("recruit-name");
                name.pickingMode = PickingMode.Ignore;
                string stay = offer.AdventuresRemaining == 1
                    ? "Leaves after 1 Adventure"
                    : "Leaves after " + offer.AdventuresRemaining + " Adventures";
                var meta = new Label(stay);
                meta.AddToClassList("recruit-meta");
                meta.pickingMode = PickingMode.Ignore;
                copy.Add(name);
                copy.Add(meta);
                var add = new Button(() =>
                {
                    this.NotifyUiClicked();
                    this.RecruitRequested?.Invoke(recruit);
                });
                add.text = "Recruit";
                add.AddToClassList("title-action");
                add.AddToClassList("recruit-add");
                row.Add(portrait);
                row.Add(copy);
                row.Add(add);
                this.recruitList.Add(row);
            }
        }

        public void ShowSummary(Summary summary, GameCatalog catalog)
        {
            this.shownSummary = summary;
            this.partyCatalog = catalog;
            this.wantsSummary = true;
            this.ShowShellRoot();
            this.SetVisible(this.summaryScreen, true);
            this.SetCombatChromeVisible(false);
            this.SetPartyToggleVisible(false);
            if (this.summaryTitle != null)
            {
                this.summaryTitle.text = summary != null && summary.IsDefeat ? "Defeat" : "Summary";
            }

            if (this.summaryBody != null)
            {
                this.summaryBody.text = this.BuildSummaryBody(summary);
            }
        }

        public void HideSummary()
        {
            this.wantsSummary = false;
            this.SetVisible(this.summaryScreen, false);
        }

        public void ShowOutset(IReadOnlyList<AdventureDoor> doors, Quest quest)
        {
            this.shownDoors = CopyDoors(doors);
            this.shownQuest = quest;
            this.wantsOutset = true;
            this.wantsCampsite = false;
            this.ShowShellRoot();
            this.SetVisible(this.outsetScreen, !this.wantsParty);
            this.SetVisible(this.campsiteScreen, false);
            this.SetVisible(this.partyBuild, this.wantsParty);
            if (this.wantsParty)
            {
                this.SetPrepareChromeVisible();
                this.partyBuildView?.SetCombatEncounterActive(false);
                this.partyBuildView?.Show(this.partyCatalog, this.partyLoadout, this.partyGame);
                this.RefreshPrepareActionBar();
            }
            else
            {
                this.SetCombatChromeVisible(false);
            }

            this.RefreshPartyToggle();
            this.ApplyAdventureQuestProgress();
            ApplyDoor(this.outsetDoor0, "outset-door-0", doors, 0);
            ApplyDoor(this.outsetDoor1, "outset-door-1", doors, 1);
        }

        public void HideOutset()
        {
            this.wantsOutset = false;
            this.SetVisible(this.outsetScreen, false);
        }

        public void ShowCampsite(string campsiteName, Quest quest, string restBody)
        {
            this.ShowCampsite(campsiteName, quest, restBody, this.partyCatalog, this.partyLoadout, this.partyGame);
        }

        public void ShowCampsite(
            string campsiteName,
            Quest quest,
            string restBody,
            GameCatalog catalog,
            PartyModel loadout,
            GameSession game)
        {
            this.shownCampsiteName = campsiteName ?? string.Empty;
            this.shownCampsiteRest = restBody ?? string.Empty;
            this.shownQuest = quest;
            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
            this.partyGame = game;
            bool keepPartyOpen = this.wantsCampsite && this.wantsParty;
            this.wantsCampsite = true;
            this.wantsOutset = false;
            this.wantsParty = keepPartyOpen;
            this.ShowShellRoot();
            this.SetVisible(this.campsiteScreen, !keepPartyOpen);
            this.SetVisible(this.partyBuild, keepPartyOpen);
            this.SetVisible(this.outsetScreen, false);
            if (keepPartyOpen)
            {
                this.SetPrepareChromeVisible();
                this.partyBuildView?.SetCombatEncounterActive(false);
                this.partyBuildView?.Show(this.partyCatalog, this.partyLoadout, this.partyGame);
                this.RefreshPrepareActionBar();
            }
            else
            {
                this.SetCombatChromeVisible(false);
            }

            this.SetPartyToggleVisible(false);
            this.SetCampsiteContinueVisible(keepPartyOpen);
            if (this.campsiteParty != null)
            {
                this.campsiteParty.text = "Party";
            }
            if (this.campsiteName != null)
            {
                this.campsiteName.text = this.shownCampsiteName;
            }

            if (this.campsiteRest != null)
            {
                this.campsiteRest.text = this.shownCampsiteRest;
            }

            this.ApplyAdventureQuestProgress();
        }

        /// <summary>
        /// Shows Quest progress on the Combat HUD and later Adventure beats.
        /// </summary>
        public void ShowAdventureQuest(Quest quest)
        {
            this.shownQuest = quest;
            this.ApplyAdventureQuestProgress();
        }

        public void HideCampsite()
        {
            this.wantsCampsite = false;
            this.SetVisible(this.campsiteScreen, false);
            if (this.wantsParty)
            {
                this.HidePartyBuild();
            }
        }

        private bool PassesGameSessionToParty()
        {
            return this.wantsTown
                || this.wantsPrepare
                || this.wantsOutfit
                || this.wantsCampsite
                || this.wantsOutset
                || this.IsCombatEncounterActive;
        }

        private bool IsOutOfCombatSetup()
        {
            return this.wantsPrepare || this.wantsCampsite || this.wantsOutset;
        }

        private void SetCampsiteContinueVisible(bool visible)
        {
            if (this.buildCampsiteContinue == null)
            {
                return;
            }

            this.buildCampsiteContinue.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static AdventureDoor[] CopyDoors(IReadOnlyList<AdventureDoor> doors)
        {
            if (doors == null || doors.Count == 0)
            {
                return Array.Empty<AdventureDoor>();
            }

            var copy = new AdventureDoor[doors.Count];
            for (int i = 0; i < doors.Count; i++)
            {
                copy[i] = doors[i];
            }

            return copy;
        }

        private static void ApplyDoor(VisualElement doorElement, string doorName, IReadOnlyList<AdventureDoor> doors, int index)
        {
            if (doorElement == null)
            {
                return;
            }

            Label typeLabel = doorElement.Q<Label>(doorName + "-type");
            Label nameLabel = doorElement.Q<Label>(doorName + "-name");
            AdventureDoor door = doors != null && index >= 0 && index < doors.Count ? doors[index] : null;
            doorElement.EnableInClassList("skirmish", false);
            doorElement.EnableInClassList("campsite", false);
            doorElement.EnableInClassList("unavailable", door == null);
            doorElement.SetEnabled(door != null);
            if (door == null)
            {
                if (typeLabel != null)
                {
                    typeLabel.text = "Door";
                }

                if (nameLabel != null)
                {
                    nameLabel.text = "";
                }

                return;
            }

            bool campsite = door.Kind == AdventureStopKind.Campsite;
            doorElement.EnableInClassList("campsite", campsite);
            doorElement.EnableInClassList("skirmish", !campsite);
            if (typeLabel != null)
            {
                typeLabel.text = door.ShownType;
            }

            if (nameLabel != null)
            {
                nameLabel.text = door.StopName ?? string.Empty;
            }
        }

        private void ApplyAdventureQuestProgress()
        {
            ApplyQuestProgress(this.outsetQuest, this.shownQuest);
            ApplyQuestProgress(this.campsiteQuest, this.shownQuest);
            ApplyQuestProgress(this.combatQuest, this.shownQuest);
            ApplyQuestProgress(this.prepareQuest, this.shownQuest);
            ApplyQuestProgress(this.rewardsQuest, this.shownQuest);
            this.SetQuestTrackerVisible(this.prepareQuest, this.wantsPrepare);
            this.SetQuestTrackerVisible(this.rewardsQuest, this.wantsOutfit);
        }

        private void SetQuestTrackerVisible(Label label, bool visible)
        {
            if (label == null)
            {
                return;
            }

            label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static void ApplyQuestProgress(Label label, Quest quest)
        {
            if (label == null)
            {
                return;
            }

            int completed = quest != null ? quest.CompletedSkirmishCount : 0;
            int required = quest != null ? quest.RequiredSkirmishes : Quest.RequiredSkirmishCount;
            label.text = "Quest: Complete 3 Skirmishes. " + completed + " / " + required;
        }

        private string BuildSummaryBody(Summary summary)
        {
            if (summary == null)
            {
                return string.Empty;
            }

            string body = summary.Body ?? string.Empty;
            if (summary.EncounterReward != null && !summary.IsDefeat)
            {
                body += "\nEncounter Reward: " + summary.EncounterReward.Title;
            }

            if (summary.AdventureReward != null && !summary.IsDefeat)
            {
                body += "\nAdventure Reward: " + summary.AdventureReward.Title;
            }

            return body;
        }

        public void ShowPrepare(GameCatalog catalog, PartyModel loadout, bool openParty)
        {
            this.ShowPrepare(catalog, loadout, this.partyGame, openParty);
        }

        public void ShowPrepare(GameCatalog catalog, PartyModel loadout, GameSession game, bool openParty)
        {
            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
            this.partyGame = game;
            this.wantsPrepare = true;
            this.wantsParty = openParty;
            if (game != null && game.Adventure != null)
            {
                this.shownQuest = game.Adventure.Quest;
            }

            this.ShowShellRoot();
            this.SetVisible(this.prepareScreen, true);
            this.SetPrepareChromeVisible();
            this.ApplyTownPrepareLayout();
            this.ShowTownPreparePackingIfNeeded(openParty);
            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
            this.ApplyTownPrepareChrome();
            this.ApplyTownPreparePartySurface();
            this.ApplyAdventureQuestProgress();
        }

        public void HidePrepare()
        {
            this.wantsPrepare = false;
            this.wantsOutfit = false;
            this.SetVisible(this.prepareScreen, false);
            if (this.prepareStartCombat != null)
            {
                this.prepareStartCombat.text = "Embark";
                this.prepareStartCombat.SetEnabled(true);
            }

            this.ApplyTownPrepareLayout();
            this.ApplyAdventureQuestProgress();
        }

        public void SetRunParty(GameCatalog catalog, PartyModel loadout)
        {
            this.SetAdventureParty(catalog, loadout, this.partyGame);
        }

        public void SetAdventureParty(GameCatalog catalog, PartyModel loadout, GameSession game)
        {
            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
            this.partyGame = game;
        }

        public bool IsPartyOpen => this.wantsParty;

        public bool HasFocusedPartySearch => this.partyBuildView != null && this.partyBuildView.HasFocusedSearch;

        public bool IsCombatChromeVisible => this.IsCombatEncounterActive;

        private bool IsCombatEncounterActive => this.session != null
            && !this.session.isOver
            && (this.session.isReady || this.wantsPause);

        public void TogglePartyBuild()
        {
            if (this.wantsParty)
            {
                this.ClosePartyBuild();
                return;
            }

            this.ShowParty(this.partyCatalog, this.partyLoadout);
        }

        public void ShowParty(GameCatalog catalog, PartyModel loadout)
        {
            if (catalog == null || loadout == null)
            {
                return;
            }

            bool isOpening = !this.wantsParty;
            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
            this.wantsParty = true;
            this.ShowShellRoot();
            this.SetVisible(this.partyBuild, true);
            this.SetCombatChromeVisible(this.IsCombatEncounterActive);
            if (this.wantsTown)
            {
                this.SetVisible(this.townScreen, false);
            }

            if (this.wantsPrepare)
            {
                this.SetPrepareChromeVisible();
            }

            this.FeedCombatPartySnapshot();
            this.partyBuildView?.SetCombatEncounterActive(this.IsCombatEncounterActive);
            this.partyBuildView?.Show(catalog, loadout, this.PassesGameSessionToParty() ? this.partyGame : null);
            this.ApplyTownPrepareChrome();
            this.ApplyTownPreparePartySurface();
            if (isOpening)
            {
                this.partyBuildView?.UnfocusSearchBoxes();
            }

            if (this.wantsCampsite)
            {
                this.SetVisible(this.campsiteScreen, false);
                this.SetPrepareChromeVisible();
                this.SetCampsiteContinueVisible(true);
            }

            if (this.wantsOutset)
            {
                this.SetVisible(this.outsetScreen, false);
                this.SetPrepareChromeVisible();
            }

            if (this.wantsPause)
            {
                this.ApplyPauseOverlay();
            }

            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
            this.RefreshPartyToggle();
        }

        private void FeedCombatPartySnapshot()
        {
            if (this.partyBuildView == null)
            {
                return;
            }

            if (this.IsCombatEncounterActive)
            {
                this.partyBuildView.SetCombatEncounterSnapshot(this.session.EncounterSnapshot());
                return;
            }

            this.partyBuildView.SetCombatEncounterSnapshot(null);
        }

        public void HidePartyBuild()
        {
            this.wantsParty = false;
            this.partyBuildView?.ResetBrowseSearch();
            this.partyBuildView?.ResetBrowseSort();
            this.partyBuildView?.ResetBrowseKindChips();
            this.SetVisible(this.partyBuild, false);
            this.iconHost?.HideOverlays();
            this.RefreshPartyToggle();
        }

        public bool HandlePartyPanelEscape()
        {
            if (!this.wantsParty)
            {
                return false;
            }

            if (this.partyBuildView != null && this.partyBuildView.HandleSearchEscape())
            {
                return true;
            }

            this.ClosePartyBuild();
            return true;
        }

        public void ClosePartyBuild()
        {
            this.HidePartyBuild();
            if (this.wantsTown)
            {
                this.ShowTown();
                return;
            }

            if (this.wantsPrepare)
            {
                if (this.IsTownPrepare())
                {
                    this.RestoreTownPreparePacking();
                    return;
                }

                this.iconHost?.BeginSurface(this);
                this.builtPreparePartyMember = null;
                this.RefreshPrepareActionBar();
                return;
            }

            if (this.wantsCampsite)
            {
                this.SetVisible(this.campsiteScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetCampsiteContinueVisible(false);
                if (this.campsiteParty != null)
                {
                    this.campsiteParty.text = "Party";
                }

                return;
            }

            if (this.wantsOutset)
            {
                this.SetVisible(this.outsetScreen, true);
                this.SetCombatChromeVisible(false);
                this.RefreshPartyToggle();
                return;
            }

            if (this.wantsPause)
            {
                this.ApplyPauseOverlay();
            }

            this.chrome?.InvalidateActionBar();
        }

        public void ShowPause()
        {
            this.wantsPause = true;
            this.ShowShellRoot();
            this.ApplyPauseOverlay();
        }

        public void HidePause()
        {
            this.wantsPause = false;
            this.ApplyPauseOverlay();
        }

        private void ApplyPauseOverlay()
        {
            if (this.pauseOverlay == null)
            {
                return;
            }

            if (this.wantsPause && !this.wantsParty)
            {
                this.pauseOverlay.AddToClassList("visible");
                return;
            }

            this.pauseOverlay.RemoveFromClassList("visible");
        }

        public void ShowRewards(string body)
        {
            this.ShowRewards(body, null, null);
        }

        public void ShowRewards(string body, Reward reward, GameCatalog catalog)
        {
            this.rewardsText = body;
            this.shownReward = reward;
            this.shownRewardCatalog = catalog;
            this.wantsRewards = true;
            this.ShowShellRoot();
            this.iconHost?.BeginSurface(this);
            if (this.result != null)
            {
                this.result.RemoveFromClassList("visible");
            }

            if (this.rewardsOverlay != null)
            {
                this.rewardsOverlay.AddToClassList("visible");
            }

            if (this.rewardsBody != null)
            {
                this.rewardsBody.text = body ?? "";
            }

            bool defeat = reward != null && reward.Title == "Defeat";
            if (this.rewardsTitleLabel != null)
            {
                this.rewardsTitleLabel.text = defeat ? "Defeat" : "Reward";
                this.rewardsTitleLabel.EnableInClassList("victory", !defeat);
                this.rewardsTitleLabel.EnableInClassList("defeat", defeat);
            }

            this.RebuildRewardIcons(reward, catalog);
            this.SetOutfitRewardButtons();
            this.ApplyAdventureQuestProgress();
        }

        private void RebuildRewardIcons(Reward reward, GameCatalog catalog)
        {
            if (this.rewardsIcons == null)
            {
                return;
            }

            this.rewardsIcons.Clear();
            if (reward == null || catalog == null)
            {
                return;
            }

            foreach (IItemTemplate item in reward.Equipment)
            {
                if (item == null)
                {
                    continue;
                }

                var sprite = this.ItemSprite(item);
                var tile = new HudIconTile(item.Name, sprite, 0, false, false, true);
                tile.AddToClassList("reward-icon-slot");
                this.rewardsIcons.Add(tile);
                var kind = item.IsConsumable ? HudIconKind.Consumable : HudIconKind.Equipment;
                this.iconHost?.BindIcon(tile, new HudIconPayload(kind, "rewards", true, sprite, item.Name, item), false);
            }

            foreach (IItemTemplate passiveOrb in reward.PassiveOrbs)
            {
                if (passiveOrb == null)
                {
                    continue;
                }

                var sprite = this.PassiveOrbSprite(passiveOrb);
                var tile = new HudIconTile(passiveOrb.Name, sprite, 0, false, false, true);
                tile.AddToClassList("reward-icon-slot");
                this.rewardsIcons.Add(tile);
                this.iconHost?.BindIcon(tile, new HudIconPayload(HudIconKind.Passive, "rewards", true, sprite, passiveOrb.Name, passiveOrb), false);
            }
        }

        public void ShowOutfitReward(Reward reward, GameCatalog catalog, GameSession game, PartyModel loadout)
        {
            this.wantsOutfit = true;
            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
            this.partyGame = game;
            this.ShowRewards(
                "The Encounter Reward is in the Inventory. You may change Loadout or use Consumables.",
                reward,
                catalog);
        }

        public void ShowOutfitLoadout()
        {
            if (!this.wantsOutfit)
            {
                return;
            }

            this.HideRewards();
            this.wantsOutfit = true;
            this.ShowParty(this.partyCatalog, this.partyLoadout);
        }

        public void HideRewards()
        {
            this.wantsRewards = false;
            if (this.rewardsOverlay != null)
            {
                this.rewardsOverlay.RemoveFromClassList("visible");
            }
        }

        private void SetOutfitRewardButtons()
        {
            if (this.rewardsContinue != null)
            {
                this.rewardsContinue.style.display = this.wantsOutfit ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (this.rewardsTitle != null)
            {
                this.rewardsTitle.style.display = this.wantsOutfit ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        public void HideResult()
        {
            if (this.result != null)
            {
                this.result.RemoveFromClassList("visible");
            }
        }

        public void HideAllShellScreens()
        {
            this.HideTitle();
            this.HideTown();
            this.HideRecruit();
            this.HideSummary();
            this.HideOutset();
            this.HideCampsite();
            this.HidePrepare();
            this.HidePartyBuild();
            this.HideEncounterSelect();
            this.HideOrbWorkshop();
            this.HidePause();
            this.HideRewards();
            this.HideResult();
            this.wantsOutfit = false;
            this.ApplyTownPrepareChrome();
            this.ApplyAdventureQuestProgress();
        }

        private void ShowShellRoot()
        {
            if (this.Root != null)
            {
                this.Root.style.display = DisplayStyle.Flex;
            }
        }

        private void SetVisible(VisualElement element, bool visible)
        {
            if (element == null)
            {
                return;
            }

            if (visible)
            {
                element.AddToClassList("visible");
            }
            else
            {
                element.RemoveFromClassList("visible");
            }
        }

        private void SetCombatChromeVisible(bool visible)
        {
            if (this.Root == null)
            {
                return;
            }

            DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            this.SetDisplay(this.Root.Q("top-row"), display);
            this.SetDisplay(this.party, display);
            this.SetDisplay(this.Root.Q("action-bar"), display);
            this.SetDisplay(this.combatLog, display);
            this.SetDisplay(this.Root.Q("context-panel"), display);
            this.SetActionPointChromeVisible(visible);
        }

        private void SetPrepareChromeVisible()
        {
            if (this.Root == null)
            {
                return;
            }

            this.SetDisplay(this.Root.Q("top-row"), DisplayStyle.None);
            this.SetDisplay(this.party, DisplayStyle.None);
            this.SetDisplay(this.Root.Q("action-bar"), DisplayStyle.None);
            this.SetDisplay(this.combatLog, DisplayStyle.None);
            this.SetDisplay(this.Root.Q("context-panel"), DisplayStyle.None);
            this.SetActionPointChromeVisible(false);
            this.RefreshPartyToggle();
        }

        private void ApplyTownPrepareChrome()
        {
            bool townPrepare = this.IsTownPrepare();
            int partyCount = this.PartyMemberCount();
            if (this.prepareStartCombat != null)
            {
                this.prepareStartCombat.text = this.wantsOutfit ? "Continue" : "Embark";
                this.prepareStartCombat.SetEnabled(!townPrepare || partyCount > 0);
            }

            if (this.prepareReturnTown != null)
            {
                this.prepareReturnTown.style.display = townPrepare ? DisplayStyle.Flex : DisplayStyle.None;
            }

            bool shortParty = townPrepare && partyCount > 0 && partyCount < PartyModel.MaxPartyMembers;
            this.SetDisplay(this.prepareShortPartyWarning, shortParty ? DisplayStyle.Flex : DisplayStyle.None);
        }

        private void ApplyTownPrepareLayout()
        {
            if (this.partyBuild == null)
            {
                return;
            }

            this.partyBuild.EnableInClassList("town-prepare", this.IsTownPrepare());
            if (this.prepareScreen != null)
            {
                this.prepareScreen.EnableInClassList("town-prepare", this.IsTownPrepare());
            }
        }

        private void ShowTownPreparePackingIfNeeded(bool openParty)
        {
            bool showPacking = openParty || this.IsTownPrepare();
            this.SetVisible(this.partyBuild, showPacking);
            if (showPacking)
            {
                this.partyBuildView?.SetCombatEncounterActive(false);
                this.partyBuildView?.Show(this.partyCatalog, this.partyLoadout, this.partyGame);
                return;
            }

            this.iconHost?.BeginSurface(this);
        }

        private void RestoreTownPreparePacking()
        {
            this.SetVisible(this.prepareScreen, true);
            this.SetPrepareChromeVisible();
            this.ApplyTownPrepareLayout();
            this.ShowTownPreparePackingIfNeeded(false);
            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
            this.ApplyTownPrepareChrome();
            this.ApplyTownPreparePartySurface();
            this.ApplyAdventureQuestProgress();
        }

        private void ApplyTownPreparePartySurface()
        {
            bool townPrepareClosed = this.IsTownPrepare() && !this.wantsParty;
            if (this.partyBuildTitle != null)
            {
                this.partyBuildTitle.text = townPrepareClosed ? "Prepare" : "Party";
            }

            if (this.buildClose != null)
            {
                this.buildClose.style.display = townPrepareClosed ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        private void ApplyTownPartySurface()
        {
            if (this.townScreen != null)
            {
                this.townScreen.pickingMode = this.wantsParty ? PickingMode.Ignore : PickingMode.Position;
                this.townScreen.SetEnabled(!this.wantsParty);
            }

            if (this.partyBuild != null)
            {
                this.partyBuild.pickingMode = PickingMode.Position;
                this.partyBuild.style.backgroundColor = new Color(8f / 255f, 7f / 255f, 6f / 255f, 1f);
            }

            if (this.townEmbark != null)
            {
                this.townEmbark.SetEnabled(this.PartyMemberCount() > 0);
            }
        }

        private void SetActionPointChromeVisible(bool visible)
        {
            DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            this.SetDisplay(this.characterAp, display);
            this.SetDisplay(this.characterApText, display);
            if (this.Root != null)
            {
                this.SetDisplay(this.Root.Q(className: "ap-block"), display);
            }
        }

        private bool IsTownPrepare()
        {
            return this.wantsPrepare && !this.wantsOutfit;
        }

        private int PartyMemberCount()
        {
            return this.partyLoadout != null ? this.partyLoadout.PartyMembers.Count : 0;
        }

        private void SetDisplay(VisualElement element, DisplayStyle display)
        {
            if (element != null)
            {
                element.style.display = display;
            }
        }

        private void RefreshPartyToggle()
        {
            bool inRun = this.wantsPrepare
                || this.wantsCampsite
                || this.wantsOutset
                || (this.session != null && !this.session.isOver && (this.session.isReady || this.wantsPause));
            bool blocked = this.wantsTitle || this.wantsTown || this.wantsRecruit || this.wantsSummary || this.wantsRewards || this.wantsParty;
            this.SetPartyToggleVisible(inRun && !blocked);
            if (this.hudParty != null)
            {
                this.hudParty.text = "Party";
                this.hudParty.EnableInClassList("combat", this.session != null && this.session.isReady);
            }
        }

        private void SetPartyToggleVisible(bool visible)
        {
            if (this.hudParty == null)
            {
                return;
            }

            if (visible)
            {
                this.hudParty.AddToClassList("visible");
            }
            else
            {
                this.hudParty.RemoveFromClassList("visible");
            }
        }

        private void OnLogToggle()
        {
            this.NotifyUiClicked();
            this.logCollapsed = !this.logCollapsed;
            this.ApplyLogCollapsed();
        }

        private void ApplyLogCollapsed()
        {
            if (this.combatLog != null)
            {
                this.combatLog.EnableInClassList("collapsed", this.logCollapsed);
            }

            if (this.logLines != null)
            {
                this.logLines.style.display = this.logCollapsed ? DisplayStyle.None : DisplayStyle.Flex;
            }

            if (this.logCaret != null)
            {
                this.logCaret.text = this.logCollapsed ? "▴" : "▾";
            }
        }

        private void Update()
        {
            if (this.wantsParty
                && !this.IsCombatEncounterActive
                && Keyboard.current != null
                && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                this.HandlePartyPanelEscape();
            }

            this.Refresh();
        }

        private void LateUpdate()
        {
            if (this.chrome == null || this.session == null || !this.session.isReady)
            {
                return;
            }

            this.chrome.UpdatePlates(this.session.EncounterSnapshot(), this.PlateAnchors());
        }

        public void Refresh()
        {
            if (this.Root == null)
            {
                return;
            }

            if (this.wantsTitle)
            {
                this.ShowShellRoot();
                this.SetVisible(this.titleScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                return;
            }

            if (this.wantsTown)
            {
                this.ShowShellRoot();
                this.SetVisible(this.townScreen, !this.wantsParty);
                this.SetVisible(this.partyBuild, this.wantsParty);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                if (this.wantsParty)
                {
                    this.partyBuildView?.SetCombatEncounterActive(false);
                    this.FeedCombatPartySnapshot();
                    this.partyBuildView?.Show(
                        this.partyCatalog,
                        this.partyLoadout,
                        this.partyGame);
                }

                this.ApplyTownPartySurface();
                return;
            }

            if (this.wantsRecruit)
            {
                this.ShowShellRoot();
                this.SetVisible(this.recruitScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                return;
            }

            if (this.wantsSummary)
            {
                this.ShowShellRoot();
                this.SetVisible(this.summaryScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                return;
            }

            if (this.wantsOutset)
            {
                this.ShowShellRoot();
                this.SetVisible(this.outsetScreen, !this.wantsParty);
                this.SetVisible(this.partyBuild, this.wantsParty);
                if (this.wantsParty)
                {
                    this.SetPrepareChromeVisible();
                    this.partyBuildView?.SetCombatEncounterActive(false);
                    this.FeedCombatPartySnapshot();
                    this.partyBuildView?.Show(
                        this.partyCatalog,
                        this.partyLoadout,
                        this.PassesGameSessionToParty() ? this.partyGame : null);
                    this.RefreshPrepareActionBar();
                }
                else
                {
                    this.SetCombatChromeVisible(false);
                }

                this.RefreshPartyToggle();
                return;
            }

            if (this.wantsCampsite)
            {
                this.ShowShellRoot();
                this.SetVisible(this.campsiteScreen, !this.wantsParty);
                this.SetVisible(this.partyBuild, this.wantsParty);
                this.SetPartyToggleVisible(false);
                this.SetCampsiteContinueVisible(this.wantsParty);
                if (this.wantsParty)
                {
                    this.SetPrepareChromeVisible();
                    this.partyBuildView?.SetCombatEncounterActive(false);
                    this.partyBuildView?.Refresh();
                    this.RefreshPrepareActionBar();
                }
                else
                {
                    this.SetCombatChromeVisible(false);
                }

                return;
            }

            if (this.session == null || (!this.session.isReady && !this.wantsPause))
            {
                bool selecting = this.encounterSelect != null && this.encounterSelect.ClassListContains("visible");
                bool workshop = this.orbWorkshop != null && this.orbWorkshop.ClassListContains("visible");
                bool title = this.titleScreen != null && this.titleScreen.ClassListContains("visible");
                bool town = this.townScreen != null && this.townScreen.ClassListContains("visible");
                bool summary = this.summaryScreen != null && this.summaryScreen.ClassListContains("visible");
                bool outset = this.outsetScreen != null && this.outsetScreen.ClassListContains("visible");
                bool campsite = this.campsiteScreen != null && this.campsiteScreen.ClassListContains("visible");
                bool prepare = this.prepareScreen != null && this.prepareScreen.ClassListContains("visible");
                bool party = this.partyBuild != null && this.partyBuild.ClassListContains("visible");
                bool rewards = this.rewardsOverlay != null && this.rewardsOverlay.ClassListContains("visible");
                bool shell = selecting || workshop || title || town || summary || outset || campsite || prepare || party || rewards;
                this.Root.style.display = shell ? DisplayStyle.Flex : DisplayStyle.None;
                if (prepare)
                {
                    this.SetPrepareChromeVisible();
                    bool showPacking = this.wantsParty || this.IsTownPrepare();
                    this.SetVisible(this.partyBuild, showPacking);
                    if (showPacking)
                    {
                        this.partyBuildView?.Refresh();
                    }

                    this.RefreshPrepareActionBar();
                    this.ApplyTownPrepareChrome();
                    this.ApplyTownPreparePartySurface();
                }
                else
                {
                    this.SetCombatChromeVisible(!shell);
                    this.SetPartyToggleVisible(false);
                }

                return;
            }

            if (this.wantsPause)
            {
                this.ApplyPauseOverlay();
            }

            this.SetCombatChromeVisible(true);
            this.ApplyAdventureQuestProgress();
            this.SetVisible(this.partyBuild, this.wantsParty);
            this.RefreshPartyToggle();
            if (this.wantsParty)
            {
                this.partyBuildView?.SetCombatEncounterActive(this.IsCombatEncounterActive);
                this.FeedCombatPartySnapshot();
                this.partyBuildView?.Refresh();
            }

            if (this.endTurn != null)
            {
                this.endTurn.style.display = DisplayStyle.Flex;
            }

            this.Root.style.display = DisplayStyle.Flex;
            this.EnsureArt();
            if (this.boundSession != this.session)
            {
                this.boundSession = this.session;
                this.chrome?.ResetBuild();
            }

            this.EnsureChrome();
            if (this.chrome == null)
            {
                return;
            }

            this.chrome.Refresh(this.session.EncounterSnapshot(), Time.time, this.wantsRewards, this.wantsParty);
        }

        private void EnsureChrome()
        {
            if (this.chrome == null)
            {
                this.BindChrome();
            }
        }

        private void BindChrome()
        {
            if (this.session == null || this.Root == null)
            {
                this.chrome = null;
                return;
            }

            this.chrome = new CombatHudChrome();
            this.chrome.Bind(this.Root, this.iconHost, this, this, this.feedbackVisuals);
        }

        private IReadOnlyList<CombatHudPlateAnchor> PlateAnchors()
        {
            var anchors = new List<CombatHudPlateAnchor>();
            if (this.views == null || this.cam == null || this.Root == null || this.Root.panel == null)
            {
                return anchors;
            }

            foreach (KeyValuePair<int, CharacterView> pair in this.views)
            {
                CharacterView view = pair.Value;
                if (view == null || view.Snapshot == null)
                {
                    continue;
                }

                CharacterSnapshot character = view.Snapshot;
                Vector3 screen = this.cam.WorldToScreenPoint(view.transform.position + Vector3.up * (1.85f * view.transform.localScale.y));
                bool visible = screen.z >= 0f;
                Vector2 hudPosition = visible ? this.ScreenToHud(new Vector2(screen.x, screen.y)) : Vector2.zero;
                anchors.Add(new CombatHudPlateAnchor(character.Uid, hudPosition, visible));
            }

            return anchors;
        }

        private void RefreshPrepareActionBar()
        {
            if (!this.IsOutOfCombatSetup() || this.partyCatalog == null || this.partyLoadout == null || this.abilities == null)
            {
                return;
            }

            var bar = this.Root.Q("action-bar");
            if (bar != null)
            {
                bar.style.display = this.IsCombatEncounterActive ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (this.endTurn != null)
            {
                this.endTurn.style.display = DisplayStyle.None;
            }

            ICharacterTemplate partyMember = this.partyBuildView != null ? this.partyBuildView.SelectedPartyMember : null;
            if (!this.IsListedPreparePartyMember(partyMember) && this.partyLoadout.PartyMembers.Count > 0)
            {
                partyMember = this.partyLoadout.PartyMembers[0];
            }

            if (partyMember == null)
            {
                return;
            }

            var build = this.partyLoadout.Evaluate(partyMember);
            IReadOnlyList<ActionBarShortcut> slots = this.partyLoadout.ActionBarSlots(partyMember);
            string slotKey = this.ActionBarSlotKey(slots);
            bool rebuild = !TemplateIdentity<ICharacterTemplate>.Same(this.builtPreparePartyMember, partyMember)
                || this.builtPrepareAbilityKey != slotKey;
            this.iconHost?.RegisterDropTarget(this.abilities, new HudDropTarget("action-bar", false, partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.ActionBarKinds));
            this.iconHost?.RegisterDropTarget(bar, new HudDropTarget("action-bar", false, partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.ActionBarKinds));
            if (!rebuild)
            {
                return;
            }

            this.builtPreparePartyMember = partyMember;
            this.builtPrepareAbilityCount = slots.Count;
            this.builtPrepareItemCount = 0;
            this.builtPrepareAbilityKey = slotKey;
            this.chrome?.InvalidateActionBar();
            if (this.characterName != null)
            {
                this.characterName.text = build.DisplayName;
            }

            if (this.characterApText != null)
            {
                int maxAp = new CombatRules().maxAp + build.Speed;
                this.characterApText.text = maxAp + " / " + maxAp + " AP";
            }

            if (this.characterPortraitIcon != null)
            {
                var portrait = this.PortraitTexture(partyMember);
                this.characterPortraitIcon.style.backgroundImage = portrait != null ? new StyleBackground(portrait) : StyleKeyword.None;
            }

            if (!this.wantsParty && !this.IsTownPrepare())
            {
                this.iconHost?.BeginSurface(this);
            }

            this.abilities.Clear();
            this.abilityButtons.Clear();
            for (int i = 0; i < slots.Count; i++)
            {
                ActionBarShortcut shortcut = slots[i];
                bool isEmpty = shortcut == null || shortcut.IsEmpty;
                HudIconTile tile;
                HudIconPayload payload = null;
                if (!isEmpty && shortcut.Ability != null)
                {
                    Ability ability = this.FindCurrentAbility(build, shortcut.Ability);
                    string caption = ability != null ? ability.Name : shortcut.Ability.Name;
                    var sprite = this.AbilitySprite(shortcut.Ability);
                    tile = new HudIconTile(caption, sprite, 0, false, false, true);
                    payload = new HudIconPayload(
                        HudIconKind.Ability,
                        "action-bar",
                        false,
                        sprite,
                        caption,
                        null,
                        shortcut.Ability,
                        null,
                        partyMember,
                        i.ToString(),
                        false,
                        i);
                }
                else if (!isEmpty && shortcut.Consumable != null)
                {
                    IItemTemplate item = shortcut.Consumable;
                    var sprite = this.ItemSprite(item);
                    int count = this.partyLoadout.EquipmentCount(item);
                    tile = new HudIconTile(item.Name, sprite, count, false, false, true);
                    payload = new HudIconPayload(
                        HudIconKind.Consumable,
                        "action-bar",
                        false,
                        sprite,
                        item.Name,
                        item,
                        null,
                        null,
                        partyMember,
                        i.ToString(),
                        false,
                        i);
                }
                else
                {
                    tile = new HudIconTile("Empty", null, 0, false, true, true);
                }

                this.abilities.Add(tile);
                if (payload != null)
                {
                    this.iconHost?.BindIcon(tile, payload, true);
                }

                this.iconHost?.RegisterDropTarget(
                    tile,
                    new HudDropTarget(
                        "action-bar",
                        isEmpty,
                        partyMember,
                        null,
                        EquipmentSlot.Weapon,
                        false,
                        ActionButtonKinds.ActionBarKinds,
                        i));
            }
        }

        private bool IsListedPreparePartyMember(ICharacterTemplate candidate)
        {
            if (candidate == null || this.partyLoadout == null)
            {
                return false;
            }

            for (int i = 0; i < this.partyLoadout.PartyMembers.Count; i++)
            {
                if (TemplateIdentity<ICharacterTemplate>.Same(this.partyLoadout.PartyMembers[i], candidate))
                {
                    return true;
                }
            }

            return false;
        }

        private Vector2 ScreenToHud(Vector2 screenBottomLeft)
        {
            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(this.Root.panel, screenBottomLeft);
            panelPos.y = this.Root.layout.height - panelPos.y;
            return panelPos;
        }

        private void EnsureArt()
        {
            if (this.art == null)
            {
                throw new System.InvalidOperationException("CombatHud requires a HudArtCatalog.");
            }

            if (this.session == null)
            {
                return;
            }

            foreach (int uid in this.session.PresentUids)
            {
                if (this.portraits.ContainsKey(uid))
                {
                    continue;
                }

                CharacterSnapshot snapshot = this.session.Snapshot(uid);
                ICharacterTemplate template = this.FindPortraitTemplate(snapshot);
                var tex = this.PortraitTexture(template);
                if (tex != null)
                {
                    this.portraits[uid] = tex;
                }
            }
        }

        public void NotifyUiClicked()
        {
            this.uiClickFrame = Time.frameCount;
            this.UiClicked?.Invoke();
        }

        public void Submit(CombatCommand command)
        {
            this.session?.Submit(command);
        }

        public Texture2D PortraitFor(int uid)
        {
            return this.portraits.TryGetValue(uid, out Texture2D portrait) ? portrait : null;
        }

        public Sprite AbilitySprite(string templateId)
        {
            return this.AbilitySprite(this.AbilityTemplate(templateId));
        }

        public IAbilityTemplate AbilityTemplate(string templateId)
        {
            if (string.IsNullOrEmpty(templateId) || this.encounterCatalog == null)
            {
                return null;
            }

            return CatalogFind.Ability(this.encounterCatalog, templateId);
        }

        public ICharacterTemplate ActionBarCharacter()
        {
            if (this.session == null || this.session.Selected <= 0 || this.session.Party == null)
            {
                return this.partyBuildView != null ? this.partyBuildView.SelectedPartyMember : null;
            }

            CharacterSnapshot selected = this.session.Snapshot(this.session.Selected);
            if (selected == null)
            {
                return null;
            }

            IReadOnlyList<ICharacterTemplate> members = this.session.Party.PartyMembers;
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i] != null && members[i].Id == selected.TemplateId)
                {
                    return members[i];
                }
            }

            return null;
        }

        public string TooltipFor(HudIconPayload payload)
        {
            if (payload == null)
            {
                return "";
            }

            if (this.wantsRewards && this.shownRewardCatalog != null)
            {
                if ((payload.Kind == HudIconKind.Equipment || payload.Kind == HudIconKind.Consumable) && payload.Item != null)
                {
                    return LoadoutInspector.DescribeItem(payload.Item, null);
                }

                if (payload.Kind == HudIconKind.Passive && payload.Item != null)
                {
                    return LoadoutInspector.DescribePassiveOrb(payload.Item);
                }
            }

            if (payload.Kind == HudIconKind.Ability && payload.Ability != null && this.session != null && !this.IsOutOfCombatSetup())
            {
                int legalIndex = this.LegalActionIndex(payload);
                if (legalIndex >= 0)
                {
                    return this.session.DescribeAbility(legalIndex);
                }

                return LoadoutInspector.DescribeAbility(payload.Ability);
            }

            if (payload.Kind == HudIconKind.Ability && this.session != null && !this.IsOutOfCombatSetup() && int.TryParse(payload.SourceId, out int index))
            {
                return this.session.DescribeAbility(index);
            }

            if (this.session != null && !this.IsOutOfCombatSetup() && payload.Kind == HudIconKind.Consumable && payload.Item != null)
            {
                return LoadoutInspector.DescribeItem(payload.Item, null);
            }

            if (this.IsOutOfCombatSetup() && this.partyCatalog != null && this.partyLoadout != null)
            {
                if (payload.Kind == HudIconKind.Ability && payload.Ability != null)
                {
                    return LoadoutInspector.DescribeAbility(payload.Ability);
                }

                if ((payload.Kind == HudIconKind.Equipment || payload.Kind == HudIconKind.Consumable) && payload.Item != null)
                {
                    return LoadoutInspector.DescribeItem(payload.Item, null);
                }
            }

            return payload.Caption ?? "";
        }

        public void PerformDefault(HudIconPayload payload)
        {
            this.NotifyUiClicked();
            if (payload != null && payload.Location == "action-bar" && this.IsOutOfCombatSetup())
            {
                this.ShowAbilityInspect(payload);
                return;
            }

            if (payload != null && payload.Kind == HudIconKind.Ability && this.session != null && !this.IsOutOfCombatSetup())
            {
                int index = this.LegalActionIndex(payload);
                if (index >= 0)
                {
                    int slotIndex = payload.Location == "action-bar" ? payload.SlotIndex : -1;
                    this.session.Submit(CombatCommand.ChooseAbility(index, slotIndex));
                }

                return;
            }

            if (payload != null && payload.Kind == HudIconKind.Consumable && this.session != null && !this.IsOutOfCombatSetup())
            {
                this.session.Submit(CombatCommand.UseItem(this.session.Selected, payload.Item, payload.SlotIndex));
            }
        }

        private void ShowAbilityInspect(HudIconPayload payload)
        {
            if (this.inspectName != null)
            {
                this.inspectName.text = payload.Caption ?? payload.Ability?.Name ?? "Ability";
            }

            if (this.inspectBody != null)
            {
                this.inspectBody.text = this.TooltipFor(payload);
            }

            VisualElement inspect = this.Root != null ? this.Root.Q("inspect") : null;
            if (inspect != null)
            {
                inspect.style.display = DisplayStyle.Flex;
            }
        }

        public IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload)
        {
            var actions = new List<HudMenuAction>();
            if (payload != null && payload.Location == "action-bar" && !this.wantsRewards)
            {
                if (this.IsOutOfCombatSetup())
                {
                    actions.Add(new HudMenuAction("Inspect", () => this.PerformDefault(payload)));
                }
                else if (payload.Kind == HudIconKind.Ability || payload.Kind == HudIconKind.Consumable)
                {
                    actions.Add(new HudMenuAction("Use", () => this.PerformDefault(payload)));
                }

                if (!this.wantsOutset)
                {
                    actions.Add(new HudMenuAction("Clear", () => this.ClearActionBarShortcut(payload)));
                }
            }

            return actions;
        }

        public bool CanDrop(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || target == null || target.Kind != "action-bar")
            {
                return false;
            }

            if (this.wantsOutset)
            {
                return false;
            }

            if (!ActionButtonControls.CanDrop(payload, target))
            {
                return false;
            }

            if (payload.Location == "action-bar")
            {
                return true;
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                return true;
            }

            PartyModel inventoryParty = this.partyLoadout ?? (this.session != null ? this.session.Party : null);
            return payload.Kind == HudIconKind.Consumable
                && payload.Item != null
                && inventoryParty != null
                && payload.Item.IsConsumable
                && inventoryParty.AvailableCount(payload.Item) > 0;
        }

        public void ApplyDrop(HudIconPayload payload, HudDropTarget target)
        {
            if (!this.CanDrop(payload, target))
            {
                return;
            }

            PartyModel actionBarParty = this.partyLoadout ?? (this.session != null ? this.session.Party : null);
            if (actionBarParty == null)
            {
                return;
            }

            ICharacterTemplate partyMember = this.ResolveActionBarCharacter(target.PartyMember ?? payload.PartyMember);
            CompatibilityResult result;
            if (payload.Location == "action-bar")
            {
                result = actionBarParty.TryMoveActionBarShortcut(partyMember, payload.SlotIndex, target.SlotIndex);
            }
            else if (payload.Kind == HudIconKind.Consumable)
            {
                result = actionBarParty.TryPlaceActionBarItem(partyMember, payload.Item, target.SlotIndex);
            }
            else if (payload.Kind == HudIconKind.Ability)
            {
                result = actionBarParty.TryPlaceActionBarAbility(partyMember, payload.Ability, target.SlotIndex);
            }
            else
            {
                return;
            }

            this.ReportActionBarResult(result);
            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
            this.chrome?.InvalidateActionBar();
        }

        public Sprite GhostSprite(HudIconPayload payload)
        {
            return payload != null ? payload.Sprite : null;
        }

        public string GhostLabel(HudIconPayload payload)
        {
            return payload != null ? payload.Caption : "";
        }

        public Sprite ItemSprite(IItemTemplate item)
        {
            if (item is IItemPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && item != null ? this.art.ItemIcon(item.Id) : null;
        }

        private Sprite AbilitySprite(IAbilityTemplate ability)
        {
            if (ability is IAbilityPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && ability != null ? this.art.AbilityIcon(ability.Id) : null;
        }

        private string ActionBarSlotKey(IReadOnlyList<ActionBarShortcut> slots)
        {
            if (slots == null || slots.Count == 0)
            {
                return "";
            }

            var key = new System.Text.StringBuilder();
            for (int i = 0; i < slots.Count; i++)
            {
                if (i > 0)
                {
                    key.Append('|');
                }

                ActionBarShortcut slot = slots[i];
                if (slot == null || slot.IsEmpty)
                {
                    key.Append('-');
                }
                else if (slot.Ability != null)
                {
                    key.Append(slot.Ability.Id);
                }
                else if (slot.Consumable != null)
                {
                    key.Append(slot.Consumable.Id);
                }
            }

            return key.ToString();
        }

        private void ClearActionBarShortcut(HudIconPayload payload)
        {
            if (this.wantsOutset)
            {
                return;
            }

            PartyModel actionBarParty = this.partyLoadout ?? (this.session != null ? this.session.Party : null);
            if (actionBarParty == null || payload == null)
            {
                return;
            }

            ICharacterTemplate partyMember = this.ResolveActionBarCharacter(payload.PartyMember);
            this.ReportActionBarResult(actionBarParty.TryClearActionBarSlot(partyMember, payload.SlotIndex));
            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
            this.chrome?.InvalidateActionBar();
        }

        private ICharacterTemplate ResolveActionBarCharacter(ICharacterTemplate partyMember)
        {
            if (partyMember != null)
            {
                return partyMember;
            }

            ICharacterTemplate combatCharacter = this.ActionBarCharacter();
            if (combatCharacter != null)
            {
                return combatCharacter;
            }

            return this.partyBuildView != null ? this.partyBuildView.SelectedPartyMember : null;
        }

        private void ReportActionBarResult(CompatibilityResult result)
        {
            if (result.IsCompatible || this.session == null)
            {
                return;
            }

            this.session.Flash(result.Reason);
        }

        private int LegalActionIndex(HudIconPayload payload)
        {
            if (this.session == null || payload == null || payload.Ability == null)
            {
                return -1;
            }

            IReadOnlyList<CombatLegalAction> legalActions = this.session.LegalActions();
            for (int i = 0; i < legalActions.Count; i++)
            {
                if (legalActions[i] != null && legalActions[i].TemplateId == payload.Ability.Id)
                {
                    return i;
                }
            }

            return -1;
        }

        private Ability FindCurrentAbility(EvaluatedLoadout build, IAbilityTemplate shortcut)
        {
            if (build == null || shortcut == null)
            {
                return null;
            }

            for (int i = 0; i < build.Abilities.Count; i++)
            {
                Ability ability = build.Abilities[i].Runtime;
                if (ability == null)
                {
                    continue;
                }

                if (TemplateIdentity<IAbilityTemplate>.Same(ability.Template, shortcut)
                    || string.Equals(ability.TemplateId, shortcut.Id, System.StringComparison.Ordinal))
                {
                    return ability;
                }
            }

            return null;
        }

        private Sprite PassiveOrbSprite(IItemTemplate passiveOrb)
        {
            if (passiveOrb is IItemPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && passiveOrb != null ? this.art.PassiveIcon(passiveOrb.Id) : null;
        }

        private ICharacterTemplate FindPortraitTemplate(CharacterSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return null;
            }

            if (this.encounterCatalog != null)
            {
                ICharacterTemplate catalogTemplate = CatalogFind.Character(this.encounterCatalog, snapshot.TemplateId);
                if (catalogTemplate != null)
                {
                    return catalogTemplate;
                }
            }

            if (this.session == null || this.session.Party == null)
            {
                return null;
            }

            IReadOnlyList<ICharacterTemplate> partyMembers = this.session.Party.PartyMembers;
            for (int i = 0; i < partyMembers.Count; i++)
            {
                ICharacterTemplate partyMember = partyMembers[i];
                if (partyMember != null && partyMember.Id == snapshot.TemplateId)
                {
                    return partyMember;
                }
            }

            return null;
        }

        private Texture2D PortraitTexture(ICharacterTemplate character)
        {
            return CharacterPortraits.Resolve(character, this.art);
        }
    }
}
