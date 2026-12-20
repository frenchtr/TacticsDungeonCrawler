using NUnit.Framework;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Tests.EditMode.Templates
{
    public class CombatTemplateTests
    {
        [Test]
        public void GivenActorTemplate_WhenCreatedTwice_ThenInstancesAreIndependent()
        {
            // Given
            var catalog = new GameCatalog();
            IActorTemplate template = CatalogFind.Actor(catalog, "brakka_s2");
            ActorSpawn firstSpawn = CreateSpawn(1, "hero", catalog);
            ActorSpawn secondSpawn = CreateSpawn(2, "hero", catalog);

            // When
            Actor first = template.Create(firstSpawn);
            Actor second = template.Create(secondSpawn);
            first.SetHp(1);

            // Then
            Assert.AreNotSame(first, second);
            Assert.AreEqual(1, first.Hp);
            Assert.AreEqual(second.MaxHp, second.Hp);
            Assert.AreEqual(template.Con, second.Con);
        }

        [Test]
        public void GivenActorInstance_WhenMutated_ThenTemplateStatsStayUnchanged()
        {
            // Given
            var catalog = new GameCatalog();
            IActorTemplate template = CatalogFind.Actor(catalog, "grunt");
            int templateHp = template.BaseHp;
            int templateStr = template.Str;
            Actor actor = template.Create(CreateSpawn(7, "enemy", catalog));

            // When
            actor.SetHp(0);
            actor.SetCell(new HexCoord(2, -1));

            // Then
            Assert.AreEqual(templateHp, template.BaseHp);
            Assert.AreEqual(templateStr, template.Str);
            Assert.AreEqual(0, actor.Hp);
            Assert.IsFalse(actor.IsAlive);
            Assert.AreEqual(2, actor.Cell.q);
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
        public void GivenStatusTemplate_WhenCreatedTwice_ThenDurationMutationDoesNotChangeTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IStatusTemplate template = CatalogFind.Status(catalog, "burn");
            int templateTick = template.TickDamage;

            // When
            Status first = template.Create(2, 0, 11);
            Status second = template.Create(2, 0, 12);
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
        public void GivenCatalogStatuses_WhenLoaded_ThenHardcodedBehaviorLivesOnTemplates()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IStatusTemplate stun = CatalogFind.Status(catalog, "stun");
            IStatusTemplate root = CatalogFind.Status(catalog, "root");
            IStatusTemplate taunt = CatalogFind.Status(catalog, "taunt");
            IStatusTemplate guard = CatalogFind.Status(catalog, "guard");
            IStatusTemplate weaken = CatalogFind.Status(catalog, "weaken");
            IStatusTemplate shield = CatalogFind.Status(catalog, "shield");
            IStatusTemplate burn = CatalogFind.Status(catalog, "burn");
            IStatusTemplate bleed = CatalogFind.Status(catalog, "bleed");
            IStatusTemplate stealth = CatalogFind.Status(catalog, "stealth");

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
            Assert.IsTrue(stealth.GrantsStealth);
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
            Assert.IsTrue(CatalogFind.Actor(catalog, "brakka_s1") != null);
            Assert.IsTrue(CatalogFind.Actor(catalog, "grunt") != null);
            Assert.AreEqual("Attack", CatalogFind.Ability(catalog, "attack").Name);
            Assert.AreEqual("weapon", CatalogFind.Item(catalog, "iron_sword").Slot);
            Assert.AreEqual(1, CatalogFind.Item(catalog, "iron_sword").Range);
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, CatalogFind.Item(catalog, "serrated_blade").PerkKind);
            Assert.AreEqual(PassiveTrigger.Always, CatalogFind.Passive(catalog, "passive_vitality").Trigger);
            Assert.AreEqual(PassiveEffectKind.MaxHealth, CatalogFind.Passive(catalog, "passive_vitality").Effect);
            Assert.IsTrue(CatalogFind.Encounter(catalog, "slice1").Heroes.Length == 2);
            Assert.IsTrue(CatalogFind.Actor(catalog, "brakka_s4") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "orb_fireball") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "support_increased_area") != null);
            Assert.IsTrue(CatalogFind.Item(catalog, "passive_vitality") != null);
            Assert.AreEqual(ItemKind.AbilityGrant, CatalogFind.Item(catalog, "orb_fireball").Kind);
        }

        [Test]
        public void GivenItemAndPassiveTemplates_WhenInspected_ThenCurrentAuthoredFieldsArePresent()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            IItemTemplate bow = CatalogFind.Item(catalog, "oak_bow");
            IPassiveTemplate bloodlust = CatalogFind.Passive(catalog, "bloodlust");
            IEncounterTemplate slice4 = CatalogFind.Encounter(catalog, "slice4");

            // Then
            Assert.AreEqual(5, bow.Range);
            Assert.AreEqual(EquipmentSlot.Weapon, bow.SlotKind);
            Assert.AreEqual(2, bloodlust.OnKillActionPoints);
            Assert.IsTrue(slice4.Builds);
            Assert.IsTrue(CatalogFind.Encounter(catalog, "slice1") != null);
        }

        private static ActorSpawn CreateSpawn(int uid, string team, GameCatalog catalog)
        {
            return new ActorSpawn(
                uid,
                team,
                new HexCoord(0, 0),
                new CombatRules(),
                CatalogFind.Encounter(catalog, "slice1"),
                new CombatRandom((min, max) => min),
                catalog);
        }
    }
}
