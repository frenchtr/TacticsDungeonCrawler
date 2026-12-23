using NUnit.Framework;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Party;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Items
{
    public class PrepareFailedDropTests
    {
        [Test]
        public void GivenStashItemAndLoadoutActionSlotThatCannotKeepIt_WhenDropped_ThenItemStaysInStash()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            int stashBefore = fixture.Session.Town.Stash.Count(fixture.WarHammer);
            Assert.Greater(stashBefore, 0);

            // When
            fixture.DropStashItemOntoArmorSlot();

            // Then
            Assert.AreEqual(stashBefore, fixture.Session.Town.Stash.Count(fixture.WarHammer));
        }

        [Test]
        public void GivenFailedPrepareLoadoutDrop_WhenPrepareRefreshes_ThenInventoryDoesNotContainItem()
        {
            // Given
            PrepareDropFixture fixture = PrepareDropFixture.Create();
            fixture.DropStashItemOntoArmorSlot();

            // When
            fixture.View.Refresh();

            // Then
            Assert.AreEqual(0, fixture.Party.AvailableCount(fixture.WarHammer));
            CollectionAssert.DoesNotContain(fixture.Party.EquipmentPool, fixture.WarHammer);
        }

        private sealed class PrepareDropFixture
        {
            private PrepareDropFixture(GameSession session, PartyLoadoutView view, IItemTemplate warHammer)
            {
                this.Session = session;
                this.View = view;
                this.WarHammer = warHammer;
            }

            public GameSession Session { get; }

            public PartyLoadoutView View { get; }

            public PartyModel Party => this.Session.Party;

            public IItemTemplate WarHammer { get; }

            public static PrepareDropFixture Create()
            {
                var catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                var view = new PartyLoadoutView(new VisualElement(), null, null, null);
                view.Show(catalog, session.Party, session);
                return new PrepareDropFixture(session, view, CatalogFind.Item(catalog, "war_hammer"));
            }

            public void DropStashItemOntoArmorSlot()
            {
                var payload = new HudIconPayload(
                    HudIconKind.Equipment,
                    "stash",
                    true,
                    null,
                    this.WarHammer.Name,
                    this.WarHammer);
                var target = new HudDropTarget(
                    "equipment",
                    true,
                    this.Party.PartyMembers[0],
                    null,
                    EquipmentSlot.Armor);
                this.View.ApplyDrop(payload, target);
            }
        }
    }
}
