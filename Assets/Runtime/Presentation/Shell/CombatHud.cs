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
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Shell
{
    public class CombatHud : MonoBehaviour, IHudIconSurface
    {
        [Header("Dependencies")]
        [SerializeField] private Camera cam;
        [SerializeField] private PanelSettings panelSettings;
        [SerializeField] private VisualTreeAsset hudAsset;
        [SerializeField] private HudArtCatalog art;
        [SerializeField] private PanelRenderer panelRenderer;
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
            this.chrome = combatSession != null ? new CombatHudChrome(this) : null;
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

        private int uiVersion = -1;
        internal VisualElement PartyStrip => this.party;
        private VisualElement party;
        internal VisualElement Initiative => this.initiative;
        private VisualElement initiative;
        internal VisualElement Abilities => this.abilities;
        private VisualElement abilities;
        internal VisualElement Plates => this.plates;
        private VisualElement plates;
        internal VisualElement CharacterAp => this.characterAp;
        private VisualElement characterAp;
        internal VisualElement Tooltip => this.tooltip;
        private VisualElement tooltip;
        internal VisualElement Result => this.result;
        private VisualElement result;
        internal VisualElement LogLines => this.logLines;
        private VisualElement logLines;
        internal VisualElement FlashToast => this.flashToast;
        private VisualElement flashToast;
        internal VisualElement Inspect => this.inspect;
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
        internal HudInteractionHost IconHost => this.iconHost;
        private HudInteractionHost iconHost;
        private Reward shownReward;
        private Summary shownSummary;
        private GameCatalog shownRewardCatalog;
        internal Label FlashTextLabel => this.flashText;
        private Label flashText;
        internal Label CharacterName => this.characterName;
        private Label characterName;
        internal Label CharacterApText => this.characterApText;
        private Label characterApText;
        internal Label CharacterInitial => this.characterInitial;
        private Label characterInitial;
        internal Label TooltipBody => this.tooltipBody;
        private Label tooltipBody;
        internal Label ResultTitle => this.resultTitle;
        private Label resultTitle;
        internal Label ResultBody => this.resultBody;
        private Label resultBody;
        internal Label InspectName => this.inspectName;
        private Label inspectName;
        internal Label InspectBody => this.inspectBody;
        private Label inspectBody;
        private Label logCaret;
        internal VisualElement CharacterPortraitIcon => this.characterPortraitIcon;
        private VisualElement characterPortraitIcon;
        private Button endTurn;
        private Button playAgain;
        private Button chooseEncounter;
        private Button logToggle;
        private VisualElement encounterPicks;
        private Button encounterBack;
        internal GameCatalog EncounterCatalog => this.encounterCatalog;
        private GameCatalog encounterCatalog;
        private Button orbStartCombat;
        private Button orbBack;
        private Button titleStart;
        private Button titleContinue;
        private Button townRecruit;
        private Button townPrepare;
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
        private Button prepareTitle;
        private Button buildClose;
        private Button buildTitle;
        private Button buildOrbs;
        private Button buildEncounters;
        private Button buildStartCombat;
        internal Button CollectRewards => this.collectRewards;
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
        internal bool WantsParty => this.wantsParty;
        private bool wantsParty;
        private bool wantsPause;
        internal bool WantsRewards => this.wantsRewards;
        private bool wantsRewards;
        private bool continueEnabled;
        private GameCatalog partyCatalog;
        private PartyModel partyLoadout;
        private GameSession partyGame;
        private string rewardsText;
        private GameCatalog workshopCatalog;
        private PartyOrbLoadout workshopLoadout;
        private System.Action orbWorkshopStarted;
        private System.Action orbWorkshopCancelled;
        public System.Action ChooseEncounterRequested;
        public System.Action ReplayRequested;
        public System.Action StartRequested;
        public System.Action ContinueRequested;
        public System.Action TownPrepareRequested;
        public System.Action TownRecruitRequested;
        public System.Action TownTitleRequested;
        public System.Action RecruitTownRequested;
        public System.Action<ICharacterTemplate> RecruitRequested;
        public System.Action SummaryTownRequested;
        public System.Action OutsetTitleRequested;
        public System.Action CampsiteContinueRequested;
        public System.Action CampsiteTitleRequested;
        public System.Action<int> DoorChosen;
        public System.Action PartyTitleRequested;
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
        internal CombatSession Session => this.session;
        internal Dictionary<int, CharacterView> Views => this.views;
        internal Dictionary<int, VisualElement> PlateByUid => this.plateByUid;
        private readonly Dictionary<int, VisualElement> plateByUid = new Dictionary<int, VisualElement>();
        private readonly Dictionary<int, Texture2D> portraits = new Dictionary<int, Texture2D>();
        internal List<Button> AbilityButtons => this.abilityButtons;
        private readonly List<Button> abilityButtons = new List<Button>();
        internal int HoverAbility { get => this.hoverAbility; set => this.hoverAbility = value; }
        private int hoverAbility = -1;
        private CombatSession boundSession;
        internal int BuiltPartyMemberCount { get => this.builtPartyMemberCount; set => this.builtPartyMemberCount = value; }
        private int builtPartyMemberCount = -1;
        internal int BuiltAbilityUid { get => this.builtAbilityUid; set => this.builtAbilityUid = value; }
        private int builtAbilityUid = -1;
        internal int BuiltAbilityCount { get => this.builtAbilityCount; set => this.builtAbilityCount = value; }
        private int builtAbilityCount = -1;
        internal int BuiltActionBarItemCount { get => this.builtActionBarItemCount; set => this.builtActionBarItemCount = value; }
        private int builtActionBarItemCount = -1;
        private ICharacterTemplate builtPreparePartyMember;
        private int builtPrepareAbilityCount = -1;
        private int builtPrepareItemCount = -1;
        private string builtPrepareAbilityKey = "";
        internal string LastLog { get => this.lastLog; set => this.lastLog = value; }
        private string lastLog = "";
        internal string LastTimeline { get => this.lastTimeline; set => this.lastTimeline = value; }
        private string lastTimeline = "";
        internal string LastSide { get => this.lastSide; set => this.lastSide = value; }
        private string lastSide = "";
        internal int LastRound { get => this.lastRound; set => this.lastRound = value; }
        private int lastRound = -1;
        internal int LastSelected { get => this.lastSelected; set => this.lastSelected = value; }
        private int lastSelected;
        internal string TurnToast { get => this.turnToast; set => this.turnToast = value; }
        private string turnToast = "";
        internal float TurnToastUntil { get => this.turnToastUntil; set => this.turnToastUntil = value; }
        private float turnToastUntil;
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
                this.ShowPause();
            }

            if (this.wantsRewards)
            {
                this.ShowRewards(this.rewardsText, this.shownReward, this.shownRewardCatalog);
            }

            this.builtPartyMemberCount = -1;
            this.builtAbilityUid = -1;
            this.lastLog = "";
            this.lastTimeline = "";
            this.plateByUid.Clear();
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
            this.campsiteContinue = this.Root.Q<Button>("campsite-continue");
            this.campsiteTitle = this.Root.Q<Button>("campsite-title");
            this.campsiteName = this.Root.Q<Label>("campsite-name");
            this.campsiteRest = this.Root.Q<Label>("campsite-rest");
            this.campsiteQuest = this.Root.Q<Label>("campsite-quest");
            this.hudParty = this.Root.Q<Button>("hud-party");
            this.prepareStartCombat = this.Root.Q<Button>("prepare-start-combat");
            this.prepareTitle = this.Root.Q<Button>("prepare-title");
            this.buildClose = this.Root.Q<Button>("build-close");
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
            this.BindEncounterPick(this.townTitle, this.OnTownTitle);
            this.BindEncounterPick(this.recruitTown, this.OnRecruitTown);
            this.BindEncounterPick(this.summaryTown, this.OnSummaryTown);
            this.BindDoor(this.outsetDoor0, this.OnOutsetDoor0Clicked);
            this.BindDoor(this.outsetDoor1, this.OnOutsetDoor1Clicked);
            this.BindEncounterPick(this.outsetTitle, this.OnOutsetTitle);
            this.BindEncounterPick(this.campsiteContinue, this.OnCampsiteContinue);
            this.BindEncounterPick(this.campsiteTitle, this.OnCampsiteTitle);
            this.BindEncounterPick(this.hudParty, this.OnHudParty);
            this.BindEncounterPick(this.prepareStartCombat, this.OnBuildStartCombat);
            this.BindEncounterPick(this.prepareTitle, this.OnBuildTitle);
            this.BindEncounterPick(this.buildClose, this.OnPartyClose);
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

        public void ShowOrbWorkshop(GameCatalog catalog, PartyOrbLoadout loadout, System.Action onStarted, System.Action onCancelled)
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
            this.ShowShellRoot();
            this.SetVisible(this.townScreen, true);
            this.SetCombatChromeVisible(false);
            this.SetPartyToggleVisible(false);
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
            this.SetVisible(this.outsetScreen, true);
            this.SetVisible(this.campsiteScreen, false);
            this.SetCombatChromeVisible(false);
            this.SetPartyToggleVisible(false);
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
            this.shownCampsiteName = campsiteName ?? string.Empty;
            this.shownCampsiteRest = restBody ?? string.Empty;
            this.shownQuest = quest;
            this.wantsCampsite = true;
            this.wantsOutset = false;
            this.ShowShellRoot();
            this.SetVisible(this.campsiteScreen, true);
            this.SetVisible(this.outsetScreen, false);
            this.SetCombatChromeVisible(false);
            this.SetPartyToggleVisible(false);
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
            this.SetQuestTrackerVisible(this.prepareQuest, this.wantsOutfit);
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
            this.ShowShellRoot();
            this.SetVisible(this.prepareScreen, true);
            this.SetVisible(this.partyBuild, openParty);
            this.SetPrepareChromeVisible();
            if (openParty)
            {
                this.partyBuildView?.SetCombatEncounterActive(false);
                this.partyBuildView?.Show(catalog, loadout, game);
            }
            else
            {
                this.iconHost?.BeginSurface(this);
            }

            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
            if (this.prepareStartCombat != null)
            {
                this.prepareStartCombat.text = this.wantsOutfit ? "Continue" : "Embark";
            }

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
            }

            this.ApplyAdventureQuestProgress();
        }

        public void SetRunParty(GameCatalog catalog, PartyModel loadout)
        {
            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
            this.partyGame = null;
        }

        public bool IsPartyOpen => this.wantsParty;

        private bool IsCombatEncounterActive => this.session != null && this.session.isReady;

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

            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
            this.wantsParty = true;
            this.ShowShellRoot();
            this.SetVisible(this.partyBuild, true);
            if (this.wantsPrepare)
            {
                this.SetPrepareChromeVisible();
            }

            this.partyBuildView?.SetCombatEncounterActive(this.IsCombatEncounterActive);
            this.partyBuildView?.Show(catalog, loadout, this.wantsPrepare || this.wantsOutfit ? this.partyGame : null);
            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
            this.RefreshPartyToggle();
        }

        public void HidePartyBuild()
        {
            this.wantsParty = false;
            this.SetVisible(this.partyBuild, false);
            this.RefreshPartyToggle();
        }

        public void ClosePartyBuild()
        {
            this.HidePartyBuild();
            if (this.wantsPrepare)
            {
                this.iconHost?.BeginSurface(this);
                this.builtPreparePartyMember = null;
                this.RefreshPrepareActionBar();
                return;
            }

            this.builtAbilityUid = -1;
            this.builtAbilityCount = -1;
        }

        public void ShowPause()
        {
            this.wantsPause = true;
            this.ShowShellRoot();
            if (this.pauseOverlay != null)
            {
                this.pauseOverlay.AddToClassList("visible");
            }
        }

        public void HidePause()
        {
            this.wantsPause = false;
            if (this.pauseOverlay != null)
            {
                this.pauseOverlay.RemoveFromClassList("visible");
            }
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
            this.ShowPrepare(this.partyCatalog, this.partyLoadout, this.partyGame, true);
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
        }

        private void SetPrepareChromeVisible()
        {
            if (this.Root == null)
            {
                return;
            }

            this.SetDisplay(this.Root.Q("top-row"), DisplayStyle.None);
            this.SetDisplay(this.party, DisplayStyle.None);
            this.SetDisplay(this.Root.Q("action-bar"), DisplayStyle.Flex);
            this.SetDisplay(this.combatLog, DisplayStyle.None);
            this.SetDisplay(this.Root.Q("context-panel"), DisplayStyle.None);
            this.RefreshPartyToggle();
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
            bool inRun = this.wantsPrepare || (this.session != null && this.session.isReady && !this.session.isOver);
            bool blocked = this.wantsTitle || this.wantsTown || this.wantsRecruit || this.wantsSummary || this.wantsOutset || this.wantsCampsite || this.wantsPause || this.wantsRewards;
            this.SetPartyToggleVisible(inRun && !blocked);
            if (this.hudParty != null)
            {
                this.hudParty.text = this.wantsParty ? "Close Party" : "Party";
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
            this.Refresh();
        }

        private void LateUpdate()
        {
            this.chrome?.UpdatePlates();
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
                this.hoverAbility = -1;
                return;
            }

            if (this.wantsTown)
            {
                this.ShowShellRoot();
                this.SetVisible(this.townScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                this.hoverAbility = -1;
                return;
            }

            if (this.wantsRecruit)
            {
                this.ShowShellRoot();
                this.SetVisible(this.recruitScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                this.hoverAbility = -1;
                return;
            }

            if (this.wantsSummary)
            {
                this.ShowShellRoot();
                this.SetVisible(this.summaryScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                this.hoverAbility = -1;
                return;
            }

            if (this.wantsOutset)
            {
                this.ShowShellRoot();
                this.SetVisible(this.outsetScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                this.hoverAbility = -1;
                return;
            }

            if (this.wantsCampsite)
            {
                this.ShowShellRoot();
                this.SetVisible(this.campsiteScreen, true);
                this.SetCombatChromeVisible(false);
                this.SetPartyToggleVisible(false);
                this.hoverAbility = -1;
                return;
            }

            if (this.session == null || !this.session.isReady)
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
                    this.RefreshPrepareActionBar();
                    this.SetVisible(this.partyBuild, this.wantsParty);
                }
                else
                {
                    this.SetCombatChromeVisible(!shell);
                    this.SetPartyToggleVisible(false);
                }

                this.hoverAbility = -1;
                return;
            }

            if (this.wantsPause)
            {
                this.ShowPause();
            }

            this.SetCombatChromeVisible(true);
            this.ApplyAdventureQuestProgress();
            this.SetVisible(this.partyBuild, this.wantsParty);
            this.RefreshPartyToggle();
            if (this.endTurn != null)
            {
                this.endTurn.style.display = DisplayStyle.Flex;
            }

            this.Root.style.display = DisplayStyle.Flex;
            this.EnsureArt();
            if (this.boundSession != this.session)
            {
                this.boundSession = this.session;
                this.hoverAbility = -1;
                this.lastSide = "";
                this.lastRound = -1;
            }

            this.chrome.Refresh();
        }

        private void RefreshPrepareActionBar()
        {
            if (!this.wantsPrepare || this.partyCatalog == null || this.partyLoadout == null || this.abilities == null)
            {
                return;
            }

            var bar = this.Root.Q("action-bar");
            if (bar != null)
            {
                bar.style.display = DisplayStyle.Flex;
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
            IReadOnlyList<IAbilityTemplate> abilityShortcuts = this.partyLoadout.ActionBarAbilities(partyMember);
            int abilityCount = abilityShortcuts.Count;
            int itemCount = this.partyLoadout.ActionBarItems.Count;
            string abilityKey = this.AbilityShortcutKey(abilityShortcuts);
            bool rebuild = !TemplateIdentity<ICharacterTemplate>.Same(this.builtPreparePartyMember, partyMember)
                || this.builtPrepareAbilityCount != abilityCount
                || this.builtPrepareItemCount != itemCount
                || this.builtPrepareAbilityKey != abilityKey;
            this.iconHost?.RegisterDropTarget(this.abilities, new HudDropTarget("action-bar", false, partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.ActionBarKinds));
            this.iconHost?.RegisterDropTarget(bar, new HudDropTarget("action-bar", false, partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.ActionBarKinds));
            if (!rebuild)
            {
                return;
            }

            this.builtPreparePartyMember = partyMember;
            this.builtPrepareAbilityCount = abilityCount;
            this.builtPrepareItemCount = itemCount;
            this.builtPrepareAbilityKey = abilityKey;
            this.builtAbilityUid = -1;
            this.builtAbilityCount = -1;
            if (this.characterName != null)
            {
                this.characterName.text = build.DisplayName;
            }

            if (this.characterApText != null)
            {
                int maxAp = new CombatRules().maxAp;
                this.characterApText.text = maxAp + " / " + maxAp + " AP";
            }

            if (this.characterPortraitIcon != null)
            {
                var portrait = this.PortraitTexture(partyMember);
                this.characterPortraitIcon.style.backgroundImage = portrait != null ? new StyleBackground(portrait) : StyleKeyword.None;
            }

            if (!this.wantsParty)
            {
                this.iconHost?.BeginSurface(this);
            }

            this.abilities.Clear();
            this.abilityButtons.Clear();
            for (int i = 0; i < abilityCount; i++)
            {
                IAbilityTemplate shortcut = abilityShortcuts[i];
                Ability ability = this.FindCurrentAbility(build, shortcut);
                if (ability == null)
                {
                    continue;
                }

                var sprite = this.AbilitySprite(ability.Template);
                var tile = new HudIconTile(ability.Name, sprite, 0, false, false, true);
                this.abilities.Add(tile);
                var payload = new HudIconPayload(HudIconKind.Ability, "action-bar", false, sprite, ability.Name, null, ability.Template, null, partyMember, i.ToString());
                this.iconHost?.BindIcon(tile, payload, true);
                this.iconHost?.RegisterDropTarget(tile, new HudDropTarget("action-bar", false, partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.ActionBarKinds));
            }

            foreach (IItemTemplate item in this.partyLoadout.ActionBarItems)
            {
                if (item == null)
                {
                    continue;
                }

                var sprite = this.ItemSprite(item);
                int count = this.partyLoadout.EquipmentCount(item);
                var tile = new HudIconTile(item.Name, sprite, count, false, false, true);
                this.abilities.Add(tile);
                var payload = new HudIconPayload(HudIconKind.Consumable, "action-bar", false, sprite, item.Name, item, null, null, partyMember);
                this.iconHost?.BindIcon(tile, payload, true);
                this.iconHost?.RegisterDropTarget(tile, new HudDropTarget("action-bar", false, partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.ActionBarKinds));
            }

            for (int empty = itemCount; empty < PartyModel.MaxActionBarItems; empty++)
            {
                var tile = new HudIconTile("Item", null, 0, false, true, true);
                this.abilities.Add(tile);
                this.iconHost?.RegisterDropTarget(tile, new HudDropTarget("action-bar", true, partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.ActionBarKinds));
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

        internal Vector2 ScreenToHud(Vector2 screenBottomLeft)
        {
            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(this.Root.panel, screenBottomLeft);
            panelPos.y = this.Root.layout.height - panelPos.y;
            return panelPos;
        }

        internal static void FillAp(VisualElement row, int ap, int maxAp, int spend)
        {
            if (row == null)
            {
                return;
            }

            if (row.childCount != maxAp)
            {
                row.Clear();
                for (int i = 0; i < maxAp; i++)
                {
                    var pip = new VisualElement();
                    pip.AddToClassList("ap-pip");
                    row.Add(pip);
                }
            }

            int keep = Mathf.Max(0, ap - Mathf.Max(0, spend));
            for (int i = 0; i < row.childCount; i++)
            {
                row[i].EnableInClassList("filled", i < keep);
                row[i].EnableInClassList("spend", i >= keep && i < ap);
            }
        }

        private static void SetHpBar(VisualElement fill, VisualElement preview, Tactics.Runtime.Domain.Characters.Character c, int damage, int heal, float maxWidth)
        {
            SetHpBar(fill, preview, c.Health, c.MaxHealth, damage, heal, maxWidth);
        }

        internal static void SetHpBar(VisualElement fill, VisualElement preview, CharacterSnapshot snapshot, int damage, int heal, float maxWidth)
        {
            SetHpBar(fill, preview, snapshot.Health, snapshot.MaxHealth, damage, heal, maxWidth);
        }

        private static void SetHpBar(VisualElement fill, VisualElement preview, int hp, int maxHealth, int damage, int heal, float maxWidth)
        {
            if (fill == null || maxHealth <= 0)
            {
                return;
            }

            float current = Mathf.Clamp01((float)hp / maxHealth);
            float shown = current;
            float previewAmt = current;
            if (preview != null)
            {
                preview.EnableInClassList("damage", damage > 0);
                preview.EnableInClassList("heal", heal > 0 && damage <= 0);
                if (damage > 0)
                {
                    shown = Mathf.Clamp01((float)Mathf.Max(0, hp - damage) / maxHealth);
                    previewAmt = current;
                }
                else if (heal > 0)
                {
                    shown = current;
                    previewAmt = Mathf.Clamp01((float)Mathf.Min(maxHealth, hp + heal) / maxHealth);
                }
                else
                {
                    previewAmt = 0f;
                }

                SetFill(preview, previewAmt, maxWidth);
            }

            SetFill(fill, shown, maxWidth > 0f ? Mathf.Max(0f, maxWidth - 2f) : 0f);
        }

        private static void SetFill(VisualElement fill, float t, float maxWidth = 0f)
        {
            if (fill == null)
            {
                return;
            }

            t = Mathf.Clamp01(t);
            if (maxWidth > 0f)
            {
                fill.style.width = maxWidth * t;
            }
            else
            {
                fill.style.width = Length.Percent(t * 100f);
            }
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

        internal void SetAbilityIcon(VisualElement icon, string templateId)
        {
            if (icon == null)
            {
                return;
            }

            IAbilityTemplate template = !string.IsNullOrEmpty(templateId) && this.encounterCatalog != null
                ? CatalogFind.Ability(this.encounterCatalog, templateId)
                : null;
            var sprite = template != null ? this.AbilitySprite(template) : null;
            if (sprite != null)
            {
                icon.style.backgroundImage = new StyleBackground(sprite);
            }
            else
            {
                icon.style.backgroundImage = StyleKeyword.None;
            }
        }

        private static string Initial(string name)
        {
            return string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
        }

        internal static string StripSizeTags(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return "";
            }

            return s.Replace("<size=12>", "").Replace("<size=13>", "").Replace("</size>", "");
        }

        internal VisualElement MakePortraitFrame(string frameName, string iconName, string initialName, bool large)
        {
            var frame = new VisualElement { name = frameName };
            frame.AddToClassList("portrait-frame");
            if (large)
            {
                frame.AddToClassList("portrait-lg");
            }

            var icon = new VisualElement { name = iconName };
            icon.AddToClassList("portrait-icon");
            icon.pickingMode = PickingMode.Ignore;
            var initial = new Label { name = initialName };
            initial.AddToClassList("portrait-initial");
            initial.pickingMode = PickingMode.Ignore;
            frame.Add(icon);
            frame.Add(initial);
            return frame;
        }

        internal VisualElement MakeHpRow(string fillName, string previewName, string textName)
        {
            var hpRow = new VisualElement();
            hpRow.AddToClassList("hp-row");
            var track = new VisualElement();
            track.AddToClassList("hp-track");
            var preview = new VisualElement { name = previewName };
            preview.AddToClassList("hp-preview");
            var fill = new VisualElement { name = fillName };
            fill.AddToClassList("hp-fill");
            track.Add(preview);
            track.Add(fill);
            var hp = new Label { name = textName };
            hp.AddToClassList("hp-text");
            hpRow.Add(track);
            hpRow.Add(hp);
            return hpRow;
        }

        internal void ApplyPortrait(VisualElement icon, Label initial, CharacterSnapshot snapshot)
        {
            this.ApplyPortrait(icon, initial, snapshot.Uid, snapshot.DisplayName, snapshot.Color);
        }

        internal void ApplyPortrait(VisualElement icon, Label initial, int uid, string displayName, ColorRgba color)
        {
            if (icon == null)
            {
                return;
            }

            if (this.portraits.TryGetValue(uid, out var tex) && tex != null)
            {
                icon.style.backgroundImage = tex;
                icon.style.backgroundColor = Color.clear;
                icon.style.unityBackgroundImageTintColor = Color.white;
                if (initial != null)
                {
                    initial.style.display = DisplayStyle.None;
                }
            }
            else
            {
                icon.style.backgroundImage = StyleKeyword.None;
                icon.style.backgroundColor = ColorUtil.ToUnity(color);
                if (initial != null)
                {
                    initial.style.display = DisplayStyle.Flex;
                    initial.text = Initial(displayName);
                }
            }
        }

        internal void NotifyUiClicked()
        {
            this.uiClickFrame = Time.frameCount;
            this.UiClicked?.Invoke();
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

            if (payload.Kind == HudIconKind.Ability && this.session != null && int.TryParse(payload.SourceId, out int index))
            {
                return this.session.DescribeAbility(index);
            }

            if (this.wantsPrepare && this.partyCatalog != null && this.partyLoadout != null)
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
            if (payload != null && payload.Kind == HudIconKind.Ability && this.session != null && int.TryParse(payload.SourceId, out int index))
            {
                this.session.Submit(CombatCommand.ChooseAbility(index));
            }

            if (payload != null && payload.Kind == HudIconKind.Ability && this.wantsPrepare)
            {
                this.ShowAbilityInspect(payload);
                return;
            }

            if (payload != null && payload.Kind == HudIconKind.Consumable && this.wantsPrepare && this.partyLoadout != null)
            {
                return;
            }

            if (payload != null && payload.Kind == HudIconKind.Consumable && this.session != null && !this.wantsPrepare)
            {
                this.session.Submit(CombatCommand.UseItem(this.session.Selected, payload.Item));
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
        }

        public IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload)
        {
            var actions = new List<HudMenuAction>();
            if (payload != null && payload.Kind == HudIconKind.Ability && !this.wantsRewards)
            {
                if (this.wantsPrepare)
                {
                    actions.Add(new HudMenuAction("Inspect", () => this.PerformDefault(payload)));
                }
                else
                {
                    actions.Add(new HudMenuAction("Use", () => this.PerformDefault(payload)));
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

            if (!ActionButtonControls.CanDrop(payload, target))
            {
                return false;
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                return true;
            }

            if (payload.Kind != HudIconKind.Consumable || payload.Item == null || this.partyLoadout == null)
            {
                return false;
            }

            if (this.ContainsActionBarItem(payload.Item))
            {
                return true;
            }

            return this.partyLoadout.AvailableCount(payload.Item) > 0
                && this.partyLoadout.ActionBarItems.Count < PartyModel.MaxActionBarItems;
        }

        private bool ContainsActionBarItem(IItemTemplate item)
        {
            IReadOnlyList<IItemTemplate> actionBarItems = this.partyLoadout.ActionBarItems;
            for (int i = 0; i < actionBarItems.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(actionBarItems[i], item))
                {
                    return true;
                }
            }

            return false;
        }

        public void ApplyDrop(HudIconPayload payload, HudDropTarget target)
        {
            if (!this.CanDrop(payload, target))
            {
                return;
            }

            if (payload.Kind == HudIconKind.Consumable && this.partyLoadout != null)
            {
                this.partyLoadout.TryPlaceActionBarItem(payload.Item);
                this.builtPreparePartyMember = null;
                this.RefreshPrepareActionBar();
            }

            PartyModel actionBarParty = this.partyLoadout ?? (this.session != null ? this.session.Party : null);
            if (payload.Kind == HudIconKind.Ability && actionBarParty != null)
            {
                ICharacterTemplate partyMember = target.PartyMember ?? payload.PartyMember;
                if (partyMember == null && this.partyBuildView != null)
                {
                    partyMember = this.partyBuildView.SelectedPartyMember;
                }

                actionBarParty.TryPlaceActionBarAbility(partyMember, payload.Ability);
                this.builtPreparePartyMember = null;
                this.RefreshPrepareActionBar();
            }
        }

        public Sprite GhostSprite(HudIconPayload payload)
        {
            return payload != null ? payload.Sprite : null;
        }

        public string GhostLabel(HudIconPayload payload)
        {
            return payload != null ? payload.Caption : "";
        }

        internal Sprite ItemSprite(IItemTemplate item)
        {
            if (item is IItemPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && item != null ? this.art.ItemIcon(item.Id) : null;
        }

        internal Sprite AbilitySprite(IAbilityTemplate ability)
        {
            if (ability is IAbilityPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && ability != null ? this.art.AbilityIcon(ability.Id) : null;
        }

        private string AbilityShortcutKey(IReadOnlyList<IAbilityTemplate> abilityShortcuts)
        {
            if (abilityShortcuts == null || abilityShortcuts.Count == 0)
            {
                return "";
            }

            var key = new System.Text.StringBuilder();
            for (int i = 0; i < abilityShortcuts.Count; i++)
            {
                if (i > 0)
                {
                    key.Append('|');
                }

                IAbilityTemplate ability = abilityShortcuts[i];
                key.Append(ability != null ? ability.Id : "");
            }

            return key.ToString();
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
