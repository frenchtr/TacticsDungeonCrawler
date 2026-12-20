using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Actors
{
    /// <summary>
    /// Immutable actor blueprint for heroes and enemies.
    /// </summary>
    public sealed class ActorDefinition : IActorTemplate
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string ClassName { get; }
        public string Roles { get; }
        public string Ai { get; }
        public bool IsHero { get; }
        public ColorRgba Color { get; }
        public float BodyScale { get; }
        public int BaseHp { get; }
        public int Str { get; }
        public int Dex { get; }
        public int Int { get; }
        public int Con { get; }
        public int Wis { get; }
        public int Armor { get; }
        public int MoveRange { get; }
        public int Initiative { get; }
        public int AttackRange { get; }
        public string[] EquipmentIds { get; }
        public string[] PassiveIds { get; }
        public string[] StartingAbilityOrbIds { get; }
        public AbilityLoadoutDefinition[] Abilities { get; }

        public ActorDefinition Definition => this;

        public ActorDefinition(
            string id,
            string displayName,
            string className,
            string roles,
            string ai,
            bool isHero,
            ColorRgba color,
            float bodyScale,
            int baseHp,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int armor,
            int moveRange,
            int initiative,
            int attackRange,
            string[] equipmentIds,
            string[] passiveIds,
            string[] startingAbilityOrbIds,
            AbilityLoadoutDefinition[] abilities)
        {
            this.Id = id ?? string.Empty;
            this.DisplayName = displayName ?? string.Empty;
            this.ClassName = className ?? string.Empty;
            this.Roles = roles ?? string.Empty;
            this.Ai = ai ?? string.Empty;
            this.IsHero = isHero;
            this.Color = color;
            this.BodyScale = bodyScale;
            this.BaseHp = baseHp;
            this.Str = str;
            this.Dex = dex;
            this.Int = intel;
            this.Con = con;
            this.Wis = wis;
            this.Armor = armor;
            this.MoveRange = moveRange;
            this.Initiative = initiative;
            this.AttackRange = attackRange;
            this.EquipmentIds = TemplateLists.Copy(equipmentIds);
            this.PassiveIds = TemplateLists.Copy(passiveIds);
            this.StartingAbilityOrbIds = TemplateLists.Copy(startingAbilityOrbIds);
            this.Abilities = TemplateLists.Copy(abilities);
        }

        public static ActorDefinition FromHero(string id, HeroDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            return new ActorDefinition(
                id,
                source.name,
                source.cls,
                source.roles,
                string.Empty,
                true,
                source.color,
                1f,
                0,
                source.str,
                source.dex,
                source.intl,
                source.con,
                source.wis,
                source.armor,
                source.moveRange,
                source.initiative,
                source.attackRange,
                source.equipment,
                source.passives,
                source.startingAbilityOrbs,
                CopyLoadouts(source.abilities));
        }

        public static ActorDefinition FromEnemy(string id, EnemyDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            var abilities = new AbilityLoadoutDefinition[source.abilities == null ? 0 : source.abilities.Length];
            for (int i = 0; i < abilities.Length; i++)
            {
                abilities[i] = new AbilityLoadoutDefinition(source.abilities[i], Array.Empty<string>());
            }

            return new ActorDefinition(
                id,
                source.shortName,
                source.name,
                source.ai,
                source.ai,
                false,
                source.color,
                source.scale,
                source.hp,
                source.str,
                source.dex,
                source.intl,
                source.con,
                source.wis,
                source.armor,
                source.moveRange,
                source.initiative,
                source.attackRange,
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>(),
                abilities);
        }

        public Actor Create(ActorSpawn spawn)
        {
            return Actor.FromTemplate(this, spawn);
        }

        private static AbilityLoadoutDefinition[] CopyLoadouts(AbilityLoadout[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<AbilityLoadoutDefinition>();
            }

            var copy = new AbilityLoadoutDefinition[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                AbilityLoadout loadout = source[i];
                copy[i] = loadout == null
                    ? new AbilityLoadoutDefinition(string.Empty, Array.Empty<string>())
                    : new AbilityLoadoutDefinition(loadout.id, loadout.supports);
            }

            return copy;
        }
    }
}
