using Tactics.Runtime.Domain.Adventure;

namespace Tactics.Runtime.Application.Adventure
{
    /// <summary>
    /// Adventure Stop for a Campsite. Rest is owned by later Adventure work.
    /// </summary>
    public sealed class CampsiteStop
    {
        public CampsiteStop(ICampsiteTemplate campsite)
        {
            this.Campsite = campsite;
        }

        public ICampsiteTemplate Campsite { get; }
    }
}
