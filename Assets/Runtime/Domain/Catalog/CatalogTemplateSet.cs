using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Catalog
{
    /// <summary>
    /// Template lists used to build a catalog without ScriptableObject assets.
    /// </summary>
    public sealed class CatalogTemplateSet
    {
        public IReadOnlyList<IActorTemplate> Actors { get; }
        public IReadOnlyList<IAbilityTemplate> Abilities { get; }
        public IReadOnlyList<IItemTemplate> Items { get; }
        public IReadOnlyList<IStatusTemplate> Statuses { get; }
        public IReadOnlyList<IEncounterTemplate> Encounters { get; }
        public IReadOnlyList<IPassiveTemplate> Passives { get; }
        public IReadOnlyList<IEffectTemplate> Effects { get; }
        public IReadOnlyDictionary<string, ModDef> Supports { get; }
        public IReadOnlyDictionary<string, AbilityOrbDef> AbilityOrbs { get; }
        public IReadOnlyDictionary<string, SupportOrbDef> SupportOrbs { get; }

        public CatalogTemplateSet(
            IReadOnlyList<IActorTemplate> actors,
            IReadOnlyList<IAbilityTemplate> abilities,
            IReadOnlyList<IItemTemplate> items,
            IReadOnlyList<IStatusTemplate> statuses,
            IReadOnlyList<IEncounterTemplate> encounters,
            IReadOnlyList<IPassiveTemplate> passives,
            IReadOnlyList<IEffectTemplate> effects,
            IReadOnlyDictionary<string, ModDef> supports,
            IReadOnlyDictionary<string, AbilityOrbDef> abilityOrbs,
            IReadOnlyDictionary<string, SupportOrbDef> supportOrbs)
        {
            this.Actors = actors ?? Array.Empty<IActorTemplate>();
            this.Abilities = abilities ?? Array.Empty<IAbilityTemplate>();
            this.Items = items ?? Array.Empty<IItemTemplate>();
            this.Statuses = statuses ?? Array.Empty<IStatusTemplate>();
            this.Encounters = encounters ?? Array.Empty<IEncounterTemplate>();
            this.Passives = passives ?? Array.Empty<IPassiveTemplate>();
            this.Effects = effects ?? Array.Empty<IEffectTemplate>();
            this.Supports = supports ?? new Dictionary<string, ModDef>();
            this.AbilityOrbs = abilityOrbs ?? new Dictionary<string, AbilityOrbDef>();
            this.SupportOrbs = supportOrbs ?? new Dictionary<string, SupportOrbDef>();
        }
    }
}
