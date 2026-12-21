using System;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using UnityEngine;
using UnityEngine.Serialization;
using Tactics.Runtime.Domain.Grid;
using Grid = Tactics.Runtime.Domain.Grid.Grid;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Encounter Template")]
    public sealed class EncounterTemplate : ScriptableObject, IEncounterTemplate
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string type;

        [Header("Grid")]
        [SerializeField] private int radius;
        [SerializeField] private CellCoordData[] rocks;

        [Header("Features")]
        [FormerlySerializedAs("statuses")]
        [SerializeField] private bool conditions;
        [SerializeField] private bool supports;
        [SerializeField] private bool passives;
        [SerializeField] private bool equipment;
        [SerializeField] private bool telegraphs;
        [SerializeField] private bool orbs;
        [FormerlySerializedAs("builds")]
        [SerializeField] private bool loadouts;

        [Header("Spawns")]
        [FormerlySerializedAs("heroes")]
        [SerializeField] private EncounterSpawnData[] partyMembers;
        [SerializeField] private EncounterSpawnData[] enemies;

        public string Id => this.id;
        public string Name => this.displayName;
        public string Type => this.type;
        public int Radius => this.radius;
        public bool Conditions => this.conditions;
        public bool Supports => this.supports;
        public bool Passives => this.passives;
        public bool Equipment => this.equipment;
        public bool Telegraphs => this.telegraphs;
        public bool Orbs => this.orbs;
        public bool Loadouts => this.loadouts;
        public CellCoord[] Rocks => CopyRocks(this.rocks);
        public IEncounterSpawn[] PartyMembers => CopySpawns(this.partyMembers);
        public IEncounterSpawn[] Enemies => CopySpawns(this.enemies);

        public void SetData(IEncounterTemplate template)
        {
            this.id = template.Id;
            this.displayName = template.Name;
            this.type = template.Type;
            this.radius = template.Radius;
            this.conditions = template.Conditions;
            this.supports = template.Supports;
            this.passives = template.Passives;
            this.equipment = template.Equipment;
            this.telegraphs = template.Telegraphs;
            this.orbs = template.Orbs;
            this.loadouts = template.Loadouts;
            this.rocks = CopyRocks(template.Rocks);
        }

        public void SetSpawns(EncounterSpawnData[] partyMemberSpawns, EncounterSpawnData[] enemySpawns)
        {
            this.partyMembers = partyMemberSpawns ?? Array.Empty<EncounterSpawnData>();
            this.enemies = enemySpawns ?? Array.Empty<EncounterSpawnData>();
        }

        private static CellCoord[] CopyRocks(CellCoordData[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<CellCoord>();
            }

            var copy = new CellCoord[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = source[i] == null ? CellCoord.None : source[i].ToCellCoord();
            }

            return copy;
        }

        private static CellCoordData[] CopyRocks(CellCoord[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<CellCoordData>();
            }

            var copy = new CellCoordData[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = new CellCoordData(source[i].q, source[i].r);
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
                copy[i] = source[i] ?? new EncounterSpawnData(null, 0, 0);
            }

            return copy;
        }

    }
}
