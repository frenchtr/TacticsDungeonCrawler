using System;
using System.Collections.Generic;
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
    internal static class CatalogConversions
    {
        public static Dictionary<string, IActorTemplate> IndexActors(IReadOnlyList<IActorTemplate> templates)
        {
            var index = new Dictionary<string, IActorTemplate>();
            for (int i = 0; i < templates.Count; i++)
            {
                IActorTemplate template = templates[i];
                if (template == null || string.IsNullOrEmpty(template.Id))
                {
                    continue;
                }

                index[template.Id] = template;
            }

            return index;
        }

        public static Dictionary<string, TTemplate> Index<TTemplate>(IReadOnlyList<TTemplate> templates, Func<TTemplate, string> idSelector)
        {
            var index = new Dictionary<string, TTemplate>();
            for (int i = 0; i < templates.Count; i++)
            {
                TTemplate template = templates[i];
                if (template == null)
                {
                    continue;
                }

                string id = idSelector(template);
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                index[id] = template;
            }

            return index;
        }

        public static EncounterDef ToEncounterDef(EncounterDefinition definition)
        {
            return new EncounterDef
            {
                name = definition.Name,
                type = definition.Type,
                radius = definition.Radius,
                blocks = definition.Blocks,
                statuses = definition.Statuses,
                supports = definition.Supports,
                passives = definition.Passives,
                equipment = definition.Equipment,
                telegraphs = definition.Telegraphs,
                orbs = definition.Orbs,
                builds = definition.Builds,
                rocks = CopyRocks(definition.Rocks),
                heroes = CopySpawns(definition.Heroes),
                enemies = CopySpawns(definition.Enemies)
            };
        }

        public static StatusDef ToStatusDef(StatusDefinition definition)
        {
            return new StatusDef
            {
                id = definition.Id,
                name = definition.Name,
                dot = definition.TickDamage,
                armor = definition.ArmorBonus,
                stacks = definition.CanStack,
                mult = definition.DamageMultiplier,
                color = definition.Color,
                preventsActions = definition.PreventsActions,
                preventsMovement = definition.PreventsMovement,
                forcesTarget = definition.ForcesTarget,
                absorbsDamage = definition.AbsorbsDamage,
                grantsStealth = definition.GrantsStealth,
                modifiesOutgoingDamage = definition.ModifiesOutgoingDamage,
                appliesDefensiveArmorBonus = definition.AppliesDefensiveArmorBonus
            };
        }

        public static AbilityDef ToAbilityDef(AbilityDefinition definition)
        {
            var effects = new List<EffectDef>();
            for (int i = 0; i < definition.Effects.Count; i++)
            {
                effects.Add(definition.Effects[i].ToDef());
            }

            return new AbilityDef
            {
                id = definition.Id,
                name = definition.Name,
                icon = definition.Icon,
                desc = definition.Description,
                ap = definition.ActionPoints,
                range = definition.Range,
                aoe = definition.AreaRadius,
                cooldown = definition.Cooldown,
                target = definition.Target,
                affects = definition.Affects,
                areaShape = definition.AreaShape,
                telegraph = definition.IsTelegraphed,
                tags = CopyStrings(definition.Tags),
                effects = effects,
                projectiles = definition.Projectiles,
                casts = definition.Casts,
                durationBonus = definition.DurationBonus,
                damageMult = definition.DamageMultiplier
            };
        }

        public static ItemDef ToItemDef(ItemDefinition definition)
        {
            ModDef perk = null;
            if (!string.IsNullOrEmpty(definition.PerkName) || definition.PerkEffect != null || definition.PerkDuration != 0 || definition.PerkAbilityActionPoints != 0 || definition.PerkRange != 0 || definition.PerkAreaRadius != 0 || definition.PerkProjectiles != 0 || definition.PerkDamageMultiplier != 1f)
            {
                perk = new ModDef
                {
                    name = definition.PerkName,
                    desc = definition.PerkDescription,
                    requires = CopyStrings(definition.PerkRequires),
                    ap = definition.PerkAbilityActionPoints,
                    range = definition.PerkRange,
                    aoe = definition.PerkAreaRadius,
                    projectiles = definition.PerkProjectiles,
                    duration = definition.PerkDuration,
                    damageMult = definition.PerkDamageMultiplier,
                    addEffect = definition.PerkEffect == null ? null : definition.PerkEffect.ToDef()
                };
            }

            return new ItemDef
            {
                id = definition.Id,
                name = definition.Name,
                slot = definition.Slot,
                desc = definition.Description,
                str = definition.Str,
                dex = definition.Dex,
                intl = definition.Int,
                con = definition.Con,
                wis = definition.Wis,
                armor = definition.Armor,
                maxHp = definition.MaxHp,
                damage = definition.Damage,
                critChance = definition.CritChance,
                range = definition.Range,
                usable = definition.IsUsable,
                perkKind = definition.PerkKind,
                perkAmount = definition.PerkAmount,
                perkAp = definition.PerkActionPoints,
                perkMult = definition.PerkMultiplier,
                perk = perk
            };
        }

        public static PassiveDef ToPassiveDef(PassiveDefinition definition)
        {
            return new PassiveDef
            {
                id = definition.Id,
                name = definition.Name,
                desc = definition.Description,
                trigger = definition.Trigger,
                effect = definition.Effect,
                amount = definition.Amount,
                multiplier = definition.Multiplier,
                healthThreshold = definition.HealthThreshold,
                onKillAP = definition.OnKillActionPoints,
                turnStartHeal = definition.TurnStartHeal,
                firstSpellDiscount = definition.FirstSpellDiscount,
                bonusVs = CopyStrings(definition.BonusVsStatusIds),
                bonusMult = definition.BonusMultiplier
            };
        }

        public static HeroDef ToHeroDef(ActorDefinition definition)
        {
            return new HeroDef
            {
                name = definition.DisplayName,
                cls = definition.ClassName,
                roles = definition.Roles,
                color = definition.Color,
                str = definition.Str,
                dex = definition.Dex,
                intl = definition.Int,
                con = definition.Con,
                wis = definition.Wis,
                armor = definition.Armor,
                moveRange = definition.MoveRange,
                initiative = definition.Initiative,
                attackRange = definition.AttackRange,
                equipment = CopyStrings(definition.EquipmentIds),
                passives = CopyStrings(definition.PassiveIds),
                startingAbilityOrbs = CopyStrings(definition.StartingAbilityOrbIds),
                abilities = CopyLoadouts(definition.Abilities)
            };
        }

        public static EnemyDef ToEnemyDef(ActorDefinition definition)
        {
            var abilities = new string[definition.Abilities.Length];
            for (int i = 0; i < definition.Abilities.Length; i++)
            {
                abilities[i] = definition.Abilities[i] == null ? string.Empty : definition.Abilities[i].AbilityId;
            }

            return new EnemyDef
            {
                name = definition.ClassName,
                shortName = definition.DisplayName,
                ai = definition.Ai,
                color = definition.Color,
                scale = definition.BodyScale,
                hp = definition.BaseHp,
                armor = definition.Armor,
                moveRange = definition.MoveRange,
                initiative = definition.Initiative,
                attackRange = definition.AttackRange,
                str = definition.Str,
                dex = definition.Dex,
                intl = definition.Int,
                con = definition.Con,
                wis = definition.Wis,
                abilities = abilities
            };
        }

        public static Dictionary<string, EncounterDef> ToEncounterDefs(IReadOnlyList<IEncounterTemplate> templates)
        {
            var index = new Dictionary<string, EncounterDef>();
            for (int i = 0; i < templates.Count; i++)
            {
                IEncounterTemplate template = templates[i];
                if (template == null)
                {
                    continue;
                }

                index[template.Id] = ToEncounterDef(template.Definition);
            }

            return index;
        }

        public static Dictionary<string, StatusDef> ToStatusDefs(IReadOnlyList<IStatusTemplate> templates)
        {
            var index = new Dictionary<string, StatusDef>();
            for (int i = 0; i < templates.Count; i++)
            {
                IStatusTemplate template = templates[i];
                if (template == null)
                {
                    continue;
                }

                index[template.Id] = ToStatusDef(template.Definition);
            }

            return index;
        }

        public static Dictionary<string, AbilityDef> ToAbilityDefs(IReadOnlyList<IAbilityTemplate> templates)
        {
            var index = new Dictionary<string, AbilityDef>();
            for (int i = 0; i < templates.Count; i++)
            {
                IAbilityTemplate template = templates[i];
                if (template == null)
                {
                    continue;
                }

                index[template.Id] = ToAbilityDef(template.Definition);
            }

            return index;
        }

        public static Dictionary<string, ItemDef> ToItemDefs(IReadOnlyList<IItemTemplate> templates)
        {
            var index = new Dictionary<string, ItemDef>();
            for (int i = 0; i < templates.Count; i++)
            {
                IItemTemplate template = templates[i];
                if (template == null)
                {
                    continue;
                }

                ItemKind kind = template.Definition.Kind;
                if (kind != ItemKind.Equipment && kind != ItemKind.Consumable)
                {
                    continue;
                }

                index[template.Id] = ToItemDef(template.Definition);
            }

            return index;
        }

        public static Dictionary<string, PassiveDef> ToPassiveDefs(IReadOnlyList<IPassiveTemplate> templates)
        {
            var index = new Dictionary<string, PassiveDef>();
            for (int i = 0; i < templates.Count; i++)
            {
                IPassiveTemplate template = templates[i];
                if (template == null)
                {
                    continue;
                }

                index[template.Id] = ToPassiveDef(template.Definition);
            }

            return index;
        }

        public static void SplitActors(
            IReadOnlyList<IActorTemplate> templates,
            out Dictionary<string, HeroDef> heroes,
            out Dictionary<string, EnemyDef> enemies)
        {
            heroes = new Dictionary<string, HeroDef>();
            enemies = new Dictionary<string, EnemyDef>();
            for (int i = 0; i < templates.Count; i++)
            {
                IActorTemplate template = templates[i];
                if (template == null)
                {
                    continue;
                }

                if (template.Definition.IsHero)
                {
                    heroes[template.Id] = ToHeroDef(template.Definition);
                }
                else
                {
                    enemies[template.Id] = ToEnemyDef(template.Definition);
                }
            }
        }

        public static Dictionary<string, TValue> CopyDictionary<TValue>(IReadOnlyDictionary<string, TValue> source)
        {
            var copy = new Dictionary<string, TValue>();
            if (source == null)
            {
                return copy;
            }

            foreach (var pair in source)
            {
                copy[pair.Key] = pair.Value;
            }

            return copy;
        }

        private static HexCoord[] CopyRocks(HexCoord[] rocks)
        {
            if (rocks == null || rocks.Length == 0)
            {
                return Array.Empty<HexCoord>();
            }

            var copy = new HexCoord[rocks.Length];
            Array.Copy(rocks, copy, rocks.Length);
            return copy;
        }

        private static SpawnDef[] CopySpawns(EncounterSpawnDefinition[] spawns)
        {
            if (spawns == null || spawns.Length == 0)
            {
                return Array.Empty<SpawnDef>();
            }

            var copy = new SpawnDef[spawns.Length];
            for (int i = 0; i < spawns.Length; i++)
            {
                EncounterSpawnDefinition spawn = spawns[i];
                copy[i] = spawn == null
                    ? new SpawnDef()
                    : new SpawnDef { id = spawn.ActorId, x = spawn.X, z = spawn.Z };
            }

            return copy;
        }

        private static AbilityLoadout[] CopyLoadouts(AbilityLoadoutDefinition[] loadouts)
        {
            if (loadouts == null || loadouts.Length == 0)
            {
                return Array.Empty<AbilityLoadout>();
            }

            var copy = new AbilityLoadout[loadouts.Length];
            for (int i = 0; i < loadouts.Length; i++)
            {
                AbilityLoadoutDefinition loadout = loadouts[i];
                copy[i] = loadout == null
                    ? new AbilityLoadout()
                    : new AbilityLoadout { id = loadout.AbilityId, supports = CopyStrings(loadout.SupportIds) };
            }

            return copy;
        }

        private static string[] CopyStrings(string[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<string>();
            }

            var copy = new string[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }
    }
}
