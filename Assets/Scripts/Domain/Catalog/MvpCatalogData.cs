using System.Collections.Generic;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Catalog
{
    /// <summary>
    /// Pure-data MVP catalog used by domain factories and EditMode tests without loading assets.
    /// Mirrors the ScriptableObject content contract.
    /// </summary>
    public static class MvpCatalogData
    {
        public sealed class AbilityData
        {
            public string Id;
            public string DisplayName;
            public int ActionPointCost;
            public int Power;
            public int Range;
            public AbilityTargetKind TargetKind;
            public bool IsBasicAttack;
        }

        public sealed class OrbData
        {
            public string Id;
            public string DisplayName;
            public OrbEffectKind EffectKind;
            public int Magnitude;
        }

        public sealed class ItemData
        {
            public string Id;
            public string DisplayName;
            public Rarity Rarity;
            public int GoldValue;
        }

        public sealed class EnemyData
        {
            public string Id;
            public string DisplayName;
            public int MaxHitPoints;
            public int MaxActionPoints;
            public int Initiative;
            public int Power;
            public bool IsBoss;
            public int LootGold;
            public string[] LootItemIds;
        }

        public sealed class HeroData
        {
            public string Id;
            public string DisplayName;
            public int MaxHitPoints;
            public int MaxActionPoints;
            public int Initiative;
            public string[] AbilityIds;
        }

        public static IReadOnlyList<AbilityData> Abilities { get; } = new[]
        {
            new AbilityData { Id = CatalogIds.Abilities.BasicAttack, DisplayName = "Basic Attack", ActionPointCost = 1, Power = 2, Range = 1, TargetKind = AbilityTargetKind.SingleEnemy, IsBasicAttack = true },
            new AbilityData { Id = CatalogIds.Abilities.ShieldBash, DisplayName = "Shield Bash", ActionPointCost = 1, Power = 3, Range = 1, TargetKind = AbilityTargetKind.SingleEnemy },
            new AbilityData { Id = CatalogIds.Abilities.LineBreaker, DisplayName = "Line Breaker", ActionPointCost = 2, Power = 4, Range = 1, TargetKind = AbilityTargetKind.SingleEnemy },
            new AbilityData { Id = CatalogIds.Abilities.HoldTheLine, DisplayName = "Hold the Line", ActionPointCost = 1, Power = 0, Range = 0, TargetKind = AbilityTargetKind.Self },
            new AbilityData { Id = CatalogIds.Abilities.ArcBolt, DisplayName = "Arc Bolt", ActionPointCost = 1, Power = 3, Range = 3, TargetKind = AbilityTargetKind.SingleEnemy },
            new AbilityData { Id = CatalogIds.Abilities.PulseWave, DisplayName = "Pulse Wave", ActionPointCost = 2, Power = 2, Range = 2, TargetKind = AbilityTargetKind.Cell },
            new AbilityData { Id = CatalogIds.Abilities.Overcharge, DisplayName = "Overcharge", ActionPointCost = 2, Power = 5, Range = 2, TargetKind = AbilityTargetKind.SingleEnemy },
            new AbilityData { Id = CatalogIds.Abilities.RootSnare, DisplayName = "Root Snare", ActionPointCost = 1, Power = 2, Range = 2, TargetKind = AbilityTargetKind.SingleEnemy },
            new AbilityData { Id = CatalogIds.Abilities.Barkskin, DisplayName = "Barkskin", ActionPointCost = 1, Power = 0, Range = 0, TargetKind = AbilityTargetKind.Self },
            new AbilityData { Id = CatalogIds.Abilities.ThornVolley, DisplayName = "Thorn Volley", ActionPointCost = 2, Power = 3, Range = 3, TargetKind = AbilityTargetKind.SingleEnemy },
        };

        public static IReadOnlyList<OrbData> Orbs { get; } = new[]
        {
            new OrbData { Id = CatalogIds.Orbs.Widen, DisplayName = "Widen", EffectKind = OrbEffectKind.Widen, Magnitude = 1 },
            new OrbData { Id = CatalogIds.Orbs.Chain, DisplayName = "Chain", EffectKind = OrbEffectKind.Chain, Magnitude = 1 },
            new OrbData { Id = CatalogIds.Orbs.Bloodprice, DisplayName = "Bloodprice", EffectKind = OrbEffectKind.Bloodprice, Magnitude = 2 },
        };

        public static IReadOnlyList<ItemData> Items { get; } = new[]
        {
            new ItemData { Id = CatalogIds.Items.CopperCoinPouch, DisplayName = "Copper Coin Pouch", Rarity = Rarity.Common, GoldValue = 15 },
            new ItemData { Id = CatalogIds.Items.MinorTonic, DisplayName = "Minor Tonic", Rarity = Rarity.Common, GoldValue = 20 },
            new ItemData { Id = CatalogIds.Items.IronCharm, DisplayName = "Iron Charm", Rarity = Rarity.Uncommon, GoldValue = 40 },
        };

        public static IReadOnlyList<EnemyData> Enemies { get; } = new[]
        {
            new EnemyData { Id = CatalogIds.Enemies.Scrapling, DisplayName = "Scrapling", MaxHitPoints = 8, MaxActionPoints = 2, Initiative = 8, Power = 2, IsBoss = false, LootGold = 5, LootItemIds = new[] { CatalogIds.Items.CopperCoinPouch } },
            new EnemyData { Id = CatalogIds.Enemies.Brute, DisplayName = "Brute", MaxHitPoints = 14, MaxActionPoints = 2, Initiative = 4, Power = 4, IsBoss = false, LootGold = 10, LootItemIds = new[] { CatalogIds.Items.MinorTonic } },
            new EnemyData { Id = CatalogIds.Enemies.Hexer, DisplayName = "Hexer", MaxHitPoints = 10, MaxActionPoints = 3, Initiative = 9, Power = 3, IsBoss = false, LootGold = 12, LootItemIds = new[] { CatalogIds.Items.IronCharm } },
            new EnemyData { Id = CatalogIds.Enemies.GateWardenBoss, DisplayName = "Gate Warden", MaxHitPoints = 30, MaxActionPoints = 3, Initiative = 6, Power = 5, IsBoss = true, LootGold = 50, LootItemIds = new[] { CatalogIds.Items.IronCharm, CatalogIds.Items.MinorTonic } },
        };

        public static IReadOnlyList<HeroData> Heroes { get; } = new[]
        {
            new HeroData
            {
                Id = CatalogIds.Heroes.Vanguard,
                DisplayName = "Vanguard",
                MaxHitPoints = 24,
                MaxActionPoints = 3,
                Initiative = 7,
                AbilityIds = new[]
                {
                    CatalogIds.Abilities.ShieldBash,
                    CatalogIds.Abilities.LineBreaker,
                    CatalogIds.Abilities.HoldTheLine
                }
            },
            new HeroData
            {
                Id = CatalogIds.Heroes.Channeler,
                DisplayName = "Channeler",
                MaxHitPoints = 18,
                MaxActionPoints = 3,
                Initiative = 10,
                AbilityIds = new[]
                {
                    CatalogIds.Abilities.ArcBolt,
                    CatalogIds.Abilities.PulseWave,
                    CatalogIds.Abilities.Overcharge
                }
            },
            new HeroData
            {
                Id = CatalogIds.Heroes.Warden,
                DisplayName = "Warden",
                MaxHitPoints = 22,
                MaxActionPoints = 3,
                Initiative = 8,
                AbilityIds = new[]
                {
                    CatalogIds.Abilities.RootSnare,
                    CatalogIds.Abilities.Barkskin,
                    CatalogIds.Abilities.ThornVolley
                }
            },
        };

        public static AbilityData GetAbility(string id)
        {
            foreach (var ability in Abilities)
                if (ability.Id == id) return ability;
            throw new KeyNotFoundException($"Ability '{id}' not in MVP catalog.");
        }

        public static OrbData GetOrb(string id)
        {
            foreach (var orb in Orbs)
                if (orb.Id == id) return orb;
            throw new KeyNotFoundException($"Orb '{id}' not in MVP catalog.");
        }

        public static ItemData GetItem(string id)
        {
            foreach (var item in Items)
                if (item.Id == id) return item;
            throw new KeyNotFoundException($"Item '{id}' not in MVP catalog.");
        }

        public static EnemyData GetEnemy(string id)
        {
            foreach (var enemy in Enemies)
                if (enemy.Id == id) return enemy;
            throw new KeyNotFoundException($"Enemy '{id}' not in MVP catalog.");
        }

        public static HeroData GetHero(string id)
        {
            foreach (var hero in Heroes)
                if (hero.Id == id) return hero;
            throw new KeyNotFoundException($"Hero '{id}' not in MVP catalog.");
        }

        /// <summary>Unique hero abilities only (excludes shared BasicAttack). Must be ≤ 9 for MVP.</summary>
        public static int UniqueHeroAbilityCount
        {
            get
            {
                var set = new HashSet<string>();
                foreach (var hero in Heroes)
                foreach (var abilityId in hero.AbilityIds)
                    set.Add(abilityId);
                return set.Count;
            }
        }
    }
}
