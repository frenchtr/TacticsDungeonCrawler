using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Conditions;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Authored catalog bundle. Create injects ScriptableObject templates into a Domain catalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Game Catalog")]
    public sealed class GameCatalogAsset : ScriptableObject
    {
        [Header("Templates")]
        [FormerlySerializedAs("actors")]
        [SerializeField] private CharacterTemplate[] characters;
        [SerializeField] private AbilityTemplate[] abilities;
        [SerializeField] private ItemTemplate[] items;
        [FormerlySerializedAs("statuses")]
        [SerializeField] private ConditionTemplate[] conditions;
        [SerializeField] private EncounterTemplate[] encounters;
        [SerializeField] private PassiveTemplate[] passives;
        [SerializeField] private EffectTemplate[] effects;

        public GameCatalog Create()
        {
            return GameCatalog.FromTemplates(this.CreateTemplateSet());
        }

        public CatalogTemplateSet CreateTemplateSet()
        {
            return new CatalogTemplateSet(
                CopyCharacters(),
                CopyAbilities(),
                CopyItems(),
                CopyConditions(),
                CopyEncounters(),
                CopyPassives(),
                CopyEffects());
        }

        public void SetData(
            CharacterTemplate[] characterTemplates,
            AbilityTemplate[] abilityTemplates,
            ItemTemplate[] itemTemplates,
            ConditionTemplate[] conditionTemplates,
            EncounterTemplate[] encounterTemplates,
            PassiveTemplate[] passiveTemplates,
            EffectTemplate[] effectTemplates)
        {
            this.characters = characterTemplates ?? Array.Empty<CharacterTemplate>();
            this.abilities = abilityTemplates ?? Array.Empty<AbilityTemplate>();
            this.items = itemTemplates ?? Array.Empty<ItemTemplate>();
            this.conditions = conditionTemplates ?? Array.Empty<ConditionTemplate>();
            this.encounters = encounterTemplates ?? Array.Empty<EncounterTemplate>();
            this.passives = passiveTemplates ?? Array.Empty<PassiveTemplate>();
            this.effects = effectTemplates ?? Array.Empty<EffectTemplate>();
        }

        private IReadOnlyList<ICharacterTemplate> CopyCharacters()
        {
            return Copy(this.characters);
        }

        private IReadOnlyList<IAbilityTemplate> CopyAbilities()
        {
            return Copy(this.abilities);
        }

        private IReadOnlyList<IItemTemplate> CopyItems()
        {
            return Copy(this.items);
        }

        private IReadOnlyList<IConditionTemplate> CopyConditions()
        {
            return Copy(this.conditions);
        }

        private IReadOnlyList<IEncounterTemplate> CopyEncounters()
        {
            return Copy(this.encounters);
        }

        private IReadOnlyList<IPassiveTemplate> CopyPassives()
        {
            return Copy(this.passives);
        }

        private IReadOnlyList<IEffectTemplate> CopyEffects()
        {
            return Copy(this.effects);
        }

        private static IReadOnlyList<TTemplate> Copy<TTemplate>(TTemplate[] source)
            where TTemplate : class
        {
            var list = new List<TTemplate>();
            if (source == null)
            {
                return list;
            }

            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] != null)
                {
                    list.Add(source[i]);
                }
            }

            return list;
        }
    }
}
