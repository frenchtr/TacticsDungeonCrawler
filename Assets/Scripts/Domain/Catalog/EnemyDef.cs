using UnityEngine;

namespace TacticsDungeon.Domain.Catalog
{
    [CreateAssetMenu(fileName = "EnemyDef", menuName = "TacticsDungeon/Catalog/Enemy Def")]
    public sealed class EnemyDef : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField] int maxHitPoints = 10;
        [SerializeField] int maxActionPoints = 2;
        [SerializeField] int initiative = 5;
        [SerializeField] int power = 2;
        [SerializeField] bool isBoss;
        [SerializeField] int lootGold = 5;
        [SerializeField] ItemDef[] lootTable = System.Array.Empty<ItemDef>();

        public string Id => id;
        public string DisplayName => displayName;
        public int MaxHitPoints => maxHitPoints;
        public int MaxActionPoints => maxActionPoints;
        public int Initiative => initiative;
        public int Power => power;
        public bool IsBoss => isBoss;
        public int LootGold => lootGold;
        public ItemDef[] LootTable => lootTable;

#if UNITY_EDITOR
        public void EditorBind(
            string enemyId,
            string name,
            int hp,
            int ap,
            int init,
            int atk,
            bool boss,
            int gold,
            ItemDef[] loot = null)
        {
            id = enemyId;
            displayName = name;
            maxHitPoints = hp;
            maxActionPoints = ap;
            initiative = init;
            power = atk;
            isBoss = boss;
            lootGold = gold;
            lootTable = loot ?? System.Array.Empty<ItemDef>();
        }
#endif
    }
}
