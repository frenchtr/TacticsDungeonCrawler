using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Unity-free encounter blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogEncounterTemplate : IEncounterTemplate
    {
        public string Id { get; }
        public string Name { get; }
        public string Type { get; }
        public int Radius { get; }
        public bool Conditions { get; }
        public bool Supports { get; }
        public bool Passives { get; }
        public bool Equipment { get; }
        public bool Telegraphs { get; }
        public bool Orbs { get; }
        public bool Loadouts { get; }
        public CellCoord[] Rocks { get; }
        public IEncounterSpawn[] PartyMembers { get; }
        public IEncounterSpawn[] Enemies { get; }

        public CatalogEncounterTemplate(
            string id,
            string name,
            string type,
            int radius,
            bool conditions,
            bool supports,
            bool passives,
            bool equipment,
            bool telegraphs,
            bool orbs,
            bool loadouts,
            CellCoord[] rocks,
            IEncounterSpawn[] partyMembers,
            IEncounterSpawn[] enemies)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Type = type ?? string.Empty;
            this.Radius = radius;
            this.Conditions = conditions;
            this.Supports = supports;
            this.Passives = passives;
            this.Equipment = equipment;
            this.Telegraphs = telegraphs;
            this.Orbs = orbs;
            this.Loadouts = loadouts;
            this.Rocks = TemplateLists.Copy(rocks);
            this.PartyMembers = TemplateLists.Copy(partyMembers);
            this.Enemies = TemplateLists.Copy(enemies);
        }
    }
}
