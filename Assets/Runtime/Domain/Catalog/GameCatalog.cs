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
using Tactics.Runtime.Domain.Party.Orbs;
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
            : this(BuildCatalogTemplates())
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

        private static CatalogTemplateSet BuildCatalogTemplates()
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
            int manaCost,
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
                copied,
                manaCost: manaCost);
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

        private static IEffectTemplate GainAp(string abilityId, int index, int amount)
        {
            return CatalogEffectTemplate.GainAp(abilityId + ":" + index, amount);
        }

        private static List<IEncounterTemplate> BuildEncounters(Dictionary<string, ICharacterTemplate> characters)
        {
            return new List<IEncounterTemplate>
            {
                Encounter(
                    "ridge_watch",
                    "Ridge Watch",
                    16,
                    16,
                    new[] { V(6, 7), V(7, 8), V(9, 6) },
                    StartingPartySpawns(characters),
                    new[] { S(characters, "skirmish_bruiser", 8, 8), S(characters, "skirmish_skirmisher", 7, 4), S(characters, "skirmish_skirmisher", 7, 11) }),
                Encounter(
                    "stone_ford",
                    "Stone Ford",
                    16,
                    16,
                    new[] { V(5, 4), V(8, 8), V(10, 5), V(7, 11) },
                    StartingPartySpawns(characters),
                    new[] { S(characters, "skirmish_skirmisher", 7, 4), S(characters, "skirmish_skirmisher", 7, 8), S(characters, "skirmish_skirmisher", 8, 12), S(characters, "skirmish_hexer", 9, 7) }),
                Encounter(
                    "caster_hollow",
                    "Caster Hollow",
                    16,
                    16,
                    new[] { V(6, 5), V(6, 10), V(9, 7) },
                    StartingPartySpawns(characters),
                    new[] { S(characters, "skirmish_bruiser", 7, 7), S(characters, "skirmish_hexer", 8, 5), S(characters, "skirmish_skirmisher", 7, 10) }),
                Encounter(
                    "prototype",
                    "Prototype",
                    20,
                    20,
                    new[] { V(9, 9), V(10, 8), V(10, 11) },
                    StartingPartySpawns(characters),
                    new[] { S(characters, "bruiser", 16, 9), S(characters, "skirmisher", 17, 7), S(characters, "skirmisher", 17, 11) }),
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
                StashItem(items, "support_efficient_casting", 1),
                StashItem(items, "passive_vitality", 1),
                StashItem(items, "passive_wellspring", 1),
                StashItem(items, "passive_bulwark", 1),
                StashItem(items, "passive_renewal", 1),
                StashItem(items, "passive_precision", 1),
                StashItem(items, "passive_focus", 1),
                StashItem(items, "health_potion", 2),
                StashItem(items, "mana_potion", 2),
                StashItem(items, "knight_lance", 1),
                StashItem(items, "hunting_spear", 1),
                StashItem(items, "ritual_dagger", 1),
                StashItem(items, "crystal_wand", 1),
                StashItem(items, "iron_flail", 1),
                StashItem(items, "pilgrim_mace", 1),
                StashItem(items, "throwing_hatchet", 1),
                StashItem(items, "oak_staff", 1),
                StashItem(items, "scale_mail", 1),
                StashItem(items, "padded_jack", 1),
                StashItem(items, "hooded_cloak", 1),
                StashItem(items, "plate_harness", 1),
                StashItem(items, "pilgrim_vestments", 1),
                StashItem(items, "warden_torc", 1),
                StashItem(items, "assassin_signet", 1),
                StashItem(items, "sage_circlet", 1),
                StashItem(items, "wellspring_charm", 1),
                StashItem(items, "traveler_boots", 1),
                StashItem(items, "holy_symbol", 1),
                StashItem(items, "greater_health_potion", 1),
                StashItem(items, "bandage", 1),
                StashItem(items, "guard_tonic", 1),
                StashItem(items, "barrier_draught", 1),
                StashItem(items, "stamina_tonic", 1),
                StashItem(items, "orb_hex_bolt", 1),
                StashItem(items, "orb_cinder_burst", 1),
                StashItem(items, "orb_hold_the_line", 1),
                StashItem(items, "orb_rally", 1),
                StashItem(items, "orb_smite", 1),
                StashItem(items, "orb_lay_on_hands", 1),
                StashItem(items, "orb_poison_blade", 1),
                StashItem(items, "orb_fan_of_knives", 1),
                StashItem(items, "orb_arcane_barrier", 1),
                StashItem(items, "orb_lightning_bolt", 1),
                StashItem(items, "orb_heavy_strike", 1),
                StashItem(items, "orb_cleave", 1),
                StashItem(items, "orb_shield_bash", 1),
                StashItem(items, "orb_charge", 1),
                StashItem(items, "orb_taunt", 1),
                StashItem(items, "orb_prayer_of_healing", 1),
                StashItem(items, "orb_mass_ward", 1),
                StashItem(items, "orb_sanctuary", 1),
                StashItem(items, "orb_blessing", 1),
                StashItem(items, "orb_backstab", 1),
                StashItem(items, "orb_kidney_shot", 1),
                StashItem(items, "orb_throwing_knives", 1),
                StashItem(items, "orb_hide", 1),
                StashItem(items, "orb_smoke_bomb", 1),
                StashItem(items, "orb_firebolt", 1),
                StashItem(items, "orb_frost_snare", 1),
                StashItem(items, "orb_blink", 1),
                StashItem(items, "orb_ice_block", 1),
                StashItem(items, "support_hemorrhage", 1),
                StashItem(items, "support_enfeebling", 1),
                StashItem(items, "support_lingering_magic", 1),
                StashItem(items, "support_multicast", 1),
                StashItem(items, "passive_retaliation", 1),
                StashItem(items, "passive_executioner", 1),
                StashItem(items, "passive_momentum", 1),
                StashItem(items, "passive_opportunist", 1),
                StashItem(items, "passive_ironhide", 1),
                StashItem(items, "passive_bloodlust", 1),
                StashItem(items, "passive_regeneration", 1),
                StashItem(items, "passive_thick_hide", 1),
                StashItem(items, "passive_deadeye", 1),
                StashItem(items, "passive_guardian", 1),
                StashItem(items, "passive_second_wind", 1),
                StashItem(items, "support_attack_open_vein", 1),
                StashItem(items, "support_attack_measured_blow", 1),
                StashItem(items, "support_defend_hold_fast", 1),
                StashItem(items, "support_defend_iron_resolve", 1),
                StashItem(items, "support_fireball_meteor_heart", 1),
                StashItem(items, "support_fireball_wildfire", 1),
                StashItem(items, "support_heavy_strike_skullsplitter", 1),
                StashItem(items, "support_heavy_strike_headsman", 1),
                StashItem(items, "support_healing_light_merciful_ward", 1),
                StashItem(items, "support_healing_light_distant_mercy", 1),
                StashItem(items, "support_frost_nova_permafrost", 1),
                StashItem(items, "support_frost_nova_shattering_cold", 1),
                StashItem(items, "support_shield_wall_unyielding", 1),
                StashItem(items, "support_shield_wall_tower_shield", 1),
                StashItem(items, "support_shadowstep_umbral_reach", 1),
                StashItem(items, "support_shadowstep_flicker", 1),
                StashItem(items, "support_taunt_bellowing_challenge", 1),
                StashItem(items, "support_taunt_goading", 1),
                StashItem(items, "support_blessing_consecrated_ground", 1),
                StashItem(items, "support_blessing_lasting_blessing", 1),
                StashItem(items, "support_backstab_exposed_vein", 1),
                StashItem(items, "support_backstab_assassinate", 1),
                StashItem(items, "support_kidney_shot_crippling_blow", 1),
                StashItem(items, "support_kidney_shot_dirty_fighting", 1),
                StashItem(items, "support_cleave_whirlwind", 1),
                StashItem(items, "support_cleave_blood_sweep", 1),
                StashItem(items, "support_shield_bash_concussive", 1),
                StashItem(items, "support_shield_bash_shield_charge", 1),
                StashItem(items, "support_charge_thunderous_rush", 1),
                StashItem(items, "support_charge_relentless", 1),
                StashItem(items, "support_prayer_circle_of_mercy", 1),
                StashItem(items, "support_prayer_shared_hymn", 1),
                StashItem(items, "support_mass_ward_sanctified_circle", 1),
                StashItem(items, "support_mass_ward_enduring_ward", 1),
                StashItem(items, "support_sanctuary_greater_sanctuary", 1),
                StashItem(items, "support_sanctuary_distant_sanctuary", 1),
                StashItem(items, "support_knives_pinning_knife", 1),
                StashItem(items, "support_knives_long_toss", 1),
                StashItem(items, "support_hamstring_tendon_rip", 1),
                StashItem(items, "support_hamstring_deep_cut", 1),
                StashItem(items, "support_hide_deeper_shadow", 1),
                StashItem(items, "support_hide_vanish", 1),
                StashItem(items, "support_smoke_bomb_thick_smoke", 1),
                StashItem(items, "support_smoke_bomb_quick_toss", 1),
                StashItem(items, "support_firebolt_seeking_flame", 1),
                StashItem(items, "support_firebolt_twin_bolt", 1),
                StashItem(items, "support_frost_snare_deep_freeze", 1),
                StashItem(items, "support_frost_snare_frostbite", 1),
                StashItem(items, "support_blink_far_step", 1),
                StashItem(items, "support_blink_afterimage", 1),
                StashItem(items, "support_ice_block_glacial_tomb", 1),
                StashItem(items, "support_ice_block_rapid_freeze", 1),
                StashItem(items, "support_challenge_rallying_cry", 1),
                StashItem(items, "support_challenge_provocation", 1),
                StashItem(items, "support_ward_greater_ward", 1),
                StashItem(items, "support_ward_distant_ward", 1),
                StashItem(items, "support_hex_bolt_withering_hex", 1),
                StashItem(items, "support_hex_bolt_long_hex", 1),
                StashItem(items, "support_cinder_spreading_cinders", 1),
                StashItem(items, "support_cinder_searing_burst", 1),
                StashItem(items, "support_hold_the_line_shield_brothers", 1),
                StashItem(items, "support_hold_the_line_stand_firm", 1),
                StashItem(items, "support_rally_second_wind", 1),
                StashItem(items, "support_rally_quick_rally", 1),
                StashItem(items, "support_smite_righteous_reach", 1),
                StashItem(items, "support_smite_judgment", 1),
                StashItem(items, "support_lay_on_hands_overflowing_grace", 1),
                StashItem(items, "support_lay_on_hands_prepared_hands", 1),
                StashItem(items, "support_poison_blade_virulent_cut", 1),
                StashItem(items, "support_poison_blade_twin_fang", 1),
                StashItem(items, "support_fan_of_knives_wide_fan", 1),
                StashItem(items, "support_fan_of_knives_barbed_knives", 1),
                StashItem(items, "support_arcane_barrier_layered_barrier", 1),
                StashItem(items, "support_arcane_barrier_hasty_barrier", 1),
                StashItem(items, "support_lightning_bolt_chain_spark", 1),
                StashItem(items, "support_lightning_bolt_far_strike", 1)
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
                    "oak_bow", "war_hammer", "bulwark_plate", "scout_cloak", "luck_charm", "silk_robe",
                    "knight_lance", "hunting_spear", "ritual_dagger", "crystal_wand", "iron_flail",
                    "pilgrim_mace", "throwing_hatchet", "oak_staff", "scale_mail", "padded_jack",
                    "hooded_cloak", "plate_harness", "pilgrim_vestments", "warden_torc", "assassin_signet",
                    "sage_circlet", "traveler_boots", "holy_symbol"
                },
                new[]
                {
                    "passive_executioner", "passive_opportunist", "passive_momentum", "passive_retaliation",
                    "passive_ironhide", "passive_focus", "passive_precision", "passive_bloodlust",
                    "passive_regeneration", "passive_thick_hide", "passive_deadeye", "passive_guardian",
                    "passive_second_wind"
                },
                new[] { "leather_coat", "scout_cloak", "iron_ring", "luck_charm", "padded_jack", "traveler_boots" },
                new[] { "passive_renewal", "passive_vitality", "passive_ironhide", "passive_second_wind" });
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
                new CatalogConditionTemplate("hide", "Hidden", 0, 0, false, 1f, Hex("8A8F9A"), false, false, false, false, true, false),
                new CatalogConditionTemplate("evade", "Evading", 0, 5, false, 1f, Hex("C8E6A0"), false, false, false, false, false, false, true),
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
                Granted("passive_thick_hide", "Thick Hide", "Increases maximum Health by 6.", ConditionGrantTrigger.Always, ConditionGrantKind.MaxHealth, 6, 1f, 0f, 0, 0, 0),
                Granted("passive_deadeye", "Deadeye", "Increases critical hit chance by 8%.", ConditionGrantTrigger.Always, ConditionGrantKind.CritChance, 8, 1f, 0f, 0, 0, 0),
                Granted("passive_guardian", "Guardian", "Takes 20% less damage while above 50% Health.", ConditionGrantTrigger.DamageReceived, ConditionGrantKind.DamageReductionAboveThreshold, 0, 0.8f, 0.5f, 0, 0, 0),
                Granted("passive_second_wind", "Second Wind", "Restores 4 Health after an Encounter.", ConditionGrantTrigger.EncounterEnd, ConditionGrantKind.RestoreHealth, 4, 1f, 0f, 0, 0, 0),
                Granted("passive_wellspring", "Wellspring", "Increases maximum Mana by 6.", ConditionGrantTrigger.Always, ConditionGrantKind.MaxMana, 6, 1f, 0f, 0, 0, 0),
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
                A("attack", "Attack", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee", "attack"), "Basic attack at weapon range.", effects, 0, Dmg("attack", 0, 4, 6, StatKind.Power)),
                A("defend", "Defend", "shield", 2, 0, TargetKind.Self, T("defensive", "buff", "defend"), "Brace and gain Defending until your next turn.", effects, 0, ConditionFx(conditions, "defend", 0, "guard", 1)),
                A("taunt", "Taunt", "megaphone", 2, 0, TargetKind.Self, T("control", "taunt"), "Enemies within 2 Cells must attack you on their next turn.", effects, 0, ConditionFx(conditions, "taunt", 0, "taunt", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("blessing", "Blessing", "shield-plus", 3, 3, TargetKind.Area, T("buff", "ability", "aoe", "defensive", "blessing"), "Shield allies in an area (absorbs 6 damage).", effects, 6, ConditionFx(conditions, "blessing", 0, "shield", 2, 6)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("stab", "Backstab", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee", "stab"), "A precise, deadly stab.", effects, 0, Dmg("stab", 0, 5, 8, StatKind.Power)),
                A("knives", "Throwing Knives", "crosshair", 2, 4, TargetKind.Enemy, T("attack", "ranged", "projectile", "knives"), "Hurl a knife at a distant foe.", effects, 0, Dmg("knives", 0, 3, 5, StatKind.Power)),
                A("kidney_shot", "Kidney Shot", "lightning", 3, 1, TargetKind.Enemy, T("attack", "melee", "control", "kidney_shot"), "Stun an adjacent enemy: it loses its next turn.", effects, 0, Dmg("kidney_shot", 0, 2, 3, StatKind.Power), ConditionFx(conditions, "kidney_shot", 1, "stun", 1)).WithCooldown(2),
                A("firebolt", "Firebolt", "fire", 3, 6, TargetKind.Enemy, T("ability", "ranged", "projectile", "fire", "firebolt"), "Launch a bolt of fire. Extra projectiles seek nearby enemies.", effects, 6, Dmg("firebolt", 0, 5, 7, StatKind.Power)),
                A("chill", "Frost Snare", "snowflake", 2, 5, TargetKind.Enemy, T("ability", "ranged", "control", "frost", "chill"), "Freeze an enemy in place: it cannot move next turn.", effects, 5, Dmg("chill", 0, 2, 3, StatKind.Power), ConditionFx(conditions, "chill", 1, "root", 1)),
                A("s2_challenge", "Challenge", "megaphone", 2, 0, TargetKind.Self, T("control", "s2_challenge"), "Enemies within 2 Cells must attack you on their next turn.", effects, 0, ConditionFx(conditions, "s2_challenge", 0, "taunt", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("s2_ward", "Ward", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "ability", "defensive", "s2_ward"), "Protect an ally with temporary damage reduction until their next turn.", effects, 4, ConditionFx(conditions, "s2_ward", 0, "guard", 1)),
                A("s2_hamstring", "Hamstring", "lightning", 2, 1, TargetKind.Enemy, T("attack", "melee", "control", "s2_hamstring"), "Cut an adjacent enemy so they cannot move on their next turn.", effects, 0, Dmg("s2_hamstring", 0, 2, 4, StatKind.Power), ConditionFx(conditions, "s2_hamstring", 1, "root", 1)).WithCooldown(1),
                A("s2_hexbolt", "Hex Bolt", "skull", 2, 5, TargetKind.Enemy, T("ability", "ranged", "s2_hexbolt"), "A ranged curse bolt. Rocks block line of sight.", effects, 5, Dmg("s2_hexbolt", 0, 3, 5, StatKind.Power)),
                A("s2_cinder", "Cinder Burst", "bomb", 3, 4, TargetKind.Area, T("ability", "aoe", "s2_cinder"), "Scorch a small area from a distance.", effects, 8, Dmg("s2_cinder", 0, 3, 5, StatKind.Power)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s3_fireball", "Fireball", "bomb", 4, 5, TargetKind.Area, T("ability", "aoe", "fire", "s3_fireball"), "Explode a fireball in a target area.", effects, 10, Dmg("s3_fireball", 0, 4, 6, StatKind.Power)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("s3_heavy_strike", "Heavy Strike", "sword", 2, 1, TargetKind.Enemy, T("attack", "melee", "s3_heavy_strike"), "A brutal melee blow.", effects, 0, Dmg("s3_heavy_strike", 0, 6, 9, StatKind.Power)),
                A("s3_healing_light", "Healing Light", "heart", 2, 4, TargetKind.Ally, T("heal", "ability", "s3_healing_light"), "Restore health to an ally.", effects, 5, Heal("s3_healing_light", 0, 6, 9, StatKind.Power)),
                A("s3_frost_nova", "Frost Nova", "snowflake", 3, 0, TargetKind.Self, T("ability", "aoe", "control", "frost", "s3_frost_nova"), "Burst frost around you, damaging and rooting nearby enemies.", effects, 8, Dmg("s3_frost_nova", 0, 3, 5, StatKind.Power), ConditionFx(conditions, "s3_frost_nova", 1, "root", 1)).WithArea(2, AffectsKind.Enemy).WithCooldown(2),
                A("s3_shield_wall", "Shield Wall", "shield", 2, 0, TargetKind.Self, T("defensive", "buff", "s3_shield_wall"), "Raise a shield wall: +6 armor until your next turn.", effects, 0, ConditionFx(conditions, "s3_shield_wall", 0, "bulwark", 1)),
                A("s3_shadowstep", "Shadowstep", "ghost", 1, 4, TargetKind.Cell, T("movement", "s3_shadowstep"), "Teleport to an empty Cell, ignoring obstacles.", effects, 0, Teleport("s3_shadowstep", 0)),
                A("cleave", "Cleave", "sword", 3, 0, TargetKind.Self, T("attack", "melee", "aoe", "cleave"), "Sweep your weapon through adjacent enemies.", effects, 0, Dmg("cleave", 0, 4, 6, StatKind.Power)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("shield_bash", "Shield Bash", "shield", 2, 1, TargetKind.Enemy, T("attack", "melee", "control", "shield_bash"), "Bash an adjacent enemy, damaging and stunning them.", effects, 0, Dmg("shield_bash", 0, 3, 5, StatKind.Power), ConditionFx(conditions, "shield_bash", 1, "stun", 1)).WithCooldown(2),
                A("charge", "Charge", "ghost", 1, 3, TargetKind.Cell, T("movement", "charge"), "Rush to an empty Cell, ignoring obstacles.", effects, 0, Teleport("charge", 0)),
                A("prayer_of_healing", "Prayer of Healing", "heart", 3, 3, TargetKind.Area, T("heal", "ability", "aoe", "prayer_of_healing"), "Restore health to allies in a small area.", effects, 8, Heal("prayer_of_healing", 0, 4, 7, StatKind.Power)).WithArea(1, AffectsKind.Ally).WithCooldown(1),
                A("mass_ward", "Mass Ward", "shield-plus", 3, 3, TargetKind.Area, T("buff", "ability", "aoe", "defensive", "mass_ward"), "Grant Guard to allies in a small area.", effects, 7, ConditionFx(conditions, "mass_ward", 0, "guard", 1)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("sanctuary", "Sanctuary", "shield-plus", 2, 3, TargetKind.Ally, T("buff", "ability", "defensive", "sanctuary"), "Shelter an ally in holy light, absorbing 8 damage.", effects, 5, ConditionFx(conditions, "sanctuary", 0, "shield", 2, 8)).WithCooldown(2),
                A("hide", "Hide", "eye", 2, 0, TargetKind.Self, T("utility", "hide"), "Slip from sight. Enemies ignore you until you attack.", effects, 0, ConditionFx(conditions, "hide", 0, "hide", 2)).WithCooldown(2),
                A("smoke_bomb", "Smoke Bomb", "ghost", 2, 0, TargetKind.Self, T("defensive", "buff", "smoke_bomb"), "Vanish into smoke: +4 armor until your next turn.", effects, 0, ConditionFx(conditions, "smoke_bomb", 0, "guard", 1)),
                A("blink", "Blink", "ghost", 1, 4, TargetKind.Cell, T("movement", "ability", "blink"), "Teleport to an empty Cell, ignoring obstacles.", effects, 4, Teleport("blink", 0)),
                A("ice_block", "Ice Block", "snowflake", 2, 0, TargetKind.Self, T("defensive", "ability", "frost", "ice_block"), "Encases you in ice, absorbing 12 damage.", effects, 6, ConditionFx(conditions, "ice_block", 0, "shield", 2, 12)).WithCooldown(2),
                A("hold_the_line", "Hold the Line", "shield", 2, 0, TargetKind.Self, T("defensive", "buff", "aoe", "hold_the_line"), "Brace and grant Guard to nearby allies.", effects, 0, ConditionFx(conditions, "hold_the_line", 0, "guard", 1)).WithArea(1, AffectsKind.Ally).WithCooldown(2),
                A("rally", "Rally", "megaphone", 2, 0, TargetKind.Self, T("utility", "buff", "rally"), "Call the Party to action, restoring 2 Action Points and granting Guard.", effects, 0, GainAp("rally", 0, 2), ConditionFx(conditions, "rally", 1, "guard", 1)),
                A("smite", "Smite", "holy", 3, 3, TargetKind.Enemy, T("ability", "ranged", "smite"), "Strike a foe with holy force.", effects, 6, Dmg("smite", 0, 4, 7, StatKind.Power)),
                A("lay_on_hands", "Lay on Hands", "heart", 3, 1, TargetKind.Ally, T("heal", "ability", "lay_on_hands"), "Restore a large amount of Health to an adjacent ally.", effects, 8, Heal("lay_on_hands", 0, 10, 14, StatKind.Power)).WithCooldown(2),
                A("poison_blade", "Poison Blade", "knife", 2, 1, TargetKind.Enemy, T("attack", "melee", "poison_blade"), "Cut an adjacent foe and leave a bleeding wound.", effects, 0, Dmg("poison_blade", 0, 3, 5, StatKind.Power), ConditionFx(conditions, "poison_blade", 1, "bleed", 3)),
                A("fan_of_knives", "Fan of Knives", "crosshair", 3, 0, TargetKind.Self, T("attack", "aoe", "fan_of_knives"), "Fling knives through adjacent enemies.", effects, 0, Dmg("fan_of_knives", 0, 3, 5, StatKind.Power)).WithArea(1, AffectsKind.Enemy).WithCooldown(1),
                A("arcane_barrier", "Arcane Barrier", "shield", 2, 0, TargetKind.Self, T("defensive", "ability", "arcane_barrier"), "Raise a mage barrier, absorbing 8 damage.", effects, 5, ConditionFx(conditions, "arcane_barrier", 0, "shield", 2, 8)).WithCooldown(2),
                A("lightning_bolt", "Lightning Bolt", "lightning", 3, 6, TargetKind.Enemy, T("ability", "ranged", "lightning_bolt"), "Hurl a bolt of lightning at a distant foe.", effects, 6, Dmg("lightning_bolt", 0, 5, 8, StatKind.Power)),
                A("evade", "Evade", "ghost", 2, 0, TargetKind.Self, T("defensive", "buff", "evade"), "Slip aside and gain Evading until your next turn.", effects, 0, ConditionFx(conditions, "evade", 0, "evade", 1)).WithCooldown(1),
                A("blood_drain", "Blood Drain", "heart", 2, 1, TargetKind.Enemy, T("attack", "melee", "drain", "blood_drain"), "Strike an adjacent foe and restore a little Health. The drain is too small to keep you standing alone.", effects, 0, Dmg("blood_drain", 0, 4, 6, StatKind.Power), Heal("blood_drain", 1, 2, 3, StatKind.None)).WithCooldown(2),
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
                Equipment("knight_lance", "Knight Lance", "weapon", "+1 Power, +1 Toughness. Attack range 2.", 1, 1, 0, 0, 0, 0, 0, 2),
                Equipment("hunting_spear", "Hunting Spear", "weapon", "+1 Speed. Attack range 2.", 0, 0, 1, 0, 0, 0, 0, 2),
                Equipment("ritual_dagger", "Ritual Dagger", "weapon", "+1 Power, +8% crit chance. Attack range 1.", 1, 0, 0, 0, 0, 0, 8, 1),
                Equipment("crystal_wand", "Crystal Wand", "weapon", "+3 Power. Attack range 3.", 3, 0, 0, 0, 0, 0, 0, 3),
                Equipment("iron_flail", "Iron Flail", "weapon", "+1 Power, +2 damage. Attack range 1.", 1, 0, 0, 0, 0, 2, 0, 1),
                Equipment("pilgrim_mace", "Pilgrim Mace", "weapon", "+1 Power, +1 Toughness. Attack range 1.", 1, 1, 0, 0, 0, 0, 0, 1),
                Equipment("throwing_hatchet", "Throwing Hatchet", "weapon", "+1 Speed, +1 damage. Attack range 3.", 0, 0, 1, 0, 0, 1, 0, 3),
                Equipment("oak_staff", "Oak Staff", "weapon", "+1 Power, +1 Toughness. Attack range 2.", 1, 1, 0, 0, 0, 0, 0, 2),
                Equipment("scale_mail", "Scale Mail", "armor", "+2 armor, +1 Toughness.", 0, 1, 0, 2, 0, 0, 0, 1),
                Equipment("padded_jack", "Padded Jack", "armor", "+1 armor, +2 max Health.", 0, 0, 0, 1, 2, 0, 0, 1),
                Equipment("hooded_cloak", "Hooded Cloak", "armor", "+1 Speed, +4% crit chance.", 0, 0, 1, 0, 0, 0, 4, 1),
                Equipment("plate_harness", "Plate Harness", "armor", "+3 armor, -1 Speed.", 0, 0, -1, 3, 0, 0, 0, 1),
                Equipment("pilgrim_vestments", "Pilgrim Vestments", "armor", "+1 Power, +1 Toughness.", 1, 1, 0, 0, 0, 0, 0, 1),
                Equipment("warden_torc", "Warden Torc", "accessory", "+1 Toughness, +2 max Health.", 0, 1, 0, 0, 2, 0, 0, 1),
                Equipment("assassin_signet", "Assassin Signet", "accessory", "+8% crit chance.", 0, 0, 0, 0, 0, 0, 8, 1),
                Equipment("sage_circlet", "Sage Circlet", "accessory", "+2 Power.", 2, 0, 0, 0, 0, 0, 0, 1),
                Equipment("wellspring_charm", "Wellspring Charm", "accessory", "+6 maximum Mana.", 0, 0, 0, 0, 0, 0, 0, 1, 6),
                Equipment("traveler_boots", "Traveler Boots", "accessory", "+2 Speed.", 0, 0, 2, 0, 0, 0, 0, 1),
                Equipment("holy_symbol", "Holy Symbol", "accessory", "+1 Power, +1 Toughness.", 1, 1, 0, 0, 0, 0, 0, 1),
                Consumable("health_potion", "Health Potion", "Drink to restore health. Spends 1 Action Point in Combat.", effects),
                ConsumableMana("mana_potion", "Mana Potion", "Drink to restore Mana. Spends 1 Action Point in Combat.", 8, effects),
                ConsumableHeal("greater_health_potion", "Greater Health Potion", "Drink to restore a large amount of Health. Spends 1 Action Point in Combat.", 12, effects),
                ConsumableHeal("bandage", "Bandage", "Bind wounds to restore a little Health. Spends 1 Action Point in Combat.", 4, effects),
                ConsumableCondition("guard_tonic", "Guard Tonic", "Drink to gain Defending until your next turn. Spends 1 Action Point in Combat.", conditions, "guard", 1, 0, effects),
                ConsumableCondition("barrier_draught", "Barrier Draught", "Drink to gain a Shield that absorbs 8 damage. Spends 1 Action Point in Combat.", conditions, "shield", 2, 8, effects),
                ConsumableAp("stamina_tonic", "Stamina Tonic", "Drink to restore 2 Action Points. Spends 1 Action Point in Combat.", 2, effects),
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
            items.Add(AbilityOrb("orb_shield_wall", "Shield Wall Orb", "Grants Shield Wall, a defensive brace.", abilities["s3_shield_wall"]));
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
            items.Add(AbilityOrb("orb_throwing_knives", "Throwing Knives Orb", "Grants Throwing Knives, a ranged thrown attack.", abilities["knives"]));
            items.Add(AbilityOrb("orb_hamstring", "Hamstring Orb", "Grants Hamstring, a melee cut that roots the target.", abilities["s2_hamstring"]));
            items.Add(AbilityOrb("orb_hide", "Hide Orb", "Grants Hide, hiding from enemies until you attack.", abilities["hide"]));
            items.Add(AbilityOrb("orb_smoke_bomb", "Smoke Bomb Orb", "Grants Smoke Bomb, a defensive vanish.", abilities["smoke_bomb"]));
            items.Add(AbilityOrb("orb_firebolt", "Firebolt Orb", "Grants Firebolt, a single-target fire Ability.", abilities["firebolt"]));
            items.Add(AbilityOrb("orb_frost_snare", "Frost Snare Orb", "Grants Frost Snare, rooting a distant enemy.", abilities["chill"]));
            items.Add(AbilityOrb("orb_blink", "Blink Orb", "Grants Blink, a teleport to reposition.", abilities["blink"]));
            items.Add(AbilityOrb("orb_ice_block", "Ice Block Orb", "Grants Ice Block, a defensive freeze.", abilities["ice_block"]));
            items.Add(AbilityOrb("orb_challenge", "Challenge Orb", "Grants Challenge, forcing nearby enemies to attack you.", abilities["s2_challenge"]));
            items.Add(AbilityOrb("orb_ward", "Ward Orb", "Grants Ward, protecting an ally with Defending.", abilities["s2_ward"]));
            items.Add(AbilityOrb("orb_hex_bolt", "Hex Bolt Orb", "Grants Hex Bolt, a ranged curse.", abilities["s2_hexbolt"]));
            items.Add(AbilityOrb("orb_cinder_burst", "Cinder Burst Orb", "Grants Cinder Burst, a short-range fire blast.", abilities["s2_cinder"]));
            items.Add(AbilityOrb("orb_hold_the_line", "Hold the Line Orb", "Grants Hold the Line, a frontline Guard for nearby allies.", abilities["hold_the_line"]));
            items.Add(AbilityOrb("orb_rally", "Rally Orb", "Grants Rally, restoring Action Points to keep the front moving.", abilities["rally"]));
            items.Add(AbilityOrb("orb_smite", "Smite Orb", "Grants Smite, a holy ranged strike.", abilities["smite"]));
            items.Add(AbilityOrb("orb_lay_on_hands", "Lay on Hands Orb", "Grants Lay on Hands, a close, powerful heal.", abilities["lay_on_hands"]));
            items.Add(AbilityOrb("orb_poison_blade", "Poison Blade Orb", "Grants Poison Blade, a bleeding melee cut.", abilities["poison_blade"]));
            items.Add(AbilityOrb("orb_fan_of_knives", "Fan of Knives Orb", "Grants Fan of Knives, an area knife attack.", abilities["fan_of_knives"]));
            items.Add(AbilityOrb("orb_arcane_barrier", "Arcane Barrier Orb", "Grants Arcane Barrier, a defensive shield.", abilities["arcane_barrier"]));
            items.Add(AbilityOrb("orb_lightning_bolt", "Lightning Bolt Orb", "Grants Lightning Bolt, a long-range strike.", abilities["lightning_bolt"]));
            items.Add(AbilityOrb("orb_evade", "Evade Orb", "Grants Evade, a defensive slip that raises armor.", abilities["evade"]));
            items.Add(AbilityOrb("orb_blood_drain", "Blood Drain Orb", "Grants Blood Drain, a melee strike that restores a little Health.", abilities["blood_drain"]));
        }

        private static void AddSupportOrbs(
            List<IItemTemplate> items,
            List<IEffectTemplate> effects,
            Dictionary<string, IConditionTemplate> conditions)
        {
            items.Add(SupportOrb("support_increased_area", "Increased Area", "Expands the affected area by 1.", true, false, false, false, false, false, 0, 0, 1, 0, 0, 1f, null, null));
            items.Add(SupportOrb("support_increased_damage", "Increased Damage", "Increases damage dealt by 30%.", false, true, false, false, false, false, 0, 0, 0, 0, 0, 1.3f, null, null));
            items.Add(SupportOrb("support_multicast", "Multicast", "Repeats once at 70% effectiveness.", false, false, false, false, true, true, 0, 0, 0, 1, 0, 0.7f, null, null));
            items.Add(SupportOrb("support_burning", "Burning", "Hits apply Burn for 2 turns.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1f, null, ConditionEffect(effects, conditions, "support_burning:orb", "burn", 2)));
            items.Add(SupportOrb("support_extended_range", "Extended Range", "Increases targeting range by 2.", false, false, false, true, false, false, 0, 2, 0, 0, 0, 1f, null, null));
            items.Add(SupportOrb("support_reduced_cost", "Reduced Cost", "Reduces AP cost by 1, to a minimum of 1.", false, false, false, false, false, false, -1, 0, 0, 0, 0, 1f, null, null));
            items.Add(SupportOrb("support_efficient_casting", "Efficient Casting", "Reduces Mana cost by 2.", false, false, false, false, false, false, 0, 0, 0, 0, 0, 1f, null, null, T("mana"), -2));
            items.Add(SupportOrb("support_hemorrhage", "Hemorrhage", "Hits apply Bleed for 3 turns.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1f, null, ConditionEffect(effects, conditions, "support_hemorrhage:orb", "bleed", 3)));
            items.Add(SupportOrb("support_enfeebling", "Enfeebling", "Hits apply Weakened for 2 turns.", false, false, false, false, false, true, 0, 0, 0, 0, 0, 1f, T("attack", "ability"), ConditionEffect(effects, conditions, "support_enfeebling:orb", "weaken", 2)));
            items.Add(SupportOrb("support_lingering_magic", "Lingering", "Conditions last 1 turn longer.", false, false, false, false, false, false, 0, 0, 0, 0, 1, 1f, T("control", "buff", "defensive"), null));
            items.Add(SupportOrb("support_attack_open_vein", "Open Vein", "Hits apply Bleed for 3 turns.", false, true, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("attack"), ConditionEffect(effects, conditions, "support_attack_open_vein:orb", "bleed", 3, 0)));
            items.Add(SupportOrb("support_attack_measured_blow", "Measured Blow", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("attack"), null));
            items.Add(SupportOrb("support_defend_hold_fast", "Hold Fast", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("defend"), null));
            items.Add(SupportOrb("support_defend_iron_resolve", "Iron Resolve", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("defend"), null));
            items.Add(SupportOrb("support_fireball_meteor_heart", "Wider Burst", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("s3_fireball"), null));
            items.Add(SupportOrb("support_fireball_wildfire", "Wildfire", "Hits apply Burn for 2 turns.", false, true, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("s3_fireball"), ConditionEffect(effects, conditions, "support_fireball_wildfire:orb", "burn", 2, 0)));
            items.Add(SupportOrb("support_heavy_strike_skullsplitter", "Stunning Blow", "Hits Stun the target for 1 turn.", false, false, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("s3_heavy_strike"), ConditionEffect(effects, conditions, "support_heavy_strike_skullsplitter:orb", "stun", 1, 0)));
            items.Add(SupportOrb("support_heavy_strike_headsman", "Headsman", "Deals 25% more damage.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1.25f, T("s3_heavy_strike"), null));
            items.Add(SupportOrb("support_healing_light_merciful_ward", "Added Shield", "Also grants a 4-point Shield.", false, false, true, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("s3_healing_light"), ConditionEffect(effects, conditions, "support_healing_light_merciful_ward:orb", "shield", 2, 4)));
            items.Add(SupportOrb("support_healing_light_distant_mercy", "Distant Heal", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("s3_healing_light"), null));
            items.Add(SupportOrb("support_frost_nova_permafrost", "Permafrost", "Root lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("s3_frost_nova"), null));
            items.Add(SupportOrb("support_frost_nova_shattering_cold", "Shattering Cold", "Deals 25% more damage.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1.25f, T("s3_frost_nova"), null));
            items.Add(SupportOrb("support_shield_wall_unyielding", "Unyielding", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("s3_shield_wall"), null));
            items.Add(SupportOrb("support_shield_wall_tower_shield", "Cheaper Brace", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("s3_shield_wall"), null));
            items.Add(SupportOrb("support_shadowstep_umbral_reach", "Far Shadow", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("s3_shadowstep"), null));
            items.Add(SupportOrb("support_shadowstep_flicker", "Flicker", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("s3_shadowstep"), null));
            items.Add(SupportOrb("support_taunt_bellowing_challenge", "Wider Shout", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("taunt"), null));
            items.Add(SupportOrb("support_taunt_goading", "Goading", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("taunt"), null));
            items.Add(SupportOrb("support_blessing_consecrated_ground", "Wider Ground", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("blessing"), null));
            items.Add(SupportOrb("support_blessing_lasting_blessing", "Lasting Boon", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("blessing"), null));
            items.Add(SupportOrb("support_backstab_exposed_vein", "Exposed Vein", "Hits apply Bleed for 3 turns.", false, true, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("stab"), ConditionEffect(effects, conditions, "support_backstab_exposed_vein:orb", "bleed", 3, 0)));
            items.Add(SupportOrb("support_backstab_assassinate", "Precise Finish", "Deals 25% more damage.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1.25f, T("stab"), null));
            items.Add(SupportOrb("support_kidney_shot_crippling_blow", "Crippling Blow", "Also Roots the target for 1 turn.", false, false, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("kidney_shot"), ConditionEffect(effects, conditions, "support_kidney_shot_crippling_blow:orb", "root", 1, 0)));
            items.Add(SupportOrb("support_kidney_shot_dirty_fighting", "Dirty Fighting", "Hits apply Weakened for 2 turns.", false, false, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("kidney_shot"), ConditionEffect(effects, conditions, "support_kidney_shot_dirty_fighting:orb", "weaken", 2, 0)));
            items.Add(SupportOrb("support_cleave_whirlwind", "Whirlwind", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("cleave"), null));
            items.Add(SupportOrb("support_cleave_blood_sweep", "Blood Sweep", "Hits apply Bleed for 3 turns.", false, true, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("cleave"), ConditionEffect(effects, conditions, "support_cleave_blood_sweep:orb", "bleed", 3, 0)));
            items.Add(SupportOrb("support_shield_bash_concussive", "Concussive", "Stun lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("shield_bash"), null));
            items.Add(SupportOrb("support_shield_bash_shield_charge", "Closing Strike", "Gains 1 targeting range.", false, false, false, true, false, true, 0, 1, 0, 0, 0, 1.0f, T("shield_bash"), null));
            items.Add(SupportOrb("support_charge_thunderous_rush", "Thunderous Rush", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("charge"), null));
            items.Add(SupportOrb("support_charge_relentless", "Relentless", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("charge"), null));
            items.Add(SupportOrb("support_prayer_circle_of_mercy", "Circle of Mercy", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("prayer_of_healing"), null));
            items.Add(SupportOrb("support_prayer_shared_hymn", "Shared Repeat", "Repeats once at 70% effectiveness.", false, false, true, false, true, true, 0, 0, 0, 1, 0, 0.7f, T("prayer_of_healing"), null));
            items.Add(SupportOrb("support_mass_ward_sanctified_circle", "Wider Circle", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("mass_ward"), null));
            items.Add(SupportOrb("support_mass_ward_enduring_ward", "Enduring Guard", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("mass_ward"), null));
            items.Add(SupportOrb("support_sanctuary_greater_sanctuary", "Greater Guard", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("sanctuary"), null));
            items.Add(SupportOrb("support_sanctuary_distant_sanctuary", "Distant Guard", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("sanctuary"), null));
            items.Add(SupportOrb("support_knives_pinning_knife", "Pinning Shot", "Roots the target for 1 turn.", false, false, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("knives"), ConditionEffect(effects, conditions, "support_knives_pinning_knife:orb", "root", 1, 0)));
            items.Add(SupportOrb("support_knives_long_toss", "Long Shot", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("knives"), null));
            items.Add(SupportOrb("support_hamstring_tendon_rip", "Tendon Rip", "Hits apply Weakened for 2 turns.", false, false, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("s2_hamstring"), ConditionEffect(effects, conditions, "support_hamstring_tendon_rip:orb", "weaken", 2, 0)));
            items.Add(SupportOrb("support_hamstring_deep_cut", "Deep Cut", "Hits apply Bleed for 3 turns.", false, true, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("s2_hamstring"), ConditionEffect(effects, conditions, "support_hamstring_deep_cut:orb", "bleed", 3, 0)));
            items.Add(SupportOrb("support_hide_deeper_shadow", "Deeper Concealment", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("hide"), null));
            items.Add(SupportOrb("support_hide_vanish", "Quick Conceal", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("hide"), null));
            items.Add(SupportOrb("support_smoke_bomb_thick_smoke", "Thick Cover", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("smoke_bomb"), null));
            items.Add(SupportOrb("support_smoke_bomb_quick_toss", "Quick Use", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("smoke_bomb"), null));
            items.Add(SupportOrb("support_firebolt_seeking_flame", "Seeking Shot", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("firebolt"), null));
            items.Add(SupportOrb("support_firebolt_twin_bolt", "Twin Strike", "Repeats once at 70% effectiveness.", false, true, false, false, true, true, 0, 0, 0, 1, 0, 0.7f, T("firebolt"), null));
            items.Add(SupportOrb("support_frost_snare_deep_freeze", "Lasting Root", "Root lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("chill"), null));
            items.Add(SupportOrb("support_frost_snare_frostbite", "Harder Chill", "Deals 25% more damage.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1.25f, T("chill"), null));
            items.Add(SupportOrb("support_blink_far_step", "Far Step", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("blink"), null));
            items.Add(SupportOrb("support_blink_afterimage", "Afterimage", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("blink"), null));
            items.Add(SupportOrb("support_ice_block_glacial_tomb", "Lasting Freeze", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("ice_block"), null));
            items.Add(SupportOrb("support_ice_block_rapid_freeze", "Quick Freeze", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("ice_block"), null));
            items.Add(SupportOrb("support_challenge_rallying_cry", "Wider Call", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("s2_challenge"), null));
            items.Add(SupportOrb("support_challenge_provocation", "Provocation", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("s2_challenge"), null));
            items.Add(SupportOrb("support_ward_greater_ward", "Greater Protection", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("s2_ward"), null));
            items.Add(SupportOrb("support_ward_distant_ward", "Distant Protection", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("s2_ward"), null));
            items.Add(SupportOrb("support_hex_bolt_withering_hex", "Withering Hit", "Hits apply Weakened for 2 turns.", false, false, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("s2_hexbolt"), ConditionEffect(effects, conditions, "support_hex_bolt_withering_hex:orb", "weaken", 2, 0)));
            items.Add(SupportOrb("support_hex_bolt_long_hex", "Far Curse", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("s2_hexbolt"), null));
            items.Add(SupportOrb("support_cinder_spreading_cinders", "Spreading Burst", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("s2_cinder"), null));
            items.Add(SupportOrb("support_cinder_searing_burst", "Searing Burst", "Hits apply Burn for 2 turns.", false, true, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("s2_cinder"), ConditionEffect(effects, conditions, "support_cinder_searing_burst:orb", "burn", 2, 0)));
            items.Add(SupportOrb("support_hold_the_line_shield_brothers", "Shared Guard", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("hold_the_line"), null));
            items.Add(SupportOrb("support_hold_the_line_stand_firm", "Stand Firm", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("hold_the_line"), null));
            items.Add(SupportOrb("support_rally_second_wind", "Echo Repeat", "Repeats once at 70% effectiveness.", false, false, false, false, true, true, 0, 0, 0, 1, 0, 0.7f, T("rally"), null));
            items.Add(SupportOrb("support_rally_quick_rally", "Quick Restore", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("rally"), null));
            items.Add(SupportOrb("support_smite_righteous_reach", "Holy Reach", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("smite"), null));
            items.Add(SupportOrb("support_smite_judgment", "Judgment", "Deals 25% more damage.", false, true, false, false, false, true, 0, 0, 0, 0, 0, 1.25f, T("smite"), null));
            items.Add(SupportOrb("support_lay_on_hands_overflowing_grace", "Overflowing Grace", "Repeats once at 70% effectiveness.", false, false, true, false, true, true, 0, 0, 0, 1, 0, 0.7f, T("lay_on_hands"), null));
            items.Add(SupportOrb("support_lay_on_hands_prepared_hands", "Prepared Cast", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("lay_on_hands"), null));
            items.Add(SupportOrb("support_poison_blade_virulent_cut", "Virulent Cut", "Bleed lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("poison_blade"), null));
            items.Add(SupportOrb("support_poison_blade_twin_fang", "Second Cut", "Repeats once at 70% effectiveness.", false, true, false, false, true, true, 0, 0, 0, 1, 0, 0.7f, T("poison_blade"), null));
            items.Add(SupportOrb("support_fan_of_knives_wide_fan", "Wider Sweep", "Covers 1 extra Cell of area.", true, false, false, false, false, true, 0, 0, 1, 0, 0, 1.0f, T("fan_of_knives"), null));
            items.Add(SupportOrb("support_fan_of_knives_barbed_knives", "Barbed Hits", "Hits apply Bleed for 3 turns.", false, true, false, false, true, true, 0, 0, 0, 0, 0, 1.0f, T("fan_of_knives"), ConditionEffect(effects, conditions, "support_fan_of_knives_barbed_knives:orb", "bleed", 3, 0)));
            items.Add(SupportOrb("support_arcane_barrier_layered_barrier", "Layered Guard", "Lasts 1 turn longer.", false, false, false, false, true, true, 0, 0, 0, 0, 1, 1.0f, T("arcane_barrier"), null));
            items.Add(SupportOrb("support_arcane_barrier_hasty_barrier", "Hasty Guard", "Costs 1 less Action Point, to a minimum of 1.", false, false, false, false, false, true, -1, 0, 0, 0, 0, 1.0f, T("arcane_barrier"), null));
            items.Add(SupportOrb("support_lightning_bolt_chain_spark", "Echo Strike", "Repeats once at 70% effectiveness.", false, true, false, false, true, true, 0, 0, 0, 1, 0, 0.7f, T("lightning_bolt"), null));
            items.Add(SupportOrb("support_lightning_bolt_far_strike", "Far Strike", "Gains 2 targeting range.", false, false, false, true, false, true, 0, 2, 0, 0, 0, 1.0f, T("lightning_bolt"), null));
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
            items.Add(PassiveOrb("passive_bloodlust", "Bloodlust", "Killing an enemy restores 2 Action Points.", conditions["bloodlust"]));
            items.Add(PassiveOrb("passive_regeneration", "Regeneration", "Heal 2 at the start of your turn.", conditions["regen"]));
            items.Add(PassiveOrb("passive_thick_hide", "Thick Hide", "Increases maximum Health by 6.", conditions["passive_thick_hide"]));
            items.Add(PassiveOrb("passive_deadeye", "Deadeye", "Increases critical hit chance by 8%.", conditions["passive_deadeye"]));
            items.Add(PassiveOrb("passive_guardian", "Guardian", "Takes 20% less damage while above 50% Health.", conditions["passive_guardian"]));
            items.Add(PassiveOrb("passive_second_wind", "Second Wind", "Restores 4 Health after an Encounter.", conditions["passive_second_wind"]));
            items.Add(PassiveOrb("passive_wellspring", "Wellspring", "Increases maximum Mana by 6.", conditions["passive_wellspring"]));
        }

        private static CatalogItemTemplate Equipment(string id, string name, string slot, string description, int power, int toughness, int speed, int armor, int maxHealth, int damage, int critChance, int range, int maxMana = 0)
        {
            return EquipmentPerk(id, name, slot, description, power, toughness, speed, armor, maxHealth, damage, critChance, range, EquipmentPerkKind.None, 0, 0, 1f, string.Empty, null, 0, 0, 0, 0, 0, 1f, null, maxMana);
        }

        private static CatalogItemTemplate EquipmentPerk(string id, string name, string slot, string description, int power, int toughness, int speed, int armor, int maxHealth, int damage, int critChance, int range, EquipmentPerkKind perkKind, int perkAmount, int perkActionPoints, float perkMultiplier, string perkName, string[] perkRequires, int perkAbilityActionPoints, int perkRange, int perkAreaRadius, int perkProjectiles, int perkDuration, float perkDamageMultiplier, IEffectTemplate perkEffect, int maxMana = 0)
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
                perkEffect == null ? null : new IEffectTemplate[] { perkEffect },
                maxMana: maxMana);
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
            return ConsumableHeal(id, name, description, 6, effects);
        }

        private static CatalogItemTemplate ConsumableHeal(string id, string name, string description, int amount, List<IEffectTemplate> effects)
        {
            IEffectTemplate heal = CatalogEffectTemplate.Heal(id + ":heal", amount, amount, StatKind.None);
            effects.Add(heal);
            return ConsumableWithEffects(id, name, description, new IEffectTemplate[] { heal });
        }

        private static CatalogItemTemplate ConsumableMana(string id, string name, string description, int amount, List<IEffectTemplate> effects)
        {
            IEffectTemplate restoreMana = CatalogEffectTemplate.RestoreMana(id + ":mana", amount, amount);
            effects.Add(restoreMana);
            return ConsumableWithEffects(id, name, description, new IEffectTemplate[] { restoreMana });
        }

        private static CatalogItemTemplate ConsumableCondition(
            string id,
            string name,
            string description,
            Dictionary<string, IConditionTemplate> conditions,
            string conditionId,
            int duration,
            int amount,
            List<IEffectTemplate> effects)
        {
            IEffectTemplate condition = CatalogEffectTemplate.ApplyCondition(id + ":condition", conditions[conditionId], duration, amount);
            effects.Add(condition);
            return ConsumableWithEffects(id, name, description, new IEffectTemplate[] { condition });
        }

        private static CatalogItemTemplate ConsumableAp(string id, string name, string description, int amount, List<IEffectTemplate> effects)
        {
            IEffectTemplate gainAp = CatalogEffectTemplate.GainAp(id + ":ap", amount);
            effects.Add(gainAp);
            return ConsumableWithEffects(id, name, description, new IEffectTemplate[] { gainAp });
        }

        private static CatalogItemTemplate ConsumableWithEffects(string id, string name, string description, IEffectTemplate[] useEffects)
        {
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
                useEffects: useEffects,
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
                PartyOrbLoadout.MaxSupportOrbsPerAbility);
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
            IEffectTemplate addedEffect,
            string[] requiresAllTags = null,
            int manaCost = 0)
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
                requiresAllTags,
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
                damageMultiplier,
                supportManaCost: manaCost);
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
                PartyMember("rowan", "Rowan", "Warrior", "Tank / Frontline", Hex("3D6FBF"), 6, 7, 3, 2, 4, 3, 1, 12, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("sera", "Sera", "Cleric", "Healer / Support", Hex("E0B84A"), 6, 6, 3, 1, 4, 3, 1, 24, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("nyx", "Nyx", "Rogue", "Damage / Control", Hex("3FA36A"), 6, 4, 6, 0, 5, 6, 1, 12, null, null, null, Array.Empty<IAbilityLoadout>()),
                PartyMember("alden", "Alden", "Mage", "Ranged / Control", Hex("8B5AD6"), 7, 4, 4, 0, 4, 4, 1, 24, null, null, null, Array.Empty<IAbilityLoadout>()),
                Enemy("bruiser", "Ogre Bruiser", "Ogre Bruiser", "bruiser", Hex("8E2B2B"), 1.2f, 30, 8, 2, 3, 2, 6, 5, 1, abilities, Array.Empty<string>()),
                Enemy("skirmisher", "Goblin Skirmisher", "Goblin Skirmisher", "skirmisher", Hex("D9863A"), 0.82f, 14, 8, 0, 5, 6, 6, 2, 6, abilities, Array.Empty<string>()),
                Enemy("caster", "Goblin Hexer", "Goblin Caster", "caster", Hex("A15CC2"), 0.85f, 16, 20, 0, 3, 4, 5, 2, 3, abilities, new[] { "s2_hexbolt", "s2_cinder" }),
                Enemy("skirmish_bruiser", "Ogre Bruiser", "Ogre Bruiser", "bruiser", Hex("8E2B2B"), 1.2f, 48, 8, 2, 3, 2, 7, 5, 1, abilities, Array.Empty<string>(), "bruiser"),
                Enemy("skirmish_skirmisher", "Goblin Skirmisher", "Goblin Skirmisher", "skirmisher", Hex("D9863A"), 0.82f, 24, 8, 0, 5, 6, 7, 2, 6, abilities, Array.Empty<string>(), "skirmisher"),
                Enemy("skirmish_hexer", "Goblin Hexer", "Goblin Caster", "caster", Hex("A15CC2"), 0.85f, 22, 20, 0, 3, 4, 6, 2, 3, abilities, new[] { "s2_hexbolt", "s2_cinder" }, "caster"),
                Enemy("ogre_captain", "Ogre Captain", "Ogre Captain", "bruiser", Hex("6B1F1F"), 1.35f, 38, 8, 3, 3, 3, 7, 6, 1, abilities, new[] { "s3_heavy_strike" }),
                Enemy("goblin_cutthroat", "Goblin Cutthroat", "Goblin Cutthroat", "skirmisher", Hex("C46A2A"), 0.8f, 12, 8, 0, 6, 7, 6, 2, 7, abilities, new[] { "s2_hamstring" }),
                Enemy("goblin_shaman", "Goblin Shaman", "Goblin Shaman", "caster", Hex("7A4AA8"), 0.88f, 18, 20, 0, 3, 4, 6, 2, 3, abilities, new[] { "s2_hexbolt", "chill" }),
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
            int maxMana,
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
                maxMana,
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
            int maxMana,
            int armor,
            int moveRange,
            int initiative,
            int power,
            int toughness,
            int speed,
            Dictionary<string, IAbilityTemplate> abilities,
            string[] abilityIds,
            string portraitKey = null)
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
                maxMana,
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
                loadouts,
                portraitKey);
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
