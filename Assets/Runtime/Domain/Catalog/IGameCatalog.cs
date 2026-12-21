using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Catalog
{
    /// <summary>
    /// Injected content root for authored combat templates.
    /// </summary>
    public interface IGameCatalog
    {
        IReadOnlyList<ICharacterTemplate> CharacterTemplates { get; }
        IReadOnlyList<IAbilityTemplate> AbilityTemplates { get; }
        IReadOnlyList<IItemTemplate> ItemTemplates { get; }
        IReadOnlyList<IConditionTemplate> ConditionTemplates { get; }
        IReadOnlyList<IEncounterTemplate> EncounterTemplates { get; }
        IReadOnlyList<IPassiveTemplate> PassiveTemplates { get; }
        IReadOnlyList<IEffectTemplate> EffectTemplates { get; }
        IReadOnlyList<IAbilityModifierTemplate> ModifierTemplates { get; }
        IAbilityTemplate AttackAbility { get; }
        IAbilityTemplate DefendAbility { get; }

        bool Contains(IItemTemplate item);
        bool Contains(IPassiveTemplate passive);
        bool Contains(ICharacterTemplate character);
        bool Contains(IEncounterTemplate encounter);
        IAbilityModifierTemplate ModifierFor(IItemTemplate support);
    }
}
