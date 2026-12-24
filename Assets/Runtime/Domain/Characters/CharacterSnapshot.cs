using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Grid;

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
        public string Side { get; }
        public string PresetName { get; }
        public string Roles { get; }
        public ColorRgba Color { get; }
        public float BodyScale { get; }
        public CellCoord Cell { get; }
        public int Health { get; }
        public int MaxHealth { get; }
        public int Mana { get; }
        public int MaxMana { get; }
        public int Ap { get; }
        public int MaxAp { get; }
        public int Initiative { get; }
        public int MoveRange { get; }
        public int AttackRange { get; }
        public int Armor { get; }
        public int MaxArmor { get; }
        public int ArmorValue { get; }
        public int Power { get; }
        public int Toughness { get; }
        public int Speed { get; }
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
        public bool IsKilled => !this.IsAlive;
        public bool IsDone { get; }
        public string ConditionLine { get; }
        public IReadOnlyList<string> GrantedConditionNames { get; }
        public IReadOnlyList<AbilitySnapshot> Abilities { get; }
        public IReadOnlyList<ItemSnapshot> Items { get; }
        public IReadOnlyList<ConditionSnapshot> Conditions { get; }

        public CharacterSnapshot(
            int uid,
            string templateId,
            string displayName,
            string side,
            string presetName,
            string roles,
            ColorRgba color,
            float bodyScale,
            CellCoord cell,
            int health,
            int maxHealth,
            int mana,
            int maxMana,
            int ap,
            int maxAp,
            int initiative,
            int moveRange,
            int attackRange,
            int armor,
            int maxArmor,
            int armorValue,
            int power,
            int toughness,
            int speed,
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
            bool isDone,
            string statusLine,
            IReadOnlyList<string> grantedConditionNames,
            IReadOnlyList<AbilitySnapshot> abilities,
            IReadOnlyList<ItemSnapshot> items,
            IReadOnlyList<ConditionSnapshot> conditions)
        {
            this.Uid = uid;
            this.TemplateId = templateId;
            this.DisplayName = displayName;
            this.Side = side;
            this.PresetName = presetName;
            this.Roles = roles;
            this.Color = color;
            this.BodyScale = bodyScale > 0f ? bodyScale : 1f;
            this.Cell = cell;
            this.Health = health;
            this.MaxHealth = maxHealth;
            this.Mana = mana;
            this.MaxMana = maxMana;
            this.Ap = ap;
            this.MaxAp = maxAp;
            this.Initiative = initiative;
            this.MoveRange = moveRange;
            this.AttackRange = attackRange;
            this.Armor = armor;
            this.MaxArmor = maxArmor;
            this.ArmorValue = armorValue;
            this.Power = power;
            this.Toughness = toughness;
            this.Speed = speed;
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
            this.IsDone = isDone;
            this.ConditionLine = statusLine ?? string.Empty;
            this.GrantedConditionNames = grantedConditionNames ?? Array.Empty<string>();
            this.Abilities = abilities;
            this.Items = items;
            this.Conditions = conditions;
        }
    }
}
