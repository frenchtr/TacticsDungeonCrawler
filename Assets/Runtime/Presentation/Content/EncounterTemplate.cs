using System;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Encounter Template")]
    public sealed class EncounterTemplate : ScriptableObject, IEncounterTemplate
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string type;

        [Header("Board")]
        [SerializeField] private int radius;
        [SerializeField] private HexCoordData[] rocks;

        [Header("Features")]
        [SerializeField] private bool blocks;
        [SerializeField] private bool statuses;
        [SerializeField] private bool supports;
        [SerializeField] private bool passives;
        [SerializeField] private bool equipment;
        [SerializeField] private bool telegraphs;
        [SerializeField] private bool orbs;
        [SerializeField] private bool builds;

        [Header("Spawns")]
        [SerializeField] private EncounterSpawnData[] heroes;
        [SerializeField] private EncounterSpawnData[] enemies;

        public string Id => this.id;
        public EncounterDefinition Definition => this.CreateDefinition();

        public EncounterDefinition CreateDefinition()
        {
            return new EncounterDefinition(
                this.id,
                this.displayName,
                this.type,
                this.radius,
                this.blocks,
                this.statuses,
                this.supports,
                this.passives,
                this.equipment,
                this.telegraphs,
                this.orbs,
                this.builds,
                CopyRocks(this.rocks),
                CopySpawns(this.heroes),
                CopySpawns(this.enemies));
        }

        public void SetData(EncounterDefinition definition)
        {
            this.id = definition.Id;
            this.displayName = definition.Name;
            this.type = definition.Type;
            this.radius = definition.Radius;
            this.blocks = definition.Blocks;
            this.statuses = definition.Statuses;
            this.supports = definition.Supports;
            this.passives = definition.Passives;
            this.equipment = definition.Equipment;
            this.telegraphs = definition.Telegraphs;
            this.orbs = definition.Orbs;
            this.builds = definition.Builds;
            this.rocks = CopyRocks(definition.Rocks);
            this.heroes = CopySpawns(definition.Heroes);
            this.enemies = CopySpawns(definition.Enemies);
        }

        private static HexCoord[] CopyRocks(HexCoordData[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<HexCoord>();
            }

            var copy = new HexCoord[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = source[i] == null ? HexCoord.None : source[i].ToHexCoord();
            }

            return copy;
        }

        private static HexCoordData[] CopyRocks(HexCoord[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<HexCoordData>();
            }

            var copy = new HexCoordData[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = new HexCoordData(source[i].q, source[i].r);
            }

            return copy;
        }

        private static EncounterSpawnDefinition[] CopySpawns(EncounterSpawnData[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<EncounterSpawnDefinition>();
            }

            var copy = new EncounterSpawnDefinition[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                EncounterSpawnData spawn = source[i];
                copy[i] = spawn == null
                    ? new EncounterSpawnDefinition(string.Empty, 0, 0)
                    : new EncounterSpawnDefinition(spawn.ActorId, spawn.X, spawn.Z);
            }

            return copy;
        }

        private static EncounterSpawnData[] CopySpawns(EncounterSpawnDefinition[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<EncounterSpawnData>();
            }

            var copy = new EncounterSpawnData[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                EncounterSpawnDefinition spawn = source[i];
                copy[i] = spawn == null
                    ? new EncounterSpawnData(string.Empty, 0, 0)
                    : new EncounterSpawnData(spawn.ActorId, spawn.X, spawn.Z);
            }

            return copy;
        }
    }
}
