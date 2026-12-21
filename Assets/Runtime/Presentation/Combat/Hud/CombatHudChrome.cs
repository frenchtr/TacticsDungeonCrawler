using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Combat.Hud
{
    /// <summary>
    /// Combat chrome that reads Combat Encounter snapshots and legal actions.
    /// </summary>
    public sealed class CombatHudChrome
    {
        private readonly CombatHud hud;

        public CombatHudChrome(CombatHud hud)
        {
            this.hud = hud;
        }

        public void Refresh()
        {
            this.hud.Session.Submit(CombatCommand.HoverAction(this.hud.HoverAbility));
            this.RefreshToast();
            this.RefreshParty();
            this.RefreshInitiative();
            this.RefreshInspect();
            this.RefreshLog();
            this.RefreshActionBar();
            this.RefreshTooltip();
            this.RefreshResult();
        }

        private void RefreshToast()
        {
            if (this.hud.FlashToast == null || this.hud.FlashTextLabel == null)
            {
                return;
            }

            string side = this.hud.Session.CurrentSide ?? "";
            int round = this.hud.Session.Round;
            int selected = this.hud.Session.Selected;
            if (!this.hud.Session.isOver && (side != this.hud.LastSide || round != this.hud.LastRound || selected != this.hud.LastSelected) && !string.IsNullOrEmpty(side))
            {
                bool roundChanged = round != this.hud.LastRound && round > 0;
                this.hud.LastSide = side;
                this.hud.LastRound = round;
                this.hud.LastSelected = selected;
                if (roundChanged)
                {
                    this.hud.TurnToast = "Round " + round;
                }
                else
                {
                    string group = side == "enemy" ? "Enemy Initiative Group" : "Party Initiative Group";
                    CharacterSnapshot acting = selected > 0 ? this.hud.Session.Snapshot(selected) : null;
                    if (acting != null)
                    {
                        this.hud.TurnToast = group + " · " + acting.DisplayName;
                    }
                    else
                    {
                        this.hud.TurnToast = group;
                    }
                }

                this.hud.TurnToastUntil = Time.time + 1.8f;
            }

            string text = null;
            if (Time.time < this.hud.Session.FlashUntil && !string.IsNullOrEmpty(this.hud.Session.FlashText))
            {
                text = this.hud.Session.FlashText;
            }
            else if (!this.hud.Session.isOver && Time.time < this.hud.TurnToastUntil)
            {
                text = this.hud.TurnToast;
            }

            if (string.IsNullOrEmpty(text))
            {
                this.hud.FlashToast.RemoveFromClassList("visible");
                return;
            }

            this.hud.FlashTextLabel.text = CombatHud.StripSizeTags(text);
            this.hud.FlashToast.AddToClassList("visible");
        }

        public void RefreshParty()
        {
            if (this.hud.PartyStrip == null)
            {
                return;
            }

            if (this.hud.BuiltPartyMemberCount != this.hud.Session.PartyMemberUids.Count)
            {
                this.hud.PartyStrip.Clear();
                for (int i = 0; i < this.hud.Session.PartyMemberUids.Count; i++)
                {
                    this.hud.PartyStrip.Add(this.MakePartyCard(i));
                }

                this.hud.BuiltPartyMemberCount = this.hud.Session.PartyMemberUids.Count;
            }

            for (int i = 0; i < this.hud.Session.PartyMemberUids.Count; i++)
            {
                var card = this.hud.PartyStrip[i];
                var snapshot = this.hud.Session.Snapshot(this.hud.Session.PartyMemberUids[i]);
                bool active = snapshot.Uid == this.hud.Session.Selected;
                bool ready = snapshot.IsAlive && this.hud.Session.CanAct(snapshot.Uid);
                card.EnableInClassList("selected", active);
                card.EnableInClassList("ready", ready && !active);
                card.EnableInClassList("fallen", !snapshot.IsAlive);
                card.Q<Label>("party-name").text = snapshot.DisplayName;
                card.Q<Label>("party-class").text = snapshot.IsAlive ? snapshot.PresetName : "Killed";
                card.Q<Label>("party-hp").text = snapshot.IsAlive ? $"{snapshot.Health}/{snapshot.MaxHealth}" : "0/" + snapshot.MaxHealth;
                card.Q<Label>("party-condition").text = PartyCondition(snapshot, active, ready);
                var ap = card.Q<Label>("party-ap");
                if (ap != null)
                {
                    ap.text = snapshot.IsAlive ? $"AP {snapshot.Ap}/{snapshot.MaxAp}" : "AP 0";
                }

                var effects = card.Q<Label>("party-effects");
                if (effects != null)
                {
                    effects.text = CombatHud.StripSizeTags(snapshot.ConditionLine);
                    effects.style.display = string.IsNullOrEmpty(effects.text) ? DisplayStyle.None : DisplayStyle.Flex;
                }

                this.hud.ApplyPortrait(card.Q("party-portrait-icon"), card.Q<Label>("party-initial"), snapshot);
                var forecast = this.ForecastFor(snapshot.Uid);
                CombatHud.SetHpBar(card.Q("party-hp-fill"), card.Q("party-hp-preview"), snapshot, forecast.dmg, forecast.heal, 0f);
            }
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
            card.Add(this.hud.MakePortraitFrame("party-portrait", "party-portrait-icon", "party-initial", false));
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
            var effects = new Label { name = "party-effects" };
            effects.AddToClassList("party-effects");
            effects.enableRichText = true;
            copy.Add(top);
            copy.Add(cls);
            copy.Add(this.hud.MakeHpRow("party-hp-fill", "party-hp-preview", "party-hp"));
            copy.Add(ap);
            copy.Add(effects);
            card.Add(copy);
            int captured = index;
            card.RegisterCallback<ClickEvent>(_ =>
            {
                this.hud.NotifyUiClicked();
                this.hud.Session?.Submit(CombatCommand.PartyClicked(captured));
            });
            return card;
        }

        public void RefreshInitiative()
        {
            if (this.hud.Initiative == null || this.hud.Session.PresentUids.Count == 0)
            {
                return;
            }

            var living = this.LivingOrdered();
            if (living.Count == 0)
            {
                this.hud.Initiative.Clear();
                this.hud.LastTimeline = "";
                return;
            }

            float minWidth = 844f;
            if (this.hud.Root.layout.width > 0f)
            {
                minWidth = Mathf.Max(844f, this.hud.Root.layout.width * 0.44f);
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

            string stamp = rounds + "|" + this.hud.Session.Selected + "|" + this.hud.Session.ActingUid;
            foreach (var c in living)
            {
                stamp += "|" + c.Uid + ":" + c.Health + ":" + (c.IsDone ? 1 : 0);
            }

            if (stamp != this.hud.LastTimeline)
            {
                this.hud.LastTimeline = stamp;
                this.hud.Initiative.Clear();
                bool first = true;
                for (int r = 0; r < rounds; r++)
                {
                    if (r > 0)
                    {
                        this.hud.Initiative.Add(this.MakeRoundBreak(r));
                    }

                    foreach (var c in living)
                    {
                        this.hud.Initiative.Add(this.MakePortraitChip(c, r, first));
                        first = false;
                    }
                }
            }

            int chipIndex = 0;
            for (int i = 0; i < this.hud.Initiative.childCount; i++)
            {
                var child = this.hud.Initiative[i];
                if (child.ClassListContains("round-break"))
                {
                    continue;
                }

                if (chipIndex >= living.Count * rounds)
                {
                    break;
                }

                int round = chipIndex / living.Count;
                var c = living[chipIndex % living.Count];
                bool current = round == 0 && (c.Uid == this.hud.Session.Selected || c.Uid == this.hud.Session.ActingUid);
                child.EnableInClassList("selected", current);
                child.EnableInClassList("upcoming", round > 0);
                child.EnableInClassList("spent", round == 0 && c.IsDone && c.Side == "party");
                this.hud.ApplyPortrait(child.Q(className: "portrait-icon"), child.Q<Label>(className: "portrait-initial"), c);
                var fill = child.Q(className: "chip-hp-fill");
                if (fill != null)
                {
                    fill.EnableInClassList("enemy", c.Side != "party");
                    var forecast = this.ForecastFor(c.Uid);
                    CombatHud.SetHpBar(fill, child.Q(className: "chip-hp-preview"), c, forecast.dmg, forecast.heal, 0f);
                }

                chipIndex++;
            }
        }

        private List<CharacterSnapshot> LivingOrdered()
        {
            var list = this.OrderedCharacters();
            list.RemoveAll(c => !c.IsAlive);
            return list;
        }

        private List<CharacterSnapshot> OrderedCharacters()
        {
            var list = new List<CharacterSnapshot>();
            foreach (int uid in this.hud.Session.PresentUids)
            {
                CharacterSnapshot snapshot = this.hud.Session.Snapshot(uid);
                if (snapshot != null)
                {
                    list.Add(snapshot);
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

        private VisualElement MakeRoundBreak(int round)
        {
            var mark = new VisualElement { name = "round-break-" + round };
            mark.AddToClassList("round-break");
            mark.pickingMode = PickingMode.Ignore;
            return mark;
        }

        private VisualElement MakePortraitChip(CharacterSnapshot c, int round, bool first)
        {
            var chip = new VisualElement { name = first ? "chip-" + c.Uid : "chip-" + c.Uid + "-r" + round };
            chip.AddToClassList("portrait-chip");
            chip.pickingMode = PickingMode.Ignore;
            var frame = this.hud.MakePortraitFrame(
                first ? "chip-portrait" : "chip-portrait-" + c.Uid + "-r" + round,
                first ? "chip-portrait-icon" : "chip-portrait-icon-" + c.Uid + "-r" + round,
                first ? "chip-initial" : "chip-initial-" + c.Uid + "-r" + round,
                false);
            chip.Add(frame);
            var track = new VisualElement { name = first ? "chip-hp" : "chip-hp-" + c.Uid + "-r" + round };
            track.AddToClassList("chip-hp");
            var preview = new VisualElement { name = first ? "chip-hp-preview" : "chip-hp-preview-" + c.Uid + "-r" + round };
            preview.AddToClassList("chip-hp-preview");
            var fill = new VisualElement { name = first ? "chip-hp-fill" : "chip-hp-fill-" + c.Uid + "-r" + round };
            fill.AddToClassList("chip-hp-fill");
            track.Add(preview);
            track.Add(fill);
            chip.Add(track);
            return chip;
        }

        public void RefreshInspect()
        {
            if (this.hud.Inspect == null)
            {
                return;
            }

            int o = this.hud.Session.InBounds(this.hud.Session.Hover) ? this.hud.Session.Occupant(this.hud.Session.Hover) : 0;
            if (o <= 0)
            {
                o = this.hud.Session.Selected;
            }

            var snapshot = o > 0 ? this.hud.Session.Snapshot(o) : null;
            if (o <= 0 || snapshot == null || !snapshot.IsAlive || this.hud.Session.ResultTitle != null)
            {
                this.hud.Inspect.style.display = DisplayStyle.None;
                return;
            }

            this.hud.Inspect.style.display = DisplayStyle.Flex;
            this.hud.Inspect.EnableInClassList("ally", snapshot.Side == "party");
            this.hud.InspectName.text = snapshot.DisplayName;
            string body = $"{snapshot.PresetName}  ·  {snapshot.Roles}\nHealth {snapshot.Health}/{snapshot.MaxHealth}   AP {snapshot.Ap}/{snapshot.MaxAp}   Armor {snapshot.Armor}/{snapshot.MaxArmor}   Crit {snapshot.CritChance}%\nPower {snapshot.Power}  Toughness {snapshot.Toughness}  Speed {snapshot.Speed}";
            if (snapshot.Items.Count > 0)
            {
                var equipmentNames = new string[snapshot.Items.Count];
                for (int i = 0; i < snapshot.Items.Count; i++)
                {
                    equipmentNames[i] = snapshot.Items[i].Name;
                }

                body += "\nEquipment: " + string.Join(", ", equipmentNames);
            }

            for (int i = 0; i < snapshot.GrantedConditionNames.Count; i++)
            {
                body += "\n" + snapshot.GrantedConditionNames[i];
            }

            var condition = snapshot.ConditionLine;
            if (!string.IsNullOrEmpty(condition))
            {
                body += "\n" + condition;
            }

            string forecastLine = this.hud.Session.InspectForecastLine(o);
            if (!string.IsNullOrEmpty(forecastLine))
            {
                body += "\n" + forecastLine;
            }

            this.hud.InspectBody.text = CombatHud.StripSizeTags(body);
        }

        public void RefreshLog()
        {
            if (this.hud.LogLines == null)
            {
                return;
            }

            string joined = string.Join("\n", this.hud.Session.LogLines);
            if (joined == this.hud.LastLog)
            {
                return;
            }

            this.hud.LastLog = joined;
            this.hud.LogLines.Clear();
            foreach (var line in this.hud.Session.LogLines)
            {
                var label = new Label();
                label.enableRichText = true;
                label.text = CombatHud.StripSizeTags(line);
                label.AddToClassList("log-line");
                label.AddToClassList(LogClass(line));
                label.pickingMode = PickingMode.Ignore;
                this.hud.LogLines.Add(label);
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

        public void RefreshActionBar()
        {
            var bar = this.hud.Root.Q("action-bar");
            bool canShow = this.hud.Session.Selected > 0 && this.hud.Session.CanAct(this.hud.Session.Selected) && !this.hud.Session.isOver;
            if (bar != null)
            {
                bar.style.display = canShow ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!canShow)
            {
                this.hud.HoverAbility = -1;
                this.hud.Session.Submit(CombatCommand.HoverAction(-1));
                return;
            }

            var snapshot = this.hud.Session.Snapshot(this.hud.Session.Selected);
            if (this.hud.CharacterName != null)
            {
                this.hud.CharacterName.text = snapshot.DisplayName;
            }

            this.hud.ApplyPortrait(this.hud.CharacterPortraitIcon, this.hud.CharacterInitial, snapshot);
            int spend = this.PreviewSpend();
            if (this.hud.CharacterApText != null)
            {
                this.hud.CharacterApText.text = Mathf.Max(0, snapshot.Ap - spend) + " / " + snapshot.MaxAp + " AP";
            }

            CombatHud.FillAp(this.hud.CharacterAp, snapshot.Ap, snapshot.MaxAp, spend);

            IReadOnlyList<CombatLegalAction> legalActions = this.hud.Session.LegalActions();
            int n = legalActions.Count;
            int itemCount = this.hud.Session.Party != null ? this.hud.Session.Party.ActionBarItems.Count : 0;
            if (this.hud.BuiltAbilityUid != this.hud.Session.Selected || this.hud.BuiltAbilityCount != n || this.hud.BuiltActionBarItemCount != itemCount)
            {
                this.RebuildAbilities(n);
            }

            for (int i = 0; i < this.hud.AbilityButtons.Count; i++)
            {
                var btn = this.hud.AbilityButtons[i];
                CombatLegalAction legal = i < legalActions.Count ? legalActions[i] : null;
                string reason = legal != null ? legal.RejectionReason : "";
                bool ok = legal != null && legal.IsLegal;
                int cd = legal != null ? legal.RemainingCooldown : 0;
                btn.EnableInClassList("selected", legal != null && legal.IsPending);
                btn.EnableInClassList("disabled", !ok);
                btn.tooltip = legal != null ? (ok ? legal.Name : reason) : "";
                var cost = btn.Q<Label>("ability-cost");
                if (cost != null)
                {
                    cost.text = legal != null ? legal.Cost.ToString() : "";
                }

                var cdOverlay = btn.Q("ability-cd");
                var cdText = btn.Q<Label>("ability-cd-text");
                if (cdOverlay != null)
                {
                    cdOverlay.EnableInClassList("visible", cd > 0);
                }

                if (cdText != null)
                {
                    cdText.text = cd > 0 ? cd.ToString() : "";
                }

                this.hud.SetAbilityIcon(btn.Q("ability-icon"), legal != null ? legal.TemplateId : null);
            }

            this.hud.Session.Submit(CombatCommand.HoverAction(this.hud.HoverAbility));
        }

        public void RebuildAbilities(int n)
        {
            this.hud.Abilities.Clear();
            this.hud.AbilityButtons.Clear();
            this.hud.BuiltAbilityUid = this.hud.Session.Selected;
            this.hud.BuiltAbilityCount = n;
            this.hud.HoverAbility = -1;
            if (!this.hud.WantsParty)
            {
                this.hud.IconHost?.BeginSurface(this.hud);
            }
            this.hud.IconHost?.RegisterDropTarget(this.hud.Abilities, new HudDropTarget("action-bar", false));
            for (int i = 0; i < n; i++)
            {
                int index = i;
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
                btn.Add(icon);
                btn.Add(cdOverlay);
                btn.Add(key);
                btn.Add(cost);
                btn.RegisterCallback<PointerEnterEvent>(_ => this.hud.HoverAbility = index);
                btn.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    if (this.hud.HoverAbility == index)
                    {
                        this.hud.HoverAbility = -1;
                    }
                });
                IReadOnlyList<CombatLegalAction> legalActions = this.hud.Session.LegalActions();
                CombatLegalAction legal = index < legalActions.Count ? legalActions[index] : null;
                IAbilityTemplate template = legal != null && this.hud.EncounterCatalog != null ? CatalogFind.Ability(this.hud.EncounterCatalog, legal.TemplateId) : null;
                var sprite = template != null ? this.hud.AbilitySprite(template) : null;
                var payload = new HudIconPayload(HudIconKind.Ability, "action-bar", false, sprite, legal != null ? legal.Name : "", null, template, null, null, index.ToString());
                this.hud.IconHost?.BindIcon(btn, payload, true);
                this.hud.IconHost?.RegisterDropTarget(btn, new HudDropTarget("action-bar", false));
                this.hud.Abilities.Add(btn);
                this.hud.AbilityButtons.Add(btn);
            }

            this.hud.BuiltActionBarItemCount = 0;
            if (this.hud.Session.Party != null)
            {
                foreach (IItemTemplate item in this.hud.Session.Party.ActionBarItems)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    IItemTemplate captured = item;
                    var sprite = this.hud.ItemSprite(item);
                    int count = this.hud.Session.Party.AvailableCount(item);
                    var tile = new HudIconTile(item.Name, sprite, count, false, false, true);
                    string reason = this.hud.Session.CheckConsumable(this.hud.Session.Selected, item).Reason;
                    bool ok = string.IsNullOrEmpty(reason);
                    tile.EnableInClassList("disabled", !ok);
                    tile.tooltip = ok ? item.Name + " · " + item.UseActionPoints + " AP" : reason;
                    var payload = new HudIconPayload(HudIconKind.Consumable, "action-bar", false, sprite, item.Name, item);
                    this.hud.IconHost?.BindIcon(tile, payload, true);
                    tile.RegisterCallback<ClickEvent>(_ => this.hud.Session.Submit(CombatCommand.UseItem(this.hud.Session.Selected, captured)));
                    this.hud.Abilities.Add(tile);
                    this.hud.BuiltActionBarItemCount++;
                }
            }
        }

        public void RefreshTooltip()
        {
            if (this.hud.Tooltip == null)
            {
                return;
            }

            string text = null;
            if (this.hud.HoverAbility >= 0 && this.hud.Session.Selected > 0)
            {
                text = this.hud.Session.DescribeAbility(this.hud.HoverAbility);
            }

            if (string.IsNullOrEmpty(text))
            {
                this.hud.Tooltip.RemoveFromClassList("visible");
                return;
            }

            this.hud.TooltipBody.text = CombatHud.StripSizeTags(text);
            this.hud.Tooltip.AddToClassList("visible");
            this.hud.Tooltip.style.left = this.hud.Root.layout.width * 0.5f - 170f;
            this.hud.Tooltip.style.top = this.hud.Root.layout.height - 240f;
        }

        public void RefreshResult()
        {
            if (this.hud.Result == null)
            {
                return;
            }

            bool show = this.hud.Session.ResultTitle != null && !this.hud.WantsRewards;
            this.hud.Result.EnableInClassList("visible", show);
            if (!show)
            {
                return;
            }

            this.hud.ResultTitle.text = this.hud.Session.ResultTitle;
            this.hud.ResultTitle.EnableInClassList("victory", this.hud.Session.ResultTitle == "Victory");
            this.hud.ResultTitle.EnableInClassList("defeat", this.hud.Session.ResultTitle != "Victory");
            this.hud.ResultBody.text = this.hud.Session.ResultBody ?? "";
            if (this.hud.CollectRewards != null)
            {
                this.hud.CollectRewards.text = this.hud.Session.ResultTitle == "Victory" ? "Collect Reward" : "Continue";
            }
        }

        public void UpdatePlates()
        {
            if (this.hud.Plates == null || this.hud.Cam == null || this.hud.Views == null || this.hud.Session == null || !this.hud.Session.isReady)
            {
                return;
            }

            foreach (var kv in this.hud.Views)
            {
                var view = kv.Value;
                if (view == null || view.Snapshot == null)
                {
                    continue;
                }

                var c = view.Snapshot;
                if (!this.hud.PlateByUid.TryGetValue(c.Uid, out var plate))
                {
                    plate = this.MakePlate(c.Uid);
                    this.hud.Plates.Add(plate);
                    this.hud.PlateByUid[c.Uid] = plate;
                }

                if (!c.IsAlive)
                {
                    plate.style.display = DisplayStyle.None;
                    continue;
                }

                var sp = this.hud.Cam.WorldToScreenPoint(view.transform.position + Vector3.up * (1.85f * view.transform.localScale.y));
                if (sp.z < 0 || this.hud.Root.panel == null)
                {
                    plate.style.display = DisplayStyle.None;
                    continue;
                }

                plate.style.display = DisplayStyle.Flex;
                Vector2 panelPos = this.hud.ScreenToHud(new Vector2(sp.x, sp.y));
                plate.style.left = panelPos.x - 74f;
                plate.style.top = panelPos.y - 34f;
                plate.EnableInClassList("enemy", c.Side != "party");
                plate.EnableInClassList("selected", c.Uid == this.hud.Session.Selected || c.Uid == this.hud.Session.ActingUid);
                plate.Q<Label>("plate-name").text = c.DisplayName;
                var fill = plate.Q("plate-hp-fill");
                var forecast = this.ForecastFor(c.Uid);
                CombatHud.SetHpBar(fill, plate.Q("plate-hp-preview"), c, forecast.dmg, forecast.heal, 82f);
                var predict = plate.Q<Label>("plate-predict");
                if (forecast.dmg > 0)
                {
                    predict.text = forecast.dmgMin == forecast.dmg ? forecast.dmg.ToString() : $"{forecast.dmgMin}-{forecast.dmg}";
                }
                else if (forecast.heal > 0)
                {
                    predict.text = "+" + forecast.heal;
                }
                else
                {
                    predict.text = "";
                }

                var plateCondition = plate.Q<Label>("plate-condition");
                if (plateCondition != null)
                {
                    plateCondition.text = CombatHud.StripSizeTags(c.ConditionLine);
                }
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
            plate.Add(name);
            plate.Add(track);
            plate.Add(predict);
            plate.Add(condition);
            return plate;
        }

        private int PreviewSpend()
        {
            return this.hud.Session.PreviewSpend();
        }

        private (int dmgMin, int dmg, int heal) ForecastFor(int targetUid)
        {
            CombatForecast forecast = this.hud.Session.Forecast(targetUid);
            return (forecast.DamageMin, forecast.DamageMax, forecast.Heal);
        }

    }
}
