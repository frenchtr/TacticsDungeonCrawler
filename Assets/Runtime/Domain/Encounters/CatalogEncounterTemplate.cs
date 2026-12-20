using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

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
        public bool Blocks { get; }
        public bool Statuses { get; }
        public bool Supports { get; }
        public bool Passives { get; }
        public bool Equipment { get; }
        public bool Telegraphs { get; }
        public bool Orbs { get; }
        public bool Builds { get; }
        public HexCoord[] Rocks { get; }
        public IEncounterSpawn[] Heroes { get; }
        public IEncounterSpawn[] Enemies { get; }

        public CatalogEncounterTemplate(
            string id,
            string name,
            string type,
            int radius,
            bool blocks,
            bool statuses,
            bool supports,
            bool passives,
            bool equipment,
            bool telegraphs,
            bool orbs,
            bool builds,
            HexCoord[] rocks,
            IEncounterSpawn[] heroes,
            IEncounterSpawn[] enemies)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Type = type ?? string.Empty;
            this.Radius = radius;
            this.Blocks = blocks;
            this.Statuses = statuses;
            this.Supports = supports;
            this.Passives = passives;
            this.Equipment = equipment;
            this.Telegraphs = telegraphs;
            this.Orbs = orbs;
            this.Builds = builds;
            this.Rocks = TemplateLists.Copy(rocks);
            this.Heroes = TemplateLists.Copy(heroes);
            this.Enemies = TemplateLists.Copy(enemies);
        }
    }
}
