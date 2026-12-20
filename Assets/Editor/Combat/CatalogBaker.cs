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
                IEffectTemplate template = pair.Value;
                string path = EffectsFolder + "/" + Sanitize(template.Id) + ".asset";
                EffectTemplate asset = LoadOrCreate<EffectTemplate>(path);
                asset.SetData(template);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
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
                IAbilityTemplate template = pair.Value;
                string path = AbilitiesFolder + "/" + Sanitize(template.Id) + ".asset";
                AbilityTemplate asset = LoadOrCreate<AbilityTemplate>(path);
                Sprite icon = art != null ? art.AbilityIcon(template.Id) : null;
                asset.SetData(template, ResolveEffects(template.Effects, effects), icon);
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
                IItemTemplate template = pair.Value;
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
                baked.Add(asset);
            }

            return baked.ToArray();
        }

        private static StatusTemplate[] BakeStatuses(GameCatalog catalog, Dictionary<string, EffectTemplate> effects)
        {
            var baked = new List<StatusTemplate>();
            foreach (var pair in catalog.StatusTemplates)
            {
                IStatusTemplate template = pair.Value;
                string path = StatusesFolder + "/" + Sanitize(template.Id) + ".asset";
                StatusTemplate asset = LoadOrCreate<StatusTemplate>(path);
                EffectTemplate tickEffect = FindTickEffect(template.Id, effects);
                asset.SetData(template, tickEffect);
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
                IPassiveTemplate template = pair.Value;
                string path = PassivesFolder + "/" + Sanitize(template.Id) + ".asset";
                PassiveTemplate asset = LoadOrCreate<PassiveTemplate>(path);
                Sprite icon = art != null ? art.PassiveIcon(template.Id) : null;
                asset.SetData(template, FindPassiveEffects(template.Id, effects), icon);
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
                IActorTemplate template = pair.Value;
                string path = ActorsFolder + "/" + Sanitize(template.Id) + ".asset";
                ActorTemplate asset = LoadOrCreate<ActorTemplate>(path);
                Texture2D portrait = art != null ? art.Portrait(template.Id) : null;
                asset.SetData(template, portrait, unitPrefab);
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
                IEncounterTemplate template = pair.Value;
                string path = EncountersFolder + "/" + Sanitize(template.Id) + ".asset";
                EncounterTemplate asset = LoadOrCreate<EncounterTemplate>(path);
                asset.SetData(template);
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
            asset.SetData(
                actors,
                abilities,
                items,
                statuses,
                encounters,
                passives,
                effectList.ToArray());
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

        private static EffectTemplate FindTickEffect(string statusId, Dictionary<string, EffectTemplate> effects)
        {
            foreach (var pair in effects)
            {
                IEffectTemplate template = pair.Value;
                if (template.Kind == EffectKind.Damage && template.StatusId == statusId)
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
