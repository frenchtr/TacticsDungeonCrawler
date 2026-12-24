using Tactics.Runtime.Domain.Catalog;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// The ten recruit Presets and the Roles they fill.
    /// </summary>
    public static class RecruitPresets
    {
        public static readonly string[] Names =
        {
            "Bram", "Kael", "Mira", "Torin", "Liora", "Dain", "Nessa", "Rook",
            "Sable", "Pell", "Iria", "Holt", "Vesper", "Quin", "Ash", "Maren",
            "Corin", "Tamsin", "Wynn", "Orrin", "Faye", "Garrick", "Selene", "Pike",
            "Hesta", "Jory", "Lumen", "Niall", "Odette", "Ryn", "Sorrel", "Tess",
            "Ulric", "Veda", "Ysolde", "Zinnia", "Bastian", "Cora", "Edda", "Fen"
        };

        public static readonly RecruitPreset[] All =
        {
            new RecruitPreset(
                "Guardian",
                "Tank",
                GameCatalog.Hex("3D6FBF"),
                6, 7, 3, 2, 4, 3, 1, 12,
                new[] { "war_hammer", "chain_vest", "iron_ring" },
                new[] { "orb_shield_wall", "orb_shield_bash" },
                "orb_shield_wall",
                "support_shield_wall_tower_shield",
                "passive_guardian",
                new[] { "rowan", "guardian_plate" }),
            new RecruitPreset(
                "Monk",
                "Tank",
                GameCatalog.Hex("C8A15A"),
                5, 7, 5, 1, 5, 5, 1, 12,
                new[] { "hunting_spear", "leather_coat", "traveler_boots" },
                new[] { "orb_evade", "orb_smoke_bomb" },
                string.Empty,
                string.Empty,
                "passive_ironhide",
                new[] { "monk_wrap", "monk_robes" }),
            new RecruitPreset(
                "Bloodreaver",
                "Tank",
                GameCatalog.Hex("8E2B2B"),
                6, 7, 3, 2, 4, 3, 1, 12,
                new[] { "iron_flail", "chain_vest", "iron_ring" },
                new[] { "orb_blood_drain", "orb_cleave" },
                "orb_cleave",
                "support_cleave_blood_sweep",
                "passive_bloodlust",
                new[] { "bloodreaver_ember", "bloodreaver_flame" }),
            new RecruitPreset(
                "Cleric",
                "Healer",
                GameCatalog.Hex("E0B84A"),
                6, 6, 3, 1, 4, 3, 1, 24,
                new[] { "blessed_mace", "silk_robe", "holy_symbol" },
                new[] { "orb_healing_light", "orb_ward" },
                "orb_healing_light",
                "support_healing_light_distant_mercy",
                "passive_renewal",
                new[] { "sera", "cleric_tome" }),
            new RecruitPreset(
                "Rogue",
                "Damage",
                GameCatalog.Hex("3FA36A"),
                6, 4, 6, 0, 5, 6, 1, 12,
                new[] { "viper_fang", "leather_coat", "luck_charm" },
                new[] { "orb_backstab", "orb_shadowstep" },
                string.Empty,
                string.Empty,
                "passive_precision",
                new[] { "nyx", "rogue_hood" }),
            new RecruitPreset(
                "Mage",
                "Damage",
                GameCatalog.Hex("8B5AD6"),
                7, 4, 4, 0, 4, 4, 2, 24,
                new[] { "emberwood_staff", "silk_robe", "focus_band" },
                new[] { "orb_fireball", "orb_frost_nova" },
                "orb_fireball",
                "support_fireball_wildfire",
                "passive_focus",
                new[] { "alden", "mage_frost" }),
            new RecruitPreset(
                "Ranger",
                "Damage",
                GameCatalog.Hex("4F8F4A"),
                6, 5, 6, 0, 5, 5, 5, 12,
                new[] { "oak_bow", "scout_cloak", "luck_charm" },
                new[] { "orb_throwing_knives", "orb_fan_of_knives" },
                string.Empty,
                string.Empty,
                "passive_deadeye",
                new[] { "ranger_feather", "ranger_leaf" }),
            new RecruitPreset(
                "Bard",
                "Support",
                GameCatalog.Hex("D9863A"),
                5, 5, 5, 0, 4, 4, 1, 24,
                new[] { "pilgrim_mace", "hooded_cloak", "holy_symbol" },
                new[] { "orb_rally", "orb_blessing" },
                string.Empty,
                string.Empty,
                "passive_vitality",
                new[] { "bard_traveler", "bard_scarf" }),
            new RecruitPreset(
                "Hexer",
                "Controller",
                GameCatalog.Hex("A15CC2"),
                6, 4, 5, 0, 4, 4, 1, 24,
                new[] { "ritual_dagger", "silk_robe", "assassin_signet" },
                new[] { "orb_frost_snare", "orb_hex_bolt" },
                "orb_hex_bolt",
                "support_enfeebling",
                "passive_opportunist",
                new[] { "hexer_violet", "hexer_shade" }),
            new RecruitPreset(
                "Warden",
                "Controller",
                GameCatalog.Hex("5A7A8C"),
                5, 6, 4, 2, 4, 3, 2, 12,
                new[] { "knight_lance", "scale_mail", "warden_torc" },
                new[] { "orb_hold_the_line", "orb_taunt" },
                "orb_hold_the_line",
                "support_hold_the_line_shield_brothers",
                "passive_bulwark",
                new[] { "warden_plate", "warden_helm" })
        };
    }
}
