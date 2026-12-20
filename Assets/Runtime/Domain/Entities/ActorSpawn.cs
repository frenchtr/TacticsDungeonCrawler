using System;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Entities
{
    /// <summary>
    /// Instance data used to create a runtime actor from a template.
    /// </summary>
    public sealed class ActorSpawn
    {
        public int Uid { get; }
        public string Team { get; }
        public HexCoord Cell { get; }
        public CombatRules Rules { get; }
        public EncounterDefinition Encounter { get; }
        public CombatRandom Random { get; }
        public IGameCatalog Catalog { get; }

        public ActorSpawn(
            int uid,
            string team,
            HexCoord cell,
            CombatRules rules,
            EncounterDefinition encounter,
            CombatRandom random,
            IGameCatalog catalog)
        {
            this.Uid = uid;
            this.Team = team ?? string.Empty;
            this.Cell = cell;
            this.Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            this.Encounter = encounter;
            this.Random = random;
            this.Catalog = catalog;
        }
    }
}
