using System;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;

namespace Tactics.Runtime.Domain.Adventure
{
    /// <summary>
    /// Unweighted door draws from the three Skirmishes and one Campsite.
    /// Repeats are allowed. Both doors may match.
    /// </summary>
    public static class AdventureDoorDraw
    {
        public const int DoorCount = 2;

        public static AdventureDoor[] DrawPair(AdventureStopPool pool, CombatRandom random)
        {
            var doors = new AdventureDoor[DoorCount];
            for (int i = 0; i < DoorCount; i++)
            {
                doors[i] = Draw(pool, random);
            }

            return doors;
        }

        public static AdventureDoor Draw(AdventureStopPool pool, CombatRandom random)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            int skirmishCount = pool.Skirmishes != null ? pool.Skirmishes.Count : 0;
            int campsiteCount = pool.Campsites != null ? pool.Campsites.Count : 0;
            int poolCount = skirmishCount + campsiteCount;
            if (poolCount <= 0)
            {
                throw new InvalidOperationException("The Adventure Stop pool is empty.");
            }

            int index = random.Range(0, poolCount);
            if (index < skirmishCount)
            {
                IEncounterTemplate skirmish = pool.Skirmishes[index];
                return AdventureDoor.ForSkirmish(skirmish);
            }

            ICampsiteTemplate campsite = pool.Campsites[index - skirmishCount];
            return AdventureDoor.ForCampsite(campsite);
        }
    }
}
