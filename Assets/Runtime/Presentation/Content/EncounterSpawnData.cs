using System;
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
        [SerializeField] private string actorId;
        [SerializeField] private int x;
        [SerializeField] private int z;

        public string ActorId => this.actorId;
        public int X => this.x;
        public int Z => this.z;

        public EncounterSpawnData()
        {
        }

        public EncounterSpawnData(string actorId, int x, int z)
        {
            this.actorId = actorId ?? string.Empty;
            this.x = x;
            this.z = z;
        }
    }
}
