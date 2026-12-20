using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Authored catalog bundle. Create injects ScriptableObject templates into a Domain catalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Game Catalog")]
    public sealed class GameCatalogAsset : ScriptableObject
    {
        [Header("Templates")]
        [SerializeField] private ActorTemplate[] actors;
        [SerializeField] private AbilityTemplate[] abilities;
        [SerializeField] private ItemTemplate[] items;
        [SerializeField] private StatusTemplate[] statuses;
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
                CopyActors(),
                CopyAbilities(),
                CopyItems(),
                CopyStatuses(),
                CopyEncounters(),
                CopyPassives(),
                CopyEffects());
        }

        public void SetData(
            ActorTemplate[] actorTemplates,
            AbilityTemplate[] abilityTemplates,
            ItemTemplate[] itemTemplates,
            StatusTemplate[] statusTemplates,
            EncounterTemplate[] encounterTemplates,
            PassiveTemplate[] passiveTemplates,
            EffectTemplate[] effectTemplates)
        {
            this.actors = actorTemplates ?? Array.Empty<ActorTemplate>();
            this.abilities = abilityTemplates ?? Array.Empty<AbilityTemplate>();
            this.items = itemTemplates ?? Array.Empty<ItemTemplate>();
            this.statuses = statusTemplates ?? Array.Empty<StatusTemplate>();
            this.encounters = encounterTemplates ?? Array.Empty<EncounterTemplate>();
            this.passives = passiveTemplates ?? Array.Empty<PassiveTemplate>();
            this.effects = effectTemplates ?? Array.Empty<EffectTemplate>();
        }

        private IReadOnlyList<IActorTemplate> CopyActors()
        {
            return Copy(this.actors);
        }

        private IReadOnlyList<IAbilityTemplate> CopyAbilities()
        {
            return Copy(this.abilities);
        }

        private IReadOnlyList<IItemTemplate> CopyItems()
        {
            return Copy(this.items);
        }

        private IReadOnlyList<IStatusTemplate> CopyStatuses()
        {
            return Copy(this.statuses);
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
