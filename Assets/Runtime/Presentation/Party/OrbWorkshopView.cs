using System.Collections.Generic;
using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;
using Tactics.Runtime.Domain.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Link-slot workshop for assigning Ability Orbs and linking Support Orbs.
    /// </summary>
    public sealed class OrbWorkshopView : IHudIconSurface
    {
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
        private readonly VisualElement linkGrid;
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
        private ICharacterTemplate partyMember;
        private IItemTemplate abilityOrb;
        private IItemTemplate supportOrb;
        private bool inspectVisible;
        private VisualElement dragGhost;
        private OrbDragPayload activeDrag;

        public OrbWorkshopView(VisualElement workshopRoot, HudArtCatalog artCatalog, HudInteractionHost interactionHost, System.Action onUiClicked)
        {
            this.root = workshopRoot;
            this.art = artCatalog;
            this.host = interactionHost;
            this.uiClicked = onUiClicked;
            this.heroRow = this.root.Q("orb-partyMember-row");
            this.abilityPool = this.root.Q<ScrollView>("orb-ability-pool");
            this.supportPool = this.root.Q<ScrollView>("orb-support-pool");
            this.supportHint = this.root.Q<Label>("orb-support-hint");
            this.boardName = this.root.Q<Label>("orb-grid-name");
            this.boardMeta = this.root.Q<Label>("orb-grid-meta");
            this.linkGrid = this.root.Q("orb-link-grid");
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
            IReadOnlyList<ICharacterTemplate> partyMembers = this.PartyMembers();
            if (this.partyMember == null && partyMembers.Count > 0)
            {
                this.partyMember = partyMembers[partyMembers.Count - 1];
            }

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
            this.FillPartyMembers();
            this.FillAbilityPool();
            this.FillSupportPool();
            this.FillLinkGrid();
            this.FillPreview();
            this.RefreshActions();
            this.RegisterPoolDropTargets();
        }

        private void EnsureSelection()
        {
            var character = this.loadout.Character(this.partyMember);
            if (this.abilityOrb == null && character.AbilityOrbs.Count > 0)
            {
                this.abilityOrb = character.AbilityOrbs[0].AbilityOrb;
            }

            if (this.abilityOrb != null && character.FindAbility(this.abilityOrb) == null)
            {
                this.abilityOrb = character.AbilityOrbs.Count > 0 ? character.AbilityOrbs[0].AbilityOrb : null;
                this.supportOrb = null;
            }

            if (this.supportOrb != null)
            {
                var equipped = this.abilityOrb == null ? null : character.FindAbility(this.abilityOrb);
                if (equipped == null || !ContainsSupport(equipped, this.supportOrb))
                {
                    this.supportOrb = null;
                }
            }
        }

        private void FillPartyMembers()
        {
            this.heroRow.Clear();
            foreach (ICharacterTemplate listedPartyMember in this.PartyMembers())
            {
                ICharacterTemplate captured = listedPartyMember;
                var partyMember = listedPartyMember;
                bool selected = TemplateIdentity<ICharacterTemplate>.Same(listedPartyMember, this.partyMember);
                var button = new Button { text = "" };
                button.AddToClassList("orb-partyMember-button");
                button.EnableInClassList("selected", selected);
                button.tooltip = partyMember.DisplayName + " — " + partyMember.PresetName;

                var portrait = new VisualElement();
                portrait.AddToClassList("orb-partyMember-portrait");
                portrait.pickingMode = PickingMode.Ignore;
                this.SetPortrait(portrait, listedPartyMember);

                var copy = new VisualElement();
                copy.AddToClassList("orb-partyMember-copy");
                copy.pickingMode = PickingMode.Ignore;
                var name = new Label(partyMember.DisplayName);
                name.AddToClassList("orb-partyMember-name");
                name.pickingMode = PickingMode.Ignore;
                var cls = new Label(partyMember.PresetName);
                cls.AddToClassList("orb-partyMember-class");
                cls.pickingMode = PickingMode.Ignore;
                copy.Add(name);
                copy.Add(cls);
                if (selected)
                {
                    var mark = new Label("Selected");
                    mark.AddToClassList("orb-partyMember-selected");
                    mark.pickingMode = PickingMode.Ignore;
                    copy.Add(mark);
                }

                button.Add(portrait);
                button.Add(copy);
                button.clicked += () =>
                {
                    this.Click();
                    this.partyMember = captured;
                    this.abilityOrb = null;
                    this.supportOrb = null;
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
                this.abilityPool.contentContainer.Add(this.EmptyLabel("Every Ability Orb is equipped. Drag one back here, or use Remove on a link slot."));
                return;
            }

            foreach (IItemTemplate orb in this.loadout.AbilityOrbPool)
            {
                IItemTemplate captured = orb;
                var ability = orb.GrantedAbility;
                var tile = this.CreatePoolTile(orb.Name, ability.Name + "  ·  " + ability.ActionPoints + " AP", this.AbilitySprite(ability), false, true);
                this.BindDrag(tile, new OrbDragPayload(OrbDragKind.Ability, captured, null, true), () => this.AssignAbility(captured));
                this.abilityPool.contentContainer.Add(tile);
            }

            this.abilityPool.contentContainer.Add(this.EmptyLabel("Drag an assigned Ability Orb here to unassign it."));
        }

        private void FillSupportPool()
        {
            this.supportPool.contentContainer.Clear();
            bool hasAbility = this.abilityOrb != null;
            if (this.supportHint != null)
            {
                this.supportHint.text = hasAbility
                    ? "Drag a Support Orb onto a link slot, or click to link it to the selected Ability. Incompatible Support Orbs stay listed with the reason."
                    : "Select an Ability Orb, then drag or click a compatible support.";
            }

            if (this.loadout.SupportOrbPool.Count == 0)
            {
                this.supportPool.contentContainer.Add(this.EmptyLabel("Every Support Orb is linked. Drag one back here, or use Unlink on a link slot."));
                return;
            }

            foreach (IItemTemplate support in this.loadout.SupportOrbPool)
            {
                IItemTemplate captured = support;
                CompatibilityResult preview = hasAbility
                    ? this.loadout.PreviewLink(this.abilityOrb, support)
                    : CompatibilityResult.Incompatible("Select an equipped Ability Orb first.");
                string meta = preview.IsCompatible ? support.Description : preview.Reason;
                var tile = this.CreatePoolTile(support.Name, meta, this.SupportSprite(support), !preview.IsCompatible, preview.IsCompatible);
                this.BindDrag(tile, new OrbDragPayload(OrbDragKind.Support, captured, null, true), () => this.LinkSupport(this.abilityOrb, captured));
                this.supportPool.contentContainer.Add(tile);
            }

            this.supportPool.contentContainer.Add(this.EmptyLabel("Drag a linked support here to unlink it."));
        }

        private void FillLinkGrid()
        {
            this.linkGrid.Clear();
            var partyMember = this.partyMember;
            var character = this.loadout.Character(this.partyMember);
            if (this.boardName != null)
            {
                this.boardName.text = partyMember.DisplayName + "'s build";
            }

            if (this.boardMeta != null)
            {
                this.boardMeta.text = character.AbilityOrbs.Count + " / " + PartyOrbLoadout.MaxAbilityOrbsPerCharacter + " Ability Orbs equipped";
            }

            for (int slot = 0; slot < PartyOrbLoadout.MaxAbilityOrbsPerCharacter; slot++)
            {
                this.linkGrid.Add(this.CreateAbilityColumn(character, slot));
            }
        }

        private VisualElement CreateAbilityColumn(CharacterOrbLoadout character, int slot)
        {
            var column = new VisualElement();
            column.AddToClassList("orb-link-column");
            EquippedAbilityOrb equipped = slot < character.AbilityOrbs.Count ? character.AbilityOrbs[slot] : null;
            bool selected = equipped != null && TemplateIdentity<IItemTemplate>.Same(equipped.AbilityOrb, this.abilityOrb);
            column.EnableInClassList("selected", selected);

            var abilityLink = new Button { text = "" };
            abilityLink.AddToClassList("orb-ability-link");
            abilityLink.EnableInClassList("empty", equipped == null);
            abilityLink.EnableInClassList("selected", selected);
            this.MarkDropTarget(abilityLink, new OrbDropTarget("ability-link", equipped != null ? equipped.AbilityOrb : null, equipped == null));

            var icon = new VisualElement();
            icon.AddToClassList("orb-link-icon");
            icon.pickingMode = PickingMode.Ignore;
            if (equipped == null)
            {
                icon.AddToClassList("empty");
                var empty = new Label("Empty link slot");
                empty.AddToClassList("orb-link-empty-label");
                empty.pickingMode = PickingMode.Ignore;
                abilityLink.Add(icon);
                abilityLink.Add(empty);
                abilityLink.tooltip = "";
                abilityLink.clicked += () =>
                {
                    this.Click();
                    this.SetFeedback("Drag an Ability Orb onto this link slot, or click an Orb in the pool.");
                };
            }
            else
            {
                IItemTemplate captured = equipped.AbilityOrb;
                var orb = captured;
                var ability = orb.GrantedAbility;
                this.SetSprite(icon, this.AbilitySprite(ability));
                var name = new Label(ability.Name);
                name.AddToClassList("orb-link-name");
                name.pickingMode = PickingMode.Ignore;
                abilityLink.Add(icon);
                abilityLink.Add(name);
                abilityLink.tooltip = orb.Description;
                this.BindDrag(abilityLink, new OrbDragPayload(OrbDragKind.Ability, captured, captured, false), () =>
                {
                    this.abilityOrb = captured;
                    this.supportOrb = null;
                    this.SetFeedback("");
                    this.Refresh();
                });
                if (selected)
                {
                    abilityLink.Add(this.CreateRemoveButton("Remove Ability Orb", this.OnRemoveAbility));
                }
            }

            column.Add(abilityLink);

            var stem = new VisualElement();
            stem.AddToClassList("orb-link-stem");
            stem.pickingMode = PickingMode.Ignore;
            column.Add(stem);

            var supportRow = new VisualElement();
            supportRow.AddToClassList("orb-support-row");
            int maxSupports = PartyOrbLoadout.MaxSupportOrbsPerAbility;
            if (equipped != null && equipped.AbilityOrb != null)
            {
                maxSupports = equipped.AbilityOrb.MaxLinkedSupportOrbs;
            }

            for (int i = 0; i < maxSupports; i++)
            {
                supportRow.Add(this.CreateSupportOrb(equipped, i));
            }

            column.Add(supportRow);
            return column;
        }

        private VisualElement CreateSupportOrb(EquippedAbilityOrb equipped, int index)
        {
            var link = new Button { text = "" };
            link.AddToClassList("orb-support-link");
            bool linked = equipped != null && index < equipped.SupportOrbs.Count;
            link.EnableInClassList("linked", linked);
            this.MarkDropTarget(link, new OrbDropTarget("support-link", equipped != null ? equipped.AbilityOrb : null, !linked));

            if (!linked)
            {
                var plus = new Label("+");
                plus.AddToClassList("orb-support-plus");
                plus.pickingMode = PickingMode.Ignore;
                link.Add(plus);
                link.tooltip = "";
                link.clicked += () =>
                {
                    this.Click();
                    if (equipped == null)
                    {
                        this.SetFeedback("Equip an Ability Orb before linking Support Orbs.");
                        return;
                    }

                    this.abilityOrb = equipped.AbilityOrb;
                    this.supportOrb = null;
                    this.SetFeedback("Drag a compatible Support Orb onto this link slot, or click one in the pool.");
                    this.Refresh();
                };
                return link;
            }

            IItemTemplate capturedAbility = equipped.AbilityOrb;
            IItemTemplate capturedSupport = equipped.SupportOrbs[index];
            var support = capturedSupport;
            bool selected = TemplateIdentity<IItemTemplate>.Same(capturedSupport, this.supportOrb) && TemplateIdentity<IItemTemplate>.Same(capturedAbility, this.abilityOrb);
            link.EnableInClassList("selected", selected);
            var icon = new VisualElement();
            icon.AddToClassList("orb-support-link-icon");
            icon.pickingMode = PickingMode.Ignore;
            this.SetSprite(icon, this.SupportSprite(capturedSupport));
            link.Add(icon);
            link.tooltip = support.Name + " — " + support.Description;
            this.BindDrag(link, new OrbDragPayload(OrbDragKind.Support, capturedSupport, capturedAbility, false), () =>
            {
                this.abilityOrb = capturedAbility;
                this.supportOrb = capturedSupport;
                this.SetFeedback("");
                this.Refresh();
            });
            if (selected)
            {
                link.Add(this.CreateRemoveButton("Unlink Support", this.OnUnlinkSupport));
            }

            return link;
        }

        private void FillPreview()
        {
            this.previewStats.Clear();
            this.previewSupports.Clear();
            this.SetSprite(this.previewIcon, null);

            if (this.abilityOrb == null)
            {
                this.previewName.text = "No Ability Orb selected";
                this.previewDesc.text = "Equip an Ability Orb to preview the resulting Ability.";
                this.previewEffects.text = "";
                this.previewInspect.text = "";
                this.ApplyInspectVisibility();
                return;
            }

            var equipped = this.loadout.Character(this.partyMember).FindAbility(this.abilityOrb);
            if (equipped == null)
            {
                this.previewName.text = "No Ability Orb selected";
                this.previewDesc.text = "Equip an Ability Orb to preview the resulting Ability.";
                this.previewEffects.text = "";
                this.previewInspect.text = "";
                this.ApplyInspectVisibility();
                return;
            }

            var modified = this.loadout.Compose(this.partyMember, this.abilityOrb);
            var ability = modified.Runtime;
            this.SetSprite(this.previewIcon, this.AbilitySprite(modified.BaseTemplate));
            this.previewName.text = ability.Name;
            this.previewDesc.text = modified.BaseTemplate.Description;
            this.AddStat("AP", ability.ActionPoints.ToString());
            this.AddStat("Range", ability.Range.ToString());
            this.AddStat("Area", ability.AreaRadius.ToString());
            this.AddStat("Casts", ability.Casts.ToString());
            this.previewEffects.text = this.DescribeEffects(ability);

            if (modified.LinkedSupports.Count == 0)
            {
                var none = new Label("No Support Orbs linked.");
                none.AddToClassList("orb-preview-support-name");
                none.pickingMode = PickingMode.Ignore;
                this.previewSupports.Add(none);
            }
            else
            {
                for (int i = 0; i < modified.LinkedSupports.Count; i++)
                {
                    var row = new VisualElement();
                    row.AddToClassList("orb-preview-support");
                    row.pickingMode = PickingMode.Ignore;
                    var icon = new VisualElement();
                    icon.AddToClassList("orb-preview-support-icon");
                    icon.pickingMode = PickingMode.Ignore;
                    this.SetSprite(icon, this.SupportSprite(modified.LinkedSupports[i]));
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
                this.removeAbility.SetEnabled(this.abilityOrb != null);
            }

            if (this.unlinkSupport != null)
            {
                this.unlinkSupport.SetEnabled(this.supportOrb != null);
            }
        }

        private void AssignAbility(IItemTemplate abilityOrb)
        {
            this.Click();
            var result = this.loadout.TryEquipAbilityOrb(this.partyMember, abilityOrb);
            this.SetFeedback(result.IsCompatible ? "" : result.Reason);
            if (result.IsCompatible)
            {
                this.abilityOrb = abilityOrb;
                this.supportOrb = null;
            }

            this.Refresh();
        }

        private void LinkSupport(IItemTemplate targetAbilityOrb, IItemTemplate supportOrb)
        {
            this.Click();
            if (targetAbilityOrb == null)
            {
                this.SetFeedback("Select an equipped Ability Orb first.");
                return;
            }

            var result = this.loadout.TryLinkSupport(this.partyMember, targetAbilityOrb, supportOrb);
            this.SetFeedback(result.IsCompatible ? "" : result.Reason);
            if (result.IsCompatible)
            {
                this.abilityOrb = targetAbilityOrb;
                this.supportOrb = supportOrb;
            }

            this.Refresh();
        }

        private void OnRemoveAbility()
        {
            this.Click();
            if (this.abilityOrb == null)
            {
                this.SetFeedback("Select an equipped Ability Orb to remove it.");
                return;
            }

            var result = this.loadout.TryUnequipAbilityOrb(this.partyMember, this.abilityOrb);
            this.SetFeedback(result.IsCompatible ? "" : result.Reason);
            if (result.IsCompatible)
            {
                this.abilityOrb = null;
                this.supportOrb = null;
            }

            this.Refresh();
        }

        private void OnUnlinkSupport()
        {
            this.Click();
            if (this.abilityOrb == null || this.supportOrb == null)
            {
                this.SetFeedback("Select a linked Support Orb to unlink it.");
                return;
            }

            var result = this.loadout.TryUnlinkSupport(this.partyMember, this.abilityOrb, this.supportOrb);
            this.SetFeedback(result.IsCompatible ? "" : result.Reason);
            if (result.IsCompatible)
            {
                this.supportOrb = null;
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
                ? this.AbilitySprite(payload.Orb != null ? payload.Orb.GrantedAbility : null)
                : this.SupportSprite(payload.Orb);
            string caption = payload.Orb != null ? payload.Orb.Name : "";
            var hudPayload = new HudIconPayload(kind, payload.FromPool ? "pool" : "link", payload.FromPool, sprite, caption, payload.Orb, null, payload.SourceAbilityOrb, this.partyMember);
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

            if (payload.Kind == HudIconKind.AbilityOrb && payload.Item != null)
            {
                return LoadoutInspector.DescribeAbilityOrb(this.catalog, payload.Item);
            }

            if (payload.Kind == HudIconKind.SupportOrb && payload.Item != null)
            {
                return LoadoutInspector.DescribeSupportOrb(payload.Item);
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
                    this.AssignAbility(payload.Item);
                }
                else
                {
                    this.abilityOrb = payload.Item;
                    this.Refresh();
                }

                return;
            }

            if (payload.Kind == HudIconKind.SupportOrb)
            {
                if (payload.FromPool)
                {
                    this.LinkSupport(this.abilityOrb, payload.Item);
                }
                else
                {
                    this.abilityOrb = payload.SourceItem;
                    this.supportOrb = payload.Item;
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
                        this.AssignAbility(payload.Item);
                    }
                    else
                    {
                        this.abilityOrb = payload.Item;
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
                        this.LinkSupport(this.abilityOrb, payload.Item);
                    }
                    else
                    {
                        this.abilityOrb = payload.SourceItem;
                        this.supportOrb = payload.Item;
                        this.OnUnlinkSupport();
                    }
                }));
            }

            return actions;
        }

        public bool CanDrop(HudIconPayload payload, HudDropTarget target)
        {
            if (!ActionButtonControls.CanDrop(payload, target))
            {
                return false;
            }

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
            return new OrbDragPayload(kind, payload.Item, payload.SourceItem, payload.FromPool);
        }

        private OrbDropTarget ToOrbTarget(HudDropTarget target)
        {
            if (target == null)
            {
                return null;
            }

            return new OrbDropTarget(target.Kind, target.AbilityOrb, target.IsEmpty);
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
                this.SetFeedback("Drop the Orb onto a link slot or back into its pool.");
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

                this.abilityOrb = payload.Orb;
                this.OnRemoveAbility();
                return;
            }

            if (target.Kind != "ability-link")
            {
                this.SetFeedback("Ability Orbs can only be dropped onto Ability Orb slots.");
                return;
            }

            if (!payload.FromPool)
            {
                this.abilityOrb = payload.Orb;
                this.SetFeedback("");
                this.Refresh();
                return;
            }

            if (!target.IsEmpty)
            {
                this.SetFeedback("That Ability Orb slot is already filled.");
                return;
            }

            this.AssignAbility(payload.Orb);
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

                this.abilityOrb = payload.SourceAbilityOrb;
                this.supportOrb = payload.Orb;
                this.OnUnlinkSupport();
                return;
            }

            if (target.Kind != "support-link")
            {
                this.SetFeedback("Support Orbs can only be dropped onto Support Orb links.");
                return;
            }

            if (target.AbilityOrb == null)
            {
                this.SetFeedback("Equip an Ability Orb before linking Support Orbs.");
                return;
            }

            if (!target.IsEmpty)
            {
                this.SetFeedback("That Support Orb link is already filled.");
                return;
            }

            if (!payload.FromPool)
            {
                if (TemplateIdentity<IItemTemplate>.Same(payload.SourceAbilityOrb, target.AbilityOrb))
                {
                    this.SetFeedback("");
                    return;
                }

                var unlink = this.loadout.TryUnlinkSupport(this.partyMember, payload.SourceAbilityOrb, payload.Orb);
                if (!unlink.IsCompatible)
                {
                    this.SetFeedback(unlink.Reason);
                    this.Refresh();
                    return;
                }
            }

            this.LinkSupport(target.AbilityOrb, payload.Orb);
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
                return CompatibilityResult.Incompatible("Drop the Orb onto a link slot or back into its pool.");
            }

            if (payload.Kind == OrbDragKind.Ability)
            {
                if (target.Kind == "ability-pool")
                {
                    return payload.FromPool
                        ? CompatibilityResult.Compatible()
                        : CompatibilityResult.Compatible();
                }

                if (target.Kind != "ability-link")
                {
                    return CompatibilityResult.Incompatible("Ability Orbs can only be dropped onto Ability Orb slots.");
                }

                if (!payload.FromPool)
                {
                    return CompatibilityResult.Compatible();
                }

                return target.IsEmpty
                    ? CompatibilityResult.Compatible()
                    : CompatibilityResult.Incompatible("That Ability Orb slot is already filled.");
            }

            if (target.Kind == "support-pool")
            {
                return CompatibilityResult.Compatible();
            }

            if (target.Kind != "support-link")
            {
                return CompatibilityResult.Incompatible("Support Orbs can only be dropped onto Support Orb links.");
            }

            if (target.AbilityOrb == null)
            {
                return CompatibilityResult.Incompatible("Equip an Ability Orb before linking Support Orbs.");
            }

            if (!target.IsEmpty)
            {
                return CompatibilityResult.Incompatible("That Support Orb link is already filled.");
            }

            return this.loadout.PreviewLink(target.AbilityOrb, payload.Orb);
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
                var orb = payload.Orb;
                var ability = orb != null ? orb.GrantedAbility : null;
                this.SetSprite(icon, this.AbilitySprite(ability));
                title = orb != null ? orb.Name : "";
            }
            else
            {
                var support = payload.Orb;
                this.SetSprite(icon, this.SupportSprite(support));
                title = support != null ? support.Name : "";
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
            ActionButtonKind[] accepted = target.Kind == "support-link" || target.Kind == "support-pool"
                ? ActionButtonKinds.SupportOrbOnly
                : ActionButtonKinds.AbilityOrbOnly;
            this.host?.RegisterDropTarget(element, new HudDropTarget(target.Kind, target.IsEmpty, this.partyMember, target.AbilityOrb, EquipmentSlot.Weapon, false, accepted));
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
            button.AddToClassList("orb-link-remove");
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
                else if (effect.Kind == EffectKind.Condition)
                {
                    string statusName = effect.Condition != null ? effect.Condition.Name : "";

                    sb.Append("Applies ").Append(statusName).Append(" (").Append(effect.Duration + ability.DurationBonus).Append(" turns)");
                }
                else if (effect.Kind == EffectKind.Teleport)
                {
                    sb.Append("Teleport to an empty Cell.");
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

        private Sprite AbilitySprite(IAbilityTemplate ability)
        {
            if (ability is IAbilityPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && ability != null ? this.art.AbilityIcon(ability.Id) : null;
        }

        private Sprite SupportSprite(IItemTemplate support)
        {
            if (support is IItemPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && support != null ? this.art.SupportIcon(support.Id) : null;
        }

        private void SetPortrait(VisualElement element, ICharacterTemplate character)
        {
            if (element == null)
            {
                return;
            }

            Texture2D texture = null;
            if (character is ICharacterPresentation presentation)
            {
                texture = presentation.Portrait;
            }

            if (texture == null && this.art != null && character != null)
            {
                texture = this.art.Portrait(character.Id);
            }

            if (texture != null)
            {
                element.style.backgroundImage = new StyleBackground(texture);
            }
            else
            {
                element.style.backgroundImage = StyleKeyword.None;
            }
        }

        private static bool ContainsSupport(EquippedAbilityOrb equipped, IItemTemplate support)
        {
            if (equipped == null || support == null)
            {
                return false;
            }

            for (int i = 0; i < equipped.SupportOrbs.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(equipped.SupportOrbs[i], support))
                {
                    return true;
                }
            }

            return false;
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

        private IReadOnlyList<ICharacterTemplate> PartyMembers()
        {
            if (this.catalog == null)
            {
                return System.Array.Empty<ICharacterTemplate>();
            }

            return PartyModel.CreateStartingParty(this.catalog).PartyMembers;
        }
    }
}
