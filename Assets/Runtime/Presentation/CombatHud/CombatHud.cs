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
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Input;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Presentation.Hud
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
        public System.Action UiClicked;
        private int uiClickFrame = -1;

        public bool ConsumedUiClick => this.uiClickFrame == Time.frameCount;

        public Camera Cam => this.cam;

        public void Bind(CombatSession combatSession, TacticsInput tacticsInput)
        {
            this.session = combatSession;
            this.input = tacticsInput;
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
        private VisualElement summaryScreen;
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
        private Button townPrepare;
        private Button townTitle;
        private Button summaryTown;
        private Label summaryTitle;
        private Label summaryBody;
        private Button hudParty;
        private Button prepareStartCombat;
        private Button prepareTitle;
        private Button buildClose;
        private Button buildTitle;
        private Button buildOrbs;
        private Button buildEncounters;
        private Button buildStartCombat;
        private Button collectRewards;
        private Button returnParty;
        private Button pauseResume;
        private Button pauseTitle;
        private Button rewardsInspect;
        private Button rewardsTitle;
        private Label rewardsTitleLabel;
        private Label rewardsBody;
        private VisualElement rewardsIcons;
        private System.Action<IEncounterTemplate> encounterChosen;
        private bool wantsEncounterSelect;
        private bool wantsOrbWorkshop;
        private bool wantsTitle;
        private bool wantsTown;
        private bool wantsSummary;
        private bool wantsPrepare;
        private bool wantsParty;
        private bool wantsPause;
        private bool wantsRewards;
        private bool continueEnabled;
        private GameCatalog partyCatalog;
        private Party partyLoadout;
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
        public System.Action TownTitleRequested;
        public System.Action SummaryTownRequested;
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
        public System.Action RewardsTitleRequested;
        private readonly Dictionary<int, VisualElement> plateByUid = new Dictionary<int, VisualElement>();
        private readonly Dictionary<int, Texture2D> portraits = new Dictionary<int, Texture2D>();
        private readonly List<Button> abilityButtons = new List<Button>();
        private int hoverAbility = -1;
        private CombatSession boundSession;
        private int builtPartyMemberCount = -1;
        private int builtAbilityUid = -1;
        private int builtAbilityCount = -1;
        private int builtActionBarItemCount = -1;
        private ICharacterTemplate builtPreparePartyMember;
        private int builtPrepareAbilityCount = -1;
        private int builtPrepareItemCount = -1;
        private string lastLog = "";
        private string lastTimeline = "";
        private string lastSide = "";
        private int lastRound = -1;
        private int lastSelected;
        private string turnToast = "";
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

            if (this.wantsSummary)
            {
                this.ShowSummary(this.shownSummary, this.partyCatalog);
            }

            if (this.wantsPrepare)
            {
                this.ShowPrepare(this.partyCatalog, this.partyLoadout, this.wantsParty);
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
                this.ShowRewards(this.rewardsText);
            }

            this.builtPartyMemberCount = -1;
            this.builtAbilityUid = -1;
            this.lastLog = "";
            this.lastTimeline = "";
            this.plateByUid.Clear();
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
            this.summaryScreen = this.Root.Q("summary-screen");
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
            this.townPrepare = this.Root.Q<Button>("town-prepare");
            this.townTitle = this.Root.Q<Button>("town-title");
            this.summaryTown = this.Root.Q<Button>("summary-town");
            this.summaryTitle = this.Root.Q<Label>("summary-title");
            this.summaryBody = this.Root.Q<Label>("summary-body");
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
            this.BindEncounterPick(this.townPrepare, this.OnTownPrepare);
            this.BindEncounterPick(this.townTitle, this.OnTownTitle);
            this.BindEncounterPick(this.summaryTown, this.OnSummaryTown);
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
            this.session?.EndTurn();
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

        private void OnTownPrepare()
        {
            this.NotifyUiClicked();
            this.TownPrepareRequested?.Invoke();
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

        public void ShowPrepare(GameCatalog catalog, Party loadout, bool openParty)
        {
            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
            this.wantsPrepare = true;
            this.wantsParty = openParty;
            this.ShowShellRoot();
            this.SetVisible(this.prepareScreen, true);
            this.SetVisible(this.partyBuild, openParty);
            this.SetPrepareChromeVisible();
            if (openParty)
            {
                this.partyBuildView?.Show(catalog, loadout);
            }
            else
            {
                this.iconHost?.BeginSurface(this);
            }

            this.builtPreparePartyMember = null;
            this.RefreshPrepareActionBar();
        }

        public void HidePrepare()
        {
            this.wantsPrepare = false;
            this.SetVisible(this.prepareScreen, false);
        }

        public void SetRunParty(GameCatalog catalog, Party loadout)
        {
            this.partyCatalog = catalog;
            this.partyLoadout = loadout;
        }

        public bool IsPartyOpen => this.wantsParty;

        public void TogglePartyBuild()
        {
            if (this.wantsParty)
            {
                this.ClosePartyBuild();
                return;
            }

            this.ShowParty(this.partyCatalog, this.partyLoadout);
        }

        public void ShowParty(GameCatalog catalog, Party loadout)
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

            this.partyBuildView?.Show(catalog, loadout);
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

            foreach (IPassiveTemplate passive in reward.PassiveOrbs)
            {
                if (passive == null)
                {
                    continue;
                }

                var sprite = this.PassiveSprite(passive);
                var tile = new HudIconTile(passive.Name, sprite, 0, false, false, true);
                tile.AddToClassList("reward-icon-slot");
                this.rewardsIcons.Add(tile);
                this.iconHost?.BindIcon(tile, new HudIconPayload(HudIconKind.Passive, "rewards", true, sprite, passive.Name, null, passive), false);
            }
        }

        public void HideRewards()
        {
            this.wantsRewards = false;
            if (this.rewardsOverlay != null)
            {
                this.rewardsOverlay.RemoveFromClassList("visible");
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
            this.HideSummary();
            this.HidePrepare();
            this.HidePartyBuild();
            this.HideEncounterSelect();
            this.HideOrbWorkshop();
            this.HidePause();
            this.HideRewards();
            this.HideResult();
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
            bool blocked = this.wantsTitle || this.wantsTown || this.wantsSummary || this.wantsPause || this.wantsRewards;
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
            this.UpdatePlates();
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

            if (this.wantsSummary)
            {
                this.ShowShellRoot();
                this.SetVisible(this.summaryScreen, true);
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
                bool prepare = this.prepareScreen != null && this.prepareScreen.ClassListContains("visible");
                bool party = this.partyBuild != null && this.partyBuild.ClassListContains("visible");
                bool rewards = this.rewardsOverlay != null && this.rewardsOverlay.ClassListContains("visible");
                bool shell = selecting || workshop || title || town || summary || prepare || party || rewards;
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

            this.RefreshToast();
            this.RefreshParty();
            this.RefreshInitiative();
            this.RefreshInspect();
            this.RefreshLog();
            this.RefreshActionBar();
            this.RefreshTooltip();
            this.RefreshResult();
        }

        private void RefreshToast()
        {
            if (this.flashToast == null || this.flashText == null)
            {
                return;
            }

            string side = this.session.Turns.CurrentSide ?? "";
            int round = this.session.Turns.Round;
            int selected = this.session.Selected;
            if (!this.session.isOver && (side != this.lastSide || round != this.lastRound || selected != this.lastSelected) && !string.IsNullOrEmpty(side))
            {
                bool roundChanged = round != this.lastRound && round > 0;
                this.lastSide = side;
                this.lastRound = round;
                this.lastSelected = selected;
                if (roundChanged)
                {
                    this.turnToast = "Round " + round;
                }
                else
                {
                    string group = side == "enemy" ? "Enemy Initiative Group" : "Party Initiative Group";
                    if (selected > 0 && this.session.Characters.TryGetValue(selected, out var acting))
                    {
                        this.turnToast = group + " · " + acting.DisplayName;
                    }
                    else
                    {
                        this.turnToast = group;
                    }
                }

                this.turnToastUntil = Time.time + 1.8f;
            }

            string text = null;
            if (Time.time < this.session.FlashUntil && !string.IsNullOrEmpty(this.session.FlashText))
            {
                text = this.session.FlashText;
            }
            else if (!this.session.isOver && Time.time < this.turnToastUntil)
            {
                text = this.turnToast;
            }

            if (string.IsNullOrEmpty(text))
            {
                this.flashToast.RemoveFromClassList("visible");
                return;
            }

            this.flashText.text = StripSizeTags(text);
            this.flashToast.AddToClassList("visible");
        }

        private void RefreshParty()
        {
            if (this.party == null)
            {
                return;
            }

            if (this.builtPartyMemberCount != this.session.PartyMemberUids.Count)
            {
                this.party.Clear();
                for (int i = 0; i < this.session.PartyMemberUids.Count; i++)
                {
                    this.party.Add(this.MakePartyCard(i));
                }

                this.builtPartyMemberCount = this.session.PartyMemberUids.Count;
            }

            for (int i = 0; i < this.session.PartyMemberUids.Count; i++)
            {
                var card = this.party[i];
                var c = this.session.Characters[this.session.PartyMemberUids[i]];
                var snapshot = this.session.Snapshot(c.Uid);
                bool active = snapshot.Uid == this.session.Selected;
                bool ready = snapshot.IsAlive && this.session.Turns.CanAct(snapshot.Uid);
                card.EnableInClassList("selected", active);
                card.EnableInClassList("ready", ready && !active);
                card.EnableInClassList("fallen", !snapshot.IsAlive);
                card.Q<Label>("party-name").text = snapshot.DisplayName;
                card.Q<Label>("party-class").text = snapshot.IsAlive ? snapshot.PresetName : "Killed";
                card.Q<Label>("party-hp").text = snapshot.IsAlive ? $"{snapshot.Health}/{snapshot.MaxHealth}" : "0/" + snapshot.MaxHealth;
                card.Q<Label>("party-condition").text = PartyCondition(c, active, ready);
                var ap = card.Q<Label>("party-ap");
                if (ap != null)
                {
                    ap.text = snapshot.IsAlive ? $"AP {snapshot.Ap}/{snapshot.MaxAp}" : "AP 0";
                }

                var effects = card.Q<Label>("party-effects");
                if (effects != null)
                {
                    effects.text = StripSizeTags(c.ConditionLine());
                    effects.style.display = string.IsNullOrEmpty(effects.text) ? DisplayStyle.None : DisplayStyle.Flex;
                }

                this.ApplyPortrait(card.Q("party-portrait-icon"), card.Q<Label>("party-initial"), snapshot);
                var forecast = this.ForecastFor(snapshot.Uid);
                SetHpBar(card.Q("party-hp-fill"), card.Q("party-hp-preview"), snapshot, forecast.dmg, forecast.heal, 0f);
            }
        }

        private static string PartyCondition(Tactics.Runtime.Domain.Characters.Character c, bool active, bool ready)
        {
            if (!c.IsAlive)
            {
                return "Killed";
            }

            if (active)
            {
                return "Acting";
            }

            if (ready)
            {
                return "Ready";
            }

            if (c.IsDone)
            {
                return "Done";
            }

            return "Waiting";
        }

        private VisualElement MakePartyCard(int index)
        {
            var card = new VisualElement { name = "party-card-" + index };
            card.AddToClassList("party-card");
            card.Add(this.MakePortraitFrame("party-portrait", "party-portrait-icon", "party-initial", false));
            var copy = new VisualElement();
            copy.AddToClassList("party-copy");
            var top = new VisualElement();
            top.AddToClassList("party-top");
            var name = new Label { name = "party-name" };
            name.AddToClassList("party-name");
            var condition = new Label { name = "party-condition" };
            condition.AddToClassList("party-condition");
            top.Add(name);
            top.Add(condition);
            var cls = new Label { name = "party-class" };
            cls.AddToClassList("party-class");
            var ap = new Label { name = "party-ap" };
            ap.AddToClassList("party-ap");
            var effects = new Label { name = "party-effects" };
            effects.AddToClassList("party-effects");
            effects.enableRichText = true;
            copy.Add(top);
            copy.Add(cls);
            copy.Add(this.MakeHpRow("party-hp-fill", "party-hp-preview", "party-hp"));
            copy.Add(ap);
            copy.Add(effects);
            card.Add(copy);
            int captured = index;
            card.RegisterCallback<ClickEvent>(_ =>
            {
                this.NotifyUiClicked();
                this.session?.PartyClicked(captured);
            });
            return card;
        }

        private void RefreshInitiative()
        {
            if (this.initiative == null || this.session.Characters.Count == 0)
            {
                return;
            }

            var living = this.LivingOrdered();
            if (living.Count == 0)
            {
                this.initiative.Clear();
                this.lastTimeline = "";
                return;
            }

            float minWidth = 844f;
            if (this.Root.layout.width > 0f)
            {
                minWidth = Mathf.Max(844f, this.Root.layout.width * 0.44f);
            }

            float chipW = 68f;
            float sepW = 18f;
            int rounds = 1;
            float width = living.Count * chipW;
            while (width < minWidth && rounds < 8)
            {
                rounds++;
                width += sepW + living.Count * chipW;
            }

            string stamp = rounds + "|" + this.session.Selected + "|" + this.session.Turns.ActingUid;
            foreach (var c in living)
            {
                stamp += "|" + c.Uid + ":" + c.Health + ":" + (c.IsDone ? 1 : 0);
            }

            if (stamp != this.lastTimeline)
            {
                this.lastTimeline = stamp;
                this.initiative.Clear();
                bool first = true;
                for (int r = 0; r < rounds; r++)
                {
                    if (r > 0)
                    {
                        this.initiative.Add(this.MakeRoundBreak(r));
                    }

                    foreach (var c in living)
                    {
                        this.initiative.Add(this.MakePortraitChip(c, r, first));
                        first = false;
                    }
                }
            }

            int chipIndex = 0;
            for (int i = 0; i < this.initiative.childCount; i++)
            {
                var child = this.initiative[i];
                if (child.ClassListContains("round-break"))
                {
                    continue;
                }

                if (chipIndex >= living.Count * rounds)
                {
                    break;
                }

                int round = chipIndex / living.Count;
                var c = living[chipIndex % living.Count];
                bool current = round == 0 && (c.Uid == this.session.Selected || c.Uid == this.session.Turns.ActingUid);
                child.EnableInClassList("selected", current);
                child.EnableInClassList("upcoming", round > 0);
                child.EnableInClassList("spent", round == 0 && c.IsDone && c.IsPartyMember);
                this.ApplyPortrait(child.Q(className: "portrait-icon"), child.Q<Label>(className: "portrait-initial"), c);
                var fill = child.Q(className: "chip-hp-fill");
                if (fill != null)
                {
                    fill.EnableInClassList("enemy", !c.IsPartyMember);
                    var forecast = this.ForecastFor(c.Uid);
                    SetHpBar(fill, child.Q(className: "chip-hp-preview"), c, forecast.dmg, forecast.heal, 0f);
                }

                chipIndex++;
            }
        }

        private List<Tactics.Runtime.Domain.Characters.Character> LivingOrdered()
        {
            var list = this.OrderedCharacters();
            list.RemoveAll(c => !c.IsAlive);
            return list;
        }

        private List<Tactics.Runtime.Domain.Characters.Character> OrderedCharacters()
        {
            var list = new List<Tactics.Runtime.Domain.Characters.Character>(this.session.Characters.Values);
            list.Sort((a, b) =>
            {
                if (a.Initiative != b.Initiative)
                {
                    return b.Initiative.CompareTo(a.Initiative);
                }

                if (a.Side != b.Side)
                {
                    return a.IsPartyMember ? -1 : 1;
                }

                return a.Uid.CompareTo(b.Uid);
            });
            return list;
        }

        private VisualElement MakeRoundBreak(int round)
        {
            var mark = new VisualElement { name = "round-break-" + round };
            mark.AddToClassList("round-break");
            mark.pickingMode = PickingMode.Ignore;
            return mark;
        }

        private VisualElement MakePortraitChip(Tactics.Runtime.Domain.Characters.Character c, int round, bool first)
        {
            var chip = new VisualElement { name = first ? "chip-" + c.Uid : "chip-" + c.Uid + "-r" + round };
            chip.AddToClassList("portrait-chip");
            chip.pickingMode = PickingMode.Ignore;
            var frame = this.MakePortraitFrame(
                first ? "chip-portrait" : "chip-portrait-" + c.Uid + "-r" + round,
                first ? "chip-portrait-icon" : "chip-portrait-icon-" + c.Uid + "-r" + round,
                first ? "chip-initial" : "chip-initial-" + c.Uid + "-r" + round,
                false);
            chip.Add(frame);
            var track = new VisualElement { name = first ? "chip-hp" : "chip-hp-" + c.Uid + "-r" + round };
            track.AddToClassList("chip-hp");
            var preview = new VisualElement { name = first ? "chip-hp-preview" : "chip-hp-preview-" + c.Uid + "-r" + round };
            preview.AddToClassList("chip-hp-preview");
            var fill = new VisualElement { name = first ? "chip-hp-fill" : "chip-hp-fill-" + c.Uid + "-r" + round };
            fill.AddToClassList("chip-hp-fill");
            track.Add(preview);
            track.Add(fill);
            chip.Add(track);
            return chip;
        }

        private VisualElement MakePortraitFrame(string frameName, string iconName, string initialName, bool large)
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

        private VisualElement MakeHpRow(string fillName, string previewName, string textName)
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

        private void ApplyPortrait(VisualElement icon, Label initial, Tactics.Runtime.Domain.Characters.Character c)
        {
            this.ApplyPortrait(icon, initial, c.Uid, c.DisplayName, c.Color);
        }

        private void ApplyPortrait(VisualElement icon, Label initial, CharacterSnapshot snapshot)
        {
            this.ApplyPortrait(icon, initial, snapshot.Uid, snapshot.DisplayName, snapshot.Color);
        }

        private void ApplyPortrait(VisualElement icon, Label initial, int uid, string displayName, ColorRgba color)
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

        private void RefreshInspect()
        {
            if (this.inspect == null)
            {
                return;
            }

            int o = this.session.Grid.InBounds(this.session.Hover) ? this.session.Grid.Occupant(this.session.Hover) : 0;
            if (o <= 0)
            {
                o = this.session.Selected;
            }

            var snapshot = o > 0 ? this.session.Snapshot(o) : null;
            if (o <= 0 || snapshot == null || !snapshot.IsAlive || this.session.ResultTitle != null || !this.session.Characters.TryGetValue(o, out var c))
            {
                this.inspect.style.display = DisplayStyle.None;
                return;
            }

            this.inspect.style.display = DisplayStyle.Flex;
            this.inspect.EnableInClassList("ally", snapshot.IsPartyMember);
            this.inspectName.text = snapshot.DisplayName;
            string body = $"{snapshot.PresetName}  ·  {snapshot.Roles}\nHealth {snapshot.Health}/{snapshot.MaxHealth}   AP {snapshot.Ap}/{snapshot.MaxAp}   Armor {snapshot.Armor}/{snapshot.MaxArmor}   Crit {snapshot.CritChance}%\nPower {snapshot.Power}  Toughness {snapshot.Toughness}  Speed {snapshot.Speed}";
            if (snapshot.Items.Count > 0)
            {
                var equipmentNames = new string[snapshot.Items.Count];
                for (int i = 0; i < snapshot.Items.Count; i++)
                {
                    equipmentNames[i] = snapshot.Items[i].Name;
                }

                body += "\nEquipment: " + string.Join(", ", equipmentNames);
            }

            for (int i = 0; i < snapshot.PassiveNames.Count; i++)
            {
                body += "\n" + snapshot.PassiveNames[i];
            }

            var condition = snapshot.ConditionLine;
            if (!string.IsNullOrEmpty(condition))
            {
                body += "\n" + condition;
            }

            int prevAction = this.session.Pending >= 0 ? this.session.Pending : this.session.HoverAction;
            CellCoord inspectCell = this.session.Grid.InBounds(this.session.Hover) ? this.session.Hover : snapshot.Cell;
            if (this.session.Selected > 0 && prevAction >= 0 && this.session.Actions.CheckTarget(this.session.Selected, prevAction, inspectCell) == "")
            {
                var p = this.session.Actions.Predict(this.session.Selected, prevAction, o);
                if (p.max > 0)
                {
                    body += $"\n{this.session.Actions.Spec(this.session.Selected, prevAction).Name}: {p.min}-{p.max} damage";
                }
            }

            this.inspectBody.text = StripSizeTags(body);
        }

        private void RefreshLog()
        {
            if (this.logLines == null)
            {
                return;
            }

            string joined = string.Join("\n", this.session.LogLines);
            if (joined == this.lastLog)
            {
                return;
            }

            this.lastLog = joined;
            this.logLines.Clear();
            foreach (var line in this.session.LogLines)
            {
                var label = new Label();
                label.enableRichText = true;
                label.text = StripSizeTags(line);
                label.AddToClassList("log-line");
                label.AddToClassList(LogClass(line));
                label.pickingMode = PickingMode.Ignore;
                this.logLines.Add(label);
            }
        }

        private static string LogClass(string line)
        {
            string s = line.ToLowerInvariant();
            if (s.Contains("killed") || s.Contains("defeated") || s.Contains("damage") || s.Contains("hits"))
            {
                return "log-harm";
            }

            if (s.Contains("heal") || s.Contains("mend") || s.Contains("restores"))
            {
                return "log-heal";
            }

            if (s.Contains("round") || s.Contains("initiative") || s.Contains("combat:"))
            {
                return "log-meta";
            }

            if (s.Contains("moves") || s.Contains("ends the turn"))
            {
                return "log-move";
            }

            if (s.Contains("stun") || s.Contains("root") || s.Contains("taunt") || s.Contains("weaken") || s.Contains("shield"))
            {
                return "log-condition";
            }

            return "log-plain";
        }

        private void RefreshActionBar()
        {
            var bar = this.Root.Q("action-bar");
            bool canShow = this.session.Selected > 0 && this.session.Turns.CanAct(this.session.Selected) && !this.session.isOver;
            if (bar != null)
            {
                bar.style.display = canShow ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!canShow)
            {
                this.hoverAbility = -1;
                this.session.HoverAction = -1;
                return;
            }

            var snapshot = this.session.Snapshot(this.session.Selected);
            if (this.characterName != null)
            {
                this.characterName.text = snapshot.DisplayName;
            }

            this.ApplyPortrait(this.characterPortraitIcon, this.characterInitial, snapshot);
            int spend = this.PreviewSpend();
            if (this.characterApText != null)
            {
                this.characterApText.text = Mathf.Max(0, snapshot.Ap - spend) + " / " + snapshot.MaxAp + " AP";
            }

            FillAp(this.characterAp, snapshot.Ap, snapshot.MaxAp, spend);

            int n = this.session.Actions.Count(this.session.Selected);
            int itemCount = this.session.Party != null ? this.session.Party.ActionBarItems.Count : 0;
            if (this.builtAbilityUid != this.session.Selected || this.builtAbilityCount != n || this.builtActionBarItemCount != itemCount)
            {
                this.RebuildAbilities(n);
            }

            for (int i = 0; i < this.abilityButtons.Count; i++)
            {
                var btn = this.abilityButtons[i];
                var sp = this.session.Actions.Spec(this.session.Selected, i);
                string reason = this.session.Actions.Check(this.session.Selected, i);
                bool ok = reason == "";
                int cd = i < snapshot.Abilities.Count ? snapshot.Abilities[i].RemainingCooldown : 0;
                btn.EnableInClassList("selected", this.session.Pending == i);
                btn.EnableInClassList("disabled", !ok);
                btn.tooltip = sp != null ? (ok ? sp.Name : reason) : "";
                var cost = btn.Q<Label>("ability-cost");
                if (cost != null)
                {
                    cost.text = this.session.Actions.Cost(this.session.Selected, i).ToString();
                }

                var cdOverlay = btn.Q("ability-cd");
                var cdText = btn.Q<Label>("ability-cd-text");
                if (cdOverlay != null)
                {
                    cdOverlay.EnableInClassList("visible", cd > 0);
                }

                if (cdText != null)
                {
                    cdText.text = cd > 0 ? cd.ToString() : "";
                }

                this.SetAbilityIcon(btn.Q("ability-icon"), sp);
            }

            this.session.HoverAction = this.hoverAbility;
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
            if (partyMember == null && this.partyLoadout.PartyMembers.Count > 0)
            {
                partyMember = this.partyLoadout.PartyMembers[0];
            }

            var build = this.partyLoadout.Evaluate(partyMember);
            int abilityCount = build.Abilities.Count;
            int itemCount = this.partyLoadout.ActionBarItems.Count;
            bool rebuild = !TemplateIdentity<ICharacterTemplate>.Same(this.builtPreparePartyMember, partyMember) || this.builtPrepareAbilityCount != abilityCount || this.builtPrepareItemCount != itemCount;
            this.iconHost?.RegisterDropTarget(this.abilities, new HudDropTarget("action-bar", false, partyMember));
            this.iconHost?.RegisterDropTarget(bar, new HudDropTarget("action-bar", false, partyMember));
            if (!rebuild)
            {
                return;
            }

            this.builtPreparePartyMember = partyMember;
            this.builtPrepareAbilityCount = abilityCount;
            this.builtPrepareItemCount = itemCount;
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
                var ability = build.Abilities[i].Runtime;
                var sprite = this.AbilitySprite(ability.Template);
                var tile = new HudIconTile(ability.Name, sprite, 0, false, false, true);
                this.abilities.Add(tile);
                var payload = new HudIconPayload(HudIconKind.Ability, "action-bar", false, sprite, ability.Name, null, null, ability.Template, null, partyMember, i.ToString());
                this.iconHost?.BindIcon(tile, payload, true);
                this.iconHost?.RegisterDropTarget(tile, new HudDropTarget("action-bar", false, partyMember));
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
                var payload = new HudIconPayload(HudIconKind.Consumable, "action-bar", false, sprite, item.Name, item, null, null, null, partyMember);
                this.iconHost?.BindIcon(tile, payload, true);
                this.iconHost?.RegisterDropTarget(tile, new HudDropTarget("action-bar", false, partyMember));
            }

            for (int empty = itemCount; empty < Party.MaxActionBarItems; empty++)
            {
                var tile = new HudIconTile("Item", null, 0, false, true, true);
                this.abilities.Add(tile);
                this.iconHost?.RegisterDropTarget(tile, new HudDropTarget("action-bar", true, partyMember));
            }
        }

        private void RebuildAbilities(int n)
        {
            this.abilities.Clear();
            this.abilityButtons.Clear();
            this.builtAbilityUid = this.session.Selected;
            this.builtAbilityCount = n;
            this.hoverAbility = -1;
            if (!this.wantsParty)
            {
                this.iconHost?.BeginSurface(this);
            }
            this.iconHost?.RegisterDropTarget(this.abilities, new HudDropTarget("action-bar", false));
            for (int i = 0; i < n; i++)
            {
                int index = i;
                var btn = new Button { name = "ability-" + i, text = "" };
                btn.AddToClassList("ability");
                btn.style.backgroundImage = StyleKeyword.None;
                var icon = new VisualElement { name = "ability-icon" };
                icon.AddToClassList("ability-icon");
                icon.pickingMode = PickingMode.Ignore;
                var cdOverlay = new VisualElement { name = "ability-cd" };
                cdOverlay.AddToClassList("ability-cd");
                cdOverlay.pickingMode = PickingMode.Ignore;
                var cdText = new Label { name = "ability-cd-text" };
                cdText.AddToClassList("ability-cd-text");
                cdText.pickingMode = PickingMode.Ignore;
                cdOverlay.Add(cdText);
                var key = new Label((i + 1).ToString()) { name = "ability-key" };
                key.AddToClassList("ability-key");
                key.pickingMode = PickingMode.Ignore;
                var cost = new Label { name = "ability-cost" };
                cost.AddToClassList("ability-cost");
                cost.pickingMode = PickingMode.Ignore;
                btn.Add(icon);
                btn.Add(cdOverlay);
                btn.Add(key);
                btn.Add(cost);
                btn.RegisterCallback<PointerEnterEvent>(_ => this.hoverAbility = index);
                btn.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    if (this.hoverAbility == index)
                    {
                        this.hoverAbility = -1;
                    }
                });
                var spec = this.session.Actions.Spec(this.session.Selected, index);
                var sprite = spec != null ? this.AbilitySprite(spec.Template) : null;
                var payload = new HudIconPayload(HudIconKind.Ability, "action-bar", false, sprite, spec != null ? spec.Name : "", null, null, spec != null ? spec.Template : null, null, null, index.ToString());
                this.iconHost?.BindIcon(btn, payload, true);
                this.iconHost?.RegisterDropTarget(btn, new HudDropTarget("action-bar", false));
                this.abilities.Add(btn);
                this.abilityButtons.Add(btn);
            }

            this.builtActionBarItemCount = 0;
            if (this.session.Party != null)
            {
                foreach (IItemTemplate item in this.session.Party.ActionBarItems)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    IItemTemplate captured = item;
                    var sprite = this.ItemSprite(item);
                    int count = this.session.Party.AvailableCount(item);
                    var tile = new HudIconTile(item.Name, sprite, count, false, false, true);
                    string reason = this.session.CheckConsumable(this.session.Selected, item).Reason;
                    bool ok = string.IsNullOrEmpty(reason);
                    tile.EnableInClassList("disabled", !ok);
                    tile.tooltip = ok ? item.Name + " · " + item.UseActionPoints + " AP" : reason;
                    var payload = new HudIconPayload(HudIconKind.Consumable, "action-bar", false, sprite, item.Name, item);
                    this.iconHost?.BindIcon(tile, payload, true);
                    tile.RegisterCallback<ClickEvent>(_ => this.session.TryUseConsumable(this.session.Selected, captured));
                    this.abilities.Add(tile);
                    this.builtActionBarItemCount++;
                }
            }
        }

        private void RefreshTooltip()
        {
            if (this.tooltip == null)
            {
                return;
            }

            string text = null;
            if (this.hoverAbility >= 0 && this.session.Selected > 0)
            {
                text = this.session.Actions.Describe(this.session.Selected, this.hoverAbility);
            }

            if (string.IsNullOrEmpty(text))
            {
                this.tooltip.RemoveFromClassList("visible");
                return;
            }

            this.tooltipBody.text = StripSizeTags(text);
            this.tooltip.AddToClassList("visible");
            this.tooltip.style.left = this.Root.layout.width * 0.5f - 170f;
            this.tooltip.style.top = this.Root.layout.height - 240f;
        }

        private void RefreshResult()
        {
            if (this.result == null)
            {
                return;
            }

            bool show = this.session.ResultTitle != null && !this.wantsRewards;
            this.result.EnableInClassList("visible", show);
            if (!show)
            {
                return;
            }

            this.resultTitle.text = this.session.ResultTitle;
            this.resultTitle.EnableInClassList("victory", this.session.ResultTitle == "Victory");
            this.resultTitle.EnableInClassList("defeat", this.session.ResultTitle != "Victory");
            this.resultBody.text = this.session.ResultBody ?? "";
            if (this.collectRewards != null)
            {
                this.collectRewards.text = this.session.ResultTitle == "Victory" ? "Collect Reward" : "Continue";
            }
        }

        private void UpdatePlates()
        {
            if (this.plates == null || this.cam == null || this.views == null || this.session == null || !this.session.isReady)
            {
                return;
            }

            foreach (var kv in this.views)
            {
                var view = kv.Value;
                if (view == null || view.Snapshot == null)
                {
                    continue;
                }

                var c = view.Snapshot;
                if (!this.plateByUid.TryGetValue(c.Uid, out var plate))
                {
                    plate = this.MakePlate(c.Uid);
                    this.plates.Add(plate);
                    this.plateByUid[c.Uid] = plate;
                }

                if (!c.IsAlive)
                {
                    plate.style.display = DisplayStyle.None;
                    continue;
                }

                var sp = this.cam.WorldToScreenPoint(view.transform.position + Vector3.up * (1.85f * view.transform.localScale.y));
                if (sp.z < 0 || this.Root.panel == null)
                {
                    plate.style.display = DisplayStyle.None;
                    continue;
                }

                plate.style.display = DisplayStyle.Flex;
                Vector2 panelPos = this.ScreenToHud(new Vector2(sp.x, sp.y));
                plate.style.left = panelPos.x - 74f;
                plate.style.top = panelPos.y - 34f;
                plate.EnableInClassList("enemy", !c.IsPartyMember);
                plate.EnableInClassList("selected", c.Uid == this.session.Selected || c.Uid == this.session.Turns.ActingUid);
                plate.Q<Label>("plate-name").text = c.DisplayName;
                var fill = plate.Q("plate-hp-fill");
                var forecast = this.ForecastFor(c.Uid);
                SetHpBar(fill, plate.Q("plate-hp-preview"), c, forecast.dmg, forecast.heal, 82f);
                var predict = plate.Q<Label>("plate-predict");
                if (forecast.dmg > 0)
                {
                    predict.text = forecast.dmgMin == forecast.dmg ? forecast.dmg.ToString() : $"{forecast.dmgMin}-{forecast.dmg}";
                }
                else if (forecast.heal > 0)
                {
                    predict.text = "+" + forecast.heal;
                }
                else
                {
                    predict.text = "";
                }

                var plateCondition = plate.Q<Label>("plate-condition");
                if (plateCondition != null && this.session.Characters.TryGetValue(c.Uid, out var character))
                {
                    plateCondition.text = StripSizeTags(character.ConditionLine());
                }
            }
        }

        private VisualElement MakePlate(int uid)
        {
            var plate = new VisualElement { name = "plate-" + uid };
            plate.AddToClassList("plate");
            plate.pickingMode = PickingMode.Ignore;
            var name = new Label { name = "plate-name" };
            name.AddToClassList("plate-name");
            name.pickingMode = PickingMode.Ignore;
            var track = new VisualElement { name = "plate-hp" };
            track.AddToClassList("plate-hp");
            track.pickingMode = PickingMode.Ignore;
            var preview = new VisualElement { name = "plate-hp-preview" };
            preview.AddToClassList("plate-hp-preview");
            preview.pickingMode = PickingMode.Ignore;
            var fill = new VisualElement { name = "plate-hp-fill" };
            fill.AddToClassList("plate-hp-fill");
            fill.pickingMode = PickingMode.Ignore;
            track.Add(preview);
            track.Add(fill);
            var predict = new Label { name = "plate-predict" };
            predict.AddToClassList("plate-predict");
            predict.pickingMode = PickingMode.Ignore;
            var condition = new Label { name = "plate-condition" };
            condition.AddToClassList("plate-condition");
            condition.pickingMode = PickingMode.Ignore;
            condition.enableRichText = true;
            plate.Add(name);
            plate.Add(track);
            plate.Add(predict);
            plate.Add(condition);
            return plate;
        }

        private int PreviewSpend()
        {
            if (this.session.Selected <= 0 || !this.session.Turns.CanAct(this.session.Selected))
            {
                return 0;
            }

            int action = this.session.Pending >= 0 ? this.session.Pending : this.hoverAbility;
            if (action >= 0 && this.session.Actions.Check(this.session.Selected, action) == "")
            {
                return this.session.Actions.Cost(this.session.Selected, action);
            }

            if (this.session.Pending < 0 && this.session.Grid.InBounds(this.session.Hover) && this.session.Actions.CanMove(this.session.Selected, this.session.Hover) == "")
            {
                return this.session.Actions.MoveCost(this.session.Selected, this.session.Hover);
            }

            return 0;
        }

        private (int dmgMin, int dmg, int heal) ForecastFor(int targetUid)
        {
            int action = this.session.Pending >= 0 ? this.session.Pending : this.hoverAbility;
            if (this.session.Selected <= 0 || action < 0)
            {
                return (0, 0, 0);
            }

            if (!this.session.Characters.TryGetValue(targetUid, out var target) || !target.IsAlive)
            {
                return (0, 0, 0);
            }

            if (!this.session.Grid.InBounds(this.session.Hover))
            {
                return (0, 0, 0);
            }

            if (this.session.Actions.CheckTarget(this.session.Selected, action, this.session.Hover) != "")
            {
                return (0, 0, 0);
            }

            var hit = this.session.Grid.Affected(this.session.Characters[this.session.Selected], this.session.Actions.Spec(this.session.Selected, action), this.session.Hover);
            if (!hit.Contains(targetUid))
            {
                return (0, 0, 0);
            }

            var dmg = this.session.Actions.Predict(this.session.Selected, action, targetUid);
            int heal = this.PredictHeal(this.session.Selected, action, targetUid);
            return (dmg.min, dmg.max, heal);
        }

        private int PredictHeal(int uid, int i, int targetUid)
        {
            var sp = this.session.Actions.Spec(uid, i);
            var c = this.session.Characters[uid];
            int heal = 0;
            foreach (var e in sp.Effects)
            {
                if (e.Kind != EffectKind.Heal)
                {
                    continue;
                }

                heal += e.Max + c.StatOf(e.Stat) / 2;
            }

            int casts = sp.Casts < 1 ? 1 : sp.Casts;
            heal *= casts;

            if (heal <= 0)
            {
                return 0;
            }

            var t = this.session.Characters[targetUid];
            return Mathf.Min(heal, t.MaxHealth - t.Health);
        }

        private Vector2 ScreenToHud(Vector2 screenBottomLeft)
        {
            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(this.Root.panel, screenBottomLeft);
            panelPos.y = this.Root.layout.height - panelPos.y;
            return panelPos;
        }

        private static void FillAp(VisualElement row, int ap, int maxAp, int spend)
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

        private static void SetHpBar(VisualElement fill, VisualElement preview, CharacterSnapshot snapshot, int damage, int heal, float maxWidth)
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

            foreach (var character in this.session.Characters.Values)
            {
                if (this.portraits.ContainsKey(character.Uid))
                {
                    continue;
                }

                var tex = this.PortraitTexture(character.Template);
                if (tex != null)
                {
                    this.portraits[character.Uid] = tex;
                }
            }
        }

        private void SetAbilityIcon(VisualElement icon, Ability spec)
        {
            if (icon == null)
            {
                return;
            }

            var sprite = spec != null ? this.AbilitySprite(spec.Template) : null;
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

        private static string StripSizeTags(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return "";
            }

            return s.Replace("<size=12>", "").Replace("<size=13>", "").Replace("</size>", "");
        }

        private void NotifyUiClicked()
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

                if (payload.Kind == HudIconKind.Passive && payload.Passive != null)
                {
                    return LoadoutInspector.DescribePassive(payload.Passive);
                }
            }

            if (payload.Kind == HudIconKind.Ability && this.session != null && int.TryParse(payload.SourceId, out int index))
            {
                return this.session.Actions.Describe(this.session.Selected, index);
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
                this.session.ChooseAbility(index);
            }

            if (payload != null && payload.Kind == HudIconKind.Consumable && this.wantsPrepare && this.partyLoadout != null)
            {
                this.partyLoadout.TryUseItem(payload.Item);
                this.partyBuildView?.Refresh();
                this.builtPreparePartyMember = null;
                this.RefreshPrepareActionBar();
            }

            if (payload != null && payload.Kind == HudIconKind.Consumable && this.session != null && !this.wantsPrepare)
            {
                this.session.TryUseConsumable(this.session.Selected, payload.Item);
            }
        }

        public IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload)
        {
            var actions = new List<HudMenuAction>();
            if (payload != null && payload.Kind == HudIconKind.Ability && !this.wantsRewards)
            {
                actions.Add(new HudMenuAction("Use", () => this.PerformDefault(payload)));
            }

            return actions;
        }

        public bool CanDrop(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || target == null || target.Kind != "action-bar")
            {
                return false;
            }

            return payload.Kind == HudIconKind.Ability || payload.Kind == HudIconKind.Consumable;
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
        }

        public Sprite GhostSprite(HudIconPayload payload)
        {
            return payload != null ? payload.Sprite : null;
        }

        public string GhostLabel(HudIconPayload payload)
        {
            return payload != null ? payload.Caption : "";
        }

        private Sprite ItemSprite(IItemTemplate item)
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

        private Sprite PassiveSprite(IPassiveTemplate passive)
        {
            if (passive is IPassivePresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && passive != null ? this.art.PassiveIcon(passive.Id) : null;
        }

        private Texture2D PortraitTexture(ICharacterTemplate character)
        {
            if (character is ICharacterPresentation presentation && presentation.Portrait != null)
            {
                return presentation.Portrait;
            }

            return this.art != null && character != null ? this.art.Portrait(character.Id) : null;
        }
    }
}
