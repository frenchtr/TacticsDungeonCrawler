#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TacticsDungeon.Domain.Catalog.Editor
{
    /// <summary>
    /// Seeds ScriptableObject catalog assets from <see cref="MvpCatalogData"/>.
    /// Menu: TacticsDungeon/Catalog/Build MVP Catalog Assets
    /// </summary>
    public static class MvpCatalogAssetBuilder
    {
        const string Root = "Assets/Catalog";

        [MenuItem("TacticsDungeon/Catalog/Build MVP Catalog Assets")]
        public static void Build()
        {
            EnsureFolders();

            var basicAttack = WriteAbility(MvpCatalogData.GetAbility(CatalogIds.Abilities.BasicAttack));
            foreach (var ability in MvpCatalogData.Abilities)
            {
                if (!ability.IsBasicAttack)
                    WriteAbility(ability);
            }

            foreach (var orb in MvpCatalogData.Orbs)
                WriteOrb(orb);

            var items = new System.Collections.Generic.Dictionary<string, ItemDef>();
            foreach (var item in MvpCatalogData.Items)
                items[item.Id] = WriteItem(item);

            foreach (var enemy in MvpCatalogData.Enemies)
            {
                var loot = new ItemDef[enemy.LootItemIds.Length];
                for (var i = 0; i < enemy.LootItemIds.Length; i++)
                    loot[i] = items[enemy.LootItemIds[i]];
                WriteEnemy(enemy, loot);
            }

            foreach (var hero in MvpCatalogData.Heroes)
            {
                var abilities = new AbilityDef[hero.AbilityIds.Length];
                for (var i = 0; i < hero.AbilityIds.Length; i++)
                    abilities[i] = AssetDatabase.LoadAssetAtPath<AbilityDef>(AbilityPath(hero.AbilityIds[i]));
                WriteHero(hero, basicAttack, abilities);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("MVP catalog assets built under Assets/Catalog.");
        }

        static AbilityDef WriteAbility(MvpCatalogData.AbilityData data)
        {
            var path = AbilityPath(data.Id);
            var asset = LoadOrCreate<AbilityDef>(path);
            asset.EditorBind(
                data.Id,
                data.DisplayName,
                data.DisplayName,
                data.ActionPointCost,
                data.Power,
                data.Range,
                data.TargetKind,
                data.IsBasicAttack);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static OrbDef WriteOrb(MvpCatalogData.OrbData data)
        {
            var path = $"{Root}/Orbs/{FileName(data.Id)}.asset";
            var asset = LoadOrCreate<OrbDef>(path);
            asset.EditorBind(data.Id, data.DisplayName, data.DisplayName, data.EffectKind, data.Magnitude);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static ItemDef WriteItem(MvpCatalogData.ItemData data)
        {
            var path = $"{Root}/Items/{FileName(data.Id)}.asset";
            var asset = LoadOrCreate<ItemDef>(path);
            asset.EditorBind(data.Id, data.DisplayName, data.DisplayName, data.Rarity, data.GoldValue);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static EnemyDef WriteEnemy(MvpCatalogData.EnemyData data, ItemDef[] loot)
        {
            var path = $"{Root}/Enemies/{FileName(data.Id)}.asset";
            var asset = LoadOrCreate<EnemyDef>(path);
            asset.EditorBind(
                data.Id,
                data.DisplayName,
                data.MaxHitPoints,
                data.MaxActionPoints,
                data.Initiative,
                data.Power,
                data.IsBoss,
                data.LootGold,
                loot);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static HeroDef WriteHero(MvpCatalogData.HeroData data, AbilityDef basic, AbilityDef[] abilities)
        {
            var path = $"{Root}/Heroes/{FileName(data.Id)}.asset";
            var asset = LoadOrCreate<HeroDef>(path);
            asset.EditorBind(
                data.Id,
                data.DisplayName,
                data.MaxHitPoints,
                data.MaxActionPoints,
                data.Initiative,
                basic,
                abilities);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static string AbilityPath(string id) => $"{Root}/Abilities/{FileName(id)}.asset";

        static string FileName(string id) => id.Replace('.', '_');

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void EnsureFolders()
        {
            EnsureFolder("Assets", "Catalog");
            EnsureFolder(Root, "Abilities");
            EnsureFolder(Root, "Orbs");
            EnsureFolder(Root, "Items");
            EnsureFolder(Root, "Enemies");
            EnsureFolder(Root, "Heroes");
        }

        static void EnsureFolder(string parent, string child)
        {
            var path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
