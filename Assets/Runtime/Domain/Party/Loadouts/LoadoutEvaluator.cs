using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// Calculates a character build from authored bases plus equipped sources. Sources never overwrite base stats.
    /// </summary>
    public sealed class LoadoutEvaluator
    {
        private readonly GameCatalog catalog;

        public LoadoutEvaluator(GameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public EvaluatedLoadout Evaluate(ICharacterTemplate partyMember, CharacterLoadout loadout, PartyOrbLoadout orbs)
        {
            if (partyMember == null)
            {
                throw new ArgumentNullException(nameof(partyMember));
            }

            var build = new EvaluatedLoadout
            {
                PartyMember = partyMember,
                DisplayName = partyMember.DisplayName,
                PresetName = partyMember.PresetName,
                Roles = partyMember.Roles,
                BasePower = partyMember.Power,
                BaseToughness = partyMember.Toughness,
                BaseSpeed = partyMember.Speed,
                Power = partyMember.Power,
                Toughness = partyMember.Toughness,
                Speed = partyMember.Speed,
                Armor = partyMember.Armor,
                MaxMana = partyMember.MaxMana < 0 ? 0 : partyMember.MaxMana,
                MoveRange = partyMember.MoveRange,
                Initiative = partyMember.Initiative + partyMember.Speed,
                AttackRange = partyMember.AttackRange > 0 ? partyMember.AttackRange : 1
            };

            this.AddContribution(build, partyMember.DisplayName + " base", "Power", partyMember.Power);
            this.AddContribution(build, partyMember.DisplayName + " base", "Toughness", partyMember.Toughness);
            this.AddContribution(build, partyMember.DisplayName + " base", "Speed", partyMember.Speed);
            this.AddContribution(build, partyMember.DisplayName + " base", "Armor", partyMember.Armor);

            if (loadout != null)
            {
                this.ApplyItem(build, loadout.Equipment.Weapon);
                this.ApplyItem(build, loadout.Equipment.Armor);
                this.ApplyItem(build, loadout.Equipment.Accessory);
                foreach (Item passiveOrb in loadout.PassiveOrbs)
                {
                    this.ApplyPassiveOrb(build, passiveOrb);
                }
            }

            build.MaxHealth = CombatMath.Max(1, 12 + build.Toughness * 4);
            foreach (StatContribution contribution in build.Contributions)
            {
                if (contribution.Stat == "Max Health")
                {
                    build.MaxHealth += contribution.Amount;
                }
                else if (contribution.Stat == "Max Mana")
                {
                    build.MaxMana += contribution.Amount;
                }
            }

            if (build.MaxMana < 0)
            {
                build.MaxMana = 0;
            }

            build.CritChance = CombatMath.Max(0, build.Speed + this.Sum(build, "Crit"));
            if (build.Speed >= 6)
            {
                build.MoveRange += 1;
                this.AddContribution(build, "Speed", "Move", 1);
            }

            this.ResolveAttackRange(build);
            this.AddInnateAbilities(build);

            if (orbs != null)
            {
                foreach (ModifiedAbility modified in orbs.ComposeCharacter(partyMember))
                {
                    Ability ability = AbilityComposition.Clone(modified.Runtime);
                    ability.SetSupportNames(modified.Runtime.SupportNames);
                    AbilityComposition.ApplyMatchingModifiers(ability, build.AbilityPerks, "perk");
                    build.Abilities.Add(new ModifiedAbility(modified.BaseTemplate, ability, modified.LinkedSupports, modified.LinkedSupportNames, modified.Compatibility));
                }
            }

            return build;
        }

        private void ResolveAttackRange(EvaluatedLoadout build)
        {
            foreach (IItemTemplate item in build.EquippedItems)
            {
                if (item.SlotKind == EquipmentSlot.Weapon && item.Range > 0)
                {
                    build.AttackRange = item.Range;
                    return;
                }
            }
        }

        private void AddInnateAbilities(EvaluatedLoadout build)
        {
            Ability attack = InnateAbilities.CreateAttackAbility(this.catalog, build.AttackRange);
            Ability defend = InnateAbilities.CreateDefendAbility(this.catalog);
            var noSupports = new List<IItemTemplate>();
            var noSupportNames = new List<string>();
            var compatible = new List<CompatibilityResult>();
            build.Abilities.Add(new ModifiedAbility(this.catalog.AttackAbility, attack, noSupports, noSupportNames, compatible));
            build.Abilities.Add(new ModifiedAbility(this.catalog.DefendAbility, defend, noSupports, noSupportNames, compatible));
        }

        private void ApplyItem(EvaluatedLoadout build, Item item)
        {
            if (item == null || item.Template == null)
            {
                return;
            }

            IItemTemplate template = item.Template;
            build.EquippedItems.Add(template);
            this.AddStat(build, template.Name, "Power", template.Power, _ => build.Power += template.Power);
            this.AddStat(build, template.Name, "Toughness", template.Toughness, _ => build.Toughness += template.Toughness);
            this.AddStat(build, template.Name, "Speed", template.Speed, _ => build.Speed += template.Speed);
            this.AddStat(build, template.Name, "Armor", template.Armor, _ => build.Armor += template.Armor);
            this.AddStat(build, template.Name, "Max Health", template.MaxHealth, _ => { });
            this.AddStat(build, template.Name, "Max Mana", template.MaxMana, _ => { });
            this.AddStat(build, template.Name, "Damage", template.Damage, _ => build.DamageBonus += template.Damage);
            this.AddStat(build, template.Name, "Crit", template.CritChance, _ => { });
            if (template.SlotKind == EquipmentSlot.Weapon && template.Range > 0)
            {
                this.AddContribution(build, template.Name, "Attack Range", template.Range);
            }

            if (template.PerkKind == EquipmentPerkKind.AbilityMod)
            {
                build.AbilityPerks.Add(ToModifier(template));
            }

            if (template.PerkKind == EquipmentPerkKind.BonusVsControlled && template.PerkMultiplier > 1f)
            {
                build.ControlledDamageMult *= template.PerkMultiplier;
            }
            else if (template.PerkKind == EquipmentPerkKind.BonusVsLowHealth && template.PerkMultiplier > 1f)
            {
                build.LowHealthDamageMult *= template.PerkMultiplier;
            }
            else if (template.PerkKind == EquipmentPerkKind.DefensiveAbilityBonus)
            {
                build.DefensiveArmorBonus += template.PerkAmount;
            }
            else if (template.PerkKind == EquipmentPerkKind.AfterHealBonus)
            {
                build.AfterHealSelf += template.PerkAmount;
                build.AfterHealAp += template.PerkActionPoints;
            }
        }

        private void ApplyPassiveOrb(EvaluatedLoadout build, Item passiveOrb)
        {
            if (passiveOrb == null || passiveOrb.Template == null)
            {
                return;
            }

            IItemTemplate template = passiveOrb.Template;
            IConditionTemplate granted = template.GrantedCondition;
            build.PassiveOrbs.Add(template);
            if (granted == null)
            {
                return;
            }

            build.GrantedConditions.Add(granted);
            if (granted.GrantKind == ConditionGrantKind.MaxHealth)
            {
                this.AddContribution(build, granted.Name, "Max Health", granted.Amount);
            }
            else if (granted.GrantKind == ConditionGrantKind.MaxMana)
            {
                this.AddContribution(build, granted.Name, "Max Mana", granted.Amount);
            }
            else if (granted.GrantKind == ConditionGrantKind.CritChance)
            {
                this.AddContribution(build, granted.Name, "Crit", granted.Amount);
            }
            else if (granted.GrantKind == ConditionGrantKind.Retaliate)
            {
                build.RetaliationDamage += granted.Amount;
            }
            else if (granted.GrantKind == ConditionGrantKind.BonusVsLowHealth)
            {
                build.ExecutionerThreshold = granted.HealthThreshold;
                build.ExecutionerMult *= granted.Multiplier;
            }
            else if (granted.GrantKind == ConditionGrantKind.Momentum)
            {
                build.MomentumBonus += granted.Amount;
            }
            else if (granted.GrantKind == ConditionGrantKind.DamageReductionAboveThreshold)
            {
                build.BulwarkThreshold = granted.HealthThreshold;
                build.BulwarkMult *= granted.Multiplier;
            }
            else if (granted.GrantKind == ConditionGrantKind.BonusVsControlled)
            {
                build.OpportunistMult *= granted.Multiplier;
            }
            else if (granted.GrantKind == ConditionGrantKind.RestoreHealth)
            {
                build.RenewalHeal += granted.Amount;
            }
        }

        private static IAbilityModifierTemplate ToModifier(IItemTemplate item)
        {
            return new CatalogAbilityModifierTemplate(
                item.Id,
                item.PerkName,
                item.PerkDescription,
                item.PerkRequires,
                item.PerkAbilityActionPoints,
                item.PerkRange,
                item.PerkAreaRadius,
                item.PerkProjectiles,
                item.PerkDuration,
                item.PerkDamageMultiplier,
                item.PerkEffect);
        }

        private void AddStat(EvaluatedLoadout build, string source, string stat, int amount, Action<EvaluatedLoadout> apply)
        {
            if (amount == 0)
            {
                return;
            }

            apply(build);
            this.AddContribution(build, source, stat, amount);
        }

        private void AddContribution(EvaluatedLoadout build, string source, string stat, int amount)
        {
            if (amount == 0 && stat != "Power" && stat != "Toughness" && stat != "Speed" && stat != "Armor")
            {
                return;
            }

            build.Contributions.Add(new StatContribution(source, stat, amount));
        }

        private int Sum(EvaluatedLoadout build, string stat)
        {
            int total = 0;
            foreach (StatContribution contribution in build.Contributions)
            {
                if (contribution.Stat == stat)
                {
                    total += contribution.Amount;
                }
            }

            return total;
        }
    }
}
