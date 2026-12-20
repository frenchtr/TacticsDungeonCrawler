using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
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
        public IReadOnlyList<IAbilityModifierTemplate> Modifiers { get; }

        public CatalogTemplateSet(
            IReadOnlyList<IActorTemplate> actors,
            IReadOnlyList<IAbilityTemplate> abilities,
            IReadOnlyList<IItemTemplate> items,
            IReadOnlyList<IStatusTemplate> statuses,
            IReadOnlyList<IEncounterTemplate> encounters,
            IReadOnlyList<IPassiveTemplate> passives,
            IReadOnlyList<IEffectTemplate> effects)
            : this(actors, abilities, items, statuses, encounters, passives, effects, null)
        {
        }

        public CatalogTemplateSet(
            IReadOnlyList<IActorTemplate> actors,
            IReadOnlyList<IAbilityTemplate> abilities,
            IReadOnlyList<IItemTemplate> items,
            IReadOnlyList<IStatusTemplate> statuses,
            IReadOnlyList<IEncounterTemplate> encounters,
            IReadOnlyList<IPassiveTemplate> passives,
            IReadOnlyList<IEffectTemplate> effects,
            IReadOnlyList<IAbilityModifierTemplate> modifiers)
        {
            this.Actors = actors ?? Array.Empty<IActorTemplate>();
            this.Abilities = abilities ?? Array.Empty<IAbilityTemplate>();
            this.Items = items ?? Array.Empty<IItemTemplate>();
            this.Statuses = statuses ?? Array.Empty<IStatusTemplate>();
            this.Encounters = encounters ?? Array.Empty<IEncounterTemplate>();
            this.Passives = passives ?? Array.Empty<IPassiveTemplate>();
            this.Effects = effects ?? Array.Empty<IEffectTemplate>();
            this.Modifiers = modifiers ?? Array.Empty<IAbilityModifierTemplate>();
        }
    }
}
