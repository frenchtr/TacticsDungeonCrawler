using System.Collections.Generic;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Orbs;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Party sheet and bags: icon-first equipment, Passive Orbs, abilities, and stacked inventory.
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
        private readonly VisualElement statRow;
        private readonly VisualElement equipmentSlots;
        private readonly VisualElement passiveSlots;
        private readonly VisualElement abilitySlots;
        private readonly ScrollView inventoryList;
        private readonly VisualElement bagsColumn;
        private readonly Label feedback;

        private GameCatalog catalog;
        private PartyLoadout loadout;
        private string heroId = "brakka_s4";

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
            this.statRow = this.root.Q("build-stat-row");
            this.equipmentSlots = this.root.Q("build-equipment-slots");
            this.passiveSlots = this.root.Q("build-passive-slots");
            this.abilitySlots = this.root.Q("build-ability-slots");
            this.inventoryList = this.root.Q<ScrollView>("build-inventory");
            this.bagsColumn = this.root.Q("build-bags-column");
            this.feedback = this.root.Q<Label>("build-feedback");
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
            this.RebuildPassives();
            this.RebuildAbilities(build);
            this.RebuildInventory();
            this.RegisterDropTargets();
        }

        public string TooltipFor(HudIconPayload payload)
        {
            if (payload == null || this.catalog == null || this.loadout == null)
            {
                return "";
            }

            if (payload.Kind == HudIconKind.Equipment || payload.Kind == HudIconKind.Consumable)
            {
                if (!this.catalog.Items.TryGetValue(payload.Id, out var item))
                {
                    return payload.Caption;
                }

                ItemDef equipped = null;
                if (item.IsEquipment && payload.FromPool)
                {
                    string equippedId = this.loadout.EquippedItemId(this.heroId, item.SlotKind);
                    if (!string.IsNullOrEmpty(equippedId))
                    {
                        this.catalog.Items.TryGetValue(equippedId, out equipped);
                    }
                }

                return BuildInspector.DescribeItem(item, equipped);
            }

            if (payload.Kind == HudIconKind.Passive && this.catalog.Passives.TryGetValue(payload.Id, out var passive))
            {
                return BuildInspector.DescribePassive(passive);
            }

            if (payload.Kind == HudIconKind.Ability)
            {
                var build = this.loadout.Evaluate(this.heroId);
                foreach (var modified in build.Abilities)
                {
                    if (modified.Ability.id == payload.Id)
                    {
                        return BuildInspector.DescribeAbility(modified);
                    }
                }

                if (this.catalog.Abilities.TryGetValue(payload.Id, out var ability))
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

            if (payload.Kind == HudIconKind.Equipment)
            {
                actions.Add(new HudMenuAction(payload.FromPool ? "Equip" : "Unequip", () => this.PerformDefault(payload)));
                actions.Add(new HudMenuAction("Drop", () => this.DropPayload(payload)));
                return actions;
            }

            if (payload.Kind == HudIconKind.Passive)
            {
                actions.Add(new HudMenuAction(payload.FromPool ? "Equip" : "Unequip", () => this.PerformDefault(payload)));
                actions.Add(new HudMenuAction("Drop", () => this.DropPayload(payload)));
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
                return target.Kind == "bags" && payload.FromPool;
            }

            if (payload.Kind == HudIconKind.Equipment)
            {
                if (target.Kind == "bags")
                {
                    return !payload.FromPool;
                }

                if (target.Kind == "equipment")
                {
                    return this.catalog.Items.TryGetValue(payload.Id, out var item) && item.IsEquipment && item.SlotKind == target.Slot;
                }

                if (target.Kind == "hero")
                {
                    return this.catalog.Items.TryGetValue(payload.Id, out var item) && item.IsEquipment;
                }

                return false;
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
                this.SetFeedback("Abilities stay on this character's action bar.", true);
                return;
            }

            if (payload.Kind == HudIconKind.Consumable)
            {
                this.SetFeedback("Health Potion stays in the bags.", true);
                return;
            }

            if (target.Kind == "bags")
            {
                if (payload.Kind == HudIconKind.Equipment)
                {
                    this.SetFeedback(this.loadout.TryUnequip(this.heroId, this.SlotFromLocation(payload.Location)));
                }
                else
                {
                    this.SetFeedback(this.loadout.TryUnassignPassive(this.heroId, payload.Id));
                }

                this.Refresh();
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
        }

        public Sprite GhostSprite(HudIconPayload payload)
        {
            return payload != null ? payload.Sprite : null;
        }

        public string GhostLabel(HudIconPayload payload)
        {
            return payload != null ? payload.Caption : "";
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
                var hero = this.catalog.Heroes[heroDefId];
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
                var name = new Label(hero.name);
                name.AddToClassList("build-hero-name");
                name.pickingMode = PickingMode.Ignore;
                copy.Add(name);
                pick.Add(face);
                pick.Add(copy);
                pick.RegisterCallback<ClickEvent>(_ =>
                {
                    this.uiClicked?.Invoke();
                    this.heroId = heroDefId;
                    this.Refresh();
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
            if (this.statRow == null)
            {
                return;
            }

            this.statRow.Clear();
            this.AddStat("HP", build.MaxHp.ToString(), build);
            this.AddStat("Armor", build.Armor.ToString(), build);
            this.AddStat("STR", build.Str.ToString(), build);
            this.AddStat("DEX", build.Dex.ToString(), build);
            this.AddStat("INT", build.Int.ToString(), build);
            this.AddStat("CON", build.Con.ToString(), build);
            this.AddStat("WIS", build.Wis.ToString(), build);
            this.AddStat("Crit", build.CritChance + "%", build);
            this.AddStat("Range", build.AttackRange.ToString(), build);
        }

        private void AddStat(string label, string value, CharacterBuild build)
        {
            var chip = new VisualElement();
            chip.AddToClassList("build-stat-chip");
            var caption = new Label(label);
            caption.AddToClassList("build-stat-label");
            caption.pickingMode = PickingMode.Ignore;
            var amount = new Label(value);
            amount.AddToClassList("build-stat-value");
            amount.pickingMode = PickingMode.Ignore;
            chip.Add(caption);
            chip.Add(amount);
            this.statRow.Add(chip);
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
            if (!empty && this.catalog.Items.TryGetValue(itemId, out var item))
            {
                caption = item.name;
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
            else
            {
                this.host?.BindHover(tile, () => "Empty " + slotName);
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
                    var passive = this.catalog.Passives[passiveId];
                    var sprite = this.art != null ? this.art.PassiveIcon(passiveId) : null;
                    var tile = new HudIconTile(passive.name, sprite, 0, false, false, true);
                    this.passiveSlots.Add(tile);
                    this.host?.RegisterDropTarget(tile, new HudDropTarget("passive", false, this.heroId));
                    var payload = new HudIconPayload(HudIconKind.Passive, passiveId, "assigned", false, sprite, passive.name, null, this.heroId);
                    this.host?.BindIcon(tile, payload, true);
                }
                else
                {
                    var empty = new HudIconTile("Passive", null, 0, false, true, true);
                    this.passiveSlots.Add(empty);
                    this.host?.RegisterDropTarget(empty, new HudDropTarget("passive", true, this.heroId));
                    this.host?.BindHover(empty, () => "Empty Passive Orb socket");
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
                var ability = modified.Ability;
                var sprite = this.art != null ? this.art.AbilityIcon(ability.id) : null;
                var tile = new HudIconTile(ability.name, sprite, 0, false, false, true);
                this.abilitySlots.Add(tile);
                var payload = new HudIconPayload(HudIconKind.Ability, ability.id, "action-bar", false, sprite, ability.name, null, this.heroId);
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
                var item = this.catalog.Items[id];
                int count = this.loadout.EquipmentCount(id);
                var sprite = this.art != null ? this.art.ItemIcon(id) : null;
                var tile = new HudIconTile(item.name, sprite, count, false, false, false);
                grid.Add(tile);
                var kind = item.IsConsumable ? HudIconKind.Consumable : HudIconKind.Equipment;
                var payload = new HudIconPayload(kind, id, "bags", true, sprite, item.name);
                this.host?.BindIcon(tile, payload, true);
            }

            foreach (var passiveId in this.loadout.PassivePool)
            {
                string id = passiveId;
                var passive = this.catalog.Passives[id];
                int count = this.loadout.PassiveCount(id);
                var sprite = this.art != null ? this.art.PassiveIcon(id) : null;
                var tile = new HudIconTile(passive.name, sprite, count, false, false, false);
                grid.Add(tile);
                var payload = new HudIconPayload(HudIconKind.Passive, id, "bags", true, sprite, passive.name);
                this.host?.BindIcon(tile, payload, true);
            }

            this.inventoryList.Add(grid);
            this.host?.RegisterDropTarget(this.inventoryList, new HudDropTarget("bags", true));
            if (this.bagsColumn != null)
            {
                this.host?.RegisterDropTarget(this.bagsColumn, new HudDropTarget("bags", true));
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
            this.SetFeedback(result.IsCompatible ? "Build updated." : result.Reason, result.IsCompatible);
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
            }
        }
    }
}
