using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Catalog
{
    public class CombatTemplateTests
    {
        [Test]
        public void GivenCharacterTemplate_WhenCreatedTwice_ThenInstancesAreIndependent()
        {
            // Given
            var catalog = new GameCatalog();
            ICharacterTemplate template = CatalogFind.Character(catalog, "rowan");
            CharacterSpawn firstSpawn = CreateSpawn(1, "party", catalog);
            CharacterSpawn secondSpawn = CreateSpawn(2, "party", catalog);

            // When
            Character first = template.Create(firstSpawn);
            Character second = template.Create(secondSpawn);
            first.SetHealth(1);

            // Then
            Assert.AreNotSame(first, second);
            Assert.AreEqual(1, first.Health);
            Assert.AreEqual(second.MaxHealth, second.Health);
            Assert.AreEqual(template.Toughness, second.Toughness);
        }

        [Test]
        public void GivenCharacterInstance_WhenMutated_ThenTemplateStatsStayUnchanged()
        {
            // Given
            var catalog = new GameCatalog();
            ICharacterTemplate template = CatalogFind.Character(catalog, "bruiser");
            int templateHp = template.BaseHealth;
            int templatePower = template.Power;
            Character character = template.Create(CreateSpawn(7, "enemy", catalog));

            // When
            character.SetHealth(0);
            character.SetCell(new CellCoord(2, -1));

            // Then
            Assert.AreEqual(templateHp, template.BaseHealth);
            Assert.AreEqual(templatePower, template.Power);
            Assert.AreEqual(0, character.Health);
            Assert.IsFalse(character.IsAlive);
            Assert.AreEqual(2, character.Cell.x);
        }

        [Test]
        public void GivenAbilityTemplate_WhenCreatedTwice_ThenCooldownMutationDoesNotChangeTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IAbilityTemplate template = CatalogFind.Ability(catalog, "attack");
            int templateCooldown = template.Cooldown;
            int templateRange = template.Range;

            // When
            Ability first = template.Create();
            Ability second = template.Create();
            first.SetRemainingCooldown(3);
            first.SetRange(9);

            // Then
            Assert.AreNotSame(first, second);
            Assert.AreEqual(3, first.RemainingCooldown);
            Assert.AreEqual(0, second.RemainingCooldown);
            Assert.AreEqual(templateRange, second.Range);
            Assert.AreEqual(templateCooldown, template.Cooldown);
            Assert.AreEqual(templateRange, template.Range);
        }

        [Test]
        public void GivenItemTemplate_WhenCreatedTwice_ThenStackMutationDoesNotChangeTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate template = CatalogFind.Item(catalog, "health_potion");
            bool templateConsumable = template.IsConsumable;

            // When
            Item first = template.Create();
            Item second = template.Create();
            first.SetStackCount(4);

            // Then
            Assert.AreNotSame(first, second);
            Assert.AreEqual(4, first.StackCount);
            Assert.AreEqual(1, second.StackCount);
            Assert.AreEqual(templateConsumable, template.IsConsumable);
            Assert.IsTrue(template.IsConsumable);
        }

        [Test]
        public void GivenConditionTemplate_WhenCreatedTwice_ThenDurationMutationDoesNotChangeTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IConditionTemplate template = CatalogFind.Condition(catalog, "burn");
            int templateTick = template.TickDamage;

            // When
            Condition first = template.Create(2, 0, 11);
            Condition second = template.Create(2, 0, 12);
            first.SetDuration(0);
            first.SetStacks(3);

            // Then
            Assert.AreNotSame(first, second);
            Assert.AreEqual(0, first.Duration);
            Assert.AreEqual(3, first.Stacks);
            Assert.AreEqual(2, second.Duration);
            Assert.AreEqual(1, second.Stacks);
            Assert.AreEqual(templateTick, template.TickDamage);
            Assert.AreEqual(3, template.TickDamage);
        }

        [Test]
        public void GivenCatalogConditions_WhenLoaded_ThenHardcodedBehaviorLivesOnTemplates()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IConditionTemplate stun = CatalogFind.Condition(catalog, "stun");
            IConditionTemplate root = CatalogFind.Condition(catalog, "root");
            IConditionTemplate taunt = CatalogFind.Condition(catalog, "taunt");
            IConditionTemplate guard = CatalogFind.Condition(catalog, "guard");
            IConditionTemplate weaken = CatalogFind.Condition(catalog, "weaken");
            IConditionTemplate shield = CatalogFind.Condition(catalog, "shield");
            IConditionTemplate burn = CatalogFind.Condition(catalog, "burn");
            IConditionTemplate bleed = CatalogFind.Condition(catalog, "bleed");
            IConditionTemplate stealth = CatalogFind.Condition(catalog, "hide");

            // Then
            Assert.IsTrue(stun.PreventsActions);
            Assert.IsTrue(root.PreventsMovement);
            Assert.IsTrue(taunt.ForcesTarget);
            Assert.AreEqual(4, guard.ArmorBonus);
            Assert.IsTrue(weaken.ModifiesOutgoingDamage);
            Assert.AreEqual(0.75f, weaken.DamageMultiplier);
            Assert.IsTrue(shield.AbsorbsDamage);
            Assert.AreEqual(3, burn.TickDamage);
            Assert.IsTrue(bleed.CanStack);
            Assert.AreEqual("Hidden", stealth.Name);
            Assert.IsTrue(stealth.GrantsHide);
        }

        [Test]
        public void GivenTemplateLists_WhenCatalogIsBuilt_ThenLookupsReturnTheSameTemplates()
        {
            // Given
            var source = new GameCatalog();
            CatalogTemplateSet templates = source.CreateTemplateSet();

            // When
            GameCatalog catalog = GameCatalog.FromTemplates(templates);

            // Then
            Assert.IsTrue(CatalogFind.Character(catalog, "rowan") != null);
            Assert.IsTrue(CatalogFind.Character(catalog, "bruiser") != null);
            Assert.AreEqual("Attack", CatalogFind.Ability(catalog, "attack").Name);
            Assert.AreEqual("weapon", CatalogFind.Item(catalog, "iron_sword").Slot);
            Assert.AreEqual(1, CatalogFind.Item(catalog, "iron_sword").Range);
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, CatalogFind.Item(catalog, "serrated_blade").PerkKind);
            Assert.AreEqual(ConditionGrantTrigger.Always, CatalogFind.Condition(catalog, "passive_vitality").GrantTrigger);
            Assert.AreEqual(ConditionGrantKind.MaxHealth, CatalogFind.Condition(catalog, "passive_vitality").GrantKind);
            Assert.IsTrue(CatalogFind.Encounter(catalog, "ridge_watch").PartyMembers.Length == 4);
            Assert.IsTrue(CatalogFind.Character(catalog, "rowan") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "orb_fireball") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "support_increased_area") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "passive_vitality") != null);
            Assert.AreEqual(ItemKind.AbilityOrb, CatalogFind.Item(catalog, "orb_fireball").Kind);
        }

        [Test]
        public void GivenItemAndPassiveTemplates_WhenInspected_ThenCurrentAuthoredFieldsArePresent()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            IConditionTemplate bloodlust = CatalogFind.Condition(catalog, "bloodlust");
            IEncounterTemplate encounter = CatalogFind.Encounter(catalog, "ridge_watch");

            // Then
            Assert.AreEqual(5, bow.Range);
            Assert.AreEqual(EquipmentSlot.Weapon, bow.SlotKind);
            Assert.AreEqual(2, bloodlust.OnKillActionPoints);
            Assert.AreEqual("Ridge Watch", encounter.Name);
            Assert.Greater(encounter.VictoryEquipmentIds.Count, 0);
            Assert.Greater(encounter.DefeatEquipmentIds.Count, 0);
        }

        private static CharacterSpawn CreateSpawn(int uid, string team, GameCatalog catalog)
        {
            return new CharacterSpawn(
                uid,
                team,
                new CellCoord(0, 0),
                new CombatRules(),
                CatalogFind.Encounter(catalog, "ridge_watch"),
                new CombatRandom((min, max) => min),
                catalog);
        }
    }
}
