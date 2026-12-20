using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Characters
{
    /// <summary>
    /// Read-only copy of a runtime character, including build-derived combat stats.
    /// </summary>
    public sealed class CharacterSnapshot
    {
        public int Uid { get; }
        public string TemplateId { get; }
        public string DisplayName { get; }
        public string Team { get; }
        public string ClassName { get; }
        public string Roles { get; }
        public ColorRgba Color { get; }
        public CellCoord Cell { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Ap { get; }
        public int MaxAp { get; }
        public int Initiative { get; }
        public int MoveRange { get; }
        public int AttackRange { get; }
        public int Armor { get; }
        public int ArmorValue { get; }
        public int Str { get; }
        public int Dex { get; }
        public int Int { get; }
        public int Con { get; }
        public int Wis { get; }
        public int CritChance { get; }
        public int DamageBonus { get; }
        public int RetaliationDamage { get; }
        public int MomentumBonus { get; }
        public int RenewalHeal { get; }
        public int AfterHealSelf { get; }
        public int AfterHealAp { get; }
        public int DefensiveArmorBonus { get; }
        public float OpportunistMultiplier { get; }
        public float ControlledDamageMultiplier { get; }
        public float ExecutionerMultiplier { get; }
        public float LowHealthDamageMultiplier { get; }
        public float BulwarkThreshold { get; }
        public float BulwarkMultiplier { get; }
        public bool IsAlive { get; }
        public bool IsPartyMember { get; }
        public bool IsDone { get; }
        public string ConditionLine { get; }
        public IReadOnlyList<string> PassiveNames { get; }
        public IReadOnlyList<AbilitySnapshot> Abilities { get; }
        public IReadOnlyList<ItemSnapshot> Items { get; }
        public IReadOnlyList<ConditionSnapshot> Conditions { get; }

        public CharacterSnapshot(
            int uid,
            string templateId,
            string displayName,
            string team,
            string className,
            string roles,
            ColorRgba color,
            CellCoord cell,
            int hp,
            int maxHp,
            int ap,
            int maxAp,
            int initiative,
            int moveRange,
            int attackRange,
            int armor,
            int armorValue,
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int critChance,
            int damageBonus,
            int retaliationDamage,
            int momentumBonus,
            int renewalHeal,
            int afterHealSelf,
            int afterHealAp,
            int defensiveArmorBonus,
            float opportunistMultiplier,
            float controlledDamageMultiplier,
            float executionerMultiplier,
            float lowHealthDamageMultiplier,
            float bulwarkThreshold,
            float bulwarkMultiplier,
            bool isAlive,
            bool isPartyMember,
            bool isDone,
            string statusLine,
            IReadOnlyList<string> passiveNames,
            IReadOnlyList<AbilitySnapshot> abilities,
            IReadOnlyList<ItemSnapshot> items,
            IReadOnlyList<ConditionSnapshot> conditions)
        {
            this.Uid = uid;
            this.TemplateId = templateId;
            this.DisplayName = displayName;
            this.Team = team;
            this.ClassName = className;
            this.Roles = roles;
            this.Color = color;
            this.Cell = cell;
            this.Hp = hp;
            this.MaxHp = maxHp;
            this.Ap = ap;
            this.MaxAp = maxAp;
            this.Initiative = initiative;
            this.MoveRange = moveRange;
            this.AttackRange = attackRange;
            this.Armor = armor;
            this.ArmorValue = armorValue;
            this.Str = str;
            this.Dex = dex;
            this.Int = intel;
            this.Con = con;
            this.Wis = wis;
            this.CritChance = critChance;
            this.DamageBonus = damageBonus;
            this.RetaliationDamage = retaliationDamage;
            this.MomentumBonus = momentumBonus;
            this.RenewalHeal = renewalHeal;
            this.AfterHealSelf = afterHealSelf;
            this.AfterHealAp = afterHealAp;
            this.DefensiveArmorBonus = defensiveArmorBonus;
            this.OpportunistMultiplier = opportunistMultiplier;
            this.ControlledDamageMultiplier = controlledDamageMultiplier;
            this.ExecutionerMultiplier = executionerMultiplier;
            this.LowHealthDamageMultiplier = lowHealthDamageMultiplier;
            this.BulwarkThreshold = bulwarkThreshold;
            this.BulwarkMultiplier = bulwarkMultiplier;
            this.IsAlive = isAlive;
            this.IsPartyMember = isPartyMember;
            this.IsDone = isDone;
            this.ConditionLine = statusLine ?? string.Empty;
            this.PassiveNames = passiveNames ?? Array.Empty<string>();
            this.Abilities = abilities;
            this.Items = items;
            this.Conditions = conditions;
        }
    }
}
