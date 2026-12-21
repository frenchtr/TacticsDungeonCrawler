using System;
using System.Collections.Generic;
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
        [SerializeField] private int width;
        [SerializeField] private int height;
        [SerializeField] private CellCoordData[] rocks;

        [Header("Spawns")]
        [FormerlySerializedAs("heroes")]
        [SerializeField] private EncounterSpawnData[] partyMembers;
        [SerializeField] private EncounterSpawnData[] enemies;

        [Header("Rewards")]
        [SerializeField] private string[] victoryEquipmentIds;
        [SerializeField] private string[] victoryPassiveIds;
        [SerializeField] private string[] defeatEquipmentIds;
        [SerializeField] private string[] defeatPassiveIds;

        public string Id => this.id;
        public string Name => this.displayName;
        public string Type => this.type;
        public int Width => this.width;
        public int Height => this.height;
        public CellCoord[] Rocks => CopyRocks(this.rocks);
        public IEncounterSpawn[] PartyMembers => CopySpawns(this.partyMembers);
        public IEncounterSpawn[] Enemies => CopySpawns(this.enemies);
        public IReadOnlyList<string> VictoryEquipmentIds => CopyIds(this.victoryEquipmentIds);
        public IReadOnlyList<string> VictoryPassiveIds => CopyIds(this.victoryPassiveIds);
        public IReadOnlyList<string> DefeatEquipmentIds => CopyIds(this.defeatEquipmentIds);
        public IReadOnlyList<string> DefeatPassiveIds => CopyIds(this.defeatPassiveIds);

        public void SetData(IEncounterTemplate template)
        {
            this.id = template.Id;
            this.displayName = template.Name;
            this.type = template.Type;
            this.width = template.Width;
            this.height = template.Height;
            this.rocks = CopyRocks(template.Rocks);
            this.victoryEquipmentIds = CopyIds(template.VictoryEquipmentIds);
            this.victoryPassiveIds = CopyIds(template.VictoryPassiveIds);
            this.defeatEquipmentIds = CopyIds(template.DefeatEquipmentIds);
            this.defeatPassiveIds = CopyIds(template.DefeatPassiveIds);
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
                copy[i] = new CellCoordData(source[i].x, source[i].z);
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

        private static string[] CopyIds(IReadOnlyList<string> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<string>();
            }

            var copy = new string[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                copy[i] = source[i] ?? string.Empty;
            }

            return copy;
        }
    }
}
