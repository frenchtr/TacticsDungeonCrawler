using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Orbs
{
    /// <summary>
    /// Ability after Support Orbs have been applied. Combat targeting and execution consume <see cref="Runtime"/>.
    /// </summary>
    public sealed class ModifiedAbility
    {
        public IAbilityTemplate BaseTemplate { get; }
        public Ability Runtime { get; }
        public IReadOnlyList<IItemTemplate> LinkedSupports { get; }
        public IReadOnlyList<string> LinkedSupportNames { get; }
        public IReadOnlyList<CompatibilityResult> Compatibility { get; }

        public ModifiedAbility(
            IAbilityTemplate baseTemplate,
            Ability runtime,
            IReadOnlyList<IItemTemplate> linkedSupports,
            IReadOnlyList<string> linkedSupportNames,
            IReadOnlyList<CompatibilityResult> compatibility)
        {
            this.BaseTemplate = baseTemplate;
            this.Runtime = runtime;
            this.LinkedSupports = linkedSupports;
            this.LinkedSupportNames = linkedSupportNames;
            this.Compatibility = compatibility;
        }
    }
}
