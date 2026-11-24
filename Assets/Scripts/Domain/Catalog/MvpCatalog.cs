using System.Collections.Generic;
using System.Linq;

namespace TacticsDungeonCrawler.Domain.Catalog
{
    /// <summary>Hardcoded MVP content budget — heroes 3, abilities ≤9, orbs 3, gear ≤6.</summary>
    public static class MvpCatalog
    {
        public static readonly ConsumableDefinition Potion = new ConsumableDefinition(
            "potion", "Potion", healAmount: 25, shopPrice: 15);

        public static IReadOnlyDictionary<string, AbilityDefinition> Abilities { get; } =
            new Dictionary<string, AbilityDefinition>
            {
                ["strike"] = new AbilityDefinition("strike", "Strike", 2, 1, AbilityShape.MeleeAdjacent, AbilityEffectKind.Damage, 12),
                ["guard"] = new AbilityDefinition("guard", "Guard", 2, 0, AbilityShape.Self, AbilityEffectKind.Guard, 4),
                ["cleave"] = new AbilityDefinition("cleave", "Cleave", 3, 1, AbilityShape.CrossAoE, AbilityEffectKind.Damage, 10),
                ["bolt"] = new AbilityDefinition("bolt", "Bolt", 2, 4, AbilityShape.RangedSingle, AbilityEffectKind.Damage, 9),
                ["arc"] = new AbilityDefinition("arc", "Arc", 3, 3, AbilityShape.Line, AbilityEffectKind.Damage, 8),
                ["mark"] = new AbilityDefinition("mark", "Mark", 1, 4, AbilityShape.RangedSingle, AbilityEffectKind.Mark, 0, statusDuration: 2),
                ["mend"] = new AbilityDefinition("mend", "Mend", 2, 3, AbilityShape.AllySingle, AbilityEffectKind.Heal, 14),
                ["root"] = new AbilityDefinition("root", "Root", 2, 3, AbilityShape.RangedSingle, AbilityEffectKind.Root, 0, statusDuration: 1),
                ["bulwark"] = new AbilityDefinition("bulwark", "Bulwark", 3, 0, AbilityShape.PartyAll, AbilityEffectKind.PartyBuff, 3, statusDuration: 2)
            };

        public static IReadOnlyDictionary<string, HeroDefinition> Heroes { get; } =
            new Dictionary<string, HeroDefinition>
            {
                ["vanguard"] = new HeroDefinition(
                    "vanguard", "Vanguard", "Melee frontliner",
                    maxHp: 40, speed: 8, maxAp: 4, basicAttackPower: 6,
                    abilityIds: new[] { "strike", "guard", "cleave" }),
                ["channeler"] = new HeroDefinition(
                    "channeler", "Channeler", "Ranged / AoE",
                    maxHp: 28, speed: 10, maxAp: 4, basicAttackPower: 4,
                    abilityIds: new[] { "bolt", "arc", "mark" }),
                ["warden"] = new HeroDefinition(
                    "warden", "Warden", "Support / control",
                    maxHp: 34, speed: 7, maxAp: 4, basicAttackPower: 4,
                    abilityIds: new[] { "mend", "root", "bulwark" })
            };

        public static IReadOnlyDictionary<OrbKind, OrbDefinition> Orbs { get; } =
            new Dictionary<OrbKind, OrbDefinition>
            {
                [OrbKind.Widen] = new OrbDefinition(OrbKind.Widen, "Widen", "AoE / shape grows"),
                [OrbKind.Chain] = new OrbDefinition(OrbKind.Chain, "Chain", "Hits a second target"),
                [OrbKind.Bloodprice] = new OrbDefinition(OrbKind.Bloodprice, "Bloodprice", "Cheaper AP; costs HP")
            };

        public static IReadOnlyDictionary<string, ItemDefinition> Items { get; } =
            new Dictionary<string, ItemDefinition>
            {
                ["iron_blade"] = new ItemDefinition("iron_blade", "Iron Blade", ItemSlot.Weapon, Rarity.Common, 2, 0, 0, 20),
                ["oak_mail"] = new ItemDefinition("oak_mail", "Oak Mail", ItemSlot.Armor, Rarity.Common, 0, 6, 1, 18),
                ["ember_edge"] = new ItemDefinition("ember_edge", "Ember Edge", ItemSlot.Weapon, Rarity.Magic, 5, 0, 0, 40),
                ["ward_plate"] = new ItemDefinition("ward_plate", "Ward Plate", ItemSlot.Armor, Rarity.Magic, 0, 10, 3, 38),
                ["seeker_wand"] = new ItemDefinition("seeker_wand", "Seeker Wand", ItemSlot.Weapon, Rarity.Common, 3, 0, 0, 22),
                ["silk_wraps"] = new ItemDefinition("silk_wraps", "Silk Wraps", ItemSlot.Armor, Rarity.Magic, 1, 4, 1, 35)
            };

        public static IReadOnlyDictionary<string, EnemyDefinition> Enemies { get; } =
            new Dictionary<string, EnemyDefinition>
            {
                ["grub"] = new EnemyDefinition("grub", "Grub", maxHp: 16, speed: 6, maxAp: 3, attackPower: 5, attackRange: 1),
                ["spitter"] = new EnemyDefinition("spitter", "Spitter", maxHp: 12, speed: 9, maxAp: 3, attackPower: 4, attackRange: 3),
                ["overlord"] = new EnemyDefinition("overlord", "Overlord", maxHp: 55, speed: 7, maxAp: 4, attackPower: 8, attackRange: 1, isBoss: true)
            };

        public static AbilityDefinition GetAbility(string id) => Abilities[id];
        public static HeroDefinition GetHero(string id) => Heroes[id];
        public static EnemyDefinition GetEnemy(string id) => Enemies[id];
        public static ItemDefinition GetItem(string id) => Items[id];

        public static IEnumerable<HeroDefinition> FixedParty =>
            new[] { Heroes["vanguard"], Heroes["channeler"], Heroes["warden"] };

        public static int AbilityCount => Abilities.Count;
        public static bool MeetsContentBudget =>
            Heroes.Count == 3 &&
            Abilities.Count <= 9 &&
            Orbs.Count == 3 &&
            Items.Count <= 6 &&
            Enemies.Count == 3 &&
            Enemies.Values.Count(e => e.IsBoss) == 1;
    }
}
