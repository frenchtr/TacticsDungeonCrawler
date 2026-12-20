using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Catalog
{
    public sealed class GameCatalog : IGameCatalog
    {
        public IReadOnlyList<ICharacterTemplate> CharacterTemplates { get; }
        public IReadOnlyList<IAbilityTemplate> AbilityTemplates { get; }
        public IReadOnlyList<IItemTemplate> ItemTemplates { get; }
        public IReadOnlyList<IConditionTemplate> ConditionTemplates { get; }
        public IReadOnlyList<IEncounterTemplate> EncounterTemplates { get; }
        public IReadOnlyList<IPassiveTemplate> PassiveTemplates { get; }
        public IReadOnlyList<IEffectTemplate> EffectTemplates { get; }
        public IReadOnlyList<IAbilityModifierTemplate> ModifierTemplates { get; }
        public IAbilityTemplate AttackAbility { get; }
        public IAbilityTemplate DefendAbility { get; }
        public IReadOnlyList<ICharacterTemplate> Slice3PartyMembers { get; }
        public IReadOnlyList<ICharacterTemplate> Slice4PartyMembers { get; }
        public IReadOnlyList<IItemTemplate> VictoryEquipment { get; }
        public IReadOnlyList<IPassiveTemplate> VictoryPassives { get; }
        public IReadOnlyList<IItemTemplate> DefeatEquipment { get; }
        public IReadOnlyList<IPassiveTemplate> DefeatPassives { get; }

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

            this.CharacterTemplates = Copy(templates.Characters);
            this.AbilityTemplates = Copy(templates.Abilities);
            this.ItemTemplates = Copy(templates.Items);
            this.ConditionTemplates = Copy(templates.Conditions);
            this.EncounterTemplates = Copy(templates.Encounters);
            this.PassiveTemplates = Copy(templates.Passives);
            this.EffectTemplates = Copy(templates.Effects);
            this.ModifierTemplates = templates.Modifiers.Count > 0
                ? Copy(templates.Modifiers)
                : BuildModifiersFromItems(this.ItemTemplates);
            this.AttackAbility = FindAbilityById(this.AbilityTemplates, InnateAbilities.AttackId);
            this.DefendAbility = FindAbilityById(this.AbilityTemplates, InnateAbilities.DefendId);
            this.Slice3PartyMembers = PartyMembersFromEncounter(this.EncounterTemplates, "slice3");
            this.Slice4PartyMembers = PartyMembersFromEncounter(this.EncounterTemplates, "slice4");
            this.VictoryEquipment = FindItemsById(
                this.ItemTemplates,
                "hunter_edge", "aegis_mail", "focus_band", "serrated_blade", "executioner_axe",
                "oak_bow", "war_hammer", "bulwark_plate", "scout_cloak", "luck_charm", "silk_robe");
            this.VictoryPassives = FindPassivesById(
                this.PassiveTemplates,
                "passive_executioner", "passive_opportunist", "passive_momentum", "passive_retaliation",
                "passive_ironhide", "passive_focus", "passive_precision");
            this.DefeatEquipment = FindItemsById(
                this.ItemTemplates,
                "leather_coat", "scout_cloak", "iron_ring", "luck_charm");
            this.DefeatPassives = FindPassivesById(
                this.PassiveTemplates,
                "passive_renewal", "passive_vitality", "passive_ironhide");
        }

        /// <summary>
        /// Loadouts a catalog from template lists. EditMode tests still construct the C# catalog.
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
                this.CharacterTemplates,
                this.AbilityTemplates,
                this.ItemTemplates,
                this.ConditionTemplates,
                this.EncounterTemplates,
                this.PassiveTemplates,
                this.EffectTemplates,
                this.ModifierTemplates);
        }

        public bool Contains(IItemTemplate item)
        {
            return ContainsTemplate(this.ItemTemplates, item);
        }

        public bool Contains(IPassiveTemplate passive)
        {
            return ContainsTemplate(this.PassiveTemplates, passive);
        }

        public bool Contains(ICharacterTemplate character)
        {
            return ContainsTemplate(this.CharacterTemplates, character);
        }

        public bool Contains(IEncounterTemplate encounter)
        {
            return ContainsTemplate(this.EncounterTemplates, encounter);
        }

        public IAbilityModifierTemplate ModifierFor(IItemTemplate support)
        {
            if (support == null)
            {
                return null;
            }

            for (int i = 0; i < this.ModifierTemplates.Count; i++)
            {
                IAbilityModifierTemplate modifier = this.ModifierTemplates[i];
                if (modifier != null && modifier.Id == support.Id)
                {
                    return modifier;
                }
            }

            return ToModifier(support);
        }

        public static ColorRgba Hex(string h)
        {
            int v = Convert.ToInt32(h, 16);
            return new ColorRgba(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }

        private static CatalogTemplateSet BuildSliceTemplates()
        {
            List<IConditionTemplate> conditions = BuildConditions();
            Dictionary<string, IConditionTemplate> statusById = Index(conditions, template => template.Id);
            var effects = new List<IEffectTemplate>();
            List<IAbilityTemplate> abilities = LoadoutAbilities(effects, statusById);
            Dictionary<string, IAbilityTemplate> abilityById = Index(abilities, template => template.Id);
            List<IAbilityModifierTemplate> modifiers = BuildModifiers(effects, statusById);
            List<IPassiveTemplate> passives = BuildPassives(statusById);
            Dictionary<string, IPassiveTemplate> passiveById = Index(passives, template => template.Id);
            List<IItemTemplate> items = BuildItems(effects, statusById, abilityById, passiveById);
            Dictionary<string, IItemTemplate> itemById = Index(items, template => template.Id);
            List<ICharacterTemplate> characters = BuildCharacters(abilityById, itemById, passiveById);
            Dictionary<string, ICharacterTemplate> characterById = Index(characters, template => template.Id);
            List<IEncounterTemplate> encounters = BuildEncounters(characterById);
            return new CatalogTemplateSet(
                characters,
                abilities,
                items,
                conditions,
                encounters,
                passives,
                effects,
                modifiers);
        }

        private static string[] T(params string[] t)
        {
            return t;
        }

        private static CellCoord V(int x, int z)
        {
            return new CellCoord(x, z);
        }

        private static IEncounterSpawn S(Dictionary<string, ICharacterTemplate> characters, string id, int x, int z)
        {
            return new CatalogEncounterSpawn(characters[id], x, z);
        }

        private static IAbilityLoadout L(
            Dictionary<string, IAbilityTemplate> abilities,
            Dictionary<string, IItemTemplate> items,
            string id,
            params string[] supports)
        {
            var supportTemplates = new IItemTemplate[supports == null ? 0 : supports.Length];
            for (int i = 0; i < supportTemplates.Length; i++)
            {
                supportTemplates[i] = items[supports[i]];
            }

            return new CatalogAbilityLoadout(abilities[id], supportTemplates);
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

        private static IEffectTemplate ConditionFx(
            Dictionary<string, IConditionTemplate> conditions,
            string abilityId,
            int index,
            string conditionId,
            int duration,
            int amount = 0)
        {
            return CatalogEffectTemplate.ApplyCondition(abilityId + ":" + index, conditions[conditionId], duration, amount);
        }

        private static IEffectTemplate Teleport(string abilityId, int index)
        {
            return CatalogEffectTemplate.Teleport(abilityId + ":" + index);
        }

        private static List<IEncounterTemplate> BuildEncounters(Dictionary<string, ICharacterTemplate> characters)
        {
            return new List<IEncounterTemplate>
            {
                Encounter("slice1", "Goblin Scouts", 4, false, false, false, false, false, false, false,
                    new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2) },
                    new[] { S(characters, "brakka_s1", -3, 1), S(characters, "vex_s1", -3, 2) },
                    new[] { S(characters, "grunt", 3, -1), S(characters, "archer", 3, 1) }),
                Encounter("slice2a", "Tactical Introduction", 5, true, false, false, false, false, false, false,
                    new[] { V(0, -1), V(0, 1), V(1, -2) },
                    new[] { S(characters, "brakka_s2", -4, 1), S(characters, "iona_s2", -4, 2), S(characters, "vex_s2", -3, 0), S(characters, "orin_s2", -3, 3) },
                    new[] { S(characters, "bruiser", 3, 0), S(characters, "skirmisher", 4, -2), S(characters, "skirmisher", 3, 2) }),
                Encounter("slice2b", "Role Coordination", 5, true, false, false, false, false, false, false,
                    new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2), V(2, 1) },
                    new[] { S(characters, "brakka_s2", -4, 1), S(characters, "iona_s2", -4, 2), S(characters, "vex_s2", -3, 0), S(characters, "orin_s2", -3, 3) },
                    new[] { S(characters, "bruiser", 3, 0), S(characters, "skirmisher", 4, -2), S(characters, "caster", 4, 1) }),
                Encounter("slice3", "Orb Workshop Ambush", 5, true, false, false, true, false, true, false,
                    new[] { V(0, -1), V(0, 1), V(1, -2) },
                    new[] { S(characters, "brakka_s3", -4, 1), S(characters, "iona_s3", -4, 2), S(characters, "vex_s3", -3, 0), S(characters, "orin_s3", -3, 3) },
                    new[] { S(characters, "bruiser", 3, 0), S(characters, "skirmisher", 4, -2), S(characters, "skirmisher", 3, 2) }),
                Encounter("slice4", "Buildcraft Ambush", 5, true, false, true, true, false, true, true,
                    new[] { V(0, -1), V(0, 1), V(1, -2) },
                    new[] { S(characters, "brakka_s4", -4, 1), S(characters, "iona_s4", -4, 2), S(characters, "vex_s4", -3, 0), S(characters, "orin_s4", -3, 3) },
                    new[] { S(characters, "bruiser", 3, 0), S(characters, "skirmisher", 4, -2), S(characters, "skirmisher", 3, 2) }),
                Encounter("prototype", "Goblin Warband", 5, true, true, true, true, true, false, false,
                    new[] { V(0, -1), V(0, 0), V(0, 1), V(-1, 2), V(1, -2), V(2, 1) },
                    new[] { S(characters, "brakka", -4, 2), S(characters, "iona", -3, 2), S(characters, "vex", -4, 1), S(characters, "orin", -3, 3) },
                    new[] { S(characters, "grunt", 3, 0), S(characters, "grunt", 3, 2), S(characters, "archer", 4, -2), S(characters, "archer", 3, -2), S(characters, "shaman", 4, 1), S(characters, "brute", 4, 0) }),
            };
        }

        private static CatalogEncounterTemplate Encounter(
            string id,
            string name,
            int radius,
            bool conditions,
            bool supports,
            bool passives,
            bool equipment,
            bool telegraphs,
            bool orbs,
            bool loadouts,
            CellCoord[] rocks,
            IEncounterSpawn[] partyMembers,
            IEncounterSpawn[] enemies)
        {
            return new CatalogEncounterTemplate(
                id,
                name,
                "Skirmish",
                radius,
                conditions,
                supports,
                passives,
                equipment,
                telegraphs,
                orbs,
                loadouts,
                rocks,
                partyMembers,
                enemies);
        }

        private static List<IConditionTemplate> BuildConditions()
        {
            return new List<IConditionTemplate>
            {
                new CatalogConditionTemplate("burn", "Burn", 3, 0, false, 1f, Hex("FF8A3D"), false, false, false, false, false, false),
                new CatalogConditionTemplate("bleed", "Bleed", 2, 0, true, 1f, Hex("E0484A"), false, false, false, false, false, false),
                new CatalogConditionTemplate("stun", "Stunned", 0, 0, false, 1f, Hex("F2D45C"), true, false, false, false, false, false),
                new CatalogConditionTemplate("root", "Rooted", 0, 0, false, 1f, Hex("7FD3F2"), false, true, false, false, false, false),
                new CatalogConditionTemplate("taunt", "Taunted", 0, 0, false, 1f, Hex("F29B52"), false, false, true, false, false, false),
                new CatalogConditionTemplate("guard", "Defending", 0, 4, false, 1f, Hex("9FB8D8"), false, false, false, false, false, false, true),
                new CatalogConditionTemplate("bulwark", "Shield Wall", 0, 6, false, 1f, Hex("7EA0C8"), false, false, false, false, false, false),
                new CatalogConditionTemplate("shield", "Shield", 0, 0, false, 1f, Hex("8FE3FF"), false, false, false, true, false, false),
                new CatalogConditionTemplate("weaken", "Weakened", 0, 0, false, 0.75f, Hex("B58FD8"), false, false, false, false, false, true),
                new CatalogConditionTemplate("stealth", "Stealth", 0, 0, false, 1f, Hex("8A8F9A"), false, false, false, false, true, false),
            };
        }

        private static List<IAbilityTemplate> LoadoutAbilities(
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions)
        {
            return new List<IAbilityTemplate>
            {
                A("attack", "Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Basic attack at weapon range.", effects, Dmg("attack", 0, 4, 6, StatKind.Str)),
                A("defend", "Defend", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Brace and gain Defending until your next turn.", effects, ConditionFx(conditions, "defend", 0, "guard", 1)),
                A("melee_attack", "Melee Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike an adjacent enemy.", effects, Dmg("melee_attack", 0, 4, 6, StatKind.Str)),
                A("ranged_attack", "Ranged Attack", "crosshair", 2, 5, TargetKind.Enemy, T("attack", "ranged"), "Shoot an enemy up to 5 cells away. Rocks block line of sight.", effects, Dmg("ranged_attack", 0, 3, 5, StatKind.Dex)),
                A("heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A brutal melee blow.", effects, Dmg("heavy_strike", 0, 5, 8, StatKind.Str)),
                A("taunt", "Taunt", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 Cells must attack you on their next turn.", effects, ConditionFx(conditions, "taunt", 0, "taunt", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Raise a shield wall: +6 armor until your next turn.", effects, ConditionFx(conditions, "shield_wall", 0, "bulwark", 1)),
                A("smite", "Smite", "hammer", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike with a blessed mace.", effects, Dmg("smite", 0, 4, 6, StatKind.Str)),
                A("heal", "Mending Light", "heart", 2, 4, TargetKind.Ally, T("heal", "ability"), "Restore health to an ally.", effects, Heal("heal", 0, 6, 9, StatKind.Wis)),
                A("blessing", "Blessing", "shield-plus", 3, 3, TargetKind.Area, T("buff", "ability", "aoe", "defensive"), "Shield allies in an area (absorbs 6 damage).", effects, ConditionFx(conditions, "blessing", 0, "shield", 2, 6)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("stab", "Backstab", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A precise, deadly stab.", effects, Dmg("stab", 0, 5, 8, StatKind.Dex)),
                A("knives", "Throwing Knives", "crosshair", 2, 4, TargetKind.Enemy, T("attack", "ranged", "projectile"), "Hurl a knife at a distant foe.", effects, Dmg("knives", 0, 3, 5, StatKind.Dex)),
                A("shadowstep", "Shadowstep", "ghost", 1, 4, TargetKind.Cell, T("movement"), "Teleport to an empty Cell, ignoring obstacles.", effects, Teleport("shadowstep", 0)),
                A("kidney_shot", "Kidney Shot", "lightning", 3, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Stun an adjacent enemy: it loses its next turn.", effects, Dmg("kidney_shot", 0, 2, 3, StatKind.Dex), ConditionFx(conditions, "kidney_shot", 1, "stun", 1)).WithCooldown(2),
                A("firebolt", "Firebolt", "fire", 3, 6, TargetKind.Enemy, T("ability", "ranged", "projectile", "fire"), "Launch a bolt of fire. Extra projectiles seek nearby enemies.", effects, Dmg("firebolt", 0, 5, 7, StatKind.Int)),
                A("fireball", "Fireball", "bomb", 4, 5, TargetKind.Area, T("ability", "aoe", "fire"), "Explode an area of fire.", effects, Dmg("fireball", 0, 4, 6, StatKind.Int)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("chill", "Frost Snare", "snowflake", 2, 5, TargetKind.Enemy, T("ability", "ranged", "control", "frost"), "Freeze an enemy in place: it cannot move next turn.", effects, Dmg("chill", 0, 2, 3, StatKind.Int), ConditionFx(conditions, "chill", 1, "root", 1)),
                A("slash", "Slash", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A rusty blade.", effects, Dmg("slash", 0, 3, 5, StatKind.Str)),
                A("shoot", "Shoot", "crosshair", 2, 6, TargetKind.Enemy, T("attack", "ranged"), "A short bow. Needs line of sight.", effects, Dmg("shoot", 0, 3, 5, StatKind.Dex)),
                A("mend", "Mend", "first-aid", 3, 4, TargetKind.Ally, T("heal", "ability"), "Heal a wounded ally.", effects, Heal("mend", 0, 5, 7, StatKind.Wis)),
                A("hex", "Hex", "skull", 3, 5, TargetKind.Enemy, T("ability"), "A weakening curse.", effects, Dmg("hex", 0, 1, 2, StatKind.Int), ConditionFx(conditions, "hex", 1, "weaken", 2)),
                A("smash", "Smash", "hand-fist", 3, 1, TargetKind.Enemy, T("attack", "melee"), "A crushing blow.", effects, Dmg("smash", 0, 5, 8, StatKind.Str)),
                A("ground_slam", "Ground Slam", "hammer", 4, 3, TargetKind.Area, T("attack", "aoe"), "Telegraphed: marks an area, then smashes it at the start of its next turn.", effects, Dmg("ground_slam", 0, 8, 11, StatKind.Str)).WithArea(1, AffectsKind.Enemy).WithCooldown(2).Telegraphed(),
                A("s2_strike", "Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A solid melee blow.", effects, Dmg("s2_strike", 0, 4, 6, StatKind.Str)),
                A("s2_guard", "Guard", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Brace: gain temporary damage reduction until your next turn.", effects, ConditionFx(conditions, "s2_guard", 0, "guard", 1)),
                A("s2_challenge", "Challenge", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 Cells must attack you on their next turn.", effects, ConditionFx(conditions, "s2_challenge", 0, "taunt", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("s2_smite", "Smite", "hammer", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Strike with a blessed mace.", effects, Dmg("s2_smite", 0, 3, 5, StatKind.Str)),
                A("s2_heal", "Heal", "heart", 2, 4, TargetKind.Ally, T("heal", "ability"), "Restore health to an ally.", effects, Heal("s2_heal", 0, 6, 9, StatKind.Wis)),
                A("s2_ward", "Ward", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "ability", "defensive"), "Protect an ally with temporary damage reduction until their next turn.", effects, ConditionFx(conditions, "s2_ward", 0, "guard", 1)),
                A("s2_stab", "Stab", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A precise melee stab.", effects, Dmg("s2_stab", 0, 4, 7, StatKind.Dex)),
                A("s2_step", "Shadowstep", "ghost", 1, 4, TargetKind.Cell, T("movement"), "Teleport to an empty Cell, ignoring obstacles.", effects, Teleport("s2_step", 0)),
                A("s2_hamstring", "Hamstring", "lightning", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Cut an adjacent enemy so they cannot move on their next turn.", effects, Dmg("s2_hamstring", 0, 2, 4, StatKind.Dex), ConditionFx(conditions, "s2_hamstring", 1, "root", 1)).WithCooldown(1),
                A("s2_bolt", "Arc Bolt", "fire", 2, 5, TargetKind.Enemy, T("ability", "ranged", "projectile"), "Hurl a bolt of force at a distant enemy. Rocks block line of sight.", effects, Dmg("s2_bolt", 0, 4, 6, StatKind.Int)),
                A("s2_burst", "Arc Burst", "bomb", 3, 5, TargetKind.Area, T("ability", "aoe"), "Detonate arcane force in a small area.", effects, Dmg("s2_burst", 0, 3, 5, StatKind.Int)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s2_snare", "Frost Snare", "snowflake", 2, 4, TargetKind.Enemy, T("ability", "ranged", "control"), "Chill an enemy so they cannot move on their next turn.", effects, Dmg("s2_snare", 0, 1, 3, StatKind.Int), ConditionFx(conditions, "s2_snare", 1, "root", 1)),
                A("s2_crush", "Crush", "hand-fist", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A heavy melee blow.", effects, Dmg("s2_crush", 0, 5, 7, StatKind.Str)),
                A("s2_lunge", "Lunge", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A quick strike against a nearby foe.", effects, Dmg("s2_lunge", 0, 3, 5, StatKind.Dex)),
                A("s2_hexbolt", "Hex Bolt", "skull", 2, 5, TargetKind.Enemy, T("ability", "ranged"), "A ranged curse bolt. Rocks block line of sight.", effects, Dmg("s2_hexbolt", 0, 3, 5, StatKind.Int)),
                A("s2_cinder", "Cinder Burst", "bomb", 3, 4, TargetKind.Area, T("ability", "aoe"), "Scorch a small area from a distance.", effects, Dmg("s2_cinder", 0, 3, 5, StatKind.Int)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s3_fireball", "Fireball", "bomb", 4, 5, TargetKind.Area, T("ability", "aoe", "fire"), "Explode a fireball in a target area.", effects, Dmg("s3_fireball", 0, 4, 6, StatKind.Int)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s3_heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A brutal melee blow.", effects, Dmg("s3_heavy_strike", 0, 6, 9, StatKind.Str)),
                A("s3_healing_light", "Healing Light", "heart", 2, 4, TargetKind.Ally, T("heal", "ability"), "Restore health to an ally.", effects, Heal("s3_healing_light", 0, 6, 9, StatKind.Wis)),
                A("s3_frost_nova", "Frost Nova", "snowflake", 3, 0, TargetKind.Self, T("ability", "aoe", "control", "frost"), "Burst frost around you, damaging and rooting nearby enemies.", effects, Dmg("s3_frost_nova", 0, 3, 5, StatKind.Int), ConditionFx(conditions, "s3_frost_nova", 1, "root", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("s3_shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Raise a shield wall: +6 armor until your next turn.", effects, ConditionFx(conditions, "s3_shield_wall", 0, "bulwark", 1)),
                A("s3_shadowstep", "Shadowstep", "ghost", 1, 4, TargetKind.Cell, T("movement"), "Teleport to an empty Cell, ignoring obstacles.", effects, Teleport("s3_shadowstep", 0)),
                A("cleave", "Cleave", "sword", 3, 0, TargetKind.Self, T("attack", "melee", "aoe"), "Sweep your weapon through adjacent enemies.", effects, Dmg("cleave", 0, 4, 6, StatKind.Str)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("shield_bash", "Shield Bash", "shield", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Bash an adjacent enemy, damaging and stunning them.", effects, Dmg("shield_bash", 0, 3, 5, StatKind.Str), ConditionFx(conditions, "shield_bash", 1, "stun", 1)).WithCooldown(2),
                A("charge", "Charge", "ghost", 1, 3, TargetKind.Cell, T("movement"), "Rush to an empty Cell, ignoring obstacles.", effects, Teleport("charge", 0)),
                A("prayer_of_healing", "Prayer of Healing", "heart", 3, 3, TargetKind.Area, T("heal", "ability", "aoe"), "Restore health to allies in a small area.", effects, Heal("prayer_of_healing", 0, 4, 7, StatKind.Int)).WithArea(1, AffectsKind.Ally).WithCooldown(1),
                A("mass_ward", "Mass Ward", "shield-plus", 3, 3, TargetKind.Area, T("buff", "ability", "aoe", "defensive"), "Grant Guard to allies in a small area.", effects, ConditionFx(conditions, "mass_ward", 0, "guard", 1)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("sanctuary", "Sanctuary", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "ability", "defensive"), "Shelter an ally in holy light, absorbing 8 damage.", effects, ConditionFx(conditions, "sanctuary", 0, "shield", 2, 8)).WithCooldown(2),
                A("hamstring", "Hamstring", "lightning", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Cut an adjacent enemy so they cannot move on their next turn.", effects, Dmg("hamstring", 0, 2, 4, StatKind.Dex), ConditionFx(conditions, "hamstring", 1, "root", 1)).WithCooldown(1),
                A("stealth", "Stealth", "eye", 2, 0, TargetKind.Self, T("utility"), "Slip from sight. Enemies ignore you until you attack.", effects, ConditionFx(conditions, "stealth", 0, "stealth", 2)).WithCooldown(2),
                A("smoke_bomb", "Smoke Bomb", "ghost", 2, 0, TargetKind.Self, T("defensive", "buff"), "Vanish into smoke: +4 armor until your next turn.", effects, ConditionFx(conditions, "smoke_bomb", 0, "guard", 1)),
                A("blink", "Blink", "ghost", 1, 4, TargetKind.Cell, T("movement", "ability"), "Teleport to an empty Cell, ignoring obstacles.", effects, Teleport("blink", 0)),
                A("ice_block", "Ice Block", "snowflake", 2, 0, TargetKind.Self, T("defensive", "ability", "frost"), "Encases you in ice, absorbing 12 damage.", effects, ConditionFx(conditions, "ice_block", 0, "shield", 2, 12)).WithCooldown(2),
            };
        }

        private static List<IAbilityModifierTemplate> BuildModifiers(
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions)
        {
            IEffectTemplate ignite = CatalogEffectTemplate.ApplyCondition("ignite:support", conditions["burn"], 2);
            IEffectTemplate enfeeble = CatalogEffectTemplate.ApplyCondition("enfeeble:support", conditions["weaken"], 2);
            effects.Add(ignite);
            effects.Add(enfeeble);
            return new List<IAbilityModifierTemplate>
            {
                new CatalogAbilityModifierTemplate("multishot", "Multiple Projectiles", "+2 projectiles, 70% damage each", T("projectile"), 0, 0, 0, 2, 0, 0.7f, null),
                new CatalogAbilityModifierTemplate("ignite", "Ignite", "Hits apply Burn", T("ability", "attack"), 0, 0, 0, 0, 0, 1f, ignite),
                new CatalogAbilityModifierTemplate("reach", "Extended Reach", "+2 range", T("ranged"), 0, 2, 0, 0, 0, 1f, null),
                new CatalogAbilityModifierTemplate("enfeeble", "Enfeeble", "Hits apply Weakened", T("attack", "ability"), 0, 0, 0, 0, 0, 1f, enfeeble),
                new CatalogAbilityModifierTemplate("efficiency", "Efficiency", "-1 AP cost, 85% damage", T("attack", "ability"), -1, 0, 0, 0, 0, 0.85f, null),
                new CatalogAbilityModifierTemplate("amplify", "Amplify", "+1 area radius, +1 AP cost", T("aoe"), 1, 0, 1, 0, 0, 1f, null),
                new CatalogAbilityModifierTemplate("lingering", "Lingering", "Conditions last 1 turn longer", T("control", "buff"), 0, 0, 0, 0, 1, 1f, null),
            };
        }

        private static List<IPassiveTemplate> BuildPassives(Dictionary<string, IConditionTemplate> conditions)
        {
            return new List<IPassiveTemplate>
            {
                Passive("bloodlust", "Bloodlust", "Killing an enemy restores 2 AP", PassiveTrigger.None, PassiveEffectKind.None, 0, 1f, 0f, 2, 0, 0, null, 1f),
                Passive("regen", "Regeneration", "Heal 2 at the start of your turn", PassiveTrigger.None, PassiveEffectKind.None, 0, 1f, 0f, 0, 2, 0, null, 1f),
                Passive("opportunist", "Opportunist", "+50% damage to stunned, rooted or taunted enemies", PassiveTrigger.None, PassiveEffectKind.None, 0, 1f, 0f, 0, 0, 0, new[] { conditions["stun"], conditions["root"], conditions["taunt"] }, 1.5f),
                Passive("arcane_flow", "Arcane Flow", "Your first Ability each turn costs 1 less AP", PassiveTrigger.None, PassiveEffectKind.None, 0, 1f, 0f, 0, 0, 1, null, 1f),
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
            int firstAbilityDiscount,
            IConditionTemplate[] bonusVsConditions,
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
                firstAbilityDiscount,
                bonusVsConditions,
                bonusMultiplier);
        }

        private static List<IItemTemplate> BuildItems(
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions,
            Dictionary<string, IAbilityTemplate> abilities,
            Dictionary<string, IPassiveTemplate> passives)
        {
            var items = new List<IItemTemplate>
            {
                Equipment("iron_sword", "Iron Sword", "weapon", "+1 STR, +1 damage. Attack range 1.", 1, 0, 0, 0, 0, 0, 0, 1, 0, 1),
                EquipmentPerk("serrated_blade", "Serrated Blade", "weapon", "+1 STR. Melee hits apply Bleed. Attack range 1.", 1, 0, 0, 0, 0, 0, 0, 0, 0, 1, EquipmentPerkKind.AbilityMod, 0, 0, 1f, "Serrated", T("melee"), 0, 0, 0, 0, 0, 1f, ConditionEffect(effects, conditions, "serrated_blade:perk", "bleed", 3)),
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
                EquipmentPerk("pendant_mercy", "Pendant of Mercy", "accessory", "+1 WIS. Heals also grant a 4-point Shield.", 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, EquipmentPerkKind.AbilityMod, 0, 0, 1f, "Mercy", T("heal"), 0, 0, 0, 0, 0, 1f, ConditionEffect(effects, conditions, "pendant_mercy:perk", "shield", 2, 4)),
                AfterHeal("focus_band", "Focus Band", "accessory", "+1 WIS. After using a healing ability, restore 3 health and gain 1 AP.", 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 3, 1, effects),
                Equipment("luck_charm", "Luck Charm", "accessory", "+1 DEX, +5% crit chance.", 0, 1, 0, 0, 0, 0, 0, 0, 5, 1),
                Consumable("health_potion", "Health Potion", "Drink to restore health. Spends 1 Action Point in Combat.", effects),
            };

            AddAbilityOrbs(items, abilities);
            AddSupportOrbs(items, effects, conditions);
            AddLinkedSupports(items, effects, conditions);
            AddPassiveOrbs(items, passives);
            return items;
        }

        private static void AddLinkedSupports(
            List<IItemTemplate> items,
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions)
        {
            items.Add(SupportOrb("multishot", "Multiple Projectiles", "+2 projectiles, 70% damage each", false, false, false, false, false, false, 0, 0, 0, 0, 0, 0.7f, T("projectile"), null));
            items.Add(SupportOrb("ignite", "Ignite", "Hits apply Burn", false, false, false, false, false, false, 0, 0, 0, 0, 0, 1f, T("ability", "attack"), ConditionEffect(effects, conditions, "ignite:support", "burn", 2)));
            items.Add(SupportOrb("reach", "Extended Reach", "+2 range", false, false, false, false, false, false, 0, 2, 0, 0, 0, 1f, T("ranged"), null));
            items.Add(SupportOrb("enfeeble", "Enfeeble", "Hits apply Weakened", false, false, false, false, false, false, 0, 0, 0, 0, 0, 1f, T("attack", "ability"), ConditionEffect(effects, conditions, "enfeeble:support", "weaken", 2)));
            items.Add(SupportOrb("efficiency", "Efficiency", "-1 AP cost, 85% damage", false, false, false, false, false, false, -1, 0, 0, 0, 0, 0.85f, T("attack", "ability"), null));
            items.Add(SupportOrb("amplify", "Amplify", "+1 area radius, +1 AP cost", false, false, false, false, false, false, 1, 0, 1, 0, 0, 1f, T("aoe"), null));
            items.Add(SupportOrb("lingering", "Lingering", "Conditions last 1 turn longer", false, false, false, false, false, false, 0, 0, 0, 0, 1, 1f, T("control", "buff"), null));
        }

        private static void AddAbilityOrbs(List<IItemTemplate> items, Dictionary<string, IAbilityTemplate> abilities)
        {
            items.Add(AbilityOrb("orb_fireball", "Fireball Orb", "Grants Fireball, a ranged area damage Ability.", abilities["s3_fireball"]));
            items.Add(AbilityOrb("orb_heavy_strike", "Heavy Strike Orb", "Grants Heavy Strike, a high-damage melee attack.", abilities["s3_heavy_strike"]));
            items.Add(AbilityOrb("orb_healing_light", "Healing Light Orb", "Grants Healing Light, a single-target heal.", abilities["s3_healing_light"]));
            items.Add(AbilityOrb("orb_frost_nova", "Frost Nova Orb", "Grants Frost Nova, area damage and crowd control.", abilities["s3_frost_nova"]));
            items.Add(AbilityOrb("orb_shield_wall", "Shield Wall Orb", "Grants Shield Wall, a warrior tank defensive brace.", abilities["s3_shield_wall"]));
            items.Add(AbilityOrb("orb_shadowstep", "Shadowstep Orb", "Grants Shadowstep, a teleport to reposition.", abilities["s3_shadowstep"]));
            items.Add(AbilityOrb("orb_taunt", "Taunt Orb", "Grants Taunt, forcing nearby enemies to attack you.", abilities["taunt"]));
            items.Add(AbilityOrb("orb_blessing", "Blessing Orb", "Grants Blessing, shielding allies in an area.", abilities["blessing"]));
            items.Add(AbilityOrb("orb_backstab", "Backstab Orb", "Grants Backstab, a precise high-damage stab.", abilities["stab"]));
            items.Add(AbilityOrb("orb_kidney_shot", "Kidney Shot Orb", "Grants Kidney Shot, a melee stun.", abilities["kidney_shot"]));
            items.Add(AbilityOrb("orb_cleave", "Cleave Orb", "Grants Cleave, a melee sweep through adjacent enemies.", abilities["cleave"]));
            items.Add(AbilityOrb("orb_shield_bash", "Shield Bash Orb", "Grants Shield Bash, a stunning melee blow.", abilities["shield_bash"]));
            items.Add(AbilityOrb("orb_charge", "Charge Orb", "Grants Charge, a short rush to reposition.", abilities["charge"]));
            items.Add(AbilityOrb("orb_prayer_of_healing", "Prayer of Healing Orb", "Grants Prayer of Healing, an area heal.", abilities["prayer_of_healing"]));
            items.Add(AbilityOrb("orb_mass_ward", "Mass Ward Orb", "Grants Mass Ward, protecting nearby allies.", abilities["mass_ward"]));
            items.Add(AbilityOrb("orb_sanctuary", "Sanctuary Orb", "Grants Sanctuary, a holy shield for an ally.", abilities["sanctuary"]));
            items.Add(AbilityOrb("orb_throwing_knives", "Throwing Knives Orb", "Grants Throwing Knives, a ranged rogue attack.", abilities["knives"]));
            items.Add(AbilityOrb("orb_hamstring", "Hamstring Orb", "Grants Hamstring, a melee cut that roots the target.", abilities["s2_hamstring"]));
            items.Add(AbilityOrb("orb_stealth", "Stealth Orb", "Grants Stealth, hiding from enemies until you attack.", abilities["stealth"]));
            items.Add(AbilityOrb("orb_smoke_bomb", "Smoke Bomb Orb", "Grants Smoke Bomb, a rogue defensive vanish.", abilities["smoke_bomb"]));
            items.Add(AbilityOrb("orb_firebolt", "Firebolt Orb", "Grants Firebolt, a single-target fire Ability.", abilities["firebolt"]));
            items.Add(AbilityOrb("orb_frost_snare", "Frost Snare Orb", "Grants Frost Snare, rooting a distant enemy.", abilities["chill"]));
            items.Add(AbilityOrb("orb_blink", "Blink Orb", "Grants Blink, a mage teleport to reposition.", abilities["blink"]));
            items.Add(AbilityOrb("orb_ice_block", "Ice Block Orb", "Grants Ice Block, a mage defensive freeze.", abilities["ice_block"]));
            items.Add(AbilityOrb("orb_challenge", "Challenge Orb", "Grants Challenge, forcing nearby enemies to attack you.", abilities["s2_challenge"]));
            items.Add(AbilityOrb("orb_ward", "Ward Orb", "Grants Ward, protecting an ally with Defending.", abilities["s2_ward"]));
        }

        private static void AddSupportOrbs(
            List<IItemTemplate> items,
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions)
        {
            items.Add(SupportOrb("support_increased_area", "Increased Area", "Expands the ability's affected area by 1.", true, false, false, false, false, false, 0, 0, 1, 0, 0, 1f, null, null));
            items.Add(SupportOrb("support_increased_damage", "Increased Damage", "Increases damage dealt by 30%.", false, true, false, false, false, false, 0, 0, 0, 0, 0, 1.3f, null, null));
            items.Add(SupportOrb("support_multicast", "Multicast", "Repeats the ability once at 70% effectiveness.", false, false, false, false, true, true, 0, 0, 0, 1, 0, 0.7f, null, null));
            items.Add(SupportOrb("support_burning", "Burning", "Hits apply Burn for 2 turns.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1f, null, ConditionEffect(effects, conditions, "support_burning:orb", "burn", 2)));
            items.Add(SupportOrb("support_extended_range", "Extended Range", "Increases targeting range by 2.", false, false, false, true, false, false, 0, 2, 0, 0, 0, 1f, null, null));
            items.Add(SupportOrb("support_reduced_cost", "Reduced Cost", "Reduces AP cost by 1, to a minimum of 1.", false, false, false, false, false, false, -1, 0, 0, 0, 0, 1f, null, null));
        }

        private static void AddPassiveOrbs(List<IItemTemplate> items, Dictionary<string, IPassiveTemplate> passives)
        {
            items.Add(PassiveOrb("passive_vitality", "Vitality", "Increases maximum health by 8.", passives["passive_vitality"]));
            items.Add(PassiveOrb("passive_precision", "Precision", "Increases critical hit chance by 10%.", passives["passive_precision"]));
            items.Add(PassiveOrb("passive_retaliation", "Retaliation", "Deals 3 damage to an attacker that strikes this character.", passives["passive_retaliation"]));
            items.Add(PassiveOrb("passive_executioner", "Executioner", "Deals 40% more damage to enemies below 40% health.", passives["passive_executioner"]));
            items.Add(PassiveOrb("passive_momentum", "Momentum", "After defeating an enemy, gain +3 damage until the end of the turn.", passives["passive_momentum"]));
            items.Add(PassiveOrb("passive_bulwark", "Bulwark", "Takes 25% less damage while above 60% health.", passives["passive_bulwark"]));
            items.Add(PassiveOrb("passive_opportunist", "Opportunist Orb", "Deals 35% more damage to stunned, rooted, or taunted enemies.", passives["passive_opportunist"]));
            items.Add(PassiveOrb("passive_renewal", "Renewal", "Restores 6 health after an encounter.", passives["passive_renewal"]));
            items.Add(PassiveOrb("passive_focus", "Focus", "Increases critical hit chance by 5%.", passives["passive_focus"]));
            items.Add(PassiveOrb("passive_ironhide", "Ironhide", "Increases maximum health by 4.", passives["passive_ironhide"]));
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

        private static CatalogItemTemplate Consumable(string id, string name, string description, List<IEffectTemplate> effects)
        {
            IEffectTemplate heal = CatalogEffectTemplate.Heal(id + ":heal", 6, 6, StatKind.None);
            effects.Add(heal);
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
                ItemSlot.Consumable,
                useEffects: new IEffectTemplate[] { heal },
                useActionPoints: 1);
        }

        private static CatalogItemTemplate AbilityOrb(string id, string name, string description, IAbilityTemplate ability)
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
                ItemKind.AbilityOrb,
                ItemSlot.Ability,
                string.Empty,
                0, 0, 0, 0, 0, 1f,
                null,
                null,
                ability,
                AbilityOrbLoadout.MaxSupportItems);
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
                ItemKind.SupportOrb,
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
                null,
                0,
                null,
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

        private static CatalogItemTemplate PassiveOrb(string id, string name, string description, IPassiveTemplate passive)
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
                null,
                0,
                passive);
        }

        private static IEffectTemplate ConditionEffect(
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions,
            string id,
            string conditionId,
            int duration,
            int amount = 0)
        {
            IEffectTemplate effect = CatalogEffectTemplate.ApplyCondition(id, conditions[conditionId], duration, amount);
            effects.Add(effect);
            return effect;
        }

        private static List<ICharacterTemplate> BuildCharacters(
            Dictionary<string, IAbilityTemplate> abilities,
            Dictionary<string, IItemTemplate> items,
            Dictionary<string, IPassiveTemplate> passives)
        {
            return new List<ICharacterTemplate>
            {
                PartyMember("brakka_s1", "Brakka", "Fighter", "Melee / Frontline", Hex("4A7BD0"), 5, 2, 1, 5, 2, 1, 4, 3, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("vex_s1", "Vex", "Ranger", "Ranged / Skirmisher", Hex("4FB477"), 2, 6, 1, 3, 2, 0, 5, 6, 5, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("brakka", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 3, 1, 7, 2, 1, 6, 3, 1, Items(items, "serrated_blade", "bulwark_plate", "iron_ring"), PassivesOf(passives, "bloodlust"), null, new[] { L(abilities, items, "heavy_strike"), L(abilities, items, "taunt") }),
                PartyMember("iona", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 3, 2, 5, 5, 5, 1, 6, 2, 1, Items(items, "blessed_mace", "chain_vest", "pendant_mercy"), PassivesOf(passives, "regen"), null, new[] { L(abilities, items, "heal"), L(abilities, items, "blessing", "lingering") }),
                PartyMember("vex", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 3, 7, 2, 4, 3, 0, 6, 7, 1, Items(items, "viper_fang", "leather_coat"), PassivesOf(passives, "opportunist"), null, new[] { L(abilities, items, "knives", "reach", "enfeeble"), L(abilities, items, "shadowstep"), L(abilities, items, "kidney_shot") }),
                PartyMember("orin", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 1, 4, 7, 3, 3, 0, 6, 4, 1, Items(items, "emberwood_staff", "silk_robe"), PassivesOf(passives, "arcane_flow"), null, new[] { L(abilities, items, "firebolt", "multishot", "ignite"), L(abilities, items, "fireball", "amplify"), L(abilities, items, "chill") }),
                PartyMember("brakka_s2", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 2, 1, 7, 2, 2, 4, 3, 1, null, null, null, new[] { L(abilities, items, "s2_challenge") }),
                PartyMember("iona_s2", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 3, 2, 6, 5, 6, 1, 4, 2, 1, null, null, null, new[] { L(abilities, items, "s2_heal"), L(abilities, items, "s2_ward") }),
                PartyMember("vex_s2", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 3, 7, 2, 4, 3, 0, 5, 7, 1, null, null, null, new[] { L(abilities, items, "s2_step"), L(abilities, items, "s2_hamstring") }),
                PartyMember("orin_s2", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 1, 3, 7, 3, 3, 0, 4, 4, 1, null, null, null, new[] { L(abilities, items, "s2_bolt"), L(abilities, items, "s2_burst"), L(abilities, items, "s2_snare") }),
                PartyMember("brakka_s3", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 2, 1, 7, 2, 2, 4, 3, 1, Items(items, "serrated_blade", "bulwark_plate"), null, Items(items, "orb_taunt", "orb_heavy_strike"), Array.Empty<IAbilityLoadout>()),
                PartyMember("iona_s3", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 3, 2, 6, 5, 6, 1, 4, 2, 1, Items(items, "blessed_mace", "chain_vest"), null, Items(items, "orb_healing_light", "orb_blessing"), Array.Empty<IAbilityLoadout>()),
                PartyMember("vex_s3", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 3, 7, 2, 4, 3, 0, 5, 7, 1, Items(items, "viper_fang", "leather_coat"), null, Items(items, "orb_backstab", "orb_kidney_shot"), Array.Empty<IAbilityLoadout>()),
                PartyMember("orin_s3", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 1, 3, 7, 3, 3, 0, 4, 4, 1, Items(items, "emberwood_staff", "silk_robe"), null, Items(items, "orb_fireball", "orb_frost_nova"), Array.Empty<IAbilityLoadout>()),
                PartyMember("brakka_s4", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 2, 1, 7, 2, 2, 4, 3, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("iona_s4", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 3, 2, 6, 5, 6, 1, 4, 2, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("vex_s4", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 3, 7, 2, 4, 3, 0, 5, 7, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("orin_s4", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 1, 3, 7, 3, 3, 0, 4, 4, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                Enemy("grunt", "Grunt", "Goblin Grunt", "melee", Hex("C8503C"), 0.85f, 18, 1, 4, 3, 4, 3, 1, 3, 1, abilities, Array.Empty<string>()),
                Enemy("archer", "Archer", "Goblin Archer", "ranged", Hex("D9863A"), 0.8f, 12, 0, 3, 5, 2, 4, 1, 2, 1, abilities, Array.Empty<string>()),
                Enemy("shaman", "Shaman", "Goblin Shaman", "healer", Hex("A15CC2"), 0.8f, 14, 0, 4, 2, 1, 2, 4, 2, 4, abilities, new[] { "mend", "hex" }),
                Enemy("brute", "Brute", "Ogre Brute", "brute", Hex("8E2B2B"), 1.25f, 32, 2, 3, 1, 5, 1, 1, 5, 1, abilities, new[] { "ground_slam" }),
                Enemy("bruiser", "Bruiser", "Ogre Bruiser", "bruiser", Hex("8E2B2B"), 1.2f, 30, 2, 3, 2, 6, 1, 1, 5, 1, abilities, Array.Empty<string>()),
                Enemy("skirmisher", "Skirmisher", "Goblin Skirmisher", "skirmisher", Hex("D9863A"), 0.82f, 14, 0, 5, 6, 2, 6, 1, 2, 1, abilities, Array.Empty<string>()),
                Enemy("caster", "Caster", "Goblin Caster", "caster", Hex("A15CC2"), 0.85f, 16, 0, 3, 4, 1, 3, 5, 2, 2, abilities, new[] { "s2_hexbolt", "s2_cinder" }),
            };
        }

        private static CatalogCharacterTemplate PartyMember(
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
            IItemTemplate[] equipment,
            IPassiveTemplate[] passives,
            IItemTemplate[] startingOrbs,
            IAbilityLoadout[] abilities)
        {
            return new CatalogCharacterTemplate(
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

        private static CatalogCharacterTemplate Enemy(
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
            Dictionary<string, IAbilityTemplate> abilities,
            string[] abilityIds)
        {
            var loadouts = new IAbilityLoadout[abilityIds == null ? 0 : abilityIds.Length];
            for (int i = 0; i < loadouts.Length; i++)
            {
                loadouts[i] = new CatalogAbilityLoadout(abilities[abilityIds[i]], Array.Empty<IItemTemplate>());
            }

            int attackRange = id == "archer" ? 6 : 1;
            return new CatalogCharacterTemplate(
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
                Array.Empty<IItemTemplate>(),
                Array.Empty<IPassiveTemplate>(),
                Array.Empty<IItemTemplate>(),
                loadouts);
        }

        private static IItemTemplate[] Items(Dictionary<string, IItemTemplate> items, params string[] ids)
        {
            var resolved = new IItemTemplate[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                resolved[i] = items[ids[i]];
            }

            return resolved;
        }

        private static IPassiveTemplate[] PassivesOf(Dictionary<string, IPassiveTemplate> passives, params string[] ids)
        {
            var resolved = new IPassiveTemplate[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                resolved[i] = passives[ids[i]];
            }

            return resolved;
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

        private static List<IAbilityModifierTemplate> BuildModifiersFromItems(IReadOnlyList<IItemTemplate> items)
        {
            var modifiers = new List<IAbilityModifierTemplate>();
            for (int i = 0; i < items.Count; i++)
            {
                IItemTemplate item = items[i];
                if (item == null || item.Kind != ItemKind.SupportOrb)
                {
                    continue;
                }

                modifiers.Add(ToModifier(item));
            }

            return modifiers;
        }

        private static IAbilityModifierTemplate ToModifier(IItemTemplate item)
        {
            IEffectTemplate added = item.PerkEffects.Count > 0 ? item.PerkEffects[0] : item.PerkEffect;
            return new CatalogAbilityModifierTemplate(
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

        private static IReadOnlyList<TTemplate> Copy<TTemplate>(IReadOnlyList<TTemplate> source)
            where TTemplate : class
        {
            var list = new List<TTemplate>();
            if (source == null)
            {
                return list;
            }

            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] != null)
                {
                    list.Add(source[i]);
                }
            }

            return list;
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

        private static bool ContainsTemplate<TTemplate>(IReadOnlyList<TTemplate> source, TTemplate template)
            where TTemplate : class
        {
            if (source == null || template == null)
            {
                return false;
            }

            for (int i = 0; i < source.Count; i++)
            {
                if (Same(source[i], template))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Same<TTemplate>(TTemplate left, TTemplate right)
            where TTemplate : class
        {
            return ReferenceEquals(left, right) || (left != null && left.Equals(right));
        }

        private static IAbilityTemplate FindAbilityById(IReadOnlyList<IAbilityTemplate> abilities, string id)
        {
            for (int i = 0; i < abilities.Count; i++)
            {
                if (abilities[i] != null && abilities[i].Id == id)
                {
                    return abilities[i];
                }
            }

            return null;
        }

        private static IEncounterTemplate FindEncounterById(IReadOnlyList<IEncounterTemplate> encounters, string id)
        {
            for (int i = 0; i < encounters.Count; i++)
            {
                if (encounters[i] != null && encounters[i].Id == id)
                {
                    return encounters[i];
                }
            }

            return null;
        }

        private static IReadOnlyList<ICharacterTemplate> PartyMembersFromEncounter(IReadOnlyList<IEncounterTemplate> encounters, string encounterId)
        {
            IEncounterTemplate encounter = FindEncounterById(encounters, encounterId);
            if (encounter == null || encounter.PartyMembers == null)
            {
                return Array.Empty<ICharacterTemplate>();
            }

            var partyMembers = new List<ICharacterTemplate>();
            for (int i = 0; i < encounter.PartyMembers.Length; i++)
            {
                if (encounter.PartyMembers[i] != null && encounter.PartyMembers[i].Character != null)
                {
                    partyMembers.Add(encounter.PartyMembers[i].Character);
                }
            }

            return partyMembers;
        }

        private static IReadOnlyList<IItemTemplate> FindItemsById(IReadOnlyList<IItemTemplate> items, params string[] ids)
        {
            var found = new List<IItemTemplate>();
            for (int i = 0; i < ids.Length; i++)
            {
                IItemTemplate item = FindItemById(items, ids[i]);
                if (item != null)
                {
                    found.Add(item);
                }
            }

            return found;
        }

        private static IReadOnlyList<IPassiveTemplate> FindPassivesById(IReadOnlyList<IPassiveTemplate> passives, params string[] ids)
        {
            var found = new List<IPassiveTemplate>();
            for (int i = 0; i < ids.Length; i++)
            {
                IPassiveTemplate passive = FindPassiveById(passives, ids[i]);
                if (passive != null)
                {
                    found.Add(passive);
                }
            }

            return found;
        }

        private static IItemTemplate FindItemById(IReadOnlyList<IItemTemplate> items, string id)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].Id == id)
                {
                    return items[i];
                }
            }

            return null;
        }

        private static IPassiveTemplate FindPassiveById(IReadOnlyList<IPassiveTemplate> passives, string id)
        {
            for (int i = 0; i < passives.Count; i++)
            {
                if (passives[i] != null && passives[i].Id == id)
                {
                    return passives[i];
                }
            }

            return null;
        }
    }
}
