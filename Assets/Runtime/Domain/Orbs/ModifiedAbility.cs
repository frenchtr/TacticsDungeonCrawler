using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Ability after Support Orbs have been applied. Combat targeting and execution consume <see cref="Runtime"/>.
    /// </summary>
    public sealed class ModifiedAbility
    {
        public IAbilityTemplate BaseTemplate { get; }
        public Ability Runtime { get; }
        public IReadOnlyList<string> LinkedSupportIds { get; }
        public IReadOnlyList<string> LinkedSupportNames { get; }
        public IReadOnlyList<CompatibilityResult> Compatibility { get; }

        public ModifiedAbility(
            IAbilityTemplate baseTemplate,
            Ability runtime,
            IReadOnlyList<string> linkedSupportIds,
            IReadOnlyList<string> linkedSupportNames,
            IReadOnlyList<CompatibilityResult> compatibility)
        {
            this.BaseTemplate = baseTemplate;
            this.Runtime = runtime;
            this.LinkedSupportIds = linkedSupportIds;
            this.LinkedSupportNames = linkedSupportNames;
            this.Compatibility = compatibility;
        }
    }
}
