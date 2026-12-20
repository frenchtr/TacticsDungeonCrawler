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
    /// Injected content root for authored combat templates.
    /// </summary>
    public interface IGameCatalog
    {
        IReadOnlyList<IActorTemplate> ActorTemplates { get; }
        IReadOnlyList<IAbilityTemplate> AbilityTemplates { get; }
        IReadOnlyList<IItemTemplate> ItemTemplates { get; }
        IReadOnlyList<IStatusTemplate> StatusTemplates { get; }
        IReadOnlyList<IEncounterTemplate> EncounterTemplates { get; }
        IReadOnlyList<IPassiveTemplate> PassiveTemplates { get; }
        IReadOnlyList<IEffectTemplate> EffectTemplates { get; }
        IReadOnlyList<IAbilityModifierTemplate> ModifierTemplates { get; }
        IAbilityTemplate AttackAbility { get; }
        IAbilityTemplate DefendAbility { get; }
        IReadOnlyList<IActorTemplate> Slice3Heroes { get; }
        IReadOnlyList<IActorTemplate> Slice4Heroes { get; }
        IReadOnlyList<IItemTemplate> VictoryEquipment { get; }
        IReadOnlyList<IPassiveTemplate> VictoryPassives { get; }
        IReadOnlyList<IItemTemplate> DefeatEquipment { get; }
        IReadOnlyList<IPassiveTemplate> DefeatPassives { get; }

        bool Contains(IItemTemplate item);
        bool Contains(IPassiveTemplate passive);
        bool Contains(IActorTemplate actor);
        bool Contains(IEncounterTemplate encounter);
        IAbilityModifierTemplate ModifierFor(IItemTemplate support);
    }
}
