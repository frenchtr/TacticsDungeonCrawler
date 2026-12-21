using System;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Inventory;
using Inventory = Tactics.Runtime.Domain.Party.Inventory.Inventory;

namespace Tactics.Runtime.Application.Adventure
{
    /// <summary>
    /// Owns Party, outing state, current Encounter, and the stub Quest.
    /// </summary>
    public sealed class Adventure
    {
        public const string StubEncounterId = "buildcraft_ambush";

        private readonly GameCatalog catalog;
        private readonly CombatRandom random;
        private readonly StubQuest quest = new StubQuest();
        private bool rewardsGranted;

        public Adventure(GameCatalog catalog, CombatRandom random, Party party)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.Party = party ?? throw new ArgumentNullException(nameof(party));
            this.CurrentEvent = new EventStop();
            this.CurrentCampsite = new CampsiteStop();
            this.CurrentShop = new ShopStop();
            this.StopPool = catalog.StopPool;
        }

        public Party Party { get; }

        public AdventureStopPool StopPool { get; }

        public IEncounterTemplate CurrentEncounter { get; private set; }

        public CombatSession CurrentCombat { get; private set; }

        public EventStop CurrentEvent { get; private set; }

        public CampsiteStop CurrentCampsite { get; private set; }

        public ShopStop CurrentShop { get; private set; }

        public bool IsStarted { get; private set; }

        public bool IsOver { get; private set; }

        public Summary Summary { get; private set; }

        public event Action<CombatSession> CombatEncounterRequested;

        public event Action<Summary> SummaryReady;

        public void Begin()
        {
            if (this.IsStarted)
            {
                throw new InvalidOperationException("Adventure has already started.");
            }

            this.IsStarted = true;
            this.StartStubCombatEncounter();
        }

        public void CompleteCombatEncounter(bool victory)
        {
            if (!this.IsStarted || this.IsOver)
            {
                throw new InvalidOperationException("Adventure has no Combat Encounter to complete.");
            }

            if (!victory)
            {
                this.EndInDefeat();
                return;
            }

            this.quest.CompleteAfterVictory();
            this.GrantVictoryRewards();
            this.EndWithSummary(false);
        }

        private void StartStubCombatEncounter()
        {
            IEncounterTemplate encounter = CatalogFind.Encounter(this.catalog, StubEncounterId);
            if (encounter == null)
            {
                throw new InvalidOperationException("Stub Quest is missing the Buildcraft Ambush Combat Encounter.");
            }

            this.CurrentEncounter = encounter;
            this.CurrentCombat = new CombatSession(
                encounter,
                new CombatRules(),
                0.35f,
                this.catalog,
                this.random,
                this.Party);
            this.CurrentCombat.Build();
            this.CombatEncounterRequested?.Invoke(this.CurrentCombat);
        }

        private void GrantVictoryRewards()
        {
            if (this.rewardsGranted)
            {
                return;
            }

            Reward encounterReward = Reward.Roll(this.catalog, true, this.random);
            Reward adventureReward = Reward.Roll(this.catalog, true, this.random);
            this.Party.Grant(encounterReward);
            this.Party.Grant(adventureReward);
            this.Summary = new Summary(
                false,
                "The stub Quest is complete.",
                encounterReward,
                adventureReward);
            this.rewardsGranted = true;
        }

        private void EndInDefeat()
        {
            this.Party.ClearInventory();
            this.Summary = new Summary(
                true,
                "The Inventory is empty. Return to Town.",
                Reward.DefeatGrant(this.catalog),
                Reward.DefeatGrant(this.catalog));
            this.EndWithSummary(true);
        }

        private void EndWithSummary(bool isDefeat)
        {
            this.IsOver = true;
            this.CurrentEncounter = null;
            this.CurrentCombat = null;
            this.CurrentEvent = null;
            this.CurrentCampsite = null;
            this.CurrentShop = null;
            if (this.Summary == null)
            {
                this.Summary = new Summary(isDefeat, string.Empty, null, null);
            }

            this.SummaryReady?.Invoke(this.Summary);
        }
    }
}
