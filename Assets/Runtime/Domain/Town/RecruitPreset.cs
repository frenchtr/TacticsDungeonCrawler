using System;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Town
{
    /// <summary>
    /// One authored way to fill a Role: stats, starting kit, and Role name.
    /// </summary>
    public sealed class RecruitPreset
    {
        public RecruitPreset(
            string name,
            string role,
            ColorRgba color,
            int power,
            int toughness,
            int speed,
            int armor,
            int moveRange,
            int initiative,
            int attackRange,
            int maxMana,
            string[] equipmentIds,
            string[] abilityOrbIds,
            string supportAbilityOrbId,
            string supportOrbId,
            string passiveOrbId,
            string[] portraitKeys)
        {
            this.Name = name;
            this.Role = role;
            this.Color = color;
            this.Power = power;
            this.Toughness = toughness;
            this.Speed = speed;
            this.Armor = armor;
            this.MoveRange = moveRange;
            this.Initiative = initiative;
            this.AttackRange = attackRange;
            this.MaxMana = maxMana < 0 ? 0 : maxMana;
            this.EquipmentIds = equipmentIds;
            this.AbilityOrbIds = abilityOrbIds;
            this.SupportAbilityOrbId = supportAbilityOrbId;
            this.SupportOrbId = supportOrbId;
            this.PassiveOrbId = passiveOrbId;
            this.PortraitKeys = portraitKeys ?? Array.Empty<string>();
        }

        public string Name { get; }
        public string Role { get; }
        public ColorRgba Color { get; }
        public int Power { get; }
        public int Toughness { get; }
        public int Speed { get; }
        public int Armor { get; }
        public int MoveRange { get; }
        public int Initiative { get; }
        public int AttackRange { get; }
        public int MaxMana { get; }
        public string[] EquipmentIds { get; }
        public string[] AbilityOrbIds { get; }
        public string SupportAbilityOrbId { get; }
        public string SupportOrbId { get; }
        public string PassiveOrbId { get; }
        public string[] PortraitKeys { get; }
    }
}
