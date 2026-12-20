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
        public string Name => this.displayName;
        public string Type => this.type;
        public int Radius => this.radius;
        public bool Blocks => this.blocks;
        public bool Statuses => this.statuses;
        public bool Supports => this.supports;
        public bool Passives => this.passives;
        public bool Equipment => this.equipment;
        public bool Telegraphs => this.telegraphs;
        public bool Orbs => this.orbs;
        public bool Builds => this.builds;
        public HexCoord[] Rocks => CopyRocks(this.rocks);
        public IEncounterSpawn[] Heroes => CopySpawns(this.heroes);
        public IEncounterSpawn[] Enemies => CopySpawns(this.enemies);

        public void SetData(IEncounterTemplate template)
        {
            this.id = template.Id;
            this.displayName = template.Name;
            this.type = template.Type;
            this.radius = template.Radius;
            this.blocks = template.Blocks;
            this.statuses = template.Statuses;
            this.supports = template.Supports;
            this.passives = template.Passives;
            this.equipment = template.Equipment;
            this.telegraphs = template.Telegraphs;
            this.orbs = template.Orbs;
            this.builds = template.Builds;
            this.rocks = CopyRocks(template.Rocks);
            this.heroes = CopySpawns(template.Heroes);
            this.enemies = CopySpawns(template.Enemies);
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

        private static IEncounterSpawn[] CopySpawns(EncounterSpawnData[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<IEncounterSpawn>();
            }

            var copy = new IEncounterSpawn[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = source[i] ?? new EncounterSpawnData(string.Empty, 0, 0);
            }

            return copy;
        }

        private static EncounterSpawnData[] CopySpawns(IEncounterSpawn[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<EncounterSpawnData>();
            }

            var copy = new EncounterSpawnData[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                IEncounterSpawn spawn = source[i];
                copy[i] = spawn == null
                    ? new EncounterSpawnData(string.Empty, 0, 0)
                    : new EncounterSpawnData(spawn.ActorId, spawn.X, spawn.Z);
            }

            return copy;
        }
    }
}
