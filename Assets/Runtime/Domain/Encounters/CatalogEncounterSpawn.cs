using Tactics.Runtime.Domain.Characters;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Unity-free Encounter spawn used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogEncounterSpawn : IEncounterSpawn
    {
        public ICharacterTemplate Character { get; }
        public int X { get; }
        public int Z { get; }
        public int Layer { get; }

        public CatalogEncounterSpawn(ICharacterTemplate character, int x, int z)
            : this(character, x, z, 0)
        {
        }

        public CatalogEncounterSpawn(ICharacterTemplate character, int x, int z, int layer)
        {
            this.Character = character;
            this.X = x;
            this.Z = z;
            this.Layer = layer;
        }
    }
}
