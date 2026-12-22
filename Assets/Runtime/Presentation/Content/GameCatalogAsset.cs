using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Town;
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
        [SerializeField] private EffectTemplate[] effects;
        [SerializeField] private CampsiteTemplate[] campsites;
        [SerializeField] private StartingStashItemData[] startingStash;
        [SerializeField] private string[] stopPoolSkirmishIds;
        [SerializeField] private string[] stopPoolCampsiteIds;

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
                CopyEffects(),
                null,
                CopyCampsites(),
                CopyStartingStash(),
                CopyIds(this.stopPoolSkirmishIds),
                CopyIds(this.stopPoolCampsiteIds));
        }

        public void SetData(
            CharacterTemplate[] characterTemplates,
            AbilityTemplate[] abilityTemplates,
            ItemTemplate[] itemTemplates,
            ConditionTemplate[] conditionTemplates,
            EncounterTemplate[] encounterTemplates,
            EffectTemplate[] effectTemplates)
        {
            this.SetData(
                characterTemplates,
                abilityTemplates,
                itemTemplates,
                conditionTemplates,
                encounterTemplates,
                effectTemplates,
                this.campsites,
                this.startingStash,
                this.stopPoolSkirmishIds,
                this.stopPoolCampsiteIds);
        }

        public void SetData(
            CharacterTemplate[] characterTemplates,
            AbilityTemplate[] abilityTemplates,
            ItemTemplate[] itemTemplates,
            ConditionTemplate[] conditionTemplates,
            EncounterTemplate[] encounterTemplates,
            EffectTemplate[] effectTemplates,
            CampsiteTemplate[] campsiteTemplates,
            StartingStashItemData[] startingStashItems,
            string[] poolSkirmishIds,
            string[] poolCampsiteIds)
        {
            this.characters = characterTemplates ?? Array.Empty<CharacterTemplate>();
            this.abilities = abilityTemplates ?? Array.Empty<AbilityTemplate>();
            this.items = itemTemplates ?? Array.Empty<ItemTemplate>();
            this.conditions = conditionTemplates ?? Array.Empty<ConditionTemplate>();
            this.encounters = encounterTemplates ?? Array.Empty<EncounterTemplate>();
            this.effects = effectTemplates ?? Array.Empty<EffectTemplate>();
            this.campsites = campsiteTemplates ?? Array.Empty<CampsiteTemplate>();
            this.startingStash = startingStashItems ?? Array.Empty<StartingStashItemData>();
            this.stopPoolSkirmishIds = poolSkirmishIds ?? Array.Empty<string>();
            this.stopPoolCampsiteIds = poolCampsiteIds ?? Array.Empty<string>();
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

        private IReadOnlyList<IEffectTemplate> CopyEffects()
        {
            return Copy(this.effects);
        }

        private IReadOnlyList<ICampsiteTemplate> CopyCampsites()
        {
            return Copy(this.campsites);
        }

        private IReadOnlyList<StartingStashItem> CopyStartingStash()
        {
            var list = new List<StartingStashItem>();
            if (this.startingStash == null)
            {
                return list;
            }

            for (int i = 0; i < this.startingStash.Length; i++)
            {
                StartingStashItemData entry = this.startingStash[i];
                if (entry != null && entry.Item != null)
                {
                    list.Add(new StartingStashItem(entry.Item, entry.Count));
                }
            }

            return list;
        }

        private static IReadOnlyList<string> CopyIds(string[] source)
        {
            var list = new List<string>();
            if (source == null)
            {
                return list;
            }

            for (int i = 0; i < source.Length; i++)
            {
                if (!string.IsNullOrEmpty(source[i]))
                {
                    list.Add(source[i]);
                }
            }

            return list;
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
