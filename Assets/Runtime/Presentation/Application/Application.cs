using Tactics.Runtime.Application.Adventure;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using PresentationTown = Tactics.Runtime.Presentation.Town.Town;
using UnityEngine;

namespace Tactics.Runtime.Presentation
{
    /// <summary>
    /// Process-lifetime presentation root. Listens for Application flow and starts Combat Encounters.
    /// </summary>
    public class Application : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CombatHud hud;
        [SerializeField] private CombatEncounter combatEncounter;
        [SerializeField] private GameCatalogAsset catalogAsset;

        private GameCatalog catalog;
        private ApplicationSession session;
        private GameSession game;
        private PresentationTown townScreen;
        private Adventure boundAdventure;

        private void Start()
        {
            this.ValidateDependencies();
            this.catalog = this.catalogAsset.Create();
            this.hud.SetCatalog(this.catalog);
            this.BindHud();
            this.combatEncounter.CombatEnded += this.OnCombatEnded;

            this.session = new ApplicationSession(this.catalog, new CombatRandom(UnityEngine.Random.Range));
            this.session.TitleRequested += this.ShowTitle;
            this.session.GameStarted += this.OnGameStarted;
            this.session.Boot();
        }

        private void OnDestroy()
        {
            this.UnbindHud();
            if (this.combatEncounter != null)
            {
                this.combatEncounter.CombatEnded -= this.OnCombatEnded;
            }

            this.UnbindGame();
        }

        private void BindHud()
        {
            this.hud.StartRequested += this.OnNewGame;
            this.hud.ContinueRequested += this.OnContinue;
            this.hud.TownPrepareRequested += this.OnTownPrepare;
            this.hud.TownRecruitRequested += this.OnTownRecruit;
            this.hud.TownTitleRequested += this.OnReturnToTitle;
            this.hud.RecruitTownRequested += this.OnRecruitTown;
            this.hud.RecruitRequested += this.OnRecruit;
            this.hud.PartyTitleRequested += this.OnReturnToTitle;
            this.hud.PartyFightRequested += this.OnEmbark;
            this.hud.PrepareTownRequested += this.OnPrepareTown;
            this.hud.EncounterBackRequested += this.OnOpenPrepare;
            this.hud.PauseResumeRequested += this.OnPauseResume;
            this.hud.PauseTitleRequested += this.OnReturnToTitle;
            this.hud.SummaryTownRequested += this.OnSummaryReturnToTown;
            this.hud.CollectRewardsRequested += this.OnSummaryReturnToTown;
            this.hud.RewardsInspectRequested += this.OnRewardsInspect;
            this.hud.RewardsContinueRequested += this.OnOutfitContinue;
            this.hud.DoorChosen += this.OnDoorChosen;
            this.hud.OutsetTitleRequested += this.OnReturnToTitle;
            this.hud.CampsiteContinueRequested += this.OnCampsiteContinue;
            this.hud.CampsiteTitleRequested += this.OnReturnToTitle;
        }

        private void UnbindHud()
        {
            if (this.hud == null)
            {
                return;
            }

            this.hud.StartRequested -= this.OnNewGame;
            this.hud.ContinueRequested -= this.OnContinue;
            this.hud.TownPrepareRequested -= this.OnTownPrepare;
            this.hud.TownRecruitRequested -= this.OnTownRecruit;
            this.hud.TownTitleRequested -= this.OnReturnToTitle;
            this.hud.RecruitTownRequested -= this.OnRecruitTown;
            this.hud.RecruitRequested -= this.OnRecruit;
            this.hud.PartyTitleRequested -= this.OnReturnToTitle;
            this.hud.PartyFightRequested -= this.OnEmbark;
            this.hud.PrepareTownRequested -= this.OnPrepareTown;
            this.hud.EncounterBackRequested -= this.OnOpenPrepare;
            this.hud.PauseResumeRequested -= this.OnPauseResume;
            this.hud.PauseTitleRequested -= this.OnReturnToTitle;
            this.hud.SummaryTownRequested -= this.OnSummaryReturnToTown;
            this.hud.CollectRewardsRequested -= this.OnSummaryReturnToTown;
            this.hud.RewardsInspectRequested -= this.OnRewardsInspect;
            this.hud.RewardsContinueRequested -= this.OnOutfitContinue;
            this.hud.DoorChosen -= this.OnDoorChosen;
            this.hud.OutsetTitleRequested -= this.OnReturnToTitle;
            this.hud.CampsiteContinueRequested -= this.OnCampsiteContinue;
            this.hud.CampsiteTitleRequested -= this.OnReturnToTitle;
        }

        private void OnGameStarted(GameSession startedGame)
        {
            this.UnbindGame();
            this.game = startedGame;
            this.game.TownRequested += this.ShowTown;
            this.game.PrepareRequested += this.ShowPrepare;
            this.game.AdventureChanged += this.BindAdventure;
            this.game.SummaryRequested += this.ShowSummary;
            this.townScreen = new PresentationTown(this.hud, this.game.Town);
            this.townScreen.Bind();
            this.BindAdventure();
        }

        private void UnbindGame()
        {
            if (this.game == null)
            {
                return;
            }

            this.game.TownRequested -= this.ShowTown;
            this.game.PrepareRequested -= this.ShowPrepare;
            this.game.AdventureChanged -= this.BindAdventure;
            this.game.SummaryRequested -= this.ShowSummary;
            this.UnbindAdventure();
            if (this.townScreen != null)
            {
                this.townScreen.Unbind();
                this.townScreen = null;
            }

            this.game = null;
        }

        private void BindAdventure()
        {
            this.UnbindAdventure();
            if (this.game == null || this.game.Adventure == null)
            {
                return;
            }

            this.boundAdventure = this.game.Adventure;
            this.boundAdventure.OutsetRequested += this.ShowOutset;
            this.boundAdventure.CampsiteRequested += this.ShowCampsite;
            this.boundAdventure.OutfitRequested += this.ShowOutfit;
            this.boundAdventure.CombatEncounterRequested += this.StartCombatEncounter;
        }

        private void UnbindAdventure()
        {
            if (this.boundAdventure == null)
            {
                return;
            }

            this.boundAdventure.OutsetRequested -= this.ShowOutset;
            this.boundAdventure.CampsiteRequested -= this.ShowCampsite;
            this.boundAdventure.OutfitRequested -= this.ShowOutfit;
            this.boundAdventure.CombatEncounterRequested -= this.StartCombatEncounter;
            this.boundAdventure = null;
        }

        private void ShowTitle()
        {
            this.combatEncounter.TearDownFight();
            this.hud.HideAllShellScreens();
            this.hud.ShowTitle(true);
        }

        private void ShowTown()
        {
            this.combatEncounter.TearDownFight();
            if (this.townScreen != null)
            {
                this.townScreen.Show();
                return;
            }

            this.hud.HideAllShellScreens();
            this.hud.ShowTown();
        }

        private void ShowPrepare()
        {
            this.hud.HideAllShellScreens();
            this.hud.ShowPrepare(this.catalog, this.game.Party, this.game, false);
        }

        private void ShowOutset()
        {
            this.combatEncounter.TearDownFight();
            this.hud.HideAllShellScreens();
            this.hud.SetAdventureParty(this.catalog, this.game.Party, this.game);
            this.hud.ShowOutset(this.game.Adventure.Doors, this.game.Adventure.Quest);
        }

        private void ShowOutfit()
        {
            this.combatEncounter.TearDownFight();
            this.hud.HideAllShellScreens();
            this.hud.ShowAdventureQuest(this.game.Adventure.Quest);
            this.hud.ShowOutfitReward(
                this.game.Adventure.LastEncounterReward,
                this.catalog,
                this.game,
                this.game.Party);
        }

        private void ShowCampsite()
        {
            this.combatEncounter.TearDownFight();
            this.hud.HideAllShellScreens();
            string campsiteName = this.game.Adventure.CurrentCampsite != null && this.game.Adventure.CurrentCampsite.Campsite != null
                ? this.game.Adventure.CurrentCampsite.Campsite.Name
                : "Campsite";
            this.hud.ShowCampsite(
                campsiteName,
                this.game.Adventure.Quest,
                this.BuildCampsiteRestBody(),
                this.catalog,
                this.game.Party,
                this.game);
        }

        private string BuildCampsiteRestBody()
        {
            return CampsiteRestText.Describe(this.game.Party);
        }

        private void StartCombatEncounter(CombatSession combat)
        {
            this.hud.HideAllShellScreens();
            this.hud.ShowAdventureQuest(this.game.Adventure.Quest);
            this.hud.SetAdventureParty(this.catalog, this.game.Party, this.game);
            this.combatEncounter.Begin(this.catalog, this.game.Party, combat);
        }

        private void ShowSummary(Summary summary)
        {
            this.combatEncounter.TearDownFight();
            this.hud.HideAllShellScreens();
            this.hud.ShowSummary(summary, this.catalog);
        }

        private void OnNewGame()
        {
            this.session.StartNewGame();
        }

        private void OnContinue()
        {
            this.session.Continue();
        }

        private void OnTownPrepare()
        {
            this.game.OpenPrepare();
        }

        private void OnTownRecruit()
        {
            this.hud.HideAllShellScreens();
            this.hud.ShowRecruit(this.game);
        }

        private void OnRecruitTown()
        {
            this.game.EnterTown();
        }

        private void OnRecruit(ICharacterTemplate recruit)
        {
            var result = this.game.TryRecruit(recruit);
            this.hud.ShowRecruit(this.game);
            this.hud.SetRecruitFeedback(result.IsCompatible
                ? recruit.DisplayName + " joined the Party."
                : result.Reason);
        }

        private void OnOpenPrepare()
        {
            this.game.OpenPrepare();
        }

        private void OnPrepareTown()
        {
            this.game.EnterTown();
        }

        private void OnEmbark()
        {
            if (this.game != null && this.game.Adventure != null && this.game.Adventure.IsAwaitingOutfit)
            {
                this.game.ContinueAfterOutfit();
                return;
            }

            if (this.game.Party.PartyMembers.Count == 0)
            {
                return;
            }

            this.game.Embark();
        }

        private void OnRewardsInspect()
        {
            this.hud.ShowOutfitLoadout();
        }

        private void OnOutfitContinue()
        {
            this.game.ContinueAfterOutfit();
        }

        private void OnCampsiteContinue()
        {
            this.game.ContinueAfterRest();
        }

        private void OnDoorChosen(int doorIndex)
        {
            this.game.ChooseDoor(doorIndex);
        }

        private void OnCombatEnded(bool victory)
        {
            this.game.CompleteCombatEncounter(victory);
        }

        private void OnSummaryReturnToTown()
        {
            this.game.ReturnToTown();
        }

        private void OnPauseResume()
        {
            this.combatEncounter.Resume();
        }

        private void OnReturnToTitle()
        {
            this.combatEncounter.TearDownFight();
            this.UnbindGame();
            this.session.ReturnToTitle();
        }

        private void ValidateDependencies()
        {
            if (this.hud == null)
            {
                throw new System.InvalidOperationException("Application requires a CombatHud reference.");
            }

            if (this.combatEncounter == null)
            {
                throw new System.InvalidOperationException("Application requires a CombatEncounter reference.");
            }

            if (this.catalogAsset == null)
            {
                throw new System.InvalidOperationException("Application requires a GameCatalogAsset.");
            }
        }
    }
}
