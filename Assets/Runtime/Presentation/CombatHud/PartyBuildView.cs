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
    public sealed class PartyBuildView
    {
        private readonly VisualElement root;
        private readonly HudArtCatalog art;
        private readonly System.Action uiClicked;
        private readonly VisualElement heroRow;
        private readonly VisualElement portrait;
        private readonly Label heroName;
        private readonly Label heroMeta;
        private readonly VisualElement statRow;
        private readonly Label inspectBody;
        private readonly VisualElement equipmentSlots;
        private readonly VisualElement passiveSlots;
        private readonly VisualElement abilitySlots;
        private readonly ScrollView inventoryList;
        private readonly VisualElement compareIcons;
        private readonly Label compareBody;
        private readonly Label feedback;
        private readonly Button unequipWeapon;
        private readonly Button unequipArmor;
        private readonly Button unequipAccessory;

        private GameCatalog catalog;
        private PartyLoadout loadout;
        private string heroId = "brakka_s4";
        private string selectedItemId;
        private string selectedPassiveId;

        public PartyBuildView(VisualElement buildRoot, HudArtCatalog artCatalog, System.Action onUiClicked)
        {
            this.root = buildRoot;
            this.art = artCatalog;
            this.uiClicked = onUiClicked;
            this.heroRow = this.root.Q("build-hero-row");
            this.portrait = this.root.Q("build-portrait");
            this.heroName = this.root.Q<Label>("build-hero-name");
            this.heroMeta = this.root.Q<Label>("build-hero-meta");
            this.statRow = this.root.Q("build-stat-row");
            this.inspectBody = this.root.Q<Label>("build-inspect-body");
            this.equipmentSlots = this.root.Q("build-equipment-slots");
            this.passiveSlots = this.root.Q("build-passive-slots");
            this.abilitySlots = this.root.Q("build-ability-slots");
            this.inventoryList = this.root.Q<ScrollView>("build-inventory");
            this.compareIcons = this.root.Q("build-compare-icons");
            this.compareBody = this.root.Q<Label>("build-compare-body");
            this.feedback = this.root.Q<Label>("build-feedback");
            this.unequipWeapon = this.root.Q<Button>("build-unequip-weapon");
            this.unequipArmor = this.root.Q<Button>("build-unequip-armor");
            this.unequipAccessory = this.root.Q<Button>("build-unequip-accessory");
            this.BindButton(this.unequipWeapon, () => this.Unequip(EquipmentSlot.Weapon));
            this.BindButton(this.unequipArmor, () => this.Unequip(EquipmentSlot.Armor));
            this.BindButton(this.unequipAccessory, () => this.Unequip(EquipmentSlot.Accessory));
            if (this.inspectBody != null)
            {
                this.inspectBody.enableRichText = false;
            }

            if (this.compareBody != null)
            {
                this.compareBody.enableRichText = false;
            }
        }

        public void Show(GameCatalog gameCatalog, PartyLoadout partyLoadout)
        {
            this.catalog = gameCatalog;
            this.loadout = partyLoadout;
            this.Refresh();
        }

        public void Refresh()
        {
            if (this.catalog == null || this.loadout == null || this.root == null)
            {
                return;
            }

            this.RebuildHeroes();
            var build = this.loadout.Evaluate(this.heroId);
            if (this.heroName != null)
            {
                this.heroName.text = build.DisplayName;
            }

            if (this.heroMeta != null)
            {
                this.heroMeta.text = build.ClassName + "  ·  " + build.Roles;
            }

            this.ApplyPortrait(this.portrait, this.heroId);
            this.RebuildStats(build);
            if (this.inspectBody != null)
            {
                this.inspectBody.text = BuildInspector.Describe(this.catalog, build);
            }

            this.RebuildEquipment();
            this.RebuildPassives();
            this.RebuildAbilities(build);
            this.RebuildInventory();
            this.RefreshCompare();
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
                pick.tooltip = hero.name + " — " + hero.cls;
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
                    this.selectedItemId = null;
                    this.selectedPassiveId = null;
                    this.Refresh();
                });
                this.heroRow.Add(pick);
            }
        }

        private void RebuildStats(CharacterBuild build)
        {
            if (this.statRow == null)
            {
                return;
            }

            this.statRow.Clear();
            this.AddStat("HP", build.MaxHp.ToString());
            this.AddStat("Armor", build.Armor.ToString());
            this.AddStat("STR", build.Str.ToString());
            this.AddStat("DEX", build.Dex.ToString());
            this.AddStat("INT", build.Int.ToString());
            this.AddStat("CON", build.Con.ToString());
            this.AddStat("WIS", build.Wis.ToString());
            this.AddStat("Crit", build.CritChance + "%");
            this.AddStat("Range", build.AttackRange.ToString());
        }

        private void AddStat(string label, string value)
        {
            var chip = new VisualElement();
            chip.AddToClassList("build-stat-chip");
            var caption = new Label(label);
            caption.AddToClassList("build-stat-label");
            var amount = new Label(value);
            amount.AddToClassList("build-stat-value");
            chip.Add(caption);
            chip.Add(amount);
            this.statRow.Add(chip);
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
            if (!string.IsNullOrEmpty(itemId) && this.catalog.Items.TryGetValue(itemId, out var item))
            {
                caption = item.name;
                sprite = this.art != null ? this.art.ItemIcon(itemId) : null;
            }

            bool compatible = !string.IsNullOrEmpty(this.selectedItemId)
                && this.catalog.Items.TryGetValue(this.selectedItemId, out var selectedItem)
                && selectedItem.SlotKind == slot;
            var tile = this.CreateIconTile(caption, sprite, 0, itemId == this.selectedItemId, string.IsNullOrEmpty(itemId), compatible, slotName);
            tile.clicked += () =>
            {
                this.uiClicked?.Invoke();
                if (!string.IsNullOrEmpty(this.selectedItemId) && this.catalog.Items.TryGetValue(this.selectedItemId, out var selected) && selected.SlotKind == slot)
                {
                    this.SetFeedback(this.loadout.TryEquip(this.heroId, this.selectedItemId));
                    this.selectedItemId = null;
                    this.Refresh();
                    return;
                }

                if (!string.IsNullOrEmpty(itemId))
                {
                    this.selectedItemId = itemId;
                    this.selectedPassiveId = null;
                    this.RefreshCompare();
                }
            };
            this.equipmentSlots.Add(tile);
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
                    var tile = this.CreateIconTile(passive.name + " — " + passive.desc, this.art != null ? this.art.PassiveIcon(passiveId) : null, 0, passiveId == this.selectedPassiveId, false, false, passive.name);
                    tile.clicked += () =>
                    {
                        this.uiClicked?.Invoke();
                        this.SetFeedback(this.loadout.TryUnassignPassive(this.heroId, passiveId));
                        this.Refresh();
                    };
                    this.passiveSlots.Add(tile);
                }
                else
                {
                    var empty = this.CreateIconTile("Empty Passive Orb socket", null, 0, false, true, !string.IsNullOrEmpty(this.selectedPassiveId));
                    empty.clicked += () =>
                    {
                        this.uiClicked?.Invoke();
                        if (!string.IsNullOrEmpty(this.selectedPassiveId))
                        {
                            this.SetFeedback(this.loadout.TryAssignPassive(this.heroId, this.selectedPassiveId));
                            this.selectedPassiveId = null;
                            this.Refresh();
                        }
                    };
                    this.passiveSlots.Add(empty);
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
            foreach (var modified in build.Abilities)
            {
                var ability = modified.Ability;
                var tile = this.CreateIconTile(ability.name + " — " + ability.desc, this.art != null ? this.art.AbilityIcon(ability.id) : null, 0, false, false, false, ability.name);
                this.abilitySlots.Add(tile);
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
                var tile = this.CreateIconTile(item.name + " — " + item.desc, this.art != null ? this.art.ItemIcon(id) : null, count, id == this.selectedItemId, false, false);
                tile.clicked += () =>
                {
                    this.uiClicked?.Invoke();
                    this.selectedItemId = id;
                    this.selectedPassiveId = null;
                    this.RefreshSelection();
                };
                grid.Add(tile);
            }

            foreach (var passiveId in this.loadout.PassivePool)
            {
                string id = passiveId;
                var passive = this.catalog.Passives[id];
                int count = this.loadout.PassiveCount(id);
                var tile = this.CreateIconTile(passive.name + " — " + passive.desc, this.art != null ? this.art.PassiveIcon(id) : null, count, id == this.selectedPassiveId, false, false);
                tile.clicked += () =>
                {
                    this.uiClicked?.Invoke();
                    this.selectedPassiveId = id;
                    this.selectedItemId = null;
                    this.RefreshSelection();
                };
                grid.Add(tile);
            }

            this.inventoryList.Add(grid);
        }

        private void RefreshSelection()
        {
            this.RebuildEquipment();
            this.RebuildPassives();
            this.RebuildInventory();
            this.RefreshCompare();
        }

        private Button CreateIconTile(string tooltip, Sprite sprite, int count, bool selected, bool empty, bool compatible, string caption = null)
        {
            var tile = new Button();
            tile.AddToClassList("icon-slot");
            tile.EnableInClassList("selected", selected);
            tile.EnableInClassList("empty", empty);
            tile.EnableInClassList("compatible", compatible);
            tile.EnableInClassList("labeled", !string.IsNullOrEmpty(caption));
            tile.tooltip = tooltip ?? "";
            var artElement = new VisualElement();
            artElement.AddToClassList("icon-slot-art");
            if (sprite != null)
            {
                artElement.style.backgroundImage = new StyleBackground(sprite);
            }

            tile.Add(artElement);
            if (!string.IsNullOrEmpty(caption))
            {
                var label = new Label(caption);
                label.AddToClassList("icon-slot-caption");
                tile.Add(label);
            }

            if (count > 1)
            {
                var stack = new Label(count.ToString());
                stack.AddToClassList("icon-slot-count");
                tile.Add(stack);
            }

            return tile;
        }

        private void RefreshCompare()
        {
            if (this.compareIcons != null)
            {
                this.compareIcons.Clear();
            }

            if (this.compareBody == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(this.selectedPassiveId) && this.catalog.Passives.TryGetValue(this.selectedPassiveId, out var passive))
            {
                if (this.compareIcons != null)
                {
                    this.compareIcons.Add(this.CreateIconTile(passive.name, this.art != null ? this.art.PassiveIcon(this.selectedPassiveId) : null, this.loadout.PassiveCount(this.selectedPassiveId), true, false, false));
                }

                this.compareBody.text = passive.name + "\n" + passive.desc + "\n\nAssign this Passive Orb to an empty socket on the selected hero.";
                return;
            }

            if (string.IsNullOrEmpty(this.selectedItemId) || !this.catalog.Items.TryGetValue(this.selectedItemId, out var item))
            {
                this.compareBody.text = "Select a bag icon to compare it with the worn item in that slot.";
                return;
            }

            string equippedId = this.loadout.EquippedItemId(this.heroId, item.SlotKind);
            ItemDef equipped = null;
            if (!string.IsNullOrEmpty(equippedId))
            {
                this.catalog.Items.TryGetValue(equippedId, out equipped);
            }

            if (this.compareIcons != null)
            {
                this.compareIcons.Add(this.CreateIconTile(item.name, this.art != null ? this.art.ItemIcon(item.id) : null, 0, true, false, false));
                if (equipped != null)
                {
                    this.compareIcons.Add(this.CreateIconTile(equipped.name, this.art != null ? this.art.ItemIcon(equipped.id) : null, 0, false, false, false));
                }
            }

            this.compareBody.text = BuildInspector.Compare(this.catalog, item, equipped);
        }

        public void EquipSelected()
        {
            if (!string.IsNullOrEmpty(this.selectedPassiveId))
            {
                this.SetFeedback(this.loadout.TryAssignPassive(this.heroId, this.selectedPassiveId));
                this.selectedPassiveId = null;
                this.Refresh();
                return;
            }

            if (string.IsNullOrEmpty(this.selectedItemId))
            {
                this.SetFeedback("Select an item first.");
                return;
            }

            this.SetFeedback(this.loadout.TryEquip(this.heroId, this.selectedItemId));
            this.selectedItemId = null;
            this.Refresh();
        }

        public void TransferSelected()
        {
            string nextHero = this.NextHeroId();
            if (!string.IsNullOrEmpty(this.selectedPassiveId))
            {
                this.SetFeedback(this.loadout.TryAssignPassive(this.heroId, this.selectedPassiveId));
                this.Refresh();
                return;
            }

            if (string.IsNullOrEmpty(this.selectedItemId) || !this.catalog.Items.TryGetValue(this.selectedItemId, out var item))
            {
                this.SetFeedback(this.loadout.TryTransferEquipment(this.heroId, nextHero, EquipmentSlot.Weapon));
                this.Refresh();
                return;
            }

            var equip = this.loadout.TryEquip(nextHero, this.selectedItemId);
            this.SetFeedback(equip);
            this.selectedItemId = null;
            this.Refresh();
        }

        private void Unequip(EquipmentSlot slot)
        {
            this.uiClicked?.Invoke();
            this.SetFeedback(this.loadout.TryUnequip(this.heroId, slot));
            this.Refresh();
        }

        private string NextHeroId()
        {
            var ids = PartyLoadout.Slice4HeroIds;
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == this.heroId)
                {
                    return ids[(i + 1) % ids.Length];
                }
            }

            return ids[0];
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

        private void SetFeedback(string text, bool success = false)
        {
            if (this.feedback != null)
            {
                this.feedback.text = text ?? "";
                this.feedback.EnableInClassList("success", success);
            }
        }

        private void BindButton(Button button, System.Action handler)
        {
            if (button == null)
            {
                return;
            }

            button.clicked += () =>
            {
                this.uiClicked?.Invoke();
                handler();
            };
        }
    }
}
