using System;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Encounters;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable Encounter spawn stored on an Encounter template.
    /// </summary>
    [Serializable]
    public sealed class EncounterSpawnData : IEncounterSpawn
    {
        [FormerlySerializedAs("actor")]
        [SerializeField] private CharacterTemplate character;
        [SerializeField] private int x;
        [SerializeField] private int z;
        [Tooltip("Combat layer of the starting Cell. Ground is 0. Raised Cells use 1, 2, and so on.")]
        [SerializeField] private int layer;

        public ICharacterTemplate Character => this.character;
        public int X => this.x;
        public int Z => this.z;
        public int Layer => this.layer;

        public EncounterSpawnData()
        {
        }

        public EncounterSpawnData(CharacterTemplate character, int x, int z)
            : this(character, x, z, 0)
        {
        }

        public EncounterSpawnData(CharacterTemplate character, int x, int z, int layer)
        {
            this.character = character;
            this.x = x;
            this.z = z;
            this.layer = layer;
        }
    }
}
