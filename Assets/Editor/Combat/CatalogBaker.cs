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
            AbilityTemplate[] abilities = BakeAbilities(catalog, effects, art);
            ItemTemplate[] items = BakeItems(catalog, effects, art);
            StatusTemplate[] statuses = BakeStatuses(catalog, effects);
            PassiveTemplate[] passives = BakePassives(catalog, effects, art);
            ActorTemplate[] actors = BakeActors(catalog, art, unitPrefab);
            EncounterTemplate[] encounters = BakeEncounters(catalog);
            GameCatalogAsset catalogAsset = BakeCatalogAsset(catalog, actors, abilities, items, statuses, encounters, passives, effects);
            WireScene(catalogAsset);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Baked catalog assets from the current GameCatalog.");
        }

        private static Dictionary<string, EffectTemplate> BakeEffects(GameCatalog catalog)
        {
            var baked = new Dictionary<string, EffectTemplate>();
            foreach (var pair in catalog.EffectTemplates)
            {
                EffectDefinition definition = pair.Value.Definition;
                string path = EffectsFolder + "/" + Sanitize(definition.Id) + ".asset";
                EffectTemplate asset = LoadOrCreate<EffectTemplate>(path);
                asset.SetData(definition);
                EditorUtility.SetDirty(asset);
                baked[definition.Id] = asset;
            }

            return baked;
        }

        private static AbilityTemplate[] BakeAbilities(
            GameCatalog catalog,
            Dictionary<string, EffectTemplate> effects,
            HudArtCatalog art)
        {
            var baked = new List<AbilityTemplate>();
            foreach (var pair in catalog.AbilityTemplates)
            {
                AbilityDefinition definition = pair.Value.Definition;
                string path = AbilitiesFolder + "/" + Sanitize(definition.Id) + ".asset";
                AbilityTemplate asset = LoadOrCreate<AbilityTemplate>(path);
                Sprite icon = art != null ? art.AbilityIcon(definition.Id) : null;
                asset.SetData(definition, ResolveEffects(definition.Effects, effects), icon);
                EditorUtility.SetDirty(asset);
                baked.Add(asset);
            }

            return baked.ToArray();
        }

        private static ItemTemplate[] BakeItems(
            GameCatalog catalog,
            Dictionary<string, EffectTemplate> effects,
            HudArtCatalog art)
        {
            var baked = new List<ItemTemplate>();
            foreach (var pair in catalog.ItemTemplates)
            {
                ItemDefinition definition = pair.Value.Definition;
                string path = ItemsFolder + "/" + Sanitize(definition.Id) + ".asset";
                ItemTemplate asset = LoadOrCreate<ItemTemplate>(path);
                Sprite icon = art != null ? art.ItemIcon(definition.Id) : null;
                EffectTemplate perkEffect = definition.PerkEffect != null && effects.ContainsKey(definition.PerkEffect.Id)
                    ? effects[definition.PerkEffect.Id]
                    : null;
                asset.SetData(
                    definition,
                    perkEffect,
                    ResolveEffects(definition.PerkEffects, effects),
                    ResolveEffects(definition.UseEffects, effects),
                    icon);
                EditorUtility.SetDirty(asset);
                baked.Add(asset);
            }

            return baked.ToArray();
        }

        private static StatusTemplate[] BakeStatuses(GameCatalog catalog, Dictionary<string, EffectTemplate> effects)
        {
            var baked = new List<StatusTemplate>();
            foreach (var pair in catalog.StatusTemplates)
            {
                StatusDefinition definition = pair.Value.Definition;
                string path = StatusesFolder + "/" + Sanitize(definition.Id) + ".asset";
                StatusTemplate asset = LoadOrCreate<StatusTemplate>(path);
                EffectTemplate tickEffect = FindTickEffect(definition.Id, effects);
                asset.SetData(definition, tickEffect);
                EditorUtility.SetDirty(asset);
                baked.Add(asset);
            }

            return baked.ToArray();
        }

        private static PassiveTemplate[] BakePassives(
            GameCatalog catalog,
            Dictionary<string, EffectTemplate> effects,
            HudArtCatalog art)
        {
            var baked = new List<PassiveTemplate>();
            foreach (var pair in catalog.PassiveTemplates)
            {
                PassiveDefinition definition = pair.Value.Definition;
                string path = PassivesFolder + "/" + Sanitize(definition.Id) + ".asset";
                PassiveTemplate asset = LoadOrCreate<PassiveTemplate>(path);
                Sprite icon = art != null ? art.PassiveIcon(definition.Id) : null;
                asset.SetData(definition, FindPassiveEffects(definition.Id, effects), icon);
                EditorUtility.SetDirty(asset);
                baked.Add(asset);
            }

            return baked.ToArray();
        }

        private static ActorTemplate[] BakeActors(GameCatalog catalog, HudArtCatalog art, GameObject unitPrefab)
        {
            var baked = new List<ActorTemplate>();
            foreach (var pair in catalog.ActorTemplates)
            {
                ActorDefinition definition = pair.Value.Definition;
                string path = ActorsFolder + "/" + Sanitize(definition.Id) + ".asset";
                ActorTemplate asset = LoadOrCreate<ActorTemplate>(path);
                Texture2D portrait = art != null ? art.Portrait(definition.Id) : null;
                asset.SetData(definition, portrait, unitPrefab);
                EditorUtility.SetDirty(asset);
                baked.Add(asset);
            }

            return baked.ToArray();
        }

        private static EncounterTemplate[] BakeEncounters(GameCatalog catalog)
        {
            var baked = new List<EncounterTemplate>();
            foreach (var pair in catalog.EncounterTemplates)
            {
                EncounterDefinition definition = pair.Value.Definition;
                string path = EncountersFolder + "/" + Sanitize(definition.Id) + ".asset";
                EncounterTemplate asset = LoadOrCreate<EncounterTemplate>(path);
                asset.SetData(definition);
                EditorUtility.SetDirty(asset);
                baked.Add(asset);
            }

            return baked.ToArray();
        }

        private static GameCatalogAsset BakeCatalogAsset(
            GameCatalog catalog,
            ActorTemplate[] actors,
            AbilityTemplate[] abilities,
            ItemTemplate[] items,
            StatusTemplate[] statuses,
            EncounterTemplate[] encounters,
            PassiveTemplate[] passives,
            Dictionary<string, EffectTemplate> effects)
        {
            GameCatalogAsset asset = LoadOrCreate<GameCatalogAsset>(CatalogPath);
            var effectList = new List<EffectTemplate>(effects.Values);
            var supports = new List<GameCatalogAsset.SupportEntry>();
            foreach (var pair in catalog.Supports)
            {
                supports.Add(new GameCatalogAsset.SupportEntry(pair.Key, pair.Value));
            }

            var abilityOrbs = new List<AbilityOrbDef>();
            foreach (var pair in catalog.AbilityOrbs)
            {
                abilityOrbs.Add(pair.Value);
            }

            var supportOrbs = new List<SupportOrbDef>();
            foreach (var pair in catalog.SupportOrbs)
            {
                supportOrbs.Add(pair.Value);
            }

            asset.SetData(
                actors,
                abilities,
                items,
                statuses,
                encounters,
                passives,
                effectList.ToArray(),
                supports.ToArray(),
                abilityOrbs.ToArray(),
                supportOrbs.ToArray());
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void WireScene(GameCatalogAsset catalogAsset)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            CombatEncounter encounter = Object.FindFirstObjectByType<CombatEncounter>();
            if (encounter == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing CombatEncounter.");
            }

            var serialized = new SerializedObject(encounter);
            SerializedProperty property = serialized.FindProperty("catalogAsset");
            if (property == null)
            {
                throw new System.InvalidOperationException("CombatEncounter is missing a catalogAsset field.");
            }

            property.objectReferenceValue = catalogAsset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static EffectTemplate[] ResolveEffects(
            IReadOnlyList<EffectDefinition> definitions,
            Dictionary<string, EffectTemplate> effects)
        {
            if (definitions == null || definitions.Count == 0)
            {
                return System.Array.Empty<EffectTemplate>();
            }

            var resolved = new EffectTemplate[definitions.Count];
            for (int i = 0; i < definitions.Count; i++)
            {
                EffectDefinition definition = definitions[i];
                resolved[i] = definition != null && effects.ContainsKey(definition.Id) ? effects[definition.Id] : null;
            }

            return resolved;
        }

        private static EffectTemplate FindTickEffect(string statusId, Dictionary<string, EffectTemplate> effects)
        {
            foreach (var pair in effects)
            {
                EffectDefinition definition = pair.Value.Definition;
                if (definition.Kind == EffectKind.Damage && definition.StatusId == statusId)
                {
                    return pair.Value;
                }
            }

            return null;
        }

        private static EffectTemplate[] FindPassiveEffects(string passiveId, Dictionary<string, EffectTemplate> effects)
        {
            var matched = new List<EffectTemplate>();
            foreach (var pair in effects)
            {
                if (pair.Key.StartsWith(passiveId + ":"))
                {
                    matched.Add(pair.Value);
                }
            }

            return matched.ToArray();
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
