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
    /// Catalog of authored combat content, indexed by template id.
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
        IReadOnlyDictionary<string, IAbilityModifierTemplate> ModifierTemplates { get; }
    }
}
