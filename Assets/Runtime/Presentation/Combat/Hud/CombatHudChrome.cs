using System;
using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Party;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Combat.Hud
{
    /// <summary>
    /// Combat HUD chrome. Owns Combat drawing from EncounterSnapshot.
    /// </summary>
    public sealed class CombatHudChrome
    {
        private ICombatHudChromeHost host;
        private IHudIconSurface iconSurface;
        private HudInteractionHost iconHost;
        private VisualElement root;
        private VisualElement party;
        private VisualElement initiative;
        private VisualElement abilities;
        private VisualElement plates;
        private VisualElement characterAp;
        private VisualElement tooltip;
        private VisualElement result;
        private VisualElement logLines;
        private VisualElement flashToast;
        private VisualElement inspect;
        private Label flashText;
        private Label characterName;
        private Label characterHealthText;
        private Label characterManaText;
        private VisualElement characterHealthRow;
        private VisualElement characterManaRow;
        private Label characterApText;
        private Label characterInitial;
        private Label tooltipBody;
        private Label resultTitle;
        private Label resultBody;
        private Label inspectName;
        private Label inspectBody;
        private VisualElement characterPortraitIcon;
        private Button collectRewards;
        private readonly Dictionary<int, VisualElement> plateByUid = new Dictionary<int, VisualElement>();
        private readonly List<Button> abilityButtons = new List<Button>();
        private bool rebuildingActionBar;
        private int pointerHoverAction = -1;
        private int builtPartyMemberCount = -1;
        private int builtAbilityUid = -1;
        private int builtAbilityCount = -1;
        private int builtActionBarItemCount = -1;
        private string builtActionBarKey = "";
        private string lastLog = "";
        private string lastTimeline = "";
        private string lastSide = "";
        private int lastRound = -1;
        private int lastSelected;
        private string turnToast = "";
        private float turnToastUntil;
        private CombatEncounterSnapshot snapshot;
        private float now;
        private RejectedActionBarMark rejectedActionBarMark;

        public void Bind(VisualElement root, HudInteractionHost iconHost, ICombatHudChromeHost host, IHudIconSurface iconSurface)
        {
            this.Bind(root, iconHost, host, iconSurface, null);
        }

        public void Bind(VisualElement root, HudInteractionHost iconHost, ICombatHudChromeHost host, IHudIconSurface iconSurface, CombatFeedbackVisuals visuals)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            this.root = root;
            this.iconHost = iconHost;
            this.host = host;
            this.iconSurface = iconSurface;
            this.party = root.Q("party");
            this.initiative = root.Q("initiative");
            this.abilities = root.Q("abilities");
            this.plates = root.Q("plates");
            this.characterAp = root.Q("character-ap");
            this.tooltip = root.Q("tooltip");
            this.result = root.Q("result");
            this.logLines = root.Q("log-lines");
            this.flashToast = root.Q("flash-toast");
            this.flashText = root.Q<Label>("flash-text");
            this.inspect = root.Q("inspect");
            this.inspectName = root.Q<Label>("inspect-name");
            this.inspectBody = root.Q<Label>("inspect-body");
            this.characterName = root.Q<Label>("character-name");
            this.characterHealthText = root.Q<Label>("character-hp");
            this.characterManaText = root.Q<Label>("character-mana");
            this.characterHealthRow = root.Q("character-health-row");
            this.characterManaRow = root.Q("character-mana-row");
            this.characterApText = root.Q<Label>("character-ap-text");
            this.characterInitial = root.Q<Label>("character-initial");
            this.characterPortraitIcon = root.Q("character-portrait-icon");
            this.tooltipBody = root.Q<Label>("tooltip-body");
            this.resultTitle = root.Q<Label>("result-title");
            this.resultBody = root.Q<Label>("result-body");
            this.collectRewards = root.Q<Button>("collect-rewards");
            this.rejectedActionBarMark = new RejectedActionBarMark(visuals);
            this.ResetBuild();
        }

        public void ResetBuild()
        {
            this.builtPartyMemberCount = -1;
            this.builtAbilityUid = -1;
            this.builtAbilityCount = -1;
            this.builtActionBarItemCount = -1;
            this.builtActionBarKey = "";
            this.lastLog = "";
            this.lastTimeline = "";
            this.lastSide = "";
            this.lastRound = -1;
            this.lastSelected = 0;
            this.turnToast = "";
            this.turnToastUntil = 0f;
            this.pointerHoverAction = -1;
            this.plateByUid.Clear();
            this.abilityButtons.Clear();
        }

        public void InvalidateActionBar()
        {
            this.builtAbilityUid = -1;
            this.builtAbilityCount = -1;
        }

        public void Refresh(CombatEncounterSnapshot snapshot, float now, bool hideResultOverlay, bool partyOverlayOpen)
        {
            if (this.root == null || this.host == null || snapshot == null || !snapshot.IsReady)
            {
                return;
            }

            this.snapshot = snapshot;
            this.now = now;
            this.RefreshToast();
            this.RefreshParty();
            this.RefreshInitiative();
            this.RefreshInspect();
            this.RefreshLog();
            this.RefreshActionBar(partyOverlayOpen);
            this.rejectedActionBarMark?.Refresh(this.root, snapshot);
            this.RefreshTooltip();
            this.RefreshResult(hideResultOverlay);
        }

        public void UpdatePlates(CombatEncounterSnapshot snapshot, IReadOnlyList<CombatHudPlateAnchor> anchors)
        {
            if (this.plates == null || snapshot == null || !snapshot.IsReady || anchors == null)
            {
                return;
            }

            this.snapshot = snapshot;
            for (int i = 0; i < anchors.Count; i++)
            {
                CombatHudPlateAnchor anchor = anchors[i];
                CharacterSnapshot character = snapshot.Character(anchor.Uid);
                if (character == null)
                {
                    continue;
                }

                if (!this.plateByUid.TryGetValue(character.Uid, out VisualElement plate))
                {
                    plate = this.MakePlate(character.Uid);
                    this.plates.Add(plate);
                    this.plateByUid[character.Uid] = plate;
                }

                if (!character.IsAlive || !anchor.IsVisible)
                {
                    plate.style.display = DisplayStyle.None;
                    continue;
                }

                plate.style.display = DisplayStyle.Flex;
                plate.style.left = anchor.HudPosition.x - 74f;
                plate.style.top = anchor.HudPosition.y - 34f;
                plate.EnableInClassList("enemy", character.Side != "party");
                plate.EnableInClassList("selected", character.Uid == snapshot.Selected || character.Uid == snapshot.ActingUid);
                plate.Q<Label>("plate-name").text = character.DisplayName;
                VisualElement fill = plate.Q("plate-hp-fill");
                CombatForecast forecast = snapshot.ForecastFor(character.Uid);
                SetHpBar(fill, plate.Q("plate-hp-preview"), character, forecast.DamageMax, forecast.Heal, 82f);
                this.ApplyPlateMana(plate, character);
                Label predict = plate.Q<Label>("plate-predict");
                if (forecast.DamageMax > 0)
                {
                    predict.text = forecast.DamageMin == forecast.DamageMax
                        ? forecast.DamageMax.ToString()
                        : $"{forecast.DamageMin}-{forecast.DamageMax}";
                }
                else if (forecast.Heal > 0)
                {
                    predict.text = "+" + forecast.Heal;
                }
                else
                {
                    predict.text = "";
                }

                Label plateCondition = plate.Q<Label>("plate-condition");
                if (plateCondition != null)
                {
                    plateCondition.text = StripSizeTags(character.ConditionLine);
                }
            }
        }

        private void RefreshToast()
        {
            if (this.flashToast == null || this.flashText == null)
            {
                return;
            }

            string side = this.snapshot.CurrentSide ?? "";
            int round = this.snapshot.Round;
            int selected = this.snapshot.Selected;
            if (!this.snapshot.IsOver && (side != this.lastSide || round != this.lastRound || selected != this.lastSelected) && !string.IsNullOrEmpty(side))
            {
                bool roundChanged = round != this.lastRound && round > 0;
                this.lastSide = side;
                this.lastRound = round;
                this.lastSelected = selected;
                if (roundChanged)
                {
                    this.turnToast = "Round " + round;
                }
                else
                {
                    string group = side == "enemy" ? "Enemy Initiative Group" : "Party Initiative Group";
                    CharacterSnapshot acting = selected > 0 ? this.snapshot.Character(selected) : null;
                    if (acting != null)
                    {
                        this.turnToast = group + " · " + acting.DisplayName;
                    }
                    else
                    {
                        this.turnToast = group;
                    }
                }

                this.turnToastUntil = this.now + 1.8f;
            }

            string text = null;
            if (this.now < this.snapshot.FlashUntil && !string.IsNullOrEmpty(this.snapshot.FlashText))
            {
                text = this.snapshot.FlashText;
            }
            else if (!this.snapshot.IsOver && this.now < this.turnToastUntil)
            {
                text = this.turnToast;
            }

            if (string.IsNullOrEmpty(text))
            {
                this.flashToast.RemoveFromClassList("visible");
                return;
            }

            this.flashText.text = StripSizeTags(text);
            this.flashToast.AddToClassList("visible");
        }

        private void RefreshParty()
        {
            if (this.party == null)
            {
                return;
            }

            if (this.builtPartyMemberCount != this.snapshot.PartyMemberUids.Count)
            {
                this.party.Clear();
                for (int i = 0; i < this.snapshot.PartyMemberUids.Count; i++)
                {
                    this.party.Add(this.MakePartyCard(i));
                }

                this.builtPartyMemberCount = this.snapshot.PartyMemberUids.Count;
            }

            for (int i = 0; i < this.snapshot.PartyMemberUids.Count; i++)
            {
                VisualElement card = this.party[i];
                CharacterSnapshot character = this.snapshot.Character(this.snapshot.PartyMemberUids[i]);
                if (character == null)
                {
                    continue;
                }

                bool active = character.Uid == this.snapshot.Selected;
                bool ready = character.IsAlive && this.snapshot.CanAct(character.Uid);
                card.EnableInClassList("selected", active);
                card.EnableInClassList("ready", ready && !active);
                card.EnableInClassList("fallen", !character.IsAlive);
                card.Q<Label>("party-name").text = character.DisplayName;
                card.Q<Label>("party-class").text = character.IsAlive ? character.PresetName : "Killed";
                card.Q<Label>("party-hp").text = character.IsAlive ? $"{character.Health}/{character.MaxHealth}" : "0/" + character.MaxHealth;
                this.ApplyPartyMana(card, character);
                card.Q<Label>("party-condition").text = PartyCondition(character, active, ready);
                Label ap = card.Q<Label>("party-ap");
                if (ap != null)
                {
                    ap.text = character.IsAlive ? $"AP {character.Ap}/{character.MaxAp}" : "AP 0";
                }

                Label effects = card.Q<Label>("party-effects");
                if (effects != null)
                {
                    effects.text = StripSizeTags(character.ConditionLine);
                    effects.style.display = string.IsNullOrEmpty(effects.text) ? DisplayStyle.None : DisplayStyle.Flex;
                }

                this.ApplyPortrait(card.Q("party-portrait-icon"), card.Q<Label>("party-initial"), character);
                CombatForecast forecast = this.snapshot.ForecastFor(character.Uid);
                SetHpBar(card.Q("party-hp-fill"), card.Q("party-hp-preview"), character, forecast.DamageMax, forecast.Heal, 0f);
            }
        }

        private void ApplyPartyMana(VisualElement card, CharacterSnapshot character)
        {
            VisualElement manaRow = card.Q("party-mana-row");
            Label mana = card.Q<Label>("party-mana");
            bool showMana = character.MaxMana > 0;
            if (manaRow != null)
            {
                manaRow.style.display = showMana ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!showMana)
            {
                return;
            }

            if (mana != null)
            {
                mana.text = character.IsAlive ? $"{character.Mana}/{character.MaxMana}" : "0/" + character.MaxMana;
            }

            SetManaBar(card.Q("party-mana-fill"), character, character.Mana, 0f);
        }

        private static string PartyCondition(CharacterSnapshot snapshot, bool active, bool ready)
        {
            if (!snapshot.IsAlive)
            {
                return "Killed";
            }

            if (active)
            {
                return "Acting";
            }

            if (ready)
            {
                return "Ready";
            }

            if (snapshot.IsDone)
            {
                return "Done";
            }

            return "Waiting";
        }

        private VisualElement MakePartyCard(int index)
        {
            var card = new VisualElement { name = "party-card-" + index };
            card.AddToClassList("party-card");
            card.Add(MakePortraitFrame("party-portrait", "party-portrait-icon", "party-initial", false));
            var copy = new VisualElement();
            copy.AddToClassList("party-copy");
            var top = new VisualElement();
            top.AddToClassList("party-top");
            var name = new Label { name = "party-name" };
            name.AddToClassList("party-name");
            var condition = new Label { name = "party-condition" };
            condition.AddToClassList("party-condition");
            top.Add(name);
            top.Add(condition);
            var cls = new Label { name = "party-class" };
            cls.AddToClassList("party-class");
            var ap = new Label { name = "party-ap" };
            ap.AddToClassList("party-ap");
            var meta = new VisualElement();
            meta.AddToClassList("party-meta");
            meta.Add(cls);
            meta.Add(ap);
            var resources = new VisualElement();
            resources.AddToClassList("party-resources");
            resources.Add(MakeHpRow("party-hp-fill", "party-hp-preview", "party-hp"));
            resources.Add(MakeManaRow("party-mana-row", "party-mana-fill", "party-mana"));
            var effects = new Label { name = "party-effects" };
            effects.AddToClassList("party-effects");
            effects.enableRichText = true;
            copy.Add(top);
            copy.Add(meta);
            copy.Add(resources);
            copy.Add(effects);
            card.Add(copy);
            int captured = index;
            card.RegisterCallback<ClickEvent>(_ =>
            {
                this.host.NotifyUiClicked();
                this.host.Submit(CombatCommand.PartyClicked(captured));
            });
            return card;
        }

        private void RefreshInitiative()
        {
            if (this.initiative == null || this.snapshot.PresentUids.Count == 0)
            {
                return;
            }

            List<CharacterSnapshot> living = this.LivingOrdered();
            if (living.Count == 0)
            {
                this.initiative.Clear();
                this.lastTimeline = "";
                return;
            }

            float minWidth = 844f;
            if (this.root.layout.width > 0f)
            {
                minWidth = Mathf.Max(844f, this.root.layout.width * 0.44f);
            }

            float chipW = 68f;
            float sepW = 18f;
            int rounds = 1;
            float width = living.Count * chipW;
            while (width < minWidth && rounds < 8)
            {
                rounds++;
                width += sepW + living.Count * chipW;
            }

            string stamp = rounds + "|" + this.snapshot.Selected + "|" + this.snapshot.ActingUid;
            foreach (CharacterSnapshot character in living)
            {
                stamp += "|" + character.Uid + ":" + character.Health + ":" + (character.IsDone ? 1 : 0);
            }

            if (stamp != this.lastTimeline)
            {
                this.lastTimeline = stamp;
                this.initiative.Clear();
                bool first = true;
                for (int r = 0; r < rounds; r++)
                {
                    if (r > 0)
                    {
                        this.initiative.Add(MakeRoundBreak(r));
                    }

                    foreach (CharacterSnapshot character in living)
                    {
                        this.initiative.Add(this.MakePortraitChip(character, r, first));
                        first = false;
                    }
                }
            }

            int chipIndex = 0;
            for (int i = 0; i < this.initiative.childCount; i++)
            {
                VisualElement child = this.initiative[i];
                if (child.ClassListContains("round-break"))
                {
                    continue;
                }

                if (chipIndex >= living.Count * rounds)
                {
                    break;
                }

                int round = chipIndex / living.Count;
                CharacterSnapshot character = living[chipIndex % living.Count];
                bool current = round == 0 && (character.Uid == this.snapshot.Selected || character.Uid == this.snapshot.ActingUid);
                child.EnableInClassList("selected", current);
                child.EnableInClassList("upcoming", round > 0);
                child.EnableInClassList("spent", round == 0 && character.IsDone && character.Side == "party");
                this.ApplyPortrait(child.Q(className: "portrait-icon"), child.Q<Label>(className: "portrait-initial"), character);
                VisualElement fill = child.Q(className: "chip-hp-fill");
                if (fill != null)
                {
                    fill.EnableInClassList("enemy", character.Side != "party");
                    CombatForecast forecast = this.snapshot.ForecastFor(character.Uid);
                    SetHpBar(fill, child.Q(className: "chip-hp-preview"), character, forecast.DamageMax, forecast.Heal, 0f);
                }

                chipIndex++;
            }
        }

        private List<CharacterSnapshot> LivingOrdered()
        {
            List<CharacterSnapshot> list = this.OrderedCharacters();
            list.RemoveAll(character => !character.IsAlive);
            return list;
        }

        private List<CharacterSnapshot> OrderedCharacters()
        {
            var list = new List<CharacterSnapshot>();
            foreach (int uid in this.snapshot.PresentUids)
            {
                CharacterSnapshot character = this.snapshot.Character(uid);
                if (character != null)
                {
                    list.Add(character);
                }
            }

            list.Sort((a, b) =>
            {
                if (a.Initiative != b.Initiative)
                {
                    return b.Initiative.CompareTo(a.Initiative);
                }

                if (a.Side != b.Side)
                {
                    return a.Side == "party" ? -1 : 1;
                }

                return a.Uid.CompareTo(b.Uid);
            });
            return list;
        }

        private static VisualElement MakeRoundBreak(int round)
        {
            var mark = new VisualElement { name = "round-break-" + round };
            mark.AddToClassList("round-break");
            mark.pickingMode = PickingMode.Ignore;
            return mark;
        }

        private VisualElement MakePortraitChip(CharacterSnapshot character, int round, bool first)
        {
            var chip = new VisualElement { name = first ? "chip-" + character.Uid : "chip-" + character.Uid + "-r" + round };
            chip.AddToClassList("portrait-chip");
            chip.pickingMode = PickingMode.Ignore;
            VisualElement frame = MakePortraitFrame(
                first ? "chip-portrait" : "chip-portrait-" + character.Uid + "-r" + round,
                first ? "chip-portrait-icon" : "chip-portrait-icon-" + character.Uid + "-r" + round,
                first ? "chip-initial" : "chip-initial-" + character.Uid + "-r" + round,
                false);
            chip.Add(frame);
            var track = new VisualElement { name = first ? "chip-hp" : "chip-hp-" + character.Uid + "-r" + round };
            track.AddToClassList("chip-hp");
            var preview = new VisualElement { name = first ? "chip-hp-preview" : "chip-hp-preview-" + character.Uid + "-r" + round };
            preview.AddToClassList("chip-hp-preview");
            var fill = new VisualElement { name = first ? "chip-hp-fill" : "chip-hp-fill-" + character.Uid + "-r" + round };
            fill.AddToClassList("chip-hp-fill");
            track.Add(preview);
            track.Add(fill);
            chip.Add(track);
            return chip;
        }

        private void RefreshInspect()
        {
            if (this.inspect == null)
            {
                return;
            }

            int occupant = this.snapshot.HoverOccupant;
            if (occupant <= 0)
            {
                occupant = this.snapshot.Selected;
            }

            CharacterSnapshot character = occupant > 0 ? this.snapshot.Character(occupant) : null;
            bool hasResult = this.snapshot.Outcome != null && !string.IsNullOrEmpty(this.snapshot.Outcome.Title);
            if (occupant <= 0 || character == null || !character.IsAlive || hasResult)
            {
                this.inspect.style.display = DisplayStyle.None;
                return;
            }

            this.inspect.style.display = DisplayStyle.Flex;
            this.inspect.EnableInClassList("ally", character.Side == "party");
            this.inspectName.text = character.DisplayName;
            PartyCharacterResources readout = PartyCharacterResources.FromCombat(character);
            string resources = readout.MaxMana > 0
                ? $"Health {readout.Health}/{readout.MaxHealth}   Mana {readout.Mana}/{readout.MaxMana}   AP {readout.ActionPoints}/{readout.MaxActionPoints}   Armor {character.Armor}/{character.MaxArmor}"
                : $"Health {readout.Health}/{readout.MaxHealth}   AP {readout.ActionPoints}/{readout.MaxActionPoints}   Armor {character.Armor}/{character.MaxArmor}";
            string body = $"{character.PresetName}  ·  {character.Roles}\n{resources}   Crit {character.CritChance}%\nPower {character.Power}  Toughness {character.Toughness}  Speed {character.Speed}";
            if (character.Items.Count > 0)
            {
                var equipmentNames = new string[character.Items.Count];
                for (int i = 0; i < character.Items.Count; i++)
                {
                    equipmentNames[i] = character.Items[i].Name;
                }

                body += "\nEquipment: " + string.Join(", ", equipmentNames);
            }

            for (int i = 0; i < character.GrantedConditionNames.Count; i++)
            {
                body += "\n" + character.GrantedConditionNames[i];
            }

            string condition = character.ConditionLine;
            if (!string.IsNullOrEmpty(condition))
            {
                body += "\n" + condition;
            }

            if (!string.IsNullOrEmpty(this.snapshot.InspectForecastLine))
            {
                body += "\n" + this.snapshot.InspectForecastLine;
            }

            this.inspectBody.text = StripSizeTags(body);
        }

        private void RefreshLog()
        {
            if (this.logLines == null)
            {
                return;
            }

            string joined = string.Join("\n", this.snapshot.LogLines);
            if (joined == this.lastLog)
            {
                return;
            }

            this.lastLog = joined;
            this.logLines.Clear();
            foreach (string line in this.snapshot.LogLines)
            {
                var label = new Label();
                label.enableRichText = true;
                label.text = StripSizeTags(line);
                label.AddToClassList("log-line");
                label.AddToClassList(LogClass(line));
                label.pickingMode = PickingMode.Ignore;
                this.logLines.Add(label);
            }
        }

        private static string LogClass(string line)
        {
            string s = line.ToLowerInvariant();
            if (s.Contains("killed") || s.Contains("defeated") || s.Contains("damage") || s.Contains("hits"))
            {
                return "log-harm";
            }

            if (s.Contains("heal") || s.Contains("mend") || s.Contains("restores"))
            {
                return "log-heal";
            }

            if (s.Contains("round") || s.Contains("initiative") || s.Contains("combat:"))
            {
                return "log-meta";
            }

            if (s.Contains("moves") || s.Contains("ends the turn"))
            {
                return "log-move";
            }

            if (s.Contains("stun") || s.Contains("root") || s.Contains("taunt") || s.Contains("weaken") || s.Contains("shield"))
            {
                return "log-condition";
            }

            return "log-plain";
        }

        private void RefreshActionBar(bool partyOverlayOpen)
        {
            VisualElement bar = this.root.Q("action-bar");
            bool canShow = this.snapshot.Selected > 0 && this.snapshot.CanActSelected && !this.snapshot.IsOver;
            if (bar != null)
            {
                bar.style.display = canShow ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!canShow)
            {
                return;
            }

            CharacterSnapshot character = this.snapshot.Character(this.snapshot.Selected);
            if (this.characterName != null && character != null)
            {
                this.characterName.text = character.DisplayName;
            }

            this.ApplySelectedResources(character);

            if (character != null)
            {
                this.ApplyPortrait(this.characterPortraitIcon, this.characterInitial, character);
            }

            int spend = this.snapshot.PreviewSpend;
            if (this.characterApText != null && character != null)
            {
                this.characterApText.text = Mathf.Max(0, character.Ap - spend) + " / " + character.MaxAp + " AP";
            }

            if (character != null)
            {
                FillAp(this.characterAp, character.Ap, character.MaxAp, spend);
            }

            IReadOnlyList<ActionBarShortcut> slots = this.snapshot.ActionBarSlots ?? Array.Empty<ActionBarShortcut>();
            string slotKey = this.ActionBarSlotKey(slots);
            if (this.builtAbilityUid != this.snapshot.Selected || this.builtAbilityCount != slots.Count || this.builtActionBarKey != slotKey)
            {
                this.RebuildAbilities(slots, partyOverlayOpen);
            }

            IReadOnlyList<CombatLegalAction> legalActions = this.snapshot.LegalActions ?? Array.Empty<CombatLegalAction>();
            IReadOnlyList<CombatLegalItem> legalItems = this.snapshot.LegalItems ?? Array.Empty<CombatLegalItem>();
            for (int i = 0; i < this.abilityButtons.Count; i++)
            {
                Button btn = this.abilityButtons[i];
                ActionBarShortcut slot = i < slots.Count ? slots[i] : ActionBarShortcut.Empty;
                CombatLegalAction legal = slot != null && slot.Ability != null
                    ? this.FindLegalAction(legalActions, slot.Ability.Id)
                    : null;
                CombatLegalItem legalItem = slot != null && slot.Consumable != null
                    ? this.FindLegalItem(legalItems, slot.Consumable)
                    : null;
                string reason = legal != null ? legal.RejectionReason : (legalItem != null ? legalItem.RejectionReason : "");
                bool occupied = slot != null && !slot.IsEmpty;
                bool ok = !occupied || (legal != null && legal.IsLegal) || (legalItem != null && legalItem.IsLegal);
                int cd = legal != null ? legal.RemainingCooldown : 0;
                btn.EnableInClassList("selected", legal != null && legal.IsPending);
                btn.EnableInClassList("disabled", occupied && !ok);
                btn.tooltip = occupied ? (ok ? (legal != null ? legal.Name : slot.Consumable.Name) : reason) : "";
                Label cost = btn.Q<Label>("ability-cost");
                if (cost != null)
                {
                    cost.text = legal != null ? legal.Cost.ToString() : (legalItem != null ? legalItem.Item.UseActionPoints.ToString() : "");
                }

                Label manaCost = btn.Q<Label>("ability-mana-cost");
                if (manaCost != null)
                {
                    bool showManaCost = legal != null && legal.ManaCost > 0;
                    manaCost.text = showManaCost ? legal.ManaCost.ToString() : "";
                    manaCost.style.display = showManaCost ? DisplayStyle.Flex : DisplayStyle.None;
                }

                VisualElement cdOverlay = btn.Q("ability-cd");
                Label cdText = btn.Q<Label>("ability-cd-text");
                if (cdOverlay != null)
                {
                    cdOverlay.EnableInClassList("visible", cd > 0);
                }

                if (cdText != null)
                {
                    cdText.text = cd > 0 ? cd.ToString() : "";
                }

                if (slot != null && slot.Ability != null)
                {
                    this.SetAbilityIcon(btn.Q("ability-icon"), slot.Ability.Id);
                }
                else if (slot != null && slot.Consumable != null)
                {
                    this.SetItemIcon(btn.Q("ability-icon"), slot.Consumable);
                }
                else
                {
                    this.SetAbilityIcon(btn.Q("ability-icon"), null);
                }
            }
        }

        private void RebuildAbilities(IReadOnlyList<ActionBarShortcut> slots, bool partyOverlayOpen)
        {
            this.rebuildingActionBar = true;
            try
            {
                this.abilities.Clear();
                this.abilityButtons.Clear();
                this.builtAbilityUid = this.snapshot.Selected;
                this.builtAbilityCount = slots.Count;
                this.builtActionBarKey = this.ActionBarSlotKey(slots);
                if (!partyOverlayOpen)
                {
                    this.iconHost?.BeginSurface(this.iconSurface);
                }

                ICharacterTemplate partyMember = this.host != null ? this.host.ActionBarCharacter() : null;
                this.iconHost?.RegisterDropTarget(
                    this.abilities,
                    new HudDropTarget("action-bar", false, partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.ActionBarKinds));
                IReadOnlyList<CombatLegalAction> legalActions = this.snapshot.LegalActions ?? Array.Empty<CombatLegalAction>();
                for (int i = 0; i < slots.Count; i++)
                {
                    int slotIndex = i;
                    ActionBarShortcut slot = slots[i] ?? ActionBarShortcut.Empty;
                    var btn = new Button { name = "ability-" + i, text = "" };
                    btn.AddToClassList("ability");
                    btn.style.backgroundImage = StyleKeyword.None;
                    var icon = new VisualElement { name = "ability-icon" };
                    icon.AddToClassList("ability-icon");
                    icon.pickingMode = PickingMode.Ignore;
                    var cdOverlay = new VisualElement { name = "ability-cd" };
                    cdOverlay.AddToClassList("ability-cd");
                    cdOverlay.pickingMode = PickingMode.Ignore;
                    var cdText = new Label { name = "ability-cd-text" };
                    cdText.AddToClassList("ability-cd-text");
                    cdText.pickingMode = PickingMode.Ignore;
                    cdOverlay.Add(cdText);
                    var key = new Label((i + 1).ToString()) { name = "ability-key" };
                    key.AddToClassList("ability-key");
                    key.pickingMode = PickingMode.Ignore;
                    var cost = new Label { name = "ability-cost" };
                    cost.AddToClassList("ability-cost");
                    cost.pickingMode = PickingMode.Ignore;
                    var manaCost = new Label { name = "ability-mana-cost" };
                    manaCost.AddToClassList("ability-mana-cost");
                    manaCost.pickingMode = PickingMode.Ignore;
                    btn.Add(icon);
                    btn.Add(cdOverlay);
                    btn.Add(key);
                    btn.Add(cost);
                    btn.Add(manaCost);
                    CombatLegalAction legal = slot.Ability != null ? this.FindLegalAction(legalActions, slot.Ability.Id) : null;
                    int hoverIndex = legal != null ? legal.Index : -1;
                    btn.RegisterCallback<PointerEnterEvent>(_ =>
                    {
                        if (this.rebuildingActionBar)
                        {
                            return;
                        }

                        this.pointerHoverAction = hoverIndex;
                        this.host.Submit(CombatCommand.HoverAction(hoverIndex));
                    });
                    btn.RegisterCallback<PointerLeaveEvent>(_ =>
                    {
                        if (this.rebuildingActionBar)
                        {
                            return;
                        }

                        if (this.pointerHoverAction != hoverIndex)
                        {
                            return;
                        }

                        this.pointerHoverAction = -1;
                        this.host.Submit(CombatCommand.HoverAction(-1));
                    });
                    HudIconPayload payload = null;
                    if (slot.Ability != null)
                    {
                        Sprite sprite = this.host.AbilitySprite(slot.Ability.Id);
                        payload = new HudIconPayload(
                            HudIconKind.Ability,
                            "action-bar",
                            false,
                            sprite,
                            slot.Ability.Name,
                            null,
                            slot.Ability,
                            null,
                            partyMember,
                            slotIndex.ToString(),
                            false,
                            slotIndex);
                    }
                    else if (slot.Consumable != null)
                    {
                        Sprite sprite = this.host.ItemSprite(slot.Consumable);
                        payload = new HudIconPayload(
                            HudIconKind.Consumable,
                            "action-bar",
                            false,
                            sprite,
                            slot.Consumable.Name,
                            slot.Consumable,
                            null,
                            null,
                            partyMember,
                            slotIndex.ToString(),
                            false,
                            slotIndex);
                    }

                    if (payload != null)
                    {
                        this.iconHost?.BindIcon(btn, payload, true);
                    }

                    this.iconHost?.RegisterDropTarget(
                        btn,
                        new HudDropTarget(
                            "action-bar",
                            slot.IsEmpty,
                            partyMember,
                            null,
                            EquipmentSlot.Weapon,
                            false,
                            ActionButtonKinds.ActionBarKinds,
                            slotIndex));
                    this.abilities.Add(btn);
                    this.abilityButtons.Add(btn);
                }

                this.builtActionBarItemCount = slots.Count;
                this.pointerHoverAction = this.snapshot.HoverAction;
            }
            finally
            {
                this.rebuildingActionBar = false;
            }
        }

        private CombatLegalAction FindLegalAction(IReadOnlyList<CombatLegalAction> legalActions, string templateId)
        {
            for (int i = 0; i < legalActions.Count; i++)
            {
                if (legalActions[i] != null && legalActions[i].TemplateId == templateId)
                {
                    return legalActions[i];
                }
            }

            return null;
        }

        private CombatLegalItem FindLegalItem(IReadOnlyList<CombatLegalItem> legalItems, IItemTemplate item)
        {
            for (int i = 0; i < legalItems.Count; i++)
            {
                if (legalItems[i] != null && legalItems[i].Item != null && legalItems[i].Item.Id == item.Id)
                {
                    return legalItems[i];
                }
            }

            return null;
        }

        private string ActionBarSlotKey(IReadOnlyList<ActionBarShortcut> slots)
        {
            if (slots == null || slots.Count == 0)
            {
                return "";
            }

            var key = new System.Text.StringBuilder();
            for (int i = 0; i < slots.Count; i++)
            {
                if (i > 0)
                {
                    key.Append('|');
                }

                ActionBarShortcut slot = slots[i];
                if (slot == null || slot.IsEmpty)
                {
                    key.Append('-');
                }
                else if (slot.Ability != null)
                {
                    key.Append(slot.Ability.Id);
                }
                else if (slot.Consumable != null)
                {
                    key.Append(slot.Consumable.Id);
                }
            }

            return key.ToString();
        }

        private void RefreshTooltip()
        {
            if (this.tooltip == null)
            {
                return;
            }

            string text = null;
            int previewAbility = this.snapshot.HoverAction >= 0 ? this.snapshot.HoverAction : this.snapshot.Pending;
            if (previewAbility >= 0 && this.snapshot.Selected > 0 && this.snapshot.LegalActions != null)
            {
                for (int i = 0; i < this.snapshot.LegalActions.Count; i++)
                {
                    CombatLegalAction legal = this.snapshot.LegalActions[i];
                    if (legal != null && legal.Index == previewAbility)
                    {
                        text = legal.Description;
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(text))
            {
                this.tooltip.RemoveFromClassList("visible");
                return;
            }

            this.tooltipBody.text = StripSizeTags(text);
            this.tooltip.AddToClassList("visible");
            this.tooltip.style.left = this.root.layout.width * 0.5f - 170f;
            this.tooltip.style.top = this.root.layout.height - 240f;
        }

        private void RefreshResult(bool hideResultOverlay)
        {
            if (this.result == null)
            {
                return;
            }

            string title = this.snapshot.Outcome != null ? this.snapshot.Outcome.Title : "";
            bool show = !string.IsNullOrEmpty(title) && !hideResultOverlay;
            this.result.EnableInClassList("visible", show);
            if (!show)
            {
                return;
            }

            this.resultTitle.text = title;
            this.resultTitle.EnableInClassList("victory", title == "Victory");
            this.resultTitle.EnableInClassList("defeat", title != "Victory");
            this.resultBody.text = this.snapshot.Outcome.Body ?? "";
            if (this.collectRewards != null)
            {
                this.collectRewards.text = title == "Victory" ? "Collect Reward" : "Continue";
            }
        }

        private VisualElement MakePlate(int uid)
        {
            var plate = new VisualElement { name = "plate-" + uid };
            plate.AddToClassList("plate");
            plate.pickingMode = PickingMode.Ignore;
            var name = new Label { name = "plate-name" };
            name.AddToClassList("plate-name");
            name.pickingMode = PickingMode.Ignore;
            var track = new VisualElement { name = "plate-hp" };
            track.AddToClassList("plate-hp");
            track.pickingMode = PickingMode.Ignore;
            var preview = new VisualElement { name = "plate-hp-preview" };
            preview.AddToClassList("plate-hp-preview");
            preview.pickingMode = PickingMode.Ignore;
            var fill = new VisualElement { name = "plate-hp-fill" };
            fill.AddToClassList("plate-hp-fill");
            fill.pickingMode = PickingMode.Ignore;
            track.Add(preview);
            track.Add(fill);
            var predict = new Label { name = "plate-predict" };
            predict.AddToClassList("plate-predict");
            predict.pickingMode = PickingMode.Ignore;
            var condition = new Label { name = "plate-condition" };
            condition.AddToClassList("plate-condition");
            condition.pickingMode = PickingMode.Ignore;
            condition.enableRichText = true;
            var manaTrack = new VisualElement { name = "plate-mana" };
            manaTrack.AddToClassList("plate-mana");
            manaTrack.pickingMode = PickingMode.Ignore;
            var manaFill = new VisualElement { name = "plate-mana-fill" };
            manaFill.AddToClassList("plate-mana-fill");
            manaFill.pickingMode = PickingMode.Ignore;
            manaTrack.Add(manaFill);
            plate.Add(name);
            plate.Add(track);
            plate.Add(manaTrack);
            plate.Add(predict);
            plate.Add(condition);
            return plate;
        }

        private void ApplyPlateMana(VisualElement plate, CharacterSnapshot character)
        {
            VisualElement manaTrack = plate.Q("plate-mana");
            bool showMana = character.MaxMana > 0;
            if (manaTrack != null)
            {
                manaTrack.style.display = showMana ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (showMana)
            {
                SetManaBar(plate.Q("plate-mana-fill"), character, character.Mana, 82f);
            }
        }

        private void ApplySelectedResources(CharacterSnapshot character)
        {
            if (character == null)
            {
                return;
            }

            if (this.characterHealthText != null)
            {
                this.characterHealthText.text = $"{character.Health}/{character.MaxHealth}";
            }

            if (this.characterHealthRow != null)
            {
                SetHpBar(this.characterHealthRow.Q("character-hp-fill"), null, character, 0, 0, 0f);
            }

            bool showMana = character.MaxMana > 0;
            if (this.characterManaRow != null)
            {
                this.characterManaRow.style.display = showMana ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!showMana)
            {
                return;
            }

            int manaSpend = this.snapshot != null ? this.snapshot.PreviewManaSpend : 0;
            int previewMana = Mathf.Max(0, character.Mana - Mathf.Max(0, manaSpend));
            if (this.characterManaText != null)
            {
                this.characterManaText.text = $"{previewMana}/{character.MaxMana}";
            }

            if (this.characterManaRow != null)
            {
                SetManaBar(this.characterManaRow.Q("character-mana-fill"), character, previewMana, 0f);
            }
        }

        private void SetAbilityIcon(VisualElement icon, string templateId)
        {
            if (icon == null)
            {
                return;
            }

            Sprite sprite = !string.IsNullOrEmpty(templateId) ? this.host.AbilitySprite(templateId) : null;
            this.SetIconSprite(icon, sprite);
        }

        private void SetItemIcon(VisualElement icon, IItemTemplate item)
        {
            Sprite sprite = item != null && this.host != null ? this.host.ItemSprite(item) : null;
            this.SetIconSprite(icon, sprite);
        }

        private void SetIconSprite(VisualElement icon, Sprite sprite)
        {
            if (icon == null)
            {
                return;
            }

            if (sprite != null)
            {
                icon.style.backgroundImage = new StyleBackground(sprite);
            }
            else
            {
                icon.style.backgroundImage = StyleKeyword.None;
            }
        }

        private void ApplyPortrait(VisualElement icon, Label initial, CharacterSnapshot snapshot)
        {
            if (icon == null || snapshot == null)
            {
                return;
            }

            Texture2D portrait = this.host.PortraitFor(snapshot.Uid);
            if (portrait != null)
            {
                icon.style.backgroundImage = portrait;
                icon.style.backgroundColor = Color.clear;
                icon.style.unityBackgroundImageTintColor = Color.white;
                if (initial != null)
                {
                    initial.style.display = DisplayStyle.None;
                }
            }
            else
            {
                icon.style.backgroundImage = StyleKeyword.None;
                icon.style.backgroundColor = ColorUtil.ToUnity(snapshot.Color);
                if (initial != null)
                {
                    initial.style.display = DisplayStyle.Flex;
                    initial.text = Initial(snapshot.DisplayName);
                }
            }
        }

        private static VisualElement MakePortraitFrame(string frameName, string iconName, string initialName, bool large)
        {
            var frame = new VisualElement { name = frameName };
            frame.AddToClassList("portrait-frame");
            if (large)
            {
                frame.AddToClassList("portrait-lg");
            }

            var icon = new VisualElement { name = iconName };
            icon.AddToClassList("portrait-icon");
            icon.pickingMode = PickingMode.Ignore;
            var initial = new Label { name = initialName };
            initial.AddToClassList("portrait-initial");
            initial.pickingMode = PickingMode.Ignore;
            frame.Add(icon);
            frame.Add(initial);
            return frame;
        }

        private static VisualElement MakeManaRow(string rowName, string fillName, string textName)
        {
            var manaRow = new VisualElement { name = rowName };
            manaRow.AddToClassList("hp-row");
            manaRow.AddToClassList("mana-row");
            var track = new VisualElement();
            track.AddToClassList("hp-track");
            track.AddToClassList("mana-track");
            var fill = new VisualElement { name = fillName };
            fill.AddToClassList("mana-fill");
            track.Add(fill);
            var mana = new Label { name = textName };
            mana.AddToClassList("hp-text");
            mana.AddToClassList("mana-text");
            manaRow.Add(track);
            manaRow.Add(mana);
            return manaRow;
        }

        private static VisualElement MakeHpRow(string fillName, string previewName, string textName)
        {
            var hpRow = new VisualElement();
            hpRow.AddToClassList("hp-row");
            var track = new VisualElement();
            track.AddToClassList("hp-track");
            var preview = new VisualElement { name = previewName };
            preview.AddToClassList("hp-preview");
            var fill = new VisualElement { name = fillName };
            fill.AddToClassList("hp-fill");
            track.Add(preview);
            track.Add(fill);
            var hp = new Label { name = textName };
            hp.AddToClassList("hp-text");
            hpRow.Add(track);
            hpRow.Add(hp);
            return hpRow;
        }

        private static void FillAp(VisualElement row, int ap, int maxAp, int spend)
        {
            if (row == null)
            {
                return;
            }

            if (row.childCount != maxAp)
            {
                row.Clear();
                for (int i = 0; i < maxAp; i++)
                {
                    var pip = new VisualElement();
                    pip.AddToClassList("ap-pip");
                    row.Add(pip);
                }
            }

            int keep = Mathf.Max(0, ap - Mathf.Max(0, spend));
            for (int i = 0; i < row.childCount; i++)
            {
                row[i].EnableInClassList("filled", i < keep);
                row[i].EnableInClassList("spend", i >= keep && i < ap);
            }
        }

        private static void SetManaBar(VisualElement fill, CharacterSnapshot snapshot, int shownMana, float maxWidth)
        {
            if (fill == null || snapshot == null || snapshot.MaxMana <= 0)
            {
                return;
            }

            float current = Mathf.Clamp01((float)shownMana / snapshot.MaxMana);
            SetFill(fill, current, maxWidth > 0f ? Mathf.Max(0f, maxWidth - 2f) : 0f);
        }

        private static void SetHpBar(VisualElement fill, VisualElement preview, CharacterSnapshot snapshot, int damage, int heal, float maxWidth)
        {
            if (fill == null || snapshot == null || snapshot.MaxHealth <= 0)
            {
                return;
            }

            float current = Mathf.Clamp01((float)snapshot.Health / snapshot.MaxHealth);
            float shown = current;
            float previewAmt = current;
            if (preview != null)
            {
                preview.EnableInClassList("damage", damage > 0);
                preview.EnableInClassList("heal", heal > 0 && damage <= 0);
                if (damage > 0)
                {
                    shown = Mathf.Clamp01((float)Mathf.Max(0, snapshot.Health - damage) / snapshot.MaxHealth);
                    previewAmt = current;
                }
                else if (heal > 0)
                {
                    shown = current;
                    previewAmt = Mathf.Clamp01((float)Mathf.Min(snapshot.MaxHealth, snapshot.Health + heal) / snapshot.MaxHealth);
                }
                else
                {
                    previewAmt = 0f;
                }

                SetFill(preview, previewAmt, maxWidth);
            }

            SetFill(fill, shown, maxWidth > 0f ? Mathf.Max(0f, maxWidth - 2f) : 0f);
        }

        private static void SetFill(VisualElement fill, float t, float maxWidth = 0f)
        {
            if (fill == null)
            {
                return;
            }

            t = Mathf.Clamp01(t);
            if (maxWidth > 0f)
            {
                fill.style.width = maxWidth * t;
            }
            else
            {
                fill.style.width = Length.Percent(t * 100f);
            }
        }

        private static string StripSizeTags(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return "";
            }

            return s.Replace("<size=12>", "").Replace("<size=13>", "").Replace("</size>", "");
        }

        private static string Initial(string name)
        {
            return string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
        }
    }
}
