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
            IActorTemplate template = catalog.ActorTemplates["brakka_s2"];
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
            Assert.AreEqual(template.Definition.Con, second.Con);
        }

        [Test]
        public void GivenActorInstance_WhenMutated_ThenTemplateStatsStayUnchanged()
        {
            // Given
            var catalog = new GameCatalog();
            IActorTemplate template = catalog.ActorTemplates["grunt"];
            int templateHp = template.Definition.BaseHp;
            int templateStr = template.Definition.Str;
            Actor actor = template.Create(CreateSpawn(7, "enemy", catalog));

            // When
            actor.SetHp(0);
            actor.SetCell(new HexCoord(2, -1));

            // Then
            Assert.AreEqual(templateHp, template.Definition.BaseHp);
            Assert.AreEqual(templateStr, template.Definition.Str);
            Assert.AreEqual(0, actor.Hp);
            Assert.IsFalse(actor.IsAlive);
            Assert.AreEqual(2, actor.Cell.q);
        }

        [Test]
        public void GivenAbilityTemplate_WhenCreatedTwice_ThenCooldownMutationDoesNotChangeTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IAbilityTemplate template = catalog.AbilityTemplates["attack"];
            int templateCooldown = template.Definition.Cooldown;
            int templateRange = template.Definition.Range;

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
            Assert.AreEqual(templateCooldown, template.Definition.Cooldown);
            Assert.AreEqual(templateRange, template.Definition.Range);
        }

        [Test]
        public void GivenItemTemplate_WhenCreatedTwice_ThenStackMutationDoesNotChangeTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IItemTemplate template = catalog.ItemTemplates["health_potion"];
            bool templateConsumable = template.Definition.IsConsumable;

            // When
            Item first = template.Create();
            Item second = template.Create();
            first.SetStackCount(4);

            // Then
            Assert.AreNotSame(first, second);
            Assert.AreEqual(4, first.StackCount);
            Assert.AreEqual(1, second.StackCount);
            Assert.AreEqual(templateConsumable, template.Definition.IsConsumable);
            Assert.IsTrue(template.Definition.IsConsumable);
        }

        [Test]
        public void GivenStatusTemplate_WhenCreatedTwice_ThenDurationMutationDoesNotChangeTemplate()
        {
            // Given
            var catalog = new GameCatalog();
            IStatusTemplate template = catalog.StatusTemplates["burn"];
            int templateTick = template.Definition.TickDamage;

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
            Assert.AreEqual(templateTick, template.Definition.TickDamage);
            Assert.AreEqual(3, template.Definition.TickDamage);
        }

        [Test]
        public void GivenCatalogStatuses_WhenLoaded_ThenHardcodedBehaviorLivesOnDefinitions()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            StatusDefinition stun = catalog.StatusTemplates["stun"].Definition;
            StatusDefinition root = catalog.StatusTemplates["root"].Definition;
            StatusDefinition taunt = catalog.StatusTemplates["taunt"].Definition;
            StatusDefinition guard = catalog.StatusTemplates["guard"].Definition;
            StatusDefinition weaken = catalog.StatusTemplates["weaken"].Definition;
            StatusDefinition shield = catalog.StatusTemplates["shield"].Definition;
            StatusDefinition burn = catalog.StatusTemplates["burn"].Definition;
            StatusDefinition bleed = catalog.StatusTemplates["bleed"].Definition;
            StatusDefinition stealth = catalog.StatusTemplates["stealth"].Definition;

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
            Assert.IsTrue(catalog.ActorTemplates.ContainsKey("brakka_s1"));
            Assert.IsTrue(catalog.ActorTemplates.ContainsKey("grunt"));
            Assert.AreEqual("Attack", catalog.AbilityTemplates["attack"].Definition.Name);
            Assert.AreEqual("weapon", catalog.ItemTemplates["iron_sword"].Definition.Slot);
            Assert.AreEqual(1, catalog.ItemTemplates["iron_sword"].Definition.Range);
            Assert.AreEqual(EquipmentPerkKind.AbilityMod, catalog.ItemTemplates["serrated_blade"].Definition.PerkKind);
            Assert.AreEqual(PassiveTrigger.Always, catalog.PassiveTemplates["passive_vitality"].Definition.Trigger);
            Assert.AreEqual(PassiveEffectKind.MaxHealth, catalog.PassiveTemplates["passive_vitality"].Definition.Effect);
            Assert.IsTrue(catalog.EncounterTemplates["slice1"].Definition.Heroes.Length == 2);
            Assert.IsTrue(catalog.Heroes.ContainsKey("brakka_s4"));
            Assert.IsTrue(catalog.AbilityOrbs.ContainsKey("orb_fireball"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("orb_fireball"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("support_increased_area"));
            Assert.IsTrue(catalog.ItemTemplates.ContainsKey("passive_vitality"));
            Assert.IsFalse(catalog.Items.ContainsKey("orb_fireball"));
        }

        [Test]
        public void GivenItemAndPassiveTemplates_WhenInspected_ThenCurrentAuthoredFieldsArePresent()
        {
            // Given
            var catalog = new GameCatalog();

            // When
            ItemDefinition bow = catalog.ItemTemplates["oak_bow"].Definition;
            PassiveDefinition bloodlust = catalog.PassiveTemplates["bloodlust"].Definition;
            EncounterDefinition slice4 = catalog.EncounterTemplates["slice4"].Definition;

            // Then
            Assert.AreEqual(5, bow.Range);
            Assert.AreEqual(EquipmentSlot.Weapon, bow.SlotKind);
            Assert.AreEqual(2, bloodlust.OnKillActionPoints);
            Assert.IsTrue(slice4.Builds);
            Assert.IsTrue(catalog.Encounters.ContainsKey("slice1"));
        }

        private static ActorSpawn CreateSpawn(int uid, string team, GameCatalog catalog)
        {
            return new ActorSpawn(
                uid,
                team,
                new HexCoord(0, 0),
                new CombatRules(),
                catalog.EncounterTemplates["slice1"].Definition,
                new CombatRandom((min, max) => min),
                catalog);
        }
    }
}
