using System.Collections;
using System.IO;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Presentation;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Play Mode driver that captures Town, Party, and Combat stills from the production HUD.
    /// </summary>
    public sealed class Tac198CaptureDriver
    {
        public string Output;
        public string Phase;

        public IEnumerator Run()
        {
            Directory.CreateDirectory(this.Output);
            yield return this.LoadScene();
            int[][] sizes = { new[] { 1280, 720 }, new[] { 1920, 1080 } };
            for (int i = 0; i < sizes.Length; i++)
            {
                yield return this.CaptureTown(sizes[i][0], sizes[i][1]);
                yield return this.CaptureParty(sizes[i][0], sizes[i][1]);
            }

            yield return this.EnterCombat();
            for (int i = 0; i < sizes.Length; i++)
            {
                yield return this.CaptureCombat(sizes[i][0], sizes[i][1]);
            }

            Time.timeScale = 1f;
            EditorApplication.Exit(0);
        }

        private IEnumerator LoadScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene");
            while (load != null && !load.isDone)
            {
                yield return null;
            }

            for (int i = 0; i < 12; i++)
            {
                yield return null;
            }
        }

        private IEnumerator CaptureTown(int width, int height)
        {
            Tac93RejectedMarkCapture.SetGameViewSize(width, height);
            CombatHud hud = this.FindHud();
            if (hud.Root.Q("title-screen").ClassListContains("visible"))
            {
                this.Click(hud, "title-start");
                yield return this.WaitFrames(8);
            }

            yield return this.Capture("town", width, height);
        }

        private IEnumerator CaptureParty(int width, int height)
        {
            Tac93RejectedMarkCapture.SetGameViewSize(width, height);
            CombatHud hud = this.FindHud();
            if (!hud.Root.Q("town-screen").ClassListContains("visible") && !hud.IsPartyOpen)
            {
                this.Click(hud, "title-start");
                yield return this.WaitFrames(6);
            }

            if (!hud.IsPartyOpen)
            {
                this.Click(hud, "town-party");
                yield return this.WaitFrames(8);
            }

            this.SelectFirstTownPartyMember(hud);
            hud.Refresh();
            yield return this.WaitFrames(4);
            this.DumpPartyReadout(hud, width, height, "party-readout");
            yield return this.Capture("party", width, height);
            ScrollView partyScroll = hud.Root.Q<ScrollView>("party-character-scroll");
            VisualElement lastSeat = hud.Root.Q("prepare-seat-3") ?? hud.Root.Q("prepare-seat-2");
            if (partyScroll != null && lastSeat != null)
            {
                partyScroll.ScrollTo(lastSeat);
                yield return this.WaitFrames(4);
                partyScroll.ScrollTo(lastSeat);
                yield return this.WaitFrames(4);
                yield return this.Capture("party-list", width, height);
                partyScroll.scrollOffset = Vector2.zero;
                yield return this.WaitFrames(2);
            }
            ScrollView paperdoll = hud.Root.Q<ScrollView>("build-paperdoll-scroll");
            VisualElement resources = hud.Root.Q("build-resource-bars");
            if (paperdoll != null && resources != null)
            {
                paperdoll.ScrollTo(resources);
                yield return this.WaitFrames(2);
                yield return this.Capture("party-stats", width, height);
                paperdoll.scrollOffset = Vector2.zero;
                yield return this.WaitFrames(2);
            }
            this.Click(hud, "build-close");
            yield return this.WaitFrames(4);
        }

        private IEnumerator EnterCombat()
        {
            CombatHud hud = this.FindHud();
            if (hud.IsPartyOpen)
            {
                this.Click(hud, "build-close");
                yield return this.WaitFrames(4);
            }

            if (hud.Root.Q("town-screen").ClassListContains("visible"))
            {
                this.Click(hud, "town-embark");
                yield return this.WaitFrames(12);
            }

            yield return this.EnterSkirmishThroughOutset(hud);

            for (int i = 0; i < 1200; i++)
            {
                if (hud.Root.Q("action-bar").resolvedStyle.display != DisplayStyle.None
                    && hud.Root.Q("party").childCount > 0)
                {
                    break;
                }

                yield return null;
            }

            Time.timeScale = 0f;
        }

        private IEnumerator EnterSkirmishThroughOutset(CombatHud hud)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                VisualElement skirmish = null;
                for (int i = 0; i < 60 && skirmish == null; i++)
                {
                    skirmish = this.FindSkirmishDoor(hud);
                    if (skirmish == null && this.FindDoorByType(hud, "Campsite") != null)
                    {
                        break;
                    }

                    if (skirmish == null)
                    {
                        yield return null;
                    }
                }

                if (skirmish != null)
                {
                    using (ClickEvent click = ClickEvent.GetPooled())
                    {
                        click.target = skirmish;
                        skirmish.SendEvent(click);
                    }

                    yield break;
                }

                VisualElement campsite = this.FindDoorByType(hud, "Campsite");
                if (campsite == null)
                {
                    yield break;
                }

                using (ClickEvent campsiteClick = ClickEvent.GetPooled())
                {
                    campsiteClick.target = campsite;
                    campsite.SendEvent(campsiteClick);
                }

                for (int i = 0; i < 60; i++)
                {
                    if (hud.Root.Q("campsite-screen").ClassListContains("visible"))
                    {
                        break;
                    }

                    yield return null;
                }

                this.Click(hud, "campsite-continue");
                for (int i = 0; i < 60; i++)
                {
                    if (hud.Root.Q("outset-screen").ClassListContains("visible"))
                    {
                        break;
                    }

                    yield return null;
                }
            }
        }

        private IEnumerator CaptureCombat(int width, int height)
        {
            Tac93RejectedMarkCapture.SetGameViewSize(width, height);
            yield return this.WaitFrames(8);
            CombatHud hud = this.FindHud();
            this.CollapseCombatLog(hud);
            for (int i = 0; i < 120; i++)
            {
                Label inspectNameReady = hud.Root.Q<Label>("inspect-name");
                Label characterNameReady = hud.Root.Q<Label>("character-name");
                if (inspectNameReady != null
                    && characterNameReady != null
                    && !string.IsNullOrEmpty(inspectNameReady.text)
                    && !string.IsNullOrEmpty(characterNameReady.text)
                    && hud.Root.Q("action-bar").resolvedStyle.display != DisplayStyle.None)
                {
                    break;
                }

                yield return null;
            }

            Label selectedName = hud.Root.Q<Label>("character-name");
            VisualElement card = this.FindPartyCardNamed(hud, selectedName != null ? selectedName.text : null);
            if (card == null)
            {
                card = this.FindLivingPartyCard(hud);
            }

            if (card != null)
            {
                using (ClickEvent click = ClickEvent.GetPooled())
                {
                    click.target = card;
                    card.SendEvent(click);
                }

                yield return this.WaitFrames(4);
            }

            this.DumpCombatReadout(hud, width, height);
            yield return this.Capture("combat", width, height);
            yield return this.CaptureInspectStill(hud, width, height);
            this.Click(hud, "hud-party");
            yield return this.WaitFrames(6);
            hud.Refresh();
            yield return this.WaitFrames(4);
            Label inspectName = hud.Root.Q<Label>("inspect-name");
            this.SelectRemainingPartyNamed(hud, inspectName != null ? inspectName.text : null);
            hud.Refresh();
            yield return this.WaitFrames(4);
            ScrollView paperdoll = hud.Root.Q<ScrollView>("build-paperdoll-scroll");
            VisualElement resources = hud.Root.Q("build-resource-bars");
            if (paperdoll != null && resources != null)
            {
                paperdoll.ScrollTo(resources);
                yield return this.WaitFrames(4);
            }

            this.DumpPartyReadout(hud, width, height, "combat-party-readout");
            yield return this.Capture("combat-party", width, height);
            this.Click(hud, "build-close");
            yield return this.WaitFrames(4);
        }

        private void CollapseCombatLog(CombatHud hud)
        {
            VisualElement combatLog = hud.Root.Q("combat-log");
            if (combatLog != null && !combatLog.ClassListContains("collapsed"))
            {
                this.Click(hud, "log-toggle");
            }
        }

        private void SelectRemainingPartyNamed(CombatHud hud, string displayName)
        {
            if (string.IsNullOrEmpty(displayName) || hud.PartyLoadout == null)
            {
                return;
            }

            ICharacterTemplate member = this.FindPartyMemberNamed(displayName);
            if (member != null)
            {
                hud.PartyLoadout.SelectPartyMember(member);
            }
        }

        private ICharacterTemplate FindPartyMemberNamed(string displayName)
        {
            Tactics.Runtime.Presentation.Application app = Object.FindAnyObjectByType<Tactics.Runtime.Presentation.Application>();
            if (app == null)
            {
                return null;
            }

            System.Reflection.FieldInfo field = typeof(Tactics.Runtime.Presentation.Application).GetField(
                "game",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            GameSession game = field != null ? field.GetValue(app) as GameSession : null;
            if (game == null)
            {
                return null;
            }

            for (int i = 0; i < game.Party.PartyMembers.Count; i++)
            {
                if (game.Party.PartyMembers[i].DisplayName == displayName)
                {
                    return game.Party.PartyMembers[i];
                }
            }

            return null;
        }

        private IEnumerator Capture(string screen, int width, int height)
        {
            yield return this.WaitFrames(4);
            string path = Path.Combine(this.Output, this.Phase + "-" + screen + "-" + width + "x" + height + ".png");
            Texture2D still = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, still.EncodeToPNG());
            Object.DestroyImmediate(still);
            yield return this.WaitFrames(2);
        }

        private IEnumerator CaptureInspectStill(CombatHud hud, int width, int height)
        {
            Label inspectName = hud.Root.Q<Label>("inspect-name");
            string current = inspectName != null ? inspectName.text : null;
            VisualElement other = this.FindOtherLivingPartyCard(hud, current);
            if (other != null)
            {
                using (ClickEvent click = ClickEvent.GetPooled())
                {
                    click.target = other;
                    other.SendEvent(click);
                }

                yield return this.WaitFrames(6);
                hud.Refresh();
                yield return this.WaitFrames(4);
            }

            this.DumpCombatReadout(hud, width, height, "combat-inspect-readout");
            yield return this.Capture("combat-inspect", width, height);
        }

        private void SelectFirstTownPartyMember(CombatHud hud)
        {
            Tactics.Runtime.Presentation.Application app = Object.FindAnyObjectByType<Tactics.Runtime.Presentation.Application>();
            if (app == null || hud.PartyLoadout == null)
            {
                return;
            }

            System.Reflection.FieldInfo field = typeof(Tactics.Runtime.Presentation.Application).GetField(
                "game",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            GameSession game = field != null ? field.GetValue(app) as GameSession : null;
            if (game == null || game.Party.PartyMembers.Count == 0)
            {
                return;
            }

            hud.PartyLoadout.SelectPartyMember(game.Party.PartyMembers[0]);
        }

        private VisualElement FindOtherLivingPartyCard(CombatHud hud, string currentName)
        {
            VisualElement party = hud.Root.Q("party");
            if (party == null)
            {
                return null;
            }

            for (int i = 0; i < party.childCount; i++)
            {
                Label name = party[i].Q<Label>("party-name");
                Label condition = party[i].Q<Label>("party-condition");
                if (name != null
                    && !string.IsNullOrEmpty(name.text)
                    && name.text != currentName
                    && (condition == null || condition.text != "Killed"))
                {
                    return party[i];
                }
            }

            return null;
        }

        private void DumpPartyReadout(CombatHud hud, int width, int height, string fileStem)
        {
            var lines = new System.Text.StringBuilder();
            Label seatHealth = hud.Root.Q("prepare-seat-0") != null
                ? hud.Root.Q("prepare-seat-0").Q<Label>("prepare-seat-health")
                : null;
            lines.Append("seat0=").Append(seatHealth != null ? seatHealth.text : "missing").Append('\n');
            VisualElement remaining = hud.Root.Q("build-partyMember-row");
            if (remaining != null && remaining.resolvedStyle.display != DisplayStyle.None)
            {
                for (int i = 0; i < remaining.childCount; i++)
                {
                    Label remainingName = remaining[i].Q<Label>(className: "build-partyMember-name");
                    Label remainingHealth = remaining[i].Q<Label>("build-partyMember-health");
                    Label remainingMana = remaining[i].Q<Label>("build-partyMember-mana");
                    lines.Append("remaining").Append(i).Append('=')
                        .Append(remainingName != null ? remainingName.text : "missing")
                        .Append(' ')
                        .Append(remainingHealth != null ? remainingHealth.text : "missing")
                        .Append(' ')
                        .Append(remainingMana != null ? remainingMana.text : "missing")
                        .Append('\n');
                }
            }

            VisualElement bars = hud.Root.Q("build-resource-bars");
            if (bars != null)
            {
                for (int i = 0; i < bars.childCount; i++)
                {
                    Label caption = bars[i].Q<Label>(className: "build-resource-label");
                    Label value = bars[i].Q<Label>(className: "build-resource-value");
                    if (caption != null && value != null)
                    {
                        lines.Append(caption.text).Append('=').Append(value.text).Append('\n');
                    }
                }
            }

            Label selectedName = hud.Root.Q<Label>("build-partyMember-name");
            lines.Append("selected=").Append(selectedName != null ? selectedName.text : "missing").Append('\n');
            File.WriteAllText(
                Path.Combine(this.Output, this.Phase + "-" + fileStem + "-" + width + "x" + height + ".txt"),
                lines.ToString());
        }

        private VisualElement FindSkirmishDoor(CombatHud hud)
        {
            return this.FindDoorByType(hud, "Skirmish");
        }

        private VisualElement FindDoorByType(CombatHud hud, string doorType)
        {
            for (int i = 0; i < 2; i++)
            {
                Label type = hud.Root.Q<Label>("outset-door-" + i + "-type");
                if (type != null && type.text == doorType)
                {
                    return hud.Root.Q("outset-door-" + i);
                }
            }

            return null;
        }

        private VisualElement FindPartyCardNamed(CombatHud hud, string displayName)
        {
            VisualElement party = hud.Root.Q("party");
            if (party == null || string.IsNullOrEmpty(displayName))
            {
                return null;
            }

            for (int i = 0; i < party.childCount; i++)
            {
                Label name = party[i].Q<Label>("party-name");
                if (name != null && name.text == displayName)
                {
                    return party[i];
                }
            }

            return null;
        }

        private VisualElement FindLivingPartyCard(CombatHud hud)
        {
            VisualElement party = hud.Root.Q("party");
            if (party == null)
            {
                return null;
            }

            for (int i = 0; i < party.childCount; i++)
            {
                Label health = party[i].Q<Label>("party-hp");
                if (health != null && !health.text.StartsWith("0/"))
                {
                    return party[i];
                }
            }

            return party.childCount > 0 ? party[0] : null;
        }

        private void DumpCombatReadout(CombatHud hud, int width, int height)
        {
            this.DumpCombatReadout(hud, width, height, "combat-readout");
        }

        private void DumpCombatReadout(CombatHud hud, int width, int height, string fileStem)
        {
            Label inspectName = hud.Root.Q<Label>("inspect-name");
            VisualElement card = this.FindPartyCardNamed(hud, inspectName != null ? inspectName.text : null);
            if (card == null)
            {
                card = this.FindLivingPartyCard(hud);
            }
            Label inspectBody = hud.Root.Q<Label>("inspect-body");
            Label cardHealth = card != null ? card.Q<Label>("party-hp") : null;
            Label cardMana = card != null ? card.Q<Label>("party-mana") : null;
            Label cardAp = card != null ? card.Q<Label>("party-ap") : null;
            File.WriteAllText(
                Path.Combine(this.Output, this.Phase + "-" + fileStem + "-" + width + "x" + height + ".txt"),
                "cardHealth=" + (cardHealth != null ? cardHealth.text : "missing")
                    + "\ncardMana=" + (cardMana != null ? cardMana.text : "missing")
                    + "\ncardAp=" + (cardAp != null ? cardAp.text : "missing")
                    + "\ninspect=" + (inspectName != null ? inspectName.text : "missing")
                    + "\n" + (inspectBody != null ? inspectBody.text : "missing"));
        }

        private CombatHud FindHud()
        {
            CombatHud hud = Object.FindAnyObjectByType<CombatHud>();
            if (hud == null || hud.Root == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing CombatHud.");
            }

            return hud;
        }

        private void Click(CombatHud hud, string buttonName)
        {
            Button button = hud.Root.Q<Button>(buttonName);
            if (button == null)
            {
                throw new System.InvalidOperationException("Missing button " + buttonName);
            }

            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private IEnumerator WaitFrames(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
        }
    }
}
