using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Tests.EditMode.Items
{
    public class ItemRuntimeTests
    {
        [Test]
        public void GivenIronSwordTemplate_WhenCreated_ThenWeaponSlotAndStatModifiersMatch()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate template = catalog.ItemTemplates["iron_sword"];

            // When
            Item item = template.Create();

            // Then
            Assert.AreEqual(ItemKind.Equipment, item.Kind);
            Assert.AreEqual(ItemSlot.Weapon, item.ItemSlot);
            Assert.AreEqual(EquipmentSlot.Weapon, item.SlotKind);
            Assert.AreEqual(1, item.Stats.Str);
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
            Item bow = catalog.ItemTemplates["oak_bow"].Create();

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
            Item potion = catalog.ItemTemplates["health_potion"].Create();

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
            Item potion = catalog.ItemTemplates["health_potion"].Create();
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
            Assert.AreEqual(1, catalog.ItemTemplates["health_potion"].Create().StackCount);
        }

        [Test]
        public void GivenIronSword_WhenConsumed_ThenUseIsRejected()
        {
            // Given
            Item sword = new GameCatalog().ItemTemplates["iron_sword"].Create();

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
            Item blade = catalog.ItemTemplates["serrated_blade"].Create();
            ItemDefinition definition = catalog.ItemTemplates["serrated_blade"].Definition;

            // Then
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, blade.PerkKind);
            Assert.AreEqual("Serrated", blade.Perk.Name);
            Assert.AreEqual(1, blade.Perk.Effects.Count);
            Assert.AreSame(definition.PerkEffect, blade.Perk.Effects[0]);
            Assert.AreEqual(EffectKind.Status, blade.Perk.Effects[0].Kind);
            Assert.AreEqual("bleed", blade.Perk.Effects[0].StatusId);
            Assert.AreEqual(3, blade.Perk.Effects[0].Duration);
            Assert.IsTrue(catalog.EffectTemplates.ContainsKey("serrated_blade:perk"));
            Assert.AreSame(catalog.EffectTemplates["serrated_blade:perk"], definition.PerkEffect);
            Assert.AreEqual(1, blade.GetTriggeredEffects(EffectTrigger.OnAbilityHit).Count);
            Assert.AreEqual(0, blade.GetTriggeredEffects(EffectTrigger.OnItemUse).Count);
        }

        [Test]
        public void GivenSerratedBladePerk_WhenAbilityTagsAreChecked_ThenOnlyMeleeAbilitiesMatch()
        {
            // Given
            var catalog = new GameCatalog();
            Item blade = catalog.ItemTemplates["serrated_blade"].Create();
            Ability melee = catalog.AbilityTemplates["cleave"].Create();
            Ability heal = catalog.AbilityTemplates["s3_healing_light"].Create();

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
            Item pendant = catalog.ItemTemplates["pendant_mercy"].Create();

            // Then
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, pendant.PerkKind);
            Assert.AreEqual("Mercy", pendant.Perk.Name);
            Assert.AreEqual("shield", pendant.Perk.Effects[0].StatusId);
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
            Item plate = catalog.ItemTemplates["bulwark_plate"].Create();
            ItemDef authored = catalog.Items["bulwark_plate"];

            // Then
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, plate.PerkKind);
            Assert.AreEqual("Bulwark", plate.Perk.Name);
            Assert.AreEqual(1, plate.Perk.Duration);
            Assert.AreEqual(0, plate.Perk.Effects.Count);
            Assert.IsNull(authored.perk.addEffect);
            Assert.AreEqual(4, plate.Stats.MaxHp);
            Assert.AreEqual(2, plate.Stats.Armor);
        }

        [Test]
        public void GivenHunterEdge_WhenCreated_ThenBonusVsControlledMultiplierIsAuthored()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            Item edge = catalog.ItemTemplates["hunter_edge"].Create();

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
            Item axe = catalog.ItemTemplates["executioner_axe"].Create();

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
            Item mail = catalog.ItemTemplates["aegis_mail"].Create();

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
            Item band = catalog.ItemTemplates["focus_band"].Create();
            var afterHeal = band.GetTriggeredEffects(EffectTrigger.OnAfterHeal);

            // Then
            Assert.AreEqual(EquipmentPerkKind.AfterHealBonus, band.PerkKind);
            Assert.AreEqual(3, band.Perk.Amount);
            Assert.AreEqual(1, band.Perk.ActionPoints);
            Assert.AreEqual(2, afterHeal.Count);
            Assert.AreEqual(EffectKind.Heal, afterHeal[0].Kind);
            Assert.AreEqual(3, afterHeal[0].Amount);
            Assert.AreEqual(EffectKind.GainAP, afterHeal[1].Kind);
            Assert.AreEqual(1, afterHeal[1].Amount);
            Assert.IsTrue(catalog.EffectTemplates.ContainsKey("focus_band:after-heal"));
            Assert.IsTrue(catalog.EffectTemplates.ContainsKey("focus_band:after-heal-ap"));
            Assert.AreEqual(0, band.GetTriggeredEffects(EffectTrigger.OnAbilityHit).Count);
        }

        [Test]
        public void GivenItemInstance_WhenStackChanges_ThenTemplateStatsStayUnchanged()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate template = catalog.ItemTemplates["iron_sword"];
            int templateStr = template.Definition.Str;
            Item item = template.Create();

            // When
            item.SetStackCount(0);

            // Then
            Assert.AreEqual(0, item.StackCount);
            Assert.AreEqual(templateStr, template.Definition.Str);
            Assert.AreEqual(1, template.Create().Stats.Str);
        }

        [Test]
        public void GivenEmptyItemSlots_WhenWeaponAndArmorAreEquipped_ThenStatsAndAttackRangeCombine()
        {
            // Given
            var catalog = new GameCatalog();
            var slots = new ItemSlots();
            Item sword = catalog.ItemTemplates["iron_sword"].Create();
            Item vest = catalog.ItemTemplates["chain_vest"].Create();
            Item bow = catalog.ItemTemplates["oak_bow"].Create();

            // When
            var swordEquip = slots.TryEquip(sword, out var firstPrevious);
            var vestEquip = slots.TryEquip(vest, out var armorPrevious);
            var bowEquip = slots.TryEquip(bow, out var replacedWeapon);
            ItemStatModifiers stats = slots.SumStats();

            // Then
            Assert.IsTrue(swordEquip.IsCompatible, swordEquip.Reason);
            Assert.IsTrue(vestEquip.IsCompatible, vestEquip.Reason);
            Assert.IsTrue(bowEquip.IsCompatible, bowEquip.Reason);
            Assert.IsNull(firstPrevious);
            Assert.IsNull(armorPrevious);
            Assert.AreSame(sword, replacedWeapon);
            Assert.AreSame(bow, slots.Weapon);
            Assert.AreSame(vest, slots.Armor);
            Assert.AreEqual(0, stats.Str);
            Assert.AreEqual(1, stats.Dex);
            Assert.AreEqual(1, stats.Con);
            Assert.AreEqual(1, stats.Armor);
            Assert.AreEqual(5, slots.ResolveAttackRange(1));
        }

        [Test]
        public void GivenHealthPotion_WhenEquippedToItemSlots_ThenEquipIsRejected()
        {
            // Given
            var slots = new ItemSlots();
            Item potion = new GameCatalog().ItemTemplates["health_potion"].Create();

            // When
            var result = slots.TryEquip(potion, out var previous);

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.IsNull(previous);
            Assert.IsNull(slots.Weapon);
        }

        [Test]
        public void GivenAbilityOrbDefinition_WhenConvertedToItem_ThenAbilityGrantAndSupportSocketsArePrepared()
        {
            // Given
            var catalog = new GameCatalog();
            AbilityOrbDef orb = catalog.AbilityOrbs["orb_fireball"];

            // When
            ItemDefinition definition = ItemDefinition.FromAbilityOrb(orb);
            Item item = definition.Create();

            // Then
            Assert.AreEqual(ItemKind.AbilityGrant, item.Kind);
            Assert.AreEqual(ItemSlot.Ability, item.ItemSlot);
            Assert.AreEqual("s3_fireball", item.GrantedAbilityId);
            Assert.AreEqual(4, item.MaxSupportSockets);
            Assert.IsFalse(item.CanEquipToEquipmentSlot);
            Assert.IsTrue(catalog.AbilityOrbs.ContainsKey("orb_fireball"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("orb_fireball"));
            Assert.AreEqual(ItemKind.AbilityGrant, catalog.ItemTemplates["orb_fireball"].Definition.Kind);
            Assert.IsFalse(catalog.Items.ContainsKey("orb_fireball"));
        }

        [Test]
        public void GivenSupportOrbDefinition_WhenConvertedToItem_ThenAddedVerbUsesSharedEffectTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            SupportOrbDef support = catalog.SupportOrbs["support_burning"];

            // When
            Item item = ItemDefinition.FromSupportOrb(support).Create();

            // Then
            Assert.AreEqual(ItemKind.SupportSocket, item.Kind);
            Assert.AreEqual(ItemSlot.Support, item.ItemSlot);
            Assert.AreEqual(1, item.Perk.Effects.Count);
            Assert.AreEqual("burn", item.Perk.Effects[0].StatusId);
            Assert.IsTrue(catalog.SupportOrbs.ContainsKey("support_burning"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("support_burning"));
            Assert.AreEqual(ItemKind.SupportSocket, catalog.ItemTemplates["support_burning"].Definition.Kind);
            Assert.IsFalse(catalog.Items.ContainsKey("support_burning"));
        }

        [Test]
        public void GivenGrantedAbilityItem_WhenSupportItemIsLinked_ThenSocketHoldsTheSupport()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = new AbilityGrantLoadout();
            Item fireball = ItemDefinition.FromAbilityOrb(catalog.AbilityOrbs["orb_fireball"]).Create();
            Item burning = ItemDefinition.FromSupportOrb(catalog.SupportOrbs["support_burning"]).Create();

            // When
            var granted = loadout.TryGrant(fireball);
            var linked = loadout.TryLinkSupport("orb_fireball", burning);

            // Then
            Assert.IsTrue(granted.IsCompatible, granted.Reason);
            Assert.IsTrue(linked.IsCompatible, linked.Reason);
            Assert.AreEqual(1, fireball.LinkedSupports.Count);
            Assert.AreSame(burning, fireball.LinkedSupports[0]);
            Assert.AreEqual(1, fireball.CreateSnapshot().LinkedSupportCount);
        }

        [Test]
        public void GivenFourGrantedAbilityItems_WhenAFifthIsGranted_ThenGrantIsRejected()
        {
            // Given
            var catalog = new GameCatalog();
            var loadout = new AbilityGrantLoadout();
            loadout.TryGrant(ItemDefinition.FromAbilityOrb(catalog.AbilityOrbs["orb_fireball"]).Create());
            loadout.TryGrant(ItemDefinition.FromAbilityOrb(catalog.AbilityOrbs["orb_frost_nova"]).Create());
            loadout.TryGrant(ItemDefinition.FromAbilityOrb(catalog.AbilityOrbs["orb_heavy_strike"]).Create());
            loadout.TryGrant(ItemDefinition.FromAbilityOrb(catalog.AbilityOrbs["orb_challenge"]).Create());
            Item extra = ItemDefinition.FromAbilityOrb(catalog.AbilityOrbs["orb_healing_light"]).Create();

            // When
            var result = loadout.TryGrant(extra);

            // Then
            Assert.IsFalse(result.IsCompatible);
            Assert.AreEqual(4, loadout.AbilityItems.Count);
        }

        [Test]
        public void GivenPassiveOrbDefinition_WhenConvertedToItem_ThenPassiveSlotIsPrepared()
        {
            // Given
            var catalog = new GameCatalog();
            PassiveDef vitality = catalog.Passives["passive_vitality"];
            var loadout = new PassiveItemLoadout();

            // When
            Item item = ItemDefinition.FromPassiveOrb(vitality).Create();
            var assigned = loadout.TryAssign(item);

            // Then
            Assert.AreEqual(ItemKind.PassiveOrb, item.Kind);
            Assert.AreEqual(ItemSlot.Passive, item.ItemSlot);
            Assert.AreEqual("passive_vitality", item.PassiveId);
            Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
            Assert.AreEqual(1, loadout.PassiveItems.Count);
            Assert.IsTrue(catalog.Passives.ContainsKey("passive_vitality"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("passive_vitality"));
            Assert.AreEqual(ItemKind.PassiveOrb, catalog.ItemTemplates["passive_vitality"].Definition.Kind);
            Assert.IsFalse(catalog.Items.ContainsKey("passive_vitality"));
        }

        [Test]
        public void GivenPartyLoadoutSandbox_WhenInspected_ThenEquipmentConsumablesAndPassiveOrbsStayOnCurrentFlows()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            var loadout = PartyLoadout.CreateSandbox(catalog);
            var build = loadout.Evaluate("brakka_s4");

            // Then
            Assert.AreEqual("iron_sword", loadout.EquippedItemId("brakka_s4", EquipmentSlot.Weapon));
            Assert.AreEqual("chain_vest", loadout.EquippedItemId("brakka_s4", EquipmentSlot.Armor));
            Assert.GreaterOrEqual(loadout.EquipmentCount("health_potion"), 1);
            Assert.IsTrue(build.PassiveOrbIds.Contains("passive_vitality"));
            Assert.IsTrue(catalog.AbilityOrbs.ContainsKey("orb_heavy_strike"));
            Assert.Greater(loadout.Orbs.Character("brakka_s4").AbilityOrbs.Count, 0);
            Assert.IsTrue(catalog.Items["serrated_blade"].perk.addEffect != null);
        }

        [Test]
        public void GivenItemTemplates_WhenCatalogIsRebuiltFromTemplates_ThenBulwarkDurationAndSerratedEffectSurvive()
        {
            // Given
            var source = new GameCatalog();

            // When
            GameCatalog catalog = GameCatalog.FromTemplates(source.CreateTemplateSet());
            Item plate = catalog.ItemTemplates["bulwark_plate"].Create();
            Item blade = catalog.ItemTemplates["serrated_blade"].Create();

            // Then
            Assert.AreEqual(1, plate.Perk.Duration);
            Assert.AreEqual("bleed", blade.Perk.Effects[0].StatusId);
            Assert.AreEqual(5, catalog.ItemTemplates["oak_bow"].Definition.Range);
        }
    }
}
