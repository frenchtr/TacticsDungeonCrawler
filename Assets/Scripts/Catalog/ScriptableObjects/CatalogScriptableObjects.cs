using TacticsDungeonCrawler.Domain.Catalog;
using UnityEngine;

namespace TacticsDungeonCrawler.Catalog.ScriptableObjects
{
    /// <summary>Optional Unity authoring wrappers — runtime MVP uses <see cref="MvpCatalog"/>.</summary>
    [CreateAssetMenu(menuName = "TDC/Ability Definition")]
    public sealed class AbilityDefinitionAsset : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public int ApCost = 2;
        public int Range = 1;
        public AbilityShape Shape = AbilityShape.MeleeAdjacent;
        public AbilityEffectKind Effect = AbilityEffectKind.Damage;
        public int Power = 10;
        public int StatusDuration;

        public AbilityDefinition ToDefinition() =>
            new AbilityDefinition(Id, DisplayName, ApCost, Range, Shape, Effect, Power, StatusDuration);
    }

    [CreateAssetMenu(menuName = "TDC/Orb Definition")]
    public sealed class OrbDefinitionAsset : ScriptableObject
    {
        public OrbKind Kind;
        public string DisplayName;
        [TextArea] public string Description;

        public OrbDefinition ToDefinition() => new OrbDefinition(Kind, DisplayName, Description);
    }

    [CreateAssetMenu(menuName = "TDC/Item Definition")]
    public sealed class ItemDefinitionAsset : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public ItemSlot Slot;
        public Rarity Rarity;
        public int BonusPower;
        public int BonusMaxHp;
        public int BonusArmor;
        public int ShopPrice;

        public ItemDefinition ToDefinition() =>
            new ItemDefinition(Id, DisplayName, Slot, Rarity, BonusPower, BonusMaxHp, BonusArmor, ShopPrice);
    }

    [CreateAssetMenu(menuName = "TDC/Enemy Definition")]
    public sealed class EnemyDefinitionAsset : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public int MaxHp = 12;
        public int Speed = 6;
        public int MaxAp = 3;
        public int AttackPower = 4;
        public int AttackRange = 1;
        public bool IsBoss;

        public EnemyDefinition ToDefinition() =>
            new EnemyDefinition(Id, DisplayName, MaxHp, Speed, MaxAp, AttackPower, AttackRange, IsBoss);
    }

    [CreateAssetMenu(menuName = "TDC/Hero Definition")]
    public sealed class HeroDefinitionAsset : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public string Role;
        public int MaxHp = 30;
        public int Speed = 8;
        public int MaxAp = 4;
        public int BasicAttackPower = 5;
        public string[] AbilityIds;

        public HeroDefinition ToDefinition() =>
            new HeroDefinition(Id, DisplayName, Role, MaxHp, Speed, MaxAp, BasicAttackPower, AbilityIds);
    }
}
