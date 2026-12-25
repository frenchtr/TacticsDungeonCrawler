using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Inspectable result of evaluating a character from base attributes, equipment, orbs, and granted Conditions.
    /// </summary>
    public sealed class EvaluatedLoadout
    {
        public ICharacterTemplate PartyMember { get; set; }
        public string PartyMemberDefId => this.PartyMember != null ? this.PartyMember.Id : string.Empty;
        public string DisplayName { get; set; }
        public string PresetName { get; set; }
        public string Roles { get; set; }
        public int BasePower { get; set; }
        public int BaseToughness { get; set; }
        public int BaseSpeed { get; set; }
        public int Power { get; set; }
        public int Toughness { get; set; }
        public int Speed { get; set; }
        public int MaxHealth { get; set; }
        public int MaxMana { get; set; }
        public int Armor { get; set; }
        public int CritChance { get; set; }
        public int DamageBonus { get; set; }
        public int MoveRange { get; set; }
        public int Initiative { get; set; }
        public int AttackRange { get; set; } = 1;
        public List<StatContribution> Contributions { get; } = new List<StatContribution>();
        public List<IItemTemplate> PassiveOrbs { get; } = new List<IItemTemplate>();
        public List<IConditionTemplate> GrantedConditions { get; } = new List<IConditionTemplate>();
        public List<IAbilityModifierTemplate> AbilityPerks { get; } = new List<IAbilityModifierTemplate>();
        public List<IItemTemplate> EquippedItems { get; } = new List<IItemTemplate>();
        public List<ModifiedAbility> Abilities { get; } = new List<ModifiedAbility>();
        public float ControlledDamageMult { get; set; } = 1f;
        public float LowHealthDamageMult { get; set; } = 1f;
        public int DefensiveArmorBonus { get; set; }
        public int AfterHealSelf { get; set; }
        public int AfterHealAp { get; set; }
        public int RetaliationDamage { get; set; }
        public float BulwarkThreshold { get; set; }
        public float BulwarkMult { get; set; } = 1f;
        public float ExecutionerThreshold { get; set; }
        public float ExecutionerMult { get; set; } = 1f;
        public float OpportunistMult { get; set; } = 1f;
        public int MomentumBonus { get; set; }
        public int RenewalHeal { get; set; }
    }
}
