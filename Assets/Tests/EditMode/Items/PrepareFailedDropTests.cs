using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Tests.EditMode.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Items
{
    public class PrepareFailedDropTests
    {
        [Test]
        public void GivenStashItemAndLoadoutActionSlotThatCannotKeepIt_WhenDropped_ThenItemStaysInTheStashActionSlotItLeft()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);
            Assert.GreaterOrEqual(stashSlot, 0);
            int stashBefore = fixture.Session.Town.Stash.Count(fixture.WarHammer);
            Assert.Greater(stashBefore, 0);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropStashItemOntoLoadout(
                stashSlot,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Armor));

            // Then
            Assert.IsFalse(dropped.IsCompatible);
            Assert.AreEqual(stashBefore, fixture.Session.Town.Stash.Count(fixture.WarHammer));
            Assert.AreEqual(fixture.WarHammer.Id, fixture.Session.Town.Stash.TemplateAt(stashSlot).Id);
        }

        [Test]
        public void GivenFailedPrepareLoadoutDrop_WhenTheDropReturns_ThenInventoryDoesNotContainItem()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            int stashSlot = fixture.StashSlotOf(fixture.WarHammer);

            // When
            CompatibilityResult dropped = fixture.Session.TryDropStashItemOntoLoadout(
                stashSlot,
                LoadoutDropTarget.Equipment(fixture.Member, EquipmentSlot.Armor));

            // Then
            Assert.IsFalse(dropped.IsCompatible);
            Assert.AreEqual(0, fixture.Party.AvailableCount(fixture.WarHammer));
            CollectionAssert.DoesNotContain(fixture.Party.EquipmentPool, fixture.WarHammer);
            Assert.IsFalse(fixture.Party.ContainsInInventory(fixture.WarHammer));
        }

        private sealed class PrepareDropFixture
        {
            private PrepareDropFixture(GameSession session, IItemTemplate warHammer)
            {
                this.Session = session;
                this.WarHammer = warHammer;
                this.Member = GameSessionPartyFixture.MemberAt(session.Party, 0);
            }

            public GameSession Session { get; }

            public PartyModel Party => this.Session.Party;

            public ICharacterTemplate Member { get; }

            public IItemTemplate WarHammer { get; }

            public static PrepareDropFixture Create()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                return new PrepareDropFixture(session, CatalogFind.Item(catalog, "war_hammer"));
            }

            public int StashSlotOf(IItemTemplate item)
            {
                for (int i = 0; i < this.Session.Town.Stash.SlotCount; i++)
                {
                    IItemTemplate occupant = this.Session.Town.Stash.TemplateAt(i);
                    if (occupant != null && occupant.Id == item.Id)
                    {
                        return i;
                    }
                }

                return -1;
            }
        }
    }
}
