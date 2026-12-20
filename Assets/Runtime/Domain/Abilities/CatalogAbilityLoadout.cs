using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Unity-free ability grant used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogAbilityLoadout : IAbilityLoadout
    {
        public IAbilityTemplate Ability { get; }
        public IItemTemplate[] Supports { get; }

        public CatalogAbilityLoadout(IAbilityTemplate ability, IItemTemplate[] supports)
        {
            this.Ability = ability;
            this.Supports = TemplateLists.Copy(supports);
        }
    }
}
