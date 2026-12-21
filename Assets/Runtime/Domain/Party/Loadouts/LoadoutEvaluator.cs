using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Passives;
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
                foreach (IPassiveTemplate passive in loadout.PassiveOrbs)
                {
                    this.ApplyPassive(build, passive);
                }
            }

            build.MaxHealth = CombatMath.Max(1, 12 + build.Toughness * 4);
            foreach (StatContribution contribution in build.Contributions)
            {
                if (contribution.Stat == "Max Health")
                {
                    build.MaxHealth += contribution.Amount;
                }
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

        private void ApplyItem(EvaluatedLoadout build, IItemTemplate item)
        {
            if (item == null)
            {
                return;
            }

            build.EquippedItems.Add(item);
            this.AddStat(build, item.Name, "Power", item.Power, _ => build.Power += item.Power);
            this.AddStat(build, item.Name, "Toughness", item.Toughness, _ => build.Toughness += item.Toughness);
            this.AddStat(build, item.Name, "Speed", item.Speed, _ => build.Speed += item.Speed);
            this.AddStat(build, item.Name, "Armor", item.Armor, _ => build.Armor += item.Armor);
            this.AddStat(build, item.Name, "Max Health", item.MaxHealth, _ => { });
            this.AddStat(build, item.Name, "Damage", item.Damage, _ => build.DamageBonus += item.Damage);
            this.AddStat(build, item.Name, "Crit", item.CritChance, _ => { });
            if (item.SlotKind == EquipmentSlot.Weapon && item.Range > 0)
            {
                this.AddContribution(build, item.Name, "Attack Range", item.Range);
            }

            if (item.PerkKind == EquipmentPerkKind.AbilityMod)
            {
                build.AbilityPerks.Add(ToModifier(item));
            }

            if (item.PerkKind == EquipmentPerkKind.BonusVsControlled && item.PerkMultiplier > 1f)
            {
                build.ControlledDamageMult *= item.PerkMultiplier;
            }
            else if (item.PerkKind == EquipmentPerkKind.BonusVsLowHealth && item.PerkMultiplier > 1f)
            {
                build.LowHealthDamageMult *= item.PerkMultiplier;
            }
            else if (item.PerkKind == EquipmentPerkKind.DefensiveAbilityBonus)
            {
                build.DefensiveArmorBonus += item.PerkAmount;
            }
            else if (item.PerkKind == EquipmentPerkKind.AfterHealBonus)
            {
                build.AfterHealSelf += item.PerkAmount;
                build.AfterHealAp += item.PerkActionPoints;
            }
        }

        private void ApplyPassive(EvaluatedLoadout build, IPassiveTemplate passive)
        {
            if (passive == null)
            {
                return;
            }

            build.PassiveOrbs.Add(passive);
            build.Passives.Add(passive);
            if (passive.Effect == PassiveEffectKind.MaxHealth)
            {
                this.AddContribution(build, passive.Name, "Max Health", passive.Amount);
            }
            else if (passive.Effect == PassiveEffectKind.CritChance)
            {
                this.AddContribution(build, passive.Name, "Crit", passive.Amount);
            }
            else if (passive.Effect == PassiveEffectKind.Retaliate)
            {
                build.RetaliationDamage += passive.Amount;
            }
            else if (passive.Effect == PassiveEffectKind.BonusVsLowHealth)
            {
                build.ExecutionerThreshold = passive.HealthThreshold;
                build.ExecutionerMult *= passive.Multiplier;
            }
            else if (passive.Effect == PassiveEffectKind.Momentum)
            {
                build.MomentumBonus += passive.Amount;
            }
            else if (passive.Effect == PassiveEffectKind.DamageReductionAboveThreshold)
            {
                build.BulwarkThreshold = passive.HealthThreshold;
                build.BulwarkMult *= passive.Multiplier;
            }
            else if (passive.Effect == PassiveEffectKind.BonusVsControlled)
            {
                build.OpportunistMult *= passive.Multiplier;
            }
            else if (passive.Effect == PassiveEffectKind.RestoreHealth)
            {
                build.RenewalHeal += passive.Amount;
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
