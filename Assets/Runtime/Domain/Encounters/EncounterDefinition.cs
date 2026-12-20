using System;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Encounters
{
    /// <summary>
    /// Immutable encounter blueprint: radius, rocks, spawns, and current feature flags.
    /// </summary>
    public sealed class EncounterDefinition : IEncounterTemplate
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
        public EncounterSpawnDefinition[] Heroes { get; }
        public EncounterSpawnDefinition[] Enemies { get; }

        public EncounterDefinition Definition => this;

        public EncounterDefinition(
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
            EncounterSpawnDefinition[] heroes,
            EncounterSpawnDefinition[] enemies)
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

        public static EncounterDefinition FromDef(string id, EncounterDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return new EncounterDefinition(
                id,
                source.name,
                source.type,
                source.radius,
                source.blocks,
                source.statuses,
                source.supports,
                source.passives,
                source.equipment,
                source.telegraphs,
                source.orbs,
                source.builds,
                source.rocks,
                CopySpawns(source.heroes),
                CopySpawns(source.enemies));
        }

        private static EncounterSpawnDefinition[] CopySpawns(SpawnDef[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<EncounterSpawnDefinition>();
            }

            var copy = new EncounterSpawnDefinition[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                SpawnDef spawn = source[i];
                copy[i] = spawn == null
                    ? new EncounterSpawnDefinition(string.Empty, 0, 0)
                    : new EncounterSpawnDefinition(spawn.id, spawn.x, spawn.z);
            }

            return copy;
        }
    }
}
