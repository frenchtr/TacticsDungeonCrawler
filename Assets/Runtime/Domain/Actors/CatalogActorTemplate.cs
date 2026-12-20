using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Actors
{
    /// <summary>
    /// Unity-free actor blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogActorTemplate : IActorTemplate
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
        public IAbilityLoadout[] Abilities { get; }

        public CatalogActorTemplate(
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
            IAbilityLoadout[] abilities)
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

        public Actor Create(ActorSpawn spawn)
        {
            return Actor.FromTemplate(this, spawn);
        }
    }
}
