using Tactics.Runtime.Presentation.Shell;
using ApplicationTown = Tactics.Runtime.Application.Town.Town;

namespace Tactics.Runtime.Presentation.Town
{
    /// <summary>
    /// Binds the existing Town screen.
    /// </summary>
    public sealed class Town
    {
        private readonly CombatHud hud;
        private readonly ApplicationTown town;

        public Town(CombatHud hud, ApplicationTown town)
        {
            this.hud = hud;
            this.town = town;
        }

        public void Bind()
        {
            if (this.town != null)
            {
                this.town.Entered += this.Show;
            }
        }

        public void Unbind()
        {
            if (this.town != null)
            {
                this.town.Entered -= this.Show;
            }
        }

        public void Show()
        {
            if (this.hud == null)
            {
                return;
            }

            this.hud.HideAllShellScreens();
            this.hud.ShowTown();
        }
    }
}
