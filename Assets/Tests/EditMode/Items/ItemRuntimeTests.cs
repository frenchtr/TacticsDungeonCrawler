using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;
using Tactics.Tests.EditMode.Combat;

namespace Tactics.Tests.EditMode.Items
{
    public class ItemRuntimeTests
    {
        [Test]
        public void GivenIronSwordTemplate_WhenCreated_ThenWeaponSlotAndStatModifiersMatch()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate template = CatalogFind.Item(catalog, "iron_sword");

            // When
            Item item = template.Create();

            // Then
            Assert.AreEqual(ItemKind.Equipment, item.Kind);
            Assert.AreEqual(ItemSlot.Weapon, item.ItemSlot);
            Assert.AreEqual(EquipmentSlot.Weapon, item.SlotKind);
            Assert.AreEqual(1, item.Stats.Power);
            Assert.AreEqual(1, item.Stats.Damage);
            Assert.AreEqual(1, item.Stats.Range);
            Assert.IsTrue(item.CanEquipToEquipmentSlot);
            Assert.IsFalse(item.Perk.HasPerk);
        }

        [Test]
        public void GivenOakBowTemplate_WhenCreated_ThenAttackRangeIsFive()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item bow = CatalogFind.Item(catalog, "oak_bow").Create();

            // Then
            Assert.AreEqual(5, bow.Range);
            Assert.AreEqual(5, bow.Stats.Range);
            Assert.AreEqual(ItemSlot.Weapon, bow.ItemSlot);
        }

        [Test]
        public void GivenHealthPotionTemplate_WhenCreated_ThenItemIsConsumableAndNotEquippable()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item potion = CatalogFind.Item(catalog, "health_potion").Create();

            // Then
            Assert.AreEqual(ItemKind.Consumable, potion.Kind);
            Assert.AreEqual(ItemSlot.Consumable, potion.ItemSlot);
            Assert.IsTrue(potion.IsConsumable);
            Assert.IsFalse(potion.CanEquipToEquipmentSlot);
        }

        [Test]
        public void GivenHealthPotion_WhenConsumed_ThenStackDecreasesAndItemCanBeSpent()
        {
            // Given
            var catalog = new GameCatalog();
            Item potion = CatalogFind.Item(catalog, "health_potion").Create();
            potion.SetStackCount(2);

            // When
            var firstUse = potion.TryConsume();
            var secondUse = potion.TryConsume();
            var thirdUse = potion.TryConsume();

            // Then
            Assert.IsTrue(firstUse.IsCompatible, firstUse.Reason);
            Assert.IsTrue(secondUse.IsCompatible, secondUse.Reason);
            Assert.IsFalse(thirdUse.IsCompatible);
            Assert.AreEqual(0, potion.StackCount);
            Assert.IsTrue(potion.IsSpent);
            Assert.AreEqual(1, CatalogFind.Item(catalog, "health_potion").Create().StackCount);
        }

        [Test]
        public void GivenIronSword_WhenConsumed_ThenUseIsRejected()
        {
            // Given
            Item sword = CatalogFind.Item(new GameCatalog(), "iron_sword").Create();

            // When
            var result = sword.TryConsume();

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.AreEqual(1, sword.StackCount);
        }

        [Test]
        public void GivenSerratedBlade_WhenCreated_ThenAbilityModReferencesSharedBleedEffectTemplate()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item blade = CatalogFind.Item(catalog, "serrated_blade").Create();
            IItemTemplate template = CatalogFind.Item(catalog, "serrated_blade");

            // Then
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, blade.PerkKind);
            Assert.AreEqual("Serrated", blade.Perk.Name);
            Assert.AreEqual(1, blade.Perk.Effects.Count);
            Assert.AreSame(template.PerkEffect, blade.Perk.Effects[0]);
            Assert.AreEqual(EffectKind.Condition, blade.Perk.Effects[0].Kind);
            Assert.AreEqual("bleed", blade.Perk.Effects[0].Condition.Id);
            Assert.AreEqual(3, blade.Perk.Effects[0].Duration);
            Assert.IsTrue(CatalogFind.Effect(catalog, "serrated_blade:perk") != null);
            Assert.AreSame(CatalogFind.Effect(catalog, "serrated_blade:perk"), template.PerkEffect);
            Assert.AreEqual(1, blade.GetTriggeredEffects(EffectTrigger.OnAbilityHit).Count);
            Assert.AreEqual(0, blade.GetTriggeredEffects(EffectTrigger.OnItemUse).Count);
        }

        [Test]
        public void GivenSerratedBladePerk_WhenAbilityTagsAreChecked_ThenOnlyMeleeAbilitiesMatch()
        {
            // Given
            var catalog = new GameCatalog();
            Item blade = CatalogFind.Item(catalog, "serrated_blade").Create();
            Ability melee = CatalogFind.Ability(catalog, "cleave").Create();
            Ability heal = CatalogFind.Ability(catalog, "s3_healing_light").Create();

            // When
            bool meleeMatch = blade.MatchesAbility(melee);
            bool healMatch = blade.MatchesAbility(heal);

            // Then
            Assert.IsTrue(meleeMatch);
            Assert.IsFalse(healMatch);
        }

        [Test]
        public void GivenPendantOfMercy_WhenCreated_ThenHealPerkReferencesSharedShieldEffectTemplate()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item pendant = CatalogFind.Item(catalog, "pendant_mercy").Create();

            // Then
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, pendant.PerkKind);
            Assert.AreEqual("Mercy", pendant.Perk.Name);
            Assert.AreEqual("shield", pendant.Perk.Effects[0].Condition.Id);
            Assert.AreEqual(4, pendant.Perk.Effects[0].Amount);
            Assert.IsTrue(pendant.Perk.MatchesTags(new[] { "heal" }));
            Assert.IsFalse(pendant.Perk.MatchesTags(new[] { "melee" }));
        }

        [Test]
        public void GivenBulwarkPlate_WhenCreated_ThenAbilityModKeepsDurationWithoutPrivateAddEffect()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item plate = CatalogFind.Item(catalog, "bulwark_plate").Create();
            IItemTemplate authored = CatalogFind.Item(catalog, "bulwark_plate");

            // Then
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, plate.PerkKind);
            Assert.AreEqual("Bulwark", plate.Perk.Name);
            Assert.AreEqual(1, plate.Perk.Duration);
            Assert.AreEqual(0, plate.Perk.Effects.Count);
            Assert.IsNull(authored.PerkEffect);
            Assert.AreEqual(4, plate.Stats.MaxHealth);
            Assert.AreEqual(2, plate.Stats.Armor);
        }

        [Test]
        public void GivenHunterEdge_WhenCreated_ThenBonusVsControlledMultiplierIsAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item edge = CatalogFind.Item(catalog, "hunter_edge").Create();

            // Then
            Assert.AreEqual(EquipmentPerkKind.BonusVsControlled, edge.PerkKind);
            Assert.AreEqual(1.4f, edge.Perk.Multiplier);
            Assert.AreEqual(0, edge.Perk.Effects.Count);
        }

        [Test]
        public void GivenExecutionerAxe_WhenCreated_ThenBonusVsLowHealthMultiplierIsAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item axe = CatalogFind.Item(catalog, "executioner_axe").Create();

            // Then
            Assert.AreEqual(EquipmentPerkKind.BonusVsLowHealth, axe.PerkKind);
            Assert.AreEqual(1.3f, axe.Perk.Multiplier);
        }

        [Test]
        public void GivenAegisMail_WhenCreated_ThenDefensiveAbilityBonusAmountIsAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item mail = CatalogFind.Item(catalog, "aegis_mail").Create();

            // Then
            Assert.AreEqual(EquipmentPerkKind.DefensiveAbilityBonus, mail.PerkKind);
            Assert.AreEqual(3, mail.Perk.Amount);
        }

        [Test]
        public void GivenFocusBand_WhenCreated_ThenAfterHealBonusReferencesSharedHealEffectTemplate()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item band = CatalogFind.Item(catalog, "focus_band").Create();
            var afterHeal = band.GetTriggeredEffects(EffectTrigger.OnAfterHeal);

            // Then
            Assert.AreEqual(EquipmentPerkKind.AfterHealBonus, band.PerkKind);
            Assert.AreEqual(3, band.Perk.Amount);
            Assert.AreEqual(1, band.Perk.ActionPoints);
            Assert.AreEqual(2, afterHeal.Count);
            Assert.AreEqual(EffectKind.Heal, afterHeal[0].Kind);
            Assert.AreEqual(3, afterHeal[0].Min);
            Assert.AreEqual(3, afterHeal[0].Max);
            Assert.AreEqual(EffectKind.GainAP, afterHeal[1].Kind);
            Assert.AreEqual(1, afterHeal[1].Amount);
            Assert.IsTrue(CatalogFind.Effect(catalog, "focus_band:after-heal") != null);
            Assert.IsTrue(CatalogFind.Effect(catalog, "focus_band:after-heal-ap") != null);
            Assert.AreEqual(0, band.GetTriggeredEffects(EffectTrigger.OnAbilityHit).Count);
        }

        [Test]
        public void GivenItemInstance_WhenStackChanges_ThenTemplateStatsStayUnchanged()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate template = CatalogFind.Item(catalog, "iron_sword");
            int templatePower = template.Power;
            Item item = template.Create();

            // When
            item.SetStackCount(0);

            // Then
            Assert.AreEqual(0, item.StackCount);
            Assert.AreEqual(templatePower, template.Power);
            Assert.AreEqual(1, template.Create().Stats.Power);
        }

        [Test]
        public void GivenEmptyCharacterEquipment_WhenWeaponAndArmorAreEquipped_ThenOccupancyHoldsThoseItems()
        {
            // Given
            var catalog = new GameCatalog();
            var equipment = new CharacterEquipment();
            Item sword = CatalogFind.Item(catalog, "iron_sword").Create();
            Item vest = CatalogFind.Item(catalog, "chain_vest").Create();
            Item bow = CatalogFind.Item(catalog, "oak_bow").Create();

            // When
            Item firstPrevious = equipment.Get(EquipmentSlot.Weapon);
            equipment.Set(EquipmentSlot.Weapon, sword);
            Item armorPrevious = equipment.Get(EquipmentSlot.Armor);
            equipment.Set(EquipmentSlot.Armor, vest);
            Item replacedWeapon = equipment.Get(EquipmentSlot.Weapon);
            equipment.Set(EquipmentSlot.Weapon, bow);

            // Then
            Assert.IsNull(firstPrevious);
            Assert.IsNull(armorPrevious);
            Assert.AreSame(sword, replacedWeapon);
            Assert.AreSame(bow, equipment.Weapon);
            Assert.AreSame(vest, equipment.Armor);
            Assert.AreSame(bow, equipment.Get(EquipmentSlot.Weapon));
            Assert.AreSame(vest, equipment.Get(EquipmentSlot.Armor));
            Assert.IsNull(equipment.Accessory);
        }

        [Test]
        public void GivenWeaponArmorAndReplacementBow_WhenLoadoutIsEvaluated_ThenStatsAndAttackRangeCombine()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            IItemTemplate sword = CatalogFind.Item(catalog, "iron_sword");
            IItemTemplate vest = CatalogFind.Item(catalog, "chain_vest");
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            party.TryAddItem(sword);
            party.TryAddItem(vest);
            party.TryAddItem(bow);

            // When
            var swordEquip = party.TryEquip(rowan, sword);
            var vestEquip = party.TryEquip(rowan, vest);
            var bowEquip = party.TryEquip(rowan, bow);
            EvaluatedLoadout build = party.Evaluate(rowan);

            // Then
            Assert.IsTrue(swordEquip.IsCompatible, swordEquip.Reason);
            Assert.IsTrue(vestEquip.IsCompatible, vestEquip.Reason);
            Assert.IsTrue(bowEquip.IsCompatible, bowEquip.Reason);
            Assert.AreEqual("oak_bow", party.EquippedItem(rowan, EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual("chain_vest", party.EquippedItem(rowan, EquipmentSlot.Armor)?.Id);
            Assert.AreEqual(rowan.Power, build.Power);
            Assert.AreEqual(rowan.Speed + 1, build.Speed);
            Assert.AreEqual(rowan.Toughness + 1, build.Toughness);
            Assert.AreEqual(rowan.Armor + 1, build.Armor);
            Assert.AreEqual(5, build.AttackRange);
        }

        [Test]
        public void GivenHealthPotion_WhenEquippedToCharacter_ThenEquipIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            party.TryAddItem(potion);

            // When
            var result = party.TryEquip(rowan, potion);

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.IsNull(party.EquippedItem(rowan, EquipmentSlot.Weapon));
            Assert.IsTrue(party.ContainsInInventory(potion));
        }

        [Test]
        public void GivenAbilityOrbTemplate_WhenCreated_ThenAbilityOrbAndSupportOrbsArePrepared()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate orb = CatalogFind.Item(catalog, "orb_fireball");

            // When
            Item item = orb.Create();

            // Then
            Assert.AreEqual(ItemKind.AbilityOrb, item.Kind);
            Assert.AreEqual(ItemSlot.Ability, item.ItemSlot);
            Assert.AreEqual("s3_fireball", item.GrantedAbility.Id);
            Assert.AreEqual(4, item.MaxLinkedSupportOrbs);
            Assert.IsFalse(item.CanEquipToEquipmentSlot);
            Assert.AreEqual(ItemKind.AbilityOrb, CatalogFind.Item(catalog, "orb_fireball").Kind);
        }

        [Test]
        public void GivenSupportOrbTemplate_WhenCreated_ThenAddedVerbUsesSharedEffectTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate support = CatalogFind.Item(catalog, "support_burning");

            // When
            Item item = support.Create();

            // Then
            Assert.AreEqual(ItemKind.SupportOrb, item.Kind);
            Assert.AreEqual(ItemSlot.Support, item.ItemSlot);
            Assert.AreEqual(1, item.Perk.Effects.Count);
            Assert.AreEqual("burn", item.Perk.Effects[0].Condition.Id);
            Assert.AreEqual(ItemKind.SupportOrb, CatalogFind.Item(catalog, "support_burning").Kind);
        }

        [Test]
        public void GivenGrantedAbilityItem_WhenSupportItemIsLinked_ThenTheSupportOrbIsLinked()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            IItemTemplate fireballTemplate = CatalogFind.Item(catalog, "orb_fireball");
            IItemTemplate burningTemplate = CatalogFind.Item(catalog, "support_burning");
            party.TryAddItem(fireballTemplate);
            party.TryAddItem(burningTemplate);

            // When
            var granted = party.TryEquipAbilityOrb(alden, fireballTemplate);
            var linked = party.TryLinkSupport(alden, fireballTemplate, burningTemplate);
            Item fireball = party.AbilityItems(alden)[0];

            // Then
            Assert.IsTrue(granted.IsCompatible, granted.Reason);
            Assert.IsTrue(linked.IsCompatible, linked.Reason);
            Assert.AreEqual(1, fireball.LinkedSupports.Count);
            Assert.AreEqual(burningTemplate.Id, fireball.LinkedSupports[0].TemplateId);
            Assert.AreEqual(1, fireball.CreateSnapshot().LinkedSupportCount);
        }

        [Test]
        public void GivenFourGrantedAbilityItems_WhenAFifthIsGranted_ThenGrantIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            party.TryAddItem(CatalogFind.Item(catalog, "orb_fireball"));
            party.TryAddItem(CatalogFind.Item(catalog, "orb_frost_nova"));
            party.TryAddItem(CatalogFind.Item(catalog, "orb_heavy_strike"));
            party.TryAddItem(CatalogFind.Item(catalog, "orb_challenge"));
            party.TryAddItem(CatalogFind.Item(catalog, "orb_healing_light"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_fireball"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_frost_nova"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_heavy_strike"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_challenge"));

            // When
            var result = party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_healing_light"));

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.AreEqual(4, party.AbilityItems(alden).Count);
        }

        [Test]
        public void GivenPassiveOrbTemplate_WhenCreated_ThenPassiveSlotIsPrepared()
        {
            // Given
            var catalog = new GameCatalog();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            IItemTemplate vitality = CatalogFind.Item(catalog, "passive_vitality");
            party.TryAddItem(vitality);

            // When
            Item item = vitality.Create();
            var assigned = party.TryEquipPassiveOrb(rowan, vitality);

            // Then
            Assert.AreEqual(ItemKind.PassiveOrb, item.Kind);
            Assert.AreEqual(ItemSlot.Passive, item.ItemSlot);
            Assert.AreEqual("passive_vitality", item.GrantedCondition.Id);
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            Assert.AreEqual(1, party.PassiveItems(rowan).Count);
            Assert.IsTrue(CatalogFind.Item(catalog, "passive_vitality") != null);
            Assert.AreEqual(ItemKind.PassiveOrb, CatalogFind.Item(catalog, "passive_vitality").Kind);
        }

        [Test]
        public void GivenPartySandbox_WhenInspected_ThenEquipmentConsumablesAndPassiveOrbsStayOnCurrentFlows()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var loadout = StartingPartyFixture.CreateOutfitted(catalog);
            var build = loadout.Evaluate(CatalogFind.Character(catalog, "rowan"));

            // Then
            Assert.AreEqual("war_hammer", loadout.EquippedItem(CatalogFind.Character(catalog, "rowan"), EquipmentSlot.Weapon)?.Id);
            Assert.AreEqual("chain_vest", loadout.EquippedItem(CatalogFind.Character(catalog, "rowan"), EquipmentSlot.Armor)?.Id);
            Assert.GreaterOrEqual(loadout.EquipmentCount(CatalogFind.Item(catalog, "health_potion")), 1);
            Assert.IsTrue(build.PassiveOrbs.Contains(CatalogFind.Item(catalog, "passive_vitality")));
            Assert.IsTrue(CatalogFind.Item(catalog, "orb_heavy_strike") != null);
            Assert.Greater(loadout.CharacterOrbs(CatalogFind.Character(catalog, "rowan")).AbilityOrbs.Count, 0);
            Assert.IsNotNull(CatalogFind.Item(catalog, "serrated_blade").PerkEffect);
        }

        [Test]
        public void GivenItemTemplates_WhenCatalogIsRebuiltFromTemplates_ThenBulwarkDurationAndSerratedEffectSurvive()
        {
            // Given
            var source = new GameCatalog();

            // When
            GameCatalog catalog = GameCatalog.FromTemplates(source.CreateTemplateSet());
            Item plate = CatalogFind.Item(catalog, "bulwark_plate").Create();
            Item blade = CatalogFind.Item(catalog, "serrated_blade").Create();

            // Then
            Assert.AreEqual(1, plate.Perk.Duration);
            Assert.AreEqual("bleed", blade.Perk.Effects[0].Condition.Id);
            Assert.AreEqual(5, CatalogFind.Item(catalog, "oak_bow").Range);
        }
    }
}
