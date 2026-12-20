using System;
using Tactics.Runtime.Domain.Catalog;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Unity-free ability grant used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogAbilityLoadout : IAbilityLoadout
    {
        public string AbilityId { get; }
        public string[] SupportIds { get; }

        public CatalogAbilityLoadout(string abilityId, string[] supportIds)
        {
            this.AbilityId = abilityId ?? string.Empty;
            this.SupportIds = TemplateLists.Copy(supportIds);
        }
    }
}
