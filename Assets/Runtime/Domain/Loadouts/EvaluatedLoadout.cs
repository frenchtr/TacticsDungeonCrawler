using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Loadouts
{
    /// <summary>
    /// Inspectable result of evaluating a character from base attributes, equipment, orbs, and passives.
    /// </summary>
    public sealed class EvaluatedLoadout
    {
        public ICharacterTemplate PartyMember { get; set; }
        public string PartyMemberDefId => this.PartyMember != null ? this.PartyMember.Id : string.Empty;
        public string DisplayName { get; set; }
        public string ClassName { get; set; }
        public string Roles { get; set; }
        public int BaseStr { get; set; }
        public int BaseDex { get; set; }
        public int BaseInt { get; set; }
        public int BaseCon { get; set; }
        public int BaseWis { get; set; }
        public int Str { get; set; }
        public int Dex { get; set; }
        public int Int { get; set; }
        public int Con { get; set; }
        public int Wis { get; set; }
        public int MaxHp { get; set; }
        public int Armor { get; set; }
        public int CritChance { get; set; }
        public int DamageBonus { get; set; }
        public int MoveRange { get; set; }
        public int Initiative { get; set; }
        public int AttackRange { get; set; } = 1;
        public List<StatContribution> Contributions { get; } = new List<StatContribution>();
        public List<IPassiveTemplate> PassiveOrbs { get; } = new List<IPassiveTemplate>();
        public List<IPassiveTemplate> Passives { get; } = new List<IPassiveTemplate>();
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
