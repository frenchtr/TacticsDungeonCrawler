using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using Tactics.Tests.EditMode.Party;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Combat
{
    public class PartyOverlayChromeTests
    {
        [TearDown]
        public void TearDown()
        {
            GameObject[] objects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i] != null && objects[i].name == "party-overlay-hud")
                {
                    UnityEngine.Object.DestroyImmediate(objects[i]);
                }
            }
        }

        [Test]
        public void GivenOutset_WhenTheDoorScreenIsShown_ThenThePlayerCanOpenParty()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Outset();

            // When
            fixture.Hud.TogglePartyBuild();

            // Then
            Assert.IsFalse(fixture.PartyToggleVisible());
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            Assert.IsTrue(fixture.PartyBuildVisible());
            Assert.AreEqual("Close", fixture.Root.Q<Button>("build-close").text);
            Assert.IsFalse(fixture.OutsetVisible());
        }

        [Test]
        public void GivenOutset_WhenPartyIsOpen_ThenDoorChoiceStaysOnTheDoorScreenAndIsNotOnParty()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Outset();
            int chosen = -1;
            fixture.Hud.DoorChosen += door => chosen = door;

            // When
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);

            // Then
            Assert.IsTrue(fixture.PartyBuildVisible());
            Assert.IsFalse(fixture.OutsetVisible());
            Assert.IsNotNull(fixture.Root.Q("outset-door-0"));
            Assert.IsNotNull(fixture.Root.Q("outset-door-1"));
            Assert.IsNull(fixture.PartyBuild.Q("outset-door-0"));
            Assert.IsNull(fixture.PartyBuild.Q("outset-door-1"));
            fixture.Hud.ClosePartyBuild();
            Assert.IsTrue(fixture.OutsetVisible());
            Assert.AreEqual(-1, chosen);
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerClosesParty_ThenTheDoorScreenIsShownAgainAndDoorChoiceStillWorks()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Outset();
            int chosen = -1;
            fixture.Hud.DoorChosen += door => chosen = door;
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);

            // When
            fixture.Hud.ClosePartyBuild();

            // Then
            Assert.IsFalse(fixture.Hud.IsPartyOpen);
            Assert.IsTrue(fixture.OutsetVisible());
            Assert.IsTrue(fixture.Root.Q("outset-door-0").enabledInHierarchy || fixture.Root.Q("outset-door-0").enabledSelf);
            fixture.Session.ChooseDoor(0);
            Assert.AreEqual(-1, chosen);
            Assert.IsFalse(fixture.Session.Adventure.IsAtOutset);
        }

        [Test]
        public void GivenOutsetParty_WhenOverlayIsShown_ThenTheActionBarStaysOnTheHudBelowParty()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Outset();

            // When
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);
            fixture.Hud.Refresh();

            // Then
            VisualElement actionBar = fixture.Root.Q("action-bar");
            Assert.IsNotNull(actionBar);
            Assert.AreEqual(DisplayStyle.None, actionBar.style.display.value);
            Assert.IsNull(fixture.PartyBuild.Q("action-bar"));
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerTriesToRearrangeTheActionBar_ThenTheShortcutStaysInPlace()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Outset();
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);
            ICharacterTemplate partyMember = fixture.PartyMember;
            IAbilityTemplate firstAbility = fixture.Party.ActionBarSlots(partyMember)[0].Ability;
            IAbilityTemplate secondAbility = fixture.Party.ActionBarSlots(partyMember)[1].Ability;
            Assert.IsNotNull(firstAbility);
            Assert.IsNotNull(secondAbility);

            // When
            fixture.Hud.ApplyDrop(
                fixture.ActionBarAbilityPayload(firstAbility, 0),
                fixture.ActionBarTarget(1, false));

            // Then
            Assert.AreEqual(firstAbility.Id, fixture.Party.ActionBarSlots(partyMember)[0].Ability.Id);
            Assert.AreEqual(secondAbility.Id, fixture.Party.ActionBarSlots(partyMember)[1].Ability.Id);
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerInspectsAnActionBarShortcut_ThenInspectStillWorks()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Outset();
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);

            // When
            IAbilityTemplate shortcut = fixture.Party.ActionBarSlots(fixture.PartyMember)[0].Ability;
            Assert.IsNotNull(shortcut);
            fixture.Hud.PerformDefault(fixture.ActionBarAbilityPayload(shortcut, 0));

            // Then
            Assert.AreEqual(shortcut.Name, fixture.Root.Q<Label>("inspect-name").text);
        }

        [Test]
        public void GivenCampsite_WhenTheCampsiteIsShown_ThenRestStayOnTheCampsiteScreen()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Campsite();

            // When
            fixture.Hud.Refresh();

            // Then
            Assert.IsTrue(fixture.CampsiteVisible());
            Assert.IsNotNull(fixture.Root.Q<Label>("campsite-rest"));
            Assert.IsFalse(string.IsNullOrEmpty(fixture.Root.Q<Label>("campsite-rest").text));
            Assert.IsNull(fixture.PartyBuild.Q("campsite-rest"));
        }

        [Test]
        public void GivenCampsite_WhenPartyIsOpen_ThenRestIsNotAPartyAction()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Campsite();

            // When
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);

            // Then
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            Assert.IsNull(fixture.PartyBuild.Q("campsite-rest"));
            Assert.IsNull(fixture.PartyBuild.Q<Button>("campsite-party"));
        }

        [Test]
        public void GivenCampsiteAfterRest_WhenPartyIsClosed_ThenRestReadoutStillShowsEachRemainingCharacterCurrentHealthAndMaximumHealth()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Campsite();
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);

            // When
            fixture.Hud.ClosePartyBuild();
            fixture.Hud.Refresh();

            // Then
            Assert.IsTrue(fixture.CampsiteVisible());
            string restBody = fixture.Root.Q<Label>("campsite-rest").text;
            for (int i = 0; i < fixture.Party.PartyMembers.Count; i++)
            {
                ICharacterTemplate partyMember = fixture.Party.PartyMembers[i];
                int maxHealth = fixture.Party.Evaluate(partyMember).MaxHealth;
                int currentHealth = fixture.Session.OutfitHealth(partyMember);
                StringAssert.Contains(currentHealth + "/" + maxHealth + " Health", restBody);
            }
        }

        [Test]
        public void GivenCampsiteParty_WhenPlayerClosesParty_ThenTheCampsiteScreenIsShownAgainWithRestStillOnIt()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Campsite();
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);
            Assert.IsFalse(fixture.CampsiteVisible());

            // When
            fixture.Hud.ClosePartyBuild();

            // Then
            Assert.IsTrue(fixture.CampsiteVisible());
            Assert.IsFalse(fixture.Hud.IsPartyOpen);
            Assert.IsFalse(string.IsNullOrEmpty(fixture.Root.Q<Label>("campsite-rest").text));
        }

        [Test]
        public void GivenCombat_WhenPlayerOpensParty_ThenTheCurrentTurnStaysInPlace()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Combat();
            int turnUid = fixture.CombatSession.Selected;
            int round = fixture.CombatSession.EncounterSnapshot().Round;

            // When
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);

            // Then
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            Assert.AreEqual(turnUid, fixture.CombatSession.Selected);
            Assert.AreEqual(round, fixture.CombatSession.EncounterSnapshot().Round);
            Assert.IsFalse(fixture.PauseVisible());
        }

        [Test]
        public void GivenCombatParty_WhenPlayerClosesParty_ThenControlReturnsToThatTurn()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Combat();
            int turnUid = fixture.CombatSession.Selected;
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);

            // When
            fixture.Hud.ClosePartyBuild();
            fixture.Hud.Refresh();

            // Then
            Assert.IsFalse(fixture.Hud.IsPartyOpen);
            Assert.AreEqual(turnUid, fixture.CombatSession.Selected);
            Assert.IsFalse(fixture.PauseVisible());
        }

        [Test]
        public void GivenCombat_WhenPartyIsOpen_ThenPauseIsNotRequiredAndTheCurrentTurnStaysInPlace()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Combat();
            int turnUid = fixture.CombatSession.Selected;

            // When
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);

            // Then
            Assert.IsFalse(fixture.PauseVisible());
            Assert.AreEqual(turnUid, fixture.CombatSession.Selected);
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
        }

        [Test]
        public void GivenPause_WhenPlayerOpensParty_ThenPartyOpensAndTheCurrentTurnStaysInPlace()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Combat();
            fixture.Hud.ShowPause();
            fixture.Hud.Refresh();
            int turnUid = fixture.CombatSession.Selected;

            // When
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);
            fixture.Hud.Refresh();

            // Then
            Assert.IsFalse(fixture.PartyToggleVisible());
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            Assert.IsTrue(fixture.PartyBuildVisible());
            Assert.AreEqual("Close", fixture.Root.Q<Button>("build-close").text);
            Assert.IsFalse(fixture.PauseVisible());
            Assert.AreEqual(turnUid, fixture.CombatSession.Selected);
        }

        [Test]
        public void GivenPauseParty_WhenPlayerClosesParty_ThenPauseRemainsAndTheFightStaysPausedOnThatTurn()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Combat();
            fixture.Hud.ShowPause();
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);
            int turnUid = fixture.CombatSession.Selected;

            // When
            fixture.Hud.ClosePartyBuild();
            fixture.Hud.Refresh();

            // Then
            Assert.IsFalse(fixture.Hud.IsPartyOpen);
            Assert.IsFalse(fixture.PartyBuildVisible());
            Assert.IsTrue(fixture.PauseVisible());
            Assert.AreEqual(turnUid, fixture.CombatSession.Selected);
        }

        [Test]
        public void GivenOutsetParty_WhenPlayerInspectsAnActionBarShortcut_ThenTheInspectPaneIsVisible()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Outset();
            fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);
            fixture.Hud.Refresh();
            IAbilityTemplate ability = fixture.Party.ActionBarSlots(fixture.PartyMember)[0].Ability;
            Assert.IsNotNull(ability);

            // When
            fixture.Hud.PerformDefault(fixture.ActionBarAbilityPayload(ability, 0));

            // Then
            VisualElement inspect = fixture.Root.Q("inspect");
            Assert.IsNotNull(inspect);
            Assert.AreNotEqual(DisplayStyle.None, inspect.style.display.value);
            Assert.AreEqual(ability.Name, fixture.Root.Q<Label>("inspect-name").text);
        }

        [Test]
        public void GivenPrepare_WhenTheScreenIsShown_ThenCurrentCharacterPickerAndEmbarkReturnToTitleChromeStay()
        {
            // Given
            PartyOverlayChromeFixture fixture = PartyOverlayChromeFixture.Prepare();

            // When
            fixture.Hud.Refresh();

            // Then
            Assert.IsTrue(fixture.Hud.IsPartyOpen);
            Assert.IsFalse(fixture.Root.Q("prepare-screen").ClassListContains("visible"));
            Assert.AreEqual("Party", fixture.Root.Q<Button>("town-party").text);
            Assert.AreEqual("Embark", fixture.Root.Q<Button>("town-embark").text);
            Assert.AreEqual("Return to Title", fixture.Root.Q<Button>("town-title").text);
            Assert.IsNotNull(fixture.Root.Q("prepare-seats"));
            Assert.IsNotNull(fixture.Root.Q("prepare-short-party-warning"));
            Assert.IsNotNull(fixture.Root.Q("build-partyMember-row"));
        }

        private sealed class PartyOverlayChromeFixture
        {
            public GameCatalog Catalog { get; }
            public GameSession Session { get; }
            public CombatHud Hud { get; }
            public VisualElement Root { get; }
            public PartyModel Party => this.Session.Party;
            public ICharacterTemplate PartyMember => GameSessionPartyFixture.MemberAt(this.Party, 0);
            public VisualElement PartyBuild => this.Root.Q("party-build");
            public CombatSession CombatSession => this.Session.Adventure.CurrentCombat;

            private PartyOverlayChromeFixture(GameCatalog catalog, GameSession session, CombatHud hud, VisualElement root)
            {
                this.Catalog = catalog;
                this.Session = session;
                this.Hud = hud;
                this.Root = root;
            }

            public static PartyOverlayChromeFixture Outset()
            {
                PartyOverlayChromeFixture fixture = CreateSession();
                fixture.Session.Embark();
                fixture.Hud.SetAdventureParty(fixture.Catalog, fixture.Party, fixture.Session);
                fixture.Hud.ShowOutset(fixture.Session.Adventure.Doors, fixture.Session.Adventure.Quest);
                fixture.Hud.Refresh();
                return fixture;
            }

            public static PartyOverlayChromeFixture Campsite()
            {
                GameCatalog catalog = new GameCatalog();
                GameSession session = CreateSessionOfferingCampsite(catalog);
                session.Embark();
                session.ChooseDoor(FirstDoor(session, AdventureStopKind.Campsite));
                PartyOverlayChromeFixture fixture = Bind(catalog, session);
                string restBody = CampsiteRestText.Describe(session.Party);
                fixture.Hud.SetAdventureParty(catalog, session.Party, session);
                fixture.Hud.ShowCampsite(
                    session.Adventure.CurrentCampsite.Campsite.Name,
                    session.Adventure.Quest,
                    restBody,
                    catalog,
                    session.Party,
                    session);
                fixture.Hud.Refresh();
                return fixture;
            }

            public static PartyOverlayChromeFixture Combat()
            {
                PartyOverlayChromeFixture fixture = CreateSession();
                EquipHammer(fixture.Session);
                fixture.Session.Embark();
                fixture.Session.ChooseDoor(FirstDoor(fixture.Session, AdventureStopKind.Skirmish));
                Assert.IsTrue(fixture.Session.IsCombatEncounterInProgress);
                fixture.Hud.Bind(fixture.CombatSession, null);
                fixture.Hud.SetAdventureParty(fixture.Catalog, fixture.Party, fixture.Session);
                fixture.ReadyCombat();
                fixture.Hud.Refresh();
                return fixture;
            }

            public static PartyOverlayChromeFixture Prepare()
            {
                PartyOverlayChromeFixture fixture = CreateSession();
                fixture.Hud.SetAdventureParty(fixture.Catalog, fixture.Party, fixture.Session);
                fixture.Hud.ShowTown();
                fixture.Hud.ShowParty(fixture.Catalog, fixture.Party);
                fixture.Hud.Refresh();
                return fixture;
            }

            public bool PartyToggleVisible()
            {
                Button toggle = this.Root.Q<Button>("hud-party");
                return toggle != null && toggle.ClassListContains("visible");
            }

            public bool PartyBuildVisible()
            {
                return this.PartyBuild != null && this.PartyBuild.ClassListContains("visible");
            }

            public bool OutsetVisible()
            {
                VisualElement outset = this.Root.Q("outset-screen");
                return outset != null && outset.ClassListContains("visible");
            }

            public bool CampsiteVisible()
            {
                VisualElement campsite = this.Root.Q("campsite-screen");
                return campsite != null && campsite.ClassListContains("visible");
            }

            public bool PauseVisible()
            {
                VisualElement pause = this.Root.Q("pause-overlay");
                return pause != null && pause.ClassListContains("visible");
            }

            public HudIconPayload ActionBarAbilityPayload(IAbilityTemplate ability, int slotIndex)
            {
                return new HudIconPayload(
                    HudIconKind.Ability,
                    "action-bar",
                    false,
                    null,
                    ability.Name,
                    null,
                    ability,
                    null,
                    this.PartyMember,
                    slotIndex.ToString(),
                    false,
                    slotIndex);
            }

            public HudDropTarget ActionBarTarget(int slotIndex, bool isEmpty)
            {
                return new HudDropTarget(
                    "action-bar",
                    isEmpty,
                    this.PartyMember,
                    null,
                    EquipmentSlot.Weapon,
                    false,
                    ActionButtonKinds.ActionBarKinds,
                    slotIndex);
            }

            public void ReadyCombat()
            {
                CombatSession combat = this.CombatSession;
                combat.Turns.Begin();
                TurnEntry entry = combat.Turns.Advance();
                foreach (int uid in combat.Turns.AliveCharacters(entry))
                {
                    combat.Turns.BeginTurnOf(uid);
                }

                combat.OnPlayerTurn();
            }

            private static PartyOverlayChromeFixture CreateSession()
            {
                GameCatalog catalog = new GameCatalog();
                var session = new GameSession(catalog, new CombatRandom((minInclusive, maxExclusive) => minInclusive));
                return Bind(catalog, session);
            }

            private static PartyOverlayChromeFixture Bind(GameCatalog catalog, GameSession session)
            {
                VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
                Assert.IsNotNull(tree);
                TemplateContainer clone = tree.CloneTree();
                var hudObject = new GameObject("party-overlay-hud");
                hudObject.SetActive(false);
                CombatHud hud = hudObject.AddComponent<CombatHud>();
                hud.AttachHudRoot(clone);
                HudArtCatalog art = AssetDatabase.LoadAssetAtPath<HudArtCatalog>(
                    "Assets/Runtime/Content/Hud/HudArtCatalog.asset");
                Assert.IsNotNull(art);
                SerializedObject serializedHud = new SerializedObject(hud);
                serializedHud.FindProperty("art").objectReferenceValue = art;
                serializedHud.ApplyModifiedPropertiesWithoutUndo();
                return new PartyOverlayChromeFixture(catalog, session, hud, clone);
            }

            private static void EquipHammer(GameSession session)
            {
                GameSessionPartyFixture.ClearLoadoutsToStash(session);
                ICharacterTemplate partyMember = GameSessionPartyFixture.MemberAt(session.Party, 0);
                IItemTemplate hammer = CatalogFind.Item(session.Catalog, "war_hammer");
                IItemTemplate potion = CatalogFind.Item(session.Catalog, "health_potion");
                Assert.IsTrue(session.TryTakeFromStash(hammer).IsCompatible);
                Assert.IsTrue(session.TryTakeFromStash(potion).IsCompatible);
                Assert.IsTrue(session.Party.TryEquip(partyMember, hammer).IsCompatible);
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
}
