using System.Collections.Generic;
using Tactics.Combat;
using Tactics.Data;
using Tactics.Input;
using Tactics.Session;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Tactics.Presentation
{
    public class CombatHud : MonoBehaviour
    {
        [System.NonSerialized] public CombatSession session;
        public Camera cam;
        [System.NonSerialized] public TacticsInput input;
        [System.NonSerialized] public Dictionary<int, UnitView> views;
        public PanelSettings panelSettings;
        public VisualTreeAsset hudAsset;
        public HudArtCatalog art;
        public System.Action UiClicked;

        public VisualElement Root { get; private set; }

        PanelRenderer panelRenderer;
        int uiVersion = -1;
        VisualElement party;
        VisualElement initiative;
        VisualElement abilities;
        VisualElement plates;
        VisualElement actorAp;
        VisualElement tooltip;
        VisualElement result;
        VisualElement logLines;
        VisualElement flashToast;
        VisualElement inspect;
        VisualElement combatLog;
        Label flashText;
        Label actorName;
        Label actorApText;
        Label actorInitial;
        Label tooltipBody;
        Label resultTitle;
        Label resultBody;
        Label inspectName;
        Label inspectBody;
        Label logCaret;
        VisualElement actorPortraitIcon;
        Button endTurn;
        Button playAgain;
        Button logToggle;
        readonly Dictionary<int, VisualElement> plateByUid = new Dictionary<int, VisualElement>();
        readonly Dictionary<int, Texture2D> portraits = new Dictionary<int, Texture2D>();
        readonly List<Button> abilityButtons = new List<Button>();
        int hoverAbility = -1;
        CombatSession boundSession;
        int builtHeroCount = -1;
        int builtAbilityUid = -1;
        int builtAbilityCount = -1;
        string lastLog = "";
        string lastTimeline = "";
        string lastSide = "";
        int lastRound = -1;
        string turnToast = "";
        float turnToastUntil;
        bool logCollapsed;

        public bool MouseOverUI
        {
            get
            {
                if (Root == null || Root.panel == null) return false;
                Vector2 screen = PointerScreen();
                Vector2 panelPos = ScreenToHud(screen);
                var picked = Root.panel.Pick(panelPos);
                if (picked == null) return false;
                if (picked == Root || picked.name == "hud-root" || picked.name == "plates" || picked.name == "top-row")
                    return false;
                return picked.pickingMode == PickingMode.Position;
            }
        }

        Vector2 PointerScreen()
        {
            if (input != null) return input.Pointer;
            return Vector2.zero;
        }

        public void SetPortrait(int uid, Texture2D portrait)
        {
            if (portrait == null) portraits.Remove(uid);
            else portraits[uid] = portrait;
        }

        void OnEnable()
        {
            panelRenderer = GetComponent<PanelRenderer>();
            if (!panelRenderer) panelRenderer = gameObject.AddComponent<PanelRenderer>();
            if (panelSettings != null) panelRenderer.panelSettings = panelSettings;
            if (hudAsset != null) panelRenderer.visualTreeAsset = hudAsset;
            panelRenderer.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDisable()
        {
            if (panelRenderer) panelRenderer.UnregisterUIReloadCallback(OnUIReload);
        }

        void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == uiVersion && Root == rootElement) return;
            uiVersion = version;
            Root = rootElement;
            BindTree();
            builtHeroCount = -1;
            builtAbilityUid = -1;
            lastLog = "";
            lastTimeline = "";
            plateByUid.Clear();
            Refresh();
        }

        void BindTree()
        {
            party = Root.Q("party");
            initiative = Root.Q("initiative");
            abilities = Root.Q("abilities");
            plates = Root.Q("plates");
            actorAp = Root.Q("actor-ap");
            tooltip = Root.Q("tooltip");
            result = Root.Q("result");
            logLines = Root.Q("log-lines");
            flashToast = Root.Q("flash-toast");
            flashText = Root.Q<Label>("flash-text");
            inspect = Root.Q("inspect");
            inspectName = Root.Q<Label>("inspect-name");
            inspectBody = Root.Q<Label>("inspect-body");
            combatLog = Root.Q("combat-log");
            logCaret = Root.Q<Label>("log-caret");
            actorName = Root.Q<Label>("actor-name");
            actorApText = Root.Q<Label>("actor-ap-text");
            actorInitial = Root.Q<Label>("actor-initial");
            tooltipBody = Root.Q<Label>("tooltip-body");
            resultTitle = Root.Q<Label>("result-title");
            resultBody = Root.Q<Label>("result-body");
            actorPortraitIcon = Root.Q("actor-portrait-icon");
            endTurn = Root.Q<Button>("end-turn");
            playAgain = Root.Q<Button>("play-again");
            logToggle = Root.Q<Button>("log-toggle");
            if (tooltipBody != null) tooltipBody.enableRichText = true;
            if (resultBody != null) resultBody.enableRichText = true;
            if (inspectBody != null) inspectBody.enableRichText = true;
            if (endTurn != null)
            {
                endTurn.text = "";
                endTurn.style.backgroundImage = StyleKeyword.None;
                endTurn.clicked -= OnEndTurn;
                endTurn.clicked += OnEndTurn;
            }
            if (playAgain != null)
            {
                playAgain.style.backgroundImage = StyleKeyword.None;
                playAgain.clicked -= OnPlayAgain;
                playAgain.clicked += OnPlayAgain;
            }
            if (logToggle != null)
            {
                logToggle.text = "";
                logToggle.style.backgroundImage = StyleKeyword.None;
                logToggle.clicked -= OnLogToggle;
                logToggle.clicked += OnLogToggle;
            }
        }

        void OnEndTurn()
        {
            UiClicked?.Invoke();
            session?.EndTurn();
        }

        void OnPlayAgain()
        {
            UiClicked?.Invoke();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnLogToggle()
        {
            UiClicked?.Invoke();
            logCollapsed = !logCollapsed;
            ApplyLogCollapsed();
        }

        void ApplyLogCollapsed()
        {
            if (combatLog != null) combatLog.EnableInClassList("collapsed", logCollapsed);
            if (logLines != null) logLines.style.display = logCollapsed ? DisplayStyle.None : DisplayStyle.Flex;
            if (logCaret != null) logCaret.text = logCollapsed ? "▴" : "▾";
        }

        void Update()
        {
            Refresh();
        }

        void LateUpdate()
        {
            UpdatePlates();
        }

        public void Refresh()
        {
            if (Root == null) return;
            if (session == null || !session.Ready)
            {
                Root.style.display = DisplayStyle.None;
                hoverAbility = -1;
                return;
            }
            Root.style.display = DisplayStyle.Flex;
            EnsureArt();
            if (boundSession != session)
            {
                boundSession = session;
                hoverAbility = -1;
                lastSide = "";
                lastRound = -1;
            }
            RefreshToast();
            RefreshParty();
            RefreshInitiative();
            RefreshInspect();
            RefreshLog();
            RefreshActionBar();
            RefreshTooltip();
            RefreshResult();
        }

        void RefreshToast()
        {
            if (flashToast == null || flashText == null) return;
            string side = session.Turns.CurrentSide ?? "";
            int round = session.Turns.Round;
            if (!session.Over && (side != lastSide || round != lastRound) && !string.IsNullOrEmpty(side))
            {
                bool roundChanged = round != lastRound && round > 0;
                lastSide = side;
                lastRound = round;
                if (roundChanged) turnToast = "Round " + round;
                else turnToast = side == "enemy" ? "Enemy turn" : "Your turn";
                turnToastUntil = Time.time + 1.8f;
            }

            string text = null;
            if (Time.time < session.FlashUntil && !string.IsNullOrEmpty(session.FlashText))
                text = session.FlashText;
            else if (!session.Over && Time.time < turnToastUntil)
                text = turnToast;

            if (string.IsNullOrEmpty(text))
            {
                flashToast.RemoveFromClassList("visible");
                return;
            }

            flashText.text = StripSizeTags(text);
            flashToast.AddToClassList("visible");
        }

        void RefreshParty()
        {
            if (party == null) return;
            if (builtHeroCount != session.HeroUids.Count)
            {
                party.Clear();
                for (int i = 0; i < session.HeroUids.Count; i++)
                    party.Add(MakePartyCard(i));
                builtHeroCount = session.HeroUids.Count;
            }
            for (int i = 0; i < session.HeroUids.Count; i++)
            {
                var card = party[i];
                var c = session.Units[session.HeroUids[i]];
                bool active = c.uid == session.Selected;
                bool ready = c.alive && session.Turns.CanAct(c.uid);
                card.EnableInClassList("selected", active);
                card.EnableInClassList("ready", ready && !active);
                card.EnableInClassList("fallen", !c.alive);
                card.Q<Label>("party-name").text = c.displayName;
                card.Q<Label>("party-class").text = c.alive ? c.className : "Fallen";
                card.Q<Label>("party-hp").text = c.alive ? $"{c.hp}/{c.maxHp}" : "0/" + c.maxHp;
                card.Q<Label>("party-status").text = PartyStatus(c, active, ready);
                ApplyPortrait(card.Q("party-portrait-icon"), card.Q<Label>("party-initial"), c);
                var forecast = ForecastFor(c.uid);
                SetHpBar(card.Q("party-hp-fill"), card.Q("party-hp-preview"), c, forecast.dmg, forecast.heal, 0f);
            }
        }

        static string PartyStatus(UnitState c, bool active, bool ready)
        {
            if (!c.alive) return "Fallen";
            if (active) return "Acting";
            if (ready) return "Ready";
            if (c.done) return "Done";
            return "Waiting";
        }

        VisualElement MakePartyCard(int index)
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
            var status = new Label { name = "party-status" };
            status.AddToClassList("party-status");
            top.Add(name);
            top.Add(status);
            var cls = new Label { name = "party-class" };
            cls.AddToClassList("party-class");
            copy.Add(top);
            copy.Add(cls);
            copy.Add(MakeHpRow("party-hp-fill", "party-hp-preview", "party-hp"));
            card.Add(copy);
            int captured = index;
            card.RegisterCallback<ClickEvent>(_ =>
            {
                UiClicked?.Invoke();
                session?.PartyClicked(captured);
            });
            return card;
        }

        void RefreshInitiative()
        {
            if (initiative == null || session.Units.Count == 0) return;
            var living = LivingOrdered();
            if (living.Count == 0)
            {
                initiative.Clear();
                lastTimeline = "";
                return;
            }

            float minWidth = 844f;
            if (Root.layout.width > 0f) minWidth = Mathf.Max(844f, Root.layout.width * 0.44f);
            float chipW = 68f;
            float sepW = 18f;
            int rounds = 1;
            float width = living.Count * chipW;
            while (width < minWidth && rounds < 8)
            {
                rounds++;
                width += sepW + living.Count * chipW;
            }

            string stamp = rounds + "|" + session.Selected + "|" + session.Turns.ActingUid;
            foreach (var c in living) stamp += "|" + c.uid + ":" + c.hp + ":" + (c.done ? 1 : 0);
            if (stamp != lastTimeline)
            {
                lastTimeline = stamp;
                initiative.Clear();
                bool first = true;
                for (int r = 0; r < rounds; r++)
                {
                    if (r > 0) initiative.Add(MakeRoundBreak(r));
                    foreach (var c in living)
                    {
                        initiative.Add(MakePortraitChip(c, r, first));
                        first = false;
                    }
                }
            }

            int chipIndex = 0;
            for (int i = 0; i < initiative.childCount; i++)
            {
                var child = initiative[i];
                if (child.ClassListContains("round-break")) continue;
                if (chipIndex >= living.Count * rounds) break;
                int round = chipIndex / living.Count;
                var c = living[chipIndex % living.Count];
                bool current = round == 0 && (c.uid == session.Selected || c.uid == session.Turns.ActingUid);
                child.EnableInClassList("selected", current);
                child.EnableInClassList("upcoming", round > 0);
                child.EnableInClassList("spent", round == 0 && c.done && c.IsHero);
                ApplyPortrait(child.Q(className: "portrait-icon"), child.Q<Label>(className: "portrait-initial"), c);
                var fill = child.Q(className: "chip-hp-fill");
                if (fill != null)
                {
                    fill.EnableInClassList("enemy", !c.IsHero);
                    var forecast = ForecastFor(c.uid);
                    SetHpBar(fill, child.Q(className: "chip-hp-preview"), c, forecast.dmg, forecast.heal, 0f);
                }
                chipIndex++;
            }
        }

        List<UnitState> LivingOrdered()
        {
            var list = OrderedUnits();
            list.RemoveAll(c => !c.alive);
            return list;
        }

        List<UnitState> OrderedUnits()
        {
            var list = new List<UnitState>(session.Units.Values);
            list.Sort((a, b) =>
            {
                if (a.initiative != b.initiative) return b.initiative.CompareTo(a.initiative);
                if (a.team != b.team) return a.IsHero ? -1 : 1;
                return a.uid.CompareTo(b.uid);
            });
            return list;
        }

        VisualElement MakeRoundBreak(int round)
        {
            var mark = new VisualElement { name = "round-break-" + round };
            mark.AddToClassList("round-break");
            mark.pickingMode = PickingMode.Ignore;
            return mark;
        }

        VisualElement MakePortraitChip(UnitState c, int round, bool first)
        {
            var chip = new VisualElement { name = first ? "chip-" + c.uid : "chip-" + c.uid + "-r" + round };
            chip.AddToClassList("portrait-chip");
            chip.pickingMode = PickingMode.Ignore;
            var frame = MakePortraitFrame(
                first ? "chip-portrait" : "chip-portrait-" + c.uid + "-r" + round,
                first ? "chip-portrait-icon" : "chip-portrait-icon-" + c.uid + "-r" + round,
                first ? "chip-initial" : "chip-initial-" + c.uid + "-r" + round,
                false);
            chip.Add(frame);
            var track = new VisualElement { name = first ? "chip-hp" : "chip-hp-" + c.uid + "-r" + round };
            track.AddToClassList("chip-hp");
            var preview = new VisualElement { name = first ? "chip-hp-preview" : "chip-hp-preview-" + c.uid + "-r" + round };
            preview.AddToClassList("chip-hp-preview");
            var fill = new VisualElement { name = first ? "chip-hp-fill" : "chip-hp-fill-" + c.uid + "-r" + round };
            fill.AddToClassList("chip-hp-fill");
            track.Add(preview);
            track.Add(fill);
            chip.Add(track);
            return chip;
        }

        VisualElement MakePortraitFrame(string frameName, string iconName, string initialName, bool large)
        {
            var frame = new VisualElement { name = frameName };
            frame.AddToClassList("portrait-frame");
            if (large) frame.AddToClassList("portrait-lg");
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

        VisualElement MakeHpRow(string fillName, string previewName, string textName)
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

        void ApplyPortrait(VisualElement icon, Label initial, UnitState c)
        {
            if (icon == null) return;
            if (portraits.TryGetValue(c.uid, out var tex) && tex != null)
            {
                icon.style.backgroundImage = tex;
                icon.style.backgroundColor = Color.clear;
                icon.style.unityBackgroundImageTintColor = Color.white;
                if (initial != null) initial.style.display = DisplayStyle.None;
            }
            else
            {
                icon.style.backgroundImage = StyleKeyword.None;
                icon.style.backgroundColor = c.color;
                if (initial != null)
                {
                    initial.style.display = DisplayStyle.Flex;
                    initial.text = Initial(c.displayName);
                }
            }
        }

        void RefreshInspect()
        {
            if (inspect == null) return;
            int o = session.Board.InBounds(session.Hover) ? session.Board.Occupant(session.Hover) : 0;
            if (o <= 0 || !session.Units.TryGetValue(o, out var c) || !c.alive || c.IsHero || session.ResultTitle != null)
            {
                inspect.style.display = DisplayStyle.None;
                return;
            }

            inspect.style.display = DisplayStyle.Flex;
            inspectName.text = c.displayName;
            string body = $"{c.className}\nHP {c.hp}/{c.maxHp}   Armor {c.ArmorValue()}";
            var status = c.StatusLine();
            if (!string.IsNullOrEmpty(status)) body += "\n" + status;
            int prevAction = session.Pending >= 0 ? session.Pending : session.HoverAction;
            if (session.Selected > 0 && prevAction >= 0 && session.Actions.CheckTarget(session.Selected, prevAction, session.Hover) == "")
            {
                var p = session.Actions.Predict(session.Selected, prevAction, o);
                if (p.max > 0) body += $"\n{session.Actions.Spec(session.Selected, prevAction).name}: {p.min}-{p.max} damage";
            }
            inspectBody.text = StripSizeTags(body);
        }

        void RefreshLog()
        {
            if (logLines == null) return;
            string joined = string.Join("\n", session.LogLines);
            if (joined == lastLog) return;
            lastLog = joined;
            logLines.Clear();
            foreach (var line in session.LogLines)
            {
                var label = new Label();
                label.enableRichText = true;
                label.text = StripSizeTags(line);
                label.AddToClassList("log-line");
                label.AddToClassList(LogClass(line));
                label.pickingMode = PickingMode.Ignore;
                logLines.Add(label);
            }
        }

        static string LogClass(string line)
        {
            string s = line.ToLowerInvariant();
            if (s.Contains("falls") || s.Contains("defeated") || s.Contains("damage") || s.Contains("hits")) return "log-harm";
            if (s.Contains("heal") || s.Contains("mend") || s.Contains("restores")) return "log-heal";
            if (s.Contains("round") || s.Contains("initiative") || s.Contains("combat:")) return "log-meta";
            if (s.Contains("moves") || s.Contains("ends the turn")) return "log-move";
            if (s.Contains("stun") || s.Contains("root") || s.Contains("taunt") || s.Contains("weaken") || s.Contains("shield")) return "log-status";
            return "log-plain";
        }

        void RefreshActionBar()
        {
            var bar = Root.Q("action-bar");
            bool canShow = session.Selected > 0 && session.Turns.CanAct(session.Selected) && !session.Over;
            if (bar != null) bar.style.display = canShow ? DisplayStyle.Flex : DisplayStyle.None;
            if (!canShow)
            {
                hoverAbility = -1;
                session.HoverAction = -1;
                return;
            }

            var c = session.Units[session.Selected];
            if (actorName != null) actorName.text = c.displayName;
            ApplyPortrait(actorPortraitIcon, actorInitial, c);
            int spend = PreviewSpend();
            if (actorApText != null) actorApText.text = Mathf.Max(0, c.ap - spend) + " / " + c.maxAp + " AP";
            FillAp(actorAp, c.ap, c.maxAp, spend);

            int n = session.Actions.Count(session.Selected);
            if (builtAbilityUid != session.Selected || builtAbilityCount != n)
                RebuildAbilities(n);

            for (int i = 0; i < abilityButtons.Count; i++)
            {
                var btn = abilityButtons[i];
                var sp = session.Actions.Spec(session.Selected, i);
                string reason = session.Actions.Check(session.Selected, i);
                bool ok = reason == "";
                int cd = c.cooldowns[i];
                btn.EnableInClassList("selected", session.Pending == i);
                btn.EnableInClassList("disabled", !ok);
                btn.tooltip = sp != null ? (ok ? sp.name : reason) : "";
                var cost = btn.Q<Label>("ability-cost");
                if (cost != null) cost.text = session.Actions.Cost(session.Selected, i).ToString();
                var cdOverlay = btn.Q("ability-cd");
                var cdText = btn.Q<Label>("ability-cd-text");
                if (cdOverlay != null) cdOverlay.EnableInClassList("visible", cd > 0);
                if (cdText != null) cdText.text = cd > 0 ? cd.ToString() : "";
                SetAbilityIcon(btn.Q("ability-icon"), sp);
            }
            session.HoverAction = hoverAbility;
        }

        void RebuildAbilities(int n)
        {
            abilities.Clear();
            abilityButtons.Clear();
            builtAbilityUid = session.Selected;
            builtAbilityCount = n;
            hoverAbility = -1;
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
                btn.clicked += () =>
                {
                    UiClicked?.Invoke();
                    session?.ChooseAbility(index);
                };
                btn.RegisterCallback<PointerEnterEvent>(_ => hoverAbility = index);
                btn.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    if (hoverAbility == index) hoverAbility = -1;
                });
                abilities.Add(btn);
                abilityButtons.Add(btn);
            }
        }

        void RefreshTooltip()
        {
            if (tooltip == null) return;
            string text = null;
            if (hoverAbility >= 0 && session.Selected > 0)
                text = session.Actions.Describe(session.Selected, hoverAbility);

            if (string.IsNullOrEmpty(text))
            {
                tooltip.RemoveFromClassList("visible");
                return;
            }

            tooltipBody.text = StripSizeTags(text);
            tooltip.AddToClassList("visible");
            tooltip.style.left = Root.layout.width * 0.5f - 170f;
            tooltip.style.top = Root.layout.height - 240f;
        }

        void RefreshResult()
        {
            if (result == null) return;
            bool show = session.ResultTitle != null;
            result.EnableInClassList("visible", show);
            if (!show) return;
            resultTitle.text = session.ResultTitle;
            resultTitle.EnableInClassList("victory", session.ResultTitle == "Victory");
            resultTitle.EnableInClassList("defeat", session.ResultTitle != "Victory");
            resultBody.text = session.ResultBody ?? "";
        }

        void UpdatePlates()
        {
            if (plates == null || cam == null || views == null || session == null || !session.Ready) return;
            foreach (var kv in views)
            {
                var view = kv.Value;
                if (view == null || view.State == null) continue;
                var c = view.State;
                if (!plateByUid.TryGetValue(c.uid, out var plate))
                {
                    plate = MakePlate(c.uid);
                    plates.Add(plate);
                    plateByUid[c.uid] = plate;
                }
                if (!c.alive)
                {
                    plate.style.display = DisplayStyle.None;
                    continue;
                }
                var sp = cam.WorldToScreenPoint(view.transform.position + Vector3.up * (1.85f * view.transform.localScale.y));
                if (sp.z < 0 || Root.panel == null)
                {
                    plate.style.display = DisplayStyle.None;
                    continue;
                }
                plate.style.display = DisplayStyle.Flex;
                Vector2 panelPos = ScreenToHud(new Vector2(sp.x, sp.y));
                plate.style.left = panelPos.x - 74f;
                plate.style.top = panelPos.y - 34f;
                plate.EnableInClassList("enemy", !c.IsHero);
                plate.EnableInClassList("selected", c.uid == session.Selected || c.uid == session.Turns.ActingUid);
                plate.Q<Label>("plate-name").text = c.displayName;
                var fill = plate.Q("plate-hp-fill");
                var forecast = ForecastFor(c.uid);
                SetHpBar(fill, plate.Q("plate-hp-preview"), c, forecast.dmg, forecast.heal, 82f);
                var predict = plate.Q<Label>("plate-predict");
                if (forecast.dmg > 0) predict.text = forecast.dmgMin == forecast.dmg ? forecast.dmg.ToString() : $"{forecast.dmgMin}-{forecast.dmg}";
                else if (forecast.heal > 0) predict.text = "+" + forecast.heal;
                else predict.text = "";
            }
        }

        VisualElement MakePlate(int uid)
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
            plate.Add(name);
            plate.Add(track);
            plate.Add(predict);
            return plate;
        }

        int PreviewSpend()
        {
            if (session.Selected <= 0 || !session.Turns.CanAct(session.Selected)) return 0;
            int action = session.Pending >= 0 ? session.Pending : hoverAbility;
            if (action >= 0 && session.Actions.Check(session.Selected, action) == "")
                return session.Actions.Cost(session.Selected, action);
            if (session.Pending < 0 && session.Board.InBounds(session.Hover) && session.Actions.CanMove(session.Selected, session.Hover) == "")
                return session.Actions.MoveCost(session.Selected, session.Hover);
            return 0;
        }

        (int dmgMin, int dmg, int heal) ForecastFor(int targetUid)
        {
            int action = session.Pending >= 0 ? session.Pending : hoverAbility;
            if (session.Selected <= 0 || action < 0) return (0, 0, 0);
            if (!session.Units.TryGetValue(targetUid, out var target) || !target.alive) return (0, 0, 0);
            if (!session.Board.InBounds(session.Hover)) return (0, 0, 0);
            if (session.Actions.CheckTarget(session.Selected, action, session.Hover) != "") return (0, 0, 0);
            var hit = session.Board.Affected(session.Units[session.Selected], session.Actions.Spec(session.Selected, action), session.Hover);
            if (!hit.Contains(targetUid)) return (0, 0, 0);
            var dmg = session.Actions.Predict(session.Selected, action, targetUid);
            int heal = PredictHeal(session.Selected, action, targetUid);
            return (dmg.min, dmg.max, heal);
        }

        int PredictHeal(int uid, int i, int targetUid)
        {
            var sp = session.Actions.Spec(uid, i);
            var c = session.Units[uid];
            int heal = 0;
            foreach (var e in sp.effects)
            {
                if (e.type != EffectKind.Heal) continue;
                heal += e.max + c.StatOf(e.stat) / 2;
            }
            if (heal <= 0) return 0;
            var t = session.Units[targetUid];
            return Mathf.Min(heal, t.maxHp - t.hp);
        }

        Vector2 ScreenToHud(Vector2 screenBottomLeft)
        {
            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(Root.panel, screenBottomLeft);
            panelPos.y = Root.layout.height - panelPos.y;
            return panelPos;
        }

        static void FillAp(VisualElement row, int ap, int maxAp, int spend)
        {
            if (row == null) return;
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

        static void SetHpBar(VisualElement fill, VisualElement preview, UnitState c, int damage, int heal, float maxWidth)
        {
            if (fill == null || c.maxHp <= 0) return;
            float current = Mathf.Clamp01((float)c.hp / c.maxHp);
            float shown = current;
            float previewAmt = current;
            if (preview != null)
            {
                preview.EnableInClassList("damage", damage > 0);
                preview.EnableInClassList("heal", heal > 0 && damage <= 0);
                if (damage > 0)
                {
                    shown = Mathf.Clamp01((float)Mathf.Max(0, c.hp - damage) / c.maxHp);
                    previewAmt = current;
                }
                else if (heal > 0)
                {
                    shown = current;
                    previewAmt = Mathf.Clamp01((float)Mathf.Min(c.maxHp, c.hp + heal) / c.maxHp);
                }
                else previewAmt = 0f;
                SetFill(preview, previewAmt, maxWidth);
            }
            SetFill(fill, shown, maxWidth > 0f ? Mathf.Max(0f, maxWidth - 2f) : 0f);
        }

        static void SetFill(VisualElement fill, float t, float maxWidth = 0f)
        {
            if (fill == null) return;
            t = Mathf.Clamp01(t);
            if (maxWidth > 0f) fill.style.width = maxWidth * t;
            else fill.style.width = Length.Percent(t * 100f);
        }

        void EnsureArt()
        {
            if (!art) art = Resources.Load<HudArtCatalog>("HudArtCatalog");
            if (art == null || session == null) return;
            foreach (var unit in session.Units.Values)
            {
                if (portraits.ContainsKey(unit.uid)) continue;
                var tex = art.Portrait(unit.defId);
                if (tex != null) portraits[unit.uid] = tex;
            }
        }

        void SetAbilityIcon(VisualElement icon, AbilityDef spec)
        {
            if (icon == null) return;
            var sprite = art != null && spec != null ? art.AbilityIcon(spec.id) : null;
            if (sprite != null)
            {
                icon.style.backgroundImage = new StyleBackground(sprite);
            }
            else
            {
                icon.style.backgroundImage = StyleKeyword.None;
            }
        }

        static string Initial(string name) =>
            string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();

        static string StripSizeTags(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("<size=12>", "").Replace("<size=13>", "").Replace("</size>", "");
        }
    }
}
