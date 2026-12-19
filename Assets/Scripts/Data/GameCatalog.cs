using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tactics.Data
{
    public static class GameCatalog
    {
        static readonly string[] NoSupports = Array.Empty<string>();

        public static Color Hex(string h)
        {
            int v = Convert.ToInt32(h, 16);
            return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }

        static string[] T(params string[] t) => t;
        static Vector2Int V(int x, int z) => new Vector2Int(x, z);
        static SpawnDef S(string id, int x, int z) => new SpawnDef { id = id, x = x, z = z };
        static AbilityLoadout L(string id, params string[] supports) =>
            new AbilityLoadout { id = id, supports = supports ?? NoSupports };

        static AbilityDef A(string id, string name, string icon, int ap, int range, TargetKind t, string[] tags, string desc, params EffectDef[] fx) =>
            new AbilityDef { id = id, name = name, icon = icon, ap = ap, range = range, target = t, tags = tags, desc = desc, effects = fx.ToList() };

        public static readonly Dictionary<string, EncounterDef> Encounters = new Dictionary<string, EncounterDef>
        {
            ["slice1"] = new EncounterDef
            {
                name = "Goblin Scouts", type = "Combat", w = 8, h = 7, blocks = false,
                rocks = new[] { V(3, 2), V(3, 3), V(5, 5), V(2, 5), V(5, 1) },
                heroes = new[] { S("brakka_s1", 1, 3), S("vex_s1", 0, 4) },
                enemies = new[] { S("grunt", 6, 3), S("archer", 7, 5) }
            },
            ["prototype"] = new EncounterDef
            {
                name = "Goblin Warband", type = "Combat", w = 10, h = 8, blocks = true,
                statuses = true, supports = true, passives = true, equipment = true, telegraphs = true,
                rocks = new[] { V(4, 2), V(4, 3), V(5, 5), V(2, 6), V(7, 1), V(6, 6) },
                heroes = new[] { S("brakka", 1, 3), S("iona", 1, 4), S("vex", 0, 2), S("orin", 0, 5) },
                enemies = new[] { S("grunt", 7, 3), S("grunt", 7, 5), S("archer", 9, 2), S("archer", 9, 6), S("shaman", 9, 4), S("brute", 8, 4) }
            },
        };

        public static readonly Dictionary<string, StatusDef> Statuses = new Dictionary<string, StatusDef>
        {
            ["burn"] = new StatusDef { name = "Burn", dot = 3, color = Hex("FF8A3D") },
            ["bleed"] = new StatusDef { name = "Bleed", dot = 2, stacks = true, color = Hex("E0484A") },
            ["stun"] = new StatusDef { name = "Stunned", color = Hex("F2D45C") },
            ["root"] = new StatusDef { name = "Rooted", color = Hex("7FD3F2") },
            ["taunt"] = new StatusDef { name = "Taunted", color = Hex("F29B52") },
            ["guard"] = new StatusDef { name = "Guard", armor = 4, color = Hex("9FB8D8") },
            ["shield"] = new StatusDef { name = "Shield", color = Hex("8FE3FF") },
            ["weaken"] = new StatusDef { name = "Weakened", mult = 0.75f, color = Hex("B58FD8") },
        };

        public static readonly Dictionary<string, AbilityDef> Abilities = new List<AbilityDef>
        {
            A("melee_attack", "Melee Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike an adjacent enemy (diagonals count).", EffectDef.Dmg(4, 6, StatKind.Str)),
            A("ranged_attack", "Ranged Attack", "crosshair", 2, 5, TargetKind.Enemy, T("attack", "ranged"), "Shoot an enemy up to 5 tiles away. Rocks block line of sight.", EffectDef.Dmg(3, 5, StatKind.Dex)),
            A("heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A brutal melee blow.", EffectDef.Dmg(5, 8, StatKind.Str)),
            A("taunt", "Taunt", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 tiles must attack you on their next turn.", EffectDef.Status("taunt", 1)).Aoe(2, AffectsKind.Enemy).Cd(2),
            A("shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Brace: +4 armor until your next turn.", EffectDef.Status("guard", 1)),
            A("smite", "Smite", "hammer", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike with a blessed mace.", EffectDef.Dmg(4, 6, StatKind.Str)),
            A("heal", "Mending Light", "heart", 2, 4, TargetKind.Ally, T("heal", "spell"), "Restore health to an ally.", EffectDef.Heal(6, 9, StatKind.Int)),
            A("blessing", "Blessing", "shield-plus", 3, 3, TargetKind.Area, T("buff", "spell", "aoe", "defensive"), "Shield allies in an area (absorbs 6 damage).", EffectDef.Status("shield", 2, 6)).Aoe(1, AffectsKind.Ally).Cd(2),
            A("stab", "Backstab", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A precise, deadly stab.", EffectDef.Dmg(5, 8, StatKind.Dex)),
            A("knives", "Throwing Knives", "crosshair", 2, 4, TargetKind.Enemy, T("attack", "ranged", "projectile"), "Hurl a knife at a distant foe.", EffectDef.Dmg(3, 5, StatKind.Dex)),
            A("shadowstep", "Shadowstep", "ghost", 1, 4, TargetKind.Tile, T("movement"), "Teleport to an empty tile, ignoring obstacles.", EffectDef.Teleport()),
            A("kidney_shot", "Kidney Shot", "lightning", 3, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Stun an adjacent enemy: it loses its next turn.", EffectDef.Dmg(2, 3, StatKind.Dex), EffectDef.Status("stun", 1)).Cd(2),
            A("firebolt", "Firebolt", "fire", 3, 6, TargetKind.Enemy, T("spell", "ranged", "projectile", "fire"), "Launch a bolt of fire. Extra projectiles seek nearby enemies.", EffectDef.Dmg(5, 7, StatKind.Int)),
            A("fireball", "Fireball", "bomb", 4, 5, TargetKind.Area, T("spell", "aoe", "fire"), "Explode an area of fire.", EffectDef.Dmg(4, 6, StatKind.Int)).Aoe(1, AffectsKind.Enemy).Cd(1),
            A("chill", "Frost Snare", "snowflake", 2, 5, TargetKind.Enemy, T("spell", "ranged", "control", "frost"), "Freeze an enemy in place: it cannot move next turn.", EffectDef.Dmg(2, 3, StatKind.Int), EffectDef.Status("root", 1)),
            A("slash", "Slash", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A rusty blade.", EffectDef.Dmg(3, 5, StatKind.Str)),
            A("shoot", "Shoot", "crosshair", 2, 6, TargetKind.Enemy, T("attack", "ranged"), "A short bow. Needs line of sight.", EffectDef.Dmg(3, 5, StatKind.Dex)),
            A("mend", "Mend", "first-aid", 3, 4, TargetKind.Ally, T("heal", "spell"), "Heal a wounded ally.", EffectDef.Heal(5, 7, StatKind.Int)),
            A("hex", "Hex", "skull", 3, 5, TargetKind.Enemy, T("spell"), "A weakening curse.", EffectDef.Dmg(1, 2, StatKind.Int), EffectDef.Status("weaken", 2)),
            A("smash", "Smash", "hand-fist", 3, 1, TargetKind.Enemy, T("attack", "melee"), "A crushing blow.", EffectDef.Dmg(5, 8, StatKind.Str)),
            A("ground_slam", "Ground Slam", "hammer", 4, 3, TargetKind.Area, T("attack", "aoe"), "Telegraphed: marks an area, then smashes it at the start of its next turn.", EffectDef.Dmg(8, 11, StatKind.Str)).Aoe(1, AffectsKind.Enemy).Cd(2).Telegraphed(),
        }.ToDictionary(a => a.id);

        public static readonly Dictionary<string, ModDef> Supports = new Dictionary<string, ModDef>
        {
            ["multishot"] = new ModDef { name = "Multiple Projectiles", requires = T("projectile"), projectiles = 2, damageMult = 0.7f, desc = "+2 projectiles, 70% damage each" },
            ["ignite"] = new ModDef { name = "Ignite", requires = T("spell", "attack"), addEffect = EffectDef.Status("burn", 2), desc = "Hits apply Burn" },
            ["reach"] = new ModDef { name = "Extended Reach", requires = T("ranged"), range = 2, desc = "+2 range" },
            ["enfeeble"] = new ModDef { name = "Enfeeble", requires = T("attack", "spell"), addEffect = EffectDef.Status("weaken", 2), desc = "Hits apply Weakened" },
            ["efficiency"] = new ModDef { name = "Efficiency", requires = T("attack", "spell"), ap = -1, damageMult = 0.85f, desc = "-1 AP cost, 85% damage" },
            ["amplify"] = new ModDef { name = "Amplify", requires = T("aoe"), aoe = 1, ap = 1, desc = "+1 area radius, +1 AP cost" },
            ["lingering"] = new ModDef { name = "Lingering", requires = T("control", "buff"), duration = 1, desc = "Statuses last 1 turn longer" },
        };

        public static readonly Dictionary<string, PassiveDef> Passives = new Dictionary<string, PassiveDef>
        {
            ["bloodlust"] = new PassiveDef { name = "Bloodlust", onKillAP = 2, desc = "Killing an enemy restores 2 AP" },
            ["regen"] = new PassiveDef { name = "Regeneration", turnStartHeal = 2, desc = "Heal 2 at the start of your turn" },
            ["opportunist"] = new PassiveDef { name = "Opportunist", bonusVs = T("stun", "root", "taunt"), bonusMult = 1.5f, desc = "+50% damage to stunned, rooted or taunted enemies" },
            ["arcane_flow"] = new PassiveDef { name = "Arcane Flow", firstSpellDiscount = 1, desc = "Your first spell each turn costs 1 less AP" },
        };

        public static readonly Dictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>
        {
            ["serrated_blade"] = new ItemDef { name = "Serrated Blade", slot = "weapon", str = 1, perk = new ModDef { name = "Serrated", requires = T("melee"), addEffect = EffectDef.Status("bleed", 3) }, desc = "+1 STR. Melee hits apply Bleed." },
            ["bulwark_plate"] = new ItemDef { name = "Bulwark Plate", slot = "armor", armor = 2, perk = new ModDef { name = "Bulwark", requires = T("defensive"), duration = 1 }, desc = "+2 armor. Defensive buffs last 1 turn longer." },
            ["iron_ring"] = new ItemDef { name = "Iron Ring", slot = "accessory", con = 1, desc = "+1 CON" },
            ["blessed_mace"] = new ItemDef { name = "Blessed Mace", slot = "weapon", str = 1, intl = 1, desc = "+1 STR, +1 INT" },
            ["chain_vest"] = new ItemDef { name = "Chain Vest", slot = "armor", armor = 1, desc = "+1 armor" },
            ["pendant_mercy"] = new ItemDef { name = "Pendant of Mercy", slot = "accessory", intl = 1, perk = new ModDef { name = "Mercy", requires = T("heal"), addEffect = EffectDef.Status("shield", 2, 4) }, desc = "+1 INT. Heals also grant a 4-point Shield." },
            ["viper_fang"] = new ItemDef { name = "Viper Fang", slot = "weapon", dex = 2, desc = "+2 DEX" },
            ["leather_coat"] = new ItemDef { name = "Leather Coat", slot = "armor", armor = 1, dex = 1, desc = "+1 armor, +1 DEX" },
            ["emberwood_staff"] = new ItemDef { name = "Emberwood Staff", slot = "weapon", intl = 2, desc = "+2 INT" },
            ["silk_robe"] = new ItemDef { name = "Silk Robe", slot = "armor", intl = 1, desc = "+1 INT" },
        };

        public static readonly Dictionary<string, HeroDef> Heroes = new Dictionary<string, HeroDef>
        {
            ["brakka_s1"] = new HeroDef
            {
                name = "Brakka", cls = "Fighter", roles = "Melee / Frontline", color = Hex("4A7BD0"),
                str = 5, dex = 2, intl = 1, con = 5, armor = 1, moveRange = 4, initiative = 3,
                abilities = new[] { L("melee_attack"), L("ranged_attack") }
            },
            ["vex_s1"] = new HeroDef
            {
                name = "Vex", cls = "Ranger", roles = "Ranged / Skirmisher", color = Hex("4FB477"),
                str = 2, dex = 6, intl = 1, con = 3, armor = 0, moveRange = 5, initiative = 6,
                abilities = new[] { L("melee_attack"), L("ranged_attack") }
            },
            ["brakka"] = new HeroDef
            {
                name = "Brakka", cls = "Warrior", roles = "Tank / Damage", color = Hex("4A7BD0"),
                str = 6, dex = 3, intl = 1, con = 7, armor = 1, moveRange = 6, initiative = 3,
                equipment = T("serrated_blade", "bulwark_plate", "iron_ring"), passives = T("bloodlust"),
                abilities = new[] { L("heavy_strike"), L("taunt"), L("shield_wall") }
            },
            ["iona"] = new HeroDef
            {
                name = "Iona", cls = "Cleric", roles = "Healer / Support", color = Hex("E8C55A"),
                str = 3, dex = 2, intl = 5, con = 5, armor = 1, moveRange = 6, initiative = 2,
                equipment = T("blessed_mace", "chain_vest", "pendant_mercy"), passives = T("regen"),
                abilities = new[] { L("smite"), L("heal"), L("blessing", "lingering") }
            },
            ["vex"] = new HeroDef
            {
                name = "Vex", cls = "Rogue", roles = "Damage / Controller", color = Hex("4FB477"),
                str = 3, dex = 7, intl = 2, con = 4, armor = 0, moveRange = 6, initiative = 7,
                equipment = T("viper_fang", "leather_coat"), passives = T("opportunist"),
                abilities = new[] { L("stab"), L("knives", "reach", "enfeeble"), L("shadowstep"), L("kidney_shot") }
            },
            ["orin"] = new HeroDef
            {
                name = "Orin", cls = "Mage", roles = "Damage / Controller", color = Hex("9B6BE0"),
                str = 1, dex = 4, intl = 7, con = 3, armor = 0, moveRange = 6, initiative = 4,
                equipment = T("emberwood_staff", "silk_robe"), passives = T("arcane_flow"),
                abilities = new[] { L("firebolt", "multishot", "ignite"), L("fireball", "amplify"), L("chill") }
            },
        };

        public static readonly Dictionary<string, EnemyDef> Enemies = new Dictionary<string, EnemyDef>
        {
            ["grunt"] = new EnemyDef { name = "Goblin Grunt", shortName = "Grunt", hp = 18, armor = 1, moveRange = 4, initiative = 3, color = Hex("C8503C"), scale = 0.85f, str = 4, dex = 3, intl = 1, ai = "melee", abilities = T("slash") },
            ["archer"] = new EnemyDef { name = "Goblin Archer", shortName = "Archer", hp = 12, armor = 0, moveRange = 3, initiative = 5, color = Hex("D9863A"), scale = 0.8f, str = 2, dex = 4, intl = 1, ai = "ranged", abilities = T("shoot") },
            ["shaman"] = new EnemyDef { name = "Goblin Shaman", shortName = "Shaman", hp = 14, armor = 0, moveRange = 4, initiative = 2, color = Hex("A15CC2"), scale = 0.8f, str = 1, dex = 2, intl = 4, ai = "healer", abilities = T("mend", "hex") },
            ["brute"] = new EnemyDef { name = "Ogre Brute", shortName = "Brute", hp = 32, armor = 2, moveRange = 3, initiative = 1, color = Hex("8E2B2B"), scale = 1.25f, str = 5, dex = 1, intl = 1, ai = "brute", abilities = T("ground_slam", "smash") },
        };
    }
}
