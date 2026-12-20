using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;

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
            if (!this.catalog.ActorTemplates.TryGetValue(heroDefId, out var hero))
            {
                throw new ArgumentException("Unknown hero: " + heroDefId);
            }

            var build = new CharacterBuild
            {
                HeroDefId = heroDefId,
                DisplayName = hero.DisplayName,
                ClassName = hero.ClassName,
                Roles = hero.Roles,
                BaseStr = hero.Str,
                BaseDex = hero.Dex,
                BaseInt = hero.Int,
                BaseCon = hero.Con,
                BaseWis = hero.Wis,
                Str = hero.Str,
                Dex = hero.Dex,
                Int = hero.Int,
                Con = hero.Con,
                Wis = hero.Wis,
                Armor = hero.Armor,
                MoveRange = hero.MoveRange,
                Initiative = hero.Initiative,
                AttackRange = hero.AttackRange > 0 ? hero.AttackRange : 1
            };

            this.AddContribution(build, hero.DisplayName + " base", "STR", hero.Str);
            this.AddContribution(build, hero.DisplayName + " base", "DEX", hero.Dex);
            this.AddContribution(build, hero.DisplayName + " base", "INT", hero.Int);
            this.AddContribution(build, hero.DisplayName + " base", "CON", hero.Con);
            this.AddContribution(build, hero.DisplayName + " base", "WIS", hero.Wis);
            this.AddContribution(build, hero.DisplayName + " base", "Armor", hero.Armor);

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
                    Ability ability = AbilityComposition.Clone(modified.Runtime);
                    ability.SetSupportNames(modified.Runtime.SupportNames);
                    AbilityComposition.ApplyMatchingModifiers(ability, build.AbilityPerks, "perk");
                    build.Abilities.Add(new ModifiedAbility(modified.BaseTemplate, ability, modified.LinkedSupportIds, modified.LinkedSupportNames, modified.Compatibility));
                }
            }

            return build;
        }

        private void ResolveAttackRange(CharacterBuild build)
        {
            foreach (var item in build.EquippedItems)
            {
                if (item.SlotKind == EquipmentSlot.Weapon && item.Range > 0)
                {
                    build.AttackRange = item.Range;
                    return;
                }
            }
        }

        private void AddInnateAbilities(CharacterBuild build)
        {
            var attack = InnateAbilities.CreateAttackAbility(this.catalog, build.AttackRange);
            var defend = InnateAbilities.CreateDefendAbility(this.catalog);
            var noSupports = new List<string>();
            var compatible = new List<CompatibilityResult>();
            build.Abilities.Add(new ModifiedAbility(this.catalog.AbilityTemplates[InnateAbilities.AttackId], attack, noSupports, noSupports, compatible));
            build.Abilities.Add(new ModifiedAbility(this.catalog.AbilityTemplates[InnateAbilities.DefendId], defend, noSupports, noSupports, compatible));
        }

        private void ApplyItem(CharacterBuild build, string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || !this.catalog.ItemTemplates.TryGetValue(itemId, out var item))
            {
                return;
            }

            build.EquipmentIds.Add(itemId);
            build.EquippedItems.Add(item);
            this.AddStat(build, item.Name, "STR", item.Str, refBuild => build.Str += item.Str);
            this.AddStat(build, item.Name, "DEX", item.Dex, _ => build.Dex += item.Dex);
            this.AddStat(build, item.Name, "INT", item.Int, _ => build.Int += item.Int);
            this.AddStat(build, item.Name, "CON", item.Con, _ => build.Con += item.Con);
            this.AddStat(build, item.Name, "WIS", item.Wis, _ => build.Wis += item.Wis);
            this.AddStat(build, item.Name, "Armor", item.Armor, _ => build.Armor += item.Armor);
            this.AddStat(build, item.Name, "Max HP", item.MaxHp, _ => { });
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

        private void ApplyPassive(CharacterBuild build, string passiveId)
        {
            if (string.IsNullOrEmpty(passiveId) || !this.catalog.PassiveTemplates.TryGetValue(passiveId, out var passive))
            {
                return;
            }

            build.PassiveOrbIds.Add(passiveId);
            build.Passives.Add(passive);
            if (passive.Effect == PassiveEffectKind.MaxHealth)
            {
                this.AddContribution(build, passive.Name, "Max HP", passive.Amount);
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
