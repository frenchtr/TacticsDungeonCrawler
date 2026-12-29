using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Presentation.Combat.Hud;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Tests.EditMode.Combat
{
    public class CombatHudChromeTests
    {
        [TearDown]
        public void TearDown()
        {
            UIDocument[] documents = UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < documents.Length; i++)
            {
                if (documents[i] != null && documents[i].gameObject.name == "combat-hud-chrome-panel")
                {
                    UnityEngine.Object.DestroyImmediate(documents[i].gameObject);
                }
            }
        }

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
        public void GivenReadyCombatHudSnapshot_WhenChromeRefreshes_ThenPartyCardShowsManaBarUnderHealthThenActionPoints()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            CharacterSnapshot partyMember = world.Session.Snapshot(world.Session.PartyMemberUids[0]);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(CombatHudChromeFixture.ReadySnapshot(world), 0f, false, false);

            // Then
            VisualElement card = fixture.Root.Q("party-card-0");
            VisualElement copy = card.Q(className: "party-copy");
            int healthIndex = CombatHudChromeFixture.ChildIndex(copy, copy.Q(className: "hp-row"));
            int manaIndex = CombatHudChromeFixture.ChildIndex(copy, copy.Q("party-mana-row"));
            int actionPointIndex = CombatHudChromeFixture.ChildIndex(copy, copy.Q<Label>("party-ap"));
            Assert.Greater(partyMember.MaxMana, 0);
            Assert.AreEqual($"{partyMember.Mana}/{partyMember.MaxMana}", card.Q<Label>("party-mana").text);
            Assert.Less(healthIndex, manaIndex);
            Assert.Less(manaIndex, actionPointIndex);
            Assert.AreEqual(DisplayStyle.Flex, card.Q("party-mana-row").style.display.value);
        }

        [Test]
        public void GivenLivingCharacters_WhenNameplatesUpdate_ThenEachNameplateShowsManaBarUnderHealth()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            var anchors = new CombatHudPlateAnchor[snapshot.PresentUids.Count];
            for (int i = 0; i < snapshot.PresentUids.Count; i++)
            {
                anchors[i] = new CombatHudPlateAnchor(snapshot.PresentUids[i], new Vector2(120f + (i * 20f), 80f), true);
            }

            // When
            fixture.Chrome.UpdatePlates(snapshot, anchors);

            // Then
            int livingCount = 0;
            for (int i = 0; i < snapshot.PresentUids.Count; i++)
            {
                CharacterSnapshot character = snapshot.Character(snapshot.PresentUids[i]);
                if (character == null || !character.IsAlive)
                {
                    continue;
                }

                livingCount++;
                VisualElement plate = fixture.Root.Q("plate-" + character.Uid);
                int healthIndex = CombatHudChromeFixture.ChildIndex(plate, plate.Q("plate-hp"));
                int manaIndex = CombatHudChromeFixture.ChildIndex(plate, plate.Q("plate-mana"));
                Assert.Greater(character.MaxMana, 0);
                Assert.Less(healthIndex, manaIndex);
                Assert.AreEqual(DisplayStyle.Flex, plate.Q("plate-mana").style.display.value);
            }

            Assert.Greater(livingCount, 1);
        }

        [Test]
        public void GivenHoveredLivingCharacter_WhenChromeRefreshes_ThenInspectShowsHealthAndManaThenActionPointsAndArmor()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            string body = fixture.Root.Q<Label>("inspect-body").text;
            int healthIndex = body.IndexOf("Health " + selected.Health + "/" + selected.MaxHealth);
            int manaIndex = body.IndexOf("Mana " + selected.Mana + "/" + selected.MaxMana);
            int actionPointIndex = body.IndexOf("AP " + selected.Ap + "/" + selected.MaxAp);
            int armorIndex = body.IndexOf("Armor " + selected.Armor + "/" + selected.MaxArmor);
            Assert.Greater(selected.MaxMana, 0);
            Assert.GreaterOrEqual(healthIndex, 0);
            Assert.Greater(manaIndex, healthIndex);
            Assert.Greater(actionPointIndex, manaIndex);
            Assert.Greater(armorIndex, actionPointIndex);
        }

        [Test]
        public void GivenSelectedCharacterWhoCanAct_WhenChromeRefreshes_ThenSelectedHudShowsHealthAndManaAboveActionPointPips()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            Assert.IsTrue(snapshot.CanActSelected);

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            VisualElement actionBar = fixture.Root.Q("action-bar");
            int healthIndex = CombatHudChromeFixture.ChildIndex(actionBar, actionBar.Q("character-health-row"));
            int manaIndex = CombatHudChromeFixture.ChildIndex(actionBar, actionBar.Q("character-mana-row"));
            int pipsIndex = CombatHudChromeFixture.ChildIndex(actionBar, actionBar.Q("character-ap"));
            Assert.AreEqual($"{selected.Health}/{selected.MaxHealth}", fixture.Root.Q<Label>("character-hp").text);
            Assert.AreEqual($"{selected.Mana}/{selected.MaxMana}", fixture.Root.Q<Label>("character-mana").text);
            Assert.Less(healthIndex, manaIndex);
            Assert.Less(manaIndex, pipsIndex);
            Assert.AreEqual(DisplayStyle.Flex, fixture.Root.Q("character-mana-row").style.display.value);
        }

        [Test]
        public void GivenCharacterWithZeroMaximumMana_WhenChromeRefreshes_ThenManaUiIsHidden()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character original = world.Session.Characters[world.Session.PartyMemberUids[0]];
            Character zeroMana = CombatHudChromeFixture.ReplaceWithZeroMana(world, original);
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.WithFocus(
                CombatHudChromeFixture.ReadySnapshot(world),
                zeroMana.Uid);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            var anchors = new[]
            {
                new CombatHudPlateAnchor(zeroMana.Uid, new Vector2(120f, 80f), true)
            };

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);
            fixture.Chrome.UpdatePlates(snapshot, anchors);

            // Then
            Assert.AreEqual(0, zeroMana.MaxMana);
            Assert.AreEqual(DisplayStyle.None, fixture.Root.Q("party-card-0").Q("party-mana-row").style.display.value);
            Assert.AreEqual(DisplayStyle.None, fixture.Root.Q("plate-" + zeroMana.Uid).Q("plate-mana").style.display.value);
            StringAssert.DoesNotContain("Mana ", fixture.Root.Q<Label>("inspect-body").text);
            Assert.AreEqual(DisplayStyle.None, fixture.Root.Q("character-mana-row").style.display.value);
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
        public void GivenSelectedCharacterWhoseActionBarShowsAManaAbility_WhenChromeRefreshes_ThenThatButtonKeepsTheActionPointNumberAndAddsAManaNumber()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character mage = CombatHudChromeFixture.SelectManaCaster(world);
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            Button fireball = CombatHudChromeFixture.ActionBarButton(fixture, snapshot, "s3_fireball");
            CombatLegalAction legal = CombatHudChromeFixture.LegalAction(snapshot, "s3_fireball");

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Assert.AreEqual(mage.Uid, snapshot.Selected);
            Assert.IsNotNull(fireball);
            Assert.IsNotNull(legal);
            Assert.AreEqual(legal.Cost.ToString(), fireball.Q<Label>("ability-cost").text);
            Assert.AreEqual("10", fireball.Q<Label>("ability-mana-cost").text);
            Assert.AreEqual(DisplayStyle.Flex, fireball.Q<Label>("ability-mana-cost").style.display.value);
        }

        [Test]
        public void GivenSelectedCharacterWhoseActionBarShowsAttack_WhenChromeRefreshes_ThenThatButtonShowsTheActionPointNumberAndNoManaNumber()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            Button attack = CombatHudChromeFixture.ActionBarButton(fixture, snapshot, "attack");

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Assert.IsNotNull(attack);
            Assert.AreEqual("2", attack.Q<Label>("ability-cost").text);
            Label manaCost = attack.Q<Label>("ability-mana-cost");
            Assert.IsNotNull(manaCost);
            Assert.AreEqual(string.Empty, manaCost.text);
            Assert.AreEqual(DisplayStyle.None, manaCost.style.display.value);
        }

        [Test]
        public void GivenHoveredManaAbility_WhenChromeRefreshes_ThenTheCombatHoverTooltipShowsTheManaCost()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character mage = CombatHudChromeFixture.SelectManaCaster(world);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            StringAssert.Contains("10 Mana", snapshot.LegalActions[fireball].Description);
            StringAssert.Contains("10 Mana", fixture.Root.Q<Label>("tooltip-body").text);
        }

        [Test]
        public void GivenSelectedCharacterHoveringAManaAbility_WhenChromeRefreshes_ThenTheSelectedHudShowsAManaSpendPreview()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character mage = CombatHudChromeFixture.SelectManaCaster(world);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Assert.AreEqual(10, snapshot.PreviewManaSpend);
            Assert.AreEqual($"{mage.Mana - 10}/{mage.MaxMana}", fixture.Root.Q<Label>("character-mana").text);
        }

        [Test]
        public void GivenSelectedCharacterWithZeroMaximumMana_WhenChromeRefreshes_ThenManaUiAndManaSpendPreviewStayHidden()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character original = world.Session.Characters[world.Session.PartyMemberUids[0]];
            Character zeroMana = CombatHudChromeFixture.ReplaceWithZeroMana(world, original);
            world.Session.Submit(CombatCommand.HoverAction(world.AbilityIndex(zeroMana, "attack")));
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.WithFocus(
                CombatHudChromeFixture.ReadySnapshot(world),
                zeroMana.Uid);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Assert.AreEqual(0, zeroMana.MaxMana);
            Assert.AreEqual(0, snapshot.PreviewManaSpend);
            Assert.AreEqual(DisplayStyle.None, fixture.Root.Q("character-mana-row").style.display.value);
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

        [Test]
        public void GivenHoveredAbility_WhenCombatHudRefreshes_ThenNoHoverCommandIsSubmitted()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            int attack = world.AbilityIndex(selected, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Assert.AreEqual(attack, snapshot.HoverAction);
            AssertNoHoverAction(fixture.Host.Commands);
        }

        [Test]
        public void GivenHoveredAbility_WhenCombatHudRefreshes_ThenActionBarAndTooltipReadEncounterSnapshotState()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            int attack = world.AbilityIndex(selected, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();
            CharacterSnapshot partyMember = snapshot.Character(snapshot.PartyMemberUids[0]);

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            Assert.AreEqual(snapshot.LegalActions[attack].Cost.ToString(), fixture.Root.Q<Button>("ability-0").Q<Label>("ability-cost").text);
            StringAssert.Contains(CombatHudChromeFixture.StripSizeTags(snapshot.LegalActions[attack].Description), fixture.Root.Q<Label>("tooltip-body").text);
            Assert.AreEqual($"{partyMember.Health}/{partyMember.MaxHealth}", fixture.Root.Q<Label>("party-hp").text);
            Assert.AreEqual($"AP {partyMember.Ap}/{partyMember.MaxAp}", fixture.Root.Q<Label>("party-ap").text);
        }

        [Test]
        public void GivenActionBarAbility_WhenPointerEntersThatButton_ThenHoverActionIsSubmittedForThatAbility()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.CreateWithPanel();
            fixture.Chrome.Refresh(snapshot, 0f, false, false);
            fixture.Host.Commands.Clear();
            Button attack = CombatHudChromeFixture.ActionBarButton(fixture, snapshot, "attack");
            CombatLegalAction legal = CombatHudChromeFixture.LegalAction(snapshot, "attack");
            Assert.IsNotNull(attack);
            Assert.IsNotNull(legal);
            fixture.Host.Commands.Clear();

            // When
            CombatHudChromeFixture.TryRaisePointerEnter(attack);
            Assert.Greater(fixture.Host.Commands.Count, 0, "Pointer enter did not submit HoverAction.");
            Assert.AreEqual(CombatCommandKind.HoverAction, fixture.Host.Commands[0].Kind);
            Assert.AreEqual(legal.Index, fixture.Host.Commands[0].Index);
            world.Session.Submit(fixture.Host.Commands[0]);

            CombatEncounterSnapshot hovered = CombatHudChromeFixture.ReadySnapshot(world);
            fixture.Host.Commands.Clear();
            fixture.Chrome.Refresh(hovered, 0f, false, false);

            // Then
            Assert.AreEqual(legal.Index, hovered.HoverAction);
            AssertNoHoverAction(fixture.Host.Commands);
            StringAssert.Contains(CombatHudChromeFixture.StripSizeTags(hovered.LegalActions[legal.Index].Description), fixture.Root.Q<Label>("tooltip-body").text);
            fixture.DestroyPanel();
        }

        [Test]
        public void GivenHoveredActionBarAbility_WhenPointerLeavesThatButton_ThenHoverActionClearIsSubmitted()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.CreateWithPanel();
            fixture.Chrome.Refresh(snapshot, 0f, false, false);
            Button attack = CombatHudChromeFixture.ActionBarButton(fixture, snapshot, "attack");
            CombatLegalAction legal = CombatHudChromeFixture.LegalAction(snapshot, "attack");
            world.Session.Submit(CombatCommand.HoverAction(legal.Index));
            fixture.Chrome.Refresh(CombatHudChromeFixture.ReadySnapshot(world), 0f, false, false);
            attack = CombatHudChromeFixture.ActionBarButton(fixture, CombatHudChromeFixture.ReadySnapshot(world), "attack");
            Assert.IsNotNull(attack);
            fixture.Host.Commands.Clear();

            // When
            CombatHudChromeFixture.TryRaisePointerEnter(attack);
            Assert.Greater(fixture.Host.Commands.Count, 0, "Pointer enter did not submit HoverAction.");
            world.Session.Submit(fixture.Host.Commands[0]);
            fixture.Chrome.Refresh(CombatHudChromeFixture.ReadySnapshot(world), 0f, false, false);
            attack = CombatHudChromeFixture.ActionBarButton(fixture, CombatHudChromeFixture.ReadySnapshot(world), "attack");
            Assert.IsNotNull(attack);
            fixture.Host.Commands.Clear();
            CombatHudChromeFixture.TryRaisePointerLeave(attack);
            Assert.Greater(fixture.Host.Commands.Count, 0, "Pointer leave did not submit HoverAction.");
            Assert.AreEqual(CombatCommandKind.HoverAction, fixture.Host.Commands[0].Kind);
            Assert.AreEqual(-1, fixture.Host.Commands[0].Index);
            world.Session.Submit(fixture.Host.Commands[0]);

            fixture.Host.Commands.Clear();
            fixture.Chrome.Refresh(CombatHudChromeFixture.ReadySnapshot(world), 0f, false, false);

            // Then
            Assert.AreEqual(-1, world.Session.EncounterSnapshot().HoverAction);
            AssertNoHoverAction(fixture.Host.Commands);
            Assert.IsFalse(fixture.Root.Q("tooltip").ClassListContains("visible"));
            fixture.DestroyPanel();
        }

        [Test]
        public void GivenHoverActionAlreadySetOnEncounter_WhenChromeRefreshesFromSnapshot_ThenLiveHoverActionStaysTheSame()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            int attack = world.AbilityIndex(selected, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            CombatHudChromeFixture fixture = CombatHudChromeFixture.CreateWired(world.Session);

            // When
            fixture.Chrome.Refresh(CombatHudChromeFixture.ReadySnapshot(world), 0f, false, false);

            // Then
            Assert.AreEqual(attack, world.Session.HoverAction);
            Assert.AreEqual(attack, world.Session.EncounterSnapshot().HoverAction);
        }

        [Test]
        public void GivenHoveredManaAbility_WhenChromeRefreshes_ThenTooltipShowsThatAbilityAndSelectedHudShowsManaSpendPreview()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character mage = CombatHudChromeFixture.SelectManaCaster(world);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            StringAssert.Contains("10 Mana", fixture.Root.Q<Label>("tooltip-body").text);
            Assert.AreEqual($"{mage.Mana - 10}/{mage.MaxMana}", fixture.Root.Q<Label>("character-mana").text);
        }

        [Test]
        public void GivenActionBarRebuildsWhileHoverActionIsSet_WhenChromeRefreshes_ThenSnapshotHoverPreviewStays()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character mage = CombatHudChromeFixture.SelectManaCaster(world);
            int fireball = world.AbilityIndex(mage, "s3_fireball");
            world.Session.Submit(CombatCommand.HoverAction(fireball));
            CombatHudChromeFixture fixture = CombatHudChromeFixture.CreateWired(world.Session);
            fixture.Chrome.Refresh(CombatHudChromeFixture.ReadySnapshot(world), 0f, false, false);
            Assert.AreEqual(fireball, world.Session.HoverAction);

            // When
            fixture.Chrome.InvalidateActionBar();
            fixture.RecordedCommands.Clear();
            CombatEncounterSnapshot rebuilt = CombatHudChromeFixture.ReadySnapshot(world);
            fixture.Chrome.Refresh(rebuilt, 0f, false, false);

            // Then
            Assert.AreEqual(fireball, world.Session.HoverAction);
            Assert.AreEqual(fireball, rebuilt.HoverAction);
            AssertNoHoverAction(fixture.RecordedCommands);
            StringAssert.Contains("10 Mana", fixture.Root.Q<Label>("tooltip-body").text);
        }

        [Test]
        public void GivenHoveredAbility_WhenChromeRefreshesAfterHoverPreview_ThenHudPaintDoesNotWriteHover()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            Character selected = world.SelectedCharacter();
            world.Ready(selected);
            int attack = world.AbilityIndex(selected, "attack");
            world.Session.Submit(CombatCommand.HoverAction(attack));
            CombatHudChromeFixture fixture = CombatHudChromeFixture.CreateWired(world.Session);

            // When
            fixture.RecordedCommands.Clear();
            fixture.Chrome.Refresh(CombatHudChromeFixture.ReadySnapshot(world), 0f, false, false);

            // Then
            Assert.AreEqual(attack, world.Session.HoverAction);
            AssertNoHoverAction(fixture.RecordedCommands);
        }

        [Test]
        public void GivenChromeRefresh_WhenRecordedHostCommandsAreRead_ThenThoseCommandsContainNoHoverAction()
        {
            // Given
            CombatTestWorld world = CombatHudChromeFixture.ReadyWorld();
            CombatEncounterSnapshot snapshot = CombatHudChromeFixture.ReadySnapshot(world);
            CombatHudChromeFixture fixture = CombatHudChromeFixture.Create();

            // When
            fixture.Chrome.Refresh(snapshot, 0f, false, false);

            // Then
            AssertNoHoverAction(fixture.Host.Commands);
        }

        private static void AssertNoHoverAction(IReadOnlyList<CombatCommand> commands)
        {
            for (int i = 0; i < commands.Count; i++)
            {
                Assert.AreNotEqual(CombatCommandKind.HoverAction, commands[i].Kind);
            }
        }

        private sealed class CombatHudChromeFixture
        {
            public VisualElement Root { get; }
            public CombatHudChrome Chrome { get; }
            public RecordingChromeHost Host { get; }
            public List<CombatCommand> RecordedCommands { get; }
            private GameObject panelObject;
            private PanelSettings panelSettings;

            private CombatHudChromeFixture(VisualElement root, CombatHudChrome chrome, ICombatHudChromeHost host, List<CombatCommand> recordedCommands)
            {
                this.Root = root;
                this.Chrome = chrome;
                this.Host = host as RecordingChromeHost;
                this.RecordedCommands = recordedCommands;
            }

            public static CombatHudChromeFixture Create()
            {
                VisualElement root = MakeRoot();
                var host = new RecordingChromeHost();
                var chrome = new CombatHudChrome();
                chrome.Bind(root, new HudInteractionHost(root), host, null);
                return new CombatHudChromeFixture(root, chrome, host, host.Commands);
            }

            public static CombatHudChromeFixture CreateWithPanel()
            {
                CombatHudChromeFixture fixture = Create();
                fixture.AttachPanel();
                return fixture;
            }

            public void AttachPanel()
            {
                this.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Runtime/Presentation/Shell/PanelSettings.asset");
                Assert.IsNotNull(this.panelSettings, "Combat HUD PanelSettings asset is missing.");
                this.panelObject = new GameObject("combat-hud-chrome-panel");
                UIDocument document = this.panelObject.AddComponent<UIDocument>();
                document.panelSettings = this.panelSettings;
                document.rootVisualElement.Add(this.Root);
            }

            public void DestroyPanel()
            {
                if (this.panelObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(this.panelObject);
                    this.panelObject = null;
                }
            }

            public static CombatHudChromeFixture CreateWired(CombatSession session)
            {
                VisualElement root = MakeRoot();
                var host = new SessionChromeHost(session);
                var chrome = new CombatHudChrome();
                chrome.Bind(root, new HudInteractionHost(root), host, null);
                return new CombatHudChromeFixture(root, chrome, host, host.Commands);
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

            public static Character SelectManaCaster(CombatTestWorld world)
            {
                Character mage = world.PartyMember("alden");
                for (int step = 0; step < 16; step++)
                {
                    if (world.Session.CanAct(mage.Uid))
                    {
                        world.Ready(mage);
                        world.Session.Select(mage.Uid);
                        return mage;
                    }

                    if (world.Session.Selected > 0 && world.Session.CanAct(world.Session.Selected))
                    {
                        world.Session.EndTurn();
                    }

                    TurnEntry entry = world.AdvanceTurn();
                    foreach (int uid in world.AliveIn(entry))
                    {
                        world.BeginTurnOf(uid);
                    }

                    world.Session.OnPlayerTurn();
                }

                Assert.Fail("The Mage could not act.");
                return mage;
            }

            public static CombatLegalAction LegalAction(CombatEncounterSnapshot snapshot, string abilityId)
            {
                for (int i = 0; i < snapshot.LegalActions.Count; i++)
                {
                    if (snapshot.LegalActions[i] != null && snapshot.LegalActions[i].TemplateId == abilityId)
                    {
                        return snapshot.LegalActions[i];
                    }
                }

                return null;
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

            public static CombatEncounterSnapshot WithFocus(CombatEncounterSnapshot snapshot, int uid)
            {
                return new CombatEncounterSnapshot(
                    snapshot.IsReady,
                    snapshot.IsOver,
                    snapshot.IsBusy,
                    snapshot.IsPlayerLocked,
                    uid,
                    snapshot.Pending,
                    snapshot.HoverAction,
                    snapshot.Hover,
                    uid,
                    snapshot.CurrentSide,
                    snapshot.Round,
                    snapshot.Banner,
                    snapshot.FlashText,
                    snapshot.FlashUntil,
                    snapshot.LogLines,
                    snapshot.PartyMemberUids,
                    snapshot.PresentUids,
                    snapshot.Characters,
                    snapshot.Outcome,
                    uid,
                    true,
                    snapshot.ReadyUids,
                    snapshot.LegalActions,
                    snapshot.LegalItems,
                    snapshot.PreviewSpend,
                    snapshot.Forecasts,
                    snapshot.InspectForecastLine,
                    snapshot.ActionBarSlots,
                    snapshot.PreviewManaSpend);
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
                    snapshot.ActionBarSlots,
                    snapshot.PreviewManaSpend);
            }

            public static Character ReplaceWithZeroMana(CombatTestWorld world, Character original)
            {
                ICharacterTemplate source = original.Template;
                var template = new CatalogCharacterTemplate(
                    source.Id,
                    source.DisplayName,
                    source.PresetName,
                    source.Roles,
                    source.Ai,
                    source.Color,
                    source.BodyScale,
                    source.BaseHealth,
                    0,
                    source.Power,
                    source.Toughness,
                    source.Speed,
                    source.Armor,
                    source.MoveRange,
                    source.Initiative,
                    source.AttackRange,
                    source.Equipment,
                    source.Conditions,
                    source.StartingAbilityOrbs,
                    source.Abilities);
                Character replacement = template.Create(new CharacterSpawn(
                    original.Uid,
                    original.Side,
                    original.Cell,
                    world.Session.Rules,
                    world.Session.Encounter,
                    new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                    world.Session.Catalog));
                replacement.BindEncounterEffects(world.Session.Effects);
                world.Session.Characters[original.Uid] = replacement;
                world.Ready(replacement);
                return replacement;
            }

            public static void TryRaisePointerEnter(VisualElement target)
            {
                if (target == null)
                {
                    return;
                }

                using (PointerEnterEvent evt = PointerEnterEvent.GetPooled())
                {
                    evt.target = target;
                    target.SendEvent(evt);
                }
            }

            public static void TryRaisePointerLeave(VisualElement target)
            {
                if (target == null)
                {
                    return;
                }

                using (PointerLeaveEvent evt = PointerLeaveEvent.GetPooled())
                {
                    evt.target = target;
                    target.SendEvent(evt);
                }
            }

            public static Button ActionBarButton(CombatHudChromeFixture fixture, CombatEncounterSnapshot snapshot, string abilityId)
            {
                fixture.Chrome.Refresh(snapshot, 0f, false, false);
                IReadOnlyList<ActionBarShortcut> slots = snapshot.ActionBarSlots ?? System.Array.Empty<ActionBarShortcut>();
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i] != null && slots[i].Ability != null && slots[i].Ability.Id == abilityId)
                    {
                        return fixture.Root.Q<Button>("ability-" + i);
                    }
                }

                return null;
            }

            public static int ChildIndex(VisualElement parent, VisualElement child)
            {
                Assert.IsNotNull(parent);
                Assert.IsNotNull(child);
                for (int i = 0; i < parent.childCount; i++)
                {
                    if (parent[i] == child)
                    {
                        return i;
                    }
                }

                Assert.Fail("The child is not in the parent.");
                return -1;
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
                var healthRow = Named("character-health-row");
                healthRow.Add(Named("character-hp-fill"));
                healthRow.Add(new Label { name = "character-hp" });
                actionBar.Add(healthRow);
                var manaRow = Named("character-mana-row");
                manaRow.Add(Named("character-mana-fill"));
                manaRow.Add(new Label { name = "character-mana" });
                actionBar.Add(manaRow);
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

        private sealed class SessionChromeHost : ICombatHudChromeHost
        {
            private readonly CombatSession session;

            public List<CombatCommand> Commands { get; } = new List<CombatCommand>();

            public SessionChromeHost(CombatSession session)
            {
                this.session = session;
            }

            public void NotifyUiClicked()
            {
            }

            public void Submit(CombatCommand command)
            {
                this.Commands.Add(command);
                this.session.Submit(command);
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
