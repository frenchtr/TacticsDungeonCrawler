using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Ability after Support Orbs have been applied. Combat targeting and execution consume <see cref="Ability"/>.
    /// </summary>
    public sealed class ModifiedAbility
    {
        public AbilityDef BaseDefinition { get; }
        public AbilityDef Ability { get; }
        public IReadOnlyList<string> LinkedSupportIds { get; }
        public IReadOnlyList<string> LinkedSupportNames { get; }
        public IReadOnlyList<CompatibilityResult> Compatibility { get; }

        public ModifiedAbility(
            AbilityDef baseDefinition,
            AbilityDef ability,
            IReadOnlyList<string> linkedSupportIds,
            IReadOnlyList<string> linkedSupportNames,
            IReadOnlyList<CompatibilityResult> compatibility)
        {
            this.BaseDefinition = baseDefinition;
            this.Ability = ability;
            this.LinkedSupportIds = linkedSupportIds;
            this.LinkedSupportNames = linkedSupportNames;
            this.Compatibility = compatibility;
        }
    }
}
