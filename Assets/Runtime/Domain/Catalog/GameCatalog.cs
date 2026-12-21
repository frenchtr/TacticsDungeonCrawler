using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Town;

namespace Tactics.Runtime.Domain.Catalog
{
    public sealed class GameCatalog : IGameCatalog
    {
        public IReadOnlyList<ICharacterTemplate> CharacterTemplates { get; }
        public IReadOnlyList<IAbilityTemplate> AbilityTemplates { get; }
        public IReadOnlyList<IItemTemplate> ItemTemplates { get; }
        public IReadOnlyList<IConditionTemplate> ConditionTemplates { get; }
        public IReadOnlyList<IEncounterTemplate> EncounterTemplates { get; }
        public IReadOnlyList<IEffectTemplate> EffectTemplates { get; }
        public IReadOnlyList<IAbilityModifierTemplate> ModifierTemplates { get; }
        public IReadOnlyList<ICampsiteTemplate> CampsiteTemplates { get; }
        public IReadOnlyList<StartingStashItem> StartingStash { get; }
        public AdventureStopPool StopPool { get; }
        public IAbilityTemplate AttackAbility { get; }
        public IAbilityTemplate DefendAbility { get; }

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
            this.EffectTemplates = Copy(templates.Effects);
            this.ModifierTemplates = templates.Modifiers.Count > 0
                ? Copy(templates.Modifiers)
                : BuildModifiersFromItems(this.ItemTemplates);
            this.CampsiteTemplates = Copy(templates.Campsites);
            this.StartingStash = CopyStartingStash(templates.StartingStash);
            this.StopPool = BuildStopPool(this.EncounterTemplates, this.CampsiteTemplates, templates.StopPoolSkirmishIds, templates.StopPoolCampsiteIds);
            this.AttackAbility = FindAbilityById(this.AbilityTemplates, InnateAbilities.AttackId);
            this.DefendAbility = FindAbilityById(this.AbilityTemplates, InnateAbilities.DefendId);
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
                this.EffectTemplates,
                this.ModifierTemplates,
                this.CampsiteTemplates,
                this.StartingStash,
                StopPoolIds(this.StopPool.Skirmishes),
                StopPoolCampsiteIds(this.StopPool.Campsites));
        }

        public bool Contains(IItemTemplate item)
        {
            return ContainsTemplate(this.ItemTemplates, item);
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
            List<IItemTemplate> items = BuildItems(effects, statusById, abilityById);
            Dictionary<string, IItemTemplate> itemById = Index(items, template => template.Id);
            List<ICharacterTemplate> characters = BuildCharacters(abilityById, itemById);
            Dictionary<string, ICharacterTemplate> characterById = Index(characters, template => template.Id);
            List<IEncounterTemplate> encounters = BuildEncounters(characterById);
            List<ICampsiteTemplate> campsites = BuildCampsites();
            List<StartingStashItem> startingStash = BuildStartingStash(itemById);
            return new CatalogTemplateSet(
                characters,
                abilities,
                items,
                conditions,
                encounters,
                effects,
                modifiers,
                campsites,
                startingStash,
                new[] { "ridge_watch", "stone_ford", "caster_hollow" },
                new[] { "trail_campsite" });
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
                AreaShape.Area,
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
                Encounter(
                    "buildcraft_ambush",
                    "Buildcraft Ambush",
                    16,
                    16,
                    new[] { V(7, 7), V(8, 6), V(8, 9) },
                    new[] { S(characters, "brakka_s4", 2, 6), S(characters, "iona_s4", 2, 8), S(characters, "vex_s4", 3, 5), S(characters, "orin_s4", 3, 9) },
                    new[] { S(characters, "bruiser", 12, 7), S(characters, "skirmisher", 13, 5), S(characters, "skirmisher", 13, 9) }),
                Encounter(
                    "ridge_watch",
                    "Ridge Watch",
                    16,
                    16,
                    new[] { V(6, 7), V(7, 8), V(9, 6) },
                    StartingPartySpawns(characters),
                    new[] { S(characters, "bruiser", 12, 8), S(characters, "skirmisher", 13, 4), S(characters, "skirmisher", 13, 11) }),
                Encounter(
                    "stone_ford",
                    "Stone Ford",
                    16,
                    16,
                    new[] { V(5, 4), V(8, 8), V(10, 5), V(7, 11) },
                    StartingPartySpawns(characters),
                    new[] { S(characters, "skirmisher", 12, 4), S(characters, "skirmisher", 12, 8), S(characters, "skirmisher", 13, 12), S(characters, "caster", 14, 7) }),
                Encounter(
                    "caster_hollow",
                    "Caster Hollow",
                    16,
                    16,
                    new[] { V(6, 5), V(6, 10), V(9, 7) },
                    StartingPartySpawns(characters),
                    new[] { S(characters, "bruiser", 12, 7), S(characters, "caster", 14, 5), S(characters, "skirmisher", 13, 10) }),
            };
        }

        private static IEncounterSpawn[] StartingPartySpawns(Dictionary<string, ICharacterTemplate> characters)
        {
            return new[]
            {
                S(characters, "rowan", 2, 6),
                S(characters, "sera", 2, 8),
                S(characters, "nyx", 3, 5),
                S(characters, "alden", 3, 9)
            };
        }

        private static List<ICampsiteTemplate> BuildCampsites()
        {
            return new List<ICampsiteTemplate>
            {
                new CatalogCampsiteTemplate("trail_campsite", "Trail Campsite")
            };
        }

        private static List<StartingStashItem> BuildStartingStash(Dictionary<string, IItemTemplate> items)
        {
            return new List<StartingStashItem>
            {
                StashItem(items, "war_hammer", 1),
                StashItem(items, "chain_vest", 1),
                StashItem(items, "iron_ring", 1),
                StashItem(items, "blessed_mace", 1),
                StashItem(items, "silk_robe", 2),
                StashItem(items, "pendant_mercy", 1),
                StashItem(items, "viper_fang", 1),
                StashItem(items, "leather_coat", 1),
                StashItem(items, "luck_charm", 1),
                StashItem(items, "emberwood_staff", 1),
                StashItem(items, "focus_band", 1),
                StashItem(items, "iron_sword", 1),
                StashItem(items, "oak_bow", 1),
                StashItem(items, "scout_cloak", 1),
                StashItem(items, "orb_shield_wall", 1),
                StashItem(items, "orb_challenge", 1),
                StashItem(items, "orb_healing_light", 1),
                StashItem(items, "orb_ward", 1),
                StashItem(items, "orb_shadowstep", 1),
                StashItem(items, "orb_hamstring", 1),
                StashItem(items, "orb_fireball", 1),
                StashItem(items, "orb_frost_nova", 1),
                StashItem(items, "support_increased_damage", 1),
                StashItem(items, "support_extended_range", 1),
                StashItem(items, "support_increased_area", 1),
                StashItem(items, "support_burning", 1),
                StashItem(items, "support_reduced_cost", 1),
                StashItem(items, "passive_vitality", 1),
                StashItem(items, "passive_bulwark", 1),
                StashItem(items, "passive_renewal", 1),
                StashItem(items, "passive_precision", 1),
                StashItem(items, "passive_focus", 1),
                StashItem(items, "health_potion", 2)
            };
        }

        private static StartingStashItem StashItem(Dictionary<string, IItemTemplate> items, string id, int count)
        {
            return new StartingStashItem(items[id], count);
        }

        private static CatalogEncounterTemplate Encounter(
            string id,
            string name,
            int width,
            int height,
            CellCoord[] rocks,
            IEncounterSpawn[] partyMembers,
            IEncounterSpawn[] enemies)
        {
            return new CatalogEncounterTemplate(
                id,
                name,
                "Skirmish",
                width,
                height,
                rocks,
                partyMembers,
                enemies,
                new[]
                {
                    "hunter_edge", "aegis_mail", "focus_band", "serrated_blade", "executioner_axe",
                    "oak_bow", "war_hammer", "bulwark_plate", "scout_cloak", "luck_charm", "silk_robe"
                },
                new[]
                {
                    "passive_executioner", "passive_opportunist", "passive_momentum", "passive_retaliation",
                    "passive_ironhide", "passive_focus", "passive_precision"
                },
                new[] { "leather_coat", "scout_cloak", "iron_ring", "luck_charm" },
                new[] { "passive_renewal", "passive_vitality", "passive_ironhide" });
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
                new CatalogConditionTemplate("hide", "Hide", 0, 0, false, 1f, Hex("8A8F9A"), false, false, false, false, true, false),
                Granted("bloodlust", "Bloodlust", "Killing an enemy restores 2 AP", ConditionGrantTrigger.None, ConditionGrantKind.None, 0, 1f, 0f, 2, 0, 0),
                Granted("regen", "Regeneration", "Heal 2 at the start of your turn", ConditionGrantTrigger.None, ConditionGrantKind.None, 0, 1f, 0f, 0, 2, 0),
                Granted("passive_vitality", "Vitality", "Increases maximum health by 8.", ConditionGrantTrigger.Always, ConditionGrantKind.MaxHealth, 8, 1f, 0f, 0, 0, 0),
                Granted("passive_precision", "Precision", "Increases critical hit chance by 10%.", ConditionGrantTrigger.Always, ConditionGrantKind.CritChance, 10, 1f, 0f, 0, 0, 0),
                Granted("passive_retaliation", "Retaliation", "Deals 3 damage to an attacker that strikes this character.", ConditionGrantTrigger.DamageReceived, ConditionGrantKind.Retaliate, 3, 1f, 0f, 0, 0, 0),
                Granted("passive_executioner", "Executioner", "Deals 40% more damage to enemies below 40% health.", ConditionGrantTrigger.AttackPerformed, ConditionGrantKind.BonusVsLowHealth, 0, 1.4f, 0.4f, 0, 0, 0),
                Granted("passive_momentum", "Momentum", "After defeating an enemy, gain +3 damage until the end of the turn.", ConditionGrantTrigger.EnemyDefeated, ConditionGrantKind.Momentum, 3, 1f, 0f, 0, 0, 0),
                Granted("passive_bulwark", "Bulwark", "Takes 25% less damage while above 60% health.", ConditionGrantTrigger.DamageReceived, ConditionGrantKind.DamageReductionAboveThreshold, 0, 0.75f, 0.6f, 0, 0, 0),
                Granted("passive_opportunist", "Opportunist Orb", "Deals 35% more damage to stunned, rooted, or taunted enemies.", ConditionGrantTrigger.AttackPerformed, ConditionGrantKind.BonusVsControlled, 0, 1.35f, 0f, 0, 0, 0),
                Granted("passive_renewal", "Renewal", "Restores 6 health after an encounter.", ConditionGrantTrigger.EncounterEnd, ConditionGrantKind.RestoreHealth, 6, 1f, 0f, 0, 0, 0),
                Granted("passive_focus", "Focus", "Increases critical hit chance by 5%.", ConditionGrantTrigger.Always, ConditionGrantKind.CritChance, 5, 1f, 0f, 0, 0, 0),
                Granted("passive_ironhide", "Ironhide", "Increases maximum health by 4.", ConditionGrantTrigger.Always, ConditionGrantKind.MaxHealth, 4, 1f, 0f, 0, 0, 0),
            };
        }

        private static CatalogConditionTemplate Granted(
            string id,
            string name,
            string description,
            ConditionGrantTrigger trigger,
            ConditionGrantKind kind,
            int amount,
            float multiplier,
            float healthThreshold,
            int onKillActionPoints,
            int turnStartHeal,
            int firstAbilityDiscount)
        {
            return new CatalogConditionTemplate(
                id,
                name,
                0,
                0,
                false,
                1f,
                Hex("FFD54A"),
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                description,
                trigger,
                kind,
                amount,
                multiplier,
                healthThreshold,
                onKillActionPoints,
                turnStartHeal,
                firstAbilityDiscount);
        }

        private static List<IAbilityTemplate> LoadoutAbilities(
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions)
        {
            return new List<IAbilityTemplate>
            {
                A("attack", "Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "Basic attack at weapon range.", effects, Dmg("attack", 0, 4, 6, StatKind.Power)),
                A("defend", "Defend", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Brace and gain Defending until your next turn.", effects, ConditionFx(conditions, "defend", 0, "guard", 1)),
                A("taunt", "Taunt", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 Cells must attack you on their next turn.", effects, ConditionFx(conditions, "taunt", 0, "taunt", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("blessing", "Blessing", "shield-plus", 3, 3, TargetKind.Area, T("buff", "ability", "aoe", "defensive"), "Shield allies in an area (absorbs 6 damage).", effects, ConditionFx(conditions, "blessing", 0, "shield", 2, 6)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("stab", "Backstab", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A precise, deadly stab.", effects, Dmg("stab", 0, 5, 8, StatKind.Power)),
                A("knives", "Throwing Knives", "crosshair", 2, 4, TargetKind.Enemy, T("attack", "ranged", "projectile"), "Hurl a knife at a distant foe.", effects, Dmg("knives", 0, 3, 5, StatKind.Power)),
                A("kidney_shot", "Kidney Shot", "lightning", 3, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Stun an adjacent enemy: it loses its next turn.", effects, Dmg("kidney_shot", 0, 2, 3, StatKind.Power), ConditionFx(conditions, "kidney_shot", 1, "stun", 1)).WithCooldown(2),
                A("firebolt", "Firebolt", "fire", 3, 6, TargetKind.Enemy, T("ability", "ranged", "projectile", "fire"), "Launch a bolt of fire. Extra projectiles seek nearby enemies.", effects, Dmg("firebolt", 0, 5, 7, StatKind.Power)),
                A("chill", "Frost Snare", "snowflake", 2, 5, TargetKind.Enemy, T("ability", "ranged", "control", "frost"), "Freeze an enemy in place: it cannot move next turn.", effects, Dmg("chill", 0, 2, 3, StatKind.Power), ConditionFx(conditions, "chill", 1, "root", 1)),
                A("s2_challenge", "Challenge", "megaphone", 2, 0, TargetKind.Self, T("control"), "Enemies within 2 Cells must attack you on their next turn.", effects, ConditionFx(conditions, "s2_challenge", 0, "taunt", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("s2_ward", "Ward", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "ability", "defensive"), "Protect an ally with temporary damage reduction until their next turn.", effects, ConditionFx(conditions, "s2_ward", 0, "guard", 1)),
                A("s2_hamstring", "Hamstring", "lightning", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Cut an adjacent enemy so they cannot move on their next turn.", effects, Dmg("s2_hamstring", 0, 2, 4, StatKind.Power), ConditionFx(conditions, "s2_hamstring", 1, "root", 1)).WithCooldown(1),
                A("s2_hexbolt", "Hex Bolt", "skull", 2, 5, TargetKind.Enemy, T("ability", "ranged"), "A ranged curse bolt. Rocks block line of sight.", effects, Dmg("s2_hexbolt", 0, 3, 5, StatKind.Power)),
                A("s2_cinder", "Cinder Burst", "bomb", 3, 4, TargetKind.Area, T("ability", "aoe"), "Scorch a small area from a distance.", effects, Dmg("s2_cinder", 0, 3, 5, StatKind.Power)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s3_fireball", "Fireball", "bomb", 4, 5, TargetKind.Area, T("ability", "aoe", "fire"), "Explode a fireball in a target area.", effects, Dmg("s3_fireball", 0, 4, 6, StatKind.Power)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s3_heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee"), "A brutal melee blow.", effects, Dmg("s3_heavy_strike", 0, 6, 9, StatKind.Power)),
                A("s3_healing_light", "Healing Light", "heart", 2, 4, TargetKind.Ally, T("heal", "ability"), "Restore health to an ally.", effects, Heal("s3_healing_light", 0, 6, 9, StatKind.Power)),
                A("s3_frost_nova", "Frost Nova", "snowflake", 3, 0, TargetKind.Self, T("ability", "aoe", "control", "frost"), "Burst frost around you, damaging and rooting nearby enemies.", effects, Dmg("s3_frost_nova", 0, 3, 5, StatKind.Power), ConditionFx(conditions, "s3_frost_nova", 1, "root", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("s3_shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff"), "Raise a shield wall: +6 armor until your next turn.", effects, ConditionFx(conditions, "s3_shield_wall", 0, "bulwark", 1)),
                A("s3_shadowstep", "Shadowstep", "ghost", 1, 4, TargetKind.Cell, T("movement"), "Teleport to an empty Cell, ignoring obstacles.", effects, Teleport("s3_shadowstep", 0)),
                A("cleave", "Cleave", "sword", 3, 0, TargetKind.Self, T("attack", "melee", "aoe"), "Sweep your weapon through adjacent enemies.", effects, Dmg("cleave", 0, 4, 6, StatKind.Power)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("shield_bash", "Shield Bash", "shield", 2, 1, TargetKind.Enemy, T("attack", "melee", "control"), "Bash an adjacent enemy, damaging and stunning them.", effects, Dmg("shield_bash", 0, 3, 5, StatKind.Power), ConditionFx(conditions, "shield_bash", 1, "stun", 1)).WithCooldown(2),
                A("charge", "Charge", "ghost", 1, 3, TargetKind.Cell, T("movement"), "Rush to an empty Cell, ignoring obstacles.", effects, Teleport("charge", 0)),
                A("prayer_of_healing", "Prayer of Healing", "heart", 3, 3, TargetKind.Area, T("heal", "ability", "aoe"), "Restore health to allies in a small area.", effects, Heal("prayer_of_healing", 0, 4, 7, StatKind.Power)).WithArea(1, AffectsKind.Ally).WithCooldown(1),
                A("mass_ward", "Mass Ward", "shield-plus", 3, 3, TargetKind.Area, T("buff", "ability", "aoe", "defensive"), "Grant Guard to allies in a small area.", effects, ConditionFx(conditions, "mass_ward", 0, "guard", 1)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("sanctuary", "Sanctuary", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "ability", "defensive"), "Shelter an ally in holy light, absorbing 8 damage.", effects, ConditionFx(conditions, "sanctuary", 0, "shield", 2, 8)).WithCooldown(2),
                A("hide", "Hide", "eye", 2, 0, TargetKind.Self, T("utility"), "Slip from sight. Enemies ignore you until you attack.", effects, ConditionFx(conditions, "hide", 0, "hide", 2)).WithCooldown(2),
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

        private static List<IItemTemplate> BuildItems(
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions,
            Dictionary<string, IAbilityTemplate> abilities)
        {
            var items = new List<IItemTemplate>
            {
                Equipment("iron_sword", "Iron Sword", "weapon", "+1 Power, +1 damage. Attack range 1.", 1, 0, 0, 0, 0, 1, 0, 1),
                EquipmentPerk("serrated_blade", "Serrated Blade", "weapon", "+1 Power. Melee hits apply Bleed. Attack range 1.", 1, 0, 0, 0, 0, 0, 0, 1, EquipmentPerkKind.AbilityMod, 0, 0, 1f, "Serrated", T("melee"), 0, 0, 0, 0, 0, 1f, ConditionEffect(effects, conditions, "serrated_blade:perk", "bleed", 3)),
                EquipmentPerk("hunter_edge", "Hunter's Edge", "weapon", "+1 Speed, +1 damage. +40% damage to controlled enemies. Attack range 1.", 0, 0, 1, 0, 0, 1, 0, 1, EquipmentPerkKind.BonusVsControlled, 0, 0, 1.4f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null),
                Equipment("blessed_mace", "Blessed Mace", "weapon", "+2 Power. Attack range 1.", 2, 0, 0, 0, 0, 0, 0, 1),
                Equipment("viper_fang", "Viper Fang", "weapon", "+2 Speed, +5% crit chance. Attack range 1.", 0, 0, 2, 0, 0, 0, 5, 1),
                Equipment("emberwood_staff", "Emberwood Staff", "weapon", "+2 Power. Attack range 2.", 2, 0, 0, 0, 0, 0, 0, 2),
                EquipmentPerk("executioner_axe", "Executioner Axe", "weapon", "+2 Power. +30% damage to enemies below 40% health. Attack range 1.", 2, 0, 0, 0, 0, 0, 0, 1, EquipmentPerkKind.BonusVsLowHealth, 0, 0, 1.3f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null),
                Equipment("oak_bow", "Oak Bow", "weapon", "+1 Speed. Attack range 5.", 0, 0, 1, 0, 0, 0, 0, 5),
                Equipment("war_hammer", "War Hammer", "weapon", "+2 Power, +1 damage. Attack range 1.", 2, 0, 0, 0, 0, 1, 0, 1),
                Equipment("chain_vest", "Chain Vest", "armor", "+1 armor, +1 Toughness.", 0, 1, 0, 1, 0, 0, 0, 1),
                EquipmentPerk("bulwark_plate", "Bulwark Plate", "armor", "+2 armor, +4 max Health. Defensive buffs last 1 turn longer.", 0, 0, 0, 2, 4, 0, 0, 1, EquipmentPerkKind.AbilityMod, 0, 0, 1f, "Bulwark", T("defensive"), 0, 0, 0, 0, 1, 1f, null),
                EquipmentPerk("aegis_mail", "Aegis Mail", "armor", "+2 armor. Defensive abilities grant 3 extra armor.", 0, 0, 0, 2, 0, 0, 0, 1, EquipmentPerkKind.DefensiveAbilityBonus, 3, 0, 1f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null),
                Equipment("leather_coat", "Leather Coat", "armor", "+1 armor, +1 Speed.", 0, 0, 1, 1, 0, 0, 0, 1),
                Equipment("silk_robe", "Silk Robe", "armor", "+2 Power.", 2, 0, 0, 0, 0, 0, 0, 1),
                Equipment("scout_cloak", "Scout Cloak", "armor", "+1 armor, +1 Speed.", 0, 0, 1, 1, 0, 0, 0, 1),
                Equipment("iron_ring", "Iron Ring", "accessory", "+1 Toughness.", 0, 1, 0, 0, 0, 0, 0, 1),
                EquipmentPerk("pendant_mercy", "Pendant of Mercy", "accessory", "+1 Power. Heals also grant a 4-point Shield.", 1, 0, 0, 0, 0, 0, 0, 1, EquipmentPerkKind.AbilityMod, 0, 0, 1f, "Mercy", T("heal"), 0, 0, 0, 0, 0, 1f, ConditionEffect(effects, conditions, "pendant_mercy:perk", "shield", 2, 4)),
                AfterHeal("focus_band", "Focus Band", "accessory", "+1 Power. After using a healing ability, restore 3 health and gain 1 AP.", 1, 0, 0, 0, 0, 0, 0, 1, 3, 1, effects),
                Equipment("luck_charm", "Luck Charm", "accessory", "+1 Speed, +5% crit chance.", 0, 0, 1, 0, 0, 0, 5, 1),
                Consumable("health_potion", "Health Potion", "Drink to restore health. Spends 1 Action Point in Combat.", effects),
            };

            AddAbilityOrbs(items, abilities);
            AddSupportOrbs(items, effects, conditions);
            AddLinkedSupports(items, effects, conditions);
            AddPassiveOrbs(items, conditions);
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
            items.Add(AbilityOrb("orb_hide", "Hide Orb", "Grants Hide, hiding from enemies until you attack.", abilities["hide"]));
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

        private static void AddPassiveOrbs(List<IItemTemplate> items, Dictionary<string, IConditionTemplate> conditions)
        {
            items.Add(PassiveOrb("passive_vitality", "Vitality", "Increases maximum health by 8.", conditions["passive_vitality"]));
            items.Add(PassiveOrb("passive_precision", "Precision", "Increases critical hit chance by 10%.", conditions["passive_precision"]));
            items.Add(PassiveOrb("passive_retaliation", "Retaliation", "Deals 3 damage to an attacker that strikes this character.", conditions["passive_retaliation"]));
            items.Add(PassiveOrb("passive_executioner", "Executioner", "Deals 40% more damage to enemies below 40% health.", conditions["passive_executioner"]));
            items.Add(PassiveOrb("passive_momentum", "Momentum", "After defeating an enemy, gain +3 damage until the end of the turn.", conditions["passive_momentum"]));
            items.Add(PassiveOrb("passive_bulwark", "Bulwark", "Takes 25% less damage while above 60% health.", conditions["passive_bulwark"]));
            items.Add(PassiveOrb("passive_opportunist", "Opportunist Orb", "Deals 35% more damage to stunned, rooted, or taunted enemies.", conditions["passive_opportunist"]));
            items.Add(PassiveOrb("passive_renewal", "Renewal", "Restores 6 health after an encounter.", conditions["passive_renewal"]));
            items.Add(PassiveOrb("passive_focus", "Focus", "Increases critical hit chance by 5%.", conditions["passive_focus"]));
            items.Add(PassiveOrb("passive_ironhide", "Ironhide", "Increases maximum health by 4.", conditions["passive_ironhide"]));
        }

        private static CatalogItemTemplate Equipment(string id, string name, string slot, string description, int power, int toughness, int speed, int armor, int maxHealth, int damage, int critChance, int range)
        {
            return EquipmentPerk(id, name, slot, description, power, toughness, speed, armor, maxHealth, damage, critChance, range, EquipmentPerkKind.None, 0, 0, 1f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null);
        }

        private static CatalogItemTemplate EquipmentPerk(string id, string name, string slot, string description, int power, int toughness, int speed, int armor, int maxHealth, int damage, int critChance, int range, EquipmentPerkKind perkKind, int perkAmount, int perkActionPoints, float perkMultiplier, string perkName, string[] perkRequires, int perkAbilityActionPoints, int perkRange, int perkAreaRadius, int perkProjectiles, int perkDuration, float perkDamageMultiplier, IEffectTemplate perkEffect)
        {
            EquipmentSlot slotKind = ResolveSlotKind(slot);
            ItemSlot itemSlot = ResolveItemSlot(slotKind, false);
            return new CatalogItemTemplate(
                id,
                name,
                slot,
                description,
                power,
                toughness,
                speed,
                armor,
                maxHealth,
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

        private static CatalogItemTemplate AfterHeal(string id, string name, string slot, string description, int power, int toughness, int speed, int armor, int maxHealth, int damage, int critChance, int range, int perkAmount, int perkActionPoints, List<IEffectTemplate> effects)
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
                power,
                toughness,
                speed,
                armor,
                maxHealth,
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
                0, 0, 0, 0, 0, 0, 0, 1,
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
                0, 0, 0, 0, 0, 0, 0, 0,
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
                0, 0, 0, 0, 0, 0, 0, 0,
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

        private static CatalogItemTemplate PassiveOrb(string id, string name, string description, IConditionTemplate grantedCondition)
        {
            return new CatalogItemTemplate(
                id,
                name,
                "passive",
                description,
                0, 0, 0, 0, 0, 0, 0, 0,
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
                grantedCondition);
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
            Dictionary<string, IItemTemplate> items)
        {
            return new List<ICharacterTemplate>
            {
                PartyMember("brakka_s4", "Brakka", "Warrior", "Tank / Damage", Hex("4A7BD0"), 6, 7, 2, 2, 4, 3, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("iona_s4", "Iona", "Cleric", "Healer / Support", Hex("E8C55A"), 6, 5, 2, 1, 4, 2, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("vex_s4", "Vex", "Rogue", "Damage / Controller", Hex("4FB477"), 7, 4, 7, 0, 5, 7, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("orin_s4", "Orin", "Mage", "Damage / Controller", Hex("9B6BE0"), 7, 3, 3, 0, 4, 4, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("rowan", "Rowan", "Warrior", "Tank / Frontline", Hex("3D6FBF"), 6, 7, 3, 2, 4, 3, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("sera", "Sera", "Cleric", "Healer / Support", Hex("E0B84A"), 6, 6, 3, 1, 4, 3, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("nyx", "Nyx", "Rogue", "Damage / Control", Hex("3FA36A"), 6, 4, 6, 0, 5, 6, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("alden", "Alden", "Mage", "Ranged / Control", Hex("8B5AD6"), 7, 4, 4, 0, 4, 4, 1, null, null, null, Array.Empty<IAbilityLoadout>()),
                Enemy("bruiser", "Bruiser", "Ogre Bruiser", "bruiser", Hex("8E2B2B"), 1.2f, 30, 2, 3, 2, 6, 5, 1, abilities, Array.Empty<string>()),
                Enemy("skirmisher", "Skirmisher", "Goblin Skirmisher", "skirmisher", Hex("D9863A"), 0.82f, 14, 0, 5, 6, 6, 2, 6, abilities, Array.Empty<string>()),
                Enemy("caster", "Caster", "Goblin Caster", "caster", Hex("A15CC2"), 0.85f, 16, 0, 3, 4, 5, 2, 3, abilities, new[] { "s2_hexbolt", "s2_cinder" }),
            };
        }

        private static CatalogCharacterTemplate PartyMember(
            string id,
            string name,
            string presetName,
            string roles,
            ColorRgba color,
            int power,
            int toughness,
            int speed,
            int armor,
            int moveRange,
            int initiative,
            int attackRange,
            IItemTemplate[] equipment,
            IConditionTemplate[] conditions,
            IItemTemplate[] startingOrbs,
            IAbilityLoadout[] abilities)
        {
            return new CatalogCharacterTemplate(
                id,
                name,
                presetName,
                roles,
                string.Empty,
                color,
                1f,
                0,
                power,
                toughness,
                speed,
                armor,
                moveRange,
                initiative,
                attackRange,
                equipment,
                conditions,
                startingOrbs,
                abilities);
        }

        private static CatalogCharacterTemplate Enemy(
            string id,
            string displayName,
            string presetName,
            string ai,
            ColorRgba color,
            float bodyScale,
            int baseHealth,
            int armor,
            int moveRange,
            int initiative,
            int power,
            int toughness,
            int speed,
            Dictionary<string, IAbilityTemplate> abilities,
            string[] abilityIds)
        {
            var loadouts = new IAbilityLoadout[abilityIds == null ? 0 : abilityIds.Length];
            for (int i = 0; i < loadouts.Length; i++)
            {
                loadouts[i] = new CatalogAbilityLoadout(abilities[abilityIds[i]], Array.Empty<IItemTemplate>());
            }

            int attackRange = 1;
            return new CatalogCharacterTemplate(
                id,
                displayName,
                presetName,
                ai,
                ai,
                color,
                bodyScale,
                baseHealth,
                power,
                toughness,
                speed,
                armor,
                moveRange,
                initiative,
                attackRange,
                Array.Empty<IItemTemplate>(),
                Array.Empty<IConditionTemplate>(),
                Array.Empty<IItemTemplate>(),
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

        private static IReadOnlyList<StartingStashItem> CopyStartingStash(IReadOnlyList<StartingStashItem> source)
        {
            var list = new List<StartingStashItem>();
            if (source == null)
            {
                return list;
            }

            for (int i = 0; i < source.Count; i++)
            {
                StartingStashItem entry = source[i];
                if (entry != null && entry.Item != null && entry.Count > 0)
                {
                    list.Add(entry);
                }
            }

            return list;
        }

        private static AdventureStopPool BuildStopPool(
            IReadOnlyList<IEncounterTemplate> encounters,
            IReadOnlyList<ICampsiteTemplate> campsites,
            IReadOnlyList<string> skirmishIds,
            IReadOnlyList<string> campsiteIds)
        {
            var skirmishes = new List<IEncounterTemplate>();
            if (skirmishIds != null)
            {
                for (int i = 0; i < skirmishIds.Count; i++)
                {
                    IEncounterTemplate encounter = FindEncounterById(encounters, skirmishIds[i]);
                    if (encounter != null)
                    {
                        skirmishes.Add(encounter);
                    }
                }
            }

            var poolCampsites = new List<ICampsiteTemplate>();
            if (campsiteIds != null)
            {
                for (int i = 0; i < campsiteIds.Count; i++)
                {
                    ICampsiteTemplate campsite = FindCampsiteById(campsites, campsiteIds[i]);
                    if (campsite != null)
                    {
                        poolCampsites.Add(campsite);
                    }
                }
            }

            return new AdventureStopPool(skirmishes, poolCampsites);
        }

        private static string[] StopPoolIds(IReadOnlyList<IEncounterTemplate> encounters)
        {
            var ids = new string[encounters == null ? 0 : encounters.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = encounters[i] != null ? encounters[i].Id : string.Empty;
            }

            return ids;
        }

        private static string[] StopPoolCampsiteIds(IReadOnlyList<ICampsiteTemplate> campsites)
        {
            var ids = new string[campsites == null ? 0 : campsites.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = campsites[i] != null ? campsites[i].Id : string.Empty;
            }

            return ids;
        }

        private static IEncounterTemplate FindEncounterById(IReadOnlyList<IEncounterTemplate> encounters, string id)
        {
            if (encounters == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < encounters.Count; i++)
            {
                if (encounters[i] != null && encounters[i].Id == id)
                {
                    return encounters[i];
                }
            }

            return null;
        }

        private static ICampsiteTemplate FindCampsiteById(IReadOnlyList<ICampsiteTemplate> campsites, string id)
        {
            if (campsites == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < campsites.Count; i++)
            {
                if (campsites[i] != null && campsites[i].Id == id)
                {
                    return campsites[i];
                }
            }

            return null;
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

    }
}
