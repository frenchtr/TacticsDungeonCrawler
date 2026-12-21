using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Encounters;

namespace Tactics.Runtime.Domain.Adventure
{
    /// <summary>
    /// Authored Adventure Stop pool: the three Skirmishes and one Campsite.
    /// Door draws are owned by later Adventure work.
    /// </summary>
    public sealed class AdventureStopPool
    {
        public AdventureStopPool(
            IReadOnlyList<IEncounterTemplate> skirmishes,
            IReadOnlyList<ICampsiteTemplate> campsites)
        {
            this.Skirmishes = skirmishes ?? Array.Empty<IEncounterTemplate>();
            this.Campsites = campsites ?? Array.Empty<ICampsiteTemplate>();
        }

        public IReadOnlyList<IEncounterTemplate> Skirmishes { get; }
        public IReadOnlyList<ICampsiteTemplate> Campsites { get; }
    }
}
