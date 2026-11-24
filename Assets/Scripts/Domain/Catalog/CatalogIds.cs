namespace TacticsDungeon.Domain.Catalog
{
    /// <summary>
    /// Stable catalog identifiers for MVP content. Keeps runtime and ScriptableObjects aligned.
    /// </summary>
    public static class CatalogIds
    {
        public static class Heroes
        {
            public const string Vanguard = "hero.vanguard";
            public const string Channeler = "hero.channeler";
            public const string Warden = "hero.warden";
        }

        public static class Abilities
        {
            // Vanguard (3)
            public const string ShieldBash = "ability.vanguard.shield_bash";
            public const string LineBreaker = "ability.vanguard.line_breaker";
            public const string HoldTheLine = "ability.vanguard.hold_the_line";

            // Channeler (3)
            public const string ArcBolt = "ability.channeler.arc_bolt";
            public const string PulseWave = "ability.channeler.pulse_wave";
            public const string Overcharge = "ability.channeler.overcharge";

            // Warden (3) — 9 abilities total
            public const string RootSnare = "ability.warden.root_snare";
            public const string Barkskin = "ability.warden.barkskin";
            public const string ThornVolley = "ability.warden.thorn_volley";

            public const string BasicAttack = "ability.basic_attack";
        }

        public static class Orbs
        {
            public const string Widen = "orb.widen";
            public const string Chain = "orb.chain";
            public const string Bloodprice = "orb.bloodprice";
        }

        public static class Items
        {
            public const string CopperCoinPouch = "item.copper_coin_pouch";
            public const string MinorTonic = "item.minor_tonic";
            public const string IronCharm = "item.iron_charm";
        }

        public static class Enemies
        {
            public const string Scrapling = "enemy.scrapling";
            public const string Brute = "enemy.brute";
            public const string Hexer = "enemy.hexer";
            public const string GateWardenBoss = "enemy.boss.gate_warden";
        }
    }
}
