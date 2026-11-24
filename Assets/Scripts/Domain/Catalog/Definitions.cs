using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Catalog
{
    public sealed class AbilityDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int ApCost { get; }
        public int Range { get; }
        public AbilityShape Shape { get; }
        public AbilityEffectKind Effect { get; }
        public int Power { get; }
        public int StatusDuration { get; }

        public AbilityDefinition(
            string id,
            string displayName,
            int apCost,
            int range,
            AbilityShape shape,
            AbilityEffectKind effect,
            int power,
            int statusDuration = 0)
        {
            Id = id;
            DisplayName = displayName;
            ApCost = apCost;
            Range = range;
            Shape = shape;
            Effect = effect;
            Power = power;
            StatusDuration = statusDuration;
        }
    }

    public sealed class OrbDefinition
    {
        public OrbKind Kind { get; }
        public string DisplayName { get; }
        public string Description { get; }

        public OrbDefinition(OrbKind kind, string displayName, string description)
        {
            Kind = kind;
            DisplayName = displayName;
            Description = description;
        }
    }

    public sealed class ItemDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public ItemSlot Slot { get; }
        public Rarity Rarity { get; }
        public int BonusPower { get; }
        public int BonusMaxHp { get; }
        public int BonusArmor { get; }
        public int ShopPrice { get; }

        public ItemDefinition(
            string id,
            string displayName,
            ItemSlot slot,
            Rarity rarity,
            int bonusPower,
            int bonusMaxHp,
            int bonusArmor,
            int shopPrice)
        {
            Id = id;
            DisplayName = displayName;
            Slot = slot;
            Rarity = rarity;
            BonusPower = bonusPower;
            BonusMaxHp = bonusMaxHp;
            BonusArmor = bonusArmor;
            ShopPrice = shopPrice;
        }
    }

    public sealed class EnemyDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int MaxHp { get; }
        public int Speed { get; }
        public int MaxAp { get; }
        public int AttackPower { get; }
        public int AttackRange { get; }
        public bool IsBoss { get; }

        public EnemyDefinition(
            string id,
            string displayName,
            int maxHp,
            int speed,
            int maxAp,
            int attackPower,
            int attackRange,
            bool isBoss = false)
        {
            Id = id;
            DisplayName = displayName;
            MaxHp = maxHp;
            Speed = speed;
            MaxAp = maxAp;
            AttackPower = attackPower;
            AttackRange = attackRange;
            IsBoss = isBoss;
        }
    }

    public sealed class HeroDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Role { get; }
        public int MaxHp { get; }
        public int Speed { get; }
        public int MaxAp { get; }
        public int BasicAttackPower { get; }
        public IReadOnlyList<string> AbilityIds { get; }

        public HeroDefinition(
            string id,
            string displayName,
            string role,
            int maxHp,
            int speed,
            int maxAp,
            int basicAttackPower,
            IReadOnlyList<string> abilityIds)
        {
            Id = id;
            DisplayName = displayName;
            Role = role;
            MaxHp = maxHp;
            Speed = speed;
            MaxAp = maxAp;
            BasicAttackPower = basicAttackPower;
            AbilityIds = abilityIds;
        }
    }

    public sealed class ConsumableDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int HealAmount { get; }
        public int ShopPrice { get; }

        public ConsumableDefinition(string id, string displayName, int healAmount, int shopPrice)
        {
            Id = id;
            DisplayName = displayName;
            HealAmount = healAmount;
            ShopPrice = shopPrice;
        }
    }
}
