using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Party
{
    /// <summary>
    /// Shared EditMode HUD fixture for Party overlay routing. Binds the real CombatHud UXML
    /// to CombatHud and GameSession so Town Prepare, outfit, Campsite, Outset, Combat, and Pause
    /// can open and close Party through the same player controls.
    /// TAC-84 can enter the outfit Reward beat and inspect Close destinations.
    /// TAC-86 can click Campsite Continue and Party Continue on this same bound HUD.
    /// </summary>
    public sealed class PartyOverlayRoutingFixture
    {
        private static readonly List<GameObject> Panels = new List<GameObject>();

        private PartyOverlayRoutingFixture(
            GameCatalog catalog,
            GameSession session,
            CombatHud hud,
            VisualElement hudRoot)
        {
            this.Catalog = catalog;
            this.Session = session;
            this.Hud = hud;
            this.HudRoot = hudRoot;
        }

        public GameCatalog Catalog { get; }

        public GameSession Session { get; }

        public CombatHud Hud { get; }

        public VisualElement HudRoot { get; }

        public PartyLoadoutView View => this.Hud.PartyLoadout;

        public VisualElement PartyBuild => this.HudRoot.Q("party-build");

        public VisualElement PrepareScreen => this.HudRoot.Q("prepare-screen");

        public static void DestroyPanels()
        {
            for (int i = 0; i < Panels.Count; i++)
            {
                if (Panels[i] != null)
                {
                    Object.DestroyImmediate(Panels[i]);
                }
            }

            Panels.Clear();
        }

        public static PartyOverlayRoutingFixture TownPrepareClosed()
        {
            PartyOverlayRoutingFixture fixture = CreateTownSession();
            fixture.ShowTownPrepare(false);
            return fixture;
        }

        public static PartyOverlayRoutingFixture TownPrepareOpen()
        {
            PartyOverlayRoutingFixture fixture = CreateTownSession();
            fixture.ShowTownPrepare(true);
            return fixture;
        }

        public static PartyOverlayRoutingFixture TownPrepareWithPartySize(int size)
        {
            PartyOverlayRoutingFixture fixture = CreateTownSession(session => ShrinkParty(session, size));
            fixture.ShowTownPrepare(true);
            return fixture;
        }

        public static PartyOverlayRoutingFixture TownPrepareWithZeroMaximumMana()
        {
            GameCatalog catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            ICharacterTemplate original = session.Party.PartyMembers[0];
            ShrinkParty(session, 0);
            var zeroMana = new CatalogCharacterTemplate(
                original.Id,
                original.DisplayName,
                original.PresetName,
                original.Roles,
                original.Ai,
                original.Color,
                original.BodyScale,
                original.BaseHealth,
                0,
                original.Power,
                original.Toughness,
                original.Speed,
                original.Armor,
                original.MoveRange,
                original.Initiative,
                original.AttackRange,
                original.Equipment,
                original.Conditions,
                original.StartingAbilityOrbs,
                original.Abilities);
            Assert.IsTrue(session.Party.TryRecruit(zeroMana).IsCompatible);
            PartyOverlayRoutingFixture fixture = Bind(catalog, session);
            fixture.ShowTownPrepare(true);
            return fixture;
        }

        public static PartyOverlayRoutingFixture OutfitReward()
        {
            PartyOverlayRoutingFixture fixture = CreateTownSession(session =>
            {
                session.Embark();
                session.ChooseDoor(FirstDoor(session, AdventureStopKind.Skirmish));
                session.CompleteCombatEncounter(true);
                Assert.IsTrue(session.IsAwaitingOutfit);
            });
            fixture.ShowOutfitReward();
            return fixture;
        }

        public static PartyOverlayRoutingFixture Outset()
        {
            PartyOverlayRoutingFixture fixture = CreateTownSession(session => session.Embark());
            fixture.Hud.HideAllShellScreens();
            fixture.Hud.SetAdventureParty(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.Hud.ShowOutset(fixture.Session.Adventure.Doors, fixture.Session.Adventure.Quest);
            fixture.Hud.Refresh();
            return fixture;
        }

        public static PartyOverlayRoutingFixture Campsite()
        {
            GameCatalog catalog = new GameCatalog();
            GameSession session = CreateSessionOfferingCampsite(catalog);
            session.Embark();
            session.ChooseDoor(FirstDoor(session, AdventureStopKind.Campsite));
            PartyOverlayRoutingFixture fixture = Bind(catalog, session);
            fixture.Hud.HideAllShellScreens();
            fixture.Hud.SetAdventureParty(catalog, session.Party, session);
            fixture.Hud.ShowCampsite(
                session.Adventure.CurrentCampsite.Campsite.Name,
                session.Adventure.Quest,
                CampsiteRestText.Describe(session.Party),
                catalog,
                session.Party,
                session);
            fixture.Hud.Refresh();
            return fixture;
        }

        public static PartyOverlayRoutingFixture Combat()
        {
            PartyOverlayRoutingFixture fixture = CreateTownSession(session =>
            {
                session.Embark();
                session.ChooseDoor(FirstDoor(session, AdventureStopKind.Skirmish));
                Assert.IsTrue(session.IsCombatEncounterInProgress);
            });
            fixture.Hud.HideAllShellScreens();
            fixture.Hud.Bind(fixture.Session.Adventure.CurrentCombat, null);
            fixture.Hud.SetAdventureParty(fixture.Catalog, fixture.Session.Party, fixture.Session);
            fixture.ReadyCombat();
            fixture.Hud.Refresh();
            return fixture;
        }

        public static PartyOverlayRoutingFixture Pause()
        {
            PartyOverlayRoutingFixture fixture = Combat();
            fixture.Hud.ShowPause();
            fixture.Hud.Refresh();
            return fixture;
        }

        public void ShowTownPrepare(bool openParty)
        {
            this.Hud.HideAllShellScreens();
            this.Hud.SetAdventureParty(this.Catalog, this.Session.Party, this.Session);
            this.Hud.ShowTown();
            this.Hud.ShowAdventureQuest(this.Session.Adventure.Quest);
            if (openParty)
            {
                this.Hud.ShowParty(this.Catalog, this.Session.Party);
            }

            this.Hud.Refresh();
        }

        public void ShowOutfitReward()
        {
            this.Hud.HideAllShellScreens();
            this.Hud.ShowAdventureQuest(this.Session.Adventure.Quest);
            this.Hud.ShowOutfitReward(
                this.Session.Adventure.LastEncounterReward,
                this.Catalog,
                this.Session,
                this.Session.Party);
            this.Hud.Refresh();
        }

        public void OpenOutfitParty()
        {
            this.Hud.ShowOutfitLoadout();
            this.Hud.Refresh();
        }

        public void OpenParty()
        {
            if (this.ScreenVisible("town-screen"))
            {
                this.Click("town-party");
            }
            else
            {
                this.Click("hud-party");
            }

            this.Hud.Refresh();
        }

        public void ClosePartyWithCloseButton()
        {
            this.Click("build-close");
            this.Hud.Refresh();
        }

        public void ClosePartyWithHudToggle()
        {
            this.Click("hud-party");
            this.Hud.Refresh();
        }

        public bool ClosePartyWithEscape()
        {
            bool handled = this.Hud.HandlePartyPanelEscape();
            this.Hud.Refresh();
            return handled;
        }

        public void CloseParty(string control)
        {
            if (control == "build-close")
            {
                this.ClosePartyWithCloseButton();
                return;
            }

            if (control == "hud-party")
            {
                this.ClosePartyWithHudToggle();
                return;
            }

            if (control == "escape")
            {
                Assert.IsTrue(this.ClosePartyWithEscape());
                return;
            }

            Assert.Fail("Unknown Party Close control: " + control);
        }

        public void ClickCampsiteContinue()
        {
            this.Click("campsite-continue");
        }

        public void ClickPartyContinue()
        {
            this.Click("build-campsite-continue");
        }

        public void Refresh()
        {
            this.Hud.Refresh();
        }

        public void Click(string buttonName)
        {
            Button button = this.HudRoot.Q<Button>(buttonName);
            Assert.IsNotNull(button, buttonName);
            this.ClickElement(button);
        }

        public void ClickOnce(string buttonName)
        {
            Button button = this.HudRoot.Q<Button>(buttonName);
            Assert.IsNotNull(button, buttonName);
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        public void ClickSeat(int index)
        {
            this.ClickElement(this.Seat(index));
            this.View.Refresh();
        }

        public void ClickTile(VisualElement tile)
        {
            Assert.IsNotNull(tile);
            this.SendPointerClick(tile);
        }

        public VisualElement Seat(int index)
        {
            VisualElement seat = this.PartyBuild.Q("prepare-seat-" + index);
            Assert.IsNotNull(seat);
            return seat;
        }

        public HudIconPayload ViewStashPayload(IItemTemplate item, int slot)
        {
            return new HudIconPayload(
                HudIconKind.Equipment,
                "stash",
                true,
                null,
                item.Name,
                item,
                null,
                null,
                null,
                null,
                false,
                slot);
        }

        public VisualElement FindOccupiedTile(string listName, string caption)
        {
            ScrollView list = this.PartyBuild.Q<ScrollView>(listName);
            Assert.IsNotNull(list, listName);
            VisualElement grid = list.Q(className: "build-inventory-grid");
            Assert.IsNotNull(grid, listName + " grid");
            for (int i = 0; i < grid.childCount; i++)
            {
                HudIconTile tile = grid[i] as HudIconTile;
                if (tile != null && tile.Caption == caption)
                {
                    return tile;
                }
            }

            return null;
        }

        public bool IsShown(VisualElement element)
        {
            if (element == null)
            {
                return false;
            }

            VisualElement current = element;
            while (current != null)
            {
                if (current.style.display.value == DisplayStyle.None)
                {
                    return false;
                }

                if (UsesVisibleClass(current) && !current.ClassListContains("visible"))
                {
                    return false;
                }

                current = current.parent;
            }

            return true;
        }

        public bool ScreenVisible(string name)
        {
            return this.IsShown(this.HudRoot.Q(name));
        }

        public string VisibleHeading()
        {
            List<string> headings = this.VisibleHeadings();
            Assert.AreEqual(1, headings.Count, "Expected exactly one visible heading, found: " + string.Join(", ", headings));
            return headings[0];
        }

        public List<string> VisibleHeadings()
        {
            var headings = new List<string>();
            this.HudRoot.Query<Label>().ForEach(label =>
            {
                if ((label.text == "Prepare" || label.text == "Party") && this.IsShown(label))
                {
                    headings.Add(label.text);
                }
            });
            return headings;
        }

        public string PartyToggleText()
        {
            Button toggle = this.HudRoot.Q<Button>("hud-party");
            Assert.IsNotNull(toggle);
            return toggle.text;
        }

        public void AssertTownPrepareRestored()
        {
            this.Hud.Refresh();
            Assert.IsFalse(this.Hud.IsPartyOpen);
            Assert.IsTrue(this.ScreenVisible("town-screen"));
            Assert.IsFalse(this.ScreenVisible("prepare-screen"));
            Assert.IsFalse(this.ScreenVisible("title-screen"));
            Assert.IsFalse(this.ScreenVisible("outset-screen"));
            Assert.IsFalse(this.ScreenVisible("campsite-screen"));
            Assert.IsFalse(this.ScreenVisible("rewards-overlay"));
            Assert.IsFalse(this.ScreenVisible("pause-overlay"));
            Assert.AreEqual(DisplayStyle.None, this.HudRoot.Q("action-bar").style.display.value);
            Assert.IsTrue(this.IsShown(this.HudRoot.Q<Button>("town-party")));
            Assert.IsTrue(this.IsShown(this.HudRoot.Q<Button>("town-embark")));
            Assert.IsTrue(this.IsShown(this.HudRoot.Q<Button>("town-title")));
        }

        public void AssertPartyOpenOnPrepare()
        {
            Assert.IsTrue(this.Hud.IsPartyOpen);
            Assert.AreEqual("Party", this.VisibleHeading());
            Assert.AreEqual("Party", this.PartyToggleText());
            Assert.IsFalse(this.HudRoot.Q<Button>("hud-party").ClassListContains("visible"));
            Assert.IsTrue(this.IsShown(this.HudRoot.Q<Button>("build-close")));
            Assert.AreEqual("Close", this.HudRoot.Q<Button>("build-close").text);
            this.AssertPackingReadoutVisible();
        }

        public void AssertPackingReadoutVisible()
        {
            Assert.IsTrue(this.IsShown(this.PartyBuild.Q("prepare-seats")));
            Assert.AreEqual(PartyModel.MaxPartyMembers, this.PartyBuild.Q("prepare-seats").childCount);
            Assert.IsTrue(this.IsShown(this.PartyBuild.Q("build-stash-column")));
            Assert.IsTrue(this.IsShown(this.PartyBuild.Q("build-inventory-column")));
        }

        public void AssertFourSeatsVisible()
        {
            VisualElement seats = this.PartyBuild.Q("prepare-seats");
            Assert.IsTrue(this.IsShown(seats));
            Assert.AreEqual(PartyModel.MaxPartyMembers, seats.childCount);
            for (int i = 0; i < PartyModel.MaxPartyMembers; i++)
            {
                Assert.IsTrue(this.IsShown(this.Seat(i)));
            }
        }

        public int EmptySeatCount()
        {
            int empty = 0;
            for (int i = 0; i < PartyModel.MaxPartyMembers; i++)
            {
                if (this.Seat(i).Q("prepare-seat-empty") != null)
                {
                    empty++;
                }
            }

            return empty;
        }

        public void AssertOccupiedSeatReadout(int index, ICharacterTemplate member)
        {
            VisualElement seat = this.Seat(index);
            var build = this.Session.Party.Evaluate(member);
            Assert.AreEqual(member.DisplayName, seat.Q<Label>("prepare-seat-name").text);
            Assert.AreEqual(build.PresetName, seat.Q<Label>("prepare-seat-preset").text);
            Assert.AreEqual(member.Roles, seat.Q<Label>("prepare-seat-role").text);
            Label health = seat.Q<Label>("prepare-seat-health");
            Assert.IsNotNull(health);
            Assert.IsTrue(this.IsShown(health));
            Assert.AreEqual("Health " + build.MaxHealth + " / " + build.MaxHealth, health.text);
            if (build.MaxMana > 0)
            {
                Label manaLabel = seat.Q<Label>("prepare-seat-mana");
                Assert.IsNotNull(manaLabel);
                Assert.IsTrue(this.IsShown(manaLabel));
                Assert.AreEqual("Mana " + build.MaxMana + " / " + build.MaxMana, manaLabel.text);
            }
            else
            {
                VisualElement mana = seat.Q("prepare-seat-mana");
                Assert.IsTrue(mana == null || mana.style.display.value == DisplayStyle.None);
            }

            VisualElement loadout = seat.Q("prepare-seat-loadout");
            Assert.IsNotNull(loadout);
            Assert.IsTrue(this.IsShown(loadout));
            if (this.Session.Party.EquippedItem(member, EquipmentSlot.Weapon) != null
                || this.Session.Party.EquippedItem(member, EquipmentSlot.Armor) != null
                || this.Session.Party.EquippedItem(member, EquipmentSlot.Accessory) != null
                || this.Session.Party.CharacterOrbs(member).AbilityOrbs.Count > 0
                || this.Session.Party.CharacterOrbs(member).PassiveOrbs.Count > 0)
            {
                Assert.IsNotNull(loadout.Q<HudIconTile>());
            }
        }

        public void ArrangePackedSwordAndRemainingPotion()
        {
            GameSessionPartyFixture.ClearLoadoutsToStash(this.Session);
            this.Session.Town.Stash.Clear();
            this.Session.Party.Inventory.Clear();
            IItemTemplate sword = CatalogFind.Item(this.Catalog, "iron_sword");
            IItemTemplate potion = CatalogFind.Item(this.Catalog, "health_potion");
            Assert.IsTrue(this.Session.Town.Stash.TryPlaceAt(0, sword.Create()));
            Assert.IsTrue(this.Session.Town.Stash.TryPlaceAt(1, potion.Create()));
            Assert.IsTrue(this.Session.TryTakeFromStash(sword).IsCompatible);
            this.View.Refresh();
        }

        public void ReadyCombat()
        {
            CombatSession combat = this.Session.Adventure.CurrentCombat;
            combat.Turns.Begin();
            TurnEntry entry = combat.Turns.Advance();
            foreach (int uid in combat.Turns.AliveCharacters(entry))
            {
                combat.Turns.BeginTurnOf(uid);
            }

            combat.OnPlayerTurn();
        }

        private void ClickElement(VisualElement element)
        {
            using (PointerDownEvent down = PointerDownEvent.GetPooled())
            {
                down.target = element;
                element.SendEvent(down);
            }

            using (PointerUpEvent up = PointerUpEvent.GetPooled())
            {
                up.target = element;
                element.SendEvent(up);
            }

            using (ClickEvent click = ClickEvent.GetPooled())
            {
                click.target = element;
                element.SendEvent(click);
            }

            if (element is Button)
            {
                using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = element;
                    element.SendEvent(submit);
                }
            }
        }

        private void SendPointerClick(VisualElement element)
        {
            using (PointerDownEvent down = PointerDownEvent.GetPooled())
            {
                down.target = element;
                element.SendEvent(down);
            }

            using (PointerUpEvent up = PointerUpEvent.GetPooled())
            {
                up.target = element;
                element.SendEvent(up);
            }
        }

        private static bool UsesVisibleClass(VisualElement element)
        {
            return element.ClassListContains("prepare-screen")
                || element.ClassListContains("party-build")
                || element.ClassListContains("town-screen")
                || element.ClassListContains("title-screen")
                || element.ClassListContains("outset-screen")
                || element.ClassListContains("campsite-screen")
                || element.ClassListContains("summary-screen")
                || element.ClassListContains("recruit-screen")
                || element.ClassListContains("hud-party-toggle")
                || element.name == "rewards-overlay"
                || element.name == "pause-overlay";
        }

        private static PartyOverlayRoutingFixture CreateTownSession(System.Action<GameSession> setup = null)
        {
            GameCatalog catalog = new GameCatalog();
            var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            setup?.Invoke(session);
            return Bind(catalog, session);
        }

        private static PartyOverlayRoutingFixture Bind(GameCatalog catalog, GameSession session)
        {
            VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
            Assert.IsNotNull(tree);
            TemplateContainer clone = tree.CloneTree();
            PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/Runtime/Presentation/Shell/PanelSettings.asset");
            Assert.IsNotNull(panelSettings);
            var panelObject = new GameObject("party-overlay-routing-hud-panel");
            UIDocument document = panelObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.rootVisualElement.Add(clone);
            Panels.Add(panelObject);

            var hudObject = new GameObject("party-overlay-routing-hud");
            hudObject.SetActive(false);
            CombatHud hud = hudObject.AddComponent<CombatHud>();
            hud.BindHudTree(clone);
            HudArtCatalog art = AssetDatabase.LoadAssetAtPath<HudArtCatalog>(
                "Assets/Runtime/Content/Hud/HudArtCatalog.asset");
            Assert.IsNotNull(art);
            SerializedObject serializedHud = new SerializedObject(hud);
            serializedHud.FindProperty("art").objectReferenceValue = art;
            serializedHud.ApplyModifiedPropertiesWithoutUndo();
            Panels.Add(hudObject);
            return new PartyOverlayRoutingFixture(catalog, session, hud, clone);
        }

        private static void ShrinkParty(GameSession session, int remaining)
        {
            Assert.GreaterOrEqual(session.Party.PartyMembers.Count, remaining);
            var members = new List<ICharacterTemplate>(session.Party.PartyMembers);
            for (int i = remaining; i < members.Count; i++)
            {
                session.Party.RecordCarriedHealth(members[i], 0);
            }

            session.Party.RemoveKilledMembers();
            Assert.AreEqual(remaining, session.Party.PartyMembers.Count);
        }

        private static int FirstDoor(GameSession session, AdventureStopKind kind)
        {
            for (int i = 0; i < session.Adventure.Doors.Count; i++)
            {
                if (session.Adventure.Doors[i].Kind == kind)
                {
                    return i;
                }
            }

            Assert.Fail("The Outset did not offer a " + kind + ".");
            return 0;
        }

        private static GameSession CreateSessionOfferingCampsite(GameCatalog catalog)
        {
            for (int seed = 1; seed <= 80; seed++)
            {
                var random = new System.Random(seed);
                var session = new GameSession(
                    catalog,
                    new CombatRandom((minInclusive, maxExclusive) => random.Next(minInclusive, maxExclusive)));
                session.Embark();
                if (FirstCampsiteDoorOrMissing(session) >= 0)
                {
                    var replay = new System.Random(seed);
                    return new GameSession(
                        catalog,
                        new CombatRandom((minInclusive, maxExclusive) => replay.Next(minInclusive, maxExclusive)));
                }
            }

            Assert.Fail("No seed offered a Campsite door.");
            return null;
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
    }
}
