using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Authored catalog bundle. Create copies template data into a Domain catalog for play.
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

        [Header("Legacy Orb Data")]
        [SerializeField] private SupportEntry[] supports;
        [SerializeField] private AbilityOrbDef[] abilityOrbs;
        [SerializeField] private SupportOrbDef[] supportOrbs;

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
                CopyEffects(),
                CopySupports(),
                CopyAbilityOrbs(),
                CopySupportOrbs());
        }

        public void SetData(
            ActorTemplate[] actorTemplates,
            AbilityTemplate[] abilityTemplates,
            ItemTemplate[] itemTemplates,
            StatusTemplate[] statusTemplates,
            EncounterTemplate[] encounterTemplates,
            PassiveTemplate[] passiveTemplates,
            EffectTemplate[] effectTemplates,
            SupportEntry[] supportEntries,
            AbilityOrbDef[] abilityOrbDefs,
            SupportOrbDef[] supportOrbDefs)
        {
            this.actors = actorTemplates ?? Array.Empty<ActorTemplate>();
            this.abilities = abilityTemplates ?? Array.Empty<AbilityTemplate>();
            this.items = itemTemplates ?? Array.Empty<ItemTemplate>();
            this.statuses = statusTemplates ?? Array.Empty<StatusTemplate>();
            this.encounters = encounterTemplates ?? Array.Empty<EncounterTemplate>();
            this.passives = passiveTemplates ?? Array.Empty<PassiveTemplate>();
            this.effects = effectTemplates ?? Array.Empty<EffectTemplate>();
            this.supports = supportEntries ?? Array.Empty<SupportEntry>();
            this.abilityOrbs = abilityOrbDefs ?? Array.Empty<AbilityOrbDef>();
            this.supportOrbs = supportOrbDefs ?? Array.Empty<SupportOrbDef>();
        }

        private IReadOnlyList<IActorTemplate> CopyActors()
        {
            var list = new List<IActorTemplate>();
            if (this.actors == null)
            {
                return list;
            }

            for (int i = 0; i < this.actors.Length; i++)
            {
                if (this.actors[i] != null)
                {
                    list.Add(this.actors[i].CreateDefinition());
                }
            }

            return list;
        }

        private IReadOnlyList<IAbilityTemplate> CopyAbilities()
        {
            var list = new List<IAbilityTemplate>();
            if (this.abilities == null)
            {
                return list;
            }

            for (int i = 0; i < this.abilities.Length; i++)
            {
                if (this.abilities[i] != null)
                {
                    list.Add(this.abilities[i].CreateDefinition());
                }
            }

            return list;
        }

        private IReadOnlyList<IItemTemplate> CopyItems()
        {
            var list = new List<IItemTemplate>();
            if (this.items == null)
            {
                return list;
            }

            for (int i = 0; i < this.items.Length; i++)
            {
                if (this.items[i] != null)
                {
                    list.Add(this.items[i].CreateDefinition());
                }
            }

            return list;
        }

        private IReadOnlyList<IStatusTemplate> CopyStatuses()
        {
            var list = new List<IStatusTemplate>();
            if (this.statuses == null)
            {
                return list;
            }

            for (int i = 0; i < this.statuses.Length; i++)
            {
                if (this.statuses[i] != null)
                {
                    list.Add(this.statuses[i].CreateDefinition());
                }
            }

            return list;
        }

        private IReadOnlyList<IEncounterTemplate> CopyEncounters()
        {
            var list = new List<IEncounterTemplate>();
            if (this.encounters == null)
            {
                return list;
            }

            for (int i = 0; i < this.encounters.Length; i++)
            {
                if (this.encounters[i] != null)
                {
                    list.Add(this.encounters[i].CreateDefinition());
                }
            }

            return list;
        }

        private IReadOnlyList<IPassiveTemplate> CopyPassives()
        {
            var list = new List<IPassiveTemplate>();
            if (this.passives == null)
            {
                return list;
            }

            for (int i = 0; i < this.passives.Length; i++)
            {
                if (this.passives[i] != null)
                {
                    list.Add(this.passives[i].CreateDefinition());
                }
            }

            return list;
        }

        private IReadOnlyList<IEffectTemplate> CopyEffects()
        {
            var list = new List<IEffectTemplate>();
            if (this.effects == null)
            {
                return list;
            }

            for (int i = 0; i < this.effects.Length; i++)
            {
                if (this.effects[i] != null)
                {
                    list.Add(this.effects[i].CreateDefinition());
                }
            }

            return list;
        }

        private Dictionary<string, ModDef> CopySupports()
        {
            var copy = new Dictionary<string, ModDef>();
            if (this.supports == null)
            {
                return copy;
            }

            for (int i = 0; i < this.supports.Length; i++)
            {
                SupportEntry entry = this.supports[i];
                if (entry == null || string.IsNullOrEmpty(entry.Id) || entry.Definition == null)
                {
                    continue;
                }

                copy[entry.Id] = CloneSupport(entry.Definition);
            }

            return copy;
        }

        private Dictionary<string, AbilityOrbDef> CopyAbilityOrbs()
        {
            var copy = new Dictionary<string, AbilityOrbDef>();
            if (this.abilityOrbs == null)
            {
                return copy;
            }

            for (int i = 0; i < this.abilityOrbs.Length; i++)
            {
                AbilityOrbDef orb = this.abilityOrbs[i];
                if (orb == null || string.IsNullOrEmpty(orb.id))
                {
                    continue;
                }

                copy[orb.id] = CloneAbilityOrb(orb);
            }

            return copy;
        }

        private Dictionary<string, SupportOrbDef> CopySupportOrbs()
        {
            var copy = new Dictionary<string, SupportOrbDef>();
            if (this.supportOrbs == null)
            {
                return copy;
            }

            for (int i = 0; i < this.supportOrbs.Length; i++)
            {
                SupportOrbDef orb = this.supportOrbs[i];
                if (orb == null || string.IsNullOrEmpty(orb.id))
                {
                    continue;
                }

                copy[orb.id] = CloneSupportOrb(orb);
            }

            return copy;
        }

        private static ModDef CloneSupport(ModDef source)
        {
            return new ModDef
            {
                name = source.name,
                desc = source.desc,
                requires = Copy(source.requires),
                ap = source.ap,
                range = source.range,
                aoe = source.aoe,
                projectiles = source.projectiles,
                duration = source.duration,
                damageMult = source.damageMult,
                addEffect = source.addEffect == null ? null : source.addEffect.Clone()
            };
        }

        private static AbilityOrbDef CloneAbilityOrb(AbilityOrbDef source)
        {
            return new AbilityOrbDef
            {
                id = source.id,
                name = source.name,
                desc = source.desc,
                abilityId = source.abilityId,
                maxSupports = source.maxSupports
            };
        }

        private static SupportOrbDef CloneSupportOrb(SupportOrbDef source)
        {
            return new SupportOrbDef
            {
                id = source.id,
                name = source.name,
                desc = source.desc,
                requiresAnyTag = Copy(source.requiresAnyTag),
                requiresAllTags = Copy(source.requiresAllTags),
                forbidsTags = Copy(source.forbidsTags),
                requiresArea = source.requiresArea,
                requiresDamage = source.requiresDamage,
                requiresHeal = source.requiresHeal,
                requiresPositiveRange = source.requiresPositiveRange,
                requiresRepeatableEffects = source.requiresRepeatableEffects,
                uniquePerAbility = source.uniquePerAbility,
                ap = source.ap,
                range = source.range,
                aoe = source.aoe,
                extraCasts = source.extraCasts,
                duration = source.duration,
                damageMult = source.damageMult,
                addEffect = source.addEffect == null ? null : source.addEffect.Clone()
            };
        }

        private static string[] Copy(string[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<string>();
            }

            var copy = new string[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        [Serializable]
        public sealed class SupportEntry
        {
            [SerializeField] private string id;
            [SerializeField] private ModDef definition;

            public string Id => this.id;
            public ModDef Definition => this.definition;

            public SupportEntry()
            {
            }

            public SupportEntry(string id, ModDef definition)
            {
                this.id = id ?? string.Empty;
                this.definition = definition;
            }
        }
    }
}
