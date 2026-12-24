using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Combat.Hud;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatHudChromeTests
    {
        [Test]
        public void GivenReadyEncounterSnapshot_WhenChromeRefreshes_ThenPartyStripShowsHealthAndActionPoints()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            CharacterSnapshot partyMember = world.Session.Snapshot(world.Session.PartyMemberUids[0]);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(CombatHudChromeFixture.ReadySnapshot(world), 0f, false, false);

            // Then
            Label name = fixture.Root.Q<Label>("party-name");
            Label health = fixture.Root.Q<Label>("party-hp");
            Label actionPoints = fixture.Root.Q<Label>("party-ap");
            Assert.IsNotNull(name);
            Assert.AreEqual(partyMember.DisplayName, name.text);
            Assert.AreEqual($"{partyMember.Health}/{partyMember.MaxHealth}", health.text);
            Assert.AreEqual($"AP {partyMember.Ap}/{partyMember.MaxAp}", actionPoints.text);
        }

        [Test]
        public void GivenFlashTextStillActive_WhenChromeRefreshes_ThenToastShowsFlashText()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            world.Session.Flash("Not enough AP");
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, snapshot.FlashUntil - 0.1f, false, false);

            // Then
            Assert.AreEqual("Not enough AP", snapshot.FlashText);
            Assert.AreEqual("Not enough AP", fixture.Root.Q<Label>("flash-text").text);
            Assert.IsTrue(fixture.Root.Q("flash-toast").ClassListContains("visible"));
        }

        [Test]
        public void GivenEncounterLogLines_WhenChromeRefreshes_ThenCombatLogShowsThoseLines()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.WithLogLines(
                CombatHudChromeFixture.ReadySnapshot(world),
                new[] { "Round 1 · Party Initiative Group" });
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            Assert.Greater(snapshot.LogLines.Count, 0);

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            VisualElement logLines = fixture.Root.Q("log-lines");
            Assert.AreEqual(snapshot.LogLines.Count, logLines.childCount);
            Assert.AreEqual(CombatHudChromeFixture.StripSizeTags(snapshot.LogLines[0]), ((Label)logLines[0]).text);
        }

        [Test]
        public void GivenSelectedCharacterWhoCanAct_WhenChromeRefreshes_ThenActionBarShowsLegalAbilityCosts()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            Assert.IsTrue(snapshot.CanActSelected);
            Assert.Greater(snapshot.LegalActions.Count, 0);

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Button ability = fixture.Root.Q<Button>("ability-0");
            Assert.IsNotNull(ability);
            Assert.AreEqual(snapshot.LegalActions[0].Cost.ToString(), ability.Q<Label>("ability-cost").text);
            Assert.AreEqual(snapshot.Character(snapshot.Selected).DisplayName, fixture.Root.Q<Label>("character-name").text);
        }

        [Test]
        public void GivenVictoryOutcome_WhenChromeRefreshes_ThenResultOverlayShowsVictory()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            CombatEncounterSnapshot live = CombatHudChromeFixture.ReadySnapshot(world);
            CombatEncounterSnapshot victory = CombatHudChromeFixture.WithOutcome(live, new CombatOutcome(true, true, "Victory", "The Party won."));
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(victory, 0f, false, false);

            // Then
            Assert.IsTrue(fixture.Root.Q("result").ClassListContains("visible"));
            Assert.AreEqual("Victory", fixture.Root.Q<Label>("result-title").text);
            Assert.AreEqual("The Party won.", fixture.Root.Q<Label>("result-body").text);
            Assert.AreEqual("Collect Reward", fixture.Root.Q<Button>("collect-rewards").text);
        }

        [Test]
        public void GivenHoveredLivingCharacter_WhenChromeRefreshes_ThenInspectShowsThatCharacter()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Assert.AreEqual(DisplayStyle.Flex, fixture.Root.Q("inspect").style.display.value);
            Assert.AreEqual(selected.DisplayName, fixture.Root.Q<Label>("inspect-name").text);
            StringAssert.Contains("Health " + selected.Health + "/" + selected.MaxHealth, fixture.Root.Q<Label>("inspect-body").text);
        }

        [Test]
        public void GivenLivingCharacters_WhenChromeUpdatesPlatesFromAnchors_ThenPlateShowsNameWithoutCharacterViews()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            CharacterSnapshot selected = world.Session.Snapshot(world.Session.Selected);
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            var anchors = new[]
            {
                new CombatHudPlateAnchor(selected.Uid, new Vector2(120f, 80f), true)
            };

            // When
            fixture.Chrome.UpdatePlates(snapshot, anchors);

            // Then
            VisualElement plate = fixture.Root.Q("plate-" + selected.Uid);
            Assert.IsNotNull(plate);
            Assert.AreEqual(selected.DisplayName, plate.Q<Label>("plate-name").text);
            Assert.AreEqual(DisplayStyle.Flex, plate.style.display.value);
        }

        [Test]
        public void GivenReadyEncounterSnapshot_WhenChromeRefreshes_ThenActionBarShowsTwelveSlots()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Assert.AreEqual(12, snapshot.ActionBarSlots.Count);
            VisualElement abilities = fixture.Root.Q("abilities");
            Assert.IsNotNull(abilities);
            Assert.AreEqual(12, abilities.childCount);
            Assert.IsNotNull(fixture.Root.Q<Button>("ability-0"));
            Assert.IsNotNull(fixture.Root.Q<Button>("ability-11"));
        }

        private sealed class CombatHudChromeFixture
        {
            public VisualElement Root { get; }
            public CombatHudChrome Chrome { get; }
            public RecordingChromeHost Host { get; }

            private CombatHudChromeFixture(VisualElement root, CombatHudChrome chrome, RecordingChromeHost host)
            {
                this.Root = root;
                this.Chrome = chrome;
                this.Host = host;
            }

            public static CombatHudChromeFixture Create()
            {
                VisualElement root = MakeRoot();
                var host = new RecordingChromeHost();
                var chrome = new CombatHudChrome();
                chrome.Bind(root, new HudInteractionHost(root), host, null);
                return new CombatHudChromeFixture(root, chrome, host);
            }

            public static CombatTestWorld ReadyWorld()
            {
                var world = new CombatTestWorld("ridge_watch");
                world.BeginTurns();
                TurnEntry entry = world.AdvanceTurn();
                foreach (int uid in world.AliveIn(entry))
                {
                    world.BeginTurnOf(uid);
                }

                world.Session.OnPlayerTurn();
                return world;
            }

            public static CombatEncounterSnapshot ReadySnapshot(CombatTestWorld world)
            {
                return Copy(world.Session.EncounterSnapshot(), true, null, null);
            }

            public static CombatEncounterSnapshot WithOutcome(CombatEncounterSnapshot snapshot, CombatOutcome outcome)
            {
                return Copy(snapshot, snapshot.IsReady, outcome, snapshot.LogLines);
            }

            public static CombatEncounterSnapshot WithLogLines(CombatEncounterSnapshot snapshot, IReadOnlyList<string> logLines)
            {
                return Copy(snapshot, snapshot.IsReady, snapshot.Outcome, logLines);
            }

            private static CombatEncounterSnapshot Copy(
                CombatEncounterSnapshot snapshot,
                bool isReady,
                CombatOutcome outcome,
                IReadOnlyList<string> logLines)
            {
                CombatOutcome nextOutcome = outcome ?? snapshot.Outcome;
                return new CombatEncounterSnapshot(
                    isReady,
                    nextOutcome != null && nextOutcome.IsOver,
                    snapshot.IsBusy,
                    snapshot.IsPlayerLocked,
                    snapshot.Selected,
                    snapshot.Pending,
                    snapshot.HoverAction,
                    snapshot.Hover,
                    snapshot.ActingUid,
                    snapshot.CurrentSide,
                    snapshot.Round,
                    snapshot.Banner,
                    snapshot.FlashText,
                    snapshot.FlashUntil,
                    logLines ?? snapshot.LogLines,
                    snapshot.PartyMemberUids,
                    snapshot.PresentUids,
                    snapshot.Characters,
                    nextOutcome,
                    snapshot.HoverOccupant,
                    snapshot.CanActSelected,
                    snapshot.ReadyUids,
                    snapshot.LegalActions,
                    snapshot.LegalItems,
                    snapshot.PreviewSpend,
                    snapshot.Forecasts,
                    snapshot.InspectForecastLine,
                    snapshot.ActionBarSlots);
            }

            public static string StripSizeTags(string text)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return "";
                }

                return text.Replace("<size=12>", "").Replace("<size=13>", "").Replace("</size>", "");
            }

            private static VisualElement MakeRoot()
            {
                var root = new VisualElement { name = "hud-root" };
                root.Add(Named("party"));
                root.Add(Named("initiative"));
                root.Add(Named("plates"));
                root.Add(Named("log-lines"));
                var flashToast = Named("flash-toast");
                flashToast.Add(new Label { name = "flash-text" });
                root.Add(flashToast);
                var inspect = Named("inspect");
                inspect.Add(new Label { name = "inspect-name" });
                inspect.Add(new Label { name = "inspect-body" });
                root.Add(inspect);
                var actionBar = Named("action-bar");
                actionBar.Add(Named("character-portrait-icon"));
                actionBar.Add(new Label { name = "character-name" });
                actionBar.Add(new Label { name = "character-initial" });
                actionBar.Add(new Label { name = "character-ap-text" });
                actionBar.Add(Named("character-ap"));
                actionBar.Add(Named("abilities"));
                root.Add(actionBar);
                var tooltip = Named("tooltip");
                tooltip.Add(new Label { name = "tooltip-body" });
                root.Add(tooltip);
                var result = Named("result");
                result.Add(new Label { name = "result-title" });
                result.Add(new Label { name = "result-body" });
                result.Add(new Button { name = "collect-rewards" });
                root.Add(result);
                root.Add(Named("hud-tooltip"));
                root.Add(new Label { name = "hud-tooltip-body" });
                root.Add(Named("hud-context-menu"));
                root.Add(Named("hud-drag-layer"));
                return root;
            }

            private static VisualElement Named(string name)
            {
                return new VisualElement { name = name };
            }
        }

        private sealed class RecordingChromeHost : ICombatHudChromeHost
        {
            public List<CombatCommand> Commands { get; } = new List<CombatCommand>();

            public void NotifyUiClicked()
            {
            }

            public void Submit(CombatCommand command)
            {
                this.Commands.Add(command);
            }

            public Texture2D PortraitFor(int uid)
            {
                return null;
            }

            public Sprite AbilitySprite(string templateId)
            {
                return null;
            }

            public IAbilityTemplate AbilityTemplate(string templateId)
            {
                return null;
            }

            public Sprite ItemSprite(IItemTemplate item)
            {
                return null;
            }

            public ICharacterTemplate ActionBarCharacter()
            {
                return null;
            }
        }
    }
}
