using System;
using Tactics.Runtime.Application.Adventure;
using Tactics.Runtime.Application.Town;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Party.Loadouts;
using AdventureOuting = Tactics.Runtime.Application.Adventure.Adventure;
using ApplicationTown = Tactics.Runtime.Application.Town.Town;
using DomainTown = Tactics.Runtime.Domain.Town.Town;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Application.Session
{
    /// <summary>
    /// Owns the current Adventure. Town is a referenced module, not owned solely here.
    /// </summary>
    public sealed class GameSession
    {
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;

        public GameSession(GameCatalog catalog, CombatRandom random)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.Party = Party.CreateSandbox(this.catalog);
            this.Town = new ApplicationTown(new DomainTown());
            this.Adventure = this.CreateAdventure();
        }

        public AdventureOuting Adventure { get; private set; }

        public Party Party { get; }

        public ApplicationTown Town { get; }

        public GameCatalog Catalog => this.catalog;

        public event Action TownRequested;

        public event Action PrepareRequested;

        public event Action AdventureChanged;

        public event Action<Summary> SummaryRequested;

        public void EnterTown()
        {
            this.Town.Enter();
            this.TownRequested?.Invoke();
        }

        public void OpenPrepare()
        {
            this.PrepareRequested?.Invoke();
        }

        public void Embark()
        {
            if (this.Adventure.IsOver)
            {
                throw new InvalidOperationException("A finished Adventure cannot Embark.");
            }

            this.Adventure.Begin();
        }

        public void CompleteCombatEncounter(bool victory)
        {
            this.Adventure.CompleteCombatEncounter(victory);
        }

        public void ReturnToTown()
        {
            if (this.Adventure.IsOver)
            {
                this.UnbindAdventure();
                this.Adventure = this.CreateAdventure();
                this.AdventureChanged?.Invoke();
            }

            this.EnterTown();
        }

        private AdventureOuting CreateAdventure()
        {
            AdventureOuting adventure = new AdventureOuting(this.catalog, this.random, this.Party);
            adventure.SummaryReady += this.OnSummaryReady;
            return adventure;
        }

        private void UnbindAdventure()
        {
            this.Adventure.SummaryReady -= this.OnSummaryReady;
        }

        private void OnSummaryReady(Summary summary)
        {
            this.SummaryRequested?.Invoke(summary);
        }
    }
}
