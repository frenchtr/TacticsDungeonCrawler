using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Town;

namespace Tactics.Runtime.Domain.Catalog
{
    /// <summary>
    /// Template lists used to build a catalog without ScriptableObject assets.
    /// </summary>
    public sealed class CatalogTemplateSet
    {
        public IReadOnlyList<ICharacterTemplate> Characters { get; }
        public IReadOnlyList<IAbilityTemplate> Abilities { get; }
        public IReadOnlyList<IItemTemplate> Items { get; }
        public IReadOnlyList<IConditionTemplate> Conditions { get; }
        public IReadOnlyList<IEncounterTemplate> Encounters { get; }
        public IReadOnlyList<IEffectTemplate> Effects { get; }
        public IReadOnlyList<IAbilityModifierTemplate> Modifiers { get; }
        public IReadOnlyList<ICampsiteTemplate> Campsites { get; }
        public IReadOnlyList<StartingStashItem> StartingStash { get; }
        public IReadOnlyList<string> StopPoolSkirmishIds { get; }
        public IReadOnlyList<string> StopPoolCampsiteIds { get; }

        public CatalogTemplateSet(
            IReadOnlyList<ICharacterTemplate> characters,
            IReadOnlyList<IAbilityTemplate> abilities,
            IReadOnlyList<IItemTemplate> items,
            IReadOnlyList<IConditionTemplate> conditions,
            IReadOnlyList<IEncounterTemplate> encounters,
            IReadOnlyList<IEffectTemplate> effects)
            : this(characters, abilities, items, conditions, encounters, effects, null)
        {
        }

        public CatalogTemplateSet(
            IReadOnlyList<ICharacterTemplate> characters,
            IReadOnlyList<IAbilityTemplate> abilities,
            IReadOnlyList<IItemTemplate> items,
            IReadOnlyList<IConditionTemplate> conditions,
            IReadOnlyList<IEncounterTemplate> encounters,
            IReadOnlyList<IEffectTemplate> effects,
            IReadOnlyList<IAbilityModifierTemplate> modifiers)
            : this(
                characters,
                abilities,
                items,
                conditions,
                encounters,
                effects,
                modifiers,
                null,
                null,
                null,
                null)
        {
        }

        public CatalogTemplateSet(
            IReadOnlyList<ICharacterTemplate> characters,
            IReadOnlyList<IAbilityTemplate> abilities,
            IReadOnlyList<IItemTemplate> items,
            IReadOnlyList<IConditionTemplate> conditions,
            IReadOnlyList<IEncounterTemplate> encounters,
            IReadOnlyList<IEffectTemplate> effects,
            IReadOnlyList<IAbilityModifierTemplate> modifiers,
            IReadOnlyList<ICampsiteTemplate> campsites,
            IReadOnlyList<StartingStashItem> startingStash,
            IReadOnlyList<string> stopPoolSkirmishIds,
            IReadOnlyList<string> stopPoolCampsiteIds)
        {
            this.Characters = characters ?? Array.Empty<ICharacterTemplate>();
            this.Abilities = abilities ?? Array.Empty<IAbilityTemplate>();
            this.Items = items ?? Array.Empty<IItemTemplate>();
            this.Conditions = conditions ?? Array.Empty<IConditionTemplate>();
            this.Encounters = encounters ?? Array.Empty<IEncounterTemplate>();
            this.Effects = effects ?? Array.Empty<IEffectTemplate>();
            this.Modifiers = modifiers ?? Array.Empty<IAbilityModifierTemplate>();
            this.Campsites = campsites ?? Array.Empty<ICampsiteTemplate>();
            this.StartingStash = startingStash ?? Array.Empty<StartingStashItem>();
            this.StopPoolSkirmishIds = stopPoolSkirmishIds ?? Array.Empty<string>();
            this.StopPoolCampsiteIds = stopPoolCampsiteIds ?? Array.Empty<string>();
        }
    }
}
