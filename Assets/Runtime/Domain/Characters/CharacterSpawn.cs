using System;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Domain.Characters
{
    /// <summary>
    /// Instance data used to create a runtime character from a template.
    /// </summary>
    public sealed class CharacterSpawn
    {
        public int Uid { get; }
        public string Side { get; }
        public CellCoord Cell { get; }
        public CombatRules Rules { get; }
        public IEncounterTemplate Encounter { get; }
        public CombatRandom Random { get; }
        public IGameCatalog Catalog { get; }

        public CharacterSpawn(
            int uid,
            string side,
            CellCoord cell,
            CombatRules rules,
            IEncounterTemplate encounter,
            CombatRandom random,
            IGameCatalog catalog)
        {
            this.Uid = uid;
            this.Side = side ?? string.Empty;
            this.Cell = cell;
            this.Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            this.Encounter = encounter;
            this.Random = random;
            this.Catalog = catalog;
        }
    }
}
