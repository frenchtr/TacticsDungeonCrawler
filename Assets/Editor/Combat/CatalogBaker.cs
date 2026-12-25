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
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Shell;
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
        private const string ContentFolder = "Assets/Runtime/Content";
        private const string CharactersFolder = ContentFolder + "/Characters";
        private const string AbilitiesFolder = ContentFolder + "/Abilities";
        private const string ItemsFolder = ContentFolder + "/Items";
        private const string ConditionsFolder = ContentFolder + "/Conditions";
        private const string EncountersFolder = ContentFolder + "/Encounters";
        private const string EffectsFolder = ContentFolder + "/Effects";
        private const string AdventureFolder = ContentFolder + "/Adventure";
        private const string CatalogPath = ContentFolder + "/GameCatalogAsset.asset";
        private const string ArtPath = "Assets/Runtime/Content/Hud/HudArtCatalog.asset";
        private const string CharacterPrefabPath = "Assets/Runtime/Content/Combat/Character.prefab";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tactics/Bake Catalog Assets")]
        public static void Bake()
        {
            EnsureFolder("Assets/Runtime", "Content");
            EnsureFolder(ContentFolder, "Characters");
            EnsureFolder(ContentFolder, "Abilities");
            EnsureFolder(ContentFolder, "Items");
            EnsureFolder(ContentFolder, "Conditions");
            EnsureFolder(ContentFolder, "Encounters");
            EnsureFolder(ContentFolder, "Effects");
            EnsureFolder(ContentFolder, "Adventure");

            var catalog = new GameCatalog();
            var art = AssetDatabase.LoadAssetAtPath<HudArtCatalog>(ArtPath);
            var characterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabPath);

            Dictionary<string, EffectTemplate> effects = BakeEffects(catalog);
            Dictionary<string, AbilityTemplate> abilities = BakeAbilities(catalog, effects, art);
            Dictionary<string, ItemTemplate> items = BakeItems(catalog, effects, art);
            Dictionary<string, ConditionTemplate> conditions = BakeConditions(catalog, effects);
            Dictionary<string, CharacterTemplate> characters = BakeCharacters(catalog, art, characterPrefab);
            Dictionary<string, EncounterTemplate> encounters = BakeEncounters(catalog);
            Dictionary<string, CampsiteTemplate> campsites = BakeCampsites(catalog);

            WireEffectConditions(catalog, effects, conditions);
            WireConditionGrants(catalog, conditions);
            WireItemLinks(catalog, items, abilities, conditions);
            WireCharacterLoadouts(catalog, characters, items, conditions, abilities);
            WireEncounterSpawns(catalog, encounters, characters);

            GameCatalogAsset catalogAsset = BakeCatalogAsset(
                ToArray(characters),
                ToArray(abilities),
                ToArray(items),
                ToArray(conditions),
                ToArray(encounters),
                ToArray(effects),
                ToArray(campsites),
                BakeStartingStash(catalog, items),
                StopPoolSkirmishIds(catalog),
                StopPoolCampsiteIds(catalog));
            WireScene(catalogAsset);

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

        private static Dictionary<string, ConditionTemplate> BakeConditions(GameCatalog catalog, Dictionary<string, EffectTemplate> effects)
        {
            var baked = new Dictionary<string, ConditionTemplate>();
            for (int i = 0; i < catalog.ConditionTemplates.Count; i++)
            {
                IConditionTemplate template = catalog.ConditionTemplates[i];
                string path = ConditionsFolder + "/" + Sanitize(template.Id) + ".asset";
                ConditionTemplate asset = LoadOrCreate<ConditionTemplate>(path);
                EffectTemplate tickEffect = FindTickEffect(catalog, template, effects);
                asset.SetData(template, tickEffect);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static Dictionary<string, CharacterTemplate> BakeCharacters(GameCatalog catalog, HudArtCatalog art, GameObject characterPrefab)
        {
            var baked = new Dictionary<string, CharacterTemplate>();
            for (int i = 0; i < catalog.CharacterTemplates.Count; i++)
            {
                ICharacterTemplate template = catalog.CharacterTemplates[i];
                string path = CharactersFolder + "/" + Sanitize(template.Id) + ".asset";
                CharacterTemplate asset = LoadOrCreate<CharacterTemplate>(path);
                string portraitId = template.Id;
                CatalogCharacterTemplate catalogCharacter = template as CatalogCharacterTemplate;
                if (catalogCharacter != null && !string.IsNullOrEmpty(catalogCharacter.PortraitKey))
                {
                    portraitId = catalogCharacter.PortraitKey;
                }

                Texture2D portrait = art != null ? art.Portrait(portraitId) : null;
                asset.SetData(template, portrait, characterPrefab);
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

        private static void WireEffectConditions(
            GameCatalog catalog,
            Dictionary<string, EffectTemplate> effects,
            Dictionary<string, ConditionTemplate> conditions)
        {
            for (int i = 0; i < catalog.EffectTemplates.Count; i++)
            {
                IEffectTemplate template = catalog.EffectTemplates[i];
                if (!effects.TryGetValue(template.Id, out EffectTemplate asset))
                {
                    continue;
                }

                ConditionTemplate condition = null;
                if (template.Condition != null)
                {
                    conditions.TryGetValue(template.Condition.Id, out condition);
                }

                asset.SetCondition(condition);
                EditorUtility.SetDirty(asset);
            }
        }

        private static void WireConditionGrants(
            GameCatalog catalog,
            Dictionary<string, ConditionTemplate> conditions)
        {
            for (int i = 0; i < catalog.ConditionTemplates.Count; i++)
            {
                IConditionTemplate template = catalog.ConditionTemplates[i];
                if (!conditions.TryGetValue(template.Id, out ConditionTemplate asset))
                {
                    continue;
                }

                asset.SetBonusVsConditions(ResolveConditions(template.BonusVsConditions, conditions));
                EditorUtility.SetDirty(asset);
            }
        }

        private static void WireItemLinks(
            GameCatalog catalog,
            Dictionary<string, ItemTemplate> items,
            Dictionary<string, AbilityTemplate> abilities,
            Dictionary<string, ConditionTemplate> conditions)
        {
            for (int i = 0; i < catalog.ItemTemplates.Count; i++)
            {
                IItemTemplate template = catalog.ItemTemplates[i];
                if (!items.TryGetValue(template.Id, out ItemTemplate asset))
                {
                    continue;
                }

                AbilityTemplate grantedAbility = null;
                if (template.GrantedAbility != null)
                {
                    abilities.TryGetValue(template.GrantedAbility.Id, out grantedAbility);
                }

                ConditionTemplate grantedCondition = null;
                if (template.GrantedCondition != null)
                {
                    conditions.TryGetValue(template.GrantedCondition.Id, out grantedCondition);
                }

                asset.SetOrbLinks(grantedAbility, grantedCondition);
                EditorUtility.SetDirty(asset);
            }
        }

        private static void WireCharacterLoadouts(
            GameCatalog catalog,
            Dictionary<string, CharacterTemplate> characters,
            Dictionary<string, ItemTemplate> items,
            Dictionary<string, ConditionTemplate> conditions,
            Dictionary<string, AbilityTemplate> abilities)
        {
            for (int i = 0; i < catalog.CharacterTemplates.Count; i++)
            {
                ICharacterTemplate template = catalog.CharacterTemplates[i];
                if (!characters.TryGetValue(template.Id, out CharacterTemplate asset))
                {
                    continue;
                }

                asset.SetLoadout(
                    ResolveItems(template.Equipment, items),
                    ResolveConditions(template.Conditions, conditions),
                    ResolveItems(template.StartingAbilityOrbs, items),
                    ResolveLoadouts(template.Abilities, abilities, items));
                EditorUtility.SetDirty(asset);
            }
        }

        private static void WireEncounterSpawns(
            GameCatalog catalog,
            Dictionary<string, EncounterTemplate> encounters,
            Dictionary<string, CharacterTemplate> characters)
        {
            for (int i = 0; i < catalog.EncounterTemplates.Count; i++)
            {
                IEncounterTemplate template = catalog.EncounterTemplates[i];
                if (!encounters.TryGetValue(template.Id, out EncounterTemplate asset))
                {
                    continue;
                }

                asset.SetSpawns(ResolveSpawns(template.PartyMembers, characters), ResolveSpawns(template.Enemies, characters));
                EditorUtility.SetDirty(asset);
            }
        }

        private static Dictionary<string, CampsiteTemplate> BakeCampsites(GameCatalog catalog)
        {
            var baked = new Dictionary<string, CampsiteTemplate>();
            for (int i = 0; i < catalog.CampsiteTemplates.Count; i++)
            {
                ICampsiteTemplate template = catalog.CampsiteTemplates[i];
                string path = AdventureFolder + "/" + Sanitize(template.Id) + ".asset";
                CampsiteTemplate asset = LoadOrCreate<CampsiteTemplate>(path);
                asset.SetData(template);
                EditorUtility.SetDirty(asset);
                baked[template.Id] = asset;
            }

            return baked;
        }

        private static StartingStashItemData[] BakeStartingStash(GameCatalog catalog, Dictionary<string, ItemTemplate> items)
        {
            var baked = new List<StartingStashItemData>();
            for (int i = 0; i < catalog.StartingStash.Count; i++)
            {
                StartingStashItem entry = catalog.StartingStash[i];
                if (entry == null || entry.Item == null || !items.TryGetValue(entry.Item.Id, out ItemTemplate item))
                {
                    continue;
                }

                baked.Add(new StartingStashItemData(item, entry.Count));
            }

            return baked.ToArray();
        }

        private static string[] StopPoolSkirmishIds(GameCatalog catalog)
        {
            var ids = new string[catalog.StopPool.Skirmishes.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = catalog.StopPool.Skirmishes[i] != null ? catalog.StopPool.Skirmishes[i].Id : string.Empty;
            }

            return ids;
        }

        private static string[] StopPoolCampsiteIds(GameCatalog catalog)
        {
            var ids = new string[catalog.StopPool.Campsites.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = catalog.StopPool.Campsites[i] != null ? catalog.StopPool.Campsites[i].Id : string.Empty;
            }

            return ids;
        }

        private static GameCatalogAsset BakeCatalogAsset(
            CharacterTemplate[] characters,
            AbilityTemplate[] abilities,
            ItemTemplate[] items,
            ConditionTemplate[] conditions,
            EncounterTemplate[] encounters,
            EffectTemplate[] effects,
            CampsiteTemplate[] campsites,
            StartingStashItemData[] startingStash,
            string[] stopPoolSkirmishIds,
            string[] stopPoolCampsiteIds)
        {
            GameCatalogAsset asset = LoadOrCreate<GameCatalogAsset>(CatalogPath);
            asset.SetData(
                characters,
                abilities,
                items,
                conditions,
                encounters,
                effects,
                campsites,
                startingStash,
                stopPoolSkirmishIds,
                stopPoolCampsiteIds);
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
            SerializedProperty catalogProperty = serialized.FindProperty("catalogAsset");
            if (catalogProperty == null)
            {
                throw new System.InvalidOperationException("CombatEncounter is missing a catalogAsset field.");
            }

            catalogProperty.objectReferenceValue = catalogAsset;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Tactics.Runtime.Presentation.Application application = Object.FindFirstObjectByType<Tactics.Runtime.Presentation.Application>();
            if (application == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing Application.");
            }

            var applicationSerialized = new SerializedObject(application);
            SerializedProperty applicationCatalog = applicationSerialized.FindProperty("catalogAsset");
            if (applicationCatalog == null)
            {
                throw new System.InvalidOperationException("Application is missing a catalogAsset field.");
            }

            applicationCatalog.objectReferenceValue = catalogAsset;
            applicationSerialized.ApplyModifiedPropertiesWithoutUndo();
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

        private static ConditionTemplate[] ResolveConditions(
            IConditionTemplate[] templates,
            Dictionary<string, ConditionTemplate> conditions)
        {
            if (templates == null || templates.Length == 0)
            {
                return System.Array.Empty<ConditionTemplate>();
            }

            var resolved = new ConditionTemplate[templates.Length];
            for (int i = 0; i < templates.Length; i++)
            {
                IConditionTemplate template = templates[i];
                resolved[i] = template != null && conditions.ContainsKey(template.Id) ? conditions[template.Id] : null;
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
            Dictionary<string, CharacterTemplate> characters)
        {
            if (spawns == null || spawns.Length == 0)
            {
                return System.Array.Empty<EncounterSpawnData>();
            }

            var resolved = new EncounterSpawnData[spawns.Length];
            for (int i = 0; i < spawns.Length; i++)
            {
                IEncounterSpawn spawn = spawns[i];
                CharacterTemplate character = null;
                if (spawn != null && spawn.Character != null)
                {
                    characters.TryGetValue(spawn.Character.Id, out character);
                }

                resolved[i] = new EncounterSpawnData(character, spawn != null ? spawn.X : 0, spawn != null ? spawn.Z : 0);
            }

            return resolved;
        }

        private static EffectTemplate FindTickEffect(
            GameCatalog catalog,
            IConditionTemplate condition,
            Dictionary<string, EffectTemplate> effects)
        {
            for (int i = 0; i < catalog.EffectTemplates.Count; i++)
            {
                IEffectTemplate template = catalog.EffectTemplates[i];
                if (template != null
                    && template.Kind == EffectKind.Damage
                    && template.Condition != null
                    && template.Condition.Id == condition.Id
                    && effects.ContainsKey(template.Id))
                {
                    return effects[template.Id];
                }
            }

            return null;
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
