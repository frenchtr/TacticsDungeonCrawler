using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Hud;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// One-shot migration that writes ScriptableObject templates from the current C# catalog.
    /// </summary>
    public static class CatalogBaker
    {
        private const string ContentFolder = "Assets/Runtime/Presentation/Content";
        private const string ActorsFolder = ContentFolder + "/Actors";
        private const string AbilitiesFolder = ContentFolder + "/Abilities";
        private const string ItemsFolder = ContentFolder + "/Items";
        private const string StatusesFolder = ContentFolder + "/Statuses";
        private const string EncountersFolder = ContentFolder + "/Encounters";
        private const string PassivesFolder = ContentFolder + "/Passives";
        private const string EffectsFolder = ContentFolder + "/Effects";
        private const string CatalogPath = ContentFolder + "/GameCatalogAsset.asset";
        private const string ArtPath = "Assets/Runtime/Presentation/CombatHud/HudArtCatalog.asset";
        private const string UnitPrefabPath = "Assets/Runtime/Presentation/Combat/Unit.prefab";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tactics/Bake Catalog Assets")]
        public static void Bake()
        {
            EnsureFolder("Assets/Runtime/Presentation", "Content");
            EnsureFolder(ContentFolder, "Actors");
            EnsureFolder(ContentFolder, "Abilities");
            EnsureFolder(ContentFolder, "Items");
            EnsureFolder(ContentFolder, "Statuses");
            EnsureFolder(ContentFolder, "Encounters");
            EnsureFolder(ContentFolder, "Passives");
            EnsureFolder(ContentFolder, "Effects");

            var catalog = new GameCatalog();
            var art = AssetDatabase.LoadAssetAtPath<HudArtCatalog>(ArtPath);
            var unitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UnitPrefabPath);

            Dictionary<string, EffectTemplate> effects = BakeEffects(catalog);
            Dictionary<string, AbilityTemplate> abilities = BakeAbilities(catalog, effects, art);
            Dictionary<string, ItemTemplate> items = BakeItems(catalog, effects, art);
            Dictionary<string, StatusTemplate> statuses = BakeStatuses(catalog, effects);
            Dictionary<string, PassiveTemplate> passives = BakePassives(catalog, effects, art);
            Dictionary<string, ActorTemplate> actors = BakeActors(catalog, art, unitPrefab);
            Dictionary<string, EncounterTemplate> encounters = BakeEncounters(catalog);

            WireEffectStatuses(catalog, effects, statuses);
            WireItemLinks(catalog, items, abilities, passives);
            WirePassiveStatuses(catalog, passives, statuses);
            WireActorLoadouts(catalog, actors, items, passives, abilities);
            WireEncounterSpawns(catalog, encounters, actors);

            GameCatalogAsset catalogAsset = BakeCatalogAsset(
                ToArray(actors),
                ToArray(abilities),
                ToArray(items),
                ToArray(statuses),
                ToArray(encounters),
                ToArray(passives),
                ToArray(effects));
            WireScene(catalogAsset, encounters);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Baked catalog assets from the current GameCatalog.");
        }

        private static Dictionary<string, EffectTemplate> BakeEffects(GameCatalog catalog)
        {
            var baked = new Dictionary<string, EffectTemplate>();
            for (int i = 0; i < catalog.EffectTemplates.Count; i++)
            {
                IEffectTemplate template = catalog.EffectTemplates[i];
                string path = EffectsFolder + "/" + Sanitize(template.Id) + ".asset";
                EffectTemplate asset = LoadOrCreate<EffectTemplate>(path);
                asset.SetData(template);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static Dictionary<string, AbilityTemplate> BakeAbilities(
            GameCatalog catalog,
            Dictionary<string, EffectTemplate> effects,
            HudArtCatalog art)
        {
            var baked = new Dictionary<string, AbilityTemplate>();
            for (int i = 0; i < catalog.AbilityTemplates.Count; i++)
            {
                IAbilityTemplate template = catalog.AbilityTemplates[i];
                string path = AbilitiesFolder + "/" + Sanitize(template.Id) + ".asset";
                AbilityTemplate asset = LoadOrCreate<AbilityTemplate>(path);
                Sprite icon = art != null ? art.AbilityIcon(template.Id) : null;
                asset.SetData(template, ResolveEffects(template.Effects, effects), icon);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static Dictionary<string, ItemTemplate> BakeItems(
            GameCatalog catalog,
            Dictionary<string, EffectTemplate> effects,
            HudArtCatalog art)
        {
            var baked = new Dictionary<string, ItemTemplate>();
            for (int i = 0; i < catalog.ItemTemplates.Count; i++)
            {
                IItemTemplate template = catalog.ItemTemplates[i];
                string path = ItemsFolder + "/" + Sanitize(template.Id) + ".asset";
                ItemTemplate asset = LoadOrCreate<ItemTemplate>(path);
                Sprite icon = art != null ? art.ItemIcon(template.Id) : null;
                EffectTemplate perkEffect = template.PerkEffect != null && effects.ContainsKey(template.PerkEffect.Id)
                    ? effects[template.PerkEffect.Id]
                    : null;
                asset.SetData(
                    template,
                    perkEffect,
                    ResolveEffects(template.PerkEffects, effects),
                    ResolveEffects(template.UseEffects, effects),
                    icon);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static Dictionary<string, StatusTemplate> BakeStatuses(GameCatalog catalog, Dictionary<string, EffectTemplate> effects)
        {
            var baked = new Dictionary<string, StatusTemplate>();
            for (int i = 0; i < catalog.StatusTemplates.Count; i++)
            {
                IStatusTemplate template = catalog.StatusTemplates[i];
                string path = StatusesFolder + "/" + Sanitize(template.Id) + ".asset";
                StatusTemplate asset = LoadOrCreate<StatusTemplate>(path);
                EffectTemplate tickEffect = FindTickEffect(catalog, template, effects);
                asset.SetData(template, tickEffect);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static Dictionary<string, PassiveTemplate> BakePassives(
            GameCatalog catalog,
            Dictionary<string, EffectTemplate> effects,
            HudArtCatalog art)
        {
            var baked = new Dictionary<string, PassiveTemplate>();
            for (int i = 0; i < catalog.PassiveTemplates.Count; i++)
            {
                IPassiveTemplate template = catalog.PassiveTemplates[i];
                string path = PassivesFolder + "/" + Sanitize(template.Id) + ".asset";
                PassiveTemplate asset = LoadOrCreate<PassiveTemplate>(path);
                Sprite icon = art != null ? art.PassiveIcon(template.Id) : null;
                asset.SetData(template, FindPassiveEffects(template.Id, effects), icon);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static Dictionary<string, ActorTemplate> BakeActors(GameCatalog catalog, HudArtCatalog art, GameObject unitPrefab)
        {
            var baked = new Dictionary<string, ActorTemplate>();
            for (int i = 0; i < catalog.ActorTemplates.Count; i++)
            {
                IActorTemplate template = catalog.ActorTemplates[i];
                string path = ActorsFolder + "/" + Sanitize(template.Id) + ".asset";
                ActorTemplate asset = LoadOrCreate<ActorTemplate>(path);
                Texture2D portrait = art != null ? art.Portrait(template.Id) : null;
                asset.SetData(template, portrait, unitPrefab);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static Dictionary<string, EncounterTemplate> BakeEncounters(GameCatalog catalog)
        {
            var baked = new Dictionary<string, EncounterTemplate>();
            for (int i = 0; i < catalog.EncounterTemplates.Count; i++)
            {
                IEncounterTemplate template = catalog.EncounterTemplates[i];
                string path = EncountersFolder + "/" + Sanitize(template.Id) + ".asset";
                EncounterTemplate asset = LoadOrCreate<EncounterTemplate>(path);
                asset.SetData(template);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static void WireEffectStatuses(
            GameCatalog catalog,
            Dictionary<string, EffectTemplate> effects,
            Dictionary<string, StatusTemplate> statuses)
        {
            for (int i = 0; i < catalog.EffectTemplates.Count; i++)
            {
                IEffectTemplate template = catalog.EffectTemplates[i];
                if (!effects.TryGetValue(template.Id, out EffectTemplate asset))
                {
                    continue;
                }

                StatusTemplate status = null;
                if (template.Status != null)
                {
                    statuses.TryGetValue(template.Status.Id, out status);
                }

                asset.SetStatus(status);
                EditorUtility.SetDirty(asset);
            }
        }

        private static void WireItemLinks(
            GameCatalog catalog,
            Dictionary<string, ItemTemplate> items,
            Dictionary<string, AbilityTemplate> abilities,
            Dictionary<string, PassiveTemplate> passives)
        {
            for (int i = 0; i < catalog.ItemTemplates.Count; i++)
            {
                IItemTemplate template = catalog.ItemTemplates[i];
                if (!items.TryGetValue(template.Id, out ItemTemplate asset))
                {
                    continue;
                }

                AbilityTemplate granted = null;
                if (template.GrantedAbility != null)
                {
                    abilities.TryGetValue(template.GrantedAbility.Id, out granted);
                }

                PassiveTemplate passive = null;
                if (template.Passive != null)
                {
                    passives.TryGetValue(template.Passive.Id, out passive);
                }

                asset.SetOrbLinks(granted, passive);
                EditorUtility.SetDirty(asset);
            }
        }

        private static void WirePassiveStatuses(
            GameCatalog catalog,
            Dictionary<string, PassiveTemplate> passives,
            Dictionary<string, StatusTemplate> statuses)
        {
            for (int i = 0; i < catalog.PassiveTemplates.Count; i++)
            {
                IPassiveTemplate template = catalog.PassiveTemplates[i];
                if (!passives.TryGetValue(template.Id, out PassiveTemplate asset))
                {
                    continue;
                }

                asset.SetBonusVsStatuses(ResolveStatuses(template.BonusVsStatuses, statuses));
                EditorUtility.SetDirty(asset);
            }
        }

        private static void WireActorLoadouts(
            GameCatalog catalog,
            Dictionary<string, ActorTemplate> actors,
            Dictionary<string, ItemTemplate> items,
            Dictionary<string, PassiveTemplate> passives,
            Dictionary<string, AbilityTemplate> abilities)
        {
            for (int i = 0; i < catalog.ActorTemplates.Count; i++)
            {
                IActorTemplate template = catalog.ActorTemplates[i];
                if (!actors.TryGetValue(template.Id, out ActorTemplate asset))
                {
                    continue;
                }

                asset.SetLoadout(
                    ResolveItems(template.Equipment, items),
                    ResolvePassives(template.Passives, passives),
                    ResolveItems(template.StartingAbilityOrbs, items),
                    ResolveLoadouts(template.Abilities, abilities, items));
                EditorUtility.SetDirty(asset);
            }
        }

        private static void WireEncounterSpawns(
            GameCatalog catalog,
            Dictionary<string, EncounterTemplate> encounters,
            Dictionary<string, ActorTemplate> actors)
        {
            for (int i = 0; i < catalog.EncounterTemplates.Count; i++)
            {
                IEncounterTemplate template = catalog.EncounterTemplates[i];
                if (!encounters.TryGetValue(template.Id, out EncounterTemplate asset))
                {
                    continue;
                }

                asset.SetSpawns(ResolveSpawns(template.Heroes, actors), ResolveSpawns(template.Enemies, actors));
                EditorUtility.SetDirty(asset);
            }
        }

        private static GameCatalogAsset BakeCatalogAsset(
            ActorTemplate[] actors,
            AbilityTemplate[] abilities,
            ItemTemplate[] items,
            StatusTemplate[] statuses,
            EncounterTemplate[] encounters,
            PassiveTemplate[] passives,
            EffectTemplate[] effects)
        {
            GameCatalogAsset asset = LoadOrCreate<GameCatalogAsset>(CatalogPath);
            asset.SetData(actors, abilities, items, statuses, encounters, passives, effects);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void WireScene(GameCatalogAsset catalogAsset, Dictionary<string, EncounterTemplate> encounters)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            if (encounter == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing CombatEncounter.");
            }

            var serialized = new SerializedObject(encounter);
            SerializedProperty catalogProperty = serialized.FindProperty("catalogAsset");
            if (catalogProperty == null)
            {
                throw new System.InvalidOperationException("CombatEncounter is missing a catalogAsset field.");
            }

            catalogProperty.objectReferenceValue = catalogAsset;
            SerializedProperty encounterProperty = serialized.FindProperty("encounter");
            if (encounterProperty != null && encounters.TryGetValue("slice1", out EncounterTemplate slice1))
            {
                encounterProperty.objectReferenceValue = slice1;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static EffectTemplate[] ResolveEffects(
            IReadOnlyList<IEffectTemplate> templates,
            Dictionary<string, EffectTemplate> effects)
        {
            if (templates == null || templates.Count == 0)
            {
                return System.Array.Empty<EffectTemplate>();
            }

            var resolved = new EffectTemplate[templates.Count];
            for (int i = 0; i < templates.Count; i++)
            {
                IEffectTemplate template = templates[i];
                resolved[i] = template != null && effects.ContainsKey(template.Id) ? effects[template.Id] : null;
            }

            return resolved;
        }

        private static StatusTemplate[] ResolveStatuses(
            IStatusTemplate[] templates,
            Dictionary<string, StatusTemplate> statuses)
        {
            if (templates == null || templates.Length == 0)
            {
                return System.Array.Empty<StatusTemplate>();
            }

            var resolved = new StatusTemplate[templates.Length];
            for (int i = 0; i < templates.Length; i++)
            {
                IStatusTemplate template = templates[i];
                resolved[i] = template != null && statuses.ContainsKey(template.Id) ? statuses[template.Id] : null;
            }

            return resolved;
        }

        private static ItemTemplate[] ResolveItems(
            IItemTemplate[] templates,
            Dictionary<string, ItemTemplate> items)
        {
            if (templates == null || templates.Length == 0)
            {
                return System.Array.Empty<ItemTemplate>();
            }

            var resolved = new ItemTemplate[templates.Length];
            for (int i = 0; i < templates.Length; i++)
            {
                IItemTemplate template = templates[i];
                resolved[i] = template != null && items.ContainsKey(template.Id) ? items[template.Id] : null;
            }

            return resolved;
        }

        private static PassiveTemplate[] ResolvePassives(
            IPassiveTemplate[] templates,
            Dictionary<string, PassiveTemplate> passives)
        {
            if (templates == null || templates.Length == 0)
            {
                return System.Array.Empty<PassiveTemplate>();
            }

            var resolved = new PassiveTemplate[templates.Length];
            for (int i = 0; i < templates.Length; i++)
            {
                IPassiveTemplate template = templates[i];
                resolved[i] = template != null && passives.ContainsKey(template.Id) ? passives[template.Id] : null;
            }

            return resolved;
        }

        private static AbilityLoadoutData[] ResolveLoadouts(
            IAbilityLoadout[] loadouts,
            Dictionary<string, AbilityTemplate> abilities,
            Dictionary<string, ItemTemplate> items)
        {
            if (loadouts == null || loadouts.Length == 0)
            {
                return System.Array.Empty<AbilityLoadoutData>();
            }

            var resolved = new AbilityLoadoutData[loadouts.Length];
            for (int i = 0; i < loadouts.Length; i++)
            {
                IAbilityLoadout loadout = loadouts[i];
                AbilityTemplate ability = null;
                if (loadout != null && loadout.Ability != null)
                {
                    abilities.TryGetValue(loadout.Ability.Id, out ability);
                }

                resolved[i] = new AbilityLoadoutData(ability, ResolveItems(loadout != null ? loadout.Supports : null, items));
            }

            return resolved;
        }

        private static EncounterSpawnData[] ResolveSpawns(
            IEncounterSpawn[] spawns,
            Dictionary<string, ActorTemplate> actors)
        {
            if (spawns == null || spawns.Length == 0)
            {
                return System.Array.Empty<EncounterSpawnData>();
            }

            var resolved = new EncounterSpawnData[spawns.Length];
            for (int i = 0; i < spawns.Length; i++)
            {
                IEncounterSpawn spawn = spawns[i];
                ActorTemplate actor = null;
                if (spawn != null && spawn.Actor != null)
                {
                    actors.TryGetValue(spawn.Actor.Id, out actor);
                }

                resolved[i] = new EncounterSpawnData(actor, spawn != null ? spawn.X : 0, spawn != null ? spawn.Z : 0);
            }

            return resolved;
        }

        private static EffectTemplate FindTickEffect(
            GameCatalog catalog,
            IStatusTemplate status,
            Dictionary<string, EffectTemplate> effects)
        {
            for (int i = 0; i < catalog.EffectTemplates.Count; i++)
            {
                IEffectTemplate template = catalog.EffectTemplates[i];
                if (template != null
                    && template.Kind == EffectKind.Damage
                    && template.Status != null
                    && template.Status.Id == status.Id
                    && effects.ContainsKey(template.Id))
                {
                    return effects[template.Id];
                }
            }

            return null;
        }

        private static EffectTemplate[] FindPassiveEffects(string passiveId, Dictionary<string, EffectTemplate> effects)
        {
            var matched = new List<EffectTemplate>();
            foreach (KeyValuePair<string, EffectTemplate> pair in effects)
            {
                if (pair.Key.StartsWith(passiveId + ":"))
                {
                    matched.Add(pair.Value);
                }
            }

            return matched.ToArray();
        }

        private static TAsset[] ToArray<TAsset>(Dictionary<string, TAsset> baked)
        {
            var list = new List<TAsset>(baked.Values);
            return list.ToArray();
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static string Sanitize(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return "unnamed";
            }

            return id.Replace(":", "_").Replace("/", "_").Replace("\\", "_");
        }
    }
}
