using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Catalog
{
    public sealed class GameCatalog : IGameCatalog
    {
        private static readonly string[] NoSupports = Array.Empty<string>();

        public readonly Dictionary<string, EncounterDef> Encounters;
        public readonly Dictionary<string, StatusDef> Statuses;
        public readonly Dictionary<string, AbilityDef> Abilities;
        public readonly Dictionary<string, ModDef> Supports;
        public readonly Dictionary<string, AbilityOrbDef> AbilityOrbs;
        public readonly Dictionary<string, SupportOrbDef> SupportOrbs;
        public readonly Dictionary<string, PassiveDef> Passives;
        public readonly Dictionary<string, ItemDef> Items;
        public readonly Dictionary<string, HeroDef> Heroes;
        public readonly Dictionary<string, EnemyDef> Enemies;

        public IReadOnlyDictionary<string, IActorTemplate> ActorTemplates { get; private set; }
        public IReadOnlyDictionary<string, IAbilityTemplate> AbilityTemplates { get; private set; }
        public IReadOnlyDictionary<string, IItemTemplate> ItemTemplates { get; private set; }
        public IReadOnlyDictionary<string, IStatusTemplate> StatusTemplates { get; private set; }
        public IReadOnlyDictionary<string, IEncounterTemplate> EncounterTemplates { get; private set; }
        public IReadOnlyDictionary<string, IPassiveTemplate> PassiveTemplates { get; private set; }
        public IReadOnlyDictionary<string, IEffectTemplate> EffectTemplates { get; private set; }

        IReadOnlyDictionary<string, EncounterDef> IGameCatalog.Encounters => this.Encounters;
        IReadOnlyDictionary<string, StatusDef> IGameCatalog.Statuses => this.Statuses;
        IReadOnlyDictionary<string, AbilityDef> IGameCatalog.Abilities => this.Abilities;
        IReadOnlyDictionary<string, ModDef> IGameCatalog.Supports => this.Supports;
        IReadOnlyDictionary<string, AbilityOrbDef> IGameCatalog.AbilityOrbs => this.AbilityOrbs;
        IReadOnlyDictionary<string, SupportOrbDef> IGameCatalog.SupportOrbs => this.SupportOrbs;
        IReadOnlyDictionary<string, PassiveDef> IGameCatalog.Passives => this.Passives;
        IReadOnlyDictionary<string, ItemDef> IGameCatalog.Items => this.Items;
        IReadOnlyDictionary<string, HeroDef> IGameCatalog.Heroes => this.Heroes;
        IReadOnlyDictionary<string, EnemyDef> IGameCatalog.Enemies => this.Enemies;

        public GameCatalog()
            : this(
                BuildEncounters(),
                BuildStatuses(),
                BuildAbilities(),
                BuildSupports(),
                BuildAbilityOrbs(),
                BuildSupportOrbs(),
                BuildPassives(),
                BuildItems(),
                BuildHeroes(),
                BuildEnemies())
        {
        }

        private GameCatalog(
            Dictionary<string, EncounterDef> encounters,
            Dictionary<string, StatusDef> statuses,
            Dictionary<string, AbilityDef> abilities,
            Dictionary<string, ModDef> supports,
            Dictionary<string, AbilityOrbDef> abilityOrbs,
            Dictionary<string, SupportOrbDef> supportOrbs,
            Dictionary<string, PassiveDef> passives,
            Dictionary<string, ItemDef> items,
            Dictionary<string, HeroDef> heroes,
            Dictionary<string, EnemyDef> enemies)
        {
            this.Encounters = encounters;
            this.Statuses = statuses;
            this.Abilities = abilities;
            this.Supports = supports;
            this.AbilityOrbs = abilityOrbs;
            this.SupportOrbs = supportOrbs;
            this.Passives = passives;
            this.Items = items;
            this.Heroes = heroes;
            this.Enemies = enemies;
            this.BuildTemplateIndexes();
        }

        /// <summary>
        /// Builds a catalog from template lists. EditMode tests still construct the C# catalog.
        /// </summary>
        public static GameCatalog FromTemplates(CatalogTemplateSet templates)
        {
            if (templates == null)
            {
                throw new ArgumentNullException(nameof(templates));
            }

            CatalogConversions.SplitActors(templates.Actors, out var heroes, out var enemies);
            return new GameCatalog(
                CatalogConversions.ToEncounterDefs(templates.Encounters),
                CatalogConversions.ToStatusDefs(templates.Statuses),
                CatalogConversions.ToAbilityDefs(templates.Abilities),
                CatalogConversions.CopyDictionary(templates.Supports),
                CatalogConversions.CopyDictionary(templates.AbilityOrbs),
                CatalogConversions.CopyDictionary(templates.SupportOrbs),
                CatalogConversions.ToPassiveDefs(templates.Passives),
                CatalogConversions.ToItemDefs(templates.Items),
                heroes,
                enemies);
        }

        public CatalogTemplateSet CreateTemplateSet()
        {
            return new CatalogTemplateSet(
                ToList(this.ActorTemplates),
                ToList(this.AbilityTemplates),
                ToList(this.ItemTemplates),
                ToList(this.StatusTemplates),
                ToList(this.EncounterTemplates),
                ToList(this.PassiveTemplates),
                ToList(this.EffectTemplates),
                this.Supports,
                this.AbilityOrbs,
                this.SupportOrbs);
        }

        public static ColorRgba Hex(string h)
        {
            int v = Convert.ToInt32(h, 16);
            return new ColorRgba(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }

        private static string[] T(params string[] t)
        {
            return t;
        }

        private static HexCoord V(int x, int z)
        {
            return new HexCoord(x, z);
        }

        private static SpawnDef S(string id, int x, int z)
        {
            return new SpawnDef { id = id, x = x, z = z };
        }

        private static AbilityLoadout L(string id, params string[] supports)
        {
            return new AbilityLoadout { id = id, supports = supports ?? NoSupports };
        }

        private static AbilityDef A(string id, string name, string icon, int ap, int range, TargetKind t, string[] tags, string desc, params EffectDef[] fx)
        {
            return new AbilityDef
            {
                id = id,
                name = name,
                icon = icon,
                ap = ap,
                range = range,
                target = t,
                tags = tags,
                desc = desc,
                effects = fx.ToList()
            };
        }

        private static Dictionary<string, EncounterDef> BuildEncounters()
        {
            return new Dictionary<string, EncounterDef>
            {
                ["slice1"] = new EncounterDef
                {
                    name = "Goblin Scouts",
                    type = "Combat",
                    radius = 4,
                    blocks = false,
                    rocks = new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2) },
                    heroes = new[] { S("brakka_s1", -3, 1), S("vex_s1", -3, 2) },
                    enemies = new[] { S("grunt", 3, -1), S("archer", 3, 1) }
                },
                ["slice2a"] = new EncounterDef
                {
                    name = "Tactical Introduction",
                    type = "Combat",
                    radius = 5,
                    blocks = false,
                    statuses = true,
                    rocks = new[] { V(0, -1), V(0, 1), V(1, -2) },
                    heroes = new[] { S("brakka_s2", -4, 1), S("iona_s2", -4, 2), S("vex_s2", -3, 0), S("orin_s2", -3, 3) },
                    enemies = new[] { S("bruiser", 3, 0), S("skirmisher", 4, -2), S("skirmisher", 3, 2) }
                },
                ["slice2b"] = new EncounterDef
                {
                    name = "Role Coordination",
                    type = "Combat",
                    radius = 5,
                    blocks = false,
                    statuses = true,
                    rocks = new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2), V(2, 1) },
                    heroes = new[] { S("brakka_s2", -4, 1), S("iona_s2", -4, 2), S("vex_s2", -3, 0), S("orin_s2", -3, 3) },
                    enemies = new[] { S("bruiser", 3, 0), S("skirmisher", 4, -2), S("caster", 4, 1) }
                },
                ["slice3"] = new EncounterDef
                {
                    name = "Orb Workshop Ambush",
                    type = "Combat",
                    radius = 5,
                    blocks = false,
                    statuses = true,
                    orbs = true,
                    equipment = true,
                    rocks = new[] { V(0, -1), V(0, 1), V(1, -2) },
                    heroes = new[] { S("brakka_s3", -4, 1), S("iona_s3", -4, 2), S("vex_s3", -3, 0), S("orin_s3", -3, 3) },
                    enemies = new[] { S("bruiser", 3, 0), S("skirmisher", 4, -2), S("skirmisher", 3, 2) }
                },
                ["slice4"] = new EncounterDef
                {
                    name = "Buildcraft Ambush",
                    type = "Combat",
                    radius = 5,
                    blocks = false,
                    statuses = true,
                    orbs = true,
                    builds = true,
                    passives = true,
                    equipment = true,
                    rocks = new[] { V(0, -1), V(0, 1), V(1, -2) },
                    heroes = new[] { S("brakka_s4", -4, 1), S("iona_s4", -4, 2), S("vex_s4", -3, 0), S("orin_s4", -3, 3) },
                    enemies = new[] { S("bruiser", 3, 0), S("skirmisher", 4, -2), S("skirmisher", 3, 2) }
                },
                ["prototype"] = new EncounterDef
                {
                    name = "Goblin Warband",
                    type = "Combat",
                    radius = 5,
                    blocks = true,
                    statuses = true,
                    supports = true,
                    passives = true,
                    equipment = true,
                    telegraphs = true,
                    rocks = new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2), V(2, 1) },
                    heroes = new[] { S("brakka", -4, 2), S("iona", -3, 2), S("vex", -4, 1), S("orin", -3, 3) },
                    enemies = new[] { S("grunt", 3, 0), S("grunt", 3, 2), S("archer", 4, -2), S("archer", 3, -2), S("shaman", 4, 1), S("brute", 4, 0) }
                },
            };
        }

        private static Dictionary<string, StatusDef> BuildStatuses()
        {
            return new Dictionary<string, StatusDef>
            {
                ["burn"] = new StatusDef { id = "burn", name = "Burn", dot = 3, color = Hex("FF8A3D") },
                ["bleed"] = new StatusDef { id = "bleed", name = "Bleed", dot = 2, stacks = true, color = Hex("E0484A") },
                ["stun"] = new StatusDef { id = "stun", name = "Stunned", preventsActions = true, color = Hex("F2D45C") },
                ["root"] = new StatusDef { id = "root", name = "Rooted", preventsMovement = true, color = Hex("7FD3F2") },
                ["taunt"] = new StatusDef { id = "taunt", name = "Taunted", forcesTarget = true, color = Hex("F29B52") },
                ["guard"] = new StatusDef { id = "guard", name = "Defending", armor = 4, appliesDefensiveArmorBonus = true, color = Hex("9FB8D8") },
                ["bulwark"] = new StatusDef { id = "bulwark", name = "Shield Wall", armor = 6, color = Hex("7EA0C8") },
                ["shield"] = new StatusDef { id = "shield", name = "Shield", absorbsDamage = true, color = Hex("8FE3FF") },
                ["weaken"] = new StatusDef { id = "weaken", name = "Weakened", mult = 0.75f, modifiesOutgoingDamage = true, color = Hex("B58FD8") },
                ["stealth"] = new StatusDef { id = "stealth", name = "Stealth", grantsStealth = true, color = Hex("8A8F9A") },
            };
        }

        private static Dictionary<string, AbilityDef> BuildAbilities()
        {
            return new List<AbilityDef>
            {
                A("attack", "Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Basic attack at weapon range.", EffectDef.Dmg(4, 6, StatKind.Str)),
                A("defend", "Defend", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Brace and gain Defending until your next turn.", EffectDef.Status("guard", 1)),
                A("melee_attack", "Melee Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike an adjacent enemy.", EffectDef.Dmg(4, 6, StatKind.Str)),
                A("ranged_attack", "Ranged Attack", "crosshair", 2, 5, TargetKind.Enemy, T("attack", "ranged"), "Shoot an enemy up to 5 tiles away. Rocks block line of sight.", EffectDef.Dmg(3, 5, StatKind.Dex)),
                A("heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A brutal melee blow.", EffectDef.Dmg(5, 8, StatKind.Str)),
                A("taunt", "Taunt", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 tiles must attack you on their next turn.", EffectDef.Status("taunt", 1)).Aoe(2, AffectsKind.Enemy).Cd(2),
                A("shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Raise a shield wall: +6 armor until your next turn.", EffectDef.Status("bulwark", 1)),
                A("smite", "Smite", "hammer", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike with a blessed mace.", EffectDef.Dmg(4, 6, StatKind.Str)),
                A("heal", "Mending Light", "heart", 2, 4, TargetKind.Ally, T("heal", "spell"), "Restore health to an ally.", EffectDef.Heal(6, 9, StatKind.Wis)),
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
                A("mend", "Mend", "first-aid", 3, 4, TargetKind.Ally, T("heal", "spell"), "Heal a wounded ally.", EffectDef.Heal(5, 7, StatKind.Wis)),
                A("hex", "Hex", "skull", 3, 5, TargetKind.Enemy, T("spell"), "A weakening curse.", EffectDef.Dmg(1, 2, StatKind.Int), EffectDef.Status("weaken", 2)),
                A("smash", "Smash", "hand-fist", 3, 1, TargetKind.Enemy, T("attack", "melee"), "A crushing blow.", EffectDef.Dmg(5, 8, StatKind.Str)),
                A("ground_slam", "Ground Slam", "hammer", 4, 3, TargetKind.Area, T("attack", "aoe"), "Telegraphed: marks an area, then smashes it at the start of its next turn.", EffectDef.Dmg(8, 11, StatKind.Str)).Aoe(1, AffectsKind.Enemy).Cd(2).Telegraphed(),
                A("s2_strike", "Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A solid melee blow.", EffectDef.Dmg(4, 6, StatKind.Str)),
                A("s2_guard", "Guard", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Brace: gain temporary damage reduction until your next turn.", EffectDef.Status("guard", 1)),
                A("s2_challenge", "Challenge", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 tiles must attack you on their next turn.", EffectDef.Status("taunt", 1)).Aoe(2, AffectsKind.Enemy).Cd(2),
                A("s2_smite", "Smite", "hammer", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike with a blessed mace.", EffectDef.Dmg(3, 5, StatKind.Str)),
                A("s2_heal", "Heal", "heart", 2, 4, TargetKind.Ally, T("heal", "spell"), "Restore health to an ally.", EffectDef.Heal(6, 9, StatKind.Wis)),
                A("s2_ward", "Ward", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "spell", "defensive"), "Protect an ally with temporary damage reduction until their next turn.", EffectDef.Status("guard", 1)),
                A("s2_stab", "Stab", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A precise melee stab.", EffectDef.Dmg(4, 7, StatKind.Dex)),
                A("s2_step", "Shadowstep", "ghost", 1, 4, TargetKind.Tile, T("movement"), "Teleport to an empty tile, ignoring obstacles.", EffectDef.Teleport()),
                A("s2_hamstring", "Hamstring", "lightning", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Cut an adjacent enemy so they cannot move on their next turn.", EffectDef.Dmg(2, 4, StatKind.Dex), EffectDef.Status("root", 1)).Cd(1),
                A("s2_bolt", "Arc Bolt", "fire", 2, 5, TargetKind.Enemy, T("spell", "ranged", "projectile"), "Hurl a bolt of force at a distant enemy. Rocks block line of sight.", EffectDef.Dmg(4, 6, StatKind.Int)),
                A("s2_burst", "Arc Burst", "bomb", 3, 5, TargetKind.Area, T("spell", "aoe"), "Detonate arcane force in a small area.", EffectDef.Dmg(3, 5, StatKind.Int)).Aoe(1, AffectsKind.Enemy).Cd(1),
                A("s2_snare", "Frost Snare", "snowflake", 2, 4, TargetKind.Enemy, T("spell", "ranged", "control"), "Chill an enemy so they cannot move on their next turn.", EffectDef.Dmg(1, 3, StatKind.Int), EffectDef.Status("root", 1)),
                A("s2_crush", "Crush", "hand-fist", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A heavy melee blow.", EffectDef.Dmg(5, 7, StatKind.Str)),
                A("s2_lunge", "Lunge", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A quick strike against a nearby foe.", EffectDef.Dmg(3, 5, StatKind.Dex)),
                A("s2_hexbolt", "Hex Bolt", "skull", 2, 5, TargetKind.Enemy, T("spell", "ranged"), "A ranged curse bolt. Rocks block line of sight.", EffectDef.Dmg(3, 5, StatKind.Int)),
                A("s2_cinder", "Cinder Burst", "bomb", 3, 4, TargetKind.Area, T("spell", "aoe"), "Scorch a small area from a distance.", EffectDef.Dmg(3, 5, StatKind.Int)).Aoe(1, AffectsKind.Enemy).Cd(1),
                A("s3_fireball", "Fireball", "bomb", 4, 5, TargetKind.Area, T("spell", "aoe", "fire"), "Explode a fireball in a target area.", EffectDef.Dmg(4, 6, StatKind.Int)).Aoe(1, AffectsKind.Enemy).Cd(1),
                A("s3_heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A brutal melee blow.", EffectDef.Dmg(6, 9, StatKind.Str)),
                A("s3_healing_light", "Healing Light", "heart", 2, 4, TargetKind.Ally, T("heal", "spell"), "Restore health to an ally.", EffectDef.Heal(6, 9, StatKind.Wis)),
                A("s3_frost_nova", "Frost Nova", "snowflake", 3, 0, TargetKind.Self, T("spell", "aoe", "control", "frost"), "Burst frost around you, damaging and rooting nearby enemies.", EffectDef.Dmg(3, 5, StatKind.Int), EffectDef.Status("root", 1)).Aoe(2, AffectsKind.Enemy).Cd(2),
                A("s3_shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Raise a shield wall: +6 armor until your next turn.", EffectDef.Status("bulwark", 1)),
                A("s3_shadowstep", "Shadowstep", "ghost", 1, 4, TargetKind.Tile, T("movement"), "Teleport to an empty tile, ignoring obstacles.", EffectDef.Teleport()),
                A("cleave", "Cleave", "sword", 3, 0, TargetKind.Self, T("attack", "melee", "aoe"), "Sweep your weapon through adjacent enemies.", EffectDef.Dmg(4, 6, StatKind.Str)).Aoe(1, AffectsKind.Enemy).Cd(1),
                A("shield_bash", "Shield Bash", "shield", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Bash an adjacent enemy, damaging and stunning them.", EffectDef.Dmg(3, 5, StatKind.Str), EffectDef.Status("stun", 1)).Cd(2),
                A("charge", "Charge", "ghost", 1, 3, TargetKind.Tile, T("movement"), "Rush to an empty tile, ignoring obstacles.", EffectDef.Teleport()),
                A("prayer_of_healing", "Prayer of Healing", "heart", 3, 3, TargetKind.Area, T("heal", "spell", "aoe"), "Restore health to allies in a small area.", EffectDef.Heal(4, 7, StatKind.Int)).Aoe(1, AffectsKind.Ally).Cd(1),
                A("mass_ward", "Mass Ward", "shield-plus", 3, 3, TargetKind.Area, T("buff", "spell", "aoe", "defensive"), "Grant Guard to allies in a small area.", EffectDef.Status("guard", 1)).Aoe(1, AffectsKind.Ally).Cd(2),
                A("sanctuary", "Sanctuary", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "spell", "defensive"), "Shelter an ally in holy light, absorbing 8 damage.", EffectDef.Status("shield", 2, 8)).Cd(2),
                A("hamstring", "Hamstring", "lightning", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Cut an adjacent enemy so they cannot move on their next turn.", EffectDef.Dmg(2, 4, StatKind.Dex), EffectDef.Status("root", 1)).Cd(1),
                A("stealth", "Stealth", "eye", 2, 0, TargetKind.Self, T("utility"), "Slip from sight. Enemies ignore you until you attack.", EffectDef.Status("stealth", 2)).Cd(2),
                A("smoke_bomb", "Smoke Bomb", "ghost", 2, 0, TargetKind.Self, T("defensive", "buff"), "Vanish into smoke: +4 armor until your next turn.", EffectDef.Status("guard", 1)),
                A("blink", "Blink", "ghost", 1, 4, TargetKind.Tile, T("movement", "spell"), "Teleport to an empty tile, ignoring obstacles.", EffectDef.Teleport()),
                A("ice_block", "Ice Block", "snowflake", 2, 0, TargetKind.Self, T("defensive", "spell", "frost"), "Encases you in ice, absorbing 12 damage.", EffectDef.Status("shield", 2, 12)).Cd(2),
            }.ToDictionary(a => a.id);
        }

        private static Dictionary<string, ModDef> BuildSupports()
        {
            return new Dictionary<string, ModDef>
            {
                ["multishot"] = new ModDef { name = "Multiple Projectiles", requires = T("projectile"), projectiles = 2, damageMult = 0.7f, desc = "+2 projectiles, 70% damage each" },
                ["ignite"] = new ModDef { name = "Ignite", requires = T("spell", "attack"), addEffect = EffectDef.Status("burn", 2), desc = "Hits apply Burn" },
                ["reach"] = new ModDef { name = "Extended Reach", requires = T("ranged"), range = 2, desc = "+2 range" },
                ["enfeeble"] = new ModDef { name = "Enfeeble", requires = T("attack", "spell"), addEffect = EffectDef.Status("weaken", 2), desc = "Hits apply Weakened" },
                ["efficiency"] = new ModDef { name = "Efficiency", requires = T("attack", "spell"), ap = -1, damageMult = 0.85f, desc = "-1 AP cost, 85% damage" },
                ["amplify"] = new ModDef { name = "Amplify", requires = T("aoe"), aoe = 1, ap = 1, desc = "+1 area radius, +1 AP cost" },
                ["lingering"] = new ModDef { name = "Lingering", requires = T("control", "buff"), duration = 1, desc = "Statuses last 1 turn longer" },
            };
        }

        private static Dictionary<string, AbilityOrbDef> BuildAbilityOrbs()
        {
            return new Dictionary<string, AbilityOrbDef>
            {
                ["orb_fireball"] = new AbilityOrbDef { id = "orb_fireball", name = "Fireball Orb", desc = "Grants Fireball, a ranged area damage spell.", abilityId = "s3_fireball" },
                ["orb_heavy_strike"] = new AbilityOrbDef { id = "orb_heavy_strike", name = "Heavy Strike Orb", desc = "Grants Heavy Strike, a high-damage melee attack.", abilityId = "s3_heavy_strike" },
                ["orb_healing_light"] = new AbilityOrbDef { id = "orb_healing_light", name = "Healing Light Orb", desc = "Grants Healing Light, a single-target heal.", abilityId = "s3_healing_light" },
                ["orb_frost_nova"] = new AbilityOrbDef { id = "orb_frost_nova", name = "Frost Nova Orb", desc = "Grants Frost Nova, area damage and crowd control.", abilityId = "s3_frost_nova" },
                ["orb_shield_wall"] = new AbilityOrbDef { id = "orb_shield_wall", name = "Shield Wall Orb", desc = "Grants Shield Wall, a warrior tank defensive brace.", abilityId = "s3_shield_wall" },
                ["orb_shadowstep"] = new AbilityOrbDef { id = "orb_shadowstep", name = "Shadowstep Orb", desc = "Grants Shadowstep, a teleport to reposition.", abilityId = "s3_shadowstep" },
                ["orb_taunt"] = new AbilityOrbDef { id = "orb_taunt", name = "Taunt Orb", desc = "Grants Taunt, forcing nearby enemies to attack you.", abilityId = "taunt" },
                ["orb_blessing"] = new AbilityOrbDef { id = "orb_blessing", name = "Blessing Orb", desc = "Grants Blessing, shielding allies in an area.", abilityId = "blessing" },
                ["orb_backstab"] = new AbilityOrbDef { id = "orb_backstab", name = "Backstab Orb", desc = "Grants Backstab, a precise high-damage stab.", abilityId = "stab" },
                ["orb_kidney_shot"] = new AbilityOrbDef { id = "orb_kidney_shot", name = "Kidney Shot Orb", desc = "Grants Kidney Shot, a melee stun.", abilityId = "kidney_shot" },
                ["orb_cleave"] = new AbilityOrbDef { id = "orb_cleave", name = "Cleave Orb", desc = "Grants Cleave, a melee sweep through adjacent enemies.", abilityId = "cleave" },
                ["orb_shield_bash"] = new AbilityOrbDef { id = "orb_shield_bash", name = "Shield Bash Orb", desc = "Grants Shield Bash, a stunning melee blow.", abilityId = "shield_bash" },
                ["orb_charge"] = new AbilityOrbDef { id = "orb_charge", name = "Charge Orb", desc = "Grants Charge, a short rush to reposition.", abilityId = "charge" },
                ["orb_prayer_of_healing"] = new AbilityOrbDef { id = "orb_prayer_of_healing", name = "Prayer of Healing Orb", desc = "Grants Prayer of Healing, an area heal.", abilityId = "prayer_of_healing" },
                ["orb_mass_ward"] = new AbilityOrbDef { id = "orb_mass_ward", name = "Mass Ward Orb", desc = "Grants Mass Ward, protecting nearby allies.", abilityId = "mass_ward" },
                ["orb_sanctuary"] = new AbilityOrbDef { id = "orb_sanctuary", name = "Sanctuary Orb", desc = "Grants Sanctuary, a holy shield for an ally.", abilityId = "sanctuary" },
                ["orb_throwing_knives"] = new AbilityOrbDef { id = "orb_throwing_knives", name = "Throwing Knives Orb", desc = "Grants Throwing Knives, a ranged rogue attack.", abilityId = "knives" },
                ["orb_hamstring"] = new AbilityOrbDef { id = "orb_hamstring", name = "Hamstring Orb", desc = "Grants Hamstring, a melee cut that roots the target.", abilityId = "s2_hamstring" },
                ["orb_stealth"] = new AbilityOrbDef { id = "orb_stealth", name = "Stealth Orb", desc = "Grants Stealth, hiding from enemies until you attack.", abilityId = "stealth" },
                ["orb_smoke_bomb"] = new AbilityOrbDef { id = "orb_smoke_bomb", name = "Smoke Bomb Orb", desc = "Grants Smoke Bomb, a rogue defensive vanish.", abilityId = "smoke_bomb" },
                ["orb_firebolt"] = new AbilityOrbDef { id = "orb_firebolt", name = "Firebolt Orb", desc = "Grants Firebolt, a single-target fire spell.", abilityId = "firebolt" },
                ["orb_frost_snare"] = new AbilityOrbDef { id = "orb_frost_snare", name = "Frost Snare Orb", desc = "Grants Frost Snare, rooting a distant enemy.", abilityId = "chill" },
                ["orb_blink"] = new AbilityOrbDef { id = "orb_blink", name = "Blink Orb", desc = "Grants Blink, a mage teleport to reposition.", abilityId = "blink" },
                ["orb_ice_block"] = new AbilityOrbDef { id = "orb_ice_block", name = "Ice Block Orb", desc = "Grants Ice Block, a mage defensive freeze.", abilityId = "ice_block" },
                ["orb_challenge"] = new AbilityOrbDef { id = "orb_challenge", name = "Challenge Orb", desc = "Grants Challenge, forcing nearby enemies to attack you.", abilityId = "s2_challenge" },
                ["orb_ward"] = new AbilityOrbDef { id = "orb_ward", name = "Ward Orb", desc = "Grants Ward, protecting an ally with Defending.", abilityId = "s2_ward" },
            };
        }

        private static Dictionary<string, SupportOrbDef> BuildSupportOrbs()
        {
            return new Dictionary<string, SupportOrbDef>
            {
                ["support_increased_area"] = new SupportOrbDef
                {
                    id = "support_increased_area",
                    name = "Increased Area",
                    desc = "Expands the ability's affected area by 1.",
                    requiresArea = true,
                    aoe = 1
                },
                ["support_increased_damage"] = new SupportOrbDef
                {
                    id = "support_increased_damage",
                    name = "Increased Damage",
                    desc = "Increases damage dealt by 30%.",
                    requiresDamage = true,
                    damageMult = 1.3f
                },
                ["support_multicast"] = new SupportOrbDef
                {
                    id = "support_multicast",
                    name = "Multicast",
                    desc = "Repeats the ability once at 70% effectiveness.",
                    requiresRepeatableEffects = true,
                    uniquePerAbility = true,
                    extraCasts = 1,
                    damageMult = 0.7f
                },
                ["support_burning"] = new SupportOrbDef
                {
                    id = "support_burning",
                    name = "Burning",
                    desc = "Hits apply Burn for 2 turns.",
                    requiresDamage = true,
                    uniquePerAbility = true,
                    addEffect = EffectDef.Status("burn", 2)
                },
                ["support_extended_range"] = new SupportOrbDef
                {
                    id = "support_extended_range",
                    name = "Extended Range",
                    desc = "Increases targeting range by 2.",
                    requiresPositiveRange = true,
                    range = 2
                },
                ["support_reduced_cost"] = new SupportOrbDef
                {
                    id = "support_reduced_cost",
                    name = "Reduced Cost",
                    desc = "Reduces AP cost by 1, to a minimum of 1.",
                    ap = -1
                },
            };
        }

        private static Dictionary<string, PassiveDef> BuildPassives()
        {
            return new Dictionary<string, PassiveDef>
            {
                ["bloodlust"] = new PassiveDef { id = "bloodlust", name = "Bloodlust", onKillAP = 2, desc = "Killing an enemy restores 2 AP" },
                ["regen"] = new PassiveDef { id = "regen", name = "Regeneration", turnStartHeal = 2, desc = "Heal 2 at the start of your turn" },
                ["opportunist"] = new PassiveDef { id = "opportunist", name = "Opportunist", bonusVs = T("stun", "root", "taunt"), bonusMult = 1.5f, desc = "+50% damage to stunned, rooted or taunted enemies" },
                ["arcane_flow"] = new PassiveDef { id = "arcane_flow", name = "Arcane Flow", firstSpellDiscount = 1, desc = "Your first spell each turn costs 1 less AP" },
                ["passive_vitality"] = new PassiveDef { id = "passive_vitality", name = "Vitality", trigger = PassiveTrigger.Always, effect = PassiveEffectKind.MaxHealth, amount = 8, desc = "Increases maximum health by 8." },
                ["passive_precision"] = new PassiveDef { id = "passive_precision", name = "Precision", trigger = PassiveTrigger.Always, effect = PassiveEffectKind.CritChance, amount = 10, desc = "Increases critical hit chance by 10%." },
                ["passive_retaliation"] = new PassiveDef { id = "passive_retaliation", name = "Retaliation", trigger = PassiveTrigger.DamageReceived, effect = PassiveEffectKind.Retaliate, amount = 3, desc = "Deals 3 damage to an attacker that strikes this character." },
                ["passive_executioner"] = new PassiveDef { id = "passive_executioner", name = "Executioner", trigger = PassiveTrigger.AttackPerformed, effect = PassiveEffectKind.BonusVsLowHealth, healthThreshold = 0.4f, multiplier = 1.4f, desc = "Deals 40% more damage to enemies below 40% health." },
                ["passive_momentum"] = new PassiveDef { id = "passive_momentum", name = "Momentum", trigger = PassiveTrigger.EnemyDefeated, effect = PassiveEffectKind.Momentum, amount = 3, desc = "After defeating an enemy, gain +3 damage until the end of the turn." },
                ["passive_bulwark"] = new PassiveDef { id = "passive_bulwark", name = "Bulwark", trigger = PassiveTrigger.DamageReceived, effect = PassiveEffectKind.DamageReductionAboveThreshold, healthThreshold = 0.6f, multiplier = 0.75f, desc = "Takes 25% less damage while above 60% health." },
                ["passive_opportunist"] = new PassiveDef { id = "passive_opportunist", name = "Opportunist Orb", trigger = PassiveTrigger.AttackPerformed, effect = PassiveEffectKind.BonusVsControlled, multiplier = 1.35f, desc = "Deals 35% more damage to stunned, rooted, or taunted enemies." },
                ["passive_renewal"] = new PassiveDef { id = "passive_renewal", name = "Renewal", trigger = PassiveTrigger.EncounterEnd, effect = PassiveEffectKind.RestoreHealth, amount = 6, desc = "Restores 6 health after an encounter." },
                ["passive_focus"] = new PassiveDef { id = "passive_focus", name = "Focus", trigger = PassiveTrigger.Always, effect = PassiveEffectKind.CritChance, amount = 5, desc = "Increases critical hit chance by 5%." },
                ["passive_ironhide"] = new PassiveDef { id = "passive_ironhide", name = "Ironhide", trigger = PassiveTrigger.Always, effect = PassiveEffectKind.MaxHealth, amount = 4, desc = "Increases maximum health by 4." },
            };
        }

        private static Dictionary<string, ItemDef> BuildItems()
        {
            return new Dictionary<string, ItemDef>
            {
                ["iron_sword"] = new ItemDef { id = "iron_sword", name = "Iron Sword", slot = "weapon", range = 1, str = 1, damage = 1, desc = "+1 STR, +1 damage. Attack range 1." },
                ["serrated_blade"] = new ItemDef { id = "serrated_blade", name = "Serrated Blade", slot = "weapon", range = 1, str = 1, perkKind = EquipmentPerkKind.AbilityMod, perk = new ModDef { name = "Serrated", requires = T("melee"), addEffect = EffectDef.Status("bleed", 3) }, desc = "+1 STR. Melee hits apply Bleed. Attack range 1." },
                ["hunter_edge"] = new ItemDef { id = "hunter_edge", name = "Hunter's Edge", slot = "weapon", range = 1, dex = 1, damage = 1, perkKind = EquipmentPerkKind.BonusVsControlled, perkMult = 1.4f, desc = "+1 DEX, +1 damage. +40% damage to controlled enemies. Attack range 1." },
                ["blessed_mace"] = new ItemDef { id = "blessed_mace", name = "Blessed Mace", slot = "weapon", range = 1, str = 1, wis = 1, desc = "+1 STR, +1 WIS. Attack range 1." },
                ["viper_fang"] = new ItemDef { id = "viper_fang", name = "Viper Fang", slot = "weapon", range = 1, dex = 2, critChance = 5, desc = "+2 DEX, +5% crit chance. Attack range 1." },
                ["emberwood_staff"] = new ItemDef { id = "emberwood_staff", name = "Emberwood Staff", slot = "weapon", range = 2, intl = 2, desc = "+2 INT. Attack range 2." },
                ["executioner_axe"] = new ItemDef { id = "executioner_axe", name = "Executioner Axe", slot = "weapon", range = 1, str = 2, perkKind = EquipmentPerkKind.BonusVsLowHealth, perkMult = 1.3f, desc = "+2 STR. +30% damage to enemies below 40% health. Attack range 1." },
                ["oak_bow"] = new ItemDef { id = "oak_bow", name = "Oak Bow", slot = "weapon", range = 5, dex = 1, desc = "+1 DEX. Attack range 5." },
                ["war_hammer"] = new ItemDef { id = "war_hammer", name = "War Hammer", slot = "weapon", range = 1, str = 2, damage = 1, desc = "+2 STR, +1 damage. Attack range 1." },
                ["chain_vest"] = new ItemDef { id = "chain_vest", name = "Chain Vest", slot = "armor", armor = 1, con = 1, desc = "+1 armor, +1 CON." },
                ["bulwark_plate"] = new ItemDef { id = "bulwark_plate", name = "Bulwark Plate", slot = "armor", armor = 2, maxHp = 4, perkKind = EquipmentPerkKind.AbilityMod, perk = new ModDef { name = "Bulwark", requires = T("defensive"), duration = 1 }, desc = "+2 armor, +4 max HP. Defensive buffs last 1 turn longer." },
                ["aegis_mail"] = new ItemDef { id = "aegis_mail", name = "Aegis Mail", slot = "armor", armor = 2, perkKind = EquipmentPerkKind.DefensiveAbilityBonus, perkAmount = 3, desc = "+2 armor. Defensive abilities grant 3 extra armor." },
                ["leather_coat"] = new ItemDef { id = "leather_coat", name = "Leather Coat", slot = "armor", armor = 1, dex = 1, desc = "+1 armor, +1 DEX." },
                ["silk_robe"] = new ItemDef { id = "silk_robe", name = "Silk Robe", slot = "armor", intl = 1, wis = 1, desc = "+1 INT, +1 WIS." },
                ["scout_cloak"] = new ItemDef { id = "scout_cloak", name = "Scout Cloak", slot = "armor", armor = 1, dex = 1, desc = "+1 armor, +1 DEX." },
                ["iron_ring"] = new ItemDef { id = "iron_ring", name = "Iron Ring", slot = "accessory", con = 1, desc = "+1 CON." },
                ["pendant_mercy"] = new ItemDef { id = "pendant_mercy", name = "Pendant of Mercy", slot = "accessory", wis = 1, perkKind = EquipmentPerkKind.AbilityMod, perk = new ModDef { name = "Mercy", requires = T("heal"), addEffect = EffectDef.Status("shield", 2, 4) }, desc = "+1 WIS. Heals also grant a 4-point Shield." },
                ["focus_band"] = new ItemDef { id = "focus_band", name = "Focus Band", slot = "accessory", wis = 1, perkKind = EquipmentPerkKind.AfterHealBonus, perkAmount = 3, perkAp = 1, desc = "+1 WIS. After using a healing ability, restore 3 health and gain 1 AP." },
                ["luck_charm"] = new ItemDef { id = "luck_charm", name = "Luck Charm", slot = "accessory", dex = 1, critChance = 5, desc = "+1 DEX, +5% crit chance." },
                ["health_potion"] = new ItemDef { id = "health_potion", name = "Health Potion", slot = "consumable", usable = true, desc = "Drink to consume. Restores health during an expedition." },
            };
        }

        private static Dictionary<string, HeroDef> BuildHeroes()
        {
            return new Dictionary<string, HeroDef>
            {
                ["brakka_s1"] = new HeroDef
                {
                    name = "Brakka", cls = "Fighter", roles = "Melee / Frontline", color = Hex("4A7BD0"),
                    str = 5, dex = 2, intl = 1, con = 5, wis = 2, armor = 1, moveRange = 4, initiative = 3,
                    abilities = Array.Empty<AbilityLoadout>()
                },
                ["vex_s1"] = new HeroDef
                {
                    name = "Vex", cls = "Ranger", roles = "Ranged / Skirmisher", color = Hex("4FB477"),
                    str = 2, dex = 6, intl = 1, con = 3, wis = 2, armor = 0, moveRange = 5, initiative = 6,
                    attackRange = 5,
                    abilities = Array.Empty<AbilityLoadout>()
                },
                ["brakka"] = new HeroDef
                {
                    name = "Brakka", cls = "Warrior", roles = "Tank / Damage", color = Hex("4A7BD0"),
                    str = 6, dex = 3, intl = 1, con = 7, wis = 2, armor = 1, moveRange = 6, initiative = 3,
                    equipment = T("serrated_blade", "bulwark_plate", "iron_ring"), passives = T("bloodlust"),
                    abilities = new[] { L("heavy_strike"), L("taunt") }
                },
                ["iona"] = new HeroDef
                {
                    name = "Iona", cls = "Cleric", roles = "Healer / Support", color = Hex("E8C55A"),
                    str = 3, dex = 2, intl = 5, con = 5, wis = 5, armor = 1, moveRange = 6, initiative = 2,
                    equipment = T("blessed_mace", "chain_vest", "pendant_mercy"), passives = T("regen"),
                    abilities = new[] { L("heal"), L("blessing", "lingering") }
                },
                ["vex"] = new HeroDef
                {
                    name = "Vex", cls = "Rogue", roles = "Damage / Controller", color = Hex("4FB477"),
                    str = 3, dex = 7, intl = 2, con = 4, wis = 3, armor = 0, moveRange = 6, initiative = 7,
                    equipment = T("viper_fang", "leather_coat"), passives = T("opportunist"),
                    abilities = new[] { L("knives", "reach", "enfeeble"), L("shadowstep"), L("kidney_shot") }
                },
                ["orin"] = new HeroDef
                {
                    name = "Orin", cls = "Mage", roles = "Damage / Controller", color = Hex("9B6BE0"),
                    str = 1, dex = 4, intl = 7, con = 3, wis = 3, armor = 0, moveRange = 6, initiative = 4,
                    equipment = T("emberwood_staff", "silk_robe"), passives = T("arcane_flow"),
                    abilities = new[] { L("firebolt", "multishot", "ignite"), L("fireball", "amplify"), L("chill") }
                },
                ["brakka_s2"] = new HeroDef
                {
                    name = "Brakka", cls = "Warrior", roles = "Tank / Damage", color = Hex("4A7BD0"),
                    str = 6, dex = 2, intl = 1, con = 7, wis = 2, armor = 2, moveRange = 4, initiative = 3,
                    abilities = new[] { L("s2_challenge") }
                },
                ["iona_s2"] = new HeroDef
                {
                    name = "Iona", cls = "Cleric", roles = "Healer / Support", color = Hex("E8C55A"),
                    str = 3, dex = 2, intl = 6, con = 5, wis = 6, armor = 1, moveRange = 4, initiative = 2,
                    abilities = new[] { L("s2_heal"), L("s2_ward") }
                },
                ["vex_s2"] = new HeroDef
                {
                    name = "Vex", cls = "Rogue", roles = "Damage / Controller", color = Hex("4FB477"),
                    str = 3, dex = 7, intl = 2, con = 4, wis = 3, armor = 0, moveRange = 5, initiative = 7,
                    abilities = new[] { L("s2_step"), L("s2_hamstring") }
                },
                ["orin_s2"] = new HeroDef
                {
                    name = "Orin", cls = "Mage", roles = "Damage / Controller", color = Hex("9B6BE0"),
                    str = 1, dex = 3, intl = 7, con = 3, wis = 3, armor = 0, moveRange = 4, initiative = 4,
                    abilities = new[] { L("s2_bolt"), L("s2_burst"), L("s2_snare") }
                },
                ["brakka_s3"] = new HeroDef
                {
                    name = "Brakka", cls = "Warrior", roles = "Tank / Damage", color = Hex("4A7BD0"),
                    str = 6, dex = 2, intl = 1, con = 7, wis = 2, armor = 2, moveRange = 4, initiative = 3,
                    equipment = T("serrated_blade", "bulwark_plate"),
                    abilities = Array.Empty<AbilityLoadout>(),
                    startingAbilityOrbs = T("orb_taunt", "orb_heavy_strike")
                },
                ["iona_s3"] = new HeroDef
                {
                    name = "Iona", cls = "Cleric", roles = "Healer / Support", color = Hex("E8C55A"),
                    str = 3, dex = 2, intl = 6, con = 5, wis = 6, armor = 1, moveRange = 4, initiative = 2,
                    equipment = T("blessed_mace", "chain_vest"),
                    abilities = Array.Empty<AbilityLoadout>(),
                    startingAbilityOrbs = T("orb_healing_light", "orb_blessing")
                },
                ["vex_s3"] = new HeroDef
                {
                    name = "Vex", cls = "Rogue", roles = "Damage / Controller", color = Hex("4FB477"),
                    str = 3, dex = 7, intl = 2, con = 4, wis = 3, armor = 0, moveRange = 5, initiative = 7,
                    equipment = T("viper_fang", "leather_coat"),
                    abilities = Array.Empty<AbilityLoadout>(),
                    startingAbilityOrbs = T("orb_backstab", "orb_kidney_shot")
                },
                ["orin_s3"] = new HeroDef
                {
                    name = "Orin", cls = "Mage", roles = "Damage / Controller", color = Hex("9B6BE0"),
                    str = 1, dex = 3, intl = 7, con = 3, wis = 3, armor = 0, moveRange = 4, initiative = 4,
                    equipment = T("emberwood_staff", "silk_robe"),
                    abilities = Array.Empty<AbilityLoadout>(),
                    startingAbilityOrbs = T("orb_fireball", "orb_frost_nova")
                },
                ["brakka_s4"] = new HeroDef
                {
                    name = "Brakka", cls = "Warrior", roles = "Tank / Damage", color = Hex("4A7BD0"),
                    str = 6, dex = 2, intl = 1, con = 7, wis = 2, armor = 2, moveRange = 4, initiative = 3,
                    abilities = Array.Empty<AbilityLoadout>()
                },
                ["iona_s4"] = new HeroDef
                {
                    name = "Iona", cls = "Cleric", roles = "Healer / Support", color = Hex("E8C55A"),
                    str = 3, dex = 2, intl = 6, con = 5, wis = 6, armor = 1, moveRange = 4, initiative = 2,
                    abilities = Array.Empty<AbilityLoadout>()
                },
                ["vex_s4"] = new HeroDef
                {
                    name = "Vex", cls = "Rogue", roles = "Damage / Controller", color = Hex("4FB477"),
                    str = 3, dex = 7, intl = 2, con = 4, wis = 3, armor = 0, moveRange = 5, initiative = 7,
                    abilities = Array.Empty<AbilityLoadout>()
                },
                ["orin_s4"] = new HeroDef
                {
                    name = "Orin", cls = "Mage", roles = "Damage / Controller", color = Hex("9B6BE0"),
                    str = 1, dex = 3, intl = 7, con = 3, wis = 3, armor = 0, moveRange = 4, initiative = 4,
                    abilities = Array.Empty<AbilityLoadout>()
                },
            };
        }

        private static Dictionary<string, EnemyDef> BuildEnemies()
        {
            return new Dictionary<string, EnemyDef>
            {
                ["grunt"] = new EnemyDef { name = "Goblin Grunt", shortName = "Grunt", hp = 18, armor = 1, moveRange = 4, initiative = 3, attackRange = 1, color = Hex("C8503C"), scale = 0.85f, str = 4, dex = 3, intl = 1, con = 3, wis = 1, ai = "melee", abilities = Array.Empty<string>() },
                ["archer"] = new EnemyDef { name = "Goblin Archer", shortName = "Archer", hp = 12, armor = 0, moveRange = 3, initiative = 5, attackRange = 6, color = Hex("D9863A"), scale = 0.8f, str = 2, dex = 4, intl = 1, con = 2, wis = 1, ai = "ranged", abilities = Array.Empty<string>() },
                ["shaman"] = new EnemyDef { name = "Goblin Shaman", shortName = "Shaman", hp = 14, armor = 0, moveRange = 4, initiative = 2, attackRange = 1, color = Hex("A15CC2"), scale = 0.8f, str = 1, dex = 2, intl = 4, con = 2, wis = 4, ai = "healer", abilities = T("mend", "hex") },
                ["brute"] = new EnemyDef { name = "Ogre Brute", shortName = "Brute", hp = 32, armor = 2, moveRange = 3, initiative = 1, attackRange = 1, color = Hex("8E2B2B"), scale = 1.25f, str = 5, dex = 1, intl = 1, con = 5, wis = 1, ai = "brute", abilities = T("ground_slam") },
                ["bruiser"] = new EnemyDef { name = "Ogre Bruiser", shortName = "Bruiser", hp = 30, armor = 2, moveRange = 3, initiative = 2, attackRange = 1, color = Hex("8E2B2B"), scale = 1.2f, str = 6, dex = 1, intl = 1, con = 5, wis = 1, ai = "bruiser", abilities = Array.Empty<string>() },
                ["skirmisher"] = new EnemyDef { name = "Goblin Skirmisher", shortName = "Skirmisher", hp = 14, armor = 0, moveRange = 5, initiative = 6, attackRange = 1, color = Hex("D9863A"), scale = 0.82f, str = 2, dex = 6, intl = 1, con = 2, wis = 1, ai = "skirmisher", abilities = Array.Empty<string>() },
                ["caster"] = new EnemyDef { name = "Goblin Caster", shortName = "Caster", hp = 16, armor = 0, moveRange = 3, initiative = 4, attackRange = 1, color = Hex("A15CC2"), scale = 0.85f, str = 1, dex = 3, intl = 5, con = 2, wis = 2, ai = "caster", abilities = T("s2_hexbolt", "s2_cinder") },
            };
        }

        private void BuildTemplateIndexes()
        {
            var actors = new Dictionary<string, IActorTemplate>();
            foreach (var pair in this.Heroes)
            {
                actors[pair.Key] = ActorDefinition.FromHero(pair.Key, pair.Value);
            }

            foreach (var pair in this.Enemies)
            {
                actors[pair.Key] = ActorDefinition.FromEnemy(pair.Key, pair.Value);
            }

            var abilities = new Dictionary<string, IAbilityTemplate>();
            var effects = new Dictionary<string, IEffectTemplate>();
            foreach (var pair in this.Abilities)
            {
                AbilityDefinition ability = AbilityDefinition.FromDef(pair.Value);
                abilities[pair.Key] = ability;
                for (int i = 0; i < ability.Effects.Count; i++)
                {
                    effects[ability.Effects[i].Id] = ability.Effects[i];
                }
            }

            var items = new Dictionary<string, IItemTemplate>();
            foreach (var pair in this.Items)
            {
                ItemDefinition item = ItemDefinition.FromDef(pair.Key, pair.Value);
                items[pair.Key] = item;
                this.IndexItemEffects(item, effects);
            }

            foreach (var pair in this.AbilityOrbs)
            {
                ItemDefinition item = ItemDefinition.FromAbilityOrb(pair.Value);
                items[pair.Key] = item;
            }

            foreach (var pair in this.SupportOrbs)
            {
                ItemDefinition item = ItemDefinition.FromSupportOrb(pair.Value);
                items[pair.Key] = item;
                this.IndexItemEffects(item, effects);
            }

            foreach (var pair in this.Passives)
            {
                if (pair.Key != null && pair.Key.StartsWith("passive_"))
                {
                    items[pair.Key] = ItemDefinition.FromPassiveOrb(pair.Value);
                }
            }

            var statuses = new Dictionary<string, IStatusTemplate>();
            foreach (var pair in this.Statuses)
            {
                statuses[pair.Key] = StatusDefinition.FromDef(pair.Key, pair.Value);
            }

            var encounters = new Dictionary<string, IEncounterTemplate>();
            foreach (var pair in this.Encounters)
            {
                encounters[pair.Key] = EncounterDefinition.FromDef(pair.Key, pair.Value);
            }

            var passives = new Dictionary<string, IPassiveTemplate>();
            foreach (var pair in this.Passives)
            {
                passives[pair.Key] = PassiveDefinition.FromDef(pair.Key, pair.Value);
            }

            foreach (var pair in this.Supports)
            {
                if (pair.Value != null && pair.Value.addEffect != null)
                {
                    EffectDefinition effect = EffectDefinition.FromDef(pair.Key + ":support", pair.Value.addEffect);
                    effects[effect.Id] = effect;
                }
            }

            foreach (var pair in this.SupportOrbs)
            {
                if (pair.Value != null && pair.Value.addEffect != null)
                {
                    EffectDefinition effect = EffectDefinition.FromDef(pair.Key + ":orb", pair.Value.addEffect);
                    effects[effect.Id] = effect;
                }
            }

            this.ActorTemplates = actors;
            this.AbilityTemplates = abilities;
            this.ItemTemplates = items;
            this.StatusTemplates = statuses;
            this.EncounterTemplates = encounters;
            this.PassiveTemplates = passives;
            this.EffectTemplates = effects;
        }

        private void IndexItemEffects(ItemDefinition item, Dictionary<string, IEffectTemplate> effects)
        {
            for (int i = 0; i < item.PerkEffects.Count; i++)
            {
                EffectDefinition perkEffect = item.PerkEffects[i];
                if (perkEffect != null)
                {
                    effects[perkEffect.Id] = perkEffect;
                }
            }

            for (int i = 0; i < item.UseEffects.Count; i++)
            {
                EffectDefinition useEffect = item.UseEffects[i];
                if (useEffect != null)
                {
                    effects[useEffect.Id] = useEffect;
                }
            }
        }

        private static List<TTemplate> ToList<TTemplate>(IReadOnlyDictionary<string, TTemplate> index)
        {
            var list = new List<TTemplate>();
            foreach (var pair in index)
            {
                list.Add(pair.Value);
            }

            return list;
        }
    }
}
