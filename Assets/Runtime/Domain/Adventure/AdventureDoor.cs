using System;
using Tactics.Runtime.Domain.Encounters;

namespace Tactics.Runtime.Domain.Adventure
{
    /// <summary>
    /// One independently drawn door. The door shows Skirmish or Campsite.
    /// </summary>
    public sealed class AdventureDoor
    {
        private AdventureDoor(AdventureStopKind kind, IEncounterTemplate skirmish, ICampsiteTemplate campsite)
        {
            this.Kind = kind;
            this.Skirmish = skirmish;
            this.Campsite = campsite;
        }

        public AdventureStopKind Kind { get; }

        public IEncounterTemplate Skirmish { get; }

        public ICampsiteTemplate Campsite { get; }

        public string ShownType => this.Kind == AdventureStopKind.Campsite ? "Campsite" : "Skirmish";

        public string StopName
        {
            get
            {
                if (this.Kind == AdventureStopKind.Campsite)
                {
                    return this.Campsite != null ? this.Campsite.Name : string.Empty;
                }

                return this.Skirmish != null ? this.Skirmish.Name : string.Empty;
            }
        }

        public static AdventureDoor ForSkirmish(IEncounterTemplate skirmish)
        {
            if (skirmish == null)
            {
                throw new ArgumentNullException(nameof(skirmish));
            }

            return new AdventureDoor(AdventureStopKind.Skirmish, skirmish, null);
        }

        public static AdventureDoor ForCampsite(ICampsiteTemplate campsite)
        {
            if (campsite == null)
            {
                throw new ArgumentNullException(nameof(campsite));
            }

            return new AdventureDoor(AdventureStopKind.Campsite, null, campsite);
        }
    }
}
