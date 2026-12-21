using System.Collections.Generic;
using Tactics.Runtime.Domain.Catalog;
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
        public int Width { get; }
        public int Height { get; }
        public CellCoord[] Rocks { get; }
        public IEncounterSpawn[] PartyMembers { get; }
        public IEncounterSpawn[] Enemies { get; }
        public IReadOnlyList<string> VictoryEquipmentIds { get; }
        public IReadOnlyList<string> VictoryPassiveIds { get; }
        public IReadOnlyList<string> DefeatEquipmentIds { get; }
        public IReadOnlyList<string> DefeatPassiveIds { get; }

        public CatalogEncounterTemplate(
            string id,
            string name,
            string type,
            int width,
            int height,
            CellCoord[] rocks,
            IEncounterSpawn[] partyMembers,
            IEncounterSpawn[] enemies,
            string[] victoryEquipmentIds,
            string[] victoryPassiveIds,
            string[] defeatEquipmentIds,
            string[] defeatPassiveIds)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Type = type ?? string.Empty;
            this.Width = width;
            this.Height = height;
            this.Rocks = TemplateLists.Copy(rocks);
            this.PartyMembers = TemplateLists.Copy(partyMembers);
            this.Enemies = TemplateLists.Copy(enemies);
            this.VictoryEquipmentIds = TemplateLists.Copy(victoryEquipmentIds);
            this.VictoryPassiveIds = TemplateLists.Copy(victoryPassiveIds);
            this.DefeatEquipmentIds = TemplateLists.Copy(defeatEquipmentIds);
            this.DefeatPassiveIds = TemplateLists.Copy(defeatPassiveIds);
        }
    }
}
