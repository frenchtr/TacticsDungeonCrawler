using System;
using TacticsDungeonCrawler.Domain.Catalog;

namespace TacticsDungeonCrawler.Domain.Party
{
    public sealed class ItemInstance
    {
        public string InstanceId { get; }
        public string DefinitionId { get; }

        public ItemInstance(string instanceId, string definitionId)
        {
            InstanceId = instanceId ?? throw new ArgumentNullException(nameof(instanceId));
            DefinitionId = definitionId ?? throw new ArgumentNullException(nameof(definitionId));
        }

        public ItemDefinition Definition => MvpCatalog.GetItem(DefinitionId);
    }
}
