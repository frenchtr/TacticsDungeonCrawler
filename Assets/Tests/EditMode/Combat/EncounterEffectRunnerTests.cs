using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Tests.EditMode.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Combat
{
    public class EncounterEffectRunnerTests
    {
        private const string TeleportConsumableId = "test_blink_draught";
        private const string DamageConsumableId = "test_sting_draught";
        private const int DamageConsumableAmount = 8;

        [Test]
        public void GivenCombatEncounter_WhenConsumableIsUsed_ThenEffectsApplyAndTheItemIsSpent()
        {
            CombatFixture fixture = CombatFixture.Start();
            int uid = fixture.BeginPartyTurn();
            CharacterSnapshot before = fixture.World.Session.Snapshot(uid);
            fixture.World.SetHealth(uid, before.MaxHealth - 8);
            before = fixture.World.Session.Snapshot(uid);
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            int potionsBefore = fixture.Party.AvailableCount(potion);

            CombatCommandResult used = fixture.World.Session.Submit(CombatCommand.UseItem(uid, potion));

            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.Greater(fixture.World.Session.Snapshot(uid).Health, before.Health);
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(potion));
        }

        [Test]
        public void GivenOccupiedDestinationCell_WhenTeleportConsumableIsUsed_ThenGridOccupancyStaysUnchanged()
        {
            CombatFixture fixture = CombatFixture.StartWithTeleportConsumable();
            int uid = fixture.BeginPartyTurn();
            CharacterSnapshot enemy = fixture.World.EnemySnapshot("skirmish_bruiser");
            CellCoord origin = new CellCoord(4, 4);
            CellCoord occupied = new CellCoord(5, 4);
            fixture.World.Place(uid, origin);
            fixture.World.Place(enemy.Uid, occupied);
            fixture.World.Ready(uid);

            CompatibilityResult used = fixture.World.Session.TryUseConsumable(uid, fixture.TeleportConsumable, occupied);

            Assert.IsTrue(used.IsCompatible, used.Reason);
            Assert.AreEqual(origin, fixture.World.Session.Snapshot(uid).Cell);
            Assert.AreEqual(uid, fixture.World.Grid.Occupant(origin));
            Assert.AreEqual(enemy.Uid, fixture.World.Grid.Occupant(occupied));
        }

        [Test]
        public void GivenPartyCharacterWithGrantedCritChance_WhenDamageConsumableIsUsed_ThenGrantedConditionStateMakesTheDamageCritical()
        {
            CombatFixture fixture = CombatFixture.StartWithDamageConsumable();
            fixture.BeginPartyTurn();
            Character character = fixture.World.SelectActingPartyMember("nyx");
            fixture.World.Ready(character.Uid);
            Assert.Greater(character.CritChance, 0);
            if (character.Armor > 0)
            {
                character.TakeDamage(character.Armor);
            }

            CharacterSnapshot before = fixture.World.Session.Snapshot(character.Uid);
            Assert.AreEqual(0, before.Armor);
            int rawDamage = DamageConsumableAmount + before.DamageBonus;
            int criticalDamage = CombatRules.RoundHalfUp(rawDamage * 1.5f);

            CombatCommandResult used = fixture.World.Session.Submit(CombatCommand.UseItem(character.Uid, fixture.DamageConsumable));

            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.AreEqual(before.Health - criticalDamage, fixture.World.Session.Snapshot(character.Uid).Health);
        }

        [Test]
        public void GivenRenewalPartyMember_WhenCombatEncounterEnds_ThenEncounterEndGrantRestoresHealth()
        {
            CombatFixture fixture = CombatFixture.StartWithRenewalOnRowan();
            CharacterSnapshot warrior = fixture.World.PartySnapshot("rowan");
            fixture.World.SetHealth(warrior.Uid, warrior.MaxHealth - 10);
            int healthBefore = fixture.World.Session.Snapshot(warrior.Uid).Health;
            fixture.World.DefeatSide("enemy");

            bool ended = fixture.World.Session.CheckEnd();

            Assert.IsTrue(ended);
            Assert.Greater(fixture.World.Session.Snapshot(warrior.Uid).Health, healthBefore);
        }

        [Test]
        public void GivenEncounterEndGrants_WhenCombatEncounterFinishes_ThenResultIsVictoryOrDefeat()
        {
            CombatFixture victory = CombatFixture.StartWithRenewalOnRowan();
            CharacterSnapshot rowan = victory.World.PartySnapshot("rowan");
            victory.World.SetHealth(rowan.Uid, rowan.MaxHealth - 10);
            victory.World.DefeatSide("enemy");

            Assert.IsTrue(victory.World.Session.CheckEnd());
            Assert.AreEqual("Victory", victory.World.Session.EncounterSnapshot().Outcome.Title);

            CombatFixture defeat = CombatFixture.Start();
            defeat.World.DefeatSide("party");

            Assert.IsTrue(defeat.World.Session.CheckEnd());
            Assert.AreEqual("Defeat", defeat.World.Session.EncounterSnapshot().Outcome.Title);
        }

        [Test]
        public void GivenWoundedCharacterWithActionPoints_WhenHealthPotionIsUsed_ThenHealthRestoresActionPointIsSpentAndInventoryDrops()
        {
            CombatFixture fixture = CombatFixture.Start();
            int uid = fixture.BeginPartyTurn();
            CharacterSnapshot start = fixture.World.Session.Snapshot(uid);
            fixture.World.SetHealth(uid, start.MaxHealth - 8);
            CharacterSnapshot before = fixture.World.Session.Snapshot(uid);
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            int potionsBefore = fixture.Party.AvailableCount(potion);

            CombatCommandResult used = fixture.World.Session.Submit(CombatCommand.UseItem(uid, potion));
            CharacterSnapshot after = fixture.World.Session.Snapshot(uid);

            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.AreEqual(before.Health + 6, after.Health);
            Assert.AreEqual(before.Ap - 1, after.Ap);
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(potion));
        }

        [Test]
        public void GivenCatalogCombatConsumables_WhenEachIsUsed_ThenCurrentRestoreConditionOrActionPointResultStays()
        {
            this.AssertHealConsumable("greater_health_potion", 12);
            this.AssertHealConsumable("bandage", 4);
            this.AssertConditionConsumable("guard_tonic", "guard");
            this.AssertConditionConsumable("barrier_draught", "shield");
            this.AssertStaminaTonic();
        }

        [Test]
        public void GivenCharacterWithNoActionPoints_WhenHealthPotionIsUsed_ThenUseIsRejectedAndItemStays()
        {
            CombatFixture fixture = CombatFixture.Start();
            int uid = fixture.BeginPartyTurn();
            fixture.World.SetActionPoints(uid, 0);
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            int potionsBefore = fixture.Party.AvailableCount(potion);

            CombatCommandResult used = fixture.World.Session.Submit(CombatCommand.UseItem(uid, potion));

            Assert.IsFalse(used.IsOk);
            Assert.AreEqual(potionsBefore, fixture.Party.AvailableCount(potion));
        }

        [Test]
        public void GivenHealthPotionActionBarShortcut_WhenShortcutIsUsedInCombat_ThenHealthRestoresAndConsumableIsSpent()
        {
            CombatFixture fixture = CombatFixture.Start();
            int uid = fixture.BeginPartyTurn();
            CharacterSnapshot acting = fixture.World.Session.Snapshot(uid);
            fixture.World.SetHealth(uid, acting.MaxHealth - 8);
            int healthBefore = fixture.World.Session.Snapshot(uid).Health;
            IItemTemplate potion = CatalogFind.Item(fixture.Catalog, "health_potion");
            ICharacterTemplate template = CatalogFind.Character(fixture.Catalog, acting.TemplateId);
            if (!HasConsumableShortcut(fixture.Party, template, potion))
            {
                Assert.IsTrue(fixture.Party.TryPlaceActionBarItem(template, potion, -1).IsCompatible);
            }

            IItemTemplate shortcut = FirstConsumableShortcut(fixture.Party, template, potion);
            int potionsBefore = fixture.Party.AvailableCount(potion);
            CombatCommandResult used = fixture.World.Session.UseItem(uid, shortcut);

            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.Greater(fixture.World.Session.Snapshot(uid).Health, healthBefore);
            Assert.AreEqual(potionsBefore - 1, fixture.Party.AvailableCount(potion));
        }

        [Test]
        public void GivenRenewalPartyMemberBelowMaxHealth_WhenEncounterEndsInVictory_ThenHealthRestoresAndResultIsVictory()
        {
            CombatFixture fixture = CombatFixture.StartWithRenewalOnRowan();
            CharacterSnapshot warrior = fixture.World.PartySnapshot("rowan");
            fixture.World.SetHealth(warrior.Uid, warrior.MaxHealth - 10);
            int healthBefore = fixture.World.Session.Snapshot(warrior.Uid).Health;
            fixture.World.DefeatSide("enemy");

            fixture.World.Session.CheckEnd();

            Assert.AreEqual("Victory", fixture.World.Session.EncounterSnapshot().Outcome.Title);
            Assert.Greater(fixture.World.Session.Snapshot(warrior.Uid).Health, healthBefore);
        }

        [Test]
        public void GivenEveryPartyMemberKilled_WhenCombatEncounterEnds_ThenResultIsDefeat()
        {
            CombatFixture fixture = CombatFixture.Start();
            fixture.World.DefeatSide("party");

            bool ended = fixture.World.Session.CheckEnd();

            Assert.IsTrue(ended);
            Assert.AreEqual("Defeat", fixture.World.Session.EncounterSnapshot().Outcome.Title);
        }

        [Test]
        public void GivenAdventureOutfitBeat_WhenConsumableIsUsedOnSelectedPartyMember_ThenCarriedHealthUpdatesAndItemIsSpent()
        {
            GameCatalog catalog = new GameCatalog();
            GameSession session = StartOutfitBeat(catalog);
            ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            if (session.Party.AvailableCount(potion) <= 0)
            {
                Assert.IsTrue(session.Party.TryAddItem(potion).IsCompatible);
            }
            session.Party.RecordCarriedHealth(partyMember, 1);
            int potionsBefore = session.Party.AvailableCount(potion);

            CompatibilityResult used = session.TryUseOutfitConsumable(partyMember, potion);

            Assert.IsTrue(used.IsCompatible, used.Reason);
            Assert.AreEqual(potionsBefore - 1, session.Party.AvailableCount(potion));
            Assert.IsTrue(session.Party.TryGetCarriedHealth(partyMember, out int health));
            Assert.Greater(health, 1);
        }

        [Test]
        public void GivenCampsite_WhenConsumableIsUsedOnSelectedPartyMember_ThenCarriedHealthUpdatesWithNoActionPointCost()
        {
            GameCatalog catalog = new GameCatalog();
            GameSession session = ArriveAtCampsite(catalog);
            ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            session.Party.RecordCarriedHealth(partyMember, 1);
            int potionsBefore = session.Party.AvailableCount(potion);

            CompatibilityResult used = session.TryUseOutfitConsumable(partyMember, potion);

            Assert.IsTrue(used.IsCompatible, used.Reason);
            Assert.AreEqual(potionsBefore - 1, session.Party.AvailableCount(potion));
            Assert.IsTrue(session.Party.TryGetCarriedHealth(partyMember, out int health));
            Assert.Greater(health, 1);
        }

        [Test]
        public void GivenPrepareInTown_WhenConsumableUseIsRequested_ThenUseIsRefusedAndItemStays()
        {
            GameCatalog catalog = new GameCatalog();
            GameSession session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
            ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
            int potionsBefore = session.Party.AvailableCount(potion);

            CompatibilityResult used = session.TryUseOutfitConsumable(partyMember, potion);

            Assert.IsFalse(used.IsCompatible);
            Assert.AreEqual(potionsBefore, session.Party.AvailableCount(potion));
        }

        private static bool HasConsumableShortcut(PartyModel party, ICharacterTemplate partyMember, IItemTemplate item)
        {
            return FirstConsumableShortcut(party, partyMember, item) != null;
        }

        private static IItemTemplate FirstConsumableShortcut(PartyModel party, ICharacterTemplate partyMember, IItemTemplate item)
        {
            IReadOnlyList<ActionBarShortcut> slots = party.ActionBarSlots(partyMember);
            for (int i = 0; i < slots.Count; i++)
            {
                ActionBarShortcut slot = slots[i];
                if (slot != null && slot.Consumable != null && slot.Consumable.Id == item.Id)
                {
                    return slot.Consumable;
                }
            }

            return null;
        }

        private void AssertHealConsumable(string itemId, int amount)
        {
            CombatFixture fixture = CombatFixture.Start();
            int uid = fixture.BeginPartyTurn();
            CharacterSnapshot start = fixture.World.Session.Snapshot(uid);
            fixture.World.SetHealth(uid, start.MaxHealth - amount - 2);
            int healthBefore = fixture.World.Session.Snapshot(uid).Health;
            IItemTemplate item = CatalogFind.Item(fixture.Catalog, itemId);
            Assert.IsTrue(fixture.Party.TryAddItem(item).IsCompatible);

            CombatCommandResult used = fixture.World.Session.Submit(CombatCommand.UseItem(uid, item));

            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.AreEqual(healthBefore + amount, fixture.World.Session.Snapshot(uid).Health);
        }

        private void AssertConditionConsumable(string itemId, string conditionId)
        {
            CombatFixture fixture = CombatFixture.Start();
            int uid = fixture.BeginPartyTurn();
            IItemTemplate item = CatalogFind.Item(fixture.Catalog, itemId);
            Assert.IsTrue(fixture.Party.TryAddItem(item).IsCompatible);

            CombatCommandResult used = fixture.World.Session.Submit(CombatCommand.UseItem(uid, item));

            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.IsTrue(CombatTestWorld.HasCondition(fixture.World.Session.Snapshot(uid), conditionId));
        }

        private void AssertStaminaTonic()
        {
            CombatFixture fixture = CombatFixture.Start();
            int uid = fixture.BeginPartyTurn();
            fixture.World.SetActionPoints(uid, 3);
            IItemTemplate item = CatalogFind.Item(fixture.Catalog, "stamina_tonic");
            Assert.IsTrue(fixture.Party.TryAddItem(item).IsCompatible);

            CombatCommandResult used = fixture.World.Session.Submit(CombatCommand.UseItem(uid, item));

            Assert.IsTrue(used.IsOk, used.Reason);
            Assert.AreEqual(4, fixture.World.Session.Snapshot(uid).Ap);
        }

        private static GameSession StartOutfitBeat(GameCatalog catalog)
        {
            GameSession session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            session.TryTakeFromStash(potion);
            session.Embark();
            session.ChooseDoor(FirstSkirmishDoor(session));
            session.CompleteCombatEncounter(true);
            Assert.IsTrue(session.IsAwaitingOutfit);
            return session;
        }

        private static GameSession ArriveAtCampsite(GameCatalog catalog)
        {
            for (int seed = 1; seed <= 80; seed++)
            {
                System.Random random = new System.Random(seed);
                GameSession session = new GameSession(
                    catalog,
                    new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive)));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
                Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
                session.Embark();
                int campsiteDoor = FirstCampsiteDoorOrMissing(session);
                if (campsiteDoor >= 0)
                {
                    session.ChooseDoor(campsiteDoor);
                    Assert.IsNotNull(session.Adventure.CurrentCampsite);
                    return session;
                }
            }

            Assert.Fail("No seed offered a Campsite door.");
            return null;
        }

        private static int FirstSkirmishDoor(GameSession session)
        {
            for (int i = 0; i < session.Adventure.Doors.Count; i++)
            {
                if (session.Adventure.Doors[i].Kind == AdventureStopKind.Skirmish)
                {
                    return i;
                }
            }

            Assert.Fail("The Outset did not offer a Skirmish.");
            return 0;
        }

        private static int FirstCampsiteDoorOrMissing(GameSession session)
        {
            for (int i = 0; i < session.Adventure.Doors.Count; i++)
            {
                if (session.Adventure.Doors[i].Kind == AdventureStopKind.Campsite)
                {
                    return i;
                }
            }

            return -1;
        }

        private sealed class CombatFixture
        {
            private CombatFixture(GameCatalog catalog, PartyModel party, CombatTestWorld world, IItemTemplate teleportConsumable, IItemTemplate damageConsumable = null)
            {
                this.Catalog = catalog;
                this.Party = party;
                this.World = world;
                this.TeleportConsumable = teleportConsumable;
                this.DamageConsumable = damageConsumable;
            }

            public GameCatalog Catalog { get; }

            public PartyModel Party { get; }

            public CombatTestWorld World { get; }

            public IItemTemplate TeleportConsumable { get; }

            public IItemTemplate DamageConsumable { get; }

            public static CombatFixture Start()
            {
                GameCatalog catalog = new GameCatalog();
                PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
                return new CombatFixture(catalog, party, new CombatTestWorld("ridge_watch", catalog, party), null);
            }

            public static CombatFixture StartWithRenewalOnRowan()
            {
                GameCatalog catalog = new GameCatalog();
                PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
                ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
                ICharacterTemplate sera = CatalogFind.Character(catalog, "sera");
                party.TryUnequipPassiveOrb(sera, CatalogFind.Item(catalog, "passive_renewal"));
                party.TryUnequipPassiveOrb(rowan, CatalogFind.Item(catalog, "passive_bulwark"));
                CompatibilityResult assigned = party.TryEquipPassiveOrb(rowan, CatalogFind.Item(catalog, "passive_renewal"));
                Assert.IsTrue(assigned.IsCompatible, assigned.Reason);
                return new CombatFixture(catalog, party, new CombatTestWorld("ridge_watch", catalog, party), null);
            }

            public static CombatFixture StartWithTeleportConsumable()
            {
                IItemTemplate teleport = CreateTeleportConsumable();
                GameCatalog catalog = CatalogWithExtraItem(teleport);
                IItemTemplate catalogTeleport = CatalogFind.Item(catalog, TeleportConsumableId);
                PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
                Assert.IsTrue(party.TryAddItem(catalogTeleport).IsCompatible);
                return new CombatFixture(catalog, party, new CombatTestWorld("ridge_watch", catalog, party), catalogTeleport);
            }

            public static CombatFixture StartWithDamageConsumable()
            {
                IItemTemplate damage = CreateDamageConsumable();
                GameCatalog catalog = CatalogWithExtraItem(damage);
                IItemTemplate catalogDamage = CatalogFind.Item(catalog, DamageConsumableId);
                PartyModel party = StartingPartyFixture.CreateOutfitted(catalog);
                Assert.IsTrue(party.TryAddItem(catalogDamage).IsCompatible);
                return new CombatFixture(catalog, party, new CombatTestWorld("ridge_watch", catalog, party), null, catalogDamage);
            }

            public int BeginPartyTurn()
            {
                this.World.OpenCombat();
                int uid = this.World.Session.EncounterSnapshot().Selected;
                this.World.Ready(uid);
                return uid;
            }

            private static IItemTemplate CreateTeleportConsumable()
            {
                return new CatalogItemTemplate(
                    TeleportConsumableId,
                    "Blink Draught",
                    "consumable",
                    "Test Consumable that Teleports the user.",
                    0, 0, 0, 0, 0, 0, 0, 1,
                    true,
                    true,
                    EquipmentSlot.Weapon,
                    EquipmentPerkKind.None,
                    0,
                    0,
                    1f,
                    string.Empty,
                    null,
                    null,
                    ItemKind.Consumable,
                    ItemSlot.Consumable,
                    useEffects: new IEffectTemplate[] { CatalogEffectTemplate.Teleport(TeleportConsumableId + ":teleport") },
                    useActionPoints: 1);
            }

            private static IItemTemplate CreateDamageConsumable()
            {
                return new CatalogItemTemplate(
                    DamageConsumableId,
                    "Sting Draught",
                    "consumable",
                    "Test Consumable that Damages the user.",
                    0, 0, 0, 0, 0, 0, 0, 1,
                    true,
                    true,
                    EquipmentSlot.Weapon,
                    EquipmentPerkKind.None,
                    0,
                    0,
                    1f,
                    string.Empty,
                    null,
                    null,
                    ItemKind.Consumable,
                    ItemSlot.Consumable,
                    useEffects: new IEffectTemplate[] { CatalogEffectTemplate.Damage(DamageConsumableId + ":damage", DamageConsumableAmount, DamageConsumableAmount, StatKind.None) },
                    useActionPoints: 1);
            }

            private static GameCatalog CatalogWithExtraItem(IItemTemplate extra)
            {
                GameCatalog source = new GameCatalog();
                CatalogTemplateSet templates = source.CreateTemplateSet();
                var items = new List<IItemTemplate>(templates.Items);
                items.Add(extra);
                return GameCatalog.FromTemplates(
                    new CatalogTemplateSet(
                        templates.Characters,
                        templates.Abilities,
                        items,
                        templates.Conditions,
                        templates.Encounters,
                        templates.Effects,
                        templates.Modifiers,
                        templates.Campsites,
                        templates.StartingStash,
                        templates.StopPoolSkirmishIds,
                        templates.StopPoolCampsiteIds));
            }
        }
    }
}
