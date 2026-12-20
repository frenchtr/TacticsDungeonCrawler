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
    /// Catalog of authored combat content. Play still uses GameCatalog dictionaries during migration.
    /// </summary>
    public interface IGameCatalog
    {
        IReadOnlyDictionary<string, IActorTemplate> ActorTemplates { get; }
        IReadOnlyDictionary<string, IAbilityTemplate> AbilityTemplates { get; }
        IReadOnlyDictionary<string, IItemTemplate> ItemTemplates { get; }
        IReadOnlyDictionary<string, IStatusTemplate> StatusTemplates { get; }
        IReadOnlyDictionary<string, IEncounterTemplate> EncounterTemplates { get; }
        IReadOnlyDictionary<string, IPassiveTemplate> PassiveTemplates { get; }
        IReadOnlyDictionary<string, IEffectTemplate> EffectTemplates { get; }

        IReadOnlyDictionary<string, EncounterDef> Encounters { get; }
        IReadOnlyDictionary<string, StatusDef> Statuses { get; }
        IReadOnlyDictionary<string, AbilityDef> Abilities { get; }
        IReadOnlyDictionary<string, ModDef> Supports { get; }
        IReadOnlyDictionary<string, AbilityOrbDef> AbilityOrbs { get; }
        IReadOnlyDictionary<string, SupportOrbDef> SupportOrbs { get; }
        IReadOnlyDictionary<string, PassiveDef> Passives { get; }
        IReadOnlyDictionary<string, ItemDef> Items { get; }
        IReadOnlyDictionary<string, HeroDef> Heroes { get; }
        IReadOnlyDictionary<string, EnemyDef> Enemies { get; }
    }
}
