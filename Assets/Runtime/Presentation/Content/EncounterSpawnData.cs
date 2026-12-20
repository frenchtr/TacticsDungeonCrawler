using System;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Encounters;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable encounter spawn stored on an encounter template.
    /// </summary>
    [Serializable]
    public sealed class EncounterSpawnData : IEncounterSpawn
    {
        [FormerlySerializedAs("actor")]
        [SerializeField] private CharacterTemplate character;
        [SerializeField] private int x;
        [SerializeField] private int z;

        public ICharacterTemplate Character => this.character;
        public int X => this.x;
        public int Z => this.z;

        public EncounterSpawnData()
        {
        }

        public EncounterSpawnData(CharacterTemplate character, int x, int z)
        {
            this.character = character;
            this.x = x;
            this.z = z;
        }
    }
}
