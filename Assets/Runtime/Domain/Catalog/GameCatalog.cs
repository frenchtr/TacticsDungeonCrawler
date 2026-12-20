using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Catalog
{
    public sealed class GameCatalog : IGameCatalog
    {
        public IReadOnlyDictionary<string, IActorTemplate> ActorTemplates { get; }
        public IReadOnlyDictionary<string, IAbilityTemplate> AbilityTemplates { get; }
        public IReadOnlyDictionary<string, IItemTemplate> ItemTemplates { get; }
        public IReadOnlyDictionary<string, IStatusTemplate> StatusTemplates { get; }
        public IReadOnlyDictionary<string, IEncounterTemplate> EncounterTemplates { get; }
        public IReadOnlyDictionary<string, IPassiveTemplate> PassiveTemplates { get; }
        public IReadOnlyDictionary<string, IEffectTemplate> EffectTemplates { get; }
        public IReadOnlyDictionary<string, IAbilityModifierTemplate> ModifierTemplates { get; }

        public GameCatalog()
            : this(BuildSliceTemplates())
        {
        }

        private GameCatalog(CatalogTemplateSet templates)
        {
            if (templates == null)
            {
                throw new ArgumentNullException(nameof(templates));
            }

            this.ActorTemplates = Index(templates.Actors, template => template.Id);
            this.AbilityTemplates = Index(templates.Abilities, template => template.Id);
            this.ItemTemplates = Index(templates.Items, template => template.Id);
            this.StatusTemplates = Index(templates.Statuses, template => template.Id);
            this.EncounterTemplates = Index(templates.Encounters, template => template.Id);
            this.PassiveTemplates = Index(templates.Passives, template => template.Id);
            this.EffectTemplates = Index(templates.Effects, template => template.Id);
            this.ModifierTemplates = templates.Modifiers.Count > 0
                ? Index(templates.Modifiers, template => template.Id)
                : BuildModifiersFromItems(this.ItemTemplates);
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

            return new GameCatalog(templates);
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
                ToList(this.ModifierTemplates));
        }

        public static ColorRgba Hex(string h)
        {
            int v = Convert.ToInt32(h, 16);
            return new ColorRgba(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }

        private static CatalogTemplateSet BuildSliceTemplates()
        {
            var effects = new List<IEffectTemplate>();
            var abilities = BuildAbilities(effects);
            var modifiers = BuildModifiers(effects);
            var items = BuildItems(effects);
            return new CatalogTemplateSet(
                BuildActors(),
                abilities,
                items,
                BuildStatuses(),
                BuildEncounters(),
                BuildPassives(),
                effects,
                modifiers);
        }

        private static string[] T(params string[] t)
        {
            return t;
        }

        private static HexCoord V(int x, int z)
        {
            return new HexCoord(x, z);
        }

        private static IEncounterSpawn S(string id, int x, int z)
        {
            return new CatalogEncounterSpawn(id, x, z);
        }

        private static IAbilityLoadout L(string id, params string[] supports)
        {
            return new CatalogAbilityLoadout(id, supports);
        }

        private static CatalogAbilityTemplate A(
            string id,
            string name,
            string icon,
            int ap,
            int range,
            TargetKind target,
            string[] tags,
            string desc,
            List<IEffectTemplate> effects,
            params IEffectTemplate[] abilityEffects)
        {
            var copied = new List<IEffectTemplate>();
            for (int i = 0; i < abilityEffects.Length; i++)
            {
                IEffectTemplate effect = abilityEffects[i];
                if (effect != null)
                {
                    copied.Add(effect);
                    effects.Add(effect);
                }
            }

            return new CatalogAbilityTemplate(
                id,
                name,
                icon,
                desc,
                ap,
                range,
                0,
                0,
                target,
                AffectsKind.None,
                AreaShape.Disk,
                false,
                tags,
                copied);
        }

        private static IEffectTemplate Dmg(string abilityId, int index, int min, int max, StatKind stat)
        {
            return CatalogEffectTemplate.Damage(abilityId + ":" + index, min, max, stat);
        }

        private static IEffectTemplate Heal(string abilityId, int index, int min, int max, StatKind stat)
        {
            return CatalogEffectTemplate.Heal(abilityId + ":" + index, min, max, stat);
        }

        private static IEffectTemplate StatusFx(string abilityId, int index, string statusId, int duration, int amount = 0)
        {
            return CatalogEffectTemplate.Status(abilityId + ":" + index, statusId, duration, amount);
        }

        private static IEffectTemplate Teleport(string abilityId, int index)
        {
            return CatalogEffectTemplate.Teleport(abilityId + ":" + index);
        }

        private static List<IEncounterTemplate> BuildEncounters()
        {
            return new List<IEncounterTemplate>
            {
                Encounter("slice1", "Goblin Scouts", 4, false, false, false, false, false, false, false, false,
                    new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2) },
                    new[] { S("brakka_s1", -3, 1), S("vex_s1", -3, 2) },
                    new[] { S("grunt", 3, -1), S("archer", 3, 1) }),
                Encounter("slice2a", "Tactical Introduction", 5, false, true, false, false, false, false, false, false,
                    new[] { V(0, -1), V(0, 1), V(1, -2) },
                    new[] { S("brakka_s2", -4, 1), S("iona_s2", -4, 2), S("vex_s2", -3, 0), S("orin_s2", -3, 3) },
                    new[] { S("bruiser", 3, 0), S("skirmisher", 4, -2), S("skirmisher", 3, 2) }),
                Encounter("slice2b", "Role Coordination", 5, false, true, false, false, false, false, false, false,
                    new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2), V(2, 1) },
                    new[] { S("brakka_s2", -4, 1), S("iona_s2", -4, 2), S("vex_s2", -3, 0), S("orin_s2", -3, 3) },
                    new[] { S("bruiser", 3, 0), S("skirmisher", 4, -2), S("caster", 4, 1) }),
                Encounter("slice3", "Orb Workshop Ambush", 5, false, true, false, false, true, false, true, false,
                    new[] { V(0, -1), V(0, 1), V(1, -2) },
                    new[] { S("brakka_s3", -4, 1), S("iona_s3", -4, 2), S("vex_s3", -3, 0), S("orin_s3", -3, 3) },
                    new[] { S("bruiser", 3, 0), S("skirmisher", 4, -2), S("skirmisher", 3, 2) }),
                Encounter("slice4", "Buildcraft Ambush", 5, false, true, false, true, true, false, true, true,
                    new[] { V(0, -1), V(0, 1), V(1, -2) },
                    new[] { S("brakka_s4", -4, 1), S("iona_s4", -4, 2), S("vex_s4", -3, 0), S("orin_s4", -3, 3) },
                    new[] { S("bruiser", 3, 0), S("skirmisher", 4, -2), S("skirmisher", 3, 2) }),
                Encounter("prototype", "Goblin Warband", 5, true, true, true, true, true, true, false, false,
                    new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2), V(2, 1) },
                    new[] { S("brakka", -4, 2), S("iona", -3, 2), S("vex", -4, 1), S("orin", -3, 3) },
                    new[] { S("grunt", 3, 0), S("grunt", 3, 2), S("archer", 4, -2), S("archer", 3, -2), S("shaman", 4, 1), S("brute", 4, 0) }),
            };
        }

        private static CatalogEncounterTemplate Encounter(
            string id,
            string name,
            int radius,
            bool blocks,
            bool statuses,
            bool supports,
            bool passives,
            bool equipment,
            bool telegraphs,
            bool orbs,
            bool builds,
            HexCoord[] rocks,
            IEncounterSpawn[] heroes,
            IEncounterSpawn[] enemies)
        {
            return new CatalogEncounterTemplate(
                id,
                name,
                "Combat",
                radius,
                blocks,
                statuses,
                supports,
                passives,
                equipment,
                telegraphs,
                orbs,
                builds,
                rocks,
                heroes,
                enemies);
        }

        private static List<IStatusTemplate> BuildStatuses()
        {
            return new List<IStatusTemplate>
            {
                new CatalogStatusTemplate("burn", "Burn", 3, 0, false, 1f, Hex("FF8A3D"), false, false, false, false, false, false),
                new CatalogStatusTemplate("bleed", "Bleed", 2, 0, true, 1f, Hex("E0484A"), false, false, false, false, false, false),
                new CatalogStatusTemplate("stun", "Stunned", 0, 0, false, 1f, Hex("F2D45C"), true, false, false, false, false, false),
                new CatalogStatusTemplate("root", "Rooted", 0, 0, false, 1f, Hex("7FD3F2"), false, true, false, false, false, false),
                new CatalogStatusTemplate("taunt", "Taunted", 0, 0, false, 1f, Hex("F29B52"), false, false, true, false, false, false),
                new CatalogStatusTemplate("guard", "Defending", 0, 4, false, 1f, Hex("9FB8D8"), false, false, false, false, false, false, true),
                new CatalogStatusTemplate("bulwark", "Shield Wall", 0, 6, false, 1f, Hex("7EA0C8"), false, false, false, false, false, false),
                new CatalogStatusTemplate("shield", "Shield", 0, 0, false, 1f, Hex("8FE3FF"), false, false, false, true, false, false),
                new CatalogStatusTemplate("weaken", "Weakened", 0, 0, false, 0.75f, Hex("B58FD8"), false, false, false, false, false, true),
                new CatalogStatusTemplate("stealth", "Stealth", 0, 0, false, 1f, Hex("8A8F9A"), false, false, false, false, true, false),
            };
        }

        private static List<IAbilityTemplate> BuildAbilities(List<IEffectTemplate> effects)
        {
            return new List<IAbilityTemplate>
            {
                A("attack", "Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Basic attack at weapon range.", effects, Dmg("attack", 0, 4, 6, StatKind.Str)),
                A("defend", "Defend", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Brace and gain Defending until your next turn.", effects, StatusFx("defend", 0, "guard", 1)),
                A("melee_attack", "Melee Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike an adjacent enemy.", effects, Dmg("melee_attack", 0, 4, 6, StatKind.Str)),
                A("ranged_attack", "Ranged Attack", "crosshair", 2, 5, TargetKind.Enemy, T("attack", "ranged"), "Shoot an enemy up to 5 tiles away. Rocks block line of sight.", effects, Dmg("ranged_attack", 0, 3, 5, StatKind.Dex)),
                A("heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A brutal melee blow.", effects, Dmg("heavy_strike", 0, 5, 8, StatKind.Str)),
                A("taunt", "Taunt", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 tiles must attack you on their next turn.", effects, StatusFx("taunt", 0, "taunt", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Raise a shield wall: +6 armor until your next turn.", effects, StatusFx("shield_wall", 0, "bulwark", 1)),
                A("smite", "Smite", "hammer", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike with a blessed mace.", effects, Dmg("smite", 0, 4, 6, StatKind.Str)),
                A("heal", "Mending Light", "heart", 2, 4, TargetKind.Ally, T("heal", "spell"), "Restore health to an ally.", effects, Heal("heal", 0, 6, 9, StatKind.Wis)),
                A("blessing", "Blessing", "shield-plus", 3, 3, TargetKind.Area, T("buff", "spell", "aoe", "defensive"), "Shield allies in an area (absorbs 6 damage).", effects, StatusFx("blessing", 0, "shield", 2, 6)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("stab", "Backstab", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A precise, deadly stab.", effects, Dmg("stab", 0, 5, 8, StatKind.Dex)),
                A("knives", "Throwing Knives", "crosshair", 2, 4, TargetKind.Enemy, T("attack", "ranged", "projectile"), "Hurl a knife at a distant foe.", effects, Dmg("knives", 0, 3, 5, StatKind.Dex)),
                A("shadowstep", "Shadowstep", "ghost", 1, 4, TargetKind.Tile, T("movement"), "Teleport to an empty tile, ignoring obstacles.", effects, Teleport("shadowstep", 0)),
                A("kidney_shot", "Kidney Shot", "lightning", 3, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Stun an adjacent enemy: it loses its next turn.", effects, Dmg("kidney_shot", 0, 2, 3, StatKind.Dex), StatusFx("kidney_shot", 1, "stun", 1)).WithCooldown(2),
                A("firebolt", "Firebolt", "fire", 3, 6, TargetKind.Enemy, T("spell", "ranged", "projectile", "fire"), "Launch a bolt of fire. Extra projectiles seek nearby enemies.", effects, Dmg("firebolt", 0, 5, 7, StatKind.Int)),
                A("fireball", "Fireball", "bomb", 4, 5, TargetKind.Area, T("spell", "aoe", "fire"), "Explode an area of fire.", effects, Dmg("fireball", 0, 4, 6, StatKind.Int)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("chill", "Frost Snare", "snowflake", 2, 5, TargetKind.Enemy, T("spell", "ranged", "control", "frost"), "Freeze an enemy in place: it cannot move next turn.", effects, Dmg("chill", 0, 2, 3, StatKind.Int), StatusFx("chill", 1, "root", 1)),
                A("slash", "Slash", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A rusty blade.", effects, Dmg("slash", 0, 3, 5, StatKind.Str)),
                A("shoot", "Shoot", "crosshair", 2, 6, TargetKind.Enemy, T("attack", "ranged"), "A short bow. Needs line of sight.", effects, Dmg("shoot", 0, 3, 5, StatKind.Dex)),
                A("mend", "Mend", "first-aid", 3, 4, TargetKind.Ally, T("heal", "spell"), "Heal a wounded ally.", effects, Heal("mend", 0, 5, 7, StatKind.Wis)),
                A("hex", "Hex", "skull", 3, 5, TargetKind.Enemy, T("spell"), "A weakening curse.", effects, Dmg("hex", 0, 1, 2, StatKind.Int), StatusFx("hex", 1, "weaken", 2)),
                A("smash", "Smash", "hand-fist", 3, 1, TargetKind.Enemy, T("attack", "melee"), "A crushing blow.", effects, Dmg("smash", 0, 5, 8, StatKind.Str)),
                A("ground_slam", "Ground Slam", "hammer", 4, 3, TargetKind.Area, T("attack", "aoe"), "Telegraphed: marks an area, then smashes it at the start of its next turn.", effects, Dmg("ground_slam", 0, 8, 11, StatKind.Str)).WithArea(1, AffectsKind.Enemy).WithCooldown(2).Telegraphed(),
                A("s2_strike", "Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A solid melee blow.", effects, Dmg("s2_strike", 0, 4, 6, StatKind.Str)),
                A("s2_guard", "Guard", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Brace: gain temporary damage reduction until your next turn.", effects, StatusFx("s2_guard", 0, "guard", 1)),
                A("s2_challenge", "Challenge", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 tiles must attack you on their next turn.", effects, StatusFx("s2_challenge", 0, "taunt", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("s2_smite", "Smite", "hammer", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike with a blessed mace.", effects, Dmg("s2_smite", 0, 3, 5, StatKind.Str)),
                A("s2_heal", "Heal", "heart", 2, 4, TargetKind.Ally, T("heal", "spell"), "Restore health to an ally.", effects, Heal("s2_heal", 0, 6, 9, StatKind.Wis)),
                A("s2_ward", "Ward", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "spell", "defensive"), "Protect an ally with temporary damage reduction until their next turn.", effects, StatusFx("s2_ward", 0, "guard", 1)),
                A("s2_stab", "Stab", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A precise melee stab.", effects, Dmg("s2_stab", 0, 4, 7, StatKind.Dex)),
                A("s2_step", "Shadowstep", "ghost", 1, 4, TargetKind.Tile, T("movement"), "Teleport to an empty tile, ignoring obstacles.", effects, Teleport("s2_step", 0)),
                A("s2_hamstring", "Hamstring", "lightning", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Cut an adjacent enemy so they cannot move on their next turn.", effects, Dmg("s2_hamstring", 0, 2, 4, StatKind.Dex), StatusFx("s2_hamstring", 1, "root", 1)).WithCooldown(1),
                A("s2_bolt", "Arc Bolt", "fire", 2, 5, TargetKind.Enemy, T("spell", "ranged", "projectile"), "Hurl a bolt of force at a distant enemy. Rocks block line of sight.", effects, Dmg("s2_bolt", 0, 4, 6, StatKind.Int)),
                A("s2_burst", "Arc Burst", "bomb", 3, 5, TargetKind.Area, T("spell", "aoe"), "Detonate arcane force in a small area.", effects, Dmg("s2_burst", 0, 3, 5, StatKind.Int)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s2_snare", "Frost Snare", "snowflake", 2, 4, TargetKind.Enemy, T("spell", "ranged", "control"), "Chill an enemy so they cannot move on their next turn.", effects, Dmg("s2_snare", 0, 1, 3, StatKind.Int), StatusFx("s2_snare", 1, "root", 1)),
                A("s2_crush", "Crush", "hand-fist", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A heavy melee blow.", effects, Dmg("s2_crush", 0, 5, 7, StatKind.Str)),
                A("s2_lunge", "Lunge", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A quick strike against a nearby foe.", effects, Dmg("s2_lunge", 0, 3, 5, StatKind.Dex)),
                A("s2_hexbolt", "Hex Bolt", "skull", 2, 5, TargetKind.Enemy, T("spell", "ranged"), "A ranged curse bolt. Rocks block line of sight.", effects, Dmg("s2_hexbolt", 0, 3, 5, StatKind.Int)),
                A("s2_cinder", "Cinder Burst", "bomb", 3, 4, TargetKind.Area, T("spell", "aoe"), "Scorch a small area from a distance.", effects, Dmg("s2_cinder", 0, 3, 5, StatKind.Int)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s3_fireball", "Fireball", "bomb", 4, 5, TargetKind.Area, T("spell", "aoe", "fire"), "Explode a fireball in a target area.", effects, Dmg("s3_fireball", 0, 4, 6, StatKind.Int)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s3_heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A brutal melee blow.", effects, Dmg("s3_heavy_strike", 0, 6, 9, StatKind.Str)),
                A("s3_healing_light", "Healing Light", "heart", 2, 4, TargetKind.Ally, T("heal", "spell"), "Restore health to an ally.", effects, Heal("s3_healing_light", 0, 6, 9, StatKind.Wis)),
                A("s3_frost_nova", "Frost Nova", "snowflake", 3, 0, TargetKind.Self, T("spell", "aoe", "control", "frost"), "Burst frost around you, damaging and rooting nearby enemies.", effects, Dmg("s3_frost_nova", 0, 3, 5, StatKind.Int), StatusFx("s3_frost_nova", 1, "root", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("s3_shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Raise a shield wall: +6 armor until your next turn.", effects, StatusFx("s3_shield_wall", 0, "bulwark", 1)),
                A("s3_shadowstep", "Shadowstep", "ghost", 1, 4, TargetKind.Tile, T("movement"), "Teleport to an empty tile, ignoring obstacles.", effects, Teleport("s3_shadowstep", 0)),
                A("cleave", "Cleave", "sword", 3, 0, TargetKind.Self, T("attack", "melee", "aoe"), "Sweep your weapon through adjacent enemies.", effects, Dmg("cleave", 0, 4, 6, StatKind.Str)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("shield_bash", "Shield Bash", "shield", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Bash an adjacent enemy, damaging and stunning them.", effects, Dmg("shield_bash", 0, 3, 5, StatKind.Str), StatusFx("shield_bash", 1, "stun", 1)).WithCooldown(2),
                A("charge", "Charge", "ghost", 1, 3, TargetKind.Tile, T("movement"), "Rush to an empty tile, ignoring obstacles.", effects, Teleport("charge", 0)),
                A("prayer_of_healing", "Prayer of Healing", "heart", 3, 3, TargetKind.Area, T("heal", "spell", "aoe"), "Restore health to allies in a small area.", effects, Heal("prayer_of_healing", 0, 4, 7, StatKind.Int)).WithArea(1, AffectsKind.Ally).WithCooldown(1),
                A("mass_ward", "Mass Ward", "shield-plus", 3, 3, TargetKind.Area, T("buff", "spell", "aoe", "defensive"), "Grant Guard to allies in a small area.", effects, StatusFx("mass_ward", 0, "guard", 1)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("sanctuary", "Sanctuary", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "spell", "defensive"), "Shelter an ally in holy light, absorbing 8 damage.", effects, StatusFx("sanctuary", 0, "shield", 2, 8)).WithCooldown(2),
                A("hamstring", "Hamstring", "lightning", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Cut an adjacent enemy so they cannot move on their next turn.", effects, Dmg("hamstring", 0, 2, 4, StatKind.Dex), StatusFx("hamstring", 1, "root", 1)).WithCooldown(1),
                A("stealth", "Stealth", "eye", 2, 0, TargetKind.Self, T("utility"), "Slip from sight. Enemies ignore you until you attack.", effects, StatusFx("stealth", 0, "stealth", 2)).WithCooldown(2),
                A("smoke_bomb", "Smoke Bomb", "ghost", 2, 0, TargetKind.Self, T("defensive", "buff"), "Vanish into smoke: +4 armor until your next turn.", effects, StatusFx("smoke_bomb", 0, "guard", 1)),
                A("blink", "Blink", "ghost", 1, 4, TargetKind.Tile, T("movement", "spell"), "Teleport to an empty tile, ignoring obstacles.", effects, Teleport("blink", 0)),
                A("ice_block", "Ice Block", "snowflake", 2, 0, TargetKind.Self, T("defensive", "spell", "frost"), "Encases you in ice, absorbing 12 damage.", effects, StatusFx("ice_block", 0, "shield", 2, 12)).WithCooldown(2),
            };
        }

        private static List<IAbilityModifierTemplate> BuildModifiers(List<IEffectTemplate> effects)
        {
            IEffectTemplate ignite = CatalogEffectTemplate.Status("ignite:support", "burn", 2);
            IEffectTemplate enfeeble = CatalogEffectTemplate.Status("enfeeble:support", "weaken", 2);
            effects.Add(ignite);
            effects.Add(enfeeble);
            return new List<IAbilityModifierTemplate>
            {
                new CatalogAbilityModifierTemplate("multishot", "Multiple Projectiles", "+2 projectiles, 70% damage each", T("projectile"), 0, 0, 0, 2, 0, 0.7f, null),
                new CatalogAbilityModifierTemplate("ignite", "Ignite", "Hits apply Burn", T("spell", "attack"), 0, 0, 0, 0, 0, 1f, ignite),
                new CatalogAbilityModifierTemplate("reach", "Extended Reach", "+2 range", T("ranged"), 0, 2, 0, 0, 0, 1f, null),
                new CatalogAbilityModifierTemplate("enfeeble", "Enfeeble", "Hits apply Weakened", T("attack", "spell"), 0, 0, 0, 0, 0, 1f, enfeeble),
                new CatalogAbilityModifierTemplate("efficiency", "Efficiency", "-1 AP cost, 85% damage", T("attack", "spell"), -1, 0, 0, 0, 0, 0.85f, null),
                new CatalogAbilityModifierTemplate("amplify", "Amplify", "+1 area radius, +1 AP cost", T("aoe"), 1, 0, 1, 0, 0, 1f, null),
                new CatalogAbilityModifierTemplate("lingering", "Lingering", "Statuses last 1 turn longer", T("control", "buff"), 0, 0, 0, 0, 1, 1f, null),
            };
        }

        private static List<IPassiveTemplate> BuildPassives()
        {
            return new List<IPassiveTemplate>
            {
                Passive("bloodlust", "Bloodlust", "Killing an enemy restores 2 AP", PassiveTrigger.None, PassiveEffectKind.None, 0, 1f, 0f, 2, 0, 0, null, 1f),
                Passive("regen", "Regeneration", "Heal 2 at the start of your turn", PassiveTrigger.None, PassiveEffectKind.None, 0, 1f, 0f, 0, 2, 0, null, 1f),
                Passive("opportunist", "Opportunist", "+50% damage to stunned, rooted or taunted enemies", PassiveTrigger.None, PassiveEffectKind.None, 0, 1f, 0f, 0, 0, 0, T("stun", "root", "taunt"), 1.5f),
                Passive("arcane_flow", "Arcane Flow", "Your first spell each turn costs 1 less AP", PassiveTrigger.None, PassiveEffectKind.None, 0, 1f, 0f, 0, 0, 1, null, 1f),
                Passive("passive_vitality", "Vitality", "Increases maximum health by 8.", PassiveTrigger.Always, PassiveEffectKind.MaxHealth, 8, 1f, 0f, 0, 0, 0, null, 1f),
                Passive("passive_precision", "Precision", "Increases critical hit chance by 10%.", PassiveTrigger.Always, PassiveEffectKind.CritChance, 10, 1f, 0f, 0, 0, 0, null, 1f),
                Passive("passive_retaliation", "Retaliation", "Deals 3 damage to an attacker that strikes this character.", PassiveTrigger.DamageReceived, PassiveEffectKind.Retaliate, 3, 1f, 0f, 0, 0, 0, null, 1f),
                Passive("passive_executioner", "Executioner", "Deals 40% more damage to enemies below 40% health.", PassiveTrigger.AttackPerformed, PassiveEffectKind.BonusVsLowHealth, 0, 1.4f, 0.4f, 0, 0, 0, null, 1f),
                Passive("passive_momentum", "Momentum", "After defeating an enemy, gain +3 damage until the end of the turn.", PassiveTrigger.EnemyDefeated, PassiveEffectKind.Momentum, 3, 1f, 0f, 0, 0, 0, null, 1f),
                Passive("passive_bulwark", "Bulwark", "Takes 25% less damage while above 60% health.", PassiveTrigger.DamageReceived, PassiveEffectKind.DamageReductionAboveThreshold, 0, 0.75f, 0.6f, 0, 0, 0, null, 1f),
                Passive("passive_opportunist", "Opportunist Orb", "Deals 35% more damage to stunned, rooted, or taunted enemies.", PassiveTrigger.AttackPerformed, PassiveEffectKind.BonusVsControlled, 0, 1.35f, 0f, 0, 0, 0, null, 1f),
                Passive("passive_renewal", "Renewal", "Restores 6 health after an encounter.", PassiveTrigger.EncounterEnd, PassiveEffectKind.RestoreHealth, 6, 1f, 0f, 0, 0, 0, null, 1f),
                Passive("passive_focus", "Focus", "Increases critical hit chance by 5%.", PassiveTrigger.Always, PassiveEffectKind.CritChance, 5, 1f, 0f, 0, 0, 0, null, 1f),
                Passive("passive_ironhide", "Ironhide", "Increases maximum health by 4.", PassiveTrigger.Always, PassiveEffectKind.MaxHealth, 4, 1f, 0f, 0, 0, 0, null, 1f),
            };
        }

        private static CatalogPassiveTemplate Passive(
            string id,
            string name,
            string description,
            PassiveTrigger trigger,
            PassiveEffectKind effect,
            int amount,
            float multiplier,
            float healthThreshold,
            int onKillActionPoints,
            int turnStartHeal,
            int firstSpellDiscount,
            string[] bonusVsStatusIds,
            float bonusMultiplier)
        {
            return new CatalogPassiveTemplate(
                id,
                name,
                description,
                trigger,
                effect,
                amount,
                multiplier,
                healthThreshold,
                onKillActionPoints,
                turnStartHeal,
                firstSpellDiscount,
                bonusVsStatusIds,
                bonusMultiplier);
        }

        private static List<IItemTemplate> BuildItems(List<IEffectTemplate> effects)
        {
            var items = new List<IItemTemplate>
            {
                Equipment("iron_sword", "Iron Sword", "weapon", "+1 STR, +1 damage. Attack range 1.", 1, 0, 0, 0, 0, 0, 0, 1, 0, 1),
                EquipmentPerk("serrated_blade", "Serrated Blade", "weapon", "+1 STR. Melee hits apply Bleed. Attack range 1.", 1, 0, 0, 0, 0, 0, 0, 0, 0, 1, EquipmentPerkKind.AbilityMod, 0, 0, 1f, "Serrated", T("melee"), 0, 0, 0, 0, 0, 1f, StatusEffect(effects, "serrated_blade:perk", "bleed", 3)),
                EquipmentPerk("hunter_edge", "Hunter's Edge", "weapon", "+1 DEX, +1 damage. +40% damage to controlled enemies. Attack range 1.", 0, 1, 0, 0, 0, 0, 0, 1, 0, 1, EquipmentPerkKind.BonusVsControlled, 0, 0, 1.4f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null),
                Equipment("blessed_mace", "Blessed Mace", "weapon", "+1 STR, +1 WIS. Attack range 1.", 1, 0, 0, 0, 1, 0, 0, 0, 0, 1),
                Equipment("viper_fang", "Viper Fang", "weapon", "+2 DEX, +5% crit chance. Attack range 1.", 0, 2, 0, 0, 0, 0, 0, 0, 5, 1),
                Equipment("emberwood_staff", "Emberwood Staff", "weapon", "+2 INT. Attack range 2.", 0, 0, 2, 0, 0, 0, 0, 0, 0, 2),
                EquipmentPerk("executioner_axe", "Executioner Axe", "weapon", "+2 STR. +30% damage to enemies below 40% health. Attack range 1.", 2, 0, 0, 0, 0, 0, 0, 0, 0, 1, EquipmentPerkKind.BonusVsLowHealth, 0, 0, 1.3f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null),
                Equipment("oak_bow", "Oak Bow", "weapon", "+1 DEX. Attack range 5.", 0, 1, 0, 0, 0, 0, 0, 0, 0, 5),
                Equipment("war_hammer", "War Hammer", "weapon", "+2 STR, +1 damage. Attack range 1.", 2, 0, 0, 0, 0, 0, 0, 1, 0, 1),
                Equipment("chain_vest", "Chain Vest", "armor", "+1 armor, +1 CON.", 0, 0, 0, 1, 0, 1, 0, 0, 0, 1),
                EquipmentPerk("bulwark_plate", "Bulwark Plate", "armor", "+2 armor, +4 max HP. Defensive buffs last 1 turn longer.", 0, 0, 0, 0, 0, 2, 4, 0, 0, 1, EquipmentPerkKind.AbilityMod, 0, 0, 1f, "Bulwark", T("defensive"), 0, 0, 0, 0, 1, 1f, null),
                EquipmentPerk("aegis_mail", "Aegis Mail", "armor", "+2 armor. Defensive abilities grant 3 extra armor.", 0, 0, 0, 0, 0, 2, 0, 0, 0, 1, EquipmentPerkKind.DefensiveAbilityBonus, 3, 0, 1f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null),
                Equipment("leather_coat", "Leather Coat", "armor", "+1 armor, +1 DEX.", 0, 1, 0, 0, 0, 1, 0, 0, 0, 1),
                Equipment("silk_robe", "Silk Robe", "armor", "+1 INT, +1 WIS.", 0, 0, 1, 0, 1, 0, 0, 0, 0, 1),
                Equipment("scout_cloak", "Scout Cloak", "armor", "+1 armor, +1 DEX.", 0, 1, 0, 0, 0, 1, 0, 0, 0, 1),
                Equipment("iron_ring", "Iron Ring", "accessory", "+1 CON.", 0, 0, 0, 1, 0, 0, 0, 0, 0, 1),
                EquipmentPerk("pendant_mercy", "Pendant of Mercy", "accessory", "+1 WIS. Heals also grant a 4-point Shield.", 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, EquipmentPerkKind.AbilityMod, 0, 0, 1f, "Mercy", T("heal"), 0, 0, 0, 0, 0, 1f, StatusEffect(effects, "pendant_mercy:perk", "shield", 2, 4)),
                AfterHeal("focus_band", "Focus Band", "accessory", "+1 WIS. After using a healing ability, restore 3 health and gain 1 AP.", 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 3, 1, effects),
                Equipment("luck_charm", "Luck Charm", "accessory", "+1 DEX, +5% crit chance.", 0, 1, 0, 0, 0, 0, 0, 0, 5, 1),
                Consumable("health_potion", "Health Potion", "Drink to consume. Restores health during an expedition."),
            };

            AddAbilityOrbs(items);
            AddSupportOrbs(items, effects);
            AddLinkedSupports(items, effects);
            AddPassiveOrbs(items);
            return items;
        }

        private static void AddLinkedSupports(List<IItemTemplate> items, List<IEffectTemplate> effects)
        {
            items.Add(SupportOrb("multishot", "Multiple Projectiles", "+2 projectiles, 70% damage each", false, false, false, false, false, false, 0, 0, 0, 0, 0, 0.7f, T("projectile"), null));
            items.Add(SupportOrb("ignite", "Ignite", "Hits apply Burn", false, false, false, false, false, false, 0, 0, 0, 0, 0, 1f, T("spell", "attack"), StatusEffect(effects, "ignite:support", "burn", 2)));
            items.Add(SupportOrb("reach", "Extended Reach", "+2 range", false, false, false, false, false, false, 0, 2, 0, 0, 0, 1f, T("ranged"), null));
            items.Add(SupportOrb("enfeeble", "Enfeeble", "Hits apply Weakened", false, false, false, false, false, false, 0, 0, 0, 0, 0, 1f, T("attack", "spell"), StatusEffect(effects, "enfeeble:support", "weaken", 2)));
            items.Add(SupportOrb("efficiency", "Efficiency", "-1 AP cost, 85% damage", false, false, false, false, false, false, -1, 0, 0, 0, 0, 0.85f, T("attack", "spell"), null));
            items.Add(SupportOrb("amplify", "Amplify", "+1 area radius, +1 AP cost", false, false, false, false, false, false, 1, 0, 1, 0, 0, 1f, T("aoe"), null));
            items.Add(SupportOrb("lingering", "Lingering", "Statuses last 1 turn longer", false, false, false, false, false, false, 0, 0, 0, 0, 1, 1f, T("control", "buff"), null));
        }

        private static void AddAbilityOrbs(List<IItemTemplate> items)
        {
            items.Add(AbilityOrb("orb_fireball", "Fireball Orb", "Grants Fireball, a ranged area damage spell.", "s3_fireball"));
            items.Add(AbilityOrb("orb_heavy_strike", "Heavy Strike Orb", "Grants Heavy Strike, a high-damage melee attack.", "s3_heavy_strike"));
            items.Add(AbilityOrb("orb_healing_light", "Healing Light Orb", "Grants Healing Light, a single-target heal.", "s3_healing_light"));
            items.Add(AbilityOrb("orb_frost_nova", "Frost Nova Orb", "Grants Frost Nova, area damage and crowd control.", "s3_frost_nova"));
            items.Add(AbilityOrb("orb_shield_wall", "Shield Wall Orb", "Grants Shield Wall, a warrior tank defensive brace.", "s3_shield_wall"));
            items.Add(AbilityOrb("orb_shadowstep", "Shadowstep Orb", "Grants Shadowstep, a teleport to reposition.", "s3_shadowstep"));
            items.Add(AbilityOrb("orb_taunt", "Taunt Orb", "Grants Taunt, forcing nearby enemies to attack you.", "taunt"));
            items.Add(AbilityOrb("orb_blessing", "Blessing Orb", "Grants Blessing, shielding allies in an area.", "blessing"));
            items.Add(AbilityOrb("orb_backstab", "Backstab Orb", "Grants Backstab, a precise high-damage stab.", "stab"));
            items.Add(AbilityOrb("orb_kidney_shot", "Kidney Shot Orb", "Grants Kidney Shot, a melee stun.", "kidney_shot"));
            items.Add(AbilityOrb("orb_cleave", "Cleave Orb", "Grants Cleave, a melee sweep through adjacent enemies.", "cleave"));
            items.Add(AbilityOrb("orb_shield_bash", "Shield Bash Orb", "Grants Shield Bash, a stunning melee blow.", "shield_bash"));
            items.Add(AbilityOrb("orb_charge", "Charge Orb", "Grants Charge, a short rush to reposition.", "charge"));
            items.Add(AbilityOrb("orb_prayer_of_healing", "Prayer of Healing Orb", "Grants Prayer of Healing, an area heal.", "prayer_of_healing"));
            items.Add(AbilityOrb("orb_mass_ward", "Mass Ward Orb", "Grants Mass Ward, protecting nearby allies.", "mass_ward"));
            items.Add(AbilityOrb("orb_sanctuary", "Sanctuary Orb", "Grants Sanctuary, a holy shield for an ally.", "sanctuary"));
            items.Add(AbilityOrb("orb_throwing_knives", "Throwing Knives Orb", "Grants Throwing Knives, a ranged rogue attack.", "knives"));
            items.Add(AbilityOrb("orb_hamstring", "Hamstring Orb", "Grants Hamstring, a melee cut that roots the target.", "s2_hamstring"));
            items.Add(AbilityOrb("orb_stealth", "Stealth Orb", "Grants Stealth, hiding from enemies until you attack.", "stealth"));
            items.Add(AbilityOrb("orb_smoke_bomb", "Smoke Bomb Orb", "Grants Smoke Bomb, a rogue defensive vanish.", "smoke_bomb"));
            items.Add(AbilityOrb("orb_firebolt", "Firebolt Orb", "Grants Firebolt, a single-target fire spell.", "firebolt"));
            items.Add(AbilityOrb("orb_frost_snare", "Frost Snare Orb", "Grants Frost Snare, rooting a distant enemy.", "chill"));
            items.Add(AbilityOrb("orb_blink", "Blink Orb", "Grants Blink, a mage teleport to reposition.", "blink"));
            items.Add(AbilityOrb("orb_ice_block", "Ice Block Orb", "Grants Ice Block, a mage defensive freeze.", "ice_block"));
            items.Add(AbilityOrb("orb_challenge", "Challenge Orb", "Grants Challenge, forcing nearby enemies to attack you.", "s2_challenge"));
            items.Add(AbilityOrb("orb_ward", "Ward Orb", "Grants Ward, protecting an ally with Defending.", "s2_ward"));
        }

        private static void AddSupportOrbs(List<IItemTemplate> items, List<IEffectTemplate> effects)
        {
            items.Add(SupportOrb("support_increased_area", "Increased Area", "Expands the ability's affected area by 1.", true, false, false, false, false, false, 0, 0, 1, 0, 0, 1f, null, null));
            items.Add(SupportOrb("support_increased_damage", "Increased Damage", "Increases damage dealt by 30%.", false, true, false, false, false, false, 0, 0, 0, 0, 0, 1.3f, null, null));
            items.Add(SupportOrb("support_multicast", "Multicast", "Repeats the ability once at 70% effectiveness.", false, false, false, false, true, true, 0, 0, 0, 1, 0, 0.7f, null, null));
            items.Add(SupportOrb("support_burning", "Burning", "Hits apply Burn for 2 turns.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1f, null, StatusEffect(effects, "support_burning:orb", "burn", 2)));
            items.Add(SupportOrb("support_extended_range", "Extended Range", "Increases targeting range by 2.", false, false, false, true, false, false, 0, 2, 0, 0, 0, 1f, null, null));
            items.Add(SupportOrb("support_reduced_cost", "Reduced Cost", "Reduces AP cost by 1, to a minimum of 1.", false, false, false, false, false, false, -1, 0, 0, 0, 0, 1f, null, null));
        }

        private static void AddPassiveOrbs(List<IItemTemplate> items)
        {
            items.Add(PassiveOrb("passive_vitality", "Vitality", "Increases maximum health by 8."));
            items.Add(PassiveOrb("passive_precision", "Precision", "Increases critical hit chance by 10%."));
            items.Add(PassiveOrb("passive_retaliation", "Retaliation", "Deals 3 damage to an attacker that strikes this character."));
            items.Add(PassiveOrb("passive_executioner", "Executioner", "Deals 40% more damage to enemies below 40% health."));
            items.Add(PassiveOrb("passive_momentum", "Momentum", "After defeating an enemy, gain +3 damage until the end of the turn."));
            items.Add(PassiveOrb("passive_bulwark", "Bulwark", "Takes 25% less damage while above 60% health."));
            items.Add(PassiveOrb("passive_opportunist", "Opportunist Orb", "Deals 35% more damage to stunned, rooted, or taunted enemies."));
            items.Add(PassiveOrb("passive_renewal", "Renewal", "Restores 6 health after an encounter."));
            items.Add(PassiveOrb("passive_focus", "Focus", "Increases critical hit chance by 5%."));
            items.Add(PassiveOrb("passive_ironhide", "Ironhide", "Increases maximum health by 4."));
        }

        private static CatalogItemTemplate Equipment(
            string id,
            string name,
            string slot,
            string description,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int armor,
            int maxHp,
            int damage,
            int critChance,
            int range)
        {
            return EquipmentPerk(id, name, slot, description, str, dex, intel, con, wis, armor, maxHp, damage, critChance, range, EquipmentPerkKind.None, 0, 0, 1f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null);
        }

        private static CatalogItemTemplate EquipmentPerk(
            string id,
            string name,
            string slot,
            string description,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int armor,
            int maxHp,
            int damage,
            int critChance,
            int range,
            EquipmentPerkKind perkKind,
            int perkAmount,
            int perkActionPoints,
            float perkMultiplier,
            string perkName,
            string[] perkRequires,
            int perkAbilityActionPoints,
            int perkRange,
            int perkAreaRadius,
            int perkProjectiles,
            int perkDuration,
            float perkDamageMultiplier,
            IEffectTemplate perkEffect)
        {
            EquipmentSlot slotKind = ResolveSlotKind(slot);
            ItemSlot itemSlot = ResolveItemSlot(slotKind, false);
            return new CatalogItemTemplate(
                id,
                name,
                slot,
                description,
                str,
                dex,
                intel,
                con,
                wis,
                armor,
                maxHp,
                damage,
                critChance,
                range,
                false,
                false,
                slotKind,
                perkKind,
                perkAmount,
                perkActionPoints,
                perkMultiplier,
                perkName,
                perkRequires,
                perkEffect,
                ItemKind.Equipment,
                itemSlot,
                string.Empty,
                perkAbilityActionPoints,
                perkRange,
                perkAreaRadius,
                perkProjectiles,
                perkDuration,
                perkDamageMultiplier,
                perkEffect == null ? null : new IEffectTemplate[] { perkEffect });
        }

        private static CatalogItemTemplate AfterHeal(
            string id,
            string name,
            string slot,
            string description,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int armor,
            int maxHp,
            int damage,
            int critChance,
            int range,
            int perkAmount,
            int perkActionPoints,
            List<IEffectTemplate> effects)
        {
            var perkEffects = new List<IEffectTemplate>();
            if (perkAmount > 0)
            {
                IEffectTemplate heal = CatalogEffectTemplate.Heal(id + ":after-heal", perkAmount, perkAmount, StatKind.None);
                perkEffects.Add(heal);
                effects.Add(heal);
            }

            if (perkActionPoints > 0)
            {
                IEffectTemplate gainAp = CatalogEffectTemplate.GainAp(id + ":after-heal-ap", perkActionPoints);
                perkEffects.Add(gainAp);
                effects.Add(gainAp);
            }

            EquipmentSlot slotKind = ResolveSlotKind(slot);
            return new CatalogItemTemplate(
                id,
                name,
                slot,
                description,
                str,
                dex,
                intel,
                con,
                wis,
                armor,
                maxHp,
                damage,
                critChance,
                range,
                false,
                false,
                slotKind,
                EquipmentPerkKind.AfterHealBonus,
                perkAmount,
                perkActionPoints,
                1f,
                string.Empty,
                null,
                null,
                ItemKind.Equipment,
                ResolveItemSlot(slotKind, false),
                string.Empty,
                0,
                0,
                0,
                0,
                0,
                1f,
                perkEffects);
        }

        private static CatalogItemTemplate Consumable(string id, string name, string description)
        {
            return new CatalogItemTemplate(
                id,
                name,
                "consumable",
                description,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 1,
                true,
                true,
                EquipmentSlot.Weapon,
                EquipmentPerkKind.None,
                0,
                0,
                1f,
                string.Empty,
                null,
                null,
                ItemKind.Consumable,
                ItemSlot.Consumable);
        }

        private static CatalogItemTemplate AbilityOrb(string id, string name, string description, string abilityId)
        {
            return new CatalogItemTemplate(
                id,
                name,
                "ability",
                description,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                false,
                false,
                EquipmentSlot.Accessory,
                EquipmentPerkKind.None,
                0,
                0,
                1f,
                string.Empty,
                null,
                null,
                ItemKind.AbilityGrant,
                ItemSlot.Ability,
                string.Empty,
                0, 0, 0, 0, 0, 1f,
                null,
                null,
                abilityId,
                AbilityGrantLoadout.MaxSupportItems);
        }

        private static CatalogItemTemplate SupportOrb(
            string id,
            string name,
            string description,
            bool requiresArea,
            bool requiresDamage,
            bool requiresHeal,
            bool requiresPositiveRange,
            bool requiresRepeatableEffects,
            bool uniquePerAbility,
            int actionPoints,
            int range,
            int areaRadius,
            int extraCasts,
            int duration,
            float damageMultiplier,
            string[] requiresAnyTags,
            IEffectTemplate addedEffect)
        {
            return new CatalogItemTemplate(
                id,
                name,
                "support",
                description,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                false,
                false,
                EquipmentSlot.Accessory,
                addedEffect == null ? EquipmentPerkKind.None : EquipmentPerkKind.AbilityMod,
                0,
                0,
                1f,
                name,
                requiresAnyTags,
                addedEffect,
                ItemKind.SupportSocket,
                ItemSlot.Support,
                description,
                actionPoints,
                range,
                areaRadius,
                0,
                duration,
                damageMultiplier,
                addedEffect == null ? null : new IEffectTemplate[] { addedEffect },
                null,
                string.Empty,
                0,
                string.Empty,
                requiresAnyTags,
                null,
                null,
                requiresArea,
                requiresDamage,
                requiresHeal,
                requiresPositiveRange,
                requiresRepeatableEffects,
                uniquePerAbility,
                actionPoints,
                range,
                areaRadius,
                extraCasts,
                duration,
                damageMultiplier);
        }

        private static CatalogItemTemplate PassiveOrb(string id, string name, string description)
        {
            return new CatalogItemTemplate(
                id,
                name,
                "passive",
                description,
                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                false,
                false,
                EquipmentSlot.Accessory,
                EquipmentPerkKind.None,
                0,
                0,
                1f,
                string.Empty,
                null,
                null,
                ItemKind.PassiveOrb,
                ItemSlot.Passive,
                string.Empty,
                0, 0, 0, 0, 0, 1f,
                null,
                null,
                string.Empty,
                0,
                id);
        }

        private static IEffectTemplate StatusEffect(List<IEffectTemplate> effects, string id, string statusId, int duration, int amount = 0)
        {
            IEffectTemplate effect = CatalogEffectTemplate.Status(id, statusId, duration, amount);
            effects.Add(effect);
            return effect;
        }

        private static List<IActorTemplate> BuildActors()
        {
            return new List<IActorTemplate>
            {
                Hero("brakka_s1", "Brakka", "Fighter", "Melee / Frontline", Hex("4A7BD0"), 5, 2, 1, 5, 2, 1, 4, 3, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                Hero("vex_s1", "Vex", "Ranger", "Ranged / Skirmisher", Hex("4FB477"), 2, 6, 1, 3, 2, 0, 5, 6, 5, null, null, null, Array.Empty<IAbilityLoadout>()),
                Hero("brakka", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 3, 1, 7, 2, 1, 6, 3, 1, T("serrated_blade", "bulwark_plate", "iron_ring"), T("bloodlust"), null, new[] { L("heavy_strike"), L("taunt") }),
                Hero("iona", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 3, 2, 5, 5, 5, 1, 6, 2, 1, T("blessed_mace", "chain_vest", "pendant_mercy"), T("regen"), null, new[] { L("heal"), L("blessing", "lingering") }),
                Hero("vex", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 3, 7, 2, 4, 3, 0, 6, 7, 1, T("viper_fang", "leather_coat"), T("opportunist"), null, new[] { L("knives", "reach", "enfeeble"), L("shadowstep"), L("kidney_shot") }),
                Hero("orin", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 1, 4, 7, 3, 3, 0, 6, 4, 1, T("emberwood_staff", "silk_robe"), T("arcane_flow"), null, new[] { L("firebolt", "multishot", "ignite"), L("fireball", "amplify"), L("chill") }),
                Hero("brakka_s2", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 2, 1, 7, 2, 2, 4, 3, 1, null, null, null, new[] { L("s2_challenge") }),
                Hero("iona_s2", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 3, 2, 6, 5, 6, 1, 4, 2, 1, null, null, null, new[] { L("s2_heal"), L("s2_ward") }),
                Hero("vex_s2", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 3, 7, 2, 4, 3, 0, 5, 7, 1, null, null, null, new[] { L("s2_step"), L("s2_hamstring") }),
                Hero("orin_s2", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 1, 3, 7, 3, 3, 0, 4, 4, 1, null, null, null, new[] { L("s2_bolt"), L("s2_burst"), L("s2_snare") }),
                Hero("brakka_s3", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 2, 1, 7, 2, 2, 4, 3, 1, T("serrated_blade", "bulwark_plate"), null, T("orb_taunt", "orb_heavy_strike"), Array.Empty<IAbilityLoadout>()),
                Hero("iona_s3", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 3, 2, 6, 5, 6, 1, 4, 2, 1, T("blessed_mace", "chain_vest"), null, T("orb_healing_light", "orb_blessing"), Array.Empty<IAbilityLoadout>()),
                Hero("vex_s3", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 3, 7, 2, 4, 3, 0, 5, 7, 1, T("viper_fang", "leather_coat"), null, T("orb_backstab", "orb_kidney_shot"), Array.Empty<IAbilityLoadout>()),
                Hero("orin_s3", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 1, 3, 7, 3, 3, 0, 4, 4, 1, T("emberwood_staff", "silk_robe"), null, T("orb_fireball", "orb_frost_nova"), Array.Empty<IAbilityLoadout>()),
                Hero("brakka_s4", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 2, 1, 7, 2, 2, 4, 3, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                Hero("iona_s4", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 3, 2, 6, 5, 6, 1, 4, 2, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                Hero("vex_s4", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 3, 7, 2, 4, 3, 0, 5, 7, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                Hero("orin_s4", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 1, 3, 7, 3, 3, 0, 4, 4, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                Enemy("grunt", "Grunt", "Goblin Grunt", "melee", Hex("C8503C"), 0.85f, 18, 1, 4, 3, 4, 3, 1, 3, 1, Array.Empty<string>()),
                Enemy("archer", "Archer", "Goblin Archer", "ranged", Hex("D9863A"), 0.8f, 12, 0, 3, 5, 2, 4, 1, 2, 1, Array.Empty<string>()),
                Enemy("shaman", "Shaman", "Goblin Shaman", "healer", Hex("A15CC2"), 0.8f, 14, 0, 4, 2, 1, 2, 4, 2, 4, T("mend", "hex")),
                Enemy("brute", "Brute", "Ogre Brute", "brute", Hex("8E2B2B"), 1.25f, 32, 2, 3, 1, 5, 1, 1, 5, 1, T("ground_slam")),
                Enemy("bruiser", "Bruiser", "Ogre Bruiser", "bruiser", Hex("8E2B2B"), 1.2f, 30, 2, 3, 2, 6, 1, 1, 5, 1, Array.Empty<string>()),
                Enemy("skirmisher", "Skirmisher", "Goblin Skirmisher", "skirmisher", Hex("D9863A"), 0.82f, 14, 0, 5, 6, 2, 6, 1, 2, 1, Array.Empty<string>()),
                Enemy("caster", "Caster", "Goblin Caster", "caster", Hex("A15CC2"), 0.85f, 16, 0, 3, 4, 1, 3, 5, 2, 2, T("s2_hexbolt", "s2_cinder")),
            };
        }

        private static CatalogActorTemplate Hero(
            string id,
            string name,
            string className,
            string roles,
            ColorRgba color,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int armor,
            int moveRange,
            int initiative,
            int attackRange,
            string[] equipment,
            string[] passives,
            string[] startingOrbs,
            IAbilityLoadout[] abilities)
        {
            return new CatalogActorTemplate(
                id,
                name,
                className,
                roles,
                string.Empty,
                true,
                color,
                1f,
                0,
                str,
                dex,
                intel,
                con,
                wis,
                armor,
                moveRange,
                initiative,
                attackRange,
                equipment,
                passives,
                startingOrbs,
                abilities);
        }

        private static CatalogActorTemplate Enemy(
            string id,
            string displayName,
            string className,
            string ai,
            ColorRgba color,
            float bodyScale,
            int baseHp,
            int armor,
            int moveRange,
            int initiative,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            string[] abilities)
        {
            var loadouts = new IAbilityLoadout[abilities == null ? 0 : abilities.Length];
            for (int i = 0; i < loadouts.Length; i++)
            {
                loadouts[i] = new CatalogAbilityLoadout(abilities[i], Array.Empty<string>());
            }

            int attackRange = id == "archer" ? 6 : 1;
            return new CatalogActorTemplate(
                id,
                displayName,
                className,
                ai,
                ai,
                false,
                color,
                bodyScale,
                baseHp,
                str,
                dex,
                intel,
                con,
                wis,
                armor,
                moveRange,
                initiative,
                attackRange,
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>(),
                loadouts);
        }

        private static EquipmentSlot ResolveSlotKind(string slot)
        {
            if (string.Equals(slot, "armor", StringComparison.OrdinalIgnoreCase))
            {
                return EquipmentSlot.Armor;
            }

            if (string.Equals(slot, "accessory", StringComparison.OrdinalIgnoreCase))
            {
                return EquipmentSlot.Accessory;
            }

            return EquipmentSlot.Weapon;
        }

        private static ItemSlot ResolveItemSlot(EquipmentSlot slotKind, bool isConsumable)
        {
            if (isConsumable)
            {
                return ItemSlot.Consumable;
            }

            if (slotKind == EquipmentSlot.Armor)
            {
                return ItemSlot.Armor;
            }

            if (slotKind == EquipmentSlot.Accessory)
            {
                return ItemSlot.Accessory;
            }

            return ItemSlot.Weapon;
        }

        private static Dictionary<string, IAbilityModifierTemplate> BuildModifiersFromItems(IReadOnlyDictionary<string, IItemTemplate> items)
        {
            var modifiers = new Dictionary<string, IAbilityModifierTemplate>();
            foreach (var pair in items)
            {
                IItemTemplate item = pair.Value;
                if (item == null || item.Kind != ItemKind.SupportSocket)
                {
                    continue;
                }

                IEffectTemplate added = item.PerkEffects.Count > 0 ? item.PerkEffects[0] : item.PerkEffect;
                modifiers[item.Id] = new CatalogAbilityModifierTemplate(
                    item.Id,
                    item.Name,
                    item.Description,
                    item.SupportRequiresAnyTags.Length > 0 ? item.SupportRequiresAnyTags : item.PerkRequires,
                    item.SupportActionPoints,
                    item.SupportRange,
                    item.SupportAreaRadius,
                    item.PerkProjectiles,
                    item.SupportDuration,
                    item.SupportDamageMultiplier,
                    added);
            }

            return modifiers;
        }

        private static Dictionary<string, TTemplate> Index<TTemplate>(IReadOnlyList<TTemplate> source, Func<TTemplate, string> idOf)
            where TTemplate : class
        {
            var index = new Dictionary<string, TTemplate>();
            if (source == null)
            {
                return index;
            }

            for (int i = 0; i < source.Count; i++)
            {
                TTemplate template = source[i];
                if (template == null)
                {
                    continue;
                }

                string id = idOf(template);
                if (!string.IsNullOrEmpty(id))
                {
                    index[id] = template;
                }
            }

            return index;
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
