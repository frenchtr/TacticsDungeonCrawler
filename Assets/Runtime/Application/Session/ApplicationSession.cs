using System;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Application.Session
{
    /// <summary>
    /// Owns one process lifetime: boot, Title, New Game, Continue, and quit.
    /// </summary>
    public sealed class ApplicationSession
    {
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;

        public ApplicationSession(GameCatalog catalog, CombatRandom random)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public GameSession Game { get; private set; }

        public event Action TitleRequested;

        public event Action<GameSession> GameStarted;

        public void Boot()
        {
            this.TitleRequested?.Invoke();
        }

        public void StartNewGame()
        {
            this.Game = new GameSession(this.catalog, this.random);
            this.GameStarted?.Invoke(this.Game);
            this.Game.EnterTown();
        }

        public void Continue()
        {
            this.StartNewGame();
        }

        public void ReturnToTitle()
        {
            this.Game = null;
            this.TitleRequested?.Invoke();
        }
    }
}
