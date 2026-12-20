using System.Collections.Generic;
using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Statuses;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Socket-board workshop for assigning Ability Orbs and linking Support Orbs.
    /// </summary>
    public sealed class OrbWorkshopView : IHudIconSurface
    {
        private static readonly string[] HeroIds = { "brakka_s3", "iona_s3", "vex_s3", "orin_s3" };

        private readonly VisualElement root;
        private readonly HudArtCatalog art;
        private readonly HudInteractionHost host;
        private readonly System.Action uiClicked;
        private readonly VisualElement heroRow;
        private readonly ScrollView abilityPool;
        private readonly ScrollView supportPool;
        private readonly Label supportHint;
        private readonly Label boardName;
        private readonly Label boardMeta;
        private readonly VisualElement socketBoard;
        private readonly Button removeAbility;
        private readonly Button unlinkSupport;
        private readonly Label feedback;
        private readonly VisualElement previewIcon;
        private readonly Label previewName;
        private readonly Label previewDesc;
        private readonly VisualElement previewStats;
        private readonly Label previewEffects;
        private readonly VisualElement previewSupports;
        private readonly Button inspectToggle;
        private readonly Label previewInspect;
        private readonly VisualElement dragLayer;
        private readonly List<VisualElement> dropTargets = new List<VisualElement>();

        private GameCatalog catalog;
        private PartyOrbLoadout loadout;
        private string heroId = "orin_s3";
        private string abilityOrbId;
        private string supportOrbId;
        private bool inspectVisible;
        private VisualElement dragGhost;
        private OrbDragPayload activeDrag;

        public OrbWorkshopView(VisualElement workshopRoot, HudArtCatalog artCatalog, HudInteractionHost interactionHost, System.Action onUiClicked)
        {
            this.root = workshopRoot;
            this.art = artCatalog;
            this.host = interactionHost;
            this.uiClicked = onUiClicked;
            this.heroRow = this.root.Q("orb-hero-row");
            this.abilityPool = this.root.Q<ScrollView>("orb-ability-pool");
            this.supportPool = this.root.Q<ScrollView>("orb-support-pool");
            this.supportHint = this.root.Q<Label>("orb-support-hint");
            this.boardName = this.root.Q<Label>("orb-board-name");
            this.boardMeta = this.root.Q<Label>("orb-board-meta");
            this.socketBoard = this.root.Q("orb-socket-board");
            this.removeAbility = this.root.Q<Button>("orb-remove-ability");
            this.unlinkSupport = this.root.Q<Button>("orb-unlink-support");
            this.feedback = this.root.Q<Label>("orb-feedback");
            this.previewIcon = this.root.Q("orb-preview-icon");
            this.previewName = this.root.Q<Label>("orb-preview-name");
            this.previewDesc = this.root.Q<Label>("orb-preview-desc");
            this.previewStats = this.root.Q("orb-preview-stats");
            this.previewEffects = this.root.Q<Label>("orb-preview-effects");
            this.previewSupports = this.root.Q("orb-preview-supports");
            this.inspectToggle = this.root.Q<Button>("orb-inspect-toggle");
            this.previewInspect = this.root.Q<Label>("orb-preview-inspect");
            this.dragLayer = this.root.Q("orb-drag-layer");

            this.BindButton(this.removeAbility, this.OnRemoveAbility);
            this.BindButton(this.unlinkSupport, this.OnUnlinkSupport);
            this.BindButton(this.inspectToggle, this.OnToggleInspect);
            this.HideScrollChrome(this.abilityPool);
            this.HideScrollChrome(this.supportPool);
        }

        public void Show(GameCatalog workshopCatalog, PartyOrbLoadout workshopLoadout)
        {
            this.catalog = workshopCatalog;
            this.loadout = workshopLoadout;
            this.Refresh();
        }

        public void Refresh()
        {
            if (this.catalog == null || this.loadout == null || this.heroRow == null)
            {
                return;
            }

            this.ClearDragVisuals();
            this.dropTargets.Clear();
            this.host?.BeginSurface(this);
            this.EnsureSelection();
            this.FillHeroes();
            this.FillAbilityPool();
            this.FillSupportPool();
            this.FillSocketBoard();
            this.FillPreview();
            this.RefreshActions();
            this.RegisterPoolDropTargets();
        }

        private void EnsureSelection()
        {
            var character = this.loadout.Character(this.heroId);
            if (this.abilityOrbId == null && character.AbilityOrbs.Count > 0)
            {
                this.abilityOrbId = character.AbilityOrbs[0].AbilityOrbId;
            }

            if (!string.IsNullOrEmpty(this.abilityOrbId) && character.FindAbility(this.abilityOrbId) == null)
            {
                this.abilityOrbId = character.AbilityOrbs.Count > 0 ? character.AbilityOrbs[0].AbilityOrbId : null;
                this.supportOrbId = null;
            }

            if (!string.IsNullOrEmpty(this.supportOrbId))
            {
                var equipped = string.IsNullOrEmpty(this.abilityOrbId) ? null : character.FindAbility(this.abilityOrbId);
                if (equipped == null || !equipped.SupportOrbIds.Contains(this.supportOrbId))
                {
                    this.supportOrbId = null;
                }
            }
        }

        private void FillHeroes()
        {
            this.heroRow.Clear();
            foreach (var id in HeroIds)
            {
                string captured = id;
                var hero = this.catalog.ActorTemplates[id];
                bool selected = id == this.heroId;
                var button = new Button { text = "" };
                button.AddToClassList("orb-hero-button");
                button.EnableInClassList("selected", selected);
                button.tooltip = hero.DisplayName + " — " + hero.ClassName;

                var portrait = new VisualElement();
                portrait.AddToClassList("orb-hero-portrait");
                portrait.pickingMode = PickingMode.Ignore;
                this.SetPortrait(portrait, id);

                var copy = new VisualElement();
                copy.AddToClassList("orb-hero-copy");
                copy.pickingMode = PickingMode.Ignore;
                var name = new Label(hero.DisplayName);
                name.AddToClassList("orb-hero-name");
                name.pickingMode = PickingMode.Ignore;
                var cls = new Label(hero.ClassName);
                cls.AddToClassList("orb-hero-class");
                cls.pickingMode = PickingMode.Ignore;
                copy.Add(name);
                copy.Add(cls);
                if (selected)
                {
                    var mark = new Label("Selected");
                    mark.AddToClassList("orb-hero-selected");
                    mark.pickingMode = PickingMode.Ignore;
                    copy.Add(mark);
                }

                button.Add(portrait);
                button.Add(copy);
                button.clicked += () =>
                {
                    this.Click();
                    this.heroId = captured;
                    this.abilityOrbId = null;
                    this.supportOrbId = null;
                    this.SetFeedback("");
                    this.Refresh();
                };
                this.heroRow.Add(button);
            }
        }

        private void FillAbilityPool()
        {
            this.abilityPool.contentContainer.Clear();
            bool empty = this.loadout.AbilityOrbPool.Count == 0;
            this.abilityPool.EnableInClassList("orb-pool-compact", empty);
            if (empty)
            {
                this.abilityPool.contentContainer.Add(this.EmptyLabel("Every Ability Orb is assigned. Drag one back here, or use Remove on a socket."));
                return;
            }

            foreach (var orbId in this.loadout.AbilityOrbPool)
            {
                string captured = orbId;
                var orb = this.catalog.ItemTemplates[orbId];
                var ability = this.catalog.AbilityTemplates[orb.GrantedAbilityId];
                var tile = this.CreatePoolTile(orb.Name, ability.Name + "  ·  " + ability.ActionPoints + " AP", this.AbilitySprite(ability.Id), false, true);
                this.BindDrag(tile, new OrbDragPayload(OrbDragKind.Ability, captured, null, true), () => this.AssignAbility(captured));
                this.abilityPool.contentContainer.Add(tile);
            }

            this.abilityPool.contentContainer.Add(this.EmptyLabel("Drag an assigned Ability Orb here to unassign it."));
        }

        private void FillSupportPool()
        {
            this.supportPool.contentContainer.Clear();
            bool hasAbility = !string.IsNullOrEmpty(this.abilityOrbId);
            if (this.supportHint != null)
            {
                this.supportHint.text = hasAbility
                    ? "Drag a support onto a socket, or click to link it to the selected ability. Incompatible supports stay listed with the reason."
                    : "Select an Ability Orb, then drag or click a compatible support.";
            }

            if (this.loadout.SupportOrbPool.Count == 0)
            {
                this.supportPool.contentContainer.Add(this.EmptyLabel("Every Support Orb is linked. Drag one back here, or use Unlink on a socket."));
                return;
            }

            foreach (var supportId in this.loadout.SupportOrbPool)
            {
                string captured = supportId;
                var support = this.catalog.ItemTemplates[supportId];
                CompatibilityResult preview = hasAbility
                    ? this.loadout.PreviewLink(this.abilityOrbId, supportId)
                    : CompatibilityResult.Incompatible("Select an equipped Ability Orb first.");
                string meta = preview.IsCompatible ? support.Description : preview.Reason;
                var tile = this.CreatePoolTile(support.Name, meta, this.SupportSprite(supportId), !preview.IsCompatible, preview.IsCompatible);
                this.BindDrag(tile, new OrbDragPayload(OrbDragKind.Support, captured, null, true), () => this.LinkSupport(this.abilityOrbId, captured));
                this.supportPool.contentContainer.Add(tile);
            }

            this.supportPool.contentContainer.Add(this.EmptyLabel("Drag a linked support here to unlink it."));
        }

        private void FillSocketBoard()
        {
            this.socketBoard.Clear();
            var hero = this.catalog.ActorTemplates[this.heroId];
            var character = this.loadout.Character(this.heroId);
            if (this.boardName != null)
            {
                this.boardName.text = hero.DisplayName + "'s build";
            }

            if (this.boardMeta != null)
            {
                this.boardMeta.text = character.AbilityOrbs.Count + " / " + PartyOrbLoadout.MaxAbilityOrbsPerCharacter + " Ability Orbs socketed";
            }

            for (int slot = 0; slot < PartyOrbLoadout.MaxAbilityOrbsPerCharacter; slot++)
            {
                this.socketBoard.Add(this.CreateAbilityColumn(character, slot));
            }
        }

        private VisualElement CreateAbilityColumn(CharacterOrbLoadout character, int slot)
        {
            var column = new VisualElement();
            column.AddToClassList("orb-socket-column");
            EquippedAbilityOrb equipped = slot < character.AbilityOrbs.Count ? character.AbilityOrbs[slot] : null;
            bool selected = equipped != null && equipped.AbilityOrbId == this.abilityOrbId;
            column.EnableInClassList("selected", selected);

            var abilitySocket = new Button { text = "" };
            abilitySocket.AddToClassList("orb-ability-socket");
            abilitySocket.EnableInClassList("empty", equipped == null);
            abilitySocket.EnableInClassList("selected", selected);
            this.MarkDropTarget(abilitySocket, new OrbDropTarget("ability-socket", equipped != null ? equipped.AbilityOrbId : null, equipped == null));

            var icon = new VisualElement();
            icon.AddToClassList("orb-socket-icon");
            icon.pickingMode = PickingMode.Ignore;
            if (equipped == null)
            {
                icon.AddToClassList("empty");
                var empty = new Label("Empty socket");
                empty.AddToClassList("orb-socket-empty-label");
                empty.pickingMode = PickingMode.Ignore;
                abilitySocket.Add(icon);
                abilitySocket.Add(empty);
                abilitySocket.tooltip = "";
                abilitySocket.clicked += () =>
                {
                    this.Click();
                    this.SetFeedback("Drag an Ability Orb onto this socket, or click an orb in the pool.");
                };
            }
            else
            {
                string captured = equipped.AbilityOrbId;
                var orb = this.catalog.ItemTemplates[captured];
                var ability = this.catalog.AbilityTemplates[orb.GrantedAbilityId];
                this.SetSprite(icon, this.AbilitySprite(ability.Id));
                var name = new Label(ability.Name);
                name.AddToClassList("orb-socket-name");
                name.pickingMode = PickingMode.Ignore;
                abilitySocket.Add(icon);
                abilitySocket.Add(name);
                abilitySocket.tooltip = orb.Description;
                this.BindDrag(abilitySocket, new OrbDragPayload(OrbDragKind.Ability, captured, captured, false), () =>
                {
                    this.abilityOrbId = captured;
                    this.supportOrbId = null;
                    this.SetFeedback("");
                    this.Refresh();
                });
                if (selected)
                {
                    abilitySocket.Add(this.CreateRemoveButton("Remove Ability Orb", this.OnRemoveAbility));
                }
            }

            column.Add(abilitySocket);

            var stem = new VisualElement();
            stem.AddToClassList("orb-link-stem");
            stem.pickingMode = PickingMode.Ignore;
            column.Add(stem);

            var supportRow = new VisualElement();
            supportRow.AddToClassList("orb-support-row");
            int maxSupports = PartyOrbLoadout.MaxSupportOrbsPerAbility;
            if (equipped != null && this.catalog.ItemTemplates.TryGetValue(equipped.AbilityOrbId, out var abilityOrb))
            {
                maxSupports = abilityOrb.MaxSupportSockets;
            }

            for (int i = 0; i < maxSupports; i++)
            {
                supportRow.Add(this.CreateSupportSocket(equipped, i));
            }

            column.Add(supportRow);
            return column;
        }

        private VisualElement CreateSupportSocket(EquippedAbilityOrb equipped, int index)
        {
            var socket = new Button { text = "" };
            socket.AddToClassList("orb-support-socket");
            bool linked = equipped != null && index < equipped.SupportOrbIds.Count;
            socket.EnableInClassList("linked", linked);
            this.MarkDropTarget(socket, new OrbDropTarget("support-socket", equipped != null ? equipped.AbilityOrbId : null, !linked));

            if (!linked)
            {
                var plus = new Label("+");
                plus.AddToClassList("orb-support-plus");
                plus.pickingMode = PickingMode.Ignore;
                socket.Add(plus);
                socket.tooltip = "";
                socket.clicked += () =>
                {
                    this.Click();
                    if (equipped == null)
                    {
                        this.SetFeedback("Socket an Ability Orb before linking supports.");
                        return;
                    }

                    this.abilityOrbId = equipped.AbilityOrbId;
                    this.supportOrbId = null;
                    this.SetFeedback("Drag a compatible Support Orb onto this socket, or click one in the pool.");
                    this.Refresh();
                };
                return socket;
            }

            string capturedAbility = equipped.AbilityOrbId;
            string capturedSupport = equipped.SupportOrbIds[index];
            var support = this.catalog.ItemTemplates[capturedSupport];
            bool selected = capturedSupport == this.supportOrbId && capturedAbility == this.abilityOrbId;
            socket.EnableInClassList("selected", selected);
            var icon = new VisualElement();
            icon.AddToClassList("orb-support-socket-icon");
            icon.pickingMode = PickingMode.Ignore;
            this.SetSprite(icon, this.SupportSprite(capturedSupport));
            socket.Add(icon);
            socket.tooltip = support.Name + " — " + support.Description;
            this.BindDrag(socket, new OrbDragPayload(OrbDragKind.Support, capturedSupport, capturedAbility, false), () =>
            {
                this.abilityOrbId = capturedAbility;
                this.supportOrbId = capturedSupport;
                this.SetFeedback("");
                this.Refresh();
            });
            if (selected)
            {
                socket.Add(this.CreateRemoveButton("Unlink Support", this.OnUnlinkSupport));
            }

            return socket;
        }

        private void FillPreview()
        {
            this.previewStats.Clear();
            this.previewSupports.Clear();
            this.SetSprite(this.previewIcon, null);

            if (string.IsNullOrEmpty(this.abilityOrbId))
            {
                this.previewName.text = "No Ability Orb selected";
                this.previewDesc.text = "Socket an Ability Orb to preview the resulting ability.";
                this.previewEffects.text = "";
                this.previewInspect.text = "";
                this.ApplyInspectVisibility();
                return;
            }

            var equipped = this.loadout.Character(this.heroId).FindAbility(this.abilityOrbId);
            if (equipped == null)
            {
                this.previewName.text = "No Ability Orb selected";
                this.previewDesc.text = "Socket an Ability Orb to preview the resulting ability.";
                this.previewEffects.text = "";
                this.previewInspect.text = "";
                this.ApplyInspectVisibility();
                return;
            }

            var modified = this.loadout.Compose(this.heroId, this.abilityOrbId);
            var ability = modified.Runtime;
            this.SetSprite(this.previewIcon, this.AbilitySprite(modified.BaseTemplate.Id));
            this.previewName.text = ability.Name;
            this.previewDesc.text = modified.BaseTemplate.Description;
            this.AddStat("AP", ability.ActionPoints.ToString());
            this.AddStat("Range", ability.Range.ToString());
            this.AddStat("Area", ability.AreaRadius.ToString());
            this.AddStat("Casts", ability.Casts.ToString());
            this.previewEffects.text = this.DescribeEffects(ability);

            if (modified.LinkedSupportIds.Count == 0)
            {
                var none = new Label("No Support Orbs linked.");
                none.AddToClassList("orb-preview-support-name");
                none.pickingMode = PickingMode.Ignore;
                this.previewSupports.Add(none);
            }
            else
            {
                for (int i = 0; i < modified.LinkedSupportIds.Count; i++)
                {
                    var row = new VisualElement();
                    row.AddToClassList("orb-preview-support");
                    row.pickingMode = PickingMode.Ignore;
                    var icon = new VisualElement();
                    icon.AddToClassList("orb-preview-support-icon");
                    icon.pickingMode = PickingMode.Ignore;
                    this.SetSprite(icon, this.SupportSprite(modified.LinkedSupportIds[i]));
                    var name = new Label(modified.LinkedSupportNames[i]);
                    name.AddToClassList("orb-preview-support-name");
                    name.pickingMode = PickingMode.Ignore;
                    row.Add(icon);
                    row.Add(name);
                    this.previewSupports.Add(row);
                }
            }

            this.previewInspect.text = AbilityInspector.Describe(this.catalog, modified.BaseTemplate, modified);
            this.ApplyInspectVisibility();
        }

        private void RefreshActions()
        {
            if (this.removeAbility != null)
            {
                this.removeAbility.SetEnabled(!string.IsNullOrEmpty(this.abilityOrbId));
            }

            if (this.unlinkSupport != null)
            {
                this.unlinkSupport.SetEnabled(!string.IsNullOrEmpty(this.supportOrbId));
            }
        }

        private void AssignAbility(string abilityOrbId)
        {
            this.Click();
            var result = this.loadout.TryAssignAbility(this.heroId, abilityOrbId);
            this.SetFeedback(result.IsCompatible ? "" : result.Reason);
            if (result.IsCompatible)
            {
                this.abilityOrbId = abilityOrbId;
                this.supportOrbId = null;
            }

            this.Refresh();
        }

        private void LinkSupport(string targetAbilityOrbId, string supportOrbId)
        {
            this.Click();
            if (string.IsNullOrEmpty(targetAbilityOrbId))
            {
                this.SetFeedback("Select an equipped Ability Orb first.");
                return;
            }

            var result = this.loadout.TryLinkSupport(this.heroId, targetAbilityOrbId, supportOrbId);
            this.SetFeedback(result.IsCompatible ? "" : result.Reason);
            if (result.IsCompatible)
            {
                this.abilityOrbId = targetAbilityOrbId;
                this.supportOrbId = supportOrbId;
            }

            this.Refresh();
        }

        private void OnRemoveAbility()
        {
            this.Click();
            if (string.IsNullOrEmpty(this.abilityOrbId))
            {
                this.SetFeedback("Select an equipped Ability Orb to remove it.");
                return;
            }

            var result = this.loadout.TryUnassignAbility(this.heroId, this.abilityOrbId);
            this.SetFeedback(result.IsCompatible ? "" : result.Reason);
            if (result.IsCompatible)
            {
                this.abilityOrbId = null;
                this.supportOrbId = null;
            }

            this.Refresh();
        }

        private void OnUnlinkSupport()
        {
            this.Click();
            if (string.IsNullOrEmpty(this.abilityOrbId) || string.IsNullOrEmpty(this.supportOrbId))
            {
                this.SetFeedback("Select a linked Support Orb to unlink it.");
                return;
            }

            var result = this.loadout.TryUnlinkSupport(this.heroId, this.abilityOrbId, this.supportOrbId);
            this.SetFeedback(result.IsCompatible ? "" : result.Reason);
            if (result.IsCompatible)
            {
                this.supportOrbId = null;
            }

            this.Refresh();
        }

        private void OnToggleInspect()
        {
            this.Click();
            this.inspectVisible = !this.inspectVisible;
            this.ApplyInspectVisibility();
        }

        private void ApplyInspectVisibility()
        {
            if (this.inspectToggle != null)
            {
                this.inspectToggle.text = this.inspectVisible ? "Hide inspect details" : "Inspect details";
            }

            if (this.previewInspect != null)
            {
                this.previewInspect.EnableInClassList("visible", this.inspectVisible);
            }
        }

        private void BindDrag(VisualElement element, OrbDragPayload payload, System.Action onClick)
        {
            System.Action activate = () =>
            {
                this.Click();
                onClick?.Invoke();
            };
            var kind = payload.Kind == OrbDragKind.Ability ? HudIconKind.AbilityOrb : HudIconKind.SupportOrb;
            var sprite = payload.Kind == OrbDragKind.Ability
                ? this.AbilitySprite(this.catalog.ItemTemplates[payload.OrbId].GrantedAbilityId)
                : this.SupportSprite(payload.OrbId);
            string caption = payload.Kind == OrbDragKind.Ability
                ? this.catalog.ItemTemplates[payload.OrbId].Name
                : this.catalog.ItemTemplates[payload.OrbId].Name;
            var hudPayload = new HudIconPayload(kind, payload.OrbId, payload.FromPool ? "pool" : "socket", payload.FromPool, sprite, caption, payload.SourceAbilityOrbId, this.heroId);
            this.host?.BindIcon(element, hudPayload, true);
            element.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                activate();
                evt.StopPropagation();
            });
        }

        public string TooltipFor(HudIconPayload payload)
        {
            if (payload == null || this.catalog == null)
            {
                return "";
            }

            if (payload.Kind == HudIconKind.AbilityOrb && this.catalog.ItemTemplates.TryGetValue(payload.Id, out var abilityOrb))
            {
                return BuildInspector.DescribeAbilityOrb(this.catalog, abilityOrb);
            }

            if (payload.Kind == HudIconKind.SupportOrb && this.catalog.ItemTemplates.TryGetValue(payload.Id, out var supportOrb))
            {
                return BuildInspector.DescribeSupportOrb(supportOrb);
            }

            return payload.Caption ?? "";
        }

        public void PerformDefault(HudIconPayload payload)
        {
            this.Click();
            if (payload == null)
            {
                return;
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                if (payload.FromPool)
                {
                    this.AssignAbility(payload.Id);
                }
                else
                {
                    this.abilityOrbId = payload.Id;
                    this.Refresh();
                }

                return;
            }

            if (payload.Kind == HudIconKind.SupportOrb)
            {
                if (payload.FromPool)
                {
                    this.LinkSupport(this.abilityOrbId, payload.Id);
                }
                else
                {
                    this.abilityOrbId = payload.SourceId;
                    this.supportOrbId = payload.Id;
                    this.Refresh();
                }
            }
        }

        public IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload)
        {
            var actions = new List<HudMenuAction>();
            if (payload == null)
            {
                return actions;
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                actions.Add(new HudMenuAction(payload.FromPool ? "Equip" : "Unequip", () =>
                {
                    if (payload.FromPool)
                    {
                        this.AssignAbility(payload.Id);
                    }
                    else
                    {
                        this.abilityOrbId = payload.Id;
                        this.OnRemoveAbility();
                    }
                }));
            }
            else if (payload.Kind == HudIconKind.SupportOrb)
            {
                actions.Add(new HudMenuAction(payload.FromPool ? "Equip" : "Unequip", () =>
                {
                    if (payload.FromPool)
                    {
                        this.LinkSupport(this.abilityOrbId, payload.Id);
                    }
                    else
                    {
                        this.abilityOrbId = payload.SourceId;
                        this.supportOrbId = payload.Id;
                        this.OnUnlinkSupport();
                    }
                }));
            }

            return actions;
        }

        public bool CanDrop(HudIconPayload payload, HudDropTarget target)
        {
            return this.EvaluateDrop(this.ToOrbPayload(payload), this.ToOrbTarget(target)).IsCompatible;
        }

        public void ApplyDrop(HudIconPayload payload, HudDropTarget target)
        {
            this.ApplyDrop(this.ToOrbPayload(payload), this.ToOrbTarget(target));
        }

        public Sprite GhostSprite(HudIconPayload payload)
        {
            return payload != null ? payload.Sprite : null;
        }

        public string GhostLabel(HudIconPayload payload)
        {
            return payload != null ? payload.Caption : "";
        }

        private OrbDragPayload ToOrbPayload(HudIconPayload payload)
        {
            if (payload == null)
            {
                return null;
            }

            var kind = payload.Kind == HudIconKind.SupportOrb ? OrbDragKind.Support : OrbDragKind.Ability;
            return new OrbDragPayload(kind, payload.Id, payload.SourceId, payload.FromPool);
        }

        private OrbDropTarget ToOrbTarget(HudDropTarget target)
        {
            if (target == null)
            {
                return null;
            }

            return new OrbDropTarget(target.Kind, target.AbilityOrbId, target.IsEmpty);
        }

        private void OnDragStarted(OrbDragPayload payload, Vector2 panelPosition)
        {
            this.activeDrag = payload;
            this.CreateGhost(payload);
            this.MoveGhost(panelPosition);
            this.HighlightDropTargets(payload, panelPosition);
        }

        private void OnDragMoved(Vector2 panelPosition)
        {
            this.MoveGhost(panelPosition);
            if (this.activeDrag != null)
            {
                this.HighlightDropTargets(this.activeDrag, panelPosition);
            }
        }

        private void OnDragEnded(OrbDragPayload payload, Vector2 panelPosition)
        {
            var target = this.FindDropTarget(panelPosition);
            this.ClearDragVisuals();
            this.ApplyDrop(payload, target);
        }

        private void OnDragCancelled()
        {
            this.ClearDragVisuals();
        }

        private void ApplyDrop(OrbDragPayload payload, OrbDropTarget target)
        {
            if (payload == null)
            {
                return;
            }

            if (target == null)
            {
                this.SetFeedback("Drop the orb onto a socket or back into its pool.");
                return;
            }

            if (payload.Kind == OrbDragKind.Ability)
            {
                this.ApplyAbilityDrop(payload, target);
                return;
            }

            this.ApplySupportDrop(payload, target);
        }

        private void ApplyAbilityDrop(OrbDragPayload payload, OrbDropTarget target)
        {
            if (target.Kind == "ability-pool")
            {
                if (payload.FromPool)
                {
                    this.SetFeedback("");
                    return;
                }

                this.abilityOrbId = payload.OrbId;
                this.OnRemoveAbility();
                return;
            }

            if (target.Kind != "ability-socket")
            {
                this.SetFeedback("Ability Orbs can only be dropped onto ability sockets.");
                return;
            }

            if (!payload.FromPool)
            {
                this.abilityOrbId = payload.OrbId;
                this.SetFeedback("");
                this.Refresh();
                return;
            }

            if (!target.IsEmpty)
            {
                this.SetFeedback("That ability socket is already filled.");
                return;
            }

            this.AssignAbility(payload.OrbId);
        }

        private void ApplySupportDrop(OrbDragPayload payload, OrbDropTarget target)
        {
            if (target.Kind == "support-pool")
            {
                if (payload.FromPool)
                {
                    this.SetFeedback("");
                    return;
                }

                this.abilityOrbId = payload.SourceAbilityOrbId;
                this.supportOrbId = payload.OrbId;
                this.OnUnlinkSupport();
                return;
            }

            if (target.Kind != "support-socket")
            {
                this.SetFeedback("Support Orbs can only be dropped onto support sockets.");
                return;
            }

            if (string.IsNullOrEmpty(target.AbilityOrbId))
            {
                this.SetFeedback("Socket an Ability Orb before linking supports.");
                return;
            }

            if (!target.IsEmpty)
            {
                this.SetFeedback("That support socket is already filled.");
                return;
            }

            if (!payload.FromPool)
            {
                if (payload.SourceAbilityOrbId == target.AbilityOrbId)
                {
                    this.SetFeedback("");
                    return;
                }

                var unlink = this.loadout.TryUnlinkSupport(this.heroId, payload.SourceAbilityOrbId, payload.OrbId);
                if (!unlink.IsCompatible)
                {
                    this.SetFeedback(unlink.Reason);
                    this.Refresh();
                    return;
                }
            }

            this.LinkSupport(target.AbilityOrbId, payload.OrbId);
        }

        private void HighlightDropTargets(OrbDragPayload payload, Vector2 panelPosition)
        {
            var hovered = this.FindDropElement(panelPosition);
            foreach (var element in this.dropTargets)
            {
                element.RemoveFromClassList("drop-valid");
                element.RemoveFromClassList("drop-invalid");
                element.RemoveFromClassList("drop-ready");
                var target = element.userData as OrbDropTarget;
                var result = this.EvaluateDrop(payload, target);
                if (result.IsCompatible)
                {
                    if (target != null && (target.Kind == "ability-pool" || target.Kind == "support-pool"))
                    {
                        element.AddToClassList("drop-ready");
                    }
                    else
                    {
                        element.AddToClassList("drop-valid");
                    }
                }
                else if (element == hovered)
                {
                    element.AddToClassList("drop-invalid");
                    this.SetFeedback(result.Reason);
                }
            }
        }

        private CompatibilityResult EvaluateDrop(OrbDragPayload payload, OrbDropTarget target)
        {
            if (payload == null || target == null)
            {
                return CompatibilityResult.Incompatible("Drop the orb onto a socket or back into its pool.");
            }

            if (payload.Kind == OrbDragKind.Ability)
            {
                if (target.Kind == "ability-pool")
                {
                    return payload.FromPool
                        ? CompatibilityResult.Compatible()
                        : CompatibilityResult.Compatible();
                }

                if (target.Kind != "ability-socket")
                {
                    return CompatibilityResult.Incompatible("Ability Orbs can only be dropped onto ability sockets.");
                }

                if (!payload.FromPool)
                {
                    return CompatibilityResult.Compatible();
                }

                return target.IsEmpty
                    ? CompatibilityResult.Compatible()
                    : CompatibilityResult.Incompatible("That ability socket is already filled.");
            }

            if (target.Kind == "support-pool")
            {
                return CompatibilityResult.Compatible();
            }

            if (target.Kind != "support-socket")
            {
                return CompatibilityResult.Incompatible("Support Orbs can only be dropped onto support sockets.");
            }

            if (string.IsNullOrEmpty(target.AbilityOrbId))
            {
                return CompatibilityResult.Incompatible("Socket an Ability Orb before linking supports.");
            }

            if (!target.IsEmpty)
            {
                return CompatibilityResult.Incompatible("That support socket is already filled.");
            }

            return this.loadout.PreviewLink(target.AbilityOrbId, payload.OrbId);
        }

        private void CreateGhost(OrbDragPayload payload)
        {
            this.ClearGhost();
            if (this.dragLayer == null)
            {
                return;
            }

            this.dragGhost = new VisualElement();
            this.dragGhost.AddToClassList("orb-drag-ghost");
            this.dragGhost.pickingMode = PickingMode.Ignore;
            this.dragGhost.usageHints = UsageHints.DynamicTransform;
            var icon = new VisualElement();
            icon.AddToClassList("orb-drag-ghost-icon");
            icon.pickingMode = PickingMode.Ignore;
            string title;
            if (payload.Kind == OrbDragKind.Ability)
            {
                var orb = this.catalog.ItemTemplates[payload.OrbId];
                var ability = this.catalog.AbilityTemplates[orb.GrantedAbilityId];
                this.SetSprite(icon, this.AbilitySprite(ability.Id));
                title = orb.Name;
            }
            else
            {
                var support = this.catalog.ItemTemplates[payload.OrbId];
                this.SetSprite(icon, this.SupportSprite(payload.OrbId));
                title = support.Name;
            }

            var name = new Label(title);
            name.AddToClassList("orb-drag-ghost-name");
            name.pickingMode = PickingMode.Ignore;
            this.dragGhost.Add(icon);
            this.dragGhost.Add(name);
            this.dragLayer.Add(this.dragGhost);
        }

        private void MoveGhost(Vector2 panelPosition)
        {
            if (this.dragGhost == null || this.dragLayer == null)
            {
                return;
            }

            Vector2 local = this.dragLayer.WorldToLocal(panelPosition);
            this.dragGhost.style.left = local.x + 12f;
            this.dragGhost.style.top = local.y + 12f;
        }

        private VisualElement FindDropElement(Vector2 panelPosition)
        {
            for (int i = this.dropTargets.Count - 1; i >= 0; i--)
            {
                if (this.dropTargets[i].worldBound.Contains(panelPosition))
                {
                    return this.dropTargets[i];
                }
            }

            return null;
        }

        private OrbDropTarget FindDropTarget(Vector2 panelPosition)
        {
            var element = this.FindDropElement(panelPosition);
            return element != null ? element.userData as OrbDropTarget : null;
        }

        private void MarkDropTarget(VisualElement element, OrbDropTarget target)
        {
            element.userData = target;
            this.dropTargets.Add(element);
            this.host?.RegisterDropTarget(element, new HudDropTarget(target.Kind, target.IsEmpty, this.heroId, target.AbilityOrbId));
        }

        private void RegisterPoolDropTargets()
        {
            if (this.abilityPool != null)
            {
                this.MarkDropTarget(this.abilityPool, new OrbDropTarget("ability-pool", null, true));
            }

            if (this.supportPool != null)
            {
                this.MarkDropTarget(this.supportPool, new OrbDropTarget("support-pool", null, true));
            }
        }

        private void ClearDragVisuals()
        {
            this.activeDrag = null;
            this.ClearGhost();
            foreach (var element in this.dropTargets)
            {
                element.RemoveFromClassList("drop-valid");
                element.RemoveFromClassList("drop-invalid");
                element.RemoveFromClassList("drop-ready");
            }

            if (this.abilityPool != null)
            {
                this.abilityPool.RemoveFromClassList("drop-ready");
            }

            if (this.supportPool != null)
            {
                this.supportPool.RemoveFromClassList("drop-ready");
            }
        }

        private void ClearGhost()
        {
            if (this.dragGhost != null)
            {
                this.dragGhost.RemoveFromHierarchy();
                this.dragGhost = null;
            }
        }

        private Button CreateRemoveButton(string tooltip, System.Action handler)
        {
            var button = new Button { text = "×" };
            button.AddToClassList("orb-socket-remove");
            button.tooltip = tooltip;
            button.style.backgroundImage = StyleKeyword.None;
            button.clicked += () =>
            {
                handler();
            };
            button.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            return button;
        }

        private Button CreatePoolTile(string title, string meta, Sprite sprite, bool incompatible, bool compatible)
        {
            var tile = new Button { text = "" };
            tile.AddToClassList("orb-tile");
            tile.EnableInClassList("incompatible", incompatible);
            tile.EnableInClassList("compatible", compatible && !incompatible);
            var icon = new VisualElement();
            icon.AddToClassList("orb-tile-icon");
            icon.pickingMode = PickingMode.Ignore;
            this.SetSprite(icon, sprite);
            var copy = new VisualElement();
            copy.AddToClassList("orb-tile-copy");
            copy.pickingMode = PickingMode.Ignore;
            var name = new Label(title);
            name.AddToClassList("orb-tile-name");
            name.pickingMode = PickingMode.Ignore;
            var detail = new Label(meta);
            detail.AddToClassList("orb-tile-meta");
            detail.pickingMode = PickingMode.Ignore;
            copy.Add(name);
            copy.Add(detail);
            tile.Add(icon);
            tile.Add(copy);
            tile.tooltip = incompatible ? meta : title;
            return tile;
        }

        private void AddStat(string label, string value)
        {
            var chip = new VisualElement();
            chip.AddToClassList("orb-stat-chip");
            chip.pickingMode = PickingMode.Ignore;
            var caption = new Label(label);
            caption.AddToClassList("orb-stat-label");
            caption.pickingMode = PickingMode.Ignore;
            var amount = new Label(value);
            amount.AddToClassList("orb-stat-value");
            amount.pickingMode = PickingMode.Ignore;
            chip.Add(caption);
            chip.Add(amount);
            this.previewStats.Add(chip);
        }

        private string DescribeEffects(Ability ability)
        {
            var sb = new StringBuilder();
            foreach (var effect in ability.Effects)
            {
                if (sb.Length > 0)
                {
                    sb.Append("\n");
                }

                if (effect.Kind == EffectKind.Damage)
                {
                    sb.Append("Damage ").Append(effect.Min).Append("-").Append(effect.Max);
                    if (ability.DamageMultiplier != 1f)
                    {
                        sb.Append("  x").Append(ability.DamageMultiplier.ToString("0.##"));
                    }
                }
                else if (effect.Kind == EffectKind.Heal)
                {
                    sb.Append("Heal ").Append(effect.Min).Append("-").Append(effect.Max);
                    if (ability.DamageMultiplier != 1f)
                    {
                        sb.Append("  x").Append(ability.DamageMultiplier.ToString("0.##"));
                    }
                }
                else if (effect.Kind == EffectKind.Status)
                {
                    string statusName = effect.StatusId;
                    if (this.catalog.StatusTemplates.TryGetValue(effect.StatusId, out var status))
                    {
                        statusName = status.Name;
                    }

                    sb.Append("Applies ").Append(statusName).Append(" (").Append(effect.Duration + ability.DurationBonus).Append(" turns)");
                }
                else if (effect.Kind == EffectKind.Teleport)
                {
                    sb.Append("Teleport to an empty tile.");
                }
            }

            return sb.ToString();
        }

        private Label EmptyLabel(string text)
        {
            var label = new Label(text);
            label.AddToClassList("orb-empty");
            label.pickingMode = PickingMode.Ignore;
            return label;
        }

        private Sprite AbilitySprite(string abilityId)
        {
            return this.art != null ? this.art.AbilityIcon(abilityId) : null;
        }

        private Sprite SupportSprite(string supportId)
        {
            return this.art != null ? this.art.SupportIcon(supportId) : null;
        }

        private void SetPortrait(VisualElement element, string defId)
        {
            if (element == null)
            {
                return;
            }

            var texture = this.art != null ? this.art.Portrait(defId) : null;
            if (texture != null)
            {
                element.style.backgroundImage = new StyleBackground(texture);
            }
            else
            {
                element.style.backgroundImage = StyleKeyword.None;
            }
        }

        private void SetSprite(VisualElement element, Sprite sprite)
        {
            if (element == null)
            {
                return;
            }

            if (sprite != null)
            {
                element.style.backgroundImage = new StyleBackground(sprite);
            }
            else
            {
                element.style.backgroundImage = StyleKeyword.None;
            }
        }

        private void SetFeedback(string text)
        {
            if (this.feedback != null)
            {
                this.feedback.text = text ?? "";
            }
        }

        private void BindButton(Button button, System.Action handler)
        {
            if (button == null)
            {
                return;
            }

            button.style.backgroundImage = StyleKeyword.None;
            button.clicked += handler;
        }

        private void HideScrollChrome(ScrollView scroll)
        {
            if (scroll == null)
            {
                return;
            }

            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        }

        private void Click()
        {
            this.uiClicked?.Invoke();
        }
    }
}
