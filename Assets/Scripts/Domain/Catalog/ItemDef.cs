using TacticsDungeon.Domain.Shared;
using UnityEngine;

namespace TacticsDungeon.Domain.Catalog
{
    [CreateAssetMenu(fileName = "ItemDef", menuName = "TacticsDungeon/Catalog/Item Def")]
    public sealed class ItemDef : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField] [TextArea] string description;
        [SerializeField] Rarity rarity = Rarity.Common;
        [SerializeField] int goldValue = 10;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Rarity Rarity => rarity;
        public int GoldValue => goldValue;

#if UNITY_EDITOR
        public void EditorBind(string itemId, string name, string desc, Rarity itemRarity, int value)
        {
            id = itemId;
            displayName = name;
            description = desc;
            rarity = itemRarity;
            goldValue = value;
        }
#endif
    }
}
