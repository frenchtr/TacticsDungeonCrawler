// STUB: Domain/Encounter — hardcoded role kits until Catalog lands. Mark for Domain merge.
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    /// <summary>
    /// Sandbox ability defs for Vanguard / Channeler / Warden (2–3 each) plus enemy kits.
    /// Orb sockets: Bloodprice on Vanguard Crush, Widen on Channeler Arc Surge.
    /// </summary>
    public static class AbilityCatalog
    {
        public static AbilityDefinition BasicAttackMelee { get; } = new(
            "basic_melee", "Basic Attack", apCost: 1, range: 1, aoeRadius: 0,
            damage: 3, healing: 0, AbilityTargeting.SingleEnemy, isBasicAttack: true);

        public static AbilityDefinition BasicAttackRanged { get; } = new(
            "basic_ranged", "Basic Attack", apCost: 1, range: 3, aoeRadius: 0,
            damage: 2, healing: 0, AbilityTargeting.SingleEnemy, isBasicAttack: true);

        // --- Vanguard (melee) ---
        public static AbilityDefinition VanguardStrike { get; } = new(
            "vanguard_strike", "Strike", apCost: 1, range: 1, aoeRadius: 0,
            damage: 4, healing: 0, AbilityTargeting.SingleEnemy);

        public static AbilityDefinition VanguardCrush { get; } = new(
            "vanguard_crush", "Crush", apCost: 2, range: 1, aoeRadius: 0,
            damage: 6, healing: 0, AbilityTargeting.SingleEnemy, OrbKind.Bloodprice);

        public static AbilityDefinition VanguardGuard { get; } = new(
            "vanguard_guard", "Guard Stance", apCost: 1, range: 0, aoeRadius: 0,
            damage: 0, healing: 2, AbilityTargeting.Self);

        // --- Channeler (ranged / AoE) ---
        public static AbilityDefinition ChannelerBolt { get; } = new(
            "channeler_bolt", "Arc Bolt", apCost: 1, range: 4, aoeRadius: 0,
            damage: 3, healing: 0, AbilityTargeting.SingleEnemy);

        public static AbilityDefinition ChannelerSurge { get; } = new(
            "channeler_surge", "Arc Surge", apCost: 2, range: 3, aoeRadius: 1,
            damage: 3, healing: 0, AbilityTargeting.Cell, OrbKind.Widen);

        public static AbilityDefinition ChannelerDrain { get; } = new(
            "channeler_drain", "Siphon", apCost: 2, range: 3, aoeRadius: 0,
            damage: 2, healing: 2, AbilityTargeting.SingleEnemy);

        // --- Warden (support / control) ---
        public static AbilityDefinition WardenMend { get; } = new(
            "warden_mend", "Mend", apCost: 1, range: 3, aoeRadius: 0,
            damage: 0, healing: 4, AbilityTargeting.SingleAlly);

        public static AbilityDefinition WardenBind { get; } = new(
            "warden_bind", "Bind", apCost: 1, range: 2, aoeRadius: 0,
            damage: 1, healing: 0, AbilityTargeting.SingleEnemy);

        public static AbilityDefinition WardenWard { get; } = new(
            "warden_ward", "Ward Pulse", apCost: 2, range: 0, aoeRadius: 1,
            damage: 0, healing: 2, AbilityTargeting.Self);

        // --- Enemy ---
        public static AbilityDefinition EnemyClaw { get; } = new(
            "enemy_claw", "Claw", apCost: 1, range: 1, aoeRadius: 0,
            damage: 3, healing: 0, AbilityTargeting.SingleEnemy, isBasicAttack: true);

        public static AbilityDefinition EnemySpit { get; } = new(
            "enemy_spit", "Spit", apCost: 1, range: 3, aoeRadius: 0,
            damage: 2, healing: 0, AbilityTargeting.SingleEnemy, isBasicAttack: true);

        public static IReadOnlyList<AbilityDefinition> ForHero(HeroRole role) => role switch
        {
            HeroRole.Vanguard => new[] { BasicAttackMelee, VanguardStrike, VanguardCrush, VanguardGuard },
            HeroRole.Channeler => new[] { BasicAttackRanged, ChannelerBolt, ChannelerSurge, ChannelerDrain },
            HeroRole.Warden => new[] { BasicAttackRanged, WardenMend, WardenBind, WardenWard },
            _ => new[] { BasicAttackMelee }
        };

        public static IReadOnlyList<AbilityDefinition> ForEnemy(bool ranged) =>
            ranged
                ? new[] { EnemySpit, ChannelerBolt }
                : new[] { EnemyClaw, VanguardStrike };
    }
}
