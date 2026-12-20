using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Combined party sheet: identity, equipment, orbs, abilities, and inventory.
    /// </summary>
    public sealed class PartyBuildView : IHudIconSurface
    {
        private readonly VisualElement root;
        private readonly HudArtCatalog art;
        private readonly HudInteractionHost host;
        private readonly System.Action uiClicked;
        private readonly VisualElement heroRow;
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
        private readonly VisualElement bagsColumn;
        private readonly Label feedback;

        private GameCatalog catalog;
        private PartyLoadout loadout;
        private string heroId = "brakka_s4";
        private string selectedAbilityOrbId;

        public System.Action HeroChanged;
        public System.Action LoadoutChanged;

        public string SelectedHeroId => this.heroId;

        public PartyBuildView(VisualElement buildRoot, HudArtCatalog artCatalog, HudInteractionHost interactionHost, System.Action onUiClicked)
        {
            this.root = buildRoot;
            this.art = artCatalog;
            this.host = interactionHost;
            this.uiClicked = onUiClicked;
            this.heroRow = this.root.Q("build-hero-row");
            this.portrait = this.root.Q("build-portrait");
            this.heroName = this.root.Q<Label>("build-hero-name");
            this.heroClass = this.root.Q<Label>("build-hero-class");
            this.heroRoles = this.root.Q("build-hero-roles");
            this.resourceBars = this.root.Q("build-resource-bars");
            this.statRow = this.root.Q("build-stat-row");
            this.equipmentSlots = this.root.Q("build-equipment-slots");
            this.abilityOrbSlots = this.root.Q("build-ability-orb-slots");
            this.passiveSlots = this.root.Q("build-passive-slots");
            this.abilitySlots = this.root.Q("build-ability-slots");
            this.inventoryList = this.root.Q<ScrollView>("build-inventory");
            this.bagsColumn = this.root.Q("build-bags-column");
            this.feedback = this.root.Q<Label>("build-feedback");
            this.inventoryList?.RegisterCallback<GeometryChangedEvent>(_ => this.PadInventorySlots());
        }

        public void Show(GameCatalog gameCatalog, PartyLoadout partyLoadout)
        {
            this.catalog = gameCatalog;
            this.loadout = partyLoadout;
            this.SetFeedback("");
            this.Refresh();
        }

        public void Refresh()
        {
            if (this.catalog == null || this.loadout == null || this.root == null)
            {
                return;
            }

            this.host?.BeginSurface(this);
            this.RebuildHeroes();
            var build = this.loadout.Evaluate(this.heroId);
            if (this.heroName != null)
            {
                this.heroName.text = build.DisplayName;
            }

            if (this.heroClass != null)
            {
                this.heroClass.text = build.ClassName;
            }

            this.RebuildRoles(build.Roles);
            this.ApplyPortrait(this.portrait, this.heroId);
            this.RebuildStats(build);
            this.RebuildEquipment();
            this.RebuildAbilityOrbs();
            this.RebuildPassives();
            this.RebuildAbilities(build);
            this.RebuildInventory();
            this.RegisterDropTargets();
            this.LoadoutChanged?.Invoke();
        }

        public string TooltipFor(HudIconPayload payload)
        {
            if (payload == null || this.catalog == null || this.loadout == null)
            {
                return "";
            }

            if (payload.Kind == HudIconKind.Equipment || payload.Kind == HudIconKind.Consumable)
            {
                if (!this.catalog.ItemTemplates.TryGetValue(payload.Id, out var item))
                {
                    return payload.Caption;
                }

                IItemTemplate equipped = null;
                if (item.Kind == ItemKind.Equipment && payload.FromPool)
                {
                    string equippedId = this.loadout.EquippedItemId(this.heroId, item.SlotKind);
                    if (!string.IsNullOrEmpty(equippedId))
                    {
                        this.catalog.ItemTemplates.TryGetValue(equippedId, out equipped);
                    }
                }

                return BuildInspector.DescribeItem(item, equipped);
            }

            if (payload.Kind == HudIconKind.Passive && this.catalog.PassiveTemplates.TryGetValue(payload.Id, out var passive))
            {
                return BuildInspector.DescribePassive(passive);
            }

            if (payload.Kind == HudIconKind.AbilityOrb && this.catalog.ItemTemplates.TryGetValue(payload.Id, out var abilityOrb))
            {
                return BuildInspector.DescribeAbilityOrb(this.catalog, abilityOrb);
            }

            if (payload.Kind == HudIconKind.SupportOrb && this.catalog.ItemTemplates.TryGetValue(payload.Id, out var supportOrb))
            {
                return BuildInspector.DescribeSupportOrb(supportOrb);
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                var build = this.loadout.Evaluate(this.heroId);
                foreach (var modified in build.Abilities)
                {
                    if (modified.Runtime.TemplateId == payload.Id)
                    {
                        return BuildInspector.DescribeAbility(modified);
                    }
                }

                if (this.catalog.AbilityTemplates.TryGetValue(payload.Id, out var ability))
                {
                    return BuildInspector.DescribeAbility(ability);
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

            if (payload.Kind == HudIconKind.Consumable)
            {
                this.SetFeedback(this.loadout.TryUseItem(payload.Id), "Used " + payload.Caption + ".");
                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.Equipment)
            {
                if (payload.FromPool)
                {
                    this.SetFeedback(this.loadout.TryEquip(this.heroId, payload.Id));
                }
                else
                {
                    this.SetFeedback(this.loadout.TryUnequip(this.heroId, this.SlotFromLocation(payload.Location)));
                }

                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                if (payload.FromPool)
                {
                    this.SetFeedback(this.loadout.TryAssignPassive(this.heroId, payload.Id));
                }
                else
                {
                    this.SetFeedback(this.loadout.TryUnassignPassive(this.heroId, payload.Id));
                }

                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                if (payload.FromPool)
                {
                    this.SetFeedback(this.loadout.Orbs.TryAssignAbility(this.heroId, payload.Id));
                    this.selectedAbilityOrbId = payload.Id;
                }
                else
                {
                    this.selectedAbilityOrbId = payload.Id;
                    this.SetFeedback(this.loadout.Orbs.TryUnassignAbility(this.heroId, payload.Id));
                }

                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.SupportOrb)
            {
                if (payload.FromPool)
                {
                    this.SetFeedback(this.LinkSupportToSelection(payload.Id));
                }
                else
                {
                    this.SetFeedback(this.loadout.Orbs.TryUnlinkSupport(this.heroId, payload.SourceId, payload.Id));
                }

                this.Refresh();
            }
        }

        public IReadOnlyList<HudMenuAction> MenuFor(HudIconPayload payload)
        {
            var actions = new List<HudMenuAction>();
            if (payload == null)
            {
                return actions;
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                actions.Add(new HudMenuAction("Use", () => this.SetFeedback("Abilities are used during combat.", true)));
                return actions;
            }

            if (payload.Kind == HudIconKind.Consumable)
            {
                actions.Add(new HudMenuAction("Use", () => this.PerformDefault(payload)));
                actions.Add(new HudMenuAction("Drop", () => this.DropPayload(payload)));
                return actions;
            }

            if (payload.Kind == HudIconKind.Equipment || payload.Kind == HudIconKind.Passive || payload.Kind == HudIconKind.AbilityOrb || payload.Kind == HudIconKind.SupportOrb)
            {
                actions.Add(new HudMenuAction(payload.FromPool ? "Equip" : "Unequip", () => this.PerformDefault(payload)));
                if (payload.Kind != HudIconKind.AbilityOrb && payload.Kind != HudIconKind.SupportOrb)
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

            if (payload.Kind == HudIconKind.Ability)
            {
                return target.Kind == "action-bar";
            }

            if (payload.Kind == HudIconKind.Consumable)
            {
                return (target.Kind == "bags" && payload.FromPool) || target.Kind == "action-bar";
            }

            if (payload.Kind == HudIconKind.Equipment)
            {
                if (target.Kind == "bags")
                {
                    return !payload.FromPool;
                }

                if (target.Kind == "equipment")
                {
                    return this.catalog.ItemTemplates.TryGetValue(payload.Id, out var item) && item.Kind == ItemKind.Equipment && item.SlotKind == target.Slot;
                }

                return target.Kind == "hero" && this.catalog.ItemTemplates.TryGetValue(payload.Id, out var heroItem) && heroItem.Kind == ItemKind.Equipment;
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                if (target.Kind == "bags")
                {
                    return !payload.FromPool;
                }

                if (target.Kind == "passive")
                {
                    return target.IsEmpty || !payload.FromPool;
                }

                return target.Kind == "hero";
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                if (target.Kind == "bags")
                {
                    return !payload.FromPool;
                }

                if (target.Kind == "ability-orb")
                {
                    return target.IsEmpty || !payload.FromPool;
                }

                return target.Kind == "hero";
            }

            if (payload.Kind == HudIconKind.SupportOrb)
            {
                if (target.Kind == "bags")
                {
                    return !payload.FromPool;
                }

                return target.Kind == "support-orb" && !string.IsNullOrEmpty(target.AbilityOrbId);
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
                this.SetFeedback("That icon cannot be dropped there.");
                return;
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                this.SetFeedback("Ability is on the action bar.", true);
                return;
            }

            if (payload.Kind == HudIconKind.Consumable)
            {
                if (target.Kind == "action-bar")
                {
                    this.SetFeedback(this.loadout.TryPlaceActionBarItem(payload.Id), payload.Caption + " is on the action bar.");
                    this.Refresh();
                    return;
                }

                this.SetFeedback("Health Potion stays in the inventory.", true);
                return;
            }

            if (target.Kind == "bags")
            {
                this.ReturnToInventory(payload);
                return;
            }

            string destinationHero = target.Kind == "hero" ? target.HeroId : this.heroId;
            if (payload.Kind == HudIconKind.Equipment)
            {
                if (!payload.FromPool)
                {
                    var unequip = this.loadout.TryUnequip(payload.HeroId ?? this.heroId, this.SlotFromLocation(payload.Location));
                    if (!unequip.IsCompatible)
                    {
                        this.SetFeedback(unequip);
                        this.Refresh();
                        return;
                    }
                }

                this.SetFeedback(this.loadout.TryEquip(destinationHero, payload.Id));
                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                if (!payload.FromPool)
                {
                    var unassign = this.loadout.TryUnassignPassive(payload.HeroId ?? this.heroId, payload.Id);
                    if (!unassign.IsCompatible)
                    {
                        this.SetFeedback(unassign);
                        this.Refresh();
                        return;
                    }
                }

                this.SetFeedback(this.loadout.TryAssignPassive(destinationHero, payload.Id));
                this.Refresh();
                return;
            }

            if (payload.Kind == HudIconKind.AbilityOrb)
            {
                if (!payload.FromPool)
                {
                    var unassign = this.loadout.Orbs.TryUnassignAbility(payload.HeroId ?? this.heroId, payload.Id);
                    if (!unassign.IsCompatible)
                    {
                        this.SetFeedback(unassign);
                        this.Refresh();
                        return;
                    }
                }

                this.SetFeedback(this.loadout.Orbs.TryAssignAbility(destinationHero, payload.Id));
                this.selectedAbilityOrbId = payload.Id;
                this.Refresh();
                return;
            }

            if (!payload.FromPool)
            {
                var unlink = this.loadout.Orbs.TryUnlinkSupport(payload.HeroId ?? this.heroId, payload.SourceId, payload.Id);
                if (!unlink.IsCompatible)
                {
                    this.SetFeedback(unlink);
                    this.Refresh();
                    return;
                }
            }

            this.SetFeedback(this.loadout.Orbs.TryLinkSupport(this.heroId, target.AbilityOrbId, payload.Id));
            this.selectedAbilityOrbId = target.AbilityOrbId;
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
            if (payload.Kind == HudIconKind.Equipment)
            {
                this.SetFeedback(this.loadout.TryUnequip(this.heroId, this.SlotFromLocation(payload.Location)));
            }
            else if (payload.Kind == HudIconKind.Passive)
            {
                this.SetFeedback(this.loadout.TryUnassignPassive(this.heroId, payload.Id));
            }
            else if (payload.Kind == HudIconKind.AbilityOrb)
            {
                this.SetFeedback(this.loadout.Orbs.TryUnassignAbility(this.heroId, payload.Id));
            }
            else
            {
                this.SetFeedback(this.loadout.Orbs.TryUnlinkSupport(this.heroId, payload.SourceId, payload.Id));
            }

            this.Refresh();
        }

        private CompatibilityResult LinkSupportToSelection(string supportOrbId)
        {
            string abilityOrbId = this.selectedAbilityOrbId;
            var character = this.loadout.Orbs.Character(this.heroId);
            if (string.IsNullOrEmpty(abilityOrbId) && character.AbilityOrbs.Count > 0)
            {
                abilityOrbId = character.AbilityOrbs[0].AbilityOrbId;
            }

            if (string.IsNullOrEmpty(abilityOrbId))
            {
                return CompatibilityResult.Incompatible("Assign an Ability Orb before linking supports.");
            }

            return this.loadout.Orbs.TryLinkSupport(this.heroId, abilityOrbId, supportOrbId);
        }

        private void RebuildHeroes()
        {
            if (this.heroRow == null)
            {
                return;
            }

            this.heroRow.Clear();
            foreach (var id in PartyLoadout.Slice4HeroIds)
            {
                string heroDefId = id;
                var hero = this.catalog.ActorTemplates[heroDefId];
                var pick = new VisualElement();
                pick.AddToClassList("build-hero-pick");
                pick.EnableInClassList("selected", heroDefId == this.heroId);
                var face = new VisualElement();
                face.AddToClassList("build-hero-portrait");
                face.pickingMode = PickingMode.Ignore;
                this.ApplyPortrait(face, heroDefId);
                var copy = new VisualElement();
                copy.AddToClassList("build-hero-copy");
                copy.pickingMode = PickingMode.Ignore;
                var name = new Label(hero.DisplayName);
                name.AddToClassList("build-hero-name");
                name.pickingMode = PickingMode.Ignore;
                copy.Add(name);
                pick.Add(face);
                pick.Add(copy);
                pick.RegisterCallback<ClickEvent>(_ =>
                {
                    this.uiClicked?.Invoke();
                    this.heroId = heroDefId;
                    this.selectedAbilityOrbId = null;
                    this.Refresh();
                    this.HeroChanged?.Invoke();
                });
                this.heroRow.Add(pick);
                this.host?.RegisterDropTarget(pick, new HudDropTarget("hero", true, heroDefId));
            }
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

        private void RebuildStats(CharacterBuild build)
        {
            if (this.resourceBars != null)
            {
                this.resourceBars.Clear();
                int maxAp = new CombatRules().maxAp;
                this.AddResourceBar(this.resourceBars, "Health", build.MaxHp, build.MaxHp, "health", () => BuildInspector.DescribeStat(build, "HP"));
                this.AddResourceBar(this.resourceBars, "AP", maxAp, maxAp, "ap", () => "AP " + maxAp + "\nAction points available each turn.");
            }

            if (this.statRow == null)
            {
                return;
            }

            this.statRow.Clear();

            var attributes = new VisualElement();
            attributes.AddToClassList("build-stat-attributes");
            this.AddStat(attributes, "STR", build.Str.ToString(), build, false);
            this.AddStat(attributes, "DEX", build.Dex.ToString(), build, false);
            this.AddStat(attributes, "INT", build.Int.ToString(), build, false);
            this.AddStat(attributes, "CON", build.Con.ToString(), build, false);
            this.AddStat(attributes, "WIS", build.Wis.ToString(), build, false);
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

        private void AddStat(VisualElement parent, string label, string value, CharacterBuild build, bool secondary)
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
            this.host?.BindHover(chip, () => BuildInspector.DescribeStat(build, statLabel));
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
            string itemId = this.loadout.EquippedItemId(this.heroId, slot);
            Sprite sprite = null;
            string caption = slotName;
            bool empty = string.IsNullOrEmpty(itemId);
            if (!empty && this.catalog.ItemTemplates.TryGetValue(itemId, out var item))
            {
                caption = item.Name;
                sprite = this.art != null ? this.art.ItemIcon(itemId) : null;
            }

            var tile = new HudIconTile(caption, sprite, 0, false, empty, true);
            this.equipmentSlots.Add(tile);
            this.host?.RegisterDropTarget(tile, new HudDropTarget("equipment", empty, this.heroId, null, slot));
            if (!empty)
            {
                var payload = new HudIconPayload(HudIconKind.Equipment, itemId, slot.ToString(), false, sprite, caption, null, this.heroId);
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
            var character = this.loadout.Orbs.Character(this.heroId);
            if (this.selectedAbilityOrbId != null && character.FindAbility(this.selectedAbilityOrbId) == null)
            {
                this.selectedAbilityOrbId = null;
            }

            for (int i = 0; i < PartyOrbLoadout.MaxAbilityOrbsPerCharacter; i++)
            {
                var row = new VisualElement();
                row.AddToClassList("build-orb-row");
                if (i < character.AbilityOrbs.Count)
                {
                    var equipped = character.AbilityOrbs[i];
                    var orb = this.catalog.ItemTemplates[equipped.AbilityOrbId];
                    var sprite = this.art != null ? this.art.AbilityIcon(orb.GrantedAbilityId) : null;
                    var tile = new HudIconTile(orb.Name, sprite, 0, equipped.AbilityOrbId == this.selectedAbilityOrbId, false, false);
                    tile.AddToClassList("build-ability-socket");
                    row.Add(tile);
                    this.host?.RegisterDropTarget(tile, new HudDropTarget("ability-orb", false, this.heroId, equipped.AbilityOrbId));
                    var payload = new HudIconPayload(HudIconKind.AbilityOrb, equipped.AbilityOrbId, "assigned", false, sprite, orb.Name, null, this.heroId);
                    this.host?.BindIcon(tile, payload, true);
                    tile.RegisterCallback<ClickEvent>(_ => this.selectedAbilityOrbId = equipped.AbilityOrbId);

                    var supportGroup = new VisualElement();
                    supportGroup.AddToClassList("build-support-sockets");
                    int supportSlots = System.Math.Min(PartyOrbLoadout.MaxSupportOrbsPerAbility, orb.MaxSupportSockets);
                    for (int supportIndex = 0; supportIndex < supportSlots; supportIndex++)
                    {
                        if (supportIndex < equipped.SupportOrbIds.Count)
                        {
                            string supportId = equipped.SupportOrbIds[supportIndex];
                            var support = this.catalog.ItemTemplates[supportId];
                            var supportSprite = this.art != null ? this.art.SupportIcon(supportId) : null;
                            var supportTile = new HudIconTile(support.Name, supportSprite, 0, false, false, false);
                            supportTile.AddToClassList("build-support-socket");
                            supportGroup.Add(supportTile);
                            this.host?.RegisterDropTarget(supportTile, new HudDropTarget("support-orb", false, this.heroId, equipped.AbilityOrbId));
                            var supportPayload = new HudIconPayload(HudIconKind.SupportOrb, supportId, "assigned", false, supportSprite, support.Name, equipped.AbilityOrbId, this.heroId);
                            this.host?.BindIcon(supportTile, supportPayload, true);
                        }
                        else
                        {
                            var emptySupport = new HudIconTile("Support", null, 0, false, true, false);
                            emptySupport.AddToClassList("build-support-socket");
                            supportGroup.Add(emptySupport);
                            this.host?.RegisterDropTarget(emptySupport, new HudDropTarget("support-orb", true, this.heroId, equipped.AbilityOrbId));
                        }
                    }

                    row.Add(supportGroup);
                }
                else
                {
                    var empty = new HudIconTile("Ability", null, 0, false, true, false);
                    empty.AddToClassList("build-ability-socket");
                    row.Add(empty);
                    this.host?.RegisterDropTarget(empty, new HudDropTarget("ability-orb", true, this.heroId));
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
            var assigned = this.loadout.EnsureCharacter(this.heroId).PassiveOrbIds;
            for (int i = 0; i < PartyLoadout.MaxPassiveOrbsPerCharacter; i++)
            {
                if (i < assigned.Count)
                {
                    string passiveId = assigned[i];
                    var passive = this.catalog.PassiveTemplates[passiveId];
                    var sprite = this.art != null ? this.art.PassiveIcon(passiveId) : null;
                    var tile = new HudIconTile(passive.Name, sprite, 0, false, false, false);
                    this.passiveSlots.Add(tile);
                    this.host?.RegisterDropTarget(tile, new HudDropTarget("passive", false, this.heroId));
                    var payload = new HudIconPayload(HudIconKind.Passive, passiveId, "assigned", false, sprite, passive.Name, null, this.heroId);
                    this.host?.BindIcon(tile, payload, true);
                }
                else
                {
                    var empty = new HudIconTile("Passive", null, 0, false, true, false);
                    this.passiveSlots.Add(empty);
                    this.host?.RegisterDropTarget(empty, new HudDropTarget("passive", true, this.heroId));
                }
            }
        }

        private void RebuildAbilities(CharacterBuild build)
        {
            if (this.abilitySlots == null)
            {
                return;
            }

            this.abilitySlots.Clear();
            this.host?.RegisterDropTarget(this.abilitySlots, new HudDropTarget("action-bar", false, this.heroId));
            foreach (var modified in build.Abilities)
            {
                var ability = modified.Runtime;
                var sprite = this.art != null ? this.art.AbilityIcon(ability.TemplateId) : null;
                var tile = new HudIconTile(ability.Name, sprite, 0, false, false, true);
                this.abilitySlots.Add(tile);
                var payload = new HudIconPayload(HudIconKind.Ability, ability.TemplateId, "action-bar", false, sprite, ability.Name, null, this.heroId);
                this.host?.BindIcon(tile, payload, true);
            }
        }

        private void RebuildInventory()
        {
            if (this.inventoryList == null)
            {
                return;
            }

            this.inventoryList.Clear();
            var grid = new VisualElement();
            grid.AddToClassList("build-bag-grid");
            foreach (var itemId in this.loadout.EquipmentPool)
            {
                string id = itemId;
                var item = this.catalog.ItemTemplates[id];
                int count = this.loadout.EquipmentCount(id);
                var sprite = this.art != null ? this.art.ItemIcon(id) : null;
                var tile = new HudIconTile(item.Name, sprite, count, false, false, false);
                grid.Add(tile);
                var kind = item.IsConsumable ? HudIconKind.Consumable : HudIconKind.Equipment;
                var payload = new HudIconPayload(kind, id, "bags", true, sprite, item.Name);
                this.host?.BindIcon(tile, payload, true);
            }

            foreach (var passiveId in this.loadout.PassivePool)
            {
                string id = passiveId;
                var passive = this.catalog.PassiveTemplates[id];
                int count = this.loadout.PassiveCount(id);
                var sprite = this.art != null ? this.art.PassiveIcon(id) : null;
                var tile = new HudIconTile(passive.Name, sprite, count, false, false, false);
                grid.Add(tile);
                var payload = new HudIconPayload(HudIconKind.Passive, id, "bags", true, sprite, passive.Name);
                this.host?.BindIcon(tile, payload, true);
            }

            foreach (var abilityOrbId in this.loadout.Orbs.AbilityOrbPool)
            {
                string id = abilityOrbId;
                var orb = this.catalog.ItemTemplates[id];
                var sprite = this.art != null ? this.art.AbilityIcon(orb.GrantedAbilityId) : null;
                var tile = new HudIconTile(orb.Name, sprite, 0, false, false, false);
                grid.Add(tile);
                var payload = new HudIconPayload(HudIconKind.AbilityOrb, id, "bags", true, sprite, orb.Name);
                this.host?.BindIcon(tile, payload, true);
            }

            foreach (var supportOrbId in this.loadout.Orbs.SupportOrbPool)
            {
                string id = supportOrbId;
                var support = this.catalog.ItemTemplates[id];
                var sprite = this.art != null ? this.art.SupportIcon(id) : null;
                var tile = new HudIconTile(support.Name, sprite, 0, false, false, false);
                grid.Add(tile);
                var payload = new HudIconPayload(HudIconKind.SupportOrb, id, "bags", true, sprite, support.Name);
                this.host?.BindIcon(tile, payload, true);
            }

            this.inventoryList.Add(grid);
            this.PadInventorySlots();
            this.host?.RegisterDropTarget(this.inventoryList, new HudDropTarget("bags", true));
            if (this.bagsColumn != null)
            {
                this.host?.RegisterDropTarget(this.bagsColumn, new HudDropTarget("bags", true));
            }
        }

        private void PadInventorySlots()
        {
            if (this.inventoryList == null)
            {
                return;
            }

            var grid = this.inventoryList.Q(className: "build-bag-grid");
            if (grid == null)
            {
                return;
            }

            const float SlotStride = 64f;
            const int MinInventorySlots = 40;
            float width = this.inventoryList.resolvedStyle.width;
            float height = this.inventoryList.resolvedStyle.height;
            int columns = width > 1f ? Mathf.Max(1, Mathf.FloorToInt(width / SlotStride)) : 8;
            int rows = height > 1f ? Mathf.Max(1, Mathf.FloorToInt(height / SlotStride)) : 5;
            int minSlots = Mathf.Max(MinInventorySlots, columns * rows);
            for (int i = grid.childCount; i < minSlots; i++)
            {
                var empty = new HudIconTile("", null, 0, false, true, false);
                grid.Add(empty);
                this.host?.RegisterDropTarget(empty, new HudDropTarget("bags", true));
            }
        }

        private void RegisterDropTargets()
        {
            if (this.bagsColumn != null)
            {
                this.host?.RegisterDropTarget(this.bagsColumn, new HudDropTarget("bags", true));
            }
        }

        private void DropPayload(HudIconPayload payload)
        {
            this.uiClicked?.Invoke();
            if (payload.Kind == HudIconKind.Passive)
            {
                if (payload.FromPool)
                {
                    this.SetFeedback(this.loadout.TryDropPassive(payload.Id), "Dropped " + payload.Caption + ".");
                }
                else
                {
                    this.SetFeedback(this.loadout.TryDropAssignedPassive(this.heroId, payload.Id), "Dropped " + payload.Caption + ".");
                }
            }
            else if (payload.FromPool)
            {
                this.SetFeedback(this.loadout.TryDropEquipment(payload.Id), "Dropped " + payload.Caption + ".");
            }
            else
            {
                this.SetFeedback(this.loadout.TryDropEquipped(this.heroId, this.SlotFromLocation(payload.Location)), "Dropped " + payload.Caption + ".");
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

        private void ApplyPortrait(VisualElement element, string defId)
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
