using System;
using Tactics.Runtime.Domain.Catalog;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Immutable ability grant with optional support ids.
    /// </summary>
    public sealed class AbilityLoadoutDefinition
    {
        public string AbilityId { get; }
        public string[] SupportIds { get; }

        public AbilityLoadoutDefinition(string abilityId, string[] supportIds)
        {
            this.AbilityId = abilityId ?? string.Empty;
            this.SupportIds = TemplateLists.Copy(supportIds);
        }
    }
}
