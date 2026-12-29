using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.ActionSlots;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Presentation.ActionSlots;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.UIElements;
using Tactics.Runtime.Domain.Party;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Combined party sheet: identity, equipment, orbs, abilities, and inventory.
    /// </summary>
    public sealed class PartyLoadoutView : IHudIconSurface
    {
        private const int MinimumAbilityRowSlots = 5;
        private readonly VisualElement root;
        private readonly HudArtCatalog art;
        private readonly HudInteractionHost host;
        private readonly System.Action uiClicked;
        private readonly VisualElement heroRow;
        private readonly Label loadoutLocked;
        private readonly VisualElement prepareSeats;
        private readonly VisualElement portrait;
        private readonly Label heroName;
        private readonly Label heroClass;
        private readonly VisualElement heroRoles;
        private readonly VisualElement resourceBars;
        private readonly VisualElement statRow;
        private readonly VisualElement equipmentSlots;
        private readonly VisualElement abilityOrbSlots;
        private readonly VisualElement passiveSlots;
        private readonly VisualElement abilitySlots;
        private readonly ScrollView inventoryList;
        private readonly VisualElement inventoryColumn;
        private readonly ScrollView stashList;
        private readonly VisualElement stashColumn;
        private readonly TextField inventorySearch;
        private readonly TextField stashSearch;
        private readonly BrowseSortDropdownField inventorySortDropdown;
        private readonly BrowseSortDropdownField stashSortDropdown;
        private readonly VisualElement inventoryKindChips;
        private readonly VisualElement stashKindChips;
        private readonly Label feedback;

        private GameCatalog catalog;
        private PartyModel loadout;
        private GameSession game;
        private bool showsTownPrepareSeats;
        private ICharacterTemplate partyMember;
        private IItemTemplate selectedAbilityOrb;
        private bool combatEncounterActive;
        private CombatEncounterSnapshot combatEncounterSnapshot;
        private bool loadoutLockedBySituation;
        private bool inventoryLockedForOutsetReview;
        private bool syncingSortDropdowns;
        private ContainerSortKey inventorySortKey = ContainerSortKey.Kind;
        private ContainerSortDirection inventorySortDirection = ContainerSortDirection.Ascending;
        private ContainerSortKey stashSortKey = ContainerSortKey.Kind;
        private ContainerSortDirection stashSortDirection = ContainerSortDirection.Ascending;
        private readonly Container abilityLibraryContainer = new Container("Ability Library");
        private string stashQuery = "";
        private string inventoryQuery = "";
        private ItemKindChip stashKindChip = ItemKindChip.All;
        private ItemKindChip inventoryKindChip = ItemKindChip.All;
        private TextField focusedSearch;
        private bool suppressSearchCallback;

        public System.Action PartyMemberChanged;
        public System.Action LoadoutChanged;
        public System.Action<HudIconPayload> CombatActionBarUsed;

        public ICharacterTemplate SelectedPartyMember => this.partyMember;

        public ContainerSortKey InventorySortKey => this.inventorySortKey;

        public ContainerSortDirection InventorySortDirection => this.inventorySortDirection;

        public ContainerSortKey StashSortKey => this.stashSortKey;

        public ContainerSortDirection StashSortDirection => this.stashSortDirection;

        public ItemKindChip StashKindChip => this.stashKindChip;

        public ItemKindChip InventoryKindChip => this.inventoryKindChip;

        public void SelectPartyMember(ICharacterTemplate partyMember)
        {
            if (partyMember == null)
            {
                return;
            }

            this.partyMember = partyMember;
            this.selectedAbilityOrb = null;
            this.Refresh();
            this.PartyMemberChanged?.Invoke();
        }

        public void LockContainer(string containerName)
        {
            this.SetContainerLocked(containerName, true);
            this.Refresh();
        }

        public void UnlockContainer(string containerName)
        {
            this.SetContainerLocked(containerName, false);
            this.Refresh();
        }

        /// <summary>
        /// Locks Loadout Containers while a Combat Encounter is underway.
        /// Inventory and the Ability Library stay unlocked.
        /// </summary>
        public void SetCombatEncounterActive(bool active)
        {
            this.combatEncounterActive = active;
            this.ApplyLoadoutLock();
            if (this.catalog != null && this.loadout != null && this.root != null)
            {
                this.Refresh();
            }
        }

        /// <summary>
        /// Feeds the current Combat Encounter snapshot so Party overlay Health and Mana match the fight.
        /// </summary>
        public void SetCombatEncounterSnapshot(CombatEncounterSnapshot snapshot)
        {
            this.combatEncounterSnapshot = snapshot;
        }

        public PartyLoadoutView(VisualElement buildRoot, HudArtCatalog artCatalog, HudInteractionHost interactionHost, System.Action onUiClicked)
        {
            this.root = buildRoot;
            this.art = artCatalog;
            this.host = interactionHost;
            this.uiClicked = onUiClicked;
            this.heroRow = this.root.Q("build-partyMember-row");
            this.loadoutLocked = this.root.Q<Label>("build-loadout-locked");
            this.prepareSeats = this.root.Q("prepare-seats");
            this.portrait = this.root.Q("build-portrait");
            this.heroName = this.root.Q<Label>("build-partyMember-name");
            this.heroClass = this.root.Q<Label>("build-partyMember-class");
            this.heroRoles = this.root.Q("build-partyMember-roles");
            this.resourceBars = this.root.Q("build-resource-bars");
            this.statRow = this.root.Q("build-stat-row");
            this.equipmentSlots = this.root.Q("build-equipment-slots");
            this.abilityOrbSlots = this.root.Q("build-ability-orb-slots");
            this.passiveSlots = this.root.Q("build-passive-slots");
            this.abilitySlots = this.root.Q("build-ability-slots");
            this.inventoryList = this.root.Q<ScrollView>("build-inventory");
            this.inventoryColumn = this.root.Q("build-inventory-column");
            this.stashList = this.root.Q<ScrollView>("build-stash");
            this.stashColumn = this.root.Q("build-stash-column");
            this.inventorySearch = this.EnsureSearchField(this.inventoryColumn, "build-inventory-search");
            this.stashSearch = this.EnsureSearchField(this.stashColumn, "build-stash-search");
            this.BindSearchField(this.stashSearch, true);
            this.BindSearchField(this.inventorySearch, false);
            this.inventorySortDropdown = this.root.Q<BrowseSortDropdownField>("build-inventory-sort");
            this.stashSortDropdown = this.root.Q<BrowseSortDropdownField>("build-stash-sort");
            this.inventoryKindChips = this.EnsureKindChipRow(
                this.inventoryColumn,
                "build-inventory-kind-chips",
                "build-inventory-sort");
            this.stashKindChips = this.EnsureKindChipRow(
                this.stashColumn,
                "build-stash-kind-chips",
                "build-stash-sort");
            this.BindKindChips(this.stashKindChips, true);
            this.BindKindChips(this.inventoryKindChips, false);
            this.feedback = this.root.Q<Label>("build-feedback");
            this.inventoryList?.RegisterCallback<GeometryChangedEvent>(_ => this.PadInventorySlots());
            this.stashList?.RegisterCallback<GeometryChangedEvent>(_ => this.PadInventorySlots());
            this.BindSortDropdowns();
            this.SyncKindChipButtons();
        }

        public bool HasFocusedSearch => this.focusedSearch != null;

        public void ResetBrowseSearch()
        {
            this.stashQuery = "";
            this.inventoryQuery = "";
            this.SetSearchFieldValue(this.stashSearch, "");
            this.SetSearchFieldValue(this.inventorySearch, "");
            this.UnfocusSearchBoxes();
            if (this.catalog != null && this.loadout != null)
            {
                this.Refresh();
            }
        }

        public void UnfocusSearchBoxes()
        {
            this.focusedSearch = null;
            this.stashSearch?.Blur();
            this.inventorySearch?.Blur();
        }

        public void FocusStashSearch()
        {
            this.focusedSearch = this.stashSearch;
            this.stashSearch?.Focus();
        }

        public void FocusInventorySearch()
        {
            this.focusedSearch = this.inventorySearch;
            this.inventorySearch?.Focus();
        }

        public bool HandleSearchEscape()
        {
            if (this.focusedSearch == null)
            {
                return false;
            }

            if (!ItemDisplayedSearch.IsEmptyQuery(this.focusedSearch.value))
            {
                this.SetSearchFieldValue(this.focusedSearch, "");
                if (this.focusedSearch == this.stashSearch)
                {
                    this.stashQuery = "";
                }
                else
                {
                    this.inventoryQuery = "";
                }

                this.Refresh();
                return true;
            }

            this.UnfocusSearchBoxes();
            return true;
        }

        public void Show(GameCatalog gameCatalog, PartyModel partyLoadout)
        {
            this.Show(gameCatalog, partyLoadout, null);
        }

        public void Show(GameCatalog gameCatalog, PartyModel partyLoadout, GameSession gameSession)
        {
            this.catalog = gameCatalog;
            this.loadout = partyLoadout;
            this.game = gameSession;
            this.showsTownPrepareSeats = this.CanReachStash;
            this.EnsureSelectedPartyMember();
            this.SetFeedback("");
            this.Refresh();
        }

        public void Refresh()
        {
            if (this.catalog == null || this.loadout == null || this.root == null)
            {
                return;
            }

            this.SyncSearchQueriesFromFields();
            this.SyncKindChipButtons();
            this.ApplyLoadoutLock();
            this.RefreshLoadoutLockedLabel();
            bool preserveDrag = this.host != null && this.host.HasActiveDrag;
            if (preserveDrag)
            {
                this.host.BeginDragRebuild();
                this.host.BeginSurfacePreservingDrag(this);
            }
            else
            {
                this.host?.BeginSurface(this);
            }

            this.EnsureSelectedPartyMember();
            this.SyncSortDropdowns();
            this.RebuildPartyMembers();
            if (this.partyMember == null)
            {
                this.RebuildStash();
                this.RebuildInventory();
                this.RegisterDropTargets();
                if (preserveDrag)
                {
                    this.host.RestoreActiveDragHighlights();
                    this.host.EndDragRebuild();
                }

                this.LoadoutChanged?.Invoke();
                return;
            }

            var build = this.loadout.Evaluate(this.partyMember);
            if (this.heroName != null)
            {
                this.heroName.text = build.DisplayName;
            }

            if (this.heroClass != null)
            {
                this.heroClass.text = build.PresetName;
            }

            this.RebuildRoles(build.Roles);
            this.ApplyPortrait(this.portrait, this.partyMember);
            this.RebuildStats(build);
            this.RebuildEquipment();
            this.RebuildAbilityOrbs();
            this.RebuildPassives();
            this.RebuildAbilities(build);
            this.RebuildStash();
            this.RebuildInventory();
            this.RegisterDropTargets();
            if (preserveDrag)
            {
                this.host.RestoreActiveDragHighlights();
                this.host.EndDragRebuild();
            }

            this.LoadoutChanged?.Invoke();
        }

        public void ChooseInventorySort(ContainerSortKey key, ContainerSortDirection direction)
        {
            this.inventorySortKey = key;
            this.inventorySortDirection = direction;
            if (this.loadout != null)
            {
                this.loadout.Inventory.Sort(key, direction);
            }

            this.Refresh();
        }

        public void ChooseStashSort(ContainerSortKey key, ContainerSortDirection direction)
        {
            this.stashSortKey = key;
            this.stashSortDirection = direction;
            if (this.CanReachStash && this.game != null)
            {
                this.game.Town.Stash.Sort(key, direction);
            }

            this.Refresh();
        }

        public void ResetBrowseSort()
        {
            this.inventorySortKey = ContainerSortKey.Kind;
            this.inventorySortDirection = ContainerSortDirection.Ascending;
            this.stashSortKey = ContainerSortKey.Kind;
            this.stashSortDirection = ContainerSortDirection.Ascending;
            this.SyncSortDropdowns();
        }

        public void ClickStashKindChip(ItemKindChip chip)
        {
            this.stashKindChip = NextKindChip(this.stashKindChip, chip);
            this.SyncKindChipButtons();
            this.Refresh();
        }

        public void ClickInventoryKindChip(ItemKindChip chip)
        {
            this.inventoryKindChip = NextKindChip(this.inventoryKindChip, chip);
            this.SyncKindChipButtons();
            this.Refresh();
        }

        public void ResetBrowseKindChips()
        {
            this.stashKindChip = ItemKindChip.All;
            this.inventoryKindChip = ItemKindChip.All;
            this.SyncKindChipButtons();
            if (this.catalog != null && this.loadout != null)
            {
                this.Refresh();
            }
        }

        public string TooltipFor(HudIconPayload payload)
        {
            if (payload == null || this.catalog == null || this.loadout == null)
            {
                return "";
            }

            if (payload.Kind == HudIconKind.Equipment || payload.Kind == HudIconKind.Consumable)
            {
                IItemTemplate item = payload.Item;
                if (item == null)
                {
                    return payload.Caption;
                }

                IItemTemplate equipped = null;
                if (item.Kind == ItemKind.Equipment && payload.FromPool)
                {
                    equipped = this.loadout.EquippedItem(this.partyMember, item.SlotKind);
                }

                return LoadoutInspector.DescribeItem(item, equipped);
            }

            if (payload.Kind == HudIconKind.Passive && payload.Item != null)
            {
                return LoadoutInspector.DescribePassiveOrb(payload.Item);
            }

            if (payload.Kind == HudIconKind.AbilityOrb && payload.Item != null)
            {
                return LoadoutInspector.DescribeAbilityOrb(this.catalog, payload.Item);
            }

            if (payload.Kind == HudIconKind.SupportOrb && payload.Item != null)
            {
                return LoadoutInspector.DescribeSupportOrb(payload.Item);
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                var build = this.loadout.Evaluate(this.partyMember);
                foreach (var modified in build.Abilities)
                {
                    if (TemplateIdentity<IAbilityTemplate>.Same(modified.Runtime.Template, payload.Ability))
                    {
                        return LoadoutInspector.DescribeAbility(modified);
                    }
                }

                if (payload.Ability != null)
                {
                    return LoadoutInspector.DescribeAbility(payload.Ability);
                }
            }

            return payload.Caption ?? "";
        }

        public void PerformDefault(HudIconPayload payload)
        {
            this.uiClicked?.Invoke();
            if (payload == null)
            {
                return;
            }

            if (this.combatEncounterActive && payload.Location == "action-bar" && this.CombatActionBarUsed != null)
            {
                this.CombatActionBarUsed(payload);
                return;
            }

            if (!ActionButtonControls.CanAutoPlace(payload) && payload.Kind != HudIconKind.Ability && payload.Kind != HudIconKind.Consumable)
            {
                this.SetFeedback("That Action Slot is locked.");
                return;
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                this.SetFeedback(payload.Caption ?? "Ability", true);
                return;
            }

            if (payload.Location == "action-bar")
            {
                this.SetFeedback(payload.Caption ?? "Action Bar shortcut", true);
                return;
            }

            if (this.LoadoutMoveIsLocked(payload))
            {
                this.SetFeedback("That Action Slot is locked.");
                this.Refresh();
                return;
            }

            if (this.IsStashPayload(payload))
            {
                this.PerformStashDefault(payload);
                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.Consumable)
            {
                this.PerformConsumableDefault(payload);
                this.Refresh();
                return;
            }

            this.SetFeedback(this.PerformInventoryOrLoadoutDefault(payload));
            this.Refresh();
        }

        public IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload)
        {
            var actions = new List<HudMenuAction>();
            if (payload == null)
            {
                return actions;
            }

            if (payload.Location == "action-bar")
            {
                actions.Add(new HudMenuAction("Inspect", () => this.PerformDefault(payload)));
                actions.Add(new HudMenuAction("Clear", () => this.ClearActionBarShortcut(payload)));
                return actions;
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                actions.Add(new HudMenuAction("Inspect", () => this.PerformDefault(payload)));
                return actions;
            }

            if (this.IsStashPayload(payload))
            {
                if (this.CanReachStash)
                {
                    actions.Add(new HudMenuAction("Take", () => this.TakeStashItemToInventory(payload)));
                    this.AddLoadoutMoveMenuAction(actions, payload);
                }

                return actions;
            }

            if (payload.Kind == HudIconKind.Consumable)
            {
                if (this.CanReachStash)
                {
                    actions.Add(new HudMenuAction("Return to Stash", () => this.ReturnPayloadToStash(payload)));
                }
                else
                {
                    actions.Add(new HudMenuAction("Use", () => this.PerformDefault(payload)));
                    if (!this.InventoryIsLocked())
                    {
                        actions.Add(new HudMenuAction("Drop", () => this.DropPayload(payload)));
                    }
                }

                return actions;
            }

            if (payload.Kind == HudIconKind.Equipment || payload.Kind == HudIconKind.Passive || payload.Kind == HudIconKind.AbilityOrb || payload.Kind == HudIconKind.SupportOrb)
            {
                if (this.LoadoutMoveIsLocked(payload))
                {
                    return actions;
                }

                this.AddLoadoutMoveMenuAction(actions, payload);
                if (this.CanReachStash)
                {
                    actions.Add(new HudMenuAction("Return to Stash", () => this.ReturnPayloadToStash(payload)));
                }
                else if (payload.Kind != HudIconKind.AbilityOrb && payload.Kind != HudIconKind.SupportOrb)
                {
                    actions.Add(new HudMenuAction("Drop", () => this.DropPayload(payload)));
                }
            }

            return actions;
        }

        public bool CanDrop(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || target == null)
            {
                return false;
            }

            if (!ActionButtonControls.CanDrop(payload, target))
            {
                return false;
            }

            if (this.LoadoutDropIsLocked(payload, target))
            {
                return false;
            }

            if (this.InventoryDropIsLocked(payload, target))
            {
                return false;
            }

            if (payload.Location == "action-bar")
            {
                return target.Kind == "action-bar";
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                return target.Kind == "action-bar";
            }

            if (target.Kind == "inventory" || target.Kind == "stash")
            {
                return this.CanDropOntoContainer(payload, target);
            }

            if (this.IsStashPayload(payload))
            {
                return this.CanDropTakenStashItem(payload, target);
            }

            if (payload.Kind == HudIconKind.Consumable)
            {
                return this.CanDropConsumable(payload, target);
            }

            if (payload.Kind == HudIconKind.Equipment)
            {
                return this.CanDropEquipment(payload, target);
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                return this.CanDropPassive(payload, target);
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                return this.CanDropAbilityOrb(payload, target);
            }

            if (payload.Kind == HudIconKind.SupportOrb)
            {
                return this.CanDropSupportOrb(payload, target);
            }

            return false;
        }

        public void ApplyDrop(HudIconPayload payload, HudDropTarget target)
        {
            this.uiClicked?.Invoke();
            if (payload == null)
            {
                return;
            }

            if (target == null || !this.CanDrop(payload, target))
            {
                this.SetFeedback(payload.IsLocked || (target != null && target.IsLocked)
                    ? "That Action Slot is locked."
                    : "That Action Button cannot be dropped there.");
                return;
            }

            if (payload.Location == "action-bar" && target.Kind == "action-bar")
            {
                ICharacterTemplate partyMember = target.PartyMember ?? payload.PartyMember ?? this.partyMember;
                this.SetFeedback(
                    this.loadout.TryMoveActionBarShortcut(partyMember, payload.SlotIndex, target.SlotIndex),
                    payload.Caption + " moved on the Action Bar.");
                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                ICharacterTemplate partyMember = target.PartyMember ?? payload.PartyMember ?? this.partyMember;
                this.SetFeedback(
                    this.loadout.TryPlaceActionBarAbility(partyMember, payload.Ability, target.SlotIndex),
                    payload.Caption + " is on the action bar.");
                this.Refresh();
                return;
            }

            if (target.Kind == "inventory" || target.Kind == "stash")
            {
                this.ApplyDropOntoContainer(payload, target);
                return;
            }

            if (this.IsStashPayload(payload))
            {
                this.ApplyStashDrop(payload, target);
                return;
            }

            if (payload.Kind == HudIconKind.Consumable)
            {
                if (target.Kind == "action-bar")
                {
                    ICharacterTemplate partyMember = target.PartyMember ?? payload.PartyMember ?? this.partyMember;
                    this.SetFeedback(
                        this.loadout.TryPlaceActionBarItem(partyMember, payload.Item, target.SlotIndex),
                        payload.Caption + " is on the action bar.");
                    this.Refresh();
                    return;
                }

                this.SetFeedback("Health Potion stays in the inventory.", true);
                return;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            ICharacterTemplate sourcePartyMember = payload.PartyMember ?? this.partyMember;
            if (payload.Kind == HudIconKind.Equipment)
            {
                if (!payload.FromPool
                    && target.Kind == "equipment"
                    && !TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
                {
                    EquipmentSlot slot = target.Slot;
                    CompatibilityResult movedEquipment = target.IsEmpty
                        ? this.loadout.TryMoveEquipmentToCharacterActionSlot(sourcePartyMember, destinationPartyMember, slot)
                        : this.loadout.TrySwapOccupiedEquipment(destinationPartyMember, slot, payload.Item, sourcePartyMember);
                    this.SetFeedback(movedEquipment);
                    this.Refresh();
                    return;
                }

                if (!payload.FromPool)
                {
                    var unequip = this.loadout.TryUnequip(sourcePartyMember, this.SlotFromLocation(payload.Location));
                    if (!unequip.IsCompatible)
                    {
                        this.SetFeedback(unequip);
                        this.Refresh();
                        return;
                    }
                }

                this.SetFeedback(this.loadout.TryEquip(
                    destinationPartyMember,
                    payload.Item,
                    this.IsInventoryPayload(payload) ? payload.SlotIndex : -1));
                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                if (target.Kind == "passive" && !target.IsEmpty)
                {
                    this.ApplyOccupiedPassiveDrop(payload, target);
                    return;
                }

                if (!payload.FromPool
                    && target.Kind == "passive"
                    && target.IsEmpty)
                {
                    CompatibilityResult movedPassive = TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                        ? this.loadout.TryMovePassiveOrbToActionSlot(sourcePartyMember, payload.Item, target.SlotIndex)
                        : this.loadout.TryMovePassiveOrbToCharacterActionSlot(
                            sourcePartyMember,
                            destinationPartyMember,
                            payload.Item,
                            target.SlotIndex);
                    this.SetFeedback(movedPassive);
                    this.Refresh();
                    return;
                }

                if (!payload.FromPool)
                {
                    var unassign = this.loadout.TryUnequipPassiveOrb(sourcePartyMember, payload.Item);
                    if (!unassign.IsCompatible)
                    {
                        this.SetFeedback(unassign);
                        this.Refresh();
                        return;
                    }
                }

                int inventorySlotIndex = this.IsInventoryPayload(payload) ? payload.SlotIndex : -1;
                CompatibilityResult equippedPassive = target.Kind == "passive" && target.SlotIndex >= 0
                    ? this.loadout.TryEquipPassiveOrbAt(destinationPartyMember, payload.Item, target.SlotIndex, inventorySlotIndex)
                    : this.loadout.TryEquipPassiveOrb(destinationPartyMember, payload.Item);
                this.SetFeedback(equippedPassive);
                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                if (target.Kind == "ability-orb" && !target.IsEmpty)
                {
                    this.ApplyOccupiedAbilityOrbDrop(payload, target);
                    return;
                }

                if (!payload.FromPool
                    && target.Kind == "ability-orb"
                    && target.IsEmpty)
                {
                    CompatibilityResult moved = TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                        ? this.loadout.TryMoveAbilityOrbToActionSlot(
                            sourcePartyMember,
                            payload.Item,
                            target.SlotIndex)
                        : this.loadout.TryMoveAbilityOrbToCharacterActionSlot(
                            sourcePartyMember,
                            destinationPartyMember,
                            payload.Item,
                            target.SlotIndex);
                    this.SetFeedback(moved);
                    if (moved.IsCompatible)
                    {
                        this.selectedAbilityOrb = payload.Item;
                    }

                    this.Refresh();
                    return;
                }

                if (!payload.FromPool)
                {
                    var unassign = this.loadout.TryUnequipAbilityOrb(sourcePartyMember, payload.Item);
                    if (!unassign.IsCompatible)
                    {
                        this.SetFeedback(unassign);
                        this.Refresh();
                        return;
                    }
                }

                int abilityInventorySlotIndex = this.IsInventoryPayload(payload) ? payload.SlotIndex : -1;
                CompatibilityResult equippedAbility = target.Kind == "ability-orb" && target.SlotIndex >= 0
                    ? this.loadout.TryEquipAbilityOrbAt(destinationPartyMember, payload.Item, target.SlotIndex, abilityInventorySlotIndex)
                    : this.loadout.TryEquipAbilityOrb(destinationPartyMember, payload.Item);
                this.SetFeedback(equippedAbility);
                this.selectedAbilityOrb = payload.Item;
                this.Refresh();
                return;
            }

            if (target.Kind == "support-orb" && !target.IsEmpty)
            {
                this.ApplyOccupiedSupportDrop(payload, target);
                return;
            }

            if (!payload.FromPool
                && target.Kind == "support-orb"
                && target.IsEmpty)
            {
                CompatibilityResult movedSupport = TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                    && TemplateIdentity<IItemTemplate>.Same(payload.SourceItem, target.AbilityOrb)
                    ? this.loadout.TryMoveSupportOrbToActionSlot(
                        destinationPartyMember,
                        target.AbilityOrb,
                        payload.Item,
                        target.SlotIndex)
                    : this.loadout.TryMoveSupportOrbToCharacterActionSlot(
                        sourcePartyMember,
                        payload.SourceItem,
                        destinationPartyMember,
                        target.AbilityOrb,
                        payload.Item,
                        target.SlotIndex);
                this.SetFeedback(movedSupport);
                this.selectedAbilityOrb = target.AbilityOrb;
                this.Refresh();
                return;
            }

            if (!payload.FromPool)
            {
                var unlink = this.loadout.TryUnlinkSupport(sourcePartyMember, payload.SourceItem, payload.Item);
                if (!unlink.IsCompatible)
                {
                    this.SetFeedback(unlink);
                    this.Refresh();
                    return;
                }
            }

            int supportInventorySlotIndex = this.IsInventoryPayload(payload) ? payload.SlotIndex : -1;
            CompatibilityResult linked = target.SlotIndex >= 0
                ? this.loadout.TryLinkSupportAt(destinationPartyMember, target.AbilityOrb, payload.Item, target.SlotIndex, supportInventorySlotIndex)
                : this.loadout.TryLinkSupport(destinationPartyMember, target.AbilityOrb, payload.Item);
            this.SetFeedback(linked);
            this.selectedAbilityOrb = target.AbilityOrb;
            this.Refresh();
        }

        public Sprite GhostSprite(HudIconPayload payload)
        {
            return payload != null ? payload.Sprite : null;
        }

        public string GhostLabel(HudIconPayload payload)
        {
            return payload != null ? payload.Caption : "";
        }

        private void ReturnToInventory(HudIconPayload payload)
        {
            this.SetFeedback(this.UnequipPayload(payload));
            this.Refresh();
        }

        private bool CanDropTakenStashItem(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || payload.Item == null || target == null)
            {
                return false;
            }

            if (target.Kind == "inventory")
            {
                return true;
            }

            HudIconKind kind = this.KindForItem(payload.Item);
            if (kind == HudIconKind.AbilityOrb && target.Kind == "ability-orb" && !target.IsEmpty)
            {
                return this.CanSwapStashAbilityOrbOntoOccupiedSlot(payload, target);
            }

            if (kind == HudIconKind.Passive && target.Kind == "passive" && !target.IsEmpty)
            {
                return this.CanSwapStashPassiveOntoOccupiedSlot(payload, target);
            }

            if (kind == HudIconKind.SupportOrb && target.Kind == "support-orb" && !target.IsEmpty)
            {
                return this.CanSwapStashSupportOntoOccupiedSlot(payload, target);
            }

            var takenPayload = new HudIconPayload(
                kind,
                "inventory",
                true,
                payload.Sprite,
                payload.Caption,
                payload.Item);
            return this.CanDrop(takenPayload, target);
        }

        private bool CanSwapStashAbilityOrbOntoOccupiedSlot(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || payload.Item == null || target == null || target.AbilityOrb == null || this.loadout == null)
            {
                return false;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            return this.loadout.CanSwapOccupiedAbilityOrb(
                destinationPartyMember,
                target.AbilityOrb,
                payload.Item,
                null,
                true,
                false).IsCompatible;
        }

        private bool CanSwapStashPassiveOntoOccupiedSlot(HudIconPayload payload, HudDropTarget target)
        {
            IItemTemplate occupant = this.PassiveOrbOccupant(target);
            if (payload == null || payload.Item == null || occupant == null || this.loadout == null)
            {
                return false;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            return this.loadout.CanSwapOccupiedPassiveOrb(
                destinationPartyMember,
                occupant,
                payload.Item,
                null,
                true,
                false).IsCompatible;
        }

        private bool CanSwapStashSupportOntoOccupiedSlot(HudIconPayload payload, HudDropTarget target)
        {
            IItemTemplate occupant = this.SupportOrbOccupant(target);
            if (payload == null || payload.Item == null || occupant == null || target.AbilityOrb == null || this.loadout == null)
            {
                return false;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            return this.loadout.CanSwapOccupiedSupportOrb(
                destinationPartyMember,
                target.AbilityOrb,
                occupant,
                payload.Item,
                null,
                null,
                true,
                false).IsCompatible;
        }

        private bool CanDropConsumable(HudIconPayload payload, HudDropTarget target)
        {
            if (target.Kind == "inventory")
            {
                return true;
            }

            if (target.Kind != "action-bar" || payload.Item == null || this.loadout == null)
            {
                return false;
            }

            return payload.Item.IsConsumable && this.loadout.AvailableCount(payload.Item) > 0;
        }

        private bool CanDropEquipment(HudIconPayload payload, HudDropTarget target)
        {
            if (payload.Item == null || payload.Item.Kind != ItemKind.Equipment)
            {
                return false;
            }

            if (target.Kind == "inventory")
            {
                return true;
            }

            if (target.Kind == "equipment")
            {
                if (payload.Item.SlotKind != target.Slot)
                {
                    return false;
                }

                if (!payload.FromPool && !target.IsEmpty)
                {
                    ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
                    ICharacterTemplate sourcePartyMember = payload.PartyMember ?? this.partyMember;
                    if (!TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
                    {
                        return this.loadout.CanSwapOccupiedEquipment(
                            destinationPartyMember,
                            target.Slot,
                            payload.Item,
                            sourcePartyMember).IsCompatible;
                    }
                }

                return true;
            }

            return target.Kind == "party";
        }

        private bool CanDropPassive(HudIconPayload payload, HudDropTarget target)
        {
            if (payload.Item == null || payload.Item.Kind != ItemKind.PassiveOrb || this.loadout == null)
            {
                return false;
            }

            if (target.Kind == "inventory")
            {
                return true;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            if (target.Kind == "party")
            {
                return this.HasEmptyPassiveOrbSlot(destinationPartyMember)
                    || this.IsPassiveEquippedOn(destinationPartyMember, payload.Item);
            }

            if (target.Kind != "passive")
            {
                return false;
            }

            if (!target.IsEmpty)
            {
                return this.CanSwapOntoOccupiedPassiveSlot(payload, target);
            }

            if (!payload.FromPool)
            {
                ICharacterTemplate sourcePartyMember = payload.PartyMember ?? this.partyMember;
                if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
                {
                    return true;
                }

                if (target.SlotIndex >= 0)
                {
                    CharacterLoadout destination = this.loadout.EnsureCharacter(destinationPartyMember);
                    return destination.PassiveOrbAt(target.SlotIndex) == null;
                }
            }

            return this.HasEmptyPassiveOrbSlot(destinationPartyMember);
        }

        private bool CanDropAbilityOrb(HudIconPayload payload, HudDropTarget target)
        {
            if (payload.Item == null || payload.Item.Kind != ItemKind.AbilityOrb || this.loadout == null)
            {
                return false;
            }

            if (target.Kind == "inventory")
            {
                return true;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            if (target.Kind == "party")
            {
                if (!payload.FromPool
                    && TemplateIdentity<ICharacterTemplate>.Same(payload.PartyMember ?? this.partyMember, destinationPartyMember)
                    && this.loadout.CharacterOrbs(destinationPartyMember)?.FindAbility(payload.Item) != null)
                {
                    return true;
                }

                return this.CanPlaceAbilityOrbOnCharacter(payload, destinationPartyMember);
            }

            if (target.Kind != "ability-orb")
            {
                return false;
            }

            if (!target.IsEmpty)
            {
                return this.CanSwapOntoOccupiedAbilityOrbSlot(payload, target);
            }

            if (!payload.FromPool)
            {
                ICharacterTemplate sourcePartyMember = payload.PartyMember ?? this.partyMember;
                if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember))
                {
                    return true;
                }

                CharacterLoadout destinationLoadout = this.loadout.CharacterOrbs(destinationPartyMember);
                if (destinationLoadout == null || destinationLoadout.FindAbility(payload.Item) != null)
                {
                    return false;
                }

                if (target.SlotIndex >= 0)
                {
                    return destinationLoadout.AbilityOrbAt(target.SlotIndex) == null;
                }
            }

            return this.CanPlaceAbilityOrbOnCharacter(payload, destinationPartyMember);
        }

        private bool CanDropSupportOrb(HudIconPayload payload, HudDropTarget target)
        {
            if (payload.Item == null || payload.Item.Kind != ItemKind.SupportOrb || this.loadout == null)
            {
                return false;
            }

            if (target.Kind == "inventory")
            {
                return true;
            }

            if (target.Kind != "support-orb" || target.AbilityOrb == null)
            {
                return false;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            CharacterLoadout destinationLoadout = this.loadout.CharacterOrbs(destinationPartyMember);
            EquippedAbilityOrb equipped = destinationLoadout != null
                ? destinationLoadout.FindAbility(target.AbilityOrb)
                : null;
            if (equipped == null)
            {
                return false;
            }

            int slotLimit = System.Math.Min(PartyOrbLoadout.MaxSupportOrbsPerAbility, target.AbilityOrb.MaxLinkedSupportOrbs);
            if (target.SlotIndex >= slotLimit)
            {
                return false;
            }

            if (!payload.FromPool)
            {
                ICharacterTemplate sourcePartyMember = payload.PartyMember ?? this.partyMember;
                if (TemplateIdentity<ICharacterTemplate>.Same(sourcePartyMember, destinationPartyMember)
                    && TemplateIdentity<IItemTemplate>.Same(payload.SourceItem, target.AbilityOrb))
                {
                    if (target.SlotIndex < 0)
                    {
                        return true;
                    }

                    IItemTemplate occupant = equipped.SupportOrbAt(target.SlotIndex);
                    if (occupant == null)
                    {
                        return true;
                    }

                    if (TemplateIdentity<IItemTemplate>.Same(occupant, payload.Item))
                    {
                        return false;
                    }

                    return this.CanSwapOntoOccupiedSupportSlot(payload, target);
                }
            }

            if (!target.IsEmpty)
            {
                return this.CanSwapOntoOccupiedSupportSlot(payload, target);
            }

            if (equipped.OccupiedSupportOrbCount >= slotLimit)
            {
                return false;
            }

            if (payload.Item.SupportUniquePerAbility && this.AbilityAlreadyHasSupport(equipped, payload.Item))
            {
                return false;
            }

            return this.loadout.PreviewLink(destinationPartyMember, target.AbilityOrb, payload.Item).IsCompatible;
        }

        private bool CanPlaceAbilityOrbOnCharacter(HudIconPayload payload, ICharacterTemplate destinationPartyMember)
        {
            CharacterLoadout destinationLoadout = this.loadout.CharacterOrbs(destinationPartyMember);
            if (destinationLoadout == null)
            {
                return false;
            }

            if (destinationLoadout.FindAbility(payload.Item) != null)
            {
                return false;
            }

            return destinationLoadout.FirstEmptyAbilityOrbSlot() >= 0;
        }

        private bool HasEmptyPassiveOrbSlot(ICharacterTemplate partyMember)
        {
            CharacterLoadout character = this.loadout.EnsureCharacter(partyMember);
            return character != null && character.FirstEmptyPassiveOrbSlot() >= 0;
        }

        private bool IsPassiveEquippedOn(ICharacterTemplate partyMember, IItemTemplate passiveOrb)
        {
            CharacterLoadout character = this.loadout.EnsureCharacter(partyMember);
            return character != null && character.SlotIndexOfPassiveOrb(passiveOrb) >= 0;
        }

        private bool AbilityAlreadyHasSupport(EquippedAbilityOrb equipped, IItemTemplate supportOrb)
        {
            for (int i = 0; i < equipped.SupportOrbs.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(equipped.SupportOrbs[i], supportOrb))
                {
                    return true;
                }
            }

            return false;
        }

        private void ClearActionBarShortcut(HudIconPayload payload)
        {
            ICharacterTemplate partyMember = payload.PartyMember ?? this.partyMember;
            this.SetFeedback(this.loadout.TryClearActionBarSlot(partyMember, payload.SlotIndex), "Action Bar shortcut cleared.");
            this.Refresh();
        }

        private bool CanSwapOntoOccupiedAbilityOrbSlot(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || target == null || payload.Item == null || target.AbilityOrb == null)
            {
                return false;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            ICharacterTemplate sourcePartyMember = payload.FromPool ? null : (payload.PartyMember ?? this.partyMember);
            return this.loadout.CanSwapOccupiedAbilityOrb(
                destinationPartyMember,
                target.AbilityOrb,
                payload.Item,
                sourcePartyMember,
                payload.FromPool).IsCompatible;
        }

        private void ApplyOccupiedAbilityOrbDrop(HudIconPayload payload, HudDropTarget target)
        {
            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            ICharacterTemplate sourcePartyMember = payload.FromPool ? null : (payload.PartyMember ?? this.partyMember);
            CompatibilityResult swapped = this.loadout.TrySwapOccupiedAbilityOrb(
                destinationPartyMember,
                target.AbilityOrb,
                payload.Item,
                sourcePartyMember,
                payload.FromPool);
            this.SetFeedback(swapped);
            if (swapped.IsCompatible)
            {
                this.selectedAbilityOrb = payload.Item;
            }

            this.Refresh();
        }

        private bool CanSwapOntoOccupiedPassiveSlot(HudIconPayload payload, HudDropTarget target)
        {
            IItemTemplate occupant = this.PassiveOrbOccupant(target);
            if (payload == null || payload.Item == null || occupant == null)
            {
                return false;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            ICharacterTemplate sourcePartyMember = payload.FromPool ? null : (payload.PartyMember ?? this.partyMember);
            return this.loadout.CanSwapOccupiedPassiveOrb(
                destinationPartyMember,
                occupant,
                payload.Item,
                sourcePartyMember,
                payload.FromPool).IsCompatible;
        }

        private void ApplyOccupiedPassiveDrop(HudIconPayload payload, HudDropTarget target)
        {
            IItemTemplate occupant = this.PassiveOrbOccupant(target);
            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            ICharacterTemplate sourcePartyMember = payload.FromPool ? null : (payload.PartyMember ?? this.partyMember);
            CompatibilityResult swapped = this.loadout.TrySwapOccupiedPassiveOrb(
                destinationPartyMember,
                occupant,
                payload.Item,
                sourcePartyMember,
                payload.FromPool);
            this.SetFeedback(swapped);
            this.Refresh();
        }

        private bool CanSwapOntoOccupiedSupportSlot(HudIconPayload payload, HudDropTarget target)
        {
            IItemTemplate occupant = this.SupportOrbOccupant(target);
            if (payload == null || payload.Item == null || occupant == null || target.AbilityOrb == null)
            {
                return false;
            }

            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            ICharacterTemplate sourcePartyMember = payload.FromPool ? null : (payload.PartyMember ?? this.partyMember);
            IItemTemplate sourceAbilityOrb = payload.FromPool ? null : payload.SourceItem;
            return this.loadout.CanSwapOccupiedSupportOrb(
                destinationPartyMember,
                target.AbilityOrb,
                occupant,
                payload.Item,
                sourcePartyMember,
                sourceAbilityOrb,
                payload.FromPool).IsCompatible;
        }

        private void ApplyOccupiedSupportDrop(HudIconPayload payload, HudDropTarget target)
        {
            IItemTemplate occupant = this.SupportOrbOccupant(target);
            ICharacterTemplate destinationPartyMember = target.PartyMember ?? this.partyMember;
            ICharacterTemplate sourcePartyMember = payload.FromPool ? null : (payload.PartyMember ?? this.partyMember);
            IItemTemplate sourceAbilityOrb = payload.FromPool ? null : payload.SourceItem;
            CompatibilityResult swapped = this.loadout.TrySwapOccupiedSupportOrb(
                destinationPartyMember,
                target.AbilityOrb,
                occupant,
                payload.Item,
                sourcePartyMember,
                sourceAbilityOrb,
                payload.FromPool);
            this.SetFeedback(swapped);
            if (swapped.IsCompatible)
            {
                this.selectedAbilityOrb = target.AbilityOrb;
            }

            this.Refresh();
        }

        private IItemTemplate PassiveOrbOccupant(HudDropTarget target)
        {
            if (target == null || target.SlotIndex < 0)
            {
                return null;
            }

            ICharacterTemplate partyMember = target.PartyMember ?? this.partyMember;
            Item occupant = this.loadout.EnsureCharacter(partyMember).PassiveOrbAt(target.SlotIndex);
            return occupant != null ? occupant.Template : null;
        }

        private IItemTemplate SupportOrbOccupant(HudDropTarget target)
        {
            if (target == null || target.AbilityOrb == null || target.SlotIndex < 0)
            {
                return null;
            }

            ICharacterTemplate partyMember = target.PartyMember ?? this.partyMember;
            EquippedAbilityOrb equipped = this.loadout.CharacterOrbs(partyMember).FindAbility(target.AbilityOrb);
            return equipped != null ? equipped.SupportOrbAt(target.SlotIndex) : null;
        }

        private void PerformStashDefault(HudIconPayload payload)
        {
            if (this.game == null)
            {
                this.SetFeedback("The Stash is unreachable until Town.");
                return;
            }

            CompatibilityResult placed = this.game.TryPerformStashDefaultAction(
                this.partyMember,
                payload.Item,
                this.selectedAbilityOrb);
            if (placed.IsCompatible && payload.Kind == HudIconKind.AbilityOrb)
            {
                this.selectedAbilityOrb = payload.Item;
            }

            if (placed.IsCompatible && payload.Kind == HudIconKind.Consumable)
            {
                this.SetFeedback(placed, "Took " + payload.Caption + ".");
                return;
            }

            this.SetFeedback(placed);
        }

        private CompatibilityResult PerformInventoryOrLoadoutDefault(HudIconPayload payload)
        {
            CompatibilityResult result = this.loadout.TryPerformDefaultAction(
                payload.PartyMember ?? this.partyMember,
                payload.Item,
                payload.FromPool,
                payload.Kind == HudIconKind.SupportOrb && !payload.FromPool
                    ? payload.SourceItem
                    : this.selectedAbilityOrb);
            if (result.IsCompatible && payload.Kind == HudIconKind.AbilityOrb)
            {
                this.selectedAbilityOrb = payload.Item;
            }

            return result;
        }

        private void PerformConsumableDefault(HudIconPayload payload)
        {
            if (!ActionButtonControls.CanAutoPlace(payload))
            {
                this.SetFeedback("That Action Slot is locked.");
                return;
            }

            if (this.IsOutsetReviewOnly)
            {
                this.SetFeedback("Party is review only here.", true);
                return;
            }

            if (this.CanReachStash)
            {
                this.SetFeedback("Consumables are used during the Adventure.", true);
                return;
            }

            CompatibilityResult used = this.UsesAdventureConsumable
                ? this.game.TryUseOutfitConsumable(this.partyMember, payload.Item)
                : this.loadout.TryUseItem(payload.Item);
            this.SetFeedback(used, "Used " + payload.Caption + ".");
        }

        private CompatibilityResult LinkOrSwapSupport(IItemTemplate abilityOrb, IItemTemplate supportOrb)
        {
            EquippedAbilityOrb equipped = this.loadout.CharacterOrbs(this.partyMember).FindAbility(abilityOrb);
            if (equipped == null)
            {
                return CompatibilityResult.Incompatible("Equip an Ability Orb before linking Support Orbs.");
            }

            int slotLimit = System.Math.Min(PartyOrbLoadout.MaxSupportOrbsPerAbility, abilityOrb.MaxLinkedSupportOrbs);
            int emptySlot = equipped.FirstEmptySupportOrbSlot(slotLimit);
            if (emptySlot >= 0)
            {
                CompatibilityResult linked = this.loadout.TryLinkSupportAt(this.partyMember, abilityOrb, supportOrb, emptySlot);
                if (linked.IsCompatible)
                {
                    this.selectedAbilityOrb = abilityOrb;
                }

                return linked;
            }

            if (!this.InventoryCanAccept())
            {
                return CompatibilityResult.Incompatible("The Inventory cannot accept that Item.");
            }

            IItemTemplate occupant = this.FirstOccupiedSupportOrb(equipped, slotLimit);
            if (occupant == null)
            {
                return CompatibilityResult.Incompatible(abilityOrb.Name + " already has the maximum number of Support Orbs.");
            }

            CompatibilityResult swapped = this.loadout.TrySwapOccupiedSupportOrb(
                this.partyMember,
                abilityOrb,
                occupant,
                supportOrb,
                null,
                null,
                true);
            if (swapped.IsCompatible)
            {
                this.selectedAbilityOrb = abilityOrb;
            }

            return swapped;
        }

        private IItemTemplate FirstOccupiedSupportOrb(EquippedAbilityOrb equipped, int slotLimit)
        {
            for (int i = 0; i < slotLimit; i++)
            {
                IItemTemplate supportOrb = equipped.SupportOrbAt(i);
                if (supportOrb != null)
                {
                    return supportOrb;
                }
            }

            return null;
        }

        private void TakeStashItemToInventory(HudIconPayload payload)
        {
            this.uiClicked?.Invoke();
            if (payload == null)
            {
                return;
            }

            if (!this.InventoryCanAccept())
            {
                this.SetFeedback("The Inventory cannot accept that Item.");
                return;
            }

            this.SetFeedback(this.TakeFromStash(payload.Item), "Took " + payload.Caption + ".");
            this.Refresh();
        }

        private void AddLoadoutMoveMenuAction(List<HudMenuAction> actions, HudIconPayload payload)
        {
            if (payload == null || this.LoadoutMoveIsLocked(payload))
            {
                return;
            }

            if (payload.Kind != HudIconKind.Equipment
                && payload.Kind != HudIconKind.Passive
                && payload.Kind != HudIconKind.AbilityOrb
                && payload.Kind != HudIconKind.SupportOrb)
            {
                return;
            }

            string label;
            if (payload.Kind == HudIconKind.SupportOrb)
            {
                label = payload.FromPool || this.IsStashPayload(payload) ? "Link" : "Unlink";
            }
            else
            {
                label = payload.FromPool || this.IsStashPayload(payload) ? "Equip" : "Unequip";
            }

            actions.Add(new HudMenuAction(label, () => this.PerformDefault(payload)));
        }

        private bool InventoryCanAccept()
        {
            return !this.InventoryIsLocked();
        }

        private bool InventoryIsLocked()
        {
            return this.loadout != null && this.loadout.IsInventoryLocked;
        }

        private bool StashIsLocked()
        {
            return this.game != null && this.game.Town.Stash.Container.IsLocked;
        }

        private void EnsureSelectedPartyMember()
        {
            if (this.loadout == null)
            {
                return;
            }

            if (this.IsListedPartyMember(this.partyMember))
            {
                return;
            }

            this.partyMember = this.loadout.PartyMembers.Count > 0
                ? this.loadout.PartyMembers[0]
                : null;
        }

        private bool IsListedPartyMember(ICharacterTemplate candidate)
        {
            if (candidate == null || this.loadout == null)
            {
                return false;
            }

            for (int i = 0; i < this.loadout.PartyMembers.Count; i++)
            {
                if (TemplateIdentity<ICharacterTemplate>.Same(this.loadout.PartyMembers[i], candidate))
                {
                    return true;
                }
            }

            return false;
        }

        private void RebuildPartyMembers()
        {
            if (this.ShowsPrepareSeats())
            {
                this.RebuildPrepareSeats();
                return;
            }

            this.SetPrepareSeatsVisible(false);
            this.SetHeroRowVisible(true);
            if (this.heroRow == null)
            {
                return;
            }

            this.heroRow.Clear();
            foreach (ICharacterTemplate listedPartyMember in this.loadout.PartyMembers)
            {
                ICharacterTemplate capturedPartyMember = listedPartyMember;
                var pick = new VisualElement();
                pick.AddToClassList("build-partyMember-pick");
                pick.EnableInClassList("selected", TemplateIdentity<ICharacterTemplate>.Same(capturedPartyMember, this.partyMember));
                var face = new VisualElement();
                face.AddToClassList("build-partyMember-portrait");
                face.pickingMode = PickingMode.Ignore;
                this.ApplyPortrait(face, capturedPartyMember);
                var copy = new VisualElement();
                copy.AddToClassList("build-partyMember-copy");
                copy.pickingMode = PickingMode.Ignore;
                var name = new Label(capturedPartyMember.DisplayName);
                name.AddToClassList("build-partyMember-name");
                name.pickingMode = PickingMode.Ignore;
                copy.Add(name);
                this.AddRemainingCharacterReadout(copy, capturedPartyMember);
                pick.Add(face);
                pick.Add(copy);
                pick.RegisterCallback<ClickEvent>(_ =>
                {
                    this.uiClicked?.Invoke();
                    this.SelectPartyMember(capturedPartyMember);
                });
                pick.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != (int)MouseButton.LeftMouse
                        || this.host == null
                        || !this.host.HasActiveDrag
                        || !this.IsLoadoutItemAction(this.host.ActiveDrag))
                    {
                        return;
                    }

                    this.uiClicked?.Invoke();
                    this.SelectPartyMember(capturedPartyMember);
                    evt.StopPropagation();
                });
                this.heroRow.Add(pick);
                this.host?.RegisterDropTarget(pick, new HudDropTarget("party", true, capturedPartyMember, null, EquipmentSlot.Weapon, this.LoadoutIsLocked(), ActionButtonKinds.ItemKinds));
            }
        }

        private bool ShowsPrepareSeats()
        {
            // Town Prepare is the only Party surface that can still reach the Stash.
            return this.showsTownPrepareSeats;
        }

        private void SetPrepareSeatsVisible(bool visible)
        {
            if (this.prepareSeats != null)
            {
                this.prepareSeats.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void SetHeroRowVisible(bool visible)
        {
            if (this.heroRow != null)
            {
                this.heroRow.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void RebuildPrepareSeats()
        {
            this.SetHeroRowVisible(false);
            this.SetPrepareSeatsVisible(true);
            if (this.prepareSeats == null)
            {
                return;
            }

            for (int i = 0; i < PartyModel.MaxPartyMembers; i++)
            {
                VisualElement seat = this.prepareSeats.Q("prepare-seat-" + i);
                if (seat == null)
                {
                    continue;
                }

                seat.Clear();
                seat.EnableInClassList("selected", false);
                this.BindPrepareSeatClick(seat, i);
                if (i < this.loadout.PartyMembers.Count)
                {
                    this.FillOccupiedPrepareSeat(seat, this.loadout.PartyMembers[i]);
                }
                else
                {
                    this.FillEmptyPrepareSeat(seat);
                }
            }
        }

        private void FillEmptyPrepareSeat(VisualElement seat)
        {
            var empty = new Label("Empty seat");
            empty.name = "prepare-seat-empty";
            empty.AddToClassList("prepare-seat-empty");
            empty.pickingMode = PickingMode.Ignore;
            seat.Add(empty);
        }

        private void BindPrepareSeatClick(VisualElement seat, int seatIndex)
        {
            if (seat.ClassListContains("prepare-seat-bound"))
            {
                return;
            }

            int capturedIndex = seatIndex;
            seat.AddToClassList("prepare-seat-bound");
            seat.RegisterCallback<ClickEvent>(_ => this.SelectPrepareSeat(capturedIndex));
        }

        private void SelectPrepareSeat(int seatIndex)
        {
            this.uiClicked?.Invoke();
            if (this.loadout == null || seatIndex < 0 || seatIndex >= this.loadout.PartyMembers.Count)
            {
                return;
            }

            this.SelectPartyMember(this.loadout.PartyMembers[seatIndex]);
        }

        private void FillOccupiedPrepareSeat(VisualElement seat, ICharacterTemplate member)
        {
            ICharacterTemplate capturedMember = member;
            var build = this.loadout.Evaluate(capturedMember);
            seat.EnableInClassList("selected", TemplateIdentity<ICharacterTemplate>.Same(capturedMember, this.partyMember));

            var name = new Label(capturedMember.DisplayName);
            name.name = "prepare-seat-name";
            name.AddToClassList("prepare-seat-name");
            name.pickingMode = PickingMode.Ignore;
            seat.Add(name);

            var preset = new Label(build.PresetName);
            preset.name = "prepare-seat-preset";
            preset.AddToClassList("prepare-seat-preset");
            preset.pickingMode = PickingMode.Ignore;
            seat.Add(preset);

            var role = new Label(build.Roles);
            role.name = "prepare-seat-role";
            role.AddToClassList("prepare-seat-role");
            role.pickingMode = PickingMode.Ignore;
            seat.Add(role);

            int shownHealth = this.ShownHealthFor(capturedMember, build);
            int shownMaxHealth = this.ShownMaxHealth(build);
            var health = new Label("Health " + shownHealth + " / " + shownMaxHealth);
            health.name = "prepare-seat-health";
            health.AddToClassList("prepare-seat-health");
            health.pickingMode = PickingMode.Ignore;
            seat.Add(health);

            var mana = new Label("Mana " + this.ShownManaFor(capturedMember, build) + " / " + this.ShownMaxMana(build));
            mana.name = "prepare-seat-mana";
            mana.AddToClassList("prepare-seat-mana");
            mana.pickingMode = PickingMode.Ignore;
            mana.style.display = build.MaxMana > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            seat.Add(mana);

            var loadoutIcons = new VisualElement();
            loadoutIcons.name = "prepare-seat-loadout";
            loadoutIcons.AddToClassList("prepare-seat-loadout");
            this.AddSeatLoadoutIcons(loadoutIcons, capturedMember);
            seat.Add(loadoutIcons);
            this.host?.RegisterDropTarget(seat, new HudDropTarget("party", true, capturedMember, null, EquipmentSlot.Weapon, this.LoadoutIsLocked(), ActionButtonKinds.ItemKinds));
        }

        private void AddSeatLoadoutIcons(VisualElement loadoutIcons, ICharacterTemplate member)
        {
            this.AddSeatItemIcon(
                loadoutIcons,
                member,
                this.loadout.EquippedItem(member, EquipmentSlot.Weapon),
                EquipmentSlot.Weapon.ToString());
            this.AddSeatItemIcon(
                loadoutIcons,
                member,
                this.loadout.EquippedItem(member, EquipmentSlot.Armor),
                EquipmentSlot.Armor.ToString());
            this.AddSeatItemIcon(
                loadoutIcons,
                member,
                this.loadout.EquippedItem(member, EquipmentSlot.Accessory),
                EquipmentSlot.Accessory.ToString());

            CharacterLoadout orbs = this.loadout.CharacterOrbs(member);
            for (int i = 0; i < orbs.AbilityOrbs.Count; i++)
            {
                EquippedAbilityOrb equipped = orbs.AbilityOrbs[i];
                if (equipped != null && equipped.AbilityOrb != null)
                {
                    this.AddSeatItemIcon(loadoutIcons, member, equipped.AbilityOrb, "assigned");
                }
            }

            for (int i = 0; i < orbs.PassiveOrbs.Count; i++)
            {
                Item passive = orbs.PassiveOrbs[i];
                if (passive != null && passive.Template != null)
                {
                    this.AddSeatItemIcon(loadoutIcons, member, passive.Template, "assigned");
                }
            }
        }

        private void AddSeatItemIcon(VisualElement loadoutIcons, ICharacterTemplate member, IItemTemplate item, string location)
        {
            if (item == null)
            {
                return;
            }

            Sprite sprite = this.SpriteForItem(item);
            var tile = new HudIconTile(item.Name, sprite, 0, false, false, false);
            tile.userData = item;
            loadoutIcons.Add(tile);
            var payload = new HudIconPayload(
                this.KindForItem(item),
                location,
                false,
                sprite,
                item.Name,
                item,
                item.Kind == ItemKind.AbilityOrb ? item.GrantedAbility : null,
                null,
                member);
            this.host?.BindIcon(tile, payload, false);
        }

        private int ShownHealthFor(ICharacterTemplate member, EvaluatedLoadout build)
        {
            if (!this.UsesAdventureConsumable || member == null || this.game == null)
            {
                return build.MaxHealth;
            }

            int carriedHealth = this.game.OutfitHealth(member);
            if (carriedHealth > build.MaxHealth)
            {
                return build.MaxHealth;
            }

            return carriedHealth < 0 ? 0 : carriedHealth;
        }

        private int ShownManaFor(ICharacterTemplate member, EvaluatedLoadout build)
        {
            if (!this.UsesAdventureConsumable || member == null || this.game == null)
            {
                return build.MaxMana;
            }

            int carriedMana = this.game.OutfitMana(member);
            if (carriedMana > build.MaxMana)
            {
                return build.MaxMana;
            }

            return carriedMana < 0 ? 0 : carriedMana;
        }

        private void RebuildRoles(string roles)
        {
            if (this.heroRoles == null)
            {
                return;
            }

            this.heroRoles.Clear();
            if (string.IsNullOrEmpty(roles))
            {
                return;
            }

            string[] parts = roles.Split('/');
            foreach (var part in parts)
            {
                string label = part.Trim();
                if (string.IsNullOrEmpty(label))
                {
                    continue;
                }

                var chip = new Label(label);
                chip.AddToClassList("build-role-chip");
                chip.pickingMode = PickingMode.Ignore;
                this.heroRoles.Add(chip);
            }
        }

        private void RebuildStats(EvaluatedLoadout build)
        {
            if (this.resourceBars != null)
            {
                this.resourceBars.Clear();
                int maxAp = new CombatRules().maxAp;
                int shownHealth = this.ShownHealth(build);
                int shownMaxHealth = this.ShownMaxHealth(build);
                this.AddResourceBar(this.resourceBars, "Health", shownHealth, shownMaxHealth, "health", () => LoadoutInspector.DescribeStat(build, "Health"));
                if (build.MaxMana > 0)
                {
                    int shownMana = this.ShownMana(build);
                    int shownMaxMana = this.ShownMaxMana(build);
                    this.AddResourceBar(this.resourceBars, "Mana", shownMana, shownMaxMana, "mana", () => LoadoutInspector.DescribeStat(build, "Mana"));
                }

                this.AddResourceBar(this.resourceBars, "Armor", build.Armor, build.Armor, "armor", () => LoadoutInspector.DescribeStat(build, "Armor"));
                int shownAp = maxAp + build.Speed;
                this.AddResourceBar(this.resourceBars, "AP", shownAp, shownAp, "ap", () => "AP " + shownAp + "\nAction points available each turn.");
            }

            if (this.statRow == null)
            {
                return;
            }

            this.statRow.Clear();

            var attributes = new VisualElement();
            attributes.AddToClassList("build-stat-attributes");
            this.AddStat(attributes, "Power", build.Power.ToString(), build, false);
            this.AddStat(attributes, "Toughness", build.Toughness.ToString(), build, false);
            this.AddStat(attributes, "Speed", build.Speed.ToString(), build, false);
            this.statRow.Add(attributes);

            var secondary = new VisualElement();
            secondary.AddToClassList("build-stat-secondary");
            this.AddStat(secondary, "Armor", build.Armor.ToString(), build, true);
            this.AddStat(secondary, "Crit", build.CritChance + "%", build, true);
            this.AddStat(secondary, "Range", build.AttackRange.ToString(), build, true);
            this.statRow.Add(secondary);
        }

        private void AddResourceBar(VisualElement parent, string label, int current, int maximum, string fillClass, System.Func<string> tooltipFactory)
        {
            var bar = new VisualElement();
            bar.AddToClassList("build-resource-bar");
            var header = new VisualElement();
            header.AddToClassList("build-resource-header");
            var caption = new Label(label);
            caption.AddToClassList("build-resource-label");
            caption.pickingMode = PickingMode.Ignore;
            var amount = new Label(current + " / " + maximum);
            amount.AddToClassList("build-resource-value");
            amount.pickingMode = PickingMode.Ignore;
            header.Add(caption);
            header.Add(amount);

            var track = new VisualElement();
            track.AddToClassList("build-resource-track");
            var fill = new VisualElement();
            fill.AddToClassList("build-resource-fill");
            fill.AddToClassList(fillClass);
            float ratio = maximum > 0 ? (float)current / maximum : 0f;
            fill.style.width = Length.Percent(Mathf.Clamp01(ratio) * 100f);
            track.Add(fill);

            bar.Add(header);
            bar.Add(track);
            parent.Add(bar);
            this.host?.BindHover(bar, tooltipFactory);
        }

        private void AddStat(VisualElement parent, string label, string value, EvaluatedLoadout build, bool secondary)
        {
            var chip = new VisualElement();
            chip.AddToClassList("build-stat-chip");
            chip.EnableInClassList("secondary", secondary);
            var caption = new Label(label);
            caption.AddToClassList("build-stat-label");
            caption.pickingMode = PickingMode.Ignore;
            var amount = new Label(value);
            amount.AddToClassList("build-stat-value");
            amount.pickingMode = PickingMode.Ignore;
            chip.Add(caption);
            chip.Add(amount);
            parent.Add(chip);
            string statLabel = label;
            this.host?.BindHover(chip, () => LoadoutInspector.DescribeStat(build, statLabel));
        }

        private void RebuildEquipment()
        {
            if (this.equipmentSlots == null)
            {
                return;
            }

            this.equipmentSlots.Clear();
            this.AddEquipmentSlot("Weapon", EquipmentSlot.Weapon);
            this.AddEquipmentSlot("Armor", EquipmentSlot.Armor);
            this.AddEquipmentSlot("Accessory", EquipmentSlot.Accessory);
        }

        private void AddEquipmentSlot(string slotName, EquipmentSlot slot)
        {
            IItemTemplate item = this.loadout.EquippedItem(this.partyMember, slot);
            Sprite sprite = null;
            string caption = slotName;
            bool empty = item == null;
            if (!empty)
            {
                caption = item.Name;
                sprite = this.ItemSprite(item);
            }

            var frame = new VisualElement();
            frame.AddToClassList("build-equipment-frame");
            var frameName = new Label(slotName);
            frameName.AddToClassList("build-equipment-frame-name");
            frameName.pickingMode = PickingMode.Ignore;
            frame.Add(frameName);
            var tile = new HudIconTile(caption, sprite, 0, false, empty, false);
            frame.Add(tile);
            this.equipmentSlots.Add(frame);
            ActionSlot actionSlot = this.loadout.EnsureCharacter(this.partyMember).EquipmentActionSlot(slot);
            this.host?.RegisterDropTarget(tile, new HudDropTarget("equipment", empty, this.partyMember, null, slot, false, ActionButtonKinds.EquipmentOnly, -1, actionSlot));
            if (!empty)
            {
                var payload = new HudIconPayload(HudIconKind.Equipment, slot.ToString(), false, sprite, caption, item, null, null, this.partyMember, null, false, -1, actionSlot);
                this.host?.BindIcon(tile, payload, true);
            }
        }

        private void RebuildAbilityOrbs()
        {
            if (this.abilityOrbSlots == null)
            {
                return;
            }

            this.abilityOrbSlots.Clear();
            var character = this.loadout.CharacterOrbs(this.partyMember);
            if (this.selectedAbilityOrb != null && character.FindAbility(this.selectedAbilityOrb) == null)
            {
                this.selectedAbilityOrb = null;
            }

            for (int i = 0; i < PartyOrbLoadout.MaxAbilityOrbsPerCharacter; i++)
            {
                var row = new VisualElement();
                row.AddToClassList("build-orb-row");
                EquippedAbilityOrb equipped = character.AbilityOrbAt(i);
                if (equipped != null)
                {
                    var orb = equipped.AbilityOrb;
                    var sprite = this.AbilitySprite(orb != null ? orb.GrantedAbility : null);
                    var tile = new HudIconTile(orb.Name, sprite, 0, TemplateIdentity<IItemTemplate>.Same(equipped.AbilityOrb, this.selectedAbilityOrb), false, false);
                    tile.AddToClassList("build-ability-link");
                    row.Add(tile);
                    ActionSlot abilitySlot = character.AbilityOrbActionSlot(i);
                    this.host?.RegisterDropTarget(tile, new HudDropTarget("ability-orb", false, this.partyMember, equipped.AbilityOrb, EquipmentSlot.Weapon, false, ActionButtonKinds.AbilityOrbOnly, i, abilitySlot));
                    var payload = new HudIconPayload(HudIconKind.AbilityOrb, "assigned", false, sprite, orb.Name, orb, null, null, this.partyMember, null, false, i, abilitySlot);
                    this.host?.BindIcon(tile, payload, true);
                    tile.RegisterCallback<ClickEvent>(_ => this.selectedAbilityOrb = equipped.AbilityOrb);

                    var supportGroup = new VisualElement();
                    supportGroup.AddToClassList("build-support-links");
                    int supportSlots = System.Math.Min(PartyOrbLoadout.MaxSupportOrbsPerAbility, orb.MaxLinkedSupportOrbs);
                    for (int supportIndex = 0; supportIndex < supportSlots; supportIndex++)
                    {
                        IItemTemplate support = equipped.SupportOrbAt(supportIndex);
                        if (support != null)
                        {
                            var supportSprite = this.SupportSprite(support);
                            var supportTile = new HudIconTile(support.Name, supportSprite, 0, false, false, false);
                            supportTile.AddToClassList("build-support-link");
                            supportGroup.Add(supportTile);
                            ActionSlot supportSlot = equipped.SupportActionSlot(supportIndex);
                            this.host?.RegisterDropTarget(supportTile, new HudDropTarget("support-orb", false, this.partyMember, equipped.AbilityOrb, EquipmentSlot.Weapon, false, ActionButtonKinds.SupportOrbOnly, supportIndex, supportSlot));
                            var supportPayload = new HudIconPayload(HudIconKind.SupportOrb, "assigned", false, supportSprite, support.Name, support, null, equipped.AbilityOrb, this.partyMember, null, false, supportIndex, supportSlot);
                            this.host?.BindIcon(supportTile, supportPayload, true);
                        }
                        else
                        {
                            var emptySupport = new HudIconTile("Support", null, 0, false, true, false);
                            emptySupport.AddToClassList("build-support-link");
                            supportGroup.Add(emptySupport);
                            this.host?.RegisterDropTarget(emptySupport, new HudDropTarget("support-orb", true, this.partyMember, equipped.AbilityOrb, EquipmentSlot.Weapon, false, ActionButtonKinds.SupportOrbOnly, supportIndex, equipped.SupportActionSlot(supportIndex)));
                        }
                    }

                    row.Add(supportGroup);
                }
                else
                {
                    var empty = new HudIconTile("Ability", null, 0, false, true, false);
                    empty.AddToClassList("build-ability-link");
                    row.Add(empty);
                    this.host?.RegisterDropTarget(empty, new HudDropTarget("ability-orb", true, this.partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.AbilityOrbOnly, i, character.AbilityOrbActionSlot(i)));
                }

                this.abilityOrbSlots.Add(row);
            }
        }

        private void RebuildPassives()
        {
            if (this.passiveSlots == null)
            {
                return;
            }

            this.passiveSlots.Clear();
            var character = this.loadout.EnsureCharacter(this.partyMember);
            for (int i = 0; i < PartyModel.MaxPassiveOrbsPerCharacter; i++)
            {
                Item assigned = character.PassiveOrbAt(i);
                if (assigned != null)
                {
                    IItemTemplate passive = assigned.Template;
                    var sprite = this.PassiveOrbSprite(passive);
                    var tile = new HudIconTile(passive.Name, sprite, 0, false, false, false);
                    this.passiveSlots.Add(tile);
                    ActionSlot passiveSlot = character.PassiveOrbActionSlot(i);
                    this.host?.RegisterDropTarget(tile, new HudDropTarget("passive", false, this.partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.PassiveOrbOnly, i, passiveSlot));
                    var payload = new HudIconPayload(HudIconKind.Passive, "assigned", false, sprite, passive.Name, passive, null, null, this.partyMember, null, false, i, passiveSlot);
                    this.host?.BindIcon(tile, payload, true);
                }
                else
                {
                    var empty = new HudIconTile("Passive", null, 0, false, true, false);
                    this.passiveSlots.Add(empty);
                    this.host?.RegisterDropTarget(empty, new HudDropTarget("passive", true, this.partyMember, null, EquipmentSlot.Weapon, false, ActionButtonKinds.PassiveOrbOnly, i, character.PassiveOrbActionSlot(i)));
                }
            }
        }

        private void RebuildAbilities(EvaluatedLoadout build)
        {
            if (this.abilitySlots == null)
            {
                return;
            }

            this.abilitySlots.Clear();
            this.host?.RegisterDropTarget(this.abilitySlots, new HudDropTarget("ability-library", false, this.partyMember, null, EquipmentSlot.Weapon, this.abilityLibraryContainer.IsLocked, ActionButtonKinds.AbilityOnly));
            foreach (var modified in build.Abilities)
            {
                var ability = modified.Runtime;
                var sprite = this.AbilitySprite(ability.Template);
                var tile = new HudIconTile(ability.Name, sprite, 0, false, false, false);
                this.abilitySlots.Add(tile);
                this.host?.RegisterDropTarget(tile, new HudDropTarget("ability-library", false, this.partyMember, null, EquipmentSlot.Weapon, this.abilityLibraryContainer.IsLocked, ActionButtonKinds.AbilityOnly));
                var payload = new HudIconPayload(HudIconKind.Ability, "ability-library", false, sprite, ability.Name, null, ability.Template, null, this.partyMember, null, this.abilityLibraryContainer.IsLocked);
                this.host?.BindIcon(tile, payload, true);
            }

            while (this.abilitySlots.childCount < MinimumAbilityRowSlots)
            {
                var empty = new HudIconTile("", null, 0, false, true, false);
                empty.pickingMode = PickingMode.Ignore;
                this.abilitySlots.Add(empty);
            }
        }

        private bool CanReachStash => this.game != null && this.game.CanReachStash;

        private bool UsesAdventureConsumable => this.game != null && (this.game.IsAwaitingOutfit || this.game.IsAtCampsite);

        private bool UsesCarriedAdventureResources => this.game != null
            && (this.game.IsAwaitingOutfit || this.game.IsAtCampsite || this.game.IsAtOutset);

        private bool IsOutsetReviewOnly => this.game != null && this.game.IsAtOutset && !this.combatEncounterActive;

        private void ApplyLoadoutLock()
        {
            if (this.ShouldLockLoadout())
            {
                this.loadout?.LockLoadouts();
                this.loadoutLockedBySituation = true;
            }
            else if (this.loadoutLockedBySituation)
            {
                this.loadout?.UnlockLoadouts();
                this.loadoutLockedBySituation = false;
            }

            if (this.ShouldLockInventoryForOutsetReview())
            {
                this.loadout?.LockInventory();
                this.inventoryLockedForOutsetReview = true;
                return;
            }

            if (this.inventoryLockedForOutsetReview)
            {
                this.loadout?.UnlockInventory();
                this.inventoryLockedForOutsetReview = false;
            }
        }

        private bool ShouldLockLoadout()
        {
            if (this.combatEncounterActive)
            {
                return true;
            }

            if (this.game == null)
            {
                return false;
            }

            return this.game.IsCombatEncounterInProgress || this.game.IsAtOutset;
        }

        private bool ShouldLockInventoryForOutsetReview()
        {
            return this.IsOutsetReviewOnly;
        }

        private void RefreshLoadoutLockedLabel()
        {
            if (this.loadoutLocked == null)
            {
                return;
            }

            this.loadoutLocked.style.display = this.ShouldLockLoadout() ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private bool LoadoutMoveIsLocked(HudIconPayload payload)
        {
            return this.LoadoutIsLocked() && this.IsLoadoutItemAction(payload);
        }

        private bool LoadoutDropIsLocked(HudIconPayload payload, HudDropTarget target)
        {
            if (!this.LoadoutIsLocked())
            {
                return false;
            }

            return this.IsLoadoutItemAction(payload) || this.IsLoadoutTarget(target);
        }

        private bool InventoryDropIsLocked(HudIconPayload payload, HudDropTarget target)
        {
            if (!this.InventoryIsLocked())
            {
                return false;
            }

            return this.IsInventoryPayload(payload)
                || (target != null && string.Equals(target.Kind, "inventory", System.StringComparison.Ordinal));
        }

        private bool LoadoutIsLocked()
        {
            if (this.loadout == null || this.partyMember == null)
            {
                return false;
            }

            return this.loadout.EnsureCharacter(this.partyMember).IsLoadoutLocked;
        }

        private void SetContainerLocked(string containerName, bool locked)
        {
            if (string.Equals(containerName, "Loadout", System.StringComparison.OrdinalIgnoreCase))
            {
                if (locked)
                {
                    this.loadout?.LockLoadouts();
                }
                else
                {
                    this.loadout?.UnlockLoadouts();
                }

                return;
            }

            if (string.Equals(containerName, "Inventory", System.StringComparison.OrdinalIgnoreCase))
            {
                if (locked)
                {
                    this.loadout?.LockInventory();
                }
                else
                {
                    this.loadout?.UnlockInventory();
                }

                return;
            }

            Container container = this.ContainerNamed(containerName);
            if (container == null)
            {
                return;
            }

            if (locked)
            {
                container.Lock();
            }
            else
            {
                container.Unlock();
            }
        }

        private bool IsLoadoutItemAction(HudIconPayload payload)
        {
            if (payload == null)
            {
                return false;
            }

            return payload.Kind == HudIconKind.Equipment
                || payload.Kind == HudIconKind.Passive
                || payload.Kind == HudIconKind.AbilityOrb
                || payload.Kind == HudIconKind.SupportOrb;
        }

        private bool IsLoadoutTarget(HudDropTarget target)
        {
            if (target == null)
            {
                return false;
            }

            return target.Kind == "equipment"
                || target.Kind == "ability-orb"
                || target.Kind == "support-orb"
                || target.Kind == "passive"
                || target.Kind == "party";
        }

        private int ShownHealth(EvaluatedLoadout build)
        {
            return this.ShownHealth(this.partyMember, build);
        }

        private int ShownHealth(ICharacterTemplate partyMember, EvaluatedLoadout build)
        {
            CharacterSnapshot combatCharacter = this.CombatSnapshotCharacter(partyMember);
            if (combatCharacter != null)
            {
                return combatCharacter.Health;
            }

            if (!this.UsesCarriedAdventureResources || partyMember == null)
            {
                return build.MaxHealth;
            }

            int carriedHealth = this.game.OutfitHealth(partyMember);
            if (carriedHealth > build.MaxHealth)
            {
                return build.MaxHealth;
            }

            return carriedHealth < 0 ? 0 : carriedHealth;
        }

        private int ShownMana(EvaluatedLoadout build)
        {
            return this.ShownMana(this.partyMember, build);
        }

        private int ShownMana(ICharacterTemplate partyMember, EvaluatedLoadout build)
        {
            CharacterSnapshot combatCharacter = this.CombatSnapshotCharacter(partyMember);
            if (combatCharacter != null)
            {
                return combatCharacter.Mana;
            }

            if (!this.UsesCarriedAdventureResources || partyMember == null || this.game == null)
            {
                return build.MaxMana;
            }

            int carriedMana = this.game.OutfitMana(partyMember);
            if (carriedMana > build.MaxMana)
            {
                return build.MaxMana;
            }

            return carriedMana < 0 ? 0 : carriedMana;
        }

        private int ShownMaxHealth(EvaluatedLoadout build)
        {
            CharacterSnapshot combatCharacter = this.CombatSnapshotCharacter(this.partyMember);
            return combatCharacter != null ? combatCharacter.MaxHealth : build.MaxHealth;
        }

        private int ShownMaxMana(EvaluatedLoadout build)
        {
            CharacterSnapshot combatCharacter = this.CombatSnapshotCharacter(this.partyMember);
            return combatCharacter != null ? combatCharacter.MaxMana : build.MaxMana;
        }

        private void AddRemainingCharacterReadout(VisualElement copy, ICharacterTemplate partyMember)
        {
            var readout = new VisualElement();
            readout.AddToClassList("build-partyMember-readout");
            readout.pickingMode = PickingMode.Ignore;
            EvaluatedLoadout build = this.loadout.Evaluate(partyMember);
            CharacterSnapshot combatCharacter = this.CombatSnapshotCharacter(partyMember);
            int shownHealth = this.ShownHealth(partyMember, build);
            int shownMaxHealth = combatCharacter != null ? combatCharacter.MaxHealth : build.MaxHealth;
            var health = new Label(shownHealth + " / " + shownMaxHealth);
            health.name = "build-partyMember-health";
            health.AddToClassList("build-partyMember-health");
            health.pickingMode = PickingMode.Ignore;
            readout.Add(health);

            int maxMana = combatCharacter != null ? combatCharacter.MaxMana : build.MaxMana;
            if (maxMana > 0)
            {
                int shownMana = this.ShownMana(partyMember, build);
                var mana = new Label(shownMana + " / " + maxMana);
                mana.name = "build-partyMember-mana";
                mana.AddToClassList("build-partyMember-mana");
                mana.pickingMode = PickingMode.Ignore;
                readout.Add(mana);
            }

            copy.Add(readout);
        }

        private CharacterSnapshot CombatSnapshotCharacter()
        {
            return this.CombatSnapshotCharacter(this.partyMember);
        }

        private CharacterSnapshot CombatSnapshotCharacter(ICharacterTemplate partyMember)
        {
            if (!this.combatEncounterActive || this.combatEncounterSnapshot == null || partyMember == null)
            {
                return null;
            }

            IReadOnlyList<CharacterSnapshot> characters = this.combatEncounterSnapshot.Characters;
            if (characters == null)
            {
                return null;
            }

            for (int i = 0; i < characters.Count; i++)
            {
                CharacterSnapshot character = characters[i];
                if (character != null && character.Side == "party" && character.TemplateId == partyMember.Id)
                {
                    return character;
                }
            }

            return null;
        }

        private bool IsStashPayload(HudIconPayload payload)
        {
            return payload != null && string.Equals(payload.Location, "stash", System.StringComparison.Ordinal);
        }

        private void BindSortDropdowns()
        {
            this.PrepareSortDropdown(this.inventorySortDropdown);
            this.PrepareSortDropdown(this.stashSortDropdown);
            this.inventorySortDropdown?.RegisterValueChangedCallback(_ => this.OnInventorySortDropdownChanged());
            this.stashSortDropdown?.RegisterValueChangedCallback(_ => this.OnStashSortDropdownChanged());
            if (this.inventorySortDropdown != null)
            {
                this.inventorySortDropdown.Chosen += this.OnInventorySortDropdownChosen;
            }

            if (this.stashSortDropdown != null)
            {
                this.stashSortDropdown.Chosen += this.OnStashSortDropdownChosen;
            }

            this.SyncSortDropdowns();
        }

        private void PrepareSortDropdown(DropdownField sortDropdown)
        {
            if (sortDropdown != null)
            {
                sortDropdown.choices = new System.Collections.Generic.List<string>
                {
                    "Kind, Ascending",
                    "Kind, Descending",
                    "Name, Ascending",
                    "Name, Descending"
                };
            }
        }

        private void SyncSortDropdowns()
        {
            this.syncingSortDropdowns = true;
            this.SetDropdownValue(this.inventorySortDropdown, SortControlLabel(this.inventorySortKey, this.inventorySortDirection));
            this.SetDropdownValue(this.stashSortDropdown, SortControlLabel(this.stashSortKey, this.stashSortDirection));
            this.syncingSortDropdowns = false;
        }

        private void SetDropdownValue(DropdownField dropdown, string value)
        {
            if (dropdown != null)
            {
                dropdown.SetValueWithoutNotify(value);
            }
        }

        private void OnInventorySortDropdownChanged()
        {
            if (this.syncingSortDropdowns)
            {
                return;
            }

            this.ChooseInventorySort(
                ParseSortKey(this.inventorySortDropdown),
                ParseSortDirection(this.inventorySortDropdown));
        }

        private void OnStashSortDropdownChanged()
        {
            if (this.syncingSortDropdowns)
            {
                return;
            }

            this.ChooseStashSort(
                ParseSortKey(this.stashSortDropdown),
                ParseSortDirection(this.stashSortDropdown));
        }

        private void OnInventorySortDropdownChosen()
        {
            if (this.syncingSortDropdowns)
            {
                return;
            }

            this.ChooseInventorySort(this.inventorySortKey, this.inventorySortDirection);
        }

        private void OnStashSortDropdownChosen()
        {
            if (this.syncingSortDropdowns)
            {
                return;
            }

            this.ChooseStashSort(this.stashSortKey, this.stashSortDirection);
        }

        private static ContainerSortKey ParseSortKey(DropdownField dropdown)
        {
            string value = dropdown != null ? dropdown.value : null;
            if (value == SortControlLabel(ContainerSortKey.Name, ContainerSortDirection.Ascending)
                || value == SortControlLabel(ContainerSortKey.Name, ContainerSortDirection.Descending))
            {
                return ContainerSortKey.Name;
            }

            return ContainerSortKey.Kind;
        }

        private static ContainerSortDirection ParseSortDirection(DropdownField dropdown)
        {
            string value = dropdown != null ? dropdown.value : null;
            if (value == SortControlLabel(ContainerSortKey.Kind, ContainerSortDirection.Descending)
                || value == SortControlLabel(ContainerSortKey.Name, ContainerSortDirection.Descending))
            {
                return ContainerSortDirection.Descending;
            }

            return ContainerSortDirection.Ascending;
        }

        private static string SortControlLabel(ContainerSortKey key, ContainerSortDirection direction)
        {
            string keyLabel = key == ContainerSortKey.Name ? "Name" : "Kind";
            string directionLabel = direction == ContainerSortDirection.Descending ? "Descending" : "Ascending";
            return keyLabel + ", " + directionLabel;
        }

        private void RebuildStash()
        {
            if (this.stashColumn != null)
            {
                this.stashColumn.style.display = this.CanReachStash ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!this.CanReachStash || this.stashList == null)
            {
                return;
            }

            this.RebuildContainerSlots(
                this.stashList,
                "stash",
                this.game.Town.Stash.SlotCount,
                this.game.Town.Stash.ItemAt,
                this.game.Town.Stash.IsEmpty,
                this.stashQuery,
                this.stashKindChip,
                this.StashIsLocked());
            this.host?.RegisterDropTarget(this.stashList, new HudDropTarget("stash", true, null, null, EquipmentSlot.Weapon, this.StashIsLocked(), ActionButtonKinds.ItemKinds));
            this.host?.RegisterDropTarget(this.stashColumn, new HudDropTarget("stash", true, null, null, EquipmentSlot.Weapon, this.StashIsLocked(), ActionButtonKinds.ItemKinds));
        }

        private CompatibilityResult TakeFromStash(IItemTemplate item)
        {
            if (!this.CanReachStash)
            {
                return CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            return this.game.TryTakeFromStash(item);
        }

        private void ReturnPayloadToStash(HudIconPayload payload)
        {
            this.uiClicked?.Invoke();
            if (payload == null)
            {
                return;
            }

            if (!payload.FromPool)
            {
                CompatibilityResult unequipped = this.UnequipPayload(payload);
                if (!unequipped.IsCompatible)
                {
                    this.SetFeedback(unequipped);
                    this.Refresh();
                    return;
                }
            }

            this.SetFeedback(this.game != null ? this.game.TryReturnToStash(payload.Item) : CompatibilityResult.Incompatible("The Stash is unreachable until Town."), "Returned " + payload.Caption + " to the Stash.");
            this.Refresh();
        }

        private CompatibilityResult UnequipPayload(HudIconPayload payload)
        {
            ICharacterTemplate sourcePartyMember = payload.PartyMember ?? this.partyMember;
            if (payload.Kind == HudIconKind.Equipment)
            {
                return this.loadout.TryUnequip(sourcePartyMember, this.SlotFromLocation(payload.Location));
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                return this.loadout.TryUnequipPassiveOrb(sourcePartyMember, payload.Item);
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                return this.loadout.TryUnequipAbilityOrb(sourcePartyMember, payload.Item);
            }

            if (payload.Kind == HudIconKind.SupportOrb)
            {
                return this.loadout.TryUnlinkSupport(sourcePartyMember, payload.SourceItem, payload.Item);
            }

            return CompatibilityResult.Compatible();
        }

        private void ApplyStashDrop(HudIconPayload payload, HudDropTarget target)
        {
            int availableBeforeTake = this.AvailableInventoryCount(payload.Item);
            CompatibilityResult taken = this.TakeStashPayload(payload);
            if (!taken.IsCompatible)
            {
                this.SetFeedback(taken);
                this.Refresh();
                return;
            }

            if (target.Kind == "inventory")
            {
                this.SetFeedback(taken, "Took " + payload.Caption + ".");
                this.Refresh();
                return;
            }

            HudIconPayload takenPayload = new HudIconPayload(payload.Kind, "inventory", true, payload.Sprite, payload.Caption, payload.Item);
            this.ApplyDrop(takenPayload, target);
            this.ReturnFailedLoadoutDropToStash(payload.Item, target, availableBeforeTake);
        }

        private void ReturnFailedLoadoutDropToStash(IItemTemplate item, HudDropTarget target, int availableBeforeTake)
        {
            if (!this.IsLoadoutDropTarget(target) || this.AvailableInventoryCount(item) <= availableBeforeTake)
            {
                return;
            }

            CompatibilityResult returned = this.game != null
                ? this.game.TryReturnToStash(item)
                : CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            if (!returned.IsCompatible)
            {
                this.SetFeedback(returned);
            }

            this.Refresh();
        }

        private bool IsLoadoutDropTarget(HudDropTarget target)
        {
            if (target == null)
            {
                return false;
            }

            return target.Kind == "equipment"
                || target.Kind == "passive"
                || target.Kind == "ability-orb"
                || target.Kind == "support-orb"
                || target.Kind == "party";
        }

        private int AvailableInventoryCount(IItemTemplate item)
        {
            if (this.loadout == null || item == null)
            {
                return 0;
            }

            if (item.Kind == ItemKind.PassiveOrb)
            {
                return this.loadout.AvailablePassiveCount(item);
            }

            if (item.Kind == ItemKind.AbilityOrb || item.Kind == ItemKind.SupportOrb)
            {
                return this.CountAvailableOrbs(item);
            }

            return this.loadout.AvailableCount(item);
        }

        private int CountAvailableOrbs(IItemTemplate item)
        {
            IReadOnlyList<IItemTemplate> pool = item.Kind == ItemKind.AbilityOrb
                ? this.loadout.AbilityOrbPool
                : this.loadout.SupportOrbPool;
            int count = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                if (TemplateIdentity<IItemTemplate>.Same(pool[i], item))
                {
                    count++;
                }
            }

            return count;
        }

        private HudIconKind KindForItem(IItemTemplate item)
        {
            if (item == null)
            {
                return HudIconKind.Equipment;
            }

            if (item.IsConsumable)
            {
                return HudIconKind.Consumable;
            }

            if (item.Kind == ItemKind.PassiveOrb)
            {
                return HudIconKind.Passive;
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                return HudIconKind.AbilityOrb;
            }

            if (item.Kind == ItemKind.SupportOrb)
            {
                return HudIconKind.SupportOrb;
            }

            return HudIconKind.Equipment;
        }

        private Sprite SpriteForItem(IItemTemplate item)
        {
            if (item == null)
            {
                return null;
            }

            if (item.Kind == ItemKind.PassiveOrb)
            {
                return this.PassiveOrbSprite(item);
            }

            if (item.Kind == ItemKind.AbilityOrb)
            {
                return this.AbilitySprite(item.GrantedAbility);
            }

            if (item.Kind == ItemKind.SupportOrb)
            {
                return this.SupportSprite(item);
            }

            return this.ItemSprite(item);
        }

        private void RebuildInventory()
        {
            if (this.inventoryList == null)
            {
                return;
            }

            this.RebuildContainerSlots(
                this.inventoryList,
                "inventory",
                this.loadout.Inventory.SlotCount,
                this.loadout.Inventory.ItemAt,
                this.loadout.Inventory.IsEmpty,
                this.inventoryQuery,
                this.inventoryKindChip,
                this.InventoryIsLocked());
            this.host?.RegisterDropTarget(this.inventoryList, new HudDropTarget("inventory", true, null, null, EquipmentSlot.Weapon, this.InventoryIsLocked(), ActionButtonKinds.ItemKinds));
            if (this.inventoryColumn != null)
            {
                this.host?.RegisterDropTarget(this.inventoryColumn, new HudDropTarget("inventory", true, null, null, EquipmentSlot.Weapon, this.InventoryIsLocked(), ActionButtonKinds.ItemKinds));
            }
        }

        private void PadInventorySlots()
        {
            if (this.catalog == null || this.loadout == null)
            {
                return;
            }

            if (!this.IsBrowseFilterActive(this.inventoryQuery, this.inventoryKindChip))
            {
                this.PadContainerSlots(
                    this.inventoryList,
                    "inventory",
                    this.loadout.Inventory.SlotCount,
                    this.InventoryIsLocked());
            }

            if (this.CanReachStash
                && this.game != null
                && !this.IsBrowseFilterActive(this.stashQuery, this.stashKindChip))
            {
                this.PadContainerSlots(
                    this.stashList,
                    "stash",
                    this.game.Town.Stash.SlotCount,
                    this.StashIsLocked());
            }
        }

        private TextField EnsureSearchField(VisualElement column, string fieldName)
        {
            if (this.root == null)
            {
                return null;
            }

            TextField field = this.root.Q<TextField>(fieldName);
            if (field != null)
            {
                if (string.IsNullOrEmpty(field.textEdition.placeholder))
                {
                    field.textEdition.placeholder = "Search";
                }

                return field;
            }

            if (column == null)
            {
                return null;
            }

            field = new TextField { name = fieldName };
            field.AddToClassList("build-container-search");
            field.textEdition.placeholder = "Search";
            VisualElement chips = column.Q(className: "build-container-kind-chips");
            VisualElement sort = column.Q(className: "build-container-sort");
            ScrollView list = column.Q<ScrollView>();
            int insertIndex = column.childCount;
            if (chips != null)
            {
                insertIndex = column.IndexOf(chips);
            }
            else if (sort != null)
            {
                insertIndex = column.IndexOf(sort);
            }
            else if (list != null)
            {
                insertIndex = column.IndexOf(list);
            }

            column.Insert(insertIndex, field);
            return field;
        }

        private VisualElement EnsureKindChipRow(VisualElement column, string rowName, string sortName)
        {
            if (this.root == null)
            {
                return null;
            }

            VisualElement row = this.root.Q(rowName);
            if (row != null)
            {
                this.EnsureKindChipButtons(row);
                return row;
            }

            if (column == null)
            {
                return null;
            }

            row = new VisualElement { name = rowName };
            row.AddToClassList("build-container-kind-chips");
            this.EnsureKindChipButtons(row);
            VisualElement sort = column.Q(sortName);
            ScrollView list = column.Q<ScrollView>();
            int insertIndex = column.childCount;
            if (sort != null)
            {
                insertIndex = column.IndexOf(sort);
            }
            else if (list != null)
            {
                insertIndex = column.IndexOf(list);
            }

            column.Insert(insertIndex, row);
            return row;
        }

        private void EnsureKindChipButtons(VisualElement row)
        {
            this.EnsureKindChipButton(row, "All");
            this.EnsureKindChipButton(row, "Equipment");
            this.EnsureKindChipButton(row, "Consumables");
            this.EnsureKindChipButton(row, "Orbs");
        }

        private void EnsureKindChipButton(VisualElement row, string label)
        {
            for (int i = 0; i < row.childCount; i++)
            {
                Button existing = row[i] as Button;
                if (existing != null && existing.text == label)
                {
                    existing.AddToClassList("build-kind-chip");
                    return;
                }
            }

            var chip = new Button { text = label };
            chip.AddToClassList("build-kind-chip");
            row.Add(chip);
        }

        private void BindKindChips(VisualElement row, bool isStash)
        {
            if (row == null)
            {
                return;
            }

            this.BindKindChip(row, "All", ItemKindChip.All, isStash);
            this.BindKindChip(row, "Equipment", ItemKindChip.Equipment, isStash);
            this.BindKindChip(row, "Consumables", ItemKindChip.Consumables, isStash);
            this.BindKindChip(row, "Orbs", ItemKindChip.Orbs, isStash);
        }

        private void BindKindChip(VisualElement row, string label, ItemKindChip chip, bool isStash)
        {
            Button button = this.FindKindChipButton(row, label);
            if (button == null)
            {
                return;
            }

            button.clicked += () =>
            {
                if (isStash)
                {
                    this.ClickStashKindChip(chip);
                }
                else
                {
                    this.ClickInventoryKindChip(chip);
                }
            };
        }

        private Button FindKindChipButton(VisualElement row, string label)
        {
            if (row == null)
            {
                return null;
            }

            for (int i = 0; i < row.childCount; i++)
            {
                Button chip = row[i] as Button;
                if (chip != null && chip.text == label)
                {
                    return chip;
                }
            }

            return null;
        }

        private void SyncKindChipButtons()
        {
            this.SyncKindChipRow(this.stashKindChips, this.stashKindChip);
            this.SyncKindChipRow(this.inventoryKindChips, this.inventoryKindChip);
        }

        private void SyncKindChipRow(VisualElement row, ItemKindChip selected)
        {
            if (row == null)
            {
                return;
            }

            this.SyncKindChipButton(row, "All", selected == ItemKindChip.All);
            this.SyncKindChipButton(row, "Equipment", selected == ItemKindChip.Equipment);
            this.SyncKindChipButton(row, "Consumables", selected == ItemKindChip.Consumables);
            this.SyncKindChipButton(row, "Orbs", selected == ItemKindChip.Orbs);
        }

        private void SyncKindChipButton(VisualElement row, string label, bool isSelected)
        {
            Button button = this.FindKindChipButton(row, label);
            if (button == null)
            {
                return;
            }

            if (isSelected)
            {
                button.AddToClassList("build-kind-chip-selected");
            }
            else
            {
                button.RemoveFromClassList("build-kind-chip-selected");
            }
        }

        private static ItemKindChip NextKindChip(ItemKindChip current, ItemKindChip clicked)
        {
            if (clicked == ItemKindChip.All || clicked == current)
            {
                return ItemKindChip.All;
            }

            return clicked;
        }

        private bool IsBrowseFilterActive(string query, ItemKindChip chip)
        {
            return !ItemDisplayedSearch.IsEmptyQuery(query) || chip != ItemKindChip.All;
        }

        private void BindSearchField(TextField field, bool isStash)
        {
            if (field == null)
            {
                return;
            }

            field.RegisterValueChangedCallback(evt => this.OnSearchChanged(isStash, evt.newValue));
            field.RegisterCallback<FocusInEvent>(_ => this.focusedSearch = field);
            field.RegisterCallback<FocusOutEvent>(_ =>
            {
                if (this.focusedSearch == field)
                {
                    this.focusedSearch = null;
                }
            });
        }

        private void SyncSearchQueriesFromFields()
        {
            if (this.stashSearch != null)
            {
                this.stashQuery = this.stashSearch.value ?? "";
            }

            if (this.inventorySearch != null)
            {
                this.inventoryQuery = this.inventorySearch.value ?? "";
            }
        }

        private void OnSearchChanged(bool isStash, string query)
        {
            if (this.suppressSearchCallback)
            {
                return;
            }

            if (isStash)
            {
                this.stashQuery = query ?? "";
            }
            else
            {
                this.inventoryQuery = query ?? "";
            }

            this.Refresh();
        }

        private void SetSearchFieldValue(TextField field, string value)
        {
            if (field == null)
            {
                return;
            }

            this.suppressSearchCallback = true;
            field.value = value ?? "";
            this.suppressSearchCallback = false;
        }

        private void RebuildContainerSlots(
            ScrollView list,
            string containerKind,
            int slotCount,
            System.Func<int, Item> itemAt,
            bool containerIsEmpty,
            string query,
            ItemKindChip chip,
            bool isLocked)
        {
            list.Clear();
            if (this.IsBrowseFilterActive(query, chip))
            {
                this.RebuildCompactMatches(list, containerKind, slotCount, itemAt, containerIsEmpty, query, chip, isLocked);
                return;
            }

            var grid = new VisualElement();
            grid.AddToClassList("build-inventory-grid");
            int visibleSlotCount = this.VisibleContainerSlotCount(slotCount, list);
            for (int i = 0; i < visibleSlotCount; i++)
            {
                this.AddContainerSlotTile(grid, containerKind, i, itemAt(i), isLocked);
            }

            list.Add(grid);
        }

        private void RebuildCompactMatches(
            ScrollView list,
            string containerKind,
            int slotCount,
            System.Func<int, Item> itemAt,
            bool containerIsEmpty,
            string query,
            ItemKindChip chip,
            bool isLocked)
        {
            var grid = new VisualElement();
            grid.AddToClassList("build-inventory-grid");
            int matchCount = 0;
            for (int i = 0; i < slotCount; i++)
            {
                Item item = itemAt(i);
                if (item == null || item.Template == null)
                {
                    continue;
                }

                if (!ItemDisplayedSearch.Matches(item.Template, query))
                {
                    continue;
                }

                if (!ItemKindChipMatch.Matches(item.Template, chip))
                {
                    continue;
                }

                this.AddContainerSlotTile(grid, containerKind, i, item, isLocked);
                matchCount++;
            }

            if (matchCount == 0 && !containerIsEmpty)
            {
                var miss = new Label("No matching Items");
                miss.AddToClassList("build-no-matching-items");
                miss.pickingMode = PickingMode.Ignore;
                list.Add(miss);
                return;
            }

            list.Add(grid);
        }

        private void PadContainerSlots(ScrollView list, string containerKind, int occupiedSlotCount, bool isLocked)
        {
            if (list == null)
            {
                return;
            }

            var grid = list.Q(className: "build-inventory-grid");
            if (grid == null)
            {
                if (containerKind == "stash")
                {
                    this.RebuildStash();
                }
                else
                {
                    this.RebuildInventory();
                }

                return;
            }

            int slotCount = this.VisibleContainerSlotCount(occupiedSlotCount, list);
            for (int i = grid.childCount; i < slotCount; i++)
            {
                this.AddContainerSlotTile(grid, containerKind, i, null, isLocked);
            }
        }

        private void RegisterDropTargets()
        {
            if (this.inventoryColumn != null)
            {
                this.host?.RegisterDropTarget(this.inventoryColumn, new HudDropTarget("inventory", true, null, null, EquipmentSlot.Weapon, this.InventoryIsLocked(), ActionButtonKinds.ItemKinds));
            }

            if (this.CanReachStash && this.stashColumn != null)
            {
                this.host?.RegisterDropTarget(this.stashColumn, new HudDropTarget("stash", true, null, null, EquipmentSlot.Weapon, this.StashIsLocked(), ActionButtonKinds.ItemKinds));
            }
        }

        private Container ContainerNamed(string containerName)
        {
            if (string.Equals(containerName, "Stash", System.StringComparison.Ordinal))
            {
                return this.game != null ? this.game.Town.Stash.Container : null;
            }

            if (string.Equals(containerName, "Ability Library", System.StringComparison.Ordinal))
            {
                return this.abilityLibraryContainer;
            }

            return null;
        }

        private void DropPayload(HudIconPayload payload)
        {
            if (this.CanReachStash)
            {
                this.ReturnPayloadToStash(payload);
                return;
            }

            this.uiClicked?.Invoke();
            if (this.InventoryIsLocked() && this.IsInventoryPayload(payload))
            {
                this.SetFeedback("Party is review only here.", true);
                return;
            }

            if (this.LoadoutMoveIsLocked(payload))
            {
                this.SetFeedback("That Action Slot is locked.");
                return;
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                if (payload.FromPool)
                {
                    this.SetFeedback(this.loadout.TryDropPassive(payload.Item), "Dropped " + payload.Caption + ".");
                }
                else
                {
                    this.SetFeedback(this.loadout.TryDropAssignedPassive(this.partyMember, payload.Item), "Dropped " + payload.Caption + ".");
                }
            }
            else if (payload.FromPool)
            {
                this.SetFeedback(this.loadout.TryDropEquipment(payload.Item), "Dropped " + payload.Caption + ".");
            }
            else
            {
                this.SetFeedback(this.loadout.TryDropEquipped(this.partyMember, this.SlotFromLocation(payload.Location)), "Dropped " + payload.Caption + ".");
            }

            this.Refresh();
        }

        private EquipmentSlot SlotFromLocation(string location)
        {
            if (string.Equals(location, "Armor", System.StringComparison.OrdinalIgnoreCase))
            {
                return EquipmentSlot.Armor;
            }

            if (string.Equals(location, "Accessory", System.StringComparison.OrdinalIgnoreCase))
            {
                return EquipmentSlot.Accessory;
            }

            return EquipmentSlot.Weapon;
        }

        private Sprite ItemSprite(IItemTemplate item)
        {
            if (item is IItemPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && item != null ? this.art.ItemIcon(item.Id) : null;
        }

        private Sprite AbilitySprite(IAbilityTemplate ability)
        {
            if (ability is IAbilityPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && ability != null ? this.art.AbilityIcon(ability.Id) : null;
        }

        private Sprite PassiveOrbSprite(IItemTemplate passiveOrb)
        {
            if (passiveOrb is IItemPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && passiveOrb != null ? this.art.PassiveIcon(passiveOrb.Id) : null;
        }

        private Sprite SupportSprite(IItemTemplate support)
        {
            if (support is IItemPresentation presentation && presentation.Icon != null)
            {
                return presentation.Icon;
            }

            return this.art != null && support != null ? this.art.SupportIcon(support.Id) : null;
        }

        private void ApplyPortrait(VisualElement element, ICharacterTemplate character)
        {
            if (element == null)
            {
                return;
            }

            Texture2D texture = CharacterPortraits.Resolve(character, this.art);
            if (texture != null)
            {
                element.style.backgroundImage = new StyleBackground(texture);
            }
            else
            {
                element.style.backgroundImage = StyleKeyword.None;
            }
        }

        private bool CanDropOntoContainer(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || payload.Item == null || target == null)
            {
                return false;
            }

            if (target.Kind == "stash" && !this.CanReachStash)
            {
                return false;
            }

            if (this.IsStashPayload(payload) && !this.CanReachStash)
            {
                return false;
            }

            if (target.SlotIndex < 0)
            {
                return true;
            }

            Item destination = this.ContainerItemAt(target.Kind, target.SlotIndex);
            if (destination == null)
            {
                return true;
            }

            Item source = this.PayloadContainerItem(payload);
            if (source != null && this.CanMergeContainerItems(destination, source))
            {
                return true;
            }

            if (this.IsSameContainerSlot(payload, target))
            {
                return true;
            }

            return this.CanSwapPayloadOntoOccupiedContainer(payload, target);
        }

        private void ApplyDropOntoContainer(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || target == null)
            {
                return;
            }

            if (this.IsSameContainerSlot(payload, target))
            {
                this.Refresh();
                return;
            }

            if (this.IsContainerPayload(payload) && this.IsSameContainer(payload, target))
            {
                this.RearrangeContainer(payload, target);
                return;
            }

            this.MovePayloadIntoContainer(payload, target);
        }

        private void RearrangeContainer(HudIconPayload payload, HudDropTarget target)
        {
            int sourceSlot = this.ResolveSourceSlot(payload);
            if (sourceSlot < 0)
            {
                this.SetFeedback("That Item is not in an Action Slot.");
                this.Refresh();
                return;
            }

            if (target.SlotIndex < 0)
            {
                this.Refresh();
                return;
            }

            bool moved;
            if (this.ContainerCanMerge(target.Kind, sourceSlot, target.SlotIndex))
            {
                moved = this.ContainerTryMerge(target.Kind, sourceSlot, target.SlotIndex);
            }
            else if (this.ContainerItemAt(target.Kind, target.SlotIndex) == null)
            {
                moved = this.ContainerTryMove(target.Kind, sourceSlot, target.SlotIndex);
            }
            else
            {
                moved = this.ContainerTrySwap(target.Kind, sourceSlot, target.SlotIndex);
            }

            this.SetFeedback(
                moved
                    ? CompatibilityResult.Compatible()
                    : CompatibilityResult.Incompatible("That Action Button cannot be dropped there."),
                payload.Caption + " moved.");
            this.Refresh();
        }

        private void MovePayloadIntoContainer(HudIconPayload payload, HudDropTarget target)
        {
            Item moving;
            CompatibilityResult taken = this.TakePayloadItem(payload, out moving);
            if (!taken.IsCompatible || moving == null)
            {
                this.SetFeedback(taken.IsCompatible ? CompatibilityResult.Incompatible("That Item cannot be moved.") : taken);
                this.Refresh();
                return;
            }

            int destinationSlot = target.SlotIndex;
            Item occupant = destinationSlot >= 0 ? this.ContainerItemAt(target.Kind, destinationSlot) : null;
            if (occupant != null && !this.CanMergeContainerItems(occupant, moving))
            {
                Item displaced = this.TakeContainerItemAt(target.Kind, destinationSlot);
                CompatibilityResult placed = this.PlaceContainerItem(target.Kind, moving, destinationSlot);
                if (!placed.IsCompatible)
                {
                    this.PlaceContainerItem(target.Kind, displaced, destinationSlot);
                    this.ReturnTakenItem(payload, moving);
                    this.SetFeedback(placed);
                    this.Refresh();
                    return;
                }

                CompatibilityResult returned = this.ReturnDisplacedItem(payload, displaced);
                if (!returned.IsCompatible)
                {
                    this.TakeContainerItemAt(target.Kind, destinationSlot);
                    this.PlaceContainerItem(target.Kind, displaced, destinationSlot);
                    this.ReturnTakenItem(payload, moving);
                    this.SetFeedback(returned);
                    this.Refresh();
                    return;
                }

                this.SetFeedback(placed, payload.Caption + " moved.");
                this.Refresh();
                return;
            }

            CompatibilityResult placedMoving = destinationSlot >= 0
                ? this.PlaceContainerItem(target.Kind, moving, destinationSlot)
                : this.PlaceContainerItemUnnamed(target.Kind, moving);
            if (!placedMoving.IsCompatible)
            {
                this.ReturnTakenItem(payload, moving);
            }

            this.SetFeedback(placedMoving, payload.Caption + " moved.");
            this.Refresh();
        }

        private CompatibilityResult TakePayloadItem(HudIconPayload payload, out Item item)
        {
            item = null;
            if (this.IsStashPayload(payload))
            {
                int slotIndex = this.ResolveSourceSlot(payload);
                CompatibilityResult taken = this.game != null
                    ? this.game.TryTakeStashItemAt(slotIndex, out item)
                    : CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
                return taken;
            }

            if (this.IsInventoryPayload(payload))
            {
                int slotIndex = this.ResolveSourceSlot(payload);
                item = this.loadout.TakeInventoryItemAt(slotIndex);
                return item != null
                    ? CompatibilityResult.Compatible()
                    : CompatibilityResult.Incompatible("That Inventory Action Slot is empty.");
            }

            var occupiedBefore = this.OccupiedInventorySlots();
            CompatibilityResult unequipped = this.UnequipPayload(payload);
            if (!unequipped.IsCompatible)
            {
                return unequipped;
            }

            int landedSlot = this.FindNewlyOccupiedInventorySlot(occupiedBefore, payload.Item);
            item = this.loadout.TakeInventoryItemAt(landedSlot);
            return item != null
                ? CompatibilityResult.Compatible()
                : CompatibilityResult.Incompatible("That Item cannot be moved.");
        }

        private bool[] OccupiedInventorySlots()
        {
            int slotCount = this.loadout != null ? this.loadout.Inventory.SlotCount : 0;
            var occupied = new bool[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                occupied[i] = this.loadout.Inventory.ItemAt(i) != null;
            }

            return occupied;
        }

        private int FindNewlyOccupiedInventorySlot(bool[] occupiedBefore, IItemTemplate item)
        {
            int slotCount = this.loadout.Inventory.SlotCount;
            for (int i = 0; i < slotCount; i++)
            {
                bool wasOccupied = occupiedBefore != null && i < occupiedBefore.Length && occupiedBefore[i];
                Item occupant = this.loadout.Inventory.ItemAt(i);
                if (!wasOccupied
                    && occupant != null
                    && TemplateIdentity<IItemTemplate>.Same(occupant.Template, item))
                {
                    return i;
                }
            }

            return this.loadout.Inventory.FirstMatchingSlot(item);
        }

        private CompatibilityResult TakeStashPayload(HudIconPayload payload)
        {
            Item item;
            CompatibilityResult taken = this.TakePayloadItem(payload, out item);
            if (!taken.IsCompatible)
            {
                return taken;
            }

            return this.loadout.TryAddItemInstance(item);
        }

        private CompatibilityResult ReturnTakenItem(HudIconPayload payload, Item item)
        {
            if (this.IsStashPayload(payload))
            {
                int slotIndex = payload.SlotIndex;
                return this.game != null
                    ? this.game.TryPlaceStashItem(item, slotIndex)
                    : CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            if (this.IsInventoryPayload(payload) || payload.FromPool)
            {
                return this.loadout.TryPlaceInventoryItem(item, payload.SlotIndex);
            }

            return this.loadout.TryAddItemInstance(item);
        }

        private CompatibilityResult ReturnDisplacedItem(HudIconPayload payload, Item displaced)
        {
            if (displaced == null)
            {
                return CompatibilityResult.Compatible();
            }

            if (this.IsStashPayload(payload))
            {
                return this.game != null
                    ? this.game.TryPlaceStashItem(displaced, payload.SlotIndex)
                    : CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            if (this.IsInventoryPayload(payload))
            {
                return this.loadout.TryPlaceInventoryItem(displaced, payload.SlotIndex);
            }

            return this.TryEquipDisplacedItem(payload, displaced);
        }

        private CompatibilityResult TryEquipDisplacedItem(HudIconPayload payload, Item displaced)
        {
            CompatibilityResult added = this.loadout.TryAddItemInstance(displaced);
            if (!added.IsCompatible)
            {
                return added;
            }

            ICharacterTemplate partyMember = payload.PartyMember ?? this.partyMember;
            if (displaced.Kind == ItemKind.Equipment)
            {
                return this.loadout.TryEquip(partyMember, displaced.Template);
            }

            if (displaced.Kind == ItemKind.PassiveOrb)
            {
                return this.loadout.TryEquipPassiveOrb(partyMember, displaced.Template);
            }

            if (displaced.Kind == ItemKind.AbilityOrb)
            {
                return this.loadout.TryEquipAbilityOrb(partyMember, displaced.Template);
            }

            return CompatibilityResult.Compatible();
        }

        private int ResolveSourceSlot(HudIconPayload payload)
        {
            if (payload == null)
            {
                return -1;
            }

            if (payload.SlotIndex >= 0)
            {
                return payload.SlotIndex;
            }

            if (this.IsStashPayload(payload) && this.game != null)
            {
                return this.game.Town.Stash.FirstMatchingSlot(payload.Item);
            }

            if (this.loadout != null)
            {
                return this.loadout.Inventory.FirstMatchingSlot(payload.Item);
            }

            return -1;
        }

        private Item PayloadContainerItem(HudIconPayload payload)
        {
            int slotIndex = this.ResolveSourceSlot(payload);
            if (this.IsStashPayload(payload) && this.game != null)
            {
                return this.game.Town.Stash.ItemAt(slotIndex);
            }

            if (this.IsInventoryPayload(payload) && this.loadout != null)
            {
                return this.loadout.Inventory.ItemAt(slotIndex);
            }

            return payload != null && payload.Item != null ? payload.Item.Create() : null;
        }

        private bool IsContainerPayload(HudIconPayload payload)
        {
            return this.IsStashPayload(payload) || this.IsInventoryPayload(payload);
        }

        private bool IsInventoryPayload(HudIconPayload payload)
        {
            return payload != null && string.Equals(payload.Location, "inventory", System.StringComparison.Ordinal);
        }

        private bool IsSameContainer(HudIconPayload payload, HudDropTarget target)
        {
            if (payload == null || target == null)
            {
                return false;
            }

            return (this.IsInventoryPayload(payload) && target.Kind == "inventory")
                || (this.IsStashPayload(payload) && target.Kind == "stash");
        }

        private bool IsSameContainerSlot(HudIconPayload payload, HudDropTarget target)
        {
            return this.IsSameContainer(payload, target)
                && payload.SlotIndex >= 0
                && payload.SlotIndex == target.SlotIndex;
        }

        private Item ContainerItemAt(string containerKind, int slotIndex)
        {
            if (containerKind == "stash")
            {
                return this.game != null ? this.game.Town.Stash.ItemAt(slotIndex) : null;
            }

            return this.loadout != null ? this.loadout.Inventory.ItemAt(slotIndex) : null;
        }

        private Item TakeContainerItemAt(string containerKind, int slotIndex)
        {
            if (containerKind == "stash")
            {
                return this.game != null ? this.game.Town.Stash.TakeAt(slotIndex) : null;
            }

            return this.loadout != null ? this.loadout.TakeInventoryItemAt(slotIndex) : null;
        }

        private CompatibilityResult PlaceContainerItem(string containerKind, Item item, int slotIndex)
        {
            if (containerKind == "stash")
            {
                return this.game != null
                    ? this.game.TryPlaceStashItem(item, slotIndex)
                    : CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            return this.loadout.TryPlaceInventoryItem(item, slotIndex);
        }

        private CompatibilityResult PlaceContainerItemUnnamed(string containerKind, Item item)
        {
            if (containerKind == "stash")
            {
                return this.game != null
                    ? this.game.TryPlaceStashItem(item, -1)
                    : CompatibilityResult.Incompatible("The Stash is unreachable until Town.");
            }

            return this.loadout.TryAddItemInstance(item);
        }

        private bool ContainerCanMerge(string containerKind, int fromSlotIndex, int toSlotIndex)
        {
            if (containerKind == "stash")
            {
                return this.game != null && this.game.Town.Stash.CanMergeSlots(fromSlotIndex, toSlotIndex);
            }

            return this.loadout != null && this.loadout.Inventory.CanMergeSlots(fromSlotIndex, toSlotIndex);
        }

        private bool ContainerTryMerge(string containerKind, int fromSlotIndex, int toSlotIndex)
        {
            if (containerKind == "stash")
            {
                return this.game != null && this.game.Town.Stash.TryMerge(fromSlotIndex, toSlotIndex);
            }

            return this.loadout != null && this.loadout.Inventory.TryMerge(fromSlotIndex, toSlotIndex);
        }

        private bool ContainerTryMove(string containerKind, int fromSlotIndex, int toSlotIndex)
        {
            bool moved = containerKind == "stash"
                ? this.game != null && this.game.Town.Stash.TryMove(fromSlotIndex, toSlotIndex)
                : this.loadout != null && this.loadout.Inventory.TryMove(fromSlotIndex, toSlotIndex);
            return moved;
        }

        private bool ContainerTrySwap(string containerKind, int fromSlotIndex, int toSlotIndex)
        {
            if (containerKind == "stash")
            {
                return this.game != null && this.game.Town.Stash.TrySwap(fromSlotIndex, toSlotIndex);
            }

            return this.loadout != null && this.loadout.Inventory.TrySwap(fromSlotIndex, toSlotIndex);
        }

        private bool CanSwapPayloadOntoOccupiedContainer(HudIconPayload payload, HudDropTarget target)
        {
            if (this.IsSameContainer(payload, target) || this.IsStashPayload(payload) || this.IsInventoryPayload(payload))
            {
                return true;
            }

            Item occupant = this.ContainerItemAt(target.Kind, target.SlotIndex);
            if (occupant == null)
            {
                return true;
            }

            if (payload.Kind == HudIconKind.Equipment)
            {
                return occupant.Kind == ItemKind.Equipment
                    && !occupant.IsConsumable
                    && occupant.SlotKind == this.SlotFromLocation(payload.Location);
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                return occupant.Kind == ItemKind.PassiveOrb;
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                return occupant.Kind == ItemKind.AbilityOrb;
            }

            if (payload.Kind == HudIconKind.SupportOrb)
            {
                return occupant.Kind == ItemKind.SupportOrb;
            }

            return false;
        }

        private bool CanMergeContainerItems(Item destination, Item source)
        {
            return destination != null
                && source != null
                && destination.IsConsumable
                && source.IsConsumable
                && TemplateIdentity<IItemTemplate>.Same(destination.Template, source.Template);
        }

        private int VisibleContainerSlotCount(int slotCount, VisualElement list)
        {
            const float SlotStride = 64f;
            const int MinContainerSlots = 40;
            float width = list != null ? list.resolvedStyle.width : 0f;
            float height = list != null ? list.resolvedStyle.height : 0f;
            int columns = width > 1f ? Mathf.Max(1, Mathf.FloorToInt(width / SlotStride)) : 8;
            int rows = height > 1f ? Mathf.Max(1, Mathf.FloorToInt(height / SlotStride)) : 5;
            int padded = Mathf.Max(MinContainerSlots, columns * rows);
            return Mathf.Max(padded, slotCount);
        }

        private void AddContainerSlotTile(VisualElement grid, string containerKind, int slotIndex, Item item, bool isLocked)
        {
            if (item == null || item.Template == null)
            {
                var empty = new HudIconTile("", null, 0, false, true, false);
                grid.Add(empty);
                this.host?.RegisterDropTarget(
                    empty,
                    new HudDropTarget(containerKind, true, null, null, EquipmentSlot.Weapon, isLocked, ActionButtonKinds.ItemKinds, slotIndex));
                return;
            }

            IItemTemplate template = item.Template;
            Sprite sprite = this.SpriteForItem(template);
            int count = item.IsConsumable ? item.StackCount : 0;
            var tile = new HudIconTile(template.Name, sprite, count, false, false, false);
            grid.Add(tile);
            this.host?.RegisterDropTarget(
                tile,
                new HudDropTarget(containerKind, false, null, null, EquipmentSlot.Weapon, isLocked, ActionButtonKinds.ItemKinds, slotIndex));
            var payload = new HudIconPayload(
                this.KindForItem(template),
                containerKind,
                true,
                sprite,
                template.Name,
                template,
                null,
                null,
                null,
                null,
                isLocked,
                slotIndex);
            this.host?.BindIcon(tile, payload, true);
        }

        private void SetFeedback(CompatibilityResult result)
        {
            this.SetFeedback(result.IsCompatible ? "" : result.Reason, result.IsCompatible);
        }

        private void SetFeedback(CompatibilityResult result, string successText)
        {
            this.SetFeedback(result.IsCompatible ? successText : result.Reason, result.IsCompatible);
        }

        private void SetFeedback(string text, bool success = false)
        {
            if (this.feedback != null)
            {
                this.feedback.text = text ?? "";
                this.feedback.EnableInClassList("success", success);
                this.feedback.style.display = string.IsNullOrEmpty(this.feedback.text) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }
    }
}
