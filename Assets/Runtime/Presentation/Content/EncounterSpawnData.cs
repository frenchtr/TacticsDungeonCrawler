using System;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Encounters;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable encounter spawn stored on an encounter template.
    /// </summary>
    [Serializable]
    public sealed class EncounterSpawnData : IEncounterSpawn
    {
        [SerializeField] private ActorTemplate actor;
        [SerializeField] private int x;
        [SerializeField] private int z;

        public IActorTemplate Actor => this.actor;
        public int X => this.x;
        public int Z => this.z;

        public EncounterSpawnData()
        {
        }

        public EncounterSpawnData(ActorTemplate actor, int x, int z)
        {
            this.actor = actor;
            this.x = x;
            this.z = z;
        }
    }
}
