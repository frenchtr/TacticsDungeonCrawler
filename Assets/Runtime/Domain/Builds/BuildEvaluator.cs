using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Builds
{
    /// <summary>
    /// Calculates a character build from authored bases plus equipped sources. Sources never overwrite base stats.
    /// </summary>
    public sealed class BuildEvaluator
    {
        private readonly GameCatalog catalog;

        public BuildEvaluator(GameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public CharacterBuild Evaluate(string heroDefId, CharacterBuildLoadout loadout, PartyOrbLoadout orbs)
        {
            if (!this.catalog.Heroes.TryGetValue(heroDefId, out var hero))
            {
                throw new ArgumentException("Unknown hero: " + heroDefId);
            }

            var build = new CharacterBuild
            {
                HeroDefId = heroDefId,
                DisplayName = hero.name,
                ClassName = hero.cls,
                Roles = hero.roles,
                BaseStr = hero.str,
                BaseDex = hero.dex,
                BaseInt = hero.intl,
                BaseCon = hero.con,
                BaseWis = hero.wis,
                Str = hero.str,
                Dex = hero.dex,
                Int = hero.intl,
                Con = hero.con,
                Wis = hero.wis,
                Armor = hero.armor,
                MoveRange = hero.moveRange,
                Initiative = hero.initiative,
                AttackRange = hero.attackRange > 0 ? hero.attackRange : 1
            };

            this.AddContribution(build, hero.name + " base", "STR", hero.str);
            this.AddContribution(build, hero.name + " base", "DEX", hero.dex);
            this.AddContribution(build, hero.name + " base", "INT", hero.intl);
            this.AddContribution(build, hero.name + " base", "CON", hero.con);
            this.AddContribution(build, hero.name + " base", "WIS", hero.wis);
            this.AddContribution(build, hero.name + " base", "Armor", hero.armor);

            if (loadout != null)
            {
                this.ApplyItem(build, loadout.Equipment.WeaponId);
                this.ApplyItem(build, loadout.Equipment.ArmorId);
                this.ApplyItem(build, loadout.Equipment.AccessoryId);
                foreach (var passiveId in loadout.PassiveOrbIds)
                {
                    this.ApplyPassive(build, passiveId);
                }
            }

            build.MaxHp = CombatMath.Max(1, 12 + build.Con * 4);
            foreach (var contribution in build.Contributions)
            {
                if (contribution.Stat == "Max HP")
                {
                    build.MaxHp += contribution.Amount;
                }
            }

            build.CritChance = CombatMath.Max(0, build.Dex + this.Sum(build, "Crit"));
            if (build.Dex >= 6)
            {
                build.MoveRange += 1;
                this.AddContribution(build, "Dexterity", "Move", 1);
            }

            this.ResolveAttackRange(build);
            this.AddInnateAbilities(build);

            if (orbs != null)
            {
                foreach (var modified in orbs.ComposeCharacter(heroDefId))
                {
                    var ability = modified.Ability.Clone();
                    ability.supportNames = new List<string>(modified.Ability.supportNames);
                    foreach (var perk in build.AbilityPerks)
                    {
                        if (ability.Matches(perk.requires))
                        {
                            ability.Apply(perk);
                            ability.perkNames.Add(perk.name);
                        }
                    }

                    build.Abilities.Add(new ModifiedAbility(modified.BaseDefinition, ability, modified.LinkedSupportIds, modified.LinkedSupportNames, modified.Compatibility));
                }
            }

            return build;
        }

        private void ResolveAttackRange(CharacterBuild build)
        {
            foreach (var item in build.EquippedItems)
            {
                if (item.SlotKind == EquipmentSlot.Weapon && item.range > 0)
                {
                    build.AttackRange = item.range;
                    return;
                }
            }
        }

        private void AddInnateAbilities(CharacterBuild build)
        {
            var attack = InnateAbilities.CreateAttack(this.catalog, build.AttackRange);
            var defend = InnateAbilities.CreateDefend(this.catalog);
            var noSupports = new List<string>();
            var compatible = new List<CompatibilityResult>();
            build.Abilities.Add(new ModifiedAbility(this.catalog.Abilities[InnateAbilities.AttackId], attack, noSupports, noSupports, compatible));
            build.Abilities.Add(new ModifiedAbility(this.catalog.Abilities[InnateAbilities.DefendId], defend, noSupports, noSupports, compatible));
        }

        private void ApplyItem(CharacterBuild build, string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || !this.catalog.Items.TryGetValue(itemId, out var item))
            {
                return;
            }

            build.EquipmentIds.Add(itemId);
            build.EquippedItems.Add(item);
            this.AddStat(build, item.name, "STR", item.str, refBuild => build.Str += item.str);
            this.AddStat(build, item.name, "DEX", item.dex, _ => build.Dex += item.dex);
            this.AddStat(build, item.name, "INT", item.intl, _ => build.Int += item.intl);
            this.AddStat(build, item.name, "CON", item.con, _ => build.Con += item.con);
            this.AddStat(build, item.name, "WIS", item.wis, _ => build.Wis += item.wis);
            this.AddStat(build, item.name, "Armor", item.armor, _ => build.Armor += item.armor);
            this.AddStat(build, item.name, "Max HP", item.maxHp, _ => { });
            this.AddStat(build, item.name, "Damage", item.damage, _ => build.DamageBonus += item.damage);
            this.AddStat(build, item.name, "Crit", item.critChance, _ => { });
            if (item.SlotKind == EquipmentSlot.Weapon && item.range > 0)
            {
                this.AddContribution(build, item.name, "Attack Range", item.range);
            }

            if (item.perk != null)
            {
                build.AbilityPerks.Add(item.perk);
            }

            if (item.perkKind == EquipmentPerkKind.BonusVsControlled && item.perkMult > 1f)
            {
                build.ControlledDamageMult *= item.perkMult;
            }
            else if (item.perkKind == EquipmentPerkKind.BonusVsLowHealth && item.perkMult > 1f)
            {
                build.LowHealthDamageMult *= item.perkMult;
            }
            else if (item.perkKind == EquipmentPerkKind.DefensiveAbilityBonus)
            {
                build.DefensiveArmorBonus += item.perkAmount;
            }
            else if (item.perkKind == EquipmentPerkKind.AfterHealBonus)
            {
                build.AfterHealSelf += item.perkAmount;
                build.AfterHealAp += item.perkAp;
            }
        }

        private void ApplyPassive(CharacterBuild build, string passiveId)
        {
            if (string.IsNullOrEmpty(passiveId) || !this.catalog.Passives.TryGetValue(passiveId, out var passive))
            {
                return;
            }

            build.PassiveOrbIds.Add(passiveId);
            build.Passives.Add(passive);
            if (passive.effect == PassiveEffectKind.MaxHealth)
            {
                this.AddContribution(build, passive.name, "Max HP", passive.amount);
            }
            else if (passive.effect == PassiveEffectKind.CritChance)
            {
                this.AddContribution(build, passive.name, "Crit", passive.amount);
            }
            else if (passive.effect == PassiveEffectKind.Retaliate)
            {
                build.RetaliationDamage += passive.amount;
            }
            else if (passive.effect == PassiveEffectKind.BonusVsLowHealth)
            {
                build.ExecutionerThreshold = passive.healthThreshold;
                build.ExecutionerMult *= passive.multiplier;
            }
            else if (passive.effect == PassiveEffectKind.Momentum)
            {
                build.MomentumBonus += passive.amount;
            }
            else if (passive.effect == PassiveEffectKind.DamageReductionAboveThreshold)
            {
                build.BulwarkThreshold = passive.healthThreshold;
                build.BulwarkMult *= passive.multiplier;
            }
            else if (passive.effect == PassiveEffectKind.BonusVsControlled)
            {
                build.OpportunistMult *= passive.multiplier;
            }
            else if (passive.effect == PassiveEffectKind.RestoreHealth)
            {
                build.RenewalHeal += passive.amount;
            }
        }

        private void AddStat(CharacterBuild build, string source, string stat, int amount, Action<CharacterBuild> apply)
        {
            if (amount == 0)
            {
                return;
            }

            apply(build);
            this.AddContribution(build, source, stat, amount);
        }

        private void AddContribution(CharacterBuild build, string source, string stat, int amount)
        {
            if (amount == 0 && stat != "STR" && stat != "DEX" && stat != "INT" && stat != "CON" && stat != "WIS" && stat != "Armor")
            {
                return;
            }

            build.Contributions.Add(new StatContribution(source, stat, amount));
        }

        private int Sum(CharacterBuild build, string stat)
        {
            int total = 0;
            foreach (var contribution in build.Contributions)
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
